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
	// 퍼즐 장치는 출처로 나눈다: 탐험형 전환 중에 새로 만든 것 / 원래 있던 것을 고쳐서 탐험형 방에서 다르게 쓰는 것 / 원래 있던 그대로인 것.
	// "고쳐 쓰는 것"은 동작이나 쓰는 법이 바뀐 것만 넣는다(내부 정리만 한 것은 "기존 그대로"). 설명 끝에 바뀐 점을 적는다.
	public const string CategoryPuzzleNew = "퍼즐 장치 (새로 만든 것)";
	public const string CategoryPuzzleChanged = "퍼즐 장치 (기존을 고쳐 쓰는 것)";
	public const string CategoryPuzzleLegacy = "퍼즐 장치 (기존 그대로)";
	public const string CategoryDecor = "꾸미기";

	/// <summary>버튼을 보여 주는 순서.</summary>
	public static readonly string[] Categories =
	{
		CategoryRoom, CategoryDoor, CategoryDialogue, CategoryItem, CategoryCollect, CategoryHazard, CategoryColor,
		CategoryPuzzleNew, CategoryPuzzleChanged, CategoryPuzzleLegacy, CategoryDecor,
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
		Add(CategoryDoor, "열린 문 (OpenDoor)", "항상 열려 있는 방 연결문. 자식 Entrance의 Entrance Id는 {방 코드}_{다음 번호}(예: C05_4)로 자동으로 들어간다. RoomExit의 Target Scene과 Target Entrance Id(짝 문의 입구 ID)를 채운다. 바닥 윗면 + 1.5에 놓는다.", place => CreateDoor(place, "Doors/ClearDoor/OpenDoor.prefab"));
		Add(CategoryDoor, "조건부 문 (GatedDoor)", "플래그가 켜져야 열리는 문. 입구 ID는 열린 문처럼 자동으로 들어간다. Target Scene, Target Entrance Id, Required Flag Id(목록에서 선택), Locked Message를 채운다.", place => CreateDoor(place, "Doors/ClearDoor/GatedDoor.prefab"));
		Add(CategoryDoor, "열쇠 문 (KeyDoor)", "챕터 곳곳의 열쇠를 모두 모으면 열리는 문. 입구 ID는 열린 문처럼 자동으로 들어간다. Definition에 문 정의(Create/Corgi/Key Door)를 넣고 Target Scene, Target Entrance Id를 채운다. 바닥 윗면에 놓는다(2 x 3칸).", place => CreateDoor(place, "Doors/KeyDoor/KeyDoor.prefab"));
		Add(CategoryDoor, "봉화 문 (BeaconDoor)", "열쇠 문의 봉화판(분홍 산맥 정상). 열쇠 구멍 대신 돌 불그릇이 있고, 열쇠 대신 '아이템과 능력'의 문 봉화를 불꽃이나 빛으로 켜면 불그릇에 불꽃이 생긴다. Definition에 Style이 Beacon인 문 정의를 넣고 Target Scene, Target Entrance Id를 채운다. 입구 ID는 자동. 바닥 윗면에 놓는다(2 x 3칸).", place => CreateDoor(place, "Doors/KeyDoor/BeaconDoor.prefab"));
		Add(CategoryDoor, "가장자리 통로 (EdgeTrigger)", "닿으면 바로 다른 방으로 가는 통로(화면 가장자리용). Target Scene을 채운다.", CreateEdgePassage);
		Add(CategoryDoor, "세이브 포인트 (RoomSavePoint)", "E로 저장하는 곳(반짝임이 뜨고, 저장하면 \"진행 상황이 저장되었다\" 대화창). 저장하면 이 방의 부활 위치가 되고 색 번짐 횟수가 다시 찬다. 긴 방의 중간에도 놓는다. 입구 ID는 save_{씬}_{a,b,..}로 자동으로 정한다.", CreateSavePoint);

		// ---- 대사와 이벤트
		P(CategoryDialogue, "조사 오브젝트 (ExamineSpot)", "World/ExamineSpot/ExamineSpot.prefab", "E를 누르면 대사창이 뜬다. InteractionDialogue의 Lines를 채우고, 그림은 별도 SpriteRenderer 오브젝트로 둔다.");
		Add(CategoryDialogue, "힌트 쪽지 (종이비행기)", "바닥에 내려앉은 종이비행기. 반짝임이 뜨고, E를 누르면 대화창에 힌트가 뜬다(표지판과 달리 읽고 싶을 때만). InteractionDialogue의 Lines 둘째 줄부터 힌트를 적는다. 놓으면 칸 가운데, 아래 바닥 윗면에 붙는다.", CreateHintNote);
		Add(CategoryDialogue, "NPC 대화 (NpcDialogue)", "진행에 따라 말이 바뀌는 NPC. Speaker Name과 Stages를 채운다. 그림은 임시(곰돌이)다.", CreateNpc);
		P(CategoryDialogue, "표지판 (Sign)", "World/Sign/Sign.prefab", "가까이 가면 말풍선이 자동으로 뜬다. Sign/SignCanvas/Image/Text (TMP)의 글을 고친다.");
		Add(CategoryDialogue, "이벤트: E로 시작하는 대사", "StoryEvent(Interact) + 대사 단계. 단계를 더 붙여 순서 있는 사건으로 키운다.", CreateEventDialogue);
		Add(CategoryDialogue, "이벤트: 능력 획득 (E, 한 번만)", "StoryEvent(Interact, 영구) + 대사 + 능력 지급 단계. Ability Id를 고른다. 눈에 보이는 그림은 직접 붙인다.", CreateEventAbility);
		Add(CategoryDialogue, "이벤트: 들어가면 시작 (한 번만)", "StoryEvent(Enter, 영구) + 대사 단계. 트리거 크기를 맞춘다.", CreateEventEnter);

		// ---- 아이템과 능력
		P(CategoryItem, "능력 획득 오브젝트", "Abilities/Ability/AbilityPickup_GravityFlip.prefab", "닿으면 능력을 주고 영구히 사라진다. Ability Id를 고른다. 씬 이름을 정한 뒤에 쓴다.");
		P(CategoryItem, "반전 표시 (바닥)", "Abilities/GravityFlipPad/GravityFlipPad_Floor.prefab",
			"거꾸로 발바닥은 이 표시 안에 서서 E를 눌러 쓴다(평소 중력, 천장으로 뒤집힌다). 발판이 아니라 부딪히지 않는 구역이라 바닥 타일 위(같은 칸)에 겹쳐 놓는다(타일을 지우면 구멍이 된다). (x.5, 바닥 윗면 − 0.5)에 놓는다. 올라간 천장에는 내려올 천장 표시를 함께 놓는다.");
		P(CategoryItem, "반전 표시 (천장)", "Abilities/GravityFlipPad/GravityFlipPad_Ceiling.prefab",
			"뒤집혀 천장에 서 있을 때 이 표시 안에서 E를 누르면 바닥으로 돌아온다. 부딪히지 않는 구역이라 천장 타일 위(같은 칸)에 겹쳐 놓는다. (x.5, 천장 아랫면 + 0.5)에 놓는다.");
		P(CategoryItem, "문 열쇠 (KeyDoorKey)", "Doors/KeyDoor/KeyDoorKey.prefab", "열쇠 문의 열쇠. Door에 문 정의를, Key Number에 번호(1~열쇠 수, 겹치지 않게)를 넣는다. 얻으면 문이 있는 곳을 잠깐 보여 준다. 공중에 띄우면 Return Point를 바닥 위에 둔다.");
		P(CategoryItem, "문 봉화 (DoorBeacon)", "Doors/KeyDoor/DoorBeacon.prefab", "봉화 문의 열쇠를 맡는 봉화(돌기둥 위 금빛 왕관 그릇, 문의 불꽃 무늬). Key Door에 봉화 문 정의를, Key Number에 번호(1~봉화 수, 겹치지 않게)를 넣는다. 불꽃이나 빛이 닿으면 타오르고 문에 불꽃 표시가 생기는 것을 보여 준다(코기는 E로 못 켠다). 바닥 윗면에 놓는다(1.5칸 폭, 2.5칸 높이). 쇠창살이나 문을 여는 보통 봉화는 '퍼즐 장치'의 봉화.");
		P(CategoryItem, "매달린 문 봉화 (DoorBeacon_Hanging)", "Doors/KeyDoor/DoorBeacon_Hanging.prefab", "사슬에 매달린 문 봉화. Key Door와 Key Number는 위와 같다. 사슬은 그림 위 고리에서 Chain Length만큼 뻗으니 천장까지의 거리 − 0.97로 맞춘다. Lower Distance와 발판으로 내리는 것은 보통 매달린 봉화와 같다.");
		Add(CategoryItem, "키 아이템 (KeyItemPickup)", "재료, 열쇠 조각. 닿으면 Grant Flag를 켜고 영구히 사라진다. 그림은 임시다.", CreateKeyItem);
		Add(CategoryItem, "플래그 아이템 (FlagPickup)", "닿으면 영구히 사라지고 플래그를 켠다(문구 없음). 그림은 임시다.", CreateFlagPickup);
		Add(CategoryItem, "능력 봉인 구역", "트리거 안에서 능력(중력 반전, 번짐)을 못 쓴다. 퍼즐 방 보호용. 크기를 방에 맞춘다.", CreateAbilityBlockZone);
		P(CategoryItem, "챕터 끝 틈 (RiftPlug)", "World/Rift/RiftPlug.prefab", "슬라임이 막는 심상의 틈. Restored Flag Id를 지역에 맞게 바꾼다. 챕터 끝 방에 하나.");

		// ---- 수집: 잃어버린 주민 (프리팹은 메뉴 Corgi/Setup Lost Villagers가 만든다)
		foreach (LostVillagerSetup.Villager villager in LostVillagerSetup.Villagers)
		{
			P(CategoryCollect, villager.Name, LostVillagerSetup.LostPrefabRelative(villager),
				"맵 곳곳의 방에 놓는 원래 허브 마을의 주민. E로 말을 걸면 고맙다고 하고 마을로 돌아간다(" + villager.Flag + "). " +
				"주민마다 한 곳에만 놓는다. 루트가 발 위치라 바닥 윗면에 그대로 놓는다. 씬 이름을 정한 뒤에 놓는다.");
		}

		// ---- 위험물
		P(CategoryHazard, "전기벽 (ElectricBarrier)", "Hazards/ElectricWall/ElectricBarrier.prefab", "Length로 길이를 정한다. 상자로 막으면 뒤가 안전하다. 세로로 쓰려면 90도 회전.");
		P(CategoryHazard, "꺾이는 전기벽 (Path)", "Hazards/ElectricWall/ElectricBarrierPath.prefab", "ㄱ자, ㅁ자 전기벽. 점을 씬에서 끌어 옮긴다.");
		P(CategoryHazard, "전원 스위치 (PowerSwitch)", "Hazards/ElectricWall/PowerSwitch.prefab", "E로 켜고 끄는 레버. Targets에 전기벽, 톱날을 끌어 놓는다.");
		P(CategoryHazard, "가시덩굴 벽 (초원, ThornBarrier)", "Hazards/ThornBarrier/ThornBarrier.prefab", "초원용 전기벽. 동작은 전기벽과 같다(Length, 상자로 막기, 전원). 세로로 쓰려면 90도 회전.");
		P(CategoryHazard, "나무 레버 (초원, WoodLever)", "Hazards/ThornBarrier/WoodLever.prefab", "초원용 전원 스위치. E로 켜고 끈다. Targets에 가시덩굴 벽, 톱날(가시 열매)을 끌어 놓는다.");
		P(CategoryHazard, "톱날 (초원, 가시 열매)", "Hazards/RailSaw/RailSaw_Meadow.prefab", "레일 톱날(가시 열매 그림, 지름 1.5칸이라 점프로 넘는다). 상자가 막으면 멈춘다. 바닥에 올리려면 중심을 바닥 윗면 + 0.75에 둔다.");
		P(CategoryHazard, "톱날 (동굴)", "Hazards/RailSaw/RailSaw_Cave.prefab", "레일 톱날(동굴 그림). 지름 3칸이라 점프로 못 넘고 면에 판 1칸 홈에 숨어 피한다. 중심을 바닥 윗면 + 1.5(천장은 − 1.5)에 둔다.");
		P(CategoryHazard, "톱날 (산맥)", "Hazards/RailSaw/RailSaw_Mountain.prefab", "레일 톱날(분홍 산맥 그림). 동굴 톱날과 같은 크기(지름 3칸, 중심은 면 ± 1.5).");
		P(CategoryHazard, "경로 톱날 (초원)", "Hazards/RailSaw/path/RailSawPath_Meadow.prefab", "꺾이는 경로 톱날(ㅁ자 예시). 건널 수 있는 틈이 생길 수 있으니 막는 용도로는 직선 레일을 권한다.");
		P(CategoryHazard, "경로 톱날 (동굴)", "Hazards/RailSaw/path/RailSawPath_Cave.prefab", "꺾이는 경로 톱날(동굴 그림).");
		P(CategoryHazard, "경로 톱날 (산맥)", "Hazards/RailSaw/path/RailSawPath_Mountain.prefab", "꺾이는 경로 톱날(산맥 그림).");
		P(CategoryHazard, "균열 바닥 (CrumblingFloor)", "Puzzle/CrumblingFloor/CrumblingFloor.prefab", "올라서면 0.5초 뒤 무너진다. Width로 폭. 홀수 폭은 칸 중심(x.5), 짝수 폭은 칸 경계에 놓는다.");
		P(CategoryHazard, "쿵쿵이 (Crusher)", "Hazards/GravityCrusher/Crusher.prefab", "코기를 감지하면 중력 방향으로 내리찍는다(기존).");
		P(CategoryHazard, "바위 스포너 (RockSpawner)", "Hazards/Rock/RockSpawner.prefab", "트리거에 들어가면 바위를 굴린다(기존).");
		P(CategoryHazard, "불꽃 (VolcanoFlame)", "Hazards/FireBall/VolcanoFlame.prefab", "지형과 상자의 겉면을 따라 도는 불꽃. 닿으면 죽는다. 닿을 때마다 레버(PowerSwitch, 쇠창살 레버)를 켜고 끄고(박자 장치), 봉화를 켠다. 떠 있는 바위(다른 지형에서 2칸 이상)에 놓는다: 바닥과 이어진 겉면은 방 전체를 돈다. 바위 윗면 + 0.5에 놓으면 윗면을 따라 시계 방향으로 돈다. 띠는 바위에서 1칸.");
		P(CategoryHazard, "구형 전기벽 (ElectricWall)", "Hazards/ElectricWall/ElectricWall.prefab", "구형. 새 방에서는 위의 전기벽(ElectricBarrier)을 쓴다.");

		// ---- 색 번짐 사물
		P(CategoryColor, "색 발판 (ColorPlatform)", "Puzzle/ColorProps/ColorPlatform.prefab", "평소엔 보이지 않고 지나가며, 색이 닿으면 나타나 밟을 수 있다.");
		P(CategoryColor, "색 발판 (동굴, ColorPlatform_Cave)", "Puzzle/ColorProps/ColorPlatform_Cave.prefab", "동굴 그림(청록 광석이 박힌 암반)의 색 발판. 동작과 크기(3 x 1)는 색 발판과 같다.");
		P(CategoryColor, "회색 벽 (GrayWall)", "Puzzle/ColorProps/GrayWall.prefab", "평소엔 단단한 벽이고, 색이 닿으면 완전히 사라진다.");
		P(CategoryColor, "색 수정 (ColorCrystal)", "Puzzle/ColorProps/ColorCrystal.prefab", "번짐을 0.4초 받으면 켜져서 Targets에 신호를 보낸다. 기본 Hold(닿는 동안만), 켜 둘 장치만 Latch. Invert Signal.");
		P(CategoryColor, "전원 문 (PoweredGate)", "Puzzle/ColorProps/PoweredGate.prefab", "수정이 빛나는 동안만 열린다(수정은 문에서 4.9칸 안에). Start Powered를 끈다.");
		P(CategoryColor, "이동 발판 (PoweredMover)", "Puzzle/ColorProps/PoweredMover.prefab", "수정이 켠 동안 왕복한다. Start Powered를 끈다.");
		P(CategoryColor, "꽃 점프대 (ColorBouncePad)", "Puzzle/ColorProps/ColorBouncePad.prefab", "색이 닿으면 피어난다. 위에 점프로 올라서면 약 3.3칸 높이로 튕긴다.");
		P(CategoryColor, "색 조명 (ColorLamp)", "Puzzle/ColorProps/ColorLamp.prefab", "색이 닿으면 서서히 켜지는 조명.");

		// ---- 퍼즐 장치 (새로 만든 것)
		P(CategoryPuzzleNew, "엘리베이터 (Elevator)", "Puzzle/Elevator/Elevator.prefab", "레버를 당긴 뒤에는 올라서기만 하면 반대쪽 층으로 간다. 루트를 통로 가운데(x.5), 아래층 바닥 윗면에 놓고 Travel Height = 위층 − 아래층 높이. 아래층에 폭 3, 깊이 1 홈, 위층에 폭 3 구멍을 낸다.");
		P(CategoryPuzzleNew, "엘리베이터 레버", "Puzzle/Elevator/ElevatorLever.prefab", "한 번만 당기는 레버. Targets에 엘리베이터를 끌어 놓는다. 영구로 남기려면 On Flag Id를 채운다. 바닥 윗면 + 1에 놓는다(2칸 높이).");
		P(CategoryPuzzleNew, "쇠창살 문 (IronGate)", "Puzzle/IronGate/IronGate.prefab", "레버를 당기면 창살이 천장 덮개 속으로 올라가 열리고, 다시 당기면 쾅 닫힌다. 닫혀 있으면 코기, 상자, 레이저를 막는다. 루트를 통로 칸 가운데(x.5), 바닥 윗면에 놓고 Height = 천장까지의 높이.");
		P(CategoryPuzzleNew, "쇠창살 문 레버", "Puzzle/IronGate/IronGateLever.prefab", "당길 때마다 문을 열고 닫는 레버. Targets에 쇠창살 문을 끌어 놓는다. 열린 채로 두려면 One Way를 켠다. 바닥 윗면 + 1에 놓는다(2칸 높이).");
		P(CategoryPuzzleNew, "빛 대포 (LightEmitter)", "Puzzle/LightBeam/LightEmitter.prefab", "전원이 들어온 동안 오른쪽(회전으로 방향을 정함)으로 금색 빛줄기를 쏜다. 1칸 단단한 블록이라 벽이나 천장에 붙인다. 레버나 발판(Power While Pressed)의 Targets에 넣어 켜고, 연결하지 않으면 Start Powered대로 계속 쏜다. 빛줄기는 코기를 다치게 하지 않고, 지형·상자·쇠창살·회색 벽·나타난 색 발판에서 멈추며 표지판 같은 트리거는 지나간다.");
		P(CategoryPuzzleNew, "빛 받이 (LightReceiver)", "Puzzle/LightBeam/LightReceiver.prefab", "빛줄기가 닿는 동안 Targets(문, 쇠창살, 엘리베이터, 이동 발판, 전기벽)에 전원을 넣는다. Latch면 한 번 닿은 뒤 계속 켜진다(방 기억). Invert Signal이면 닿는 동안 대상을 끈다. 1칸 단단한 블록.");
		P(CategoryPuzzleNew, "회전 거울 (RotatingMirror)", "Puzzle/LightBeam/RotatingMirror.prefab", "빛줄기를 직각으로 꺾는 양면 거울(1칸 트리거, 코기와 상자는 지나간다). E로 90도씩 돌린다(Player Can Rotate). 불꽃이 지나가면 돌고(Fire Rotates), 레버나 발판의 Targets에 넣으면 전원이 들어온 동안 반대 모양이다. 모양은 LaserMirror의 Slash('/': 오른쪽으로 오던 빛이 위로). 손으로 돌린 것은 방 기억.");
		P(CategoryPuzzleNew, "거울 상자 (반전 따름)", "Puzzle/LightBeam/MirrorCube_Follow.prefab", "양면 거울을 단 상자(반전을 따르는 상자의 변형). 밀어서 빛을 꺾는 자리를 정한다. 모양은 LaserMirror의 Slash(끄면 '\\', 거울판 MirrorPlate를 -90도로). 쿵쿵이를 막고 불꽃이 겉면을 타는 것은 다른 상자와 같다.");
		P(CategoryPuzzleNew, "거울 상자 (반전 무시)", "Puzzle/LightBeam/MirrorCube_Fixed.prefab", "양면 거울을 단 상자(반전을 따르지 않는 상자의 변형). 나머지는 위 거울 상자와 같다.");
		P(CategoryPuzzleNew, "봉화 (Beacon)", "Puzzle/LightBeam/Beacon.prefab", "불꽃이나 빛줄기가 닿으면 타오르고 Lit Flag Id를 켠다(영구). Targets에 쇠창살이나 문을 넣으면 함께 열린다. 코기는 E로 켤 수 없다(살펴보면 안내 문구). 바닥 윗면에 놓는다. 봉화 문의 열쇠로는 '아이템과 능력'의 문 봉화를 쓴다.");
		P(CategoryPuzzleNew, "매달린 봉화 (Beacon_Hanging)", "Puzzle/LightBeam/Beacon_Hanging.prefab", "사슬에 매달린 봉화. Lower Distance를 주고 발판이나 레버의 Targets에 넣으면 전원이 들어온 동안 그만큼 내려온다(불꽃 길까지 내리는 장치). Chain Length로 사슬을 천장까지 늘인다.");
		Add(CategoryPuzzleNew, "발판 스위치 (PressurePlate)", "상자(기본은 코기도)가 올라가 있는 동안만 눌려 Targets에 신호를 보낸다. 기본은 눌린 동안 대상의 전원을 끈다(톱날, 전기벽, 가시덩굴, 쿵쿵이가 멈춤). 문이나 쇠창살을 여는 데 쓰려면 Power While Pressed를 켠다. 상자만 누르게 하려면 Player Can Press를 끈다. 폭 2칸, 충돌체 없음. 놓으면 x를 정수(두 칸의 경계)로 맞추고 Scene 뷰 가운데 바로 아래 바닥 윗면에 붙는다(바닥이 없으면 그 자리). 천장에는 직접 180도 돌려 놓는다.", CreatePressurePlate);

		// ---- 퍼즐 장치 (기존을 고쳐 쓰는 것)
		P(CategoryPuzzleChanged, "상자 (중력 반전 영향 받음)", "Puzzle/Cube/inverseOnCube.prefab", "밀 수 있는 상자. 평소엔 X 고정이라 안 밀린다. 바뀐 점: 탐험형 방에서는 구멍이 열렸을 때뿐 아니라 색 번짐 반경 안에서도 밀리고, 0.3칸 이하의 낮은 턱은 저절로 올라간다.");
		P(CategoryPuzzleChanged, "상자 (반전 무시)", "Puzzle/Cube/InverseOffcube.prefab", "중력이 뒤집혀도 안 뒤집히는 상자. 바뀐 점은 위 상자와 같다(번짐 반경 안에서 밀림, 낮은 턱 보정).");
		P(CategoryPuzzleChanged, "구멍 (FloatingSwitch)", "Puzzle/Switch/FloatingSwitch.prefab", "40초 구멍. 바뀐 점: Required Flag Id(companion_slime_joined를 넣는다)가 켜져야 눌리고, 누르면 어깨의 슬라임이 날아가 막는다. 기존 맵을 복제한 퍼즐 방에서만 쓴다(새 방의 챕터 끝 틈은 '아이템과 능력'의 RiftPlug). 40초 값은 바꾸지 않는다.");
		P(CategoryPuzzleChanged, "열쇠 문 (ClearDoor)", "Doors/ClearDoor/ClearDoor.prefab", "옛 열쇠(DoorKey)를 모으면 열리는 문. 바뀐 점: 다음 씬으로 넘기는 대신 PuzzleRoomLink를 붙여 퍼즐 방의 보상 문으로 쓴다(풀면 puzzle_{씬}_solved가 켜져 다시 와도 열려 있다). Next Scene Name은 비워 둔다. 챕터 열쇠 문은 '문과 이동'의 KeyDoor.");

		// ---- 퍼즐 장치 (기존 그대로)
		for (int width = 1; width <= 7; width++)
		{
			P(CategoryPuzzleLegacy, "일방향 발판 폭 " + width, "Puzzle/platform/platform" + width + ".prefab", "아래에서는 통과하고 위에서 착지한다. S로 내려간다. platform3은 윗면 = 루트 y + 0.23.");
		}

		P(CategoryPuzzleLegacy, "중력 스위치", "Puzzle/Switch/InverseSwitch.prefab", "중력 방향을 바꾸는 스위치.");
		P(CategoryPuzzleLegacy, "중력 스위치 (천장용)", "Puzzle/Switch/Inverted Inverse Switch.prefab", "천장에 붙이는 중력 스위치.");
		P(CategoryPuzzleLegacy, "컨베이어 (Belt)", "Puzzle/Belt/Belt.prefab", "코기와 상자를 옮긴다. 방향은 놓고 플레이로 확인한다.");
		P(CategoryPuzzleLegacy, "왕복 블록 (MovingBlockSet)", "Puzzle/MovingBlock/MovingBlockSet.prefab", "StartPoint~EndPoint 사이를 계속 왕복한다. 스위치로 끌 수 없다.");
		P(CategoryPuzzleLegacy, "포탈 쌍 (PortalGroup)", "Puzzle/Teleport/이걸사용/PortalGroup.prefab", "파랑 ↔ 주황 한 쌍.");
		P(CategoryPuzzleLegacy, "레이저 + 스위치", "Hazards/PowerSupply/Lazer/이걸 사용/LaserGroup.prefab", "바닥 스위치를 밟으면 레이저가 켜진다. 옛 반중력 스위치용이라 새 방에서는 '새로 만든 것'의 빛 대포와 빛 받이를 쓴다.");
		P(CategoryPuzzleLegacy, "거울 + 버튼", "Hazards/PowerSupply/Mirror/MirrorGroup.prefab", "버튼을 밟으면 거울이 돈다.");
		P(CategoryPuzzleLegacy, "열쇠 (DoorKey)", "Doors/Key/DoorKey.prefab", "옛 열쇠. 열쇠 문(ClearDoor, '기존을 고쳐 쓰는 것' 칸)이 개수를 센다. 방에 다시 들어오면 처음 자리로 돌아온다.");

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

	/// <summary>문 프리팹을 놓고 자식 Entrance에 이 방의 다음 문 입구 ID({방 코드}_{번호})를 넣는다.</summary>
	private static GameObject CreateDoor(Place place, string path)
	{
		GameObject go = SpawnPrefab(PrefabRoot + path, place);
		if (go == null)
		{
			return null;
		}

		RoomEntrance entrance = go.GetComponentInChildren<RoomEntrance>(true);
		if (entrance == null)
		{
			Debug.LogWarning(Tag + go.name + "에 Entrance(RoomEntrance)가 없어 입구 ID를 넣지 못했습니다.");
			return go;
		}

		string id = NextDoorId(go.scene, go);
		SerializedObject so = new SerializedObject(entrance);
		so.FindProperty("entranceId").stringValue = id;
		so.ApplyModifiedPropertiesWithoutUndo();
		Debug.Log(Tag + go.name + "의 입구 ID: " + id + " (짝 문의 Target Entrance Id에 이 값을 적는다)", go);
		return go;
	}

	/// <summary>
	/// 힌트 쪽지(종이비행기, progress.md 3-90장). 칸 가운데(x.5)에 맞추고 바로 아래 지형 타일의 윗면에 내려놓는다(그림 피벗이 바닥 가운데).
	/// 바닥을 못 찾으면 놓는 자리 그대로 둔다. 프리팹이 없으면 메뉴 Corgi/Setup Hint Note로 먼저 만든다.
	/// </summary>
	private static GameObject CreateHintNote(Place place)
	{
		if (AssetDatabase.LoadAssetAtPath<GameObject>(HintNoteSetup.PrefabPath) == null)
		{
			HintNoteSetup.Setup();
		}

		Vector3 position = place.Position;
		position.x = Mathf.Floor(position.x) + 0.5f;
		bool onFloor = TryFindFloorTop(position.x - 0.5f, position.y, out float floorTop);
		if (onFloor)
		{
			position.y = floorTop;
		}

		GameObject go = SpawnPrefab(HintNoteSetup.PrefabPath, new Place { Position = position, Parent = place.Parent });
		if (go != null)
		{
			Debug.Log(Tag + (onFloor
				? $"힌트 쪽지를 바닥 윗면 ({position.x}, {position.y})에 놓았습니다. InteractionDialogue의 Lines 둘째 줄부터 힌트를 적으세요."
				: $"힌트 쪽지: 아래에서 바닥을 찾지 못해 ({position.x}, {position.y})에 놓았습니다. 바닥 윗면으로 옮기세요."), go);
		}

		return go;
	}

	// 세이브 포인트는 E로만 저장한다(반짝임과 저장 대화창은 RoomSavePoint가 스스로 띄운다). 닿으면 켜지던 체크포인트(RoomCheckpoint)는 더 붙이지 않는다(progress.md 3-89장).
	private static GameObject CreateSavePoint(Place place)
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

	/// <summary>
	/// 발판 스위치. 판은 폭 2칸이라 x를 정수(두 칸의 경계)로 맞추고, 놓는 자리 바로 아래 지형 타일의 윗면에 붙인다
	/// (판이 덮는 두 칸 중 한쪽이라도 아래가 막혀 있으면 바닥으로 친다. 시작 자리가 바닥 타일 속이면 3칸 안의 윗면, 더 두꺼운 벽 속이면 벽 밖으로 내려간 뒤 찾는다).
	/// 바닥을 못 찾으면(아래 30칸 안에 없음) 0.5칸 단위 자리 그대로 둔다.
	/// </summary>
	private static GameObject CreatePressurePlate(Place place)
	{
		Vector3 position = place.Position;
		position.x = Mathf.Round(position.x);
		bool onFloor = TryFindFloorTop(position.x, position.y, out float floorTop);
		if (onFloor)
		{
			position.y = floorTop;
		}

		GameObject go = SpawnPrefab(PrefabRoot + "Puzzle/PressurePlate/PressurePlate.prefab", new Place { Position = position, Parent = place.Parent });
		if (go != null)
		{
			Debug.Log(Tag + (onFloor
				? $"발판 스위치를 바닥 윗면 ({position.x}, {position.y})에 놓았습니다. Targets에 멈출 장애물을 끌어 놓으세요."
				: $"발판 스위치: 아래에서 바닥을 찾지 못해 ({position.x}, {position.y})에 놓았습니다. 바닥 윗면으로 옮기세요."), go);
		}

		return go;
	}

	/// <summary>
	/// 정수 x(두 칸의 경계) 바로 아래, 활성 씬의 충돌 타일맵(트리거가 아닌 TilemapCollider2D)에서 바닥 윗면을 찾는다.
	/// 판이 덮는 왼쪽 칸(x−1)과 오른쪽 칸(x) 중 하나라도 타일이 있으면 막힌 칸으로 친다.
	/// </summary>
	private static bool TryFindFloorTop(float x, float y, out float floorTop)
	{
		floorTop = y;
		var maps = new List<UnityEngine.Tilemaps.Tilemap>();
		foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
		{
			foreach (UnityEngine.Tilemaps.TilemapCollider2D col in root.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapCollider2D>(true))
			{
				if (!col.isTrigger && col.TryGetComponent(out UnityEngine.Tilemaps.Tilemap map))
				{
					maps.Add(map);
				}
			}
		}

		if (maps.Count == 0)
		{
			return false;
		}

		UnityEngine.Tilemaps.Tilemap reference = maps[0];
		Vector3Int start = reference.WorldToCell(new Vector3(x + 0.5f, y + 0.01f, 0f));   // 오른쪽 칸
		bool Solid(int cy)
		{
			foreach (UnityEngine.Tilemaps.Tilemap map in maps)
			{
				if (map.HasTile(new Vector3Int(start.x, cy, 0)) || map.HasTile(new Vector3Int(start.x - 1, cy, 0)))
				{
					return true;
				}
			}

			return false;
		}

		int cell = start.y;
		int limit = cell - 30;
		if (Solid(cell))
		{
			// 바닥 타일 속에서 시작했으면(바닥선을 보며 놓을 때) 3칸 안의 윗면에 놓는다.
			int up = cell;
			while (up < cell + 3 && Solid(up))
			{
				up++;
			}

			if (!Solid(up))
			{
				floorTop = reference.CellToWorld(new Vector3Int(start.x, up, 0)).y;
				return true;
			}

			// 두꺼운 벽이나 천장 덩어리 속이면 그 밖으로 내려간 뒤 아래 바닥을 찾는다.
			while (cell > limit && Solid(cell))
			{
				cell--;
			}
		}

		while (cell > limit && !Solid(cell - 1))
		{
			cell--;
		}

		if (cell <= limit)
		{
			return false;
		}

		floorTop = reference.CellToWorld(new Vector3Int(start.x, cell, 0)).y;
		return true;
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

	/// <summary>
	/// 문 입구 ID의 방 코드. 씬 이름에서 지역 이름(첫 '_' 앞)을 뺀 부분이다(Meadow_C05 → C05). '_'가 없으면 씬 이름 그대로.
	/// 공백과 '-'는 '_'로 바꾼다. 저장하지 않은 새 씬은 이름이 비어 있어 "Room"을 쓴다.
	/// </summary>
	private static string DoorRoomCode(string sceneName)
	{
		if (string.IsNullOrEmpty(sceneName))
		{
			return "Room";
		}

		int underscore = sceneName.IndexOf('_');
		string code = underscore >= 0 && underscore < sceneName.Length - 1 ? sceneName.Substring(underscore + 1) : sceneName;
		return code.Replace(' ', '_').Replace('-', '_');
	}

	/// <summary>
	/// {방 코드}_{번호} 중 이 씬의 다음 번호(이미 쓴 가장 큰 번호 + 1). 지운 문의 번호는 다시 쓰지 않는다(다른 방의 문이 아직 그 ID를 가리키고 있을 수 있다).
	/// 번호 규칙은 level-design-guide.md "문과 입구"(progress.md 3-63장).
	/// </summary>
	private static string NextDoorId(Scene scene, GameObject exclude)
	{
		string prefix = DoorRoomCode(scene.name) + "_";
		int max = 0;
		foreach (RoomEntrance entrance in UnityEngine.Object.FindObjectsByType<RoomEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
		{
			if (entrance.gameObject.scene != scene || entrance.transform.IsChildOf(exclude.transform))
			{
				continue;
			}

			string id = entrance.EntranceId;
			if (id != null && id.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(id.Substring(prefix.Length), out int number) && number > max)
			{
				max = number;
			}
		}

		return prefix + (max + 1);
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
