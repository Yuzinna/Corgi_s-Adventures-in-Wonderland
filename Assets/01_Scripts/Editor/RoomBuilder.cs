#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 방 만들기 도구의 생성 로직. 프리팹이나 "빈 오브젝트 + 컴포넌트" 묶음을 활성 씬에 기본값이 채워진 채로 만든다.
/// 창(<see cref="RoomBuilderWindow"/>, 메뉴 Tools/Corgi/Room Builder)이 이 목록을 버튼으로 보여 준다.
///
/// 새 항목을 더할 때: BuildItems()에 프리팹이면 P(...) 한 줄, 코드로 조립하는 것이면 Add(...)와 만드는 메서드를 더한다.
/// 만든 오브젝트는 Undo(Ctrl+Z)로 되돌릴 수 있고, 만든 뒤 선택된다. 프리팹은 인스턴스로 놓이므로 원본 프리팹은 바뀌지 않는다.
/// </summary>
public static class RoomBuilder
{
	private const string Tag = "[RoomBuilder] ";
	private const string PrefabRoot = "Assets/04_Prefabs/Prefabs/";
	private const string InitRoot = "Assets/04_Prefabs/GameInit/";
	private const string SpriteRoot = "Assets/02_Resources/Sprites/Props/";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

	// 코드로 조립하는 오브젝트의 임시 그림(기존 프로젝트 스프라이트). 나중에 SpriteRenderer에서 바꾼다.
	private const string NpcSprite = SpriteRoot + "HubProps/bear.png";
	private const string ItemSprite = SpriteRoot + "TutorialProps/jar.png";

	public const string CategoryRoom = "방 기본";
	public const string CategoryDoor = "문과 이동";
	public const string CategoryDialogue = "대사와 이벤트";
	public const string CategoryItem = "아이템과 능력";
	public const string CategoryCollect = "수집 (잃어버린 주민)";
	public const string CategoryHazard = "위험물";
	public const string CategoryColor = "색 번짐 사물";
	public const string CategoryPuzzle = "퍼즐 장치 (기존)";
	public const string CategoryDecor = "꾸미기";

	/// <summary>버튼을 보여 주는 순서.</summary>
	public static readonly string[] Categories =
	{
		CategoryRoom, CategoryDoor, CategoryDialogue, CategoryItem, CategoryCollect, CategoryHazard, CategoryColor, CategoryPuzzle, CategoryDecor,
	};

	/// <summary>어디에 만들지. Parent가 null이면 씬 맨 위에 만든다.</summary>
	public struct Place
	{
		public Vector3 Position;
		public Transform Parent;
	}

	public sealed class Item
	{
		public string Category;
		public string Label;
		public string Tooltip;
		public Func<Place, GameObject> Create;
	}

	private static List<Item> _items;

	public static IReadOnlyList<Item> Items
	{
		get
		{
			if (_items == null)
			{
				_items = BuildItems();
			}

			return _items;
		}
	}

	// ------------------------------------------------------------------
	// 실행
	// ------------------------------------------------------------------

	/// <summary>Scene 뷰 화면 가운데를 0.5칸 단위로 맞춘 자리. Scene 뷰가 없으면 (0, 0).</summary>
	public static Place PlaceAtSceneView(bool parentToSelection)
	{
		Vector3 position = Vector3.zero;
		SceneView view = SceneView.lastActiveSceneView;
		if (view != null)
		{
			position = view.pivot;
		}

		position.x = Mathf.Round(position.x * 2f) / 2f;
		position.y = Mathf.Round(position.y * 2f) / 2f;
		position.z = 0f;

		Transform parent = null;
		if (parentToSelection && Selection.activeTransform != null && Selection.activeTransform.gameObject.scene.IsValid()
			&& !EditorUtility.IsPersistent(Selection.activeTransform))
		{
			parent = Selection.activeTransform;
		}

		return new Place { Position = position, Parent = parent };
	}

	/// <summary>항목 하나를 활성 씬에 만든다. 실패하면 null(이유는 콘솔에 남는다).</summary>
	public static GameObject Create(Item item, Place place)
	{
		if (!CanRun(out Scene scene))
		{
			return null;
		}

		Undo.IncrementCurrentGroup();
		int group = Undo.GetCurrentGroup();

		GameObject go = item.Create(place);
		if (go == null)
		{
			Undo.RevertAllInCurrentGroup();
			return null;
		}

		Undo.RegisterCreatedObjectUndo(go, "Corgi: " + item.Label);
		Undo.CollapseUndoOperations(group);
		Selection.activeGameObject = go;
		EditorSceneManager.MarkSceneDirty(scene);
		return go;
	}

	/// <summary>
	/// 방에 꼭 있어야 하는 것 중 빠진 것을 채운다: Init, cinemachine, RootGrid, 일시정지 캔버스, RoomInfo, 플레이어가 나타날 자리.
	/// 이미 있는 것은 건드리지 않는다. 결과를 한국어 여러 줄로 돌려준다(플레이 중이면 null).
	/// </summary>
	public static string FillRequiredObjects()
	{
		if (!CanRun(out Scene scene))
		{
			return null;
		}

		Undo.IncrementCurrentGroup();
		int group = Undo.GetCurrentGroup();
		var lines = new List<string>();
		var origin = new Place { Position = Vector3.zero, Parent = null };

		AddIfMissing<PlayerSpawner>(scene, "Init(게임 관리자 묶음)", InitRoot + "Init.prefab", origin, lines, null);
		AddIfMissing<Unity.Cinemachine.CinemachineCamera>(scene, "cinemachine(카메라)", InitRoot + "cinemachine.prefab", origin, lines,
			"cinemachine/CameraBoundary의 크기를 방 크기에 맞추세요.");
		AddIfMissing<Grid>(scene, "RootGrid(타일맵)", InitRoot + "RootGrid.prefab", origin, lines, null, ZeroGridOffset);
		AddIfMissing<PauseMenuLogic>(scene, "Canvas(일시정지 화면)", InitRoot + "PauseCanvas.prefab", origin, lines, null);

		if (!ExistsInScene<RoomInfo>(scene))
		{
			GameObject info = CreateRoomInfo(origin);
			Undo.RegisterCreatedObjectUndo(info, "Corgi: RoomInfo");
			lines.Add("추가: RoomInfo(지역 " + DetectArea(scene) + ", 방 이름 \"" + scene.name + "\") — 방 이름과 색 번짐 허용 값을 확인하세요.");
		}
		else
		{
			lines.Add("있음: RoomInfo");
		}

		if (!HasSpawnPoint(scene))
		{
			GameObject start = SpawnPrefab(PrefabRoot + "Characters/PlayerStart.prefab", origin);
			if (start != null)
			{
				Undo.RegisterCreatedObjectUndo(start, "Corgi: PlayerStart");
				lines.Add("추가: PlayerStart(플레이어 시작 지점) — 바닥 위로 옮기세요.");
			}
		}
		else
		{
			lines.Add("있음: 플레이어가 나타날 자리(PlayerStart 또는 RoomEntrance)");
		}

		// 프리팹이 아니라서 만들지 않는 것은 알려만 준다.
		if (Camera.main == null || !ExistsInScene<Camera>(scene))
		{
			lines.Add("확인 필요: Main Camera가 없습니다. Template.unity를 복제해서 시작하는 것을 권합니다.");
		}

		if (!ExistsInScene<UnityEngine.Rendering.Universal.Light2D>(scene))
		{
			lines.Add("확인 필요: Global Light 2D가 없습니다. Template.unity를 복제해서 시작하는 것을 권합니다.");
		}

		if (!ExistsInScene<UnityEngine.EventSystems.EventSystem>(scene))
		{
			lines.Add("확인 필요: EventSystem이 없습니다. Template.unity를 복제해서 시작하는 것을 권합니다.");
		}

		Undo.CollapseUndoOperations(group);
		EditorSceneManager.MarkSceneDirty(scene);
		return string.Join("\n", lines);
	}

	// ------------------------------------------------------------------
	// 항목 목록
	// ------------------------------------------------------------------
	private static List<Item> BuildItems()
	{
		var list = new List<Item>();

		void Add(string category, string label, string tooltip, Func<Place, GameObject> create)
		{
			list.Add(new Item { Category = category, Label = label, Tooltip = tooltip, Create = create });
		}

		// 프리팹 하나를 그대로 놓는 항목. path는 PrefabRoot 아래 경로다.
		void P(string category, string label, string path, string tooltip)
		{
			string full = PrefabRoot + path;
			Add(category, label, tooltip, place => SpawnPrefab(full, place));
		}

		// ---- 방 기본
		Add(CategoryRoom, "RoomInfo", "방 정보. 지역은 씬이 있는 폴더로 정한다. 방마다 하나 필요하다(없으면 색 번짐이 금지된다).", CreateRoomInfo);
		P(CategoryRoom, "시작 지점 (PlayerStart)", "Characters/PlayerStart.prefab", "플레이어가 처음 나타나는 자리(태그 PlayerStart). 바닥 위에 놓는다.");

		// ---- 문과 이동
		P(CategoryDoor, "열린 문 (OpenDoor)", "Doors/ClearDoor/OpenDoor.prefab", "항상 열려 있는 방 연결문. RoomExit의 Target Scene을 채우고, 자식 Entrance의 Entrance Id는 from_{출발 씬 이름}으로 적는다. 바닥 윗면 + 1.5에 놓는다.");
		P(CategoryDoor, "조건부 문 (GatedDoor)", "Doors/ClearDoor/GatedDoor.prefab", "플래그가 켜져야 열리는 문. Target Scene과 Required Flag Id(목록에서 선택), Locked Message를 채운다.");
		P(CategoryDoor, "열쇠 문 (KeyDoor)", "Doors/KeyDoor/KeyDoor.prefab", "챕터 곳곳의 열쇠를 모두 모으면 열리는 문. Definition에 문 정의(Create/Corgi/Key Door)를 넣고 Target Scene을 채운다. 바닥 윗면에 놓는다(2 x 3칸).");
		Add(CategoryDoor, "가장자리 통로 (EdgeTrigger)", "닿으면 바로 다른 방으로 가는 통로(화면 가장자리용). Target Scene을 채운다.", CreateEdgePassage);
		Add(CategoryDoor, "세이브 포인트 (RoomSavePoint)", "E로 저장하는 곳. 입구 ID는 save_{씬}_{a,b,..}로 자동으로 정한다.", place => CreateSavePoint(place, false));
		Add(CategoryDoor, "체크포인트 (자동)", "닿기만 해도 죽었을 때 그 자리에서 시작한다(저장은 안 된다). 긴 방의 중간에 놓는다.", place => CreateSavePoint(place, true));

		// ---- 대사와 이벤트
		P(CategoryDialogue, "조사 오브젝트 (ExamineSpot)", "World/ExamineSpot/ExamineSpot.prefab", "E를 누르면 대사창이 뜬다. InteractionDialogue의 Lines를 채우고, 그림은 별도 SpriteRenderer 오브젝트로 둔다.");
		Add(CategoryDialogue, "NPC 대화 (NpcDialogue)", "진행에 따라 말이 바뀌는 NPC. Speaker Name과 Stages를 채운다. 그림은 임시(곰돌이)다.", CreateNpc);
		P(CategoryDialogue, "표지판 (Sign)", "World/Sign/Sign.prefab", "가까이 가면 말풍선이 자동으로 뜬다. Sign/SignCanvas/Image/Text (TMP)의 글을 고친다.");
		Add(CategoryDialogue, "이벤트: E로 시작하는 대사", "StoryEvent(Interact) + 대사 단계. 단계를 더 붙여 순서 있는 사건으로 키운다.", CreateEventDialogue);
		Add(CategoryDialogue, "이벤트: 능력 획득 (E, 한 번만)", "StoryEvent(Interact, 영구) + 대사 + 능력 지급 단계. Ability Id를 고른다. 눈에 보이는 그림은 직접 붙인다.", CreateEventAbility);
		Add(CategoryDialogue, "이벤트: 들어가면 시작 (한 번만)", "StoryEvent(Enter, 영구) + 대사 단계. 트리거 크기를 맞춘다.", CreateEventEnter);

		// ---- 아이템과 능력
		P(CategoryItem, "능력 획득 오브젝트", "Abilities/Ability/AbilityPickup_GravityFlip.prefab", "닿으면 능력을 주고 영구히 사라진다. Ability Id를 고른다. 씬 이름을 정한 뒤에 쓴다.");
		P(CategoryItem, "반전 표시 (바닥)", "Abilities/GravityFlipPad/GravityFlipPad_Floor.prefab",
			"거꾸로 발바닥은 이 표시 위에 서서 E를 눌러 쓴다(평소 중력, 천장으로 뒤집힌다). 1칸 블록이라 바닥 타일 한 칸을 대신한다. (x.5, 바닥 윗면 − 0.5)에 놓는다. 올라간 천장에는 내려올 천장 표시를 함께 놓는다.");
		P(CategoryItem, "반전 표시 (천장)", "Abilities/GravityFlipPad/GravityFlipPad_Ceiling.prefab",
			"뒤집혀 천장에 서 있을 때 이 표시 위에서 E를 누르면 바닥으로 돌아온다. 천장 타일 한 칸을 대신한다. (x.5, 천장 아랫면 + 0.5)에 놓는다.");
		P(CategoryItem, "문 열쇠 (KeyDoorKey)", "Doors/KeyDoor/KeyDoorKey.prefab", "열쇠 문의 열쇠. Door에 문 정의를, Key Number에 번호(1~열쇠 수, 겹치지 않게)를 넣는다. 얻으면 문이 있는 곳을 잠깐 보여 준다. 공중에 띄우면 Return Point를 바닥 위에 둔다.");
		Add(CategoryItem, "키 아이템 (KeyItemPickup)", "재료, 열쇠 조각. 닿으면 Grant Flag를 켜고 영구히 사라진다. 그림은 임시다.", CreateKeyItem);
		Add(CategoryItem, "플래그 아이템 (FlagPickup)", "닿으면 영구히 사라지고 플래그를 켠다(문구 없음). 그림은 임시다.", CreateFlagPickup);
		Add(CategoryItem, "능력 봉인 구역", "트리거 안에서 능력(중력 반전, 번짐)을 못 쓴다. 퍼즐 방 보호용. 크기를 방에 맞춘다.", CreateAbilityBlockZone);
		P(CategoryItem, "챕터 끝 틈 (RiftPlug)", "World/Rift/RiftPlug.prefab", "슬라임이 막는 심상의 틈. Restored Flag Id를 지역에 맞게 바꾼다. 챕터 끝 방에 하나.");

		// ---- 수집: 잃어버린 주민 (프리팹은 메뉴 Corgi/Setup Lost Villagers가 만든다)
		foreach (LostVillagerSetup.Villager villager in LostVillagerSetup.Villagers)
		{
			P(CategoryCollect, villager.Name, LostVillagerSetup.LostPrefabRelative(villager),
				"숨겨진 길에 놓는 원래 허브 마을의 주민. E로 말을 걸면 고맙다고 하고 마을로 돌아간다(" + villager.Flag + "). " +
				"주민마다 한 곳에만 놓는다. 루트가 발 위치라 바닥 윗면에 그대로 놓는다. 씬 이름을 정한 뒤에 놓는다.");
		}

		// ---- 위험물
		P(CategoryHazard, "전기벽 (ElectricBarrier)", "Hazards/ElectricWall/ElectricBarrier.prefab", "Length로 길이를 정한다. 상자로 막으면 뒤가 안전하다. 세로로 쓰려면 90도 회전.");
		P(CategoryHazard, "꺾이는 전기벽 (Path)", "Hazards/ElectricWall/ElectricBarrierPath.prefab", "ㄱ자, ㅁ자 전기벽. 점을 씬에서 끌어 옮긴다.");
		P(CategoryHazard, "전원 스위치 (PowerSwitch)", "Hazards/ElectricWall/PowerSwitch.prefab", "E로 켜고 끄는 레버. Targets에 전기벽, 톱날을 끌어 놓는다.");
		P(CategoryHazard, "가시덩굴 벽 (초원, ThornBarrier)", "Hazards/ThornBarrier/ThornBarrier.prefab", "초원용 전기벽. 동작은 전기벽과 같다(Length, 상자로 막기, 전원). 세로로 쓰려면 90도 회전.");
		P(CategoryHazard, "나무 레버 (초원, WoodLever)", "Hazards/ThornBarrier/WoodLever.prefab", "초원용 전원 스위치. E로 켜고 끈다. Targets에 가시덩굴 벽, 톱날(가시 열매)을 끌어 놓는다.");
		P(CategoryHazard, "톱날 (초원, 가시 열매)", "Hazards/RailSaw/RailSaw_Meadow.prefab", "레일 톱날(가시 열매 그림). 상자가 막으면 멈춘다. 바닥에 올리려면 중심을 바닥 윗면 + 0.75에 둔다.");
		P(CategoryHazard, "톱날 (동굴)", "Hazards/RailSaw/RailSaw_Cave.prefab", "레일 톱날(동굴 그림).");
		P(CategoryHazard, "톱날 (산맥)", "Hazards/RailSaw/RailSaw_Mountain.prefab", "레일 톱날(분홍 산맥 그림).");
		P(CategoryHazard, "경로 톱날 (초원)", "Hazards/RailSaw/path/RailSawPath_Meadow.prefab", "꺾이는 경로 톱날(ㅁ자 예시). 건널 수 있는 틈이 생길 수 있으니 막는 용도로는 직선 레일을 권한다.");
		P(CategoryHazard, "경로 톱날 (동굴)", "Hazards/RailSaw/path/RailSawPath_Cave.prefab", "꺾이는 경로 톱날(동굴 그림).");
		P(CategoryHazard, "경로 톱날 (산맥)", "Hazards/RailSaw/path/RailSawPath_Mountain.prefab", "꺾이는 경로 톱날(산맥 그림).");
		P(CategoryHazard, "균열 바닥 (CrumblingFloor)", "Puzzle/CrumblingFloor/CrumblingFloor.prefab", "올라서면 0.5초 뒤 무너진다. Width로 폭. 홀수 폭은 칸 중심(x.5), 짝수 폭은 칸 경계에 놓는다.");
		P(CategoryHazard, "쿵쿵이 (Crusher)", "Hazards/GravityCrusher/Crusher.prefab", "코기를 감지하면 중력 방향으로 내리찍는다(기존).");
		P(CategoryHazard, "바위 스포너 (RockSpawner)", "Hazards/Rock/RockSpawner.prefab", "트리거에 들어가면 바위를 굴린다(기존).");
		P(CategoryHazard, "불꽃 (VolcanoFlame)", "Hazards/FireBall/VolcanoFlame.prefab", "벽을 따라 도는 불꽃. 스위치(Inverse, PowerSwitch)를 눌러 준다(기존).");
		P(CategoryHazard, "구형 전기벽 (ElectricWall)", "Hazards/ElectricWall/ElectricWall.prefab", "구형. 새 방에서는 위의 전기벽(ElectricBarrier)을 쓴다.");

		// ---- 색 번짐 사물
		P(CategoryColor, "색 발판 (ColorPlatform)", "Puzzle/ColorProps/ColorPlatform.prefab", "평소엔 보이지 않고 지나가며, 색이 닿으면 나타나 밟을 수 있다.");
		P(CategoryColor, "회색 벽 (GrayWall)", "Puzzle/ColorProps/GrayWall.prefab", "평소엔 단단한 벽이고, 색이 닿으면 완전히 사라진다.");
		P(CategoryColor, "색 수정 (ColorCrystal)", "Puzzle/ColorProps/ColorCrystal.prefab", "번짐을 0.4초 받으면 켜져서 Targets에 신호를 보낸다. 기본 Hold(닿는 동안만), 켜 둘 장치만 Latch. Invert Signal.");
		P(CategoryColor, "전원 문 (PoweredGate)", "Puzzle/ColorProps/PoweredGate.prefab", "수정이 빛나는 동안만 열린다(수정은 문에서 4.9칸 안에). Start Powered를 끈다.");
		P(CategoryColor, "이동 발판 (PoweredMover)", "Puzzle/ColorProps/PoweredMover.prefab", "수정이 켠 동안 왕복한다. Start Powered를 끈다.");
		P(CategoryColor, "꽃 점프대 (ColorBouncePad)", "Puzzle/ColorProps/ColorBouncePad.prefab", "색이 닿으면 피어난다. 위에 점프로 올라서면 약 3.3칸 높이로 튕긴다.");
		P(CategoryColor, "색 조명 (ColorLamp)", "Puzzle/ColorProps/ColorLamp.prefab", "색이 닿으면 서서히 켜지는 조명.");

		// ---- 퍼즐 장치(기존)
		for (int width = 1; width <= 7; width++)
		{
			P(CategoryPuzzle, "일방향 발판 폭 " + width, "Puzzle/platform/platform" + width + ".prefab", "아래에서는 통과하고 위에서 착지한다. S로 내려간다. platform3은 윗면 = 루트 y + 0.23.");
		}

		P(CategoryPuzzle, "상자 (중력 반전 영향 받음)", "Puzzle/Cube/inverseOnCube.prefab", "밀 수 있는 상자. 평소엔 X 고정, 구멍이나 번짐 반경 안에서만 민다.");
		P(CategoryPuzzle, "상자 (반전 무시)", "Puzzle/Cube/InverseOffcube.prefab", "중력이 뒤집혀도 안 뒤집히는 상자.");
		P(CategoryPuzzle, "중력 스위치", "Puzzle/Switch/InverseSwitch.prefab", "중력 방향을 바꾸는 스위치.");
		P(CategoryPuzzle, "중력 스위치 (천장용)", "Puzzle/Switch/Inverted Inverse Switch.prefab", "천장에 붙이는 중력 스위치.");
		P(CategoryPuzzle, "구멍 (FloatingSwitch)", "Puzzle/Switch/FloatingSwitch.prefab", "40초 구멍. 퍼즐 방에서만 쓰고 Required Flag Id에 companion_slime_joined를 넣는다. 40초 값은 바꾸지 않는다.");
		P(CategoryPuzzle, "엘리베이터 (Elevator)", "Puzzle/Elevator/Elevator.prefab", "레버를 당긴 뒤에는 올라서기만 하면 반대쪽 층으로 간다. 루트를 통로 가운데(x.5), 아래층 바닥 윗면에 놓고 Travel Height = 위층 − 아래층 높이. 아래층에 폭 3, 깊이 1 홈, 위층에 폭 3 구멍을 낸다.");
		P(CategoryPuzzle, "엘리베이터 레버", "Puzzle/Elevator/ElevatorLever.prefab", "한 번만 당기는 레버. Targets에 엘리베이터를 끌어 놓는다. 영구로 남기려면 On Flag Id를 채운다. 바닥 윗면 + 1에 놓는다(2칸 높이).");
		P(CategoryPuzzle, "쇠창살 문 (IronGate)", "Puzzle/IronGate/IronGate.prefab", "레버를 당기면 창살이 천장 덮개 속으로 올라가 열리고, 다시 당기면 쾅 닫힌다. 닫혀 있으면 코기, 상자, 레이저를 막는다. 루트를 통로 칸 가운데(x.5), 바닥 윗면에 놓고 Height = 천장까지의 높이.");
		P(CategoryPuzzle, "쇠창살 문 레버", "Puzzle/IronGate/IronGateLever.prefab", "당길 때마다 문을 열고 닫는 레버. Targets에 쇠창살 문을 끌어 놓는다. 열린 채로 두려면 One Way를 켠다. 바닥 윗면 + 1에 놓는다(2칸 높이).");
		P(CategoryPuzzle, "컨베이어 (Belt)", "Puzzle/Belt/Belt.prefab", "코기와 상자를 옮긴다. 방향은 놓고 플레이로 확인한다.");
		P(CategoryPuzzle, "왕복 블록 (MovingBlockSet)", "Puzzle/MovingBlock/MovingBlockSet.prefab", "StartPoint~EndPoint 사이를 계속 왕복한다. 스위치로 끌 수 없다.");
		P(CategoryPuzzle, "포탈 쌍 (PortalGroup)", "Puzzle/Teleport/이걸사용/PortalGroup.prefab", "파랑 ↔ 주황 한 쌍.");
		P(CategoryPuzzle, "레이저 + 스위치", "Hazards/PowerSupply/Lazer/이걸 사용/LaserGroup.prefab", "바닥 스위치를 밟으면 레이저가 켜진다.");
		P(CategoryPuzzle, "거울 + 버튼", "Hazards/PowerSupply/Mirror/MirrorGroup.prefab", "버튼을 밟으면 거울이 돈다.");
		P(CategoryPuzzle, "열쇠 문 (ClearDoor)", "Doors/ClearDoor/ClearDoor.prefab", "열쇠를 모으면 열리는 옛 문. 탐험형에서는 PuzzleRoomLink를 붙여 쓰고 Next Scene Name은 비워 둔다.");
		P(CategoryPuzzle, "열쇠 (DoorKey)", "Doors/Key/DoorKey.prefab", "옛 열쇠. 열쇠 문이 개수를 센다.");

		// ---- 꾸미기
		P(CategoryDecor, "횃불 (Torch)", "World/Torch/Torch.prefab", "조명이 있는 횃불.");
		P(CategoryDecor, "광물 조명 (Mineral)", "World/MineralLight/Mineral.prefab", "동굴 분위기 광물 조명.");
		P(CategoryDecor, "고목", "World/Decor/ForestAncientTree.prefab", "큰 고목. 바닥 윗면 y에 그대로 놓는다(피벗이 바닥 중앙).");
		P(CategoryDecor, "작은 나무", "World/Decor/ForestSmallTree.prefab", "바닥 윗면 y에 그대로 놓는다.");
		P(CategoryDecor, "그루터기", "World/Decor/ForestStump.prefab", "바닥 윗면 y에 그대로 놓는다.");
		P(CategoryDecor, "낙엽 더미 A", "World/Decor/ForestLeafPile_A.prefab", "바닥 윗면 y에 그대로 놓는다.");
		P(CategoryDecor, "낙엽 더미 B", "World/Decor/ForestLeafPile_B.prefab", "바닥 윗면 y에 그대로 놓는다.");
		P(CategoryDecor, "배경: 숲 (초원)", "World/Backgrounds/RetroForestBackground.prefab", "초원 배경. 배경 4종은 정렬 순서 −100(동굴 −102, −103)이라 장식(−1~−4)과 배경 타일맵 뒤에 그려진다.");
		P(CategoryDecor, "배경: 동굴", "World/Backgrounds/cave/CaveBackground.prefab", "동굴 배경(어둡다).");
		P(CategoryDecor, "배경: 산맥", "World/Backgrounds/RetroMountainsBackground.prefab", "분홍 산맥 배경.");
		P(CategoryDecor, "배경: 구름", "World/Backgrounds/RetroCloudsBackground.prefab", "구름 배경(최종, 퍼즐).");

		return list;
	}

	// ------------------------------------------------------------------
	// 코드로 조립하는 항목
	// ------------------------------------------------------------------
	private static GameObject CreateRoomInfo(Place place)
	{
		Scene scene = SceneManager.GetActiveScene();
		RoomArea area = DetectArea(scene);

		GameObject go = NewObject("RoomInfo", place);
		RoomInfo info = go.AddComponent<RoomInfo>();
		SerializedObject so = new SerializedObject(info);
		SetEnum(so.FindProperty("area"), area.ToString());
		so.FindProperty("displayName").stringValue = scene.name;
		SetEnum(so.FindProperty("respawnMode"), RespawnMode.Entrance.ToString());
		so.FindProperty("restoredJumpBonus").boolValue = false;
		so.FindProperty("allowColorBloom").boolValue = true;
		so.FindProperty("guardRoomBounds").boolValue = true;
		so.ApplyModifiedPropertiesWithoutUndo();
		return go;
	}

	private static GameObject CreateEdgePassage(Place place)
	{
		GameObject go = NewObject("EdgePassage", place);
		BoxCollider2D box = go.AddComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = new Vector2(1f, 8f);

		RoomExit exit = go.AddComponent<RoomExit>();
		SerializedObject so = new SerializedObject(exit);
		SetEnum(so.FindProperty("type"), RoomExitType.EdgeTrigger.ToString());
		so.FindProperty("fadeDuration").floatValue = 0.25f;
		so.ApplyModifiedPropertiesWithoutUndo();
		return go;
	}

	private static GameObject CreateSavePoint(Place place, bool checkpoint)
	{
		GameObject go = SpawnPrefab(PrefabRoot + "World/SavePoint/RoomSavePoint.prefab", place);
		if (go == null)
		{
			return null;
		}

		RoomEntrance entrance = go.GetComponent<RoomEntrance>();
		SerializedObject so = new SerializedObject(entrance);
		so.FindProperty("entranceId").stringValue = NextSaveId(go.scene, go);
		so.ApplyModifiedPropertiesWithoutUndo();

		if (checkpoint)
		{
			go.name = "Checkpoint";
			GameObjectUtility.EnsureUniqueNameForSibling(go);
			if (go.GetComponent<RoomCheckpoint>() == null)
			{
				go.AddComponent<RoomCheckpoint>();
			}
		}

		return go;
	}

	private static GameObject CreateNpc(Place place)
	{
		GameObject go = NewObject("NPC", place);
		SetInteractable(go);
		BoxCollider2D box = go.AddComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = new Vector2(1.4f, 1.6f);

		NewSpriteChild(go, "Visual", NpcSprite, 2);

		NpcDialogue npc = go.AddComponent<NpcDialogue>();
		SetInteractable(go); // 컴포넌트를 붙일 때 Reset이 바꾼 값을 같은 값으로 다시 맞춘다.
		SerializedObject so = new SerializedObject(npc);
		so.FindProperty("speakerName").stringValue = "NPC";
		SerializedProperty stages = so.FindProperty("stages");
		stages.arraySize = 1;
		SerializedProperty stage = stages.GetArrayElementAtIndex(0);
		stage.FindPropertyRelative("label").stringValue = "기본";
		SetStrings(stage.FindPropertyRelative("requiresFlags"), null);
		SetStrings(stage.FindPropertyRelative("forbidsFlags"), null);
		SetStrings(stage.FindPropertyRelative("lines"), new[] { "안녕!", "(대사를 고쳐 주세요)" });
		stage.FindPropertyRelative("setFlagAfter").stringValue = string.Empty;
		so.ApplyModifiedPropertiesWithoutUndo();
		return go;
	}

	private static GameObject CreateEventDialogue(Place place)
	{
		GameObject go = NewStoryEvent("Event_Dialogue", place, StoryTrigger.Interact, StoryOnce.None, new Vector2(1.2f, 1.2f));
		AddDialogueStep(go, new[] { "(대사를 입력하세요)" });
		return go;
	}

	private static GameObject CreateEventAbility(Place place)
	{
		GameObject go = NewStoryEvent("Event_GetAbility", place, StoryTrigger.Interact, StoryOnce.Persistent, new Vector2(1.2f, 1.2f));
		AddDialogueStep(go, new[] { "(획득 전 대사를 입력하세요)" });
		AddChildStep<GrantAbilityStep>(go, "Step_GrantAbility");
		return go;
	}

	private static GameObject CreateEventEnter(Place place)
	{
		GameObject go = NewStoryEvent("Event_OnEnter", place, StoryTrigger.Enter, StoryOnce.Persistent, new Vector2(2f, 4f));
		AddDialogueStep(go, new[] { "(대사를 입력하세요)" });
		return go;
	}

	private static GameObject CreateKeyItem(Place place)
	{
		GameObject go = NewObject("KeyItem", place);
		CircleCollider2D col = go.AddComponent<CircleCollider2D>();
		col.isTrigger = true;
		col.radius = 0.6f;
		GameObject visual = NewSpriteChild(go, "Visual", ItemSprite, 2);

		KeyItemPickup pickup = go.AddComponent<KeyItemPickup>();
		SerializedObject so = new SerializedObject(pickup);
		so.FindProperty("visual").objectReferenceValue = visual.transform;
		so.FindProperty("itemName").stringValue = "재료";
		so.ApplyModifiedPropertiesWithoutUndo();
		EnsurePersistentId(go);
		return go;
	}

	private static GameObject CreateFlagPickup(Place place)
	{
		GameObject go = NewObject("FlagPickup", place);
		CircleCollider2D col = go.AddComponent<CircleCollider2D>();
		col.isTrigger = true;
		col.radius = 0.6f;
		NewSpriteChild(go, "Visual", ItemSprite, 2);

		go.AddComponent<FlagPickup>();
		EnsurePersistentId(go);
		return go;
	}

	private static GameObject CreateAbilityBlockZone(Place place)
	{
		GameObject go = NewObject("AbilityBlockZone", place);
		BoxCollider2D box = go.AddComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = new Vector2(10f, 6f);
		go.AddComponent<AbilityBlockZone>();
		return go;
	}

	// ------------------------------------------------------------------
	// 도우미
	// ------------------------------------------------------------------
	private static bool CanRun(out Scene scene)
	{
		scene = SceneManager.GetActiveScene();
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			Debug.LogWarning(Tag + "플레이 중에는 만들 수 없습니다. 플레이를 끄고 다시 누르세요.");
			return false;
		}

		if (PrefabStageUtility.GetCurrentPrefabStage() != null)
		{
			Debug.LogWarning(Tag + "프리팹 편집 중입니다. 씬으로 돌아와서 다시 누르세요.");
			return false;
		}

		if (!scene.IsValid() || !scene.isLoaded)
		{
			Debug.LogWarning(Tag + "열려 있는 활성 씬이 없습니다.");
			return false;
		}

		return true;
	}

	/// <summary>씬이 있는 폴더로 지역을 정한다(00_Hub, 01_Meadow, ...). _Test는 초원, 그 밖은 None.</summary>
	public static RoomArea DetectArea(Scene scene)
	{
		string path = (scene.path ?? string.Empty).Replace('\\', '/');
		if (path.Contains("/00_Hub/")) return RoomArea.Hub;
		if (path.Contains("/01_Meadow/") || path.Contains("/_Test/")) return RoomArea.Meadow;
		if (path.Contains("/02_Cave/")) return RoomArea.Cave;
		if (path.Contains("/03_PinkMountain/")) return RoomArea.PinkMountain;
		if (path.Contains("/04_Final/")) return RoomArea.Final;
		return RoomArea.None;
	}

	private static GameObject SpawnPrefab(string path, Place place)
	{
		GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
		if (prefab == null)
		{
			Debug.LogWarning(Tag + "프리팹을 찾지 못했습니다: " + path);
			return null;
		}

		GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
		Position(go, place);
		return go;
	}

	private static GameObject NewObject(string name, Place place)
	{
		GameObject go = new GameObject(name);
		SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
		Position(go, place);
		return go;
	}

	private static void Position(GameObject go, Place place)
	{
		go.transform.position = place.Position;
		if (place.Parent != null)
		{
			go.transform.SetParent(place.Parent, true);
		}

		GameObjectUtility.EnsureUniqueNameForSibling(go);
	}

	private static void SetInteractable(GameObject go)
	{
		int layer = LayerMask.NameToLayer(InteractableDefaults.LayerName);
		if (layer >= 0)
		{
			go.layer = layer;
		}
	}

	private static GameObject NewSpriteChild(GameObject parent, string name, string spritePath, int sortingOrder)
	{
		GameObject child = new GameObject(name);
		child.transform.SetParent(parent.transform, false);
		SpriteRenderer sr = child.AddComponent<SpriteRenderer>();
		sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
		sr.sortingOrder = sortingOrder;
		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		if (lit != null)
		{
			sr.sharedMaterial = lit;
		}

		return child;
	}

	private static GameObject NewStoryEvent(string name, Place place, StoryTrigger trigger, StoryOnce once, Vector2 triggerSize)
	{
		GameObject go = NewObject(name, place);
		BoxCollider2D box = go.AddComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = triggerSize;

		StoryEvent storyEvent = go.AddComponent<StoryEvent>();
		// Reset이 상호작용 레이어를 붙일 수 있으니 트리거에 맞게 다시 정한다: E로 시작하는 것만 Interactable이다.
		go.layer = 0;
		if (trigger == StoryTrigger.Interact)
		{
			SetInteractable(go);
		}

		SerializedObject so = new SerializedObject(storyEvent);
		SetEnum(so.FindProperty("trigger"), trigger.ToString());
		SetEnum(so.FindProperty("once"), once.ToString());
		so.ApplyModifiedPropertiesWithoutUndo();
		EnsurePersistentId(go);
		return go;
	}

	private static void AddDialogueStep(GameObject eventObject, string[] lines)
	{
		DialogueStep step = AddChildStep<DialogueStep>(eventObject, "Step_Dialogue");
		SerializedObject so = new SerializedObject(step);
		SetStrings(so.FindProperty("lines"), lines);
		so.ApplyModifiedPropertiesWithoutUndo();
	}

	private static T AddChildStep<T>(GameObject eventObject, string name) where T : StoryStep
	{
		GameObject child = new GameObject(name);
		child.transform.SetParent(eventObject.transform, false);
		return child.AddComponent<T>();
	}

	private static void EnsurePersistentId(GameObject go)
	{
		PersistentId id = go.GetComponent<PersistentId>();
		if (id == null)
		{
			id = go.AddComponent<PersistentId>();
		}

		SerializedObject so = new SerializedObject(id);
		SerializedProperty idProperty = so.FindProperty("id");
		if (string.IsNullOrEmpty(idProperty.stringValue))
		{
			idProperty.stringValue = Guid.NewGuid().ToString("N");
			so.ApplyModifiedPropertiesWithoutUndo();
		}
	}

	private static void SetEnum(SerializedProperty property, string valueName)
	{
		int index = Array.IndexOf(property.enumNames, valueName);
		if (index >= 0)
		{
			property.enumValueIndex = index;
		}
	}

	private static void SetStrings(SerializedProperty array, string[] values)
	{
		int count = values != null ? values.Length : 0;
		array.arraySize = count;
		for (int i = 0; i < count; i++)
		{
			array.GetArrayElementAtIndex(i).stringValue = values[i];
		}
	}

	/// <summary>save_{씬 이름}_{a, b, c, ...} 중 이 씬에서 아직 안 쓴 첫 ID.</summary>
	private static string NextSaveId(Scene scene, GameObject exclude)
	{
		var used = new HashSet<string>();
		foreach (RoomEntrance entrance in UnityEngine.Object.FindObjectsByType<RoomEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			if (entrance.gameObject.scene == scene && entrance.gameObject != exclude)
			{
				used.Add(entrance.EntranceId);
			}
		}

		// 저장하지 않은 새 씬은 이름이 비어 있다.
		string key = string.IsNullOrEmpty(scene.name) ? "room" : scene.name.ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
		for (char letter = 'a'; letter <= 'z'; letter++)
		{
			string id = "save_" + key + "_" + letter;
			if (!used.Contains(id))
			{
				return id;
			}
		}

		return "save_" + key + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
	}

	private static bool ExistsInScene<T>(Scene scene) where T : Component
	{
		foreach (T found in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			if (found.gameObject.scene == scene)
			{
				return true;
			}
		}

		return false;
	}

	private static bool HasSpawnPoint(Scene scene)
	{
		if (ExistsInScene<RoomEntrance>(scene))
		{
			return true;
		}

		foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			if (t.gameObject.scene == scene && t.CompareTag("PlayerStart"))
			{
				return true;
			}
		}

		return false;
	}

	private static void AddIfMissing<T>(Scene scene, string label, string prefabPath, Place origin, List<string> lines, string afterNote, Action<GameObject> adjust = null)
		where T : Component
	{
		if (ExistsInScene<T>(scene))
		{
			lines.Add("있음: " + label);
			return;
		}

		GameObject go = SpawnPrefab(prefabPath, origin);
		if (go == null)
		{
			lines.Add("실패: " + label + " 프리팹을 찾지 못했습니다.");
			return;
		}

		adjust?.Invoke(go);
		Undo.RegisterCreatedObjectUndo(go, "Corgi: " + label);
		lines.Add("추가: " + label + (string.IsNullOrEmpty(afterNote) ? string.Empty : " — " + afterNote));
	}

	// 새 방은 RootGrid와 타일맵을 (0, 0)에 둔다(타일 칸 좌표가 곧 월드 좌표). 프리팹 기본값은 오프셋이 있다.
	private static void ZeroGridOffset(GameObject grid)
	{
		grid.transform.position = Vector3.zero;
		PrefabUtility.RecordPrefabInstancePropertyModifications(grid.transform);
		foreach (Transform child in grid.transform)
		{
			child.localPosition = Vector3.zero;
			PrefabUtility.RecordPrefabInstancePropertyModifications(child);
		}
	}
}
#endif
