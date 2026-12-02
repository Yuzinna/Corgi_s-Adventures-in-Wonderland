using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

/// <summary>
/// 방의 "틀"을 만드는 에디터 도구. 연결된 방, 문과 입구, 진행 장치(열쇠 문, 지름길, 엘리베이터), 조명, 체크포인트, 지형의 큰 모양만 만든다.
/// 퍼즐과 위험물은 채우지 않는다(방마다 Slots 그룹에 SLOT_* 빈 오브젝트로 자리만 표시한다).
/// 처음에는 동굴(챕터 2) 전용이었고, 지금은 지역(RoomArea)마다 폴더, 지형 타일, 배경, 조명을 골라 다른 지역의 방도 만든다
/// (<see cref="BuildRoom(RoomArea, string, Action{IRoomScaffold})"/>, 다른 챕터의 방 목록은 ChapterSkeletons).
///
/// 동굴 챕터 구조(수직 우물형, progress.md 3-64장): 입구(C01)에서 균열 바닥으로 떨어져 들어가 거리(C02) → 광장(C03)으로 내려가고,
/// 광장에 흩어진 재료 방(P01~P03)의 열쇠 3개로 오두막 열쇠 문을 열어 갱도(C04) → 우물 바닥(C05)까지 내려간다.
/// 광장의 빗장과 우물 바닥의 승강기가 입구(C01)로 돌아오는 두 지름길이다. 문의 입구 ID는 "{방 코드}_{번호}"이고 문마다 짝 문의 ID를 적는다.
///
/// 메뉴
/// - Tools/Corgi/Cave/Build Chapter Frame : 동굴 방 10개(<see cref="CaveRoomNames"/>)를 만든다.
///   이미 있는 씬은 덮어쓰지 않고 건너뛴다. 예외: 루트에 PlaceholderRoom이 있는 임시 방(문 하나짜리)이면 교체한다.
///   (파일 내용만 바꾸고 .meta를 유지하므로 빌드 설정과 다른 방에서 오는 문 연결이 그대로 유효하다.)
/// - Tools/Corgi/Cave/New Cave Room... : 이름, 크기, 좌우 문 대상을 정해 같은 구조의 빈 방 하나를 만든다.
/// - Tools/Corgi/Cave/Make RiftPlug Prefab : Meadow_Rift의 틈을 복제해 재사용 프리팹(World/Rift/RiftPlug)으로 만든다.
/// - 메뉴 없음: <see cref="RebuildRoom"/>, <see cref="RebuildChapterFrame"/>은 이미 있는 동굴 방을 이 틀로 덮어쓴다.
///   손으로 고친 방의 내용이 모두 사라지므로 일부러 메뉴에 두지 않는다.
///
/// 방 구조: {씬 이름}Root 아래에 Doors, Checkpoints, Signs, Decor, Lights, Hazards, Puzzle, Slots 그룹과 RoomInfo가 있다.
/// 좌표: 방 안쪽이 x 0..W-1, y 0..H-1이고 바닥 윗면이 y=0이다(벽과 바닥은 두께 3). 지형은 RootGrid/WallTilemap에 RetroCave 룰 타일로 칠한다.
/// 씬 파일은 Template.unity를 복사해 만든다(기존 방과 같은 방식).
/// </summary>
public static partial class CaveRoomScaffold
{
	private const string Tag = "[CaveRoomScaffold] ";

	private const string TemplatePath = "Assets/00_Scenes/template/Template.unity";
	private const string CaveFolder = "Assets/00_Scenes/World/02_Cave";
	private const string MeadowRiftScene = "Assets/00_Scenes/World/01_Meadow/Meadow_Rift.unity";
	private const string RuleTilePath = "Assets/02_Resources/Tilemap/RetroCave/RetroCave_rules_0.asset";

	private const string PrefabRoot = "Assets/04_Prefabs/Prefabs/";
	private const string OpenDoorPath = PrefabRoot + "Doors/ClearDoor/OpenDoor.prefab";
	private const string GatedDoorPath = PrefabRoot + "Doors/ClearDoor/GatedDoor.prefab";
	private const string KeyDoorPath = PrefabRoot + "Doors/KeyDoor/KeyDoor.prefab";
	private const string KeyDoorKeyPath = PrefabRoot + "Doors/KeyDoor/KeyDoorKey.prefab";
	private const string KeyDoorDefinitionFolder = PrefabRoot + "Doors/KeyDoor/Definitions";
	private const string CaveHutDefinitionPath = KeyDoorDefinitionFolder + "/KeyDoor_CaveHut.asset";
	private const string SavePointPath = PrefabRoot + "World/SavePoint/RoomSavePoint.prefab";
	private const string SignPath = PrefabRoot + "World/Sign/Sign.prefab";
	private const string TorchPath = PrefabRoot + "World/Torch/Torch.prefab";
	private const string MineralPath = PrefabRoot + "World/MineralLight/Mineral.prefab";
	private const string BackgroundPath = PrefabRoot + "World/Backgrounds/cave/CaveBackground.prefab";
	private const string PlayerStartPath = PrefabRoot + "Characters/PlayerStart.prefab";
	private const string LeverPath = PrefabRoot + "Puzzle/Elevator/ElevatorLever.prefab";
	private const string ElevatorPath = PrefabRoot + "Puzzle/Elevator/Elevator.prefab";
	private const string IronGatePath = PrefabRoot + "Puzzle/IronGate/IronGate.prefab";
	private const string IronGateLeverPath = PrefabRoot + "Puzzle/IronGate/IronGateLever.prefab";
	private const string CrumblingFloorPath = PrefabRoot + "Puzzle/CrumblingFloor/CrumblingFloor.prefab";
	private const string FlipPadFloorPath = PrefabRoot + "Abilities/GravityFlipPad/GravityFlipPad_Floor.prefab";
	private const string FlipPadCeilingPath = PrefabRoot + "Abilities/GravityFlipPad/GravityFlipPad_Ceiling.prefab";
	private const string FollowCubePath = PrefabRoot + "Puzzle/Cube/inverseOnCube.prefab";
	private const string FixedCubePath = PrefabRoot + "Puzzle/Cube/InverseOffcube.prefab";
	private const string BarrierPath = PrefabRoot + "Hazards/ElectricWall/ElectricBarrier.prefab";
	private const string ThornBarrierPath = PrefabRoot + "Hazards/ThornBarrier/ThornBarrier.prefab";
	private const string PowerSwitchPath = PrefabRoot + "Hazards/ElectricWall/PowerSwitch.prefab";
	private const string WoodLeverPath = PrefabRoot + "Hazards/ThornBarrier/WoodLever.prefab";
	private const string SignFontGuid = "f2e5f2f0749a4d74db0b7819a1ac266c"; // 표지판 글꼴(GalmuriMono9 SDF)
	private const string CaveSawPath = PrefabRoot + "Hazards/RailSaw/RailSaw_Cave.prefab";
	private const string MountainSawPath = PrefabRoot + "Hazards/RailSaw/RailSaw_Mountain.prefab";
	private const string ColorPlatformPath = PrefabRoot + "Puzzle/ColorProps/ColorPlatform.prefab";
	private const string CaveColorPlatformPath = PrefabRoot + "Puzzle/ColorProps/ColorPlatform_Cave.prefab";
	private const string GrayWallPath = PrefabRoot + "Puzzle/ColorProps/GrayWall.prefab";
	private const string ColorCrystalPath = PrefabRoot + "Puzzle/ColorProps/ColorCrystal.prefab";
	private const string PoweredGatePath = PrefabRoot + "Puzzle/ColorProps/PoweredGate.prefab";
	private const string PoweredMoverPath = PrefabRoot + "Puzzle/ColorProps/PoweredMover.prefab";
	private const string BouncePadPath = PrefabRoot + "Puzzle/ColorProps/ColorBouncePad.prefab";
	private const string CrusherPath = PrefabRoot + "Hazards/GravityCrusher/Crusher.prefab";
	private const string FireballPath = PrefabRoot + "Hazards/FireBall/VolcanoFlame.prefab";
	private const string PressurePlatePath = PrefabRoot + "Puzzle/PressurePlate/PressurePlate.prefab";
	private const string LavaTilePath = "Assets/02_Resources/Tilemap/Lava/LavaPool.asset";
	private const string RiftPlugFolder = PrefabRoot + "World/Rift";
	private const string RiftPlugPath = RiftPlugFolder + "/RiftPlug.prefab";

	// 임시 그림(전용 그림이 생기면 교체한다).
	private const string HutSprite = "Assets/02_Resources/Sprites/Props/HubProps/hut_a.png";
	private const string NpcSprite = "Assets/02_Resources/Sprites/Props/HubProps/flashlight.png";
	private const string LatchSprite = "Assets/02_Resources/Sprites/Props/TutorialProps/crate.png";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

	private const int WallThickness = 3;

	// 동굴 방의 전역 조명. 튜토리얼 2(Meadow_Start 2)의 동굴 복도와 같은 어둡기다. 횃불과 광석 둘레만 원래 밝기가 된다(progress.md 3-43장).
	private const float DarkGlobalLight = 0.4f;

	/// <summary>동굴 챕터의 방. Build Chapter Frame과 RebuildChapterFrame이 이 순서로 만든다.</summary>
	public static readonly string[] CaveRoomNames =
	{
		"Cave_C01", "Cave_C02", "Cave_C03", "Cave_C04", "Cave_C05",
		"Cave_P01", "Cave_P02", "Cave_P03", "Cave_Ability", "Cave_Rift",
	};

	/// <summary>지역마다 다른 것: 씬 폴더, 지형 룰 타일, 배경 프리팹, 전역 조명(null이면 템플릿 값 그대로).</summary>
	private sealed class RoomStyle
	{
		public RoomArea Area;
		public string Folder;
		public string TilePath;
		public string BackgroundPath;
		public float? GlobalLight;
		public bool CaveBackground;
	}

	private static readonly RoomStyle CaveStyle = new RoomStyle
	{
		Area = RoomArea.Cave,
		Folder = CaveFolder,
		TilePath = RuleTilePath,
		BackgroundPath = BackgroundPath,
		GlobalLight = DarkGlobalLight,
		CaveBackground = true,
	};

	private static RoomStyle StyleFor(RoomArea area)
	{
		switch (area)
		{
			case RoomArea.Cave:
				return CaveStyle;
			case RoomArea.Meadow:
				return new RoomStyle { Area = area, Folder = "Assets/00_Scenes/World/01_Meadow", TilePath = "Assets/02_Resources/Tilemap/Meadow/MeadowGrass.asset", BackgroundPath = PrefabRoot + "World/Backgrounds/RetroForestBackground.prefab" };
			case RoomArea.PinkMountain:
				return new RoomStyle { Area = area, Folder = "Assets/00_Scenes/World/03_PinkMountain", TilePath = "Assets/02_Resources/Tilemap/PinkMountain/PinkRock.asset", BackgroundPath = PrefabRoot + "World/Backgrounds/RetroMountainsBackground.prefab" };
			case RoomArea.Final:
				return new RoomStyle { Area = area, Folder = "Assets/00_Scenes/World/04_Final", TilePath = "Assets/02_Resources/Tilemap/Meadow/MeadowStone.asset", BackgroundPath = PrefabRoot + "World/Backgrounds/RetroCloudsBackground.prefab" };
			default:
				throw new ArgumentException("방 틀을 만들 수 없는 지역: " + area);
		}
	}

	/// <summary>
	/// 다른 에디터 도구(ChapterSkeletons)가 방을 짜는 데 쓰는 입구. 좌표는 방 안쪽 기준(바닥 윗면 y=0, 안쪽 x 0..W-1).
	/// 먼저 <see cref="Setup"/>을 부른다.
	/// </summary>
	public interface IRoomScaffold
	{
		string SceneName { get; }
		void Setup(int width, int height, string displayName);
		void Fill(int x, int y, int w, int h);
		void Spawn(float x, float floorTop);

		/// <summary>
		/// 문 하나. targetEntranceId는 대상 방에서 도착할 입구(짝 문의 ID), arrivalId는 이 문의 입구 ID다.
		/// arrivalId를 비우면 옛 규칙 from_{대상 씬}을 쓴다. requiredFlag가 있으면 조건부 문(GatedDoor)이다.
		/// </summary>
		void Door(string name, float x, float floorTop, string targetScene, string targetEntranceId = null, string requiredFlag = null, string lockedMessage = null, string arrivalId = null);

		void SavePoint(string name, float x, float floorTop, string entranceId);
		void Torch(float x, float y);
		void Sign(string name, float x, float floorTop, string text);
		void Slot(string name, float x, float y);
		void RiftPlug(float x, string restoredFlag);
		void Lever(string name, float x, float floorTop, string onFlag);
	}

	// ------------------------------------------------------------------ 메뉴

	[MenuItem("Tools/Corgi/Cave/Build Chapter Frame")]
	public static void BuildChapterFrame()
	{
		if (!CanRun())
		{
			return;
		}

		BuildCaveRooms(CaveRoomNames, false);
	}

	[MenuItem("Tools/Corgi/Cave/New Cave Room...")]
	public static void OpenNewRoomWindow()
	{
		NewCaveRoomWindow.Open();
	}

	[MenuItem("Tools/Corgi/Cave/Make RiftPlug Prefab")]
	public static void MakeRiftPlugPrefab()
	{
		if (!CanRun())
		{
			return;
		}

		EnsureRiftPlugPrefab();
	}

	/// <summary>
	/// 동굴 방 10개를 모두 이 틀로 덮어쓴다(.meta는 유지). 메뉴가 없다: 손으로 고친 방이 사라지므로 의도했을 때만 코드로 부른다.
	/// 에디터에 열려 있는 방은 건너뛴다. 만든 방 수를 돌려준다.
	/// </summary>
	public static int RebuildChapterFrame()
	{
		return CanRun() ? BuildCaveRooms(CaveRoomNames, true) : 0;
	}

	/// <summary>동굴 방 하나를 이 틀로 덮어쓴다(.meta는 유지). 손으로 고친 내용은 사라진다.</summary>
	public static bool RebuildRoom(string sceneName)
	{
		return CanRun() && BuildCaveRooms(new[] { sceneName }, true) == 1;
	}

	private static int BuildCaveRooms(IEnumerable<string> names, bool overwrite)
	{
		EnsureRiftPlugPrefab();
		EnsureCaveHutDefinition();

		int built = 0;
		int skipped = 0;
		foreach (string name in names)
		{
			if (BuildRoom(name, CaveStyle, BuildPreset, overwrite))
			{
				built++;
			}
			else
			{
				skipped++;
			}
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"{Tag}동굴 방 틀: 만든 방 {built}개, 건너뜀 {skipped}개. 이어서 Tools/Corgi/Validate All Rooms로 검사하세요.");
		return built;
	}

	/// <summary>"New Cave Room..." 창이 부르는 입구. 좌우 문 대상 씬이 비어 있으면 그 문은 만들지 않는다.</summary>
	public static bool BuildBlankRoom(string sceneName, int width, int height, string leftDoorTarget, string rightDoorTarget)
	{
		if (!CanRun())
		{
			return false;
		}

		BlankOptions options = new BlankOptions
		{
			width = Mathf.Max(24, width),
			height = Mathf.Max(14, height),
			leftTarget = leftDoorTarget,
			rightTarget = rightDoorTarget,
		};
		return BuildRoom(sceneName, CaveStyle, c => BuildBlank(c, options), false);
	}

	/// <summary>
	/// 지역(area)의 폴더에 방 하나를 만들고 build로 내용을 채운다. 이미 있는 씬은 건너뛰고(임시 방은 교체) false를 돌려준다.
	/// 빌드 설정에 등록하고 타일 충돌을 기록한 뒤 저장한다.
	/// </summary>
	public static bool BuildRoom(RoomArea area, string sceneName, Action<IRoomScaffold> build)
	{
		if (!CanRun())
		{
			return false;
		}

		return BuildRoom(sceneName, StyleFor(area), c => build(c), false);
	}

	private struct BlankOptions
	{
		public int width;
		public int height;
		public string leftTarget;
		public string rightTarget;
	}

	private static bool CanRun()
	{
		if (EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
		{
			Debug.LogWarning(Tag + "플레이 중이거나 컴파일 중에는 실행하지 않습니다.");
			return false;
		}

		return true;
	}

	// ------------------------------------------------------------------ 방 하나 만들기

	private static bool BuildRoom(string sceneName, RoomStyle style, Action<Ctx> build, bool overwrite)
	{
		string folder = style.Folder;
		string path = $"{folder}/{sceneName}.unity";
		bool exists = File.Exists(path);
		if (exists)
		{
			if (!overwrite && !IsPlaceholderScene(path))
			{
				Debug.Log($"{Tag}{sceneName}: 이미 있어서 건너뜁니다.");
				return false;
			}

			if (SceneManager.GetSceneByPath(path).isLoaded)
			{
				Debug.LogWarning($"{Tag}{sceneName}: 에디터에 열려 있어 교체하지 못했습니다. 씬을 닫고 다시 실행하세요.");
				return false;
			}
		}
		else
		{
			// 같은 이름의 씬이 다른 폴더에 있으면 LoadRoom이 이름으로 찾기 때문에 만들지 않는다.
			string[] sameName = AssetDatabase.FindAssets($"t:Scene {sceneName}");
			foreach (string guid in sameName)
			{
				string other = AssetDatabase.GUIDToAssetPath(guid);
				if (Path.GetFileNameWithoutExtension(other) == sceneName)
				{
					Debug.LogWarning($"{Tag}{sceneName}: 같은 이름의 씬이 이미 있습니다({other}). 씬 이름은 프로젝트 전체에서 겹치면 안 됩니다.");
					return false;
				}
			}
		}

		if (!AssetDatabase.IsValidFolder(folder))
		{
			Debug.LogError($"{Tag}폴더가 없습니다: {folder}");
			return false;
		}

		// 템플릿 내용만 복사한다. 이미 있는 씬이면 .meta(GUID)는 그대로 남는다.
		File.Copy(Path.GetFullPath(TemplatePath), Path.GetFullPath(path), true);
		AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

		Scene previousActive = SceneManager.GetActiveScene();
		Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
		try
		{
			SceneManager.SetActiveScene(scene);
			Ctx c = new Ctx(sceneName, scene, style);
			build(c);
			c.Finish();
			EditorSceneManager.SaveScene(scene);
			RegisterInBuildSettings(path);
			Debug.Log($"{Tag}{sceneName}: 만들었습니다({c.Width}x{c.Height}). {c.Summary()}");
		}
		finally
		{
			if (previousActive.IsValid() && previousActive.isLoaded)
			{
				SceneManager.SetActiveScene(previousActive);
			}

			EditorSceneManager.CloseScene(scene, true);
		}

		return true;
	}

	private static bool IsPlaceholderScene(string path)
	{
		try
		{
			string text = File.ReadAllText(Path.GetFullPath(path));
			return text.Contains("m_Name: PlaceholderRoom");
		}
		catch (Exception e)
		{
			Debug.LogWarning($"{Tag}{path}를 읽지 못했습니다: {e.Message}");
			return false;
		}
	}

	private static void RegisterInBuildSettings(string path)
	{
		List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
		int index = list.FindIndex(s => s.path == path);
		if (index < 0)
		{
			list.Add(new EditorBuildSettingsScene(path, true));
		}
		else if (!list[index].enabled)
		{
			list[index] = new EditorBuildSettingsScene(path, true);
		}
		else
		{
			return;
		}

		EditorBuildSettings.scenes = list.ToArray();
	}

	// ------------------------------------------------------------------ 오두막 열쇠 문 정의

	/// <summary>
	/// 광장 오두막의 열쇠 문 정의(Id cave_hut, 열쇠 3개). 재료 방 P01~P03 끝에 열쇠가 하나씩 있다.
	/// 없을 때만 만든다(세이브가 생긴 뒤 Id를 바꾸면 모은 기록이 풀린다).
	/// </summary>
	private static KeyDoorDefinition EnsureCaveHutDefinition()
	{
		KeyDoorDefinition existing = AssetDatabase.LoadAssetAtPath<KeyDoorDefinition>(CaveHutDefinitionPath);
		if (existing != null)
		{
			return existing;
		}

		if (!AssetDatabase.IsValidFolder(KeyDoorDefinitionFolder))
		{
			Debug.LogWarning($"{Tag}열쇠 문 정의 폴더가 없습니다: {KeyDoorDefinitionFolder}");
			return null;
		}

		KeyDoorDefinition definition = ScriptableObject.CreateInstance<KeyDoorDefinition>();
		AssetDatabase.CreateAsset(definition, CaveHutDefinitionPath);
		SerializedObject so = new SerializedObject(definition);
		so.FindProperty("id").stringValue = "cave_hut";
		so.FindProperty("keyCount").intValue = 3;
		so.FindProperty("displayName").stringValue = "갇힌 이의 오두막 문";
		so.FindProperty("keyName").stringValue = "오두막 열쇠";
		so.FindProperty("doorScene").stringValue = "Cave_C03";
		so.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(definition);
		AssetDatabase.SaveAssets();
		Debug.Log($"{Tag}오두막 열쇠 문 정의를 만들었습니다: {CaveHutDefinitionPath}");
		return definition;
	}

	private const string PinkMountainSummitDefinitionPath = KeyDoorDefinitionFolder + "/KeyDoor_PinkMountainSummit.asset";

	/// <summary>
	/// 분홍 산맥 정상의 봉화 문 정의(Id pinkmountain_summit, 봉화 2개, Style = Beacon, progress.md 3-79장). 윗길(C04)과 아랫길(C06) 끝의 봉화가 1, 2번이다.
	/// 없을 때만 만든다(세이브가 생긴 뒤 Id를 바꾸면 모은 기록이 풀린다).
	/// </summary>
	private static KeyDoorDefinition EnsurePinkMountainSummitDefinition()
	{
		KeyDoorDefinition existing = AssetDatabase.LoadAssetAtPath<KeyDoorDefinition>(PinkMountainSummitDefinitionPath);
		if (existing != null)
		{
			return existing;
		}

		if (!AssetDatabase.IsValidFolder(KeyDoorDefinitionFolder))
		{
			Debug.LogWarning($"{Tag}열쇠 문 정의 폴더가 없습니다: {KeyDoorDefinitionFolder}");
			return null;
		}

		KeyDoorDefinition definition = ScriptableObject.CreateInstance<KeyDoorDefinition>();
		AssetDatabase.CreateAsset(definition, PinkMountainSummitDefinitionPath);
		SerializedObject so = new SerializedObject(definition);
		so.FindProperty("id").stringValue = "pinkmountain_summit";
		so.FindProperty("style").enumValueIndex = (int)KeyDoorDefinition.KeyStyle.Beacon;
		so.FindProperty("keyCount").intValue = 2;
		so.FindProperty("displayName").stringValue = "정상의 봉화 문";
		so.FindProperty("keyName").stringValue = "봉화";
		so.FindProperty("doorScene").stringValue = "PinkMountain_C07";
		so.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(definition);
		AssetDatabase.SaveAssets();
		Debug.Log($"{Tag}정상의 봉화 문 정의를 만들었습니다: {PinkMountainSummitDefinitionPath}");
		return definition;
	}

	// ------------------------------------------------------------------ 방 목록

	private static void BuildPreset(Ctx c)
	{
		switch (c.SceneName)
		{
			case "Cave_C01": BuildC01(c); break;
			case "Cave_C02": BuildC02(c); break;
			case "Cave_C03": BuildC03(c); break;
			case "Cave_C04": BuildC04(c); break;
			case "Cave_C05": BuildC05(c); break;
			case "Cave_P01": BuildP01(c); break;
			case "Cave_P02": BuildP02(c); break;
			case "Cave_P03": BuildP03(c); break;
			case "Cave_Ability": BuildAbility(c); break;
			case "Cave_Rift": BuildRift(c); break;
			default:
				throw new InvalidOperationException("알 수 없는 동굴 방: " + c.SceneName);
		}
	}

	/// <summary>
	/// Cave_C01: 동굴 입구(우물 입구). 위층 턱(윗면 y=12)에 튜토리얼 2에서 오는 문과, 반대편에서 잠긴 지름길 문 둘(광장의 빗장, 우물 승강기)이 있다.
	/// 턱 끝의 균열 바닥(x 18..22)이 무너져 아래 굴(y=0)로 떨어진다. 위로 돌아가는 길은 없다(지름길 둘이 열리기 전까지 동굴에서 나갈 수 없다).
	/// 떨어진 자리 옆 화톳불(체크포인트)에서 저장하고, 굴 끝 문으로 거리(C02)에 간다.
	/// </summary>
	private static void BuildC01(Ctx c)
	{
		c.Setup(48, 22, "동굴 입구");

		c.Fill(0, 0, 8, 12);          // 위층 턱 아래 바위 x 0..7
		c.Fill(8, 8, 10, 4);          // 위층 턱 선반 x 8..17(아래는 굴), 윗면 12
		c.Fill(23, 8, 25, 14);        // 동쪽 바위 x 23..47: 위층을 막고 아래 굴의 천장이 된다(굴 높이 8)
		c.CrumblingFloor("CrackedFloor", 20.5f, 12f, 5);   // 턱 끝 x 18..22

		c.Spawn(6.5f, 12f);
		c.Door("Door_ToMeadowStart2", 3.5f, 12f, "Meadow_Start 2", "from_Cave_C01", null, null, "C01_1");
		c.Door("Door_Shortcut_ToC03", 8.5f, 12f, "Cave_C03", "C03_2", FlagIds.DoorCaveShortcutOpen, "반대편에서 빗장이 걸려 있다.", "C01_2");
		c.Door("Door_Shortcut_ToC05", 13.5f, 12f, "Cave_C05", "C05_2", FlagIds.DoorCaveWellShortcutOpen, "우물 아래에서 잠겨 있다. 승강기 문 같다.", "C01_3");
		c.Door("Door_ToC02", 44.5f, 0f, "Cave_C02", "C02_1", null, null, "C01_4");

		c.Checkpoint("Bonfire", 25.5f, 0f, "save_cave_c01");

		// 아래 굴(천장 y=8): 챕터의 첫 배움. 천장 기둥에서 내려오는 전기(x=36)는 천장에 붙은 상자만 끝까지 막는다.
		// 상자를 턱(x=37)까지 밀어 기둥 자리에 두고, 반전 표시로 뒤집으면 상자도 천장으로 떨어져 전기를 막는다. 천장으로 건너 내려온다.
		c.FlipPad("Cavern_FloorPad", 29, -1, false);
		c.FlipPad("Cavern_CeilingPad_Back", 27, 8, true);
		c.Cube("Cavern_Cube", 33.5f, 0f, true);
		c.Barrier("Cavern_Barrier", 36.5f, 8.5f, -90f, 9f);
		c.Fill(37, 0, 1, 1);
		c.FlipPad("Cavern_CeilingPad_Down", 41, 8, true);

		c.Torch(10.5f, 14.2f);
		c.Torch(14.5f, 2.2f);
		c.Torch(31.5f, 2.2f);
		c.Torch(40.5f, 2.2f);
		c.Mineral(1.5f, 12f);

		c.Sign("Sign_Entrance", 16f, 12f, "(임시) 동굴 입구다. 발밑에 금이 가 있다.");
		c.Sign("Sign_Fall", 23.5f, 0f, "(임시) 떨어져 버렸다. 위로는 돌아갈 수 없다.\n위층의 잠긴 문 두 개를 반대편에서 열면 돌아올 수 있다.");
		c.Sign("Sign_Cavern", 31.5f, 0f, "(임시) 천장에서 내려오는 전기는 천장에 붙은 것만 막는다.\n뒤집히면 상자도 함께 떨어진다.");
	}

	/// <summary>
	/// Cave_C02: 망자의 거리. 왼쪽 위 입구에서 오른쪽 아래 출구로 내려간다.
	/// 윗길(지붕 4개, 윗면 20 → 17, 사이에 2칸 틈과 균열 지붕)과 아랫길(거리, 윗면 4)이 겹쳐 있다. 지붕 틈이나 끝에서 떨어지면 거리다(올라가는 길은 없다).
	/// 거리 왼쪽 끝 x 2..6은 균열 바닥이고 아래 구덩이(깊이 4)의 문이 재료 방 C(P03)의 꼭대기로 간다. 떨어지면 구덩이를 못 나오므로 P03을 지나 광장으로 나간다.
	/// </summary>
	private static void BuildC02(Ctx c)
	{
		c.Setup(64, 28, "망자의 거리");

		c.Fill(0, 0, 64, 4);          // 거리(아랫길), 윗면 4
		c.Carve(2, 0, 5, 4);          // 거리 왼쪽 끝 구덩이 x 2..6
		c.CrumblingFloor("CrackedStreet", 4.5f, 4f, 5);
		c.Fill(0, 18, 14, 2);         // 지붕 1: x 0..13, 윗면 20(입구)
		c.Fill(16, 17, 12, 2);        // 지붕 2: x 16..27, 윗면 19
		c.CrumblingFloor("CrackedRoof", 29.5f, 19f, 3);    // 지붕 2와 3 사이 x 28..30
		c.Fill(31, 16, 12, 2);        // 지붕 3: x 31..42, 윗면 18
		c.Fill(45, 15, 9, 2);         // 지붕 4: x 45..53, 윗면 17. 끝에서 거리로 뛰어내린다

		c.Spawn(6.5f, 20f);
		c.Door("Door_ToC01", 3.5f, 20f, "Cave_C01", "C01_4", null, null, "C02_1");
		c.Door("Door_ToP03", 4.5f, 0f, "Cave_P03", "P03_1", null, null, "C02_2");
		c.Door("Door_ToC03", 60.5f, 4f, "Cave_C03", "C03_1", null, null, "C02_3");

		c.Checkpoint("Checkpoint_Roof", 22.5f, 19f, "save_cave_c02_a");
		c.Checkpoint("Checkpoint_Street", 26.5f, 4f, "save_cave_c02_b");

		// 윗길: 지붕 3 위를 오가는 톱날(x 34..41). 지붕 윗면의 홈(x 37..38)에 숨어 지나 보낸다(시험장 시험 3의 천장 톱날을 바로 선 채 배운다).
		c.Saw("RoofSaw", 34f, 19.5f, 7f);
		c.Carve(37, 17, 2, 1);

		// 아랫길: 거리를 막은 회색 벽(x=34)은 번짐으로 지운다. 그 뒤에 매달린 회색 벽(x=40, y 6..8)이 지붕 3 밑에서 내려오는 전기를 막고 있어서
		// 번짐을 켠 채 다가가면 전기가 쏟아진다. 문을 지나면 멈추거나 번짐을 끈다(시험장 시험 2의 함정을 배운다). 매달린 벽 아래 2칸으로 지나간다.
		c.GrayWall("StreetGrayDoor", 34.5f, 5.5f);
		c.GrayWall("StreetGrayHang", 40.5f, 7.5f);
		c.Barrier("StreetBarrier", 40.5f, 16.5f, -90f, 13f);

		c.Torch(8.5f, 22.2f);
		c.Torch(36.5f, 20.2f);
		c.Torch(49.5f, 19.2f);
		c.Torch(11.5f, 6.2f);
		c.Torch(25.5f, 6.2f);
		c.Torch(43.5f, 6.2f);
		c.Torch(56.5f, 6.2f);

		c.Sign("Sign_Street", 9.5f, 20f, "(임시) 망자의 거리. 지붕 위로 건너가도, 아래 거리로 내려가도 된다.");
		c.Sign("Sign_Roof", 32f, 18f, "(임시) 톱날이 오간다. 발밑의 홈에 몸을 숨겨라.");
		c.Sign("Sign_StreetWall", 31.5f, 4f, "(임시) 회색 벽은 빛이 닿으면 사라진다.\n벽이 무엇을 막고 있었는지 잊지 마라.");
	}

	/// <summary>
	/// Cave_C03: 광장(우물 중간층). 왼쪽 위 입구 턱(윗면 10)에서 계단으로 광장 바닥(y=0)에 내려온다.
	/// 바닥: 화톳불, 지름길 빗장과 문(→ C01 위층), 오두막 열쇠 문(열쇠 3개, → C04). 오른쪽 계단 위 회랑(윗면 5)에 재료 방 문 셋.
	/// 재료 방 C(P03)의 문은 안쪽에서 빗장이 걸려 있어 처음에는 거리(C02)의 구덩이로 들어가야 한다.
	/// </summary>
	private static void BuildC03(Ctx c)
	{
		c.Setup(60, 20, "동굴 광장");

		c.Fill(0, 0, 10, 10);         // 입구 턱 x 0..9, 윗면 10
		for (int i = 0; i < 9; i++)   // 내려가는 계단 x 10..18, 높이 9..1
		{
			c.Fill(10 + i, 0, 1, 9 - i);
		}

		for (int i = 0; i < 5; i++)   // 회랑으로 오르는 계단 x 38..42, 높이 1..5
		{
			c.Fill(38 + i, 0, 1, i + 1);
		}

		c.Fill(43, 0, 17, 5);         // 회랑 x 43..59, 윗면 5

		c.Spawn(6.5f, 10f);
		c.Door("Door_ToC02", 3.5f, 10f, "Cave_C02", "C02_3", null, null, "C03_1");
		c.SavePoint("Bonfire", 21.5f, 0f, "save_cave_c03");

		// 지름길: 빗장을 풀면 입구(C01) 위층으로 가는 문이 양쪽에서 열린다.
		c.Latch("ShortcutLatch", 24.5f, 0f);
		c.Door("Door_Shortcut_ToC01", 27.5f, 0f, "Cave_C01", "C01_2", FlagIds.DoorCaveShortcutOpen, "빗장이 걸려 있다.", "C03_2");

		// 갇힌 이의 오두막: 재료 방의 열쇠 3개로 여는 열쇠 문. 안(C04 왼쪽 위)에 갇힌 이가 있다.
		c.HutDecor(35f, 0f);
		c.KeyDoor("KeyDoor_CaveHut", 35f, 0f, EnsureCaveHutDefinition(), "Cave_C04", "C04_1", "C03_3");
		c.Sign("Sign_Hut", 31f, 0f, "(임시) 오두막 안에서 누군가 문을 두드린다.\n\"열쇠 세 개가 광장 둘레의 방에 흩어졌어요!\"");

		c.Door("Door_ToP01", 46.5f, 5f, "Cave_P01", "P01_1", null, null, "C03_4");
		c.Door("Door_ToP02", 51.5f, 5f, "Cave_P02", "P02_1", null, null, "C03_5");
		c.Door("Door_ToP03", 56.5f, 5f, "Cave_P03", "P03_2", FlagIds.DoorCaveP03GateOpen, "안쪽에서 빗장이 걸려 있다.", "C03_6");

		c.Torch(7.5f, 12.2f);
		c.Torch(18.5f, 2.2f);
		c.Torch(39.5f, 7.2f);
		c.Torch(49f, 7.2f);
		c.Torch(54f, 7.2f);
		c.Mineral(31f, 11f);
	}

	/// <summary>
	/// Cave_C04: 갱도. 왼쪽 위가 오두막 안(문 → 광장 열쇠 문)이고 갇힌 이가 있다. 말을 걸면 npc_cave_captive_freed가 켜져 오두막 뒷문(쇠창살)이 열린다.
	/// 그 뒤는 지그재그로 내려가는 선반 4개(윗면 32 → 24 → 16 → 8, 끝마다 8칸 낙하)와 바닥(y=0)이고, 오른쪽 아래 문이 우물 바닥(C05)이다.
	/// 모든 낙하는 한쪽 방향이다(올라가는 길은 없다).
	/// </summary>
	private static void BuildC04(Ctx c)
	{
		c.Setup(36, 40, "동굴 갱도");

		c.Fill(0, 28, 13, 4);         // 오두막 바닥 x 0..12, 윗면 32
		c.Fill(0, 36, 13, 4);         // 오두막 지붕(안쪽 높이 4)
		c.Fill(13, 30, 15, 2);        // 선반 1: x 13..27, 윗면 32
		c.Fill(10, 22, 26, 2);        // 선반 2: x 10..35, 윗면 24
		c.Fill(0, 14, 26, 2);         // 선반 3: x 0..25, 윗면 16
		c.Fill(8, 6, 28, 2);          // 선반 4: x 8..35, 윗면 8

		c.Spawn(5.5f, 32f);
		c.Door("Door_ToC03", 3.5f, 32f, "Cave_C03", "C03_3", null, null, "C04_1");
		c.Door("Door_ToC05", 32.5f, 0f, "Cave_C05", "C05_1", null, null, "C04_2");

		c.Captive("CaptiveNpc", 8.5f, 32f);
		c.IronGate("HutBackGate", 12.5f, 32f, 4, FlagIds.NpcCaveCaptiveFreed);

		c.Checkpoint("Checkpoint_A", 17.5f, 32f, "save_cave_c04_a");
		c.Checkpoint("Checkpoint_B", 5.5f, 16f, "save_cave_c04_b");
		c.Checkpoint("Checkpoint_C", 28.5f, 8f, "save_cave_c04_c");
		c.Checkpoint("Checkpoint_D", 3.5f, 0f, "save_cave_c04_d");

		// 선반 2(윗면 24): 바닥에 누운 전기(x 15..24, 턱 x=14·25가 기둥 받침)를 선반 1 밑면(y=30)을 거꾸로 걸어 건넌다.
		// 밑면을 오가는 톱날(x 18..23)은 밑면의 움푹한 곳(x 20..21)에 숨어 보낸다. 반전 표시 x=26 → 내려오는 표시 x=13.
		c.Fill(14, 24, 1, 1);
		c.Fill(25, 24, 1, 1);
		c.Barrier("Ledge2_FloorBarrier", 14.5f, 24.5f, 0f, 11f);
		c.FlipPad("Ledge2_FloorPad", 26, 23, false);
		c.Saw("Ledge2_CeilingSaw", 18f, 28.5f, 5f);
		c.Carve(20, 30, 2, 1);
		c.FlipPad("Ledge2_CeilingPad_Down", 13, 30, true);

		// 선반 3(윗면 16): 구멍(x 12..17, 안에 전기)을 번짐 발판으로 건너고, 수정이 빛나는 동안만 열리는 문(x=21)을 지난다.
		c.Carve(12, 14, 6, 2);
		c.Barrier("Ledge3_HoleBarrier", 11.5f, 14.5f, 0f, 7f);
		c.ColorPlatform("Ledge3_Bridge_1", 13.5f, 15.5f);
		c.ColorPlatform("Ledge3_Bridge_2", 16.5f, 15.5f);
		global::PoweredGate ledgeGate = c.PoweredGate("Ledge3_Gate", 21.5f, 17.5f);
		c.Crystal("Ledge3_Crystal", 19.5f, 16.5f, false, ledgeGate);

		// 선반 4(윗면 8): 톱날(x 14..23)을 선반 윗면의 홈(x 17..18)에 숨어 지나 보낸다.
		c.Saw("Ledge4_Saw", 14f, 9.5f, 9f);
		c.Carve(17, 7, 2, 1);

		// 바닥: 바닥 구덩이(x 15..19, 1칸 깊이, 안에 전기)는 상자째 못 넘는다. 뒤집어 선반 4 밑면(y=6)으로 상자를 밀어
		// 밑면 홈(x=24, 뒤의 턱 x=25에 막혀 빠진다)에 끼우면 밑면 기둥~바닥 전기(x=24)가 끊긴다. 천장으로 건너 x=29에서 내려온다.
		c.FlipPad("Bottom_FloorPad", 10, -1, false);
		c.FlipPad("Bottom_CeilingPad_Back", 9, 6, true);
		c.Cube("Bottom_Cube", 12.5f, 0f, true);
		c.Carve(15, -1, 5, 1);
		c.Barrier("Bottom_PitBarrier", 14.5f, -0.5f, 0f, 6f);
		c.Carve(24, 6, 1, 1);
		c.Fill(25, 5, 1, 1);
		c.Barrier("Bottom_Barrier", 24.5f, 7.5f, -90f, 8f);
		c.FlipPad("Bottom_CeilingPad_Down", 29, 6, true);

		c.Torch(1.5f, 34.2f);
		c.Torch(20.5f, 26.2f);
		c.Torch(14.5f, 18.2f);
		c.Torch(28.5f, 10.2f);
		c.Torch(16.5f, 2.2f);
		c.Mineral(33.5f, 24f);
		c.Mineral(1.5f, 16f);
		c.Mineral(4.5f, 0f);

		c.Sign("Sign_Mine", 15.5f, 32f, "(임시) 갱도. 계속 내려가면 우물 바닥이다.");
		c.Sign("Sign_Ledge2", 30.5f, 24f, "(임시) 바닥에 전기가 누워 있다. 위를 보라.");
		c.Sign("Sign_Bottom", 6.5f, 0f, "(임시) 상자를 저 위 홈까지. 바닥으로는 못 간다.");
	}

	/// <summary>
	/// Cave_C05: 우물 바닥. 왼쪽 아래 문(← 갱도)으로 들어와 레버를 당기면 승강기가 켜져 위층 승강장(윗면 28)의 문(→ C01 위층)까지 올라간다.
	/// 레버의 플래그(door_cave_well_shortcut_open)가 C01 쪽 지름길 문도 연다. 오른쪽 아래 문이 능력 방이다.
	/// </summary>
	private static void BuildC05(Ctx c)
	{
		c.Setup(30, 32, "우물 바닥");

		c.Fill(8, 26, 22, 2);         // 위층 승강장 x 8..29, 윗면 28
		c.Carve(14, 26, 3, 2);        // 승강기가 지나는 구멍 x 14..16
		c.Carve(14, -1, 3, 1);        // 아래층 홈(바닥판 두께 1)

		Elevator lift = c.Elevator("WellLift", 15.5f, 0f, 28, FlagIds.DoorCaveWellShortcutOpen, 11.5f, 19.5f);
		c.Lever("WellLiftLever", 9.5f, 0f, FlagIds.DoorCaveWellShortcutOpen, lift, LeverPath);

		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC04", 3.5f, 0f, "Cave_C04", "C04_2", null, null, "C05_1");
		c.Door("Door_ToC01", 24.5f, 28f, "Cave_C01", "C01_3", null, null, "C05_2");
		c.Door("Door_ToAbility", 26.5f, 0f, "Cave_Ability", "Ability_1", null, null, "C05_3");

		c.Torch(6.5f, 2.2f);
		c.Torch(21.5f, 2.2f);
		c.Torch(21.5f, 30.2f);
		c.Mineral(0.5f, 9f);
		c.Mineral(28.5f, 15f);
		c.Mineral(0.5f, 21f);

		c.Sign("Sign_Well", 1.5f, 0f, "(임시) 우물 바닥. 까마득한 위에서 희미한 빛이 내려온다.");
	}

	/// <summary>
	/// Cave_P01: 재료 방 A. 광장 회랑에서 들어온다. 끝 단(윗면 4)에 오두막 열쇠 1번과 재료 방 B(P02)의 높은 턱으로 가는 뒷문.
	/// 끝 단 앞의 높은 벽(x 28..29, 윗면 12)은 천장(y=16)으로만 넘는다. 바닥 기둥에서 천장까지 솟는 전기(x=24)는 바닥에 남는 상자만 막는다.
	/// 앞의 상자(반전을 따름)를 밀면 그것이 기둥 자리(턱 x=25)에 들어가 뒤집을 때 떠 버린다. 천장에서 따르는 상자를 왼쪽으로 옮기고
	/// (돌아오는 천장 표시 x=7) 반전을 따르지 않는 상자를 앞에 세워 밀어 넣은 뒤 뒤집어 천장으로 벽을 넘는다(시험장 시험 1의 반대).
	/// </summary>
	private static void BuildP01(Ctx c)
	{
		c.Setup(40, 16, "재료 방 A");

		c.Fill(28, 0, 2, 12);         // 높은 벽 x 28..29, 윗면 12(위로 4칸)
		c.Fill(30, 0, 10, 4);         // 끝 단 x 30..39, 윗면 4

		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC03", 3.5f, 0f, "Cave_C03", "C03_4", null, null, "P01_1");
		c.Door("Door_ToP02", 37.5f, 4f, "Cave_P02", "P02_2", null, null, "P01_2");
		c.Checkpoint("Checkpoint_A", 9.5f, 0f, "save_cave_p01_a");
		c.Key("CaveHutKey_1", 34.5f, 4f, EnsureCaveHutDefinition(), 1);

		c.Cube("P01_CubeFixed", 12.5f, 0f, false);
		c.Cube("P01_CubeFollow", 16.5f, 0f, true);
		c.FlipPad("P01_FloorPad", 20, -1, false);
		c.FlipPad("P01_CeilingPad_Back", 7, 16, true);
		c.Barrier("P01_Barrier", 24.5f, -0.5f, 90f, 17f);   // 바닥 기둥 → 천장, x=24 전체
		c.Fill(25, 0, 1, 1);          // 민 상자가 기둥 자리(x=24)에 멈추는 턱
		c.FlipPad("P01_CeilingPad_Down", 32, 16, true);

		c.Torch(10.5f, 2.2f);
		c.Torch(20.5f, 6.2f);
		c.Torch(34.5f, 6.2f);
		c.Sign("Sign_P01", 5.5f, 0f, "(임시) 바닥에서 솟는 전기는 바닥에 남는 것만 막는다.");
	}

	/// <summary>
	/// Cave_P02: 재료 방 B. 광장 회랑에서 들어온다. 오른쪽 높은 턱(x 30..37, 윗면 10)에 재료 방 A의 뒷문이 도착한다(앞 절반을 건너뛴다).
	/// 번짐 발판 구덩이(x 12..22, 1칸 깊이, 안에 전기) → 수정이 빛나는 동안만 열리는 문(x=27) → 턱 밑에 매달린 회색 벽(x=33, y 2..4)이
	/// 턱에서 내려오는 전기를 막고 있다(번짐을 켠 채 다가가면 쏟아진다. 문을 지나 멈추거나 번짐을 끈다) → 끝 단(윗면 3)에 오두막 열쇠 2번.
	/// </summary>
	private static void BuildP02(Ctx c)
	{
		c.Setup(44, 18, "재료 방 B");

		c.Fill(30, 8, 8, 2);          // 뒷문 턱 x 30..37, 윗면 10
		c.Fill(38, 0, 1, 1);
		c.Fill(39, 0, 1, 2);
		c.Fill(40, 0, 4, 3);          // 끝 단 x 40..43, 윗면 3

		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC03", 3.5f, 0f, "Cave_C03", "C03_5", null, null, "P02_1");
		c.Door("Door_ToP01", 33.5f, 10f, "Cave_P01", "P01_2", null, null, "P02_2");
		c.Checkpoint("Checkpoint_A", 9.5f, 0f, "save_cave_p02_a");
		c.Key("CaveHutKey_2", 41.5f, 3f, EnsureCaveHutDefinition(), 2);

		c.Carve(12, -1, 11, 1);       // 구덩이 x 12..22
		c.Barrier("P02_PitBarrier", 11.5f, -0.5f, 0f, 12f);
		c.ColorPlatform("P02_Bridge_1", 13.5f, -0.5f);
		c.ColorPlatform("P02_Bridge_2", 17.5f, -0.5f);
		c.ColorPlatform("P02_Bridge_3", 21.5f, -0.5f);
		global::PoweredGate gate = c.PoweredGate("P02_Gate", 27.5f, 1.5f);
		c.Crystal("P02_Crystal", 24.5f, 0.5f, false, gate);
		c.GrayWall("P02_GrayHang", 33.5f, 3.5f);
		c.Barrier("P02_Barrier", 33.5f, 8.5f, -90f, 9f);

		c.Torch(9.5f, 2.2f);
		c.Torch(24.5f, 4.2f);
		c.Torch(33.5f, 12.2f);
		c.Torch(41.5f, 5.2f);
		c.Sign("Sign_P02", 6.5f, 0f, "(임시) 빛은 세 번. 발판, 문, 그리고 회색 벽을 조심하라.");
	}

	/// <summary>
	/// Cave_P03: 재료 방 C. 거리(C02) 구덩이의 문으로 왼쪽 위(윗면 18)에 들어와 선반 2개(18 → 12)를 지나 바닥(y=0)으로 내려간다.
	/// 바닥에 오두막 열쇠 3번, 쇠창살 레버(→ door_cave_p03_gate_open), 쇠창살 너머 출구 통로에 광장 문. 레버를 당기면 광장 쪽 문도 열린다.
	/// 위로 돌아가는 길은 없다(광장 문으로 들어오면 바닥만 다닌다).
	/// </summary>
	private static void BuildP03(Ctx c)
	{
		c.Setup(40, 24, "재료 방 C");

		c.Fill(0, 16, 16, 2);         // 선반 1: x 0..15, 윗면 18
		c.Fill(12, 10, 18, 2);        // 선반 2: x 12..29, 윗면 12
		c.Fill(30, 4, 10, 8);         // 출구 통로 위 바위 x 30..39(윗면 12, 통로 높이 4)

		c.Spawn(6.5f, 18f);
		c.Door("Door_ToC02", 3.5f, 18f, "Cave_C02", "C02_2", null, null, "P03_1");
		c.Door("Door_ToC03", 36.5f, 0f, "Cave_C03", "C03_6", null, null, "P03_2");
		c.Checkpoint("Checkpoint_A", 14.5f, 12f, "save_cave_p03_a");
		c.Checkpoint("Checkpoint_B", 10.5f, 0f, "save_cave_p03_b");
		c.Key("CaveHutKey_3", 27f, 0f, EnsureCaveHutDefinition(), 3);

		IronGate gate = c.IronGate("PlazaGate", 31.5f, 0f, 4, FlagIds.DoorCaveP03GateOpen);
		c.Lever("PlazaGateLever", 28.5f, 0f, FlagIds.DoorCaveP03GateOpen, gate, IronGateLeverPath);

		// 선반 1 끝(x=15)과 기둥(x=20) 사이 갱도(x 16..19)를 전기(y=16.5)가 가로지른다. 번짐 동안 세로 색 발판(x=16)이
		// 전기를 끊는 사이 x 17..19로 떨어진다(시험장 시험 2의 방패). 선반 2에서는 왼쪽 끝(x=11)으로 내려간다.
		c.Fill(20, 12, 1, 6);
		c.Barrier("Upper_ShaftBarrier", 15.5f, 16.5f, 0f, 5f);
		c.ColorPlatform("Upper_Shield", 16.5f, 16.5f, 90f);

		// 바닥: 톱날(x 14..25)을 바닥의 홈 둘(x 17..18, 22..23)에 숨어 지나 보내며 열쇠(x=27)와 레버로 간다.
		c.Saw("Floor_Saw", 14f, 1.5f, 11f);
		c.Carve(17, -1, 2, 1);
		c.Carve(22, -1, 2, 1);

		c.Torch(8.5f, 20.2f);
		c.Torch(17.5f, 14.2f);
		c.Torch(19.5f, 2.2f);
		c.Torch(26.5f, 2.2f);
		c.Torch(35.5f, 2.2f);
		c.Sign("Sign_Fall", 9.5f, 18f, "(임시) 거리 밑으로 떨어졌다. 아래로 내려가면 광장 쪽으로 나갈 수 있을 것 같다.\n갱도를 가로지르는 전기는 빛으로 끊을 수 있다.");
		c.Sign("Sign_Floor", 9.5f, 0f, "(임시) 톱날이 오간다. 바닥의 홈에 몸을 숨겨라.");
	}

	/// <summary>
	/// Cave_Ability: 챕터 2의 시험장(progress.md 3-66장). 지금까지 배운 것(거꾸로 발바닥, 색 번짐, 두 종류의 상자, 전기벽, 톱날)을
	/// 섞은 시험 셋을 지나면 틈으로 가는 문이 있다. 앞으로만 가는 방이다(돌아가는 길은 틈 방의 허브 지름길).
	/// 챕터 2는 능력을 주지 않는다(능력은 거꾸로 발바닥과 색 번짐 둘뿐, progress.md 8장). 이름의 Ability는 문과 빌드 설정 때문에 그대로 둔다.
	/// 천장은 모두 y=10(위로 4칸 두께)이다. 홈은 그 첫 줄(y=10)을 비워 만들고, 반전 표시는 타일 위에 겹친다(FlipPad).
	///
	/// - 시험 1 "상자는 함께 떨어진다"(x 9..33): 천장 기둥에서 바닥까지 내려오는 전기(x=24)는 천장에 붙은 상자만 끝까지 막는다.
	///   반전을 따르는 상자가 따르지 않는 상자 뒤에 있어, 바닥에서 밀면 앞의 상자(반전 무시)가 기둥 자리에 들어간다.
	///   천장으로 올라가 따르는 상자를 앞으로 옮기고(천장 표시로 내려와 순서를 바꿈) 둘을 밀어 x=25 턱에 붙인 뒤 다시 뒤집는다.
	///   천장 홈(x 21..22, 2칸)이 천장에서 상자를 기둥 자리로 바로 미는 것을 막는다(빠지면 못 꺼낸다. 1칸이면 상자가 미끄러져 건넌다).
	/// - 시험 2 "빛은 세 번"(x 34..68, 바닥 y=3): 보이지 않는 발판 구덩이(바닥 전기) → 수정 문(빛이 닿는 동안만 열림) →
	///   천장 전기를 막고 있는 회색 벽(x=62, y 5..7, 번짐이 닿으면 사라져 전기가 쏟아진다: 문을 지나면 멈추거나 번짐을 끈다) →
	///   갱도 위 전기(y=1.5)를 세로 색 발판이 끊는 동안 떨어진다. 번짐 3회가 딱 맞다(구덩이와 문을 한 번에 하면 1회 남는다).
	/// - 시험 3 "상자를 천장 홈까지"(x 72..106): 뒤집어 천장에서 상자를 밀고, 번짐으로 나타나는 발판으로 천장 구멍(x 81..83, 위에 전기)을
	///   건너 천장 홈(x=87, 바로 뒤 천장 턱 x=88에 막혀 빠진다)에 끼우면 천장~바닥 전기가 끊긴다. 바닥의 턱(x=79)이 바닥으로 미는 것을 막는다.
	///   천장 톱날(x 92..98)은 천장의 움푹한 곳(x 94..95)에 숨어 지나 보내고, 천장 표시(x=103)로 내려온다.
	/// </summary>
	private static void BuildAbility(Ctx c)
	{
		const int width = 116;
		c.Setup(width, 14, "동굴 끝 (시험장)");
		c.Fill(0, 10, width, 4);                       // 천장 y=10
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToC05", 3.5f, 0f, "Cave_C05", "C05_3", null, null, "Ability_1");
		c.SavePoint("Bonfire", 7.5f, 0f, "save_cave_ability");
		c.Sign("Sign_Intro", 1.5f, 0f, "(임시) 동굴 끝의 시험장. 시험 셋을 지나면 동굴의 틈이다. 한번 들어가면 되돌아올 수 없다.");
		c.Torch(5.5f, 3.2f);

		// ---- 시험 1: 상자는 함께 떨어진다 (x 9..33)
		c.Fill(9, 3, 1, 7);                            // 입구 칸막이(아래 3칸이 문)
		c.Sign("Sign_T1", 10.5f, 0f, "첫째 시험. 상자는 너와 함께 떨어진다. 단, 모든 상자가 그런 것은 아니다.");
		c.Cube("T1_CubeFollow", 14.5f, 0f, true);
		c.Cube("T1_CubeFixed", 17.5f, 0f, false);
		c.FlipPad("T1_FloorPad", 20, -1, false);
		c.FlipPad("T1_CeilingPad_Back", 12, 10, true);
		c.Carve(21, 10, 2, 1);                         // 천장 홈(2칸): 천장에서 민 상자가 빠져 기둥까지 못 간다(1칸이면 미끄러져 건넌다)
		c.Barrier("T1_Barrier", 24.5f, 10.5f, -90f, 11f); // 천장 기둥 → 바닥, x=24 전체
		c.Fill(25, 0, 1, 1);                           // 바닥에서 민 상자가 기둥 자리(x=24)에 멈추는 턱
		c.FlipPad("T1_CeilingPad_Down", 29, 10, true);
		c.Fill(31, 0, 1, 1);                           // 시험 2로 오르는 계단
		c.Fill(32, 0, 1, 2);
		c.Fill(33, 0, 1, 3);
		c.Torch(15.5f, 4.2f);
		c.Torch(27.5f, 4.2f);

		// ---- 시험 2: 빛은 세 번 (x 34..68, 바닥 y=3)
		c.Fill(34, 0, 32, 3);                          // 바닥 x 34..65
		c.Fill(34, 6, 2, 4);                           // 시험 1과의 칸막이(아래 3칸이 문)
		c.Checkpoint("Checkpoint_T2", 37.5f, 3f, "save_cave_ability_t2");
		c.Sign("Sign_T2", 39.5f, 3f, "둘째 시험. 여기서 빛은 세 번뿐이다. 회색 벽이 무엇을 막고 있는지 보아라.");
		c.Carve(42, 0, 12, 3);                         // 구덩이 x 42..53
		c.Barrier("T2_PitBarrier", 41.5f, 0.5f, 0f, 13f);
		c.ColorPlatform("T2_Bridge_1", 43.5f, 2.5f);
		c.ColorPlatform("T2_Bridge_2", 47.5f, 2.5f);
		c.ColorPlatform("T2_Bridge_3", 51.5f, 2.5f);
		global::PoweredGate gate = c.PoweredGate("T2_Gate", 58.5f, 4.5f);
		c.Crystal("T2_Crystal", 55.5f, 3.5f, false, gate);
		// 천장 전기를 막고 있다. 번짐이 닿으면 사라진다. 아래로 2칸(y 3..4)을 지나간다. 번짐 반경 4~4.9 어느 값에서도
		// 바닥(y=3)에서 닿도록 낮게 둔다(4.9면 문 바로 뒤 x≈58.7부터, 4면 x≈60부터 사라진다. 전기 줄 x=62까지 2칸 넘게 남는다).
		c.GrayWall("T2_GrayWall", 62.5f, 6.5f);
		c.Barrier("T2_CeilingBarrier", 62.5f, 10.5f, -90f, 8f);
		c.Barrier("T2_ShaftBarrier", 65.5f, 1.5f, 0f, 4f); // 갱도 x 66..68을 가로지른다
		c.ColorPlatform("T2_Shield", 66.5f, 1.5f, 90f);   // 번짐 동안 전기를 x=66에서 끊는 방패
		c.Fill(69, 1, 3, 9);                           // 시험 3과의 칸막이(바닥 1칸 굴)
		c.Torch(38.5f, 7.2f);
		c.Torch(56.5f, 7.2f);
		c.Torch(64.5f, 7.2f);

		// ---- 시험 3: 상자를 천장 홈까지 (x 72..106)
		c.Sign("Sign_T3", 72.5f, 0f, "셋째 시험. 상자를 천장의 홈까지 데려가라. 빛이 꺼지기 전에.");
		c.Checkpoint("Checkpoint_T3", 73.5f, 0f, "save_cave_ability_t3");
		c.FlipPad("T3_CeilingPad_Back", 74, 10, true);
		c.FlipPad("T3_FloorPad", 75, -1, false);
		c.Cube("T3_Cube", 77.5f, 0f, true);
		c.Fill(79, 0, 1, 1);                           // 바닥으로 상자를 밀어 가지 못하게 하는 턱
		c.Carve(81, 10, 3, 2);                         // 천장 구멍 x 81..83(위에 전기)
		c.Barrier("T3_HoleBarrier", 80.5f, 11.5f, 0f, 4f);
		c.ColorPlatform("T3_Bridge", 82.5f, 10.5f);
		c.Carve(87, 10, 1, 1);                         // 상자 홈
		c.Fill(88, 9, 1, 1);                           // 홈 바로 뒤 천장 턱: 민 상자가 홈 위에서 멈춰 빠진다(1칸 홈은 그냥 미끄러져 건넌다)
		c.Barrier("T3_Barrier", 87.5f, 11.5f, -90f, 12f); // 홈 위 기둥 → 바닥, x=87 전체
		c.Saw("T3_Saw", 92f, 8.5f, 6f);               // 천장을 따라 x 92..98
		c.Carve(94, 10, 2, 1);                         // 톱날을 피하는 천장의 움푹한 곳
		c.FlipPad("T3_CeilingPad_Down", 103, 10, true);
		c.Torch(76.5f, 4.2f);
		c.Torch(86.5f, 4.2f);
		c.Torch(96.5f, 4.2f);

		// ---- 틈으로 가는 문
		c.Carve(107, 10, 9, 3);                        // 높은 알코브
		c.Door("Door_ToRift", 113.5f, 0f, "Cave_Rift", "Rift_1", null, null, "Ability_2");
		c.Torch(110.5f, 6.2f);
		c.Mineral(107.5f, 0f);
	}

	/// <summary>
	/// Cave_Rift: 챕터 끝. 복습 구간 셋 + 틈(area_cave_restored를 켠다) + 막은 뒤 열리는 허브 지름길 문. 구간 사이마다 체크포인트.
	/// 천장은 x 0..64에서 y=8(틈 둘레는 높게 둔다). 구덩이는 모두 1칸 깊이이고 안에 전기가 누워 있다.
	/// - R1(x 8..21): 구덩이(x 10..19)를 천장으로 건넌다. 천장 톱날(x 12..18)은 천장의 움푹한 곳(x 14..15)에 숨어 보낸다.
	/// - R2(x 25..45): 번짐 발판 구덩이(x 26..36) → 매달린 회색 벽(x=41, y 2..4)이 천장 전기를 막고 있다(번짐을 끄고 지난다).
	/// - R3(x 49..63): 구덩이(x 50..60)를 무너지는 디딤돌 둘(3칸, 틈은 1·2·2칸)로 건넌다. 멈추면 떨어진다(2칸 디딤돌은 가장자리에 걸려 너무 가혹했다).
	/// </summary>
	private static void BuildRift(Ctx c)
	{
		c.Setup(80, 14, "동굴의 틈");
		c.Fill(0, 8, 65, 6);                           // 천장 y=8 (x 0..64)
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToAbility", 3.5f, 0f, "Cave_Ability", "Ability_2", null, null, "Rift_1");

		// R1: 천장 톱날 달리기
		c.FlipPad("R1_FloorPad", 8, -1, false);
		c.FlipPad("R1_CeilingPad_Back", 6, 8, true);
		c.Carve(10, -1, 10, 1);
		c.Barrier("R1_PitBarrier", 9.5f, -0.5f, 0f, 11f);
		c.Saw("R1_CeilingSaw", 12f, 6.5f, 6f);
		c.Carve(14, 8, 2, 1);
		c.FlipPad("R1_CeilingPad_Down", 21, 8, true);
		c.Checkpoint("Checkpoint_A", 23.5f, 0f, "save_cave_rift_a");

		// R2: 번짐 발판과 회색 벽 함정
		c.Carve(26, -1, 11, 1);
		c.Barrier("R2_PitBarrier", 25.5f, -0.5f, 0f, 12f);
		c.ColorPlatform("R2_Bridge_1", 27.5f, -0.5f);
		c.ColorPlatform("R2_Bridge_2", 31.5f, -0.5f);
		c.ColorPlatform("R2_Bridge_3", 35.5f, -0.5f);
		c.GrayWall("R2_GrayHang", 41.5f, 3.5f);
		c.Barrier("R2_Barrier", 41.5f, 8.5f, -90f, 9f);
		c.Checkpoint("Checkpoint_B", 46.5f, 0f, "save_cave_rift_b");

		// R3: 무너지는 디딤돌
		c.Carve(50, -1, 11, 1);       // 구덩이 x 50..60
		c.Barrier("R3_PitBarrier", 49.5f, -0.5f, 0f, 12f);
		c.CrumblingFloor("R3_Stone_1", 52.5f, 0f, 3);   // x 51..53
		c.CrumblingFloor("R3_Stone_2", 57.5f, 0f, 3);   // x 56..58 (사이 2칸, 끝 2칸)
		c.Checkpoint("Checkpoint_C", 64.5f, 0f, "save_cave_rift_c");

		c.RiftPlug(72.5f, FlagIds.AreaCaveRestored);
		c.Door("Door_ToHub_Shortcut", 77.5f, 0f, "Hub_Village", "from_Meadow_Start 2", FlagIds.AreaCaveRestored, "아직 열리지 않는다", "Rift_2");

		foreach (float x in new[] { 12.5f, 30.5f, 44.5f, 55.5f, 68.5f })
		{
			c.Torch(x, 3.2f);
		}

		c.Sign("Sign_Rift", 1.5f, 0f, "(임시) 동굴의 틈. 배운 것을 모두 써서 건너라.");
	}

	/// <summary>"New Cave Room..."으로 만드는 빈 방. 평지 하나와 시작 위치, 요청한 좌우 문만 둔다.</summary>
	private static void BuildBlank(Ctx c, BlankOptions o)
	{
		c.Setup(o.width, o.height, c.SceneName);
		c.Spawn(6.5f, 0f);

		if (!string.IsNullOrEmpty(o.leftTarget))
		{
			c.Door("Door_Left", 3.5f, 0f, o.leftTarget);
		}

		if (!string.IsNullOrEmpty(o.rightTarget))
		{
			c.Door("Door_Right", o.width - 3.5f, 0f, o.rightTarget);
		}

		c.Torch(o.width * 0.5f, 2.2f);
		c.Slot("SLOT_Room", o.width * 0.5f, 1f);
	}

	// ------------------------------------------------------------------ 틈 프리팹

	private static GameObject EnsureRiftPlugPrefab()
	{
		GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(RiftPlugPath);
		if (existing != null)
		{
			return existing;
		}

		if (!File.Exists(MeadowRiftScene))
		{
			Debug.LogWarning($"{Tag}틈 프리팹을 만들 원본 씬이 없습니다: {MeadowRiftScene}");
			return null;
		}

		if (!AssetDatabase.IsValidFolder(RiftPlugFolder))
		{
			AssetDatabase.CreateFolder(PrefabRoot + "World", "Rift");
		}

		// 이미 열려 있는 씬이면(작업 중인 씬일 수 있다) 그대로 읽기만 하고 닫지 않는다.
		Scene previousActive = SceneManager.GetActiveScene();
		Scene scene = SceneManager.GetSceneByPath(MeadowRiftScene);
		bool wasLoaded = scene.isLoaded;
		if (!wasLoaded)
		{
			scene = EditorSceneManager.OpenScene(MeadowRiftScene, OpenSceneMode.Additive);
		}

		GameObject saved = null;
		try
		{
			GameObject rift = null;
			foreach (GameObject root in scene.GetRootGameObjects())
			{
				Transform found = root.name == "Rift" ? root.transform : root.transform.Find("Rift");
				if (found != null && found.GetComponent<RiftPlug>() != null)
				{
					rift = found.gameObject;
					break;
				}
			}

			if (rift == null)
			{
				Debug.LogWarning($"{Tag}Meadow_Rift에서 RiftPlug가 붙은 'Rift' 오브젝트를 찾지 못했습니다.");
				return null;
			}

			// 씬 오브젝트는 그대로 두고 복사본을 프리팹으로 저장한다. 씬은 저장하지 않고 닫는다.
			saved = PrefabUtility.SaveAsPrefabAsset(rift, RiftPlugPath);
			Debug.Log($"{Tag}틈 프리팹을 만들었습니다: {RiftPlugPath}");
		}
		finally
		{
			if (previousActive.IsValid() && previousActive.isLoaded)
			{
				SceneManager.SetActiveScene(previousActive);
			}

			if (!wasLoaded)
			{
				EditorSceneManager.CloseScene(scene, true);
			}
		}

		return saved;
	}

	// ------------------------------------------------------------------ 방 만들기 도우미

	private sealed class Ctx : IRoomScaffold
	{
		public readonly Scene Scene;
		public int Width;
		public int Height;

		private readonly string _sceneName;
		private readonly RoomStyle _style;
		private string _displayName;
		private Tilemap _wall;
		private Tilemap _kill;
		private TileBase _lavaTile;
		private TileBase _tile;
		private Transform _root;
		private Transform _doors;
		private Transform _checkpoints;
		private Transform _signs;
		private Transform _decor;
		private Transform _lights;
		private Transform _slots;
		private Transform _puzzle;
		private Transform _hazards;
		private Vector2 _spawn;
		private readonly List<string> _notes = new List<string>();
		private int _doorCount;
		private int _saveCount;
		private int _slotCount;

		/// <summary>색 발판을 동굴 그림(ColorPlatform_Cave)으로 놓을지. 동굴 방은 기본으로 켜지고, 동굴을 되짚는 방(Final_C03)은 직접 켠다.</summary>
		public bool UseCaveColorPlatform;

		/// <summary>레일 톱날을 산맥 그림(RailSaw_Mountain)으로 놓을지. 분홍 산맥 방은 기본으로 켜지고, 산맥을 되짚는 방(Final_C04)은 직접 켠다(크기와 동작은 동굴 톱날과 같다).</summary>
		public bool UseMountainSaw;

		public Ctx(string sceneName, Scene scene, RoomStyle style)
		{
			_sceneName = sceneName;
			Scene = scene;
			_style = style;
			UseCaveColorPlatform = style != null && style.Area == RoomArea.Cave;
			UseMountainSaw = style != null && style.Area == RoomArea.PinkMountain;
		}

		public string SceneName => _sceneName;

		public string Summary()
		{
			string text = $"문 {_doorCount}, 세이브/체크포인트 {_saveCount}, 슬롯 {_slotCount}";
			return _notes.Count > 0 ? text + " / 주의: " + string.Join(" | ", _notes) : text;
		}

		/// <summary>방 크기를 정하고 기본 구조(타일맵 위치, 경계, 조명, 배경, 그룹, 바닥/벽/천장)를 만든다.</summary>
		public void Setup(int width, int height, string displayName)
		{
			Width = width;
			Height = height;
			_displayName = displayName;

			_root = NewGroup(SceneName + "Root", null);
			_doors = NewGroup("Doors", _root);
			_checkpoints = NewGroup("Checkpoints", _root);
			_signs = NewGroup("Signs", _root);
			_decor = NewGroup("Decor", _root);
			_lights = NewGroup("Lights", _root);
			_hazards = NewGroup("Hazards", _root);
			_puzzle = NewGroup("Puzzle", _root);
			_slots = NewGroup("Slots", _root);

			PrepareTilemap();
			PaintShell();
			ConfigureCameraBoundary();
			ConfigureGlobalLight();
			PlaceBackground();
			CreateRoomInfo();
		}

		public void Finish()
		{
			if (_spawn == default)
			{
				_notes.Add("Spawn이 호출되지 않았습니다");
			}

			if (_wall != null)
			{
				_wall.CompressBounds();
				_wall.RefreshAllTiles();

				// 스크립트로 칠한 타일맵의 충돌을 지금 타일에 맞추고 씬에 기록한다. 타일 충돌을 껐다 켜지 않는다(progress.md 3-51장).
				TilemapColliderWatcher.RebuildAndRecord(_wall);
				EditorUtility.SetDirty(_wall);
			}

			if (_kill != null && _lavaTile != null)
			{
				_kill.CompressBounds();
				_kill.RefreshAllTiles();
				TilemapColliderWatcher.RebuildAndRecord(_kill);
				EditorUtility.SetDirty(_kill);
			}
		}

		// ---- 지형

		/// <summary>안쪽 좌표(x, y, 폭, 높이)를 단단한 타일로 채운다. 바닥 윗면이 y=0이다.</summary>
		public void Fill(int x, int y, int w, int h)
		{
			SetBlock(x, y, w, h, _tile);
		}

		/// <summary>채워 둔 타일을 비운다(구멍을 낸다). 바닥(y &lt; 0)도 비울 수 있다(엘리베이터 홈).</summary>
		public void Carve(int x, int y, int w, int h)
		{
			SetBlock(x, y, w, h, null);
		}

		private void SetBlock(int x, int y, int w, int h, TileBase tile)
		{
			if (_wall == null || w <= 0 || h <= 0)
			{
				return;
			}

			TileBase[] tiles = new TileBase[w * h];
			for (int i = 0; i < tiles.Length; i++)
			{
				tiles[i] = tile;
			}

			_wall.SetTilesBlock(new BoundsInt(x, y, 0, w, h, 1), tiles);
		}

		private void PrepareTilemap()
		{
			_tile = AssetDatabase.LoadAssetAtPath<TileBase>(_style.TilePath);
			if (_tile == null)
			{
				_notes.Add("RuleTile을 찾지 못해 지형을 칠하지 못했습니다: " + _style.TilePath);
			}

			GameObject grid = FindRoot("RootGrid");
			if (grid == null)
			{
				_notes.Add("RootGrid를 찾지 못했습니다");
				return;
			}

			// 템플릿은 RootGrid와 자식 타일맵에 어긋난 위치가 있다. 기존 방처럼 모두 (0,0,0)으로 맞춘다.
			grid.transform.position = Vector3.zero;
			foreach (Transform child in grid.transform)
			{
				child.localPosition = Vector3.zero;
			}

			Transform wall = grid.transform.Find("WallTilemap");
			_wall = wall != null ? wall.GetComponent<Tilemap>() : null;
			Transform kill = grid.transform.Find("KillTilemap");
			_kill = kill != null ? kill.GetComponent<Tilemap>() : null;
			if (_wall == null)
			{
				_notes.Add("WallTilemap을 찾지 못했습니다");
			}
		}

		private void PaintShell()
		{
			int t = WallThickness;
			Fill(-t, -t, Width + t * 2, t);                       // 바닥
			Fill(-t, Height, Width + t * 2, t);                   // 천장
			Fill(-t, 0, t, Height);                               // 왼쪽 벽
			Fill(Width, 0, t, Height);                            // 오른쪽 벽
		}

		private void ConfigureCameraBoundary()
		{
			GameObject cine = FindRoot("cinemachine");
			Transform boundary = cine != null ? cine.transform.Find("CameraBoundary") : null;
			BoxCollider2D box = boundary != null ? boundary.GetComponent<BoxCollider2D>() : null;
			if (box == null)
			{
				_notes.Add("CameraBoundary를 찾지 못했습니다");
				return;
			}

			// 월드 중심을 방 안쪽 중심으로. 부모의 위치가 어긋나 있어도 월드 좌표로 맞춘다.
			boundary.position = new Vector3(Width * 0.5f, Height * 0.5f, 0f);
			box.offset = Vector2.zero;
			box.size = new Vector2(Width, Height);
			EditorUtility.SetDirty(box);
		}

		private void ConfigureGlobalLight()
		{
			if (!_style.GlobalLight.HasValue)
			{
				return;
			}

			GameObject go = FindRoot("Global Light 2D");
			Light2D light = go != null ? go.GetComponent<Light2D>() : null;
			if (light == null)
			{
				_notes.Add("Global Light 2D를 찾지 못했습니다");
				return;
			}

			light.intensity = _style.GlobalLight.Value;
			EditorUtility.SetDirty(light);
		}

		private void PlaceBackground()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_style.BackgroundPath);
			if (prefab == null)
			{
				_notes.Add("배경 프리팹이 없습니다: " + _style.BackgroundPath);
				return;
			}

			GameObject bg = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			bg.transform.position = Vector3.zero;

			Vector2 center = new Vector2(Width * 0.5f, Height * 0.5f);
			if (!_style.CaveBackground)
			{
				// Retro 배경(숲, 산맥, 구름)은 하늘이 아주 넓은 겹 4장이라 방 가운데에 두면 된다.
				// 높이는 임시 방(높이 14, 바닥 y=0에서 y=10.24)과 같은 비율로 맞춘다.
				bg.transform.position = new Vector3(center.x, center.y + 3.24f, 0f);
				return;
			}
			Transform pattern = bg.transform.Find("RetroPattern1");
			if (pattern != null)
			{
				pattern.position = new Vector3(center.x, center.y, pattern.position.z);
				SpriteRenderer renderer = pattern.GetComponent<SpriteRenderer>();
				if (renderer != null)
				{
					renderer.size = new Vector2(Width + 40f, Height + 40f);
				}
			}

			Transform gradient = bg.transform.Find("CaveGradient");
			if (gradient != null)
			{
				gradient.position = new Vector3(center.x, center.y, gradient.position.z);
			}
		}

		private void CreateRoomInfo()
		{
			GameObject go = new GameObject("RoomInfo");
			go.transform.SetParent(_root, false);
			RoomInfo info = go.AddComponent<RoomInfo>();
			SerializedObject so = new SerializedObject(info);
			so.FindProperty("area").enumValueIndex = (int)_style.Area;
			so.FindProperty("displayName").stringValue = _displayName;
			so.FindProperty("respawnMode").enumValueIndex = (int)RespawnMode.Entrance;
			so.FindProperty("restoredJumpBonus").boolValue = false;
			// 광장(오두막)과 같은 방에서 우회하지 못하게 막는 것은 방 안의 충돌체로 한다. 중력 반전은 반전 표시를 놓은 곳에서만 쓴다.
			so.FindProperty("allowColorBloom").boolValue = true;
			so.FindProperty("guardRoomBounds").boolValue = true;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		// ---- 오브젝트 배치

		public void Spawn(float x, float floorTop)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerStartPath);
			if (prefab == null)
			{
				_notes.Add("PlayerStart 프리팹이 없습니다");
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.transform.position = new Vector3(x, floorTop + 0.6f, 0f);
			_spawn = new Vector2(x, floorTop + 0.6f);
		}

		/// <summary>
		/// 문 하나. targetEntranceId는 대상 방에서 도착할 입구(짝 문의 입구 ID)다. 비우면 대상 방의 from_{이 방} 입구로 간다(옛 규칙).
		/// arrivalId는 이 문 안의 입구 ID(다른 방에서 이 문으로 넘어와 도착하는 자리)이고, 비우면 옛 규칙 from_{대상 씬}을 쓴다.
		/// requiredFlag가 있으면 조건부 문(GatedDoor)이다.
		/// </summary>
		public void Door(string name, float x, float floorTop, string targetScene, string targetEntranceId = null, string requiredFlag = null, string lockedMessage = null, string arrivalId = null)
		{
			bool gated = !string.IsNullOrEmpty(requiredFlag);
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(gated ? GatedDoorPath : OpenDoorPath);
			if (prefab == null)
			{
				_notes.Add("문 프리팹이 없습니다: " + (gated ? GatedDoorPath : OpenDoorPath));
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_doors, false);
			go.transform.position = new Vector3(x, floorTop + 1.5f, 0f);

			SetExit(go, targetScene, targetEntranceId, requiredFlag, lockedMessage);
			SetArrival(go, string.IsNullOrEmpty(arrivalId) ? RoomEntrance.IdFromScene(targetScene) : arrivalId);
			_doorCount++;
		}

		/// <summary>
		/// 열쇠 문(KeyDoor 프리팹). 루트는 문 아래 가운데라 바닥 윗면에 놓는다. 열림 조건은 정의가 정하므로 Required Flag Id는 비워 둔다.
		/// </summary>
		public void KeyDoor(string name, float x, float floorTop, KeyDoorDefinition definition, string targetScene, string targetEntranceId, string arrivalId)
		{
			KeyDoor(name, x, floorTop, definition, targetScene, targetEntranceId, arrivalId, KeyDoorPath);
		}

		/// <summary>봉화 문(BeaconDoor 프리팹: 열쇠 구멍 대신 불그릇). 정의는 Style = Beacon이고 열쇠는 봉화(<see cref="BeaconKey"/>)가 맡는다.</summary>
		public void BeaconDoor(string name, float x, float floorTop, KeyDoorDefinition definition, string targetScene, string targetEntranceId, string arrivalId)
		{
			KeyDoor(name, x, floorTop, definition, targetScene, targetEntranceId, arrivalId, KeyDoorSetup.BeaconDoorPath);
		}

		private void KeyDoor(string name, float x, float floorTop, KeyDoorDefinition definition, string targetScene, string targetEntranceId, string arrivalId, string prefabPath)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			if (prefab == null || definition == null)
			{
				_notes.Add(prefab == null ? "열쇠 문 프리팹이 없습니다: " + prefabPath : "열쇠 문 정의가 없어 " + name + "을(를) 만들지 못했습니다");
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_doors, false);
			go.transform.position = new Vector3(x, floorTop, 0f);

			SerializedObject door = new SerializedObject(go.GetComponent<global::KeyDoor>());
			door.FindProperty("definition").objectReferenceValue = definition;
			door.ApplyModifiedPropertiesWithoutUndo();
			definition.EditorSetDoorScene(SceneName);
			EditorUtility.SetDirty(definition);

			SetExit(go, targetScene, targetEntranceId, null, null);
			SetArrival(go, arrivalId);
			_doorCount++;
		}

		/// <summary>열쇠 문의 열쇠 하나(KeyDoorKey 프리팹). 번호는 1부터 열쇠 수까지 겹치지 않게 준다. 퍼즐을 푼 끝에 둔다(얻으면 방이 다시 열린다).</summary>
		public void Key(string name, float x, float floorTop, KeyDoorDefinition definition, int number)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeyDoorKeyPath);
			if (prefab == null || definition == null)
			{
				_notes.Add(prefab == null ? "열쇠 프리팹이 없습니다: " + KeyDoorKeyPath : "열쇠 문 정의가 없어 " + name + "을(를) 만들지 못했습니다");
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_puzzle, false);
			go.transform.position = new Vector3(x, floorTop + 0.6f, 0f);

			SerializedObject so = new SerializedObject(go.GetComponent<KeyDoorKey>());
			so.FindProperty("door").objectReferenceValue = definition;
			so.FindProperty("keyNumber").intValue = number;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private static void SetExit(GameObject go, string targetScene, string targetEntranceId, string requiredFlag, string lockedMessage)
		{
			RoomExit exit = go.GetComponent<RoomExit>();
			SerializedObject exitObject = new SerializedObject(exit);
			exitObject.FindProperty("targetScene").stringValue = targetScene;
			exitObject.FindProperty("targetEntranceId").stringValue = targetEntranceId ?? string.Empty;
			if (!string.IsNullOrEmpty(requiredFlag))
			{
				exitObject.FindProperty("requiredFlagId").stringValue = requiredFlag;
				if (!string.IsNullOrEmpty(lockedMessage))
				{
					exitObject.FindProperty("lockedMessage").stringValue = lockedMessage;
				}
			}

			exitObject.ApplyModifiedPropertiesWithoutUndo();
		}

		private void SetArrival(GameObject door, string entranceId)
		{
			Transform entranceTransform = door.transform.Find("Entrance");
			RoomEntrance entrance = entranceTransform != null ? entranceTransform.GetComponent<RoomEntrance>() : null;
			if (entrance == null)
			{
				_notes.Add(door.name + "에 Entrance가 없습니다");
				return;
			}

			SerializedObject entranceObject = new SerializedObject(entrance);
			entranceObject.FindProperty("entranceId").stringValue = entranceId;
			entranceObject.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>화톳불(E로 저장하는 세이브 포인트). entranceId는 방 안에서 유일해야 한다.</summary>
		public void SavePoint(string name, float x, float floorTop, string entranceId)
		{
			PlaceSavePoint(name, x, floorTop, entranceId, _decor);
		}

		/// <summary>
		/// 구간 사이의 세이브 포인트(Checkpoints 묶음). 예전에는 닿으면 켜지는 체크포인트(RoomCheckpoint)를 붙였지만,
		/// 이제 세이브 포인트는 E로 저장할 때 부활 위치와 색 번짐 채우기를 함께 하므로 보통 세이브 포인트를 놓는다(progress.md 3-89장).
		/// </summary>
		public void Checkpoint(string name, float x, float floorTop, string entranceId)
		{
			PlaceSavePoint(name, x, floorTop, entranceId, _checkpoints);
		}

		private void PlaceSavePoint(string name, float x, float floorTop, string entranceId, Transform parent)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SavePointPath);
			if (prefab == null)
			{
				_notes.Add("RoomSavePoint 프리팹이 없습니다");
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(parent, false);
			go.transform.position = new Vector3(x, floorTop + 0.5f, 0f);

			RoomEntrance entrance = go.GetComponent<RoomEntrance>();
			SerializedObject so = new SerializedObject(entrance);
			so.FindProperty("entranceId").stringValue = entranceId;
			so.ApplyModifiedPropertiesWithoutUndo();
			_saveCount++;
		}

		public void Torch(float x, float y)
		{
			PlaceLight(TorchPath, "Torch", x, y);
		}

		/// <summary>광석 빛(Mineral 프리팹). 그림 중심이 피벗이라 바닥 윗면 위로 그림 높이의 반만큼 올린다.</summary>
		public void Mineral(float x, float floorTop)
		{
			PlaceLight(MineralPath, "Mineral", x, floorTop + 1.09f);
		}

		private void PlaceLight(string path, string name, float x, float y)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			if (prefab == null)
			{
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_lights, false);
			go.transform.position = new Vector3(x, y, 0f);
		}

		public void Sign(string name, float x, float floorTop, string text)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SignPath);
			if (prefab == null)
			{
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_signs, false);
			go.transform.position = new Vector3(x, floorTop + 0.45f, 0f);

			TMP_Text label = go.GetComponentInChildren<TMP_Text>(true);
			if (label != null)
			{
				label.text = text;
				PrefabUtility.RecordPrefabInstancePropertyModifications(label);
			}
		}

		/// <summary>채울 자리를 표시하는 빈 오브젝트(SLOT_...). 동작은 없다.</summary>
		public void Slot(string name, float x, float y)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(_slots, false);
			go.transform.position = new Vector3(x, y, 0f);
			_slotCount++;
		}

		/// <summary>
		/// 균열 바닥(CrumblingFloor 프리팹). centerX는 그림 가운데(홀수 폭은 x.5), top은 윗면 높이다.
		/// 아래는 비워 둔다(떨어질 자리는 방이 정한다). 다시 생기지 않는다(방에 다시 들어오면 처음 상태).
		/// </summary>
		public void CrumblingFloor(string name, float centerX, float top, int width)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CrumblingFloorPath);
			if (prefab == null)
			{
				_notes.Add("균열 바닥 프리팹이 없습니다: " + CrumblingFloorPath);
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_hazards, false);
			go.transform.position = new Vector3(centerX, top - 0.5f, 0f);

			global::CrumblingFloor floor = go.GetComponent<global::CrumblingFloor>();
			SerializedObject so = new SerializedObject(floor);
			so.FindProperty("width").intValue = width;
			so.ApplyModifiedPropertiesWithoutUndo();
			InvokeLayout(floor, "ApplyLayout");
		}

		/// <summary>
		/// 엘리베이터(Elevator 프리팹). 루트는 통로 가운데(x.5), 아래층 바닥 윗면. 아래층 바닥에 폭 3, 깊이 1의 홈과
		/// 위층 바닥에 폭 3의 구멍을 미리 내 둔다. 레버가 켜는 플래그(poweredByFlag)로 다시 들어와도 켜져 있다.
		/// 천장은 위층 윗면 + 4(도르래 높이 3.5 + 들보 0.5)에 둔다.
		/// </summary>
		public global::Elevator Elevator(string name, float x, float lowerFloorTop, int travelHeight, string poweredByFlag, float callBottomX, float callTopX)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ElevatorPath);
			if (prefab == null)
			{
				_notes.Add("엘리베이터 프리팹이 없습니다: " + ElevatorPath);
				return null;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_puzzle, false);
			go.transform.position = new Vector3(x, lowerFloorTop, 0f);

			global::Elevator lift = go.GetComponent<global::Elevator>();
			SerializedObject so = new SerializedObject(lift);
			so.FindProperty("travelHeight").floatValue = travelHeight;
			so.FindProperty("startAtTop").boolValue = false;
			so.FindProperty("startPowered").boolValue = false;
			so.FindProperty("poweredByFlag").stringValue = poweredByFlag ?? string.Empty;
			so.ApplyModifiedPropertiesWithoutUndo();

			foreach (ElevatorCallPlate plate in go.GetComponentsInChildren<ElevatorCallPlate>(true))
			{
				Vector3 world = plate.transform.position;
				plate.transform.position = new Vector3(plate.name.EndsWith("Top") ? callTopX : callBottomX, world.y, world.z);
			}

			InvokeLayout(lift, "ApplyEditorLayout");
			return lift;
		}

		/// <summary>
		/// 쇠창살 문(IronGate 프리팹). 루트는 1칸 통로 가운데(x.5), 바닥 윗면. height = 천장 아랫면 − 바닥 윗면(문 위에 천장 타일이 있어야 한다).
		/// openedByFlag가 켜져 있으면 열려 있다(레버가 다른 방에 있어도, 대화로 켜도 된다).
		/// </summary>
		public global::IronGate IronGate(string name, float x, float floorTop, int height, string openedByFlag)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(IronGatePath);
			if (prefab == null)
			{
				_notes.Add("쇠창살 프리팹이 없습니다: " + IronGatePath);
				return null;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_puzzle, false);
			go.transform.position = new Vector3(x, floorTop, 0f);

			global::IronGate gate = go.GetComponent<global::IronGate>();
			SerializedObject so = new SerializedObject(gate);
			so.FindProperty("height").floatValue = height;
			so.FindProperty("startPowered").boolValue = false;
			so.FindProperty("openedByFlag").stringValue = openedByFlag ?? string.Empty;
			so.ApplyModifiedPropertiesWithoutUndo();
			InvokeLayout(gate, "ApplyLayout", 0f);
			return gate;
		}

		/// <summary>
		/// 프리팹의 에디터 배치 함수(그림 크기, 콜라이더, 도르래 높이)를 바로 부른다. 원래는 OnValidate 뒤 한 박자 늦게 돌아서,
		/// 바로 저장하고 닫는 이 도구에서는 불러야 저장된 씬이 열 때 바뀌지 않는다. 함수가 없으면 넘어간다(열 때 맞춰진다).
		/// </summary>
		private void InvokeLayout(Component target, string method, params object[] args)
		{
			MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
			if (info == null || info.GetParameters().Length != args.Length)
			{
				_notes.Add(target.GetType().Name + "." + method + "을(를) 찾지 못해 배치를 맞추지 않았습니다(씬을 열 때 맞춰진다)");
				return;
			}

			info.Invoke(target, args);
			EditorUtility.SetDirty(target);
		}

		/// <summary>
		/// 한 번만 당기는 레버(ElevatorLever 프리팹, One Way). 당기면 onFlag를 켠다(지름길 문의 조건 등).
		/// 대상(Targets)은 비워 둔다. 같은 방의 장치를 움직이려면 인스펙터에서 넣는다.
		/// </summary>
		public void Lever(string name, float x, float floorTop, string onFlag)
		{
			Lever(name, x, floorTop, onFlag, null, LeverPath);
		}

		/// <summary>한 번만 당기는 레버(One Way). 당기면 onFlag를 켜고 target(엘리베이터, 쇠창살)에 신호를 보낸다.</summary>
		public void Lever(string name, float x, float floorTop, string onFlag, MonoBehaviour target, string prefabPath)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			if (prefab == null)
			{
				_notes.Add("레버 프리팹이 없습니다: " + prefabPath);
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(_puzzle, false);
			go.transform.position = new Vector3(x, floorTop + 1f, 0f);

			SerializedObject so = new SerializedObject(go.GetComponent<PowerSwitch>());
			so.FindProperty("oneWay").boolValue = true;
			so.FindProperty("startOn").boolValue = false;
			so.FindProperty("onFlagId").stringValue = onFlag ?? string.Empty;
			SerializedProperty targets = so.FindProperty("targets");
			targets.arraySize = target != null ? 1 : 0;
			if (target != null)
			{
				targets.GetArrayElementAtIndex(0).objectReferenceValue = target;
			}

			so.ApplyModifiedPropertiesWithoutUndo();
		}

		// ---- 퍼즐 장치(시험 방). 위치는 모두 그림 가운데(칸 중심) 월드 좌표다.

		/// <summary>
		/// 반전 표시. 바닥 표시는 바닥 아래 첫 칸(y=-1 등), 천장 표시는 천장 첫 칸에 겹쳐 놓는다.
		/// 타일을 비우고 표시 블록으로 대신하면 타일과 블록의 경계 모서리에 코기가 걸려 멈춘다(시험장 봇 확인). 그래서 타일은 그대로 두고
		/// 표시의 콜라이더를 끈다. "위에 서 있다"는 표시가 콜라이더 크기로 직접 계산하므로(GravityFlipPad.SurfaceBounds) 그대로 동작한다.
		/// </summary>
		public void FlipPad(string name, int cellX, int cellY, bool ceiling)
		{
			GameObject go = Place(ceiling ? FlipPadCeilingPath : FlipPadFloorPath, name, _puzzle, new Vector2(cellX + 0.5f, cellY + 0.5f));
			BoxCollider2D box = go != null ? go.GetComponent<BoxCollider2D>() : null;
			if (box != null)
			{
				SerializedObject so = new SerializedObject(box);
				so.FindProperty("m_Enabled").boolValue = false;
				so.ApplyModifiedPropertiesWithoutUndo();
			}
		}

		/// <summary>상자. followsGravity면 중력 반전을 따르는 상자(inverseOnCube), 아니면 따르지 않는 상자(InverseOffcube).</summary>
		public void Cube(string name, float x, float floorTop, bool followsGravity)
		{
			Place(followsGravity ? FollowCubePath : FixedCubePath, name, _puzzle, new Vector2(x, floorTop + 0.5f));
		}

		/// <summary>
		/// 전기벽. start는 시작 기둥 칸 가운데, angle은 빔 방향(0 오른쪽, 90 위, -90 아래), length는 시작 기둥에서 끝 기둥까지(칸).
		/// 빔은 타일을 지나가고 상자와 단단한 색 사물만 막으므로 기둥은 타일 속에 묻어도 된다.
		/// </summary>
		public global::ElectricBarrier Barrier(string name, float startX, float startY, float angle, float length)
		{
			return Barrier(name, startX, startY, angle, length, BarrierPath);
		}

		/// <summary>전기벽과 같고 프리팹만 다르다(초원 가시덩굴은 <see cref="ThornBarrierPath"/>).</summary>
		public global::ElectricBarrier Barrier(string name, float startX, float startY, float angle, float length, string prefabPath)
		{
			GameObject go = Place(prefabPath, name, _hazards, new Vector2(startX, startY), angle);
			if (go == null)
			{
				return null;
			}

			global::ElectricBarrier barrier = go.GetComponent<global::ElectricBarrier>();
			SerializedObject so = new SerializedObject(barrier);
			so.FindProperty("length").floatValue = length;
			so.FindProperty("startPowered").boolValue = true;
			so.ApplyModifiedPropertiesWithoutUndo();
			InvokeLayout(barrier, "ApplyLayout");
			return barrier;
		}

		/// <summary>
		/// 당길 때마다 켜고 끄는 레버(전원 스위치 <see cref="PowerSwitchPath"/>, 초원 나무 레버 <see cref="WoodLeverPath"/>). 켜진 채 시작해 target(전기벽, 가시덩굴)을 켜 두고,
		/// 당기면 끈다. 그림 아랫면을 바닥 윗면에 맞춘다.
		/// </summary>
		public void ToggleLever(string name, float x, float floorTop, MonoBehaviour target, string prefabPath)
		{
			GameObject go = Place(prefabPath, name, _puzzle, new Vector2(x, floorTop + 0.5f));
			if (go == null)
			{
				return;
			}

			SpriteRenderer sprite = go.GetComponentInChildren<SpriteRenderer>(true);
			if (sprite != null && sprite.sprite != null)
			{
				go.transform.position += Vector3.up * (floorTop - sprite.bounds.min.y);
			}

			SerializedObject so = new SerializedObject(go.GetComponent<PowerSwitch>());
			so.FindProperty("oneWay").boolValue = false;
			so.FindProperty("startOn").boolValue = true;
			SerializedProperty targets = so.FindProperty("targets");
			targets.arraySize = target != null ? 1 : 0;
			if (target != null)
			{
				targets.GetArrayElementAtIndex(0).objectReferenceValue = target;
			}

			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>전용 도우미가 없는 프리팹을 Puzzle 묶음 아래에 놓는다(시험 방). 그림 아랫면을 바닥 윗면(floorTop)에 맞춘다.</summary>
		public GameObject PlacePrefabOnFloor(string path, string name, float x, float floorTop)
		{
			GameObject go = Place(path, name, _puzzle, new Vector2(x, floorTop));
			SpriteRenderer sprite = go != null ? go.GetComponentInChildren<SpriteRenderer>(true) : null;
			if (sprite != null && sprite.sprite != null)
			{
				go.transform.position += Vector3.up * (floorTop - sprite.bounds.min.y);
			}

			return go;
		}

		/// <summary>
		/// 소리 시험 방(Test_Sounds)의 스피커: 반짝이는 자리에서 E를 누르면 clip을 한 번 들려준다(StoryEvent + UnityEventStep → AudioSource.Play).
		/// 위에 label 글자를 띄운다. volume은 SfxManager를 거치지 않으므로 효과음 음량 기본값(0.5)을 곱해 넣는다.
		/// </summary>
		public void SoundSpeaker(string name, float x, float floorTop, AudioClip clip, float volume, string label)
		{
			GameObject go = NewInteractable(name, _puzzle, x, floorTop + 0.7f, new Vector2(1.2f, 1.4f));
			AudioSource source = go.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.loop = false;
			source.spatialBlend = 0f;
			source.clip = clip;
			source.volume = volume;

			StoryEvent storyEvent = go.AddComponent<StoryEvent>();
			SerializedObject so = new SerializedObject(storyEvent);
			so.FindProperty("trigger").enumValueIndex = (int)StoryTrigger.Interact;
			so.FindProperty("once").enumValueIndex = (int)StoryOnce.None;
			so.FindProperty("lockPlayer").boolValue = false;
			so.ApplyModifiedPropertiesWithoutUndo();

			GameObject stepObject = new GameObject("1_Play");
			stepObject.transform.SetParent(go.transform, false);
			UnityEventStep step = stepObject.AddComponent<UnityEventStep>();
			FieldInfo field = typeof(UnityEventStep).GetField("onRun", BindingFlags.Instance | BindingFlags.NonPublic);
			UnityEngine.Events.UnityEvent onRun = field != null ? (UnityEngine.Events.UnityEvent)field.GetValue(step) : null;
			if (onRun == null && field != null)
			{
				onRun = new UnityEngine.Events.UnityEvent();
				field.SetValue(step, onRun);
			}

			if (onRun != null)
			{
				UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(onRun, source.Play);
			}

			go.AddComponent<InteractSparkle>();
			AddSpeakerLabel(go, label);
		}

		/// <summary>소리 시험 방의 배경음 스피커: E를 누르면 지금 배경음을 clip으로 바꾼다(<see cref="BgmPreviewSpot"/>).</summary>
		public void BgmSpeaker(string name, float x, float floorTop, AudioClip clip, string label)
		{
			GameObject go = NewInteractable(name, _puzzle, x, floorTop + 0.7f, new Vector2(1.2f, 1.4f));
			BgmPreviewSpot spot = go.AddComponent<BgmPreviewSpot>();
			SerializedObject so = new SerializedObject(spot);
			so.FindProperty("clip").objectReferenceValue = clip;
			so.ApplyModifiedPropertiesWithoutUndo();
			go.AddComponent<InteractSparkle>();
			AddSpeakerLabel(go, label);
		}

		private static void AddSpeakerLabel(GameObject go, string label)
		{
			GameObject labelObject = new GameObject("Label");
			labelObject.transform.SetParent(go.transform, false);
			labelObject.transform.localPosition = new Vector3(0f, 1.55f, 0f);
			TextMeshPro text = labelObject.AddComponent<TextMeshPro>();
			text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(SignFontGuid));
			text.text = label;
			text.fontSize = 2.6f;
			text.alignment = TextAlignmentOptions.Bottom;
			text.color = new Color(0.12f, 0.1f, 0.08f, 1f);
			text.rectTransform.sizeDelta = new Vector2(2.4f, 1.4f);
			text.sortingOrder = 20;
		}

		/// <summary>
		/// 동굴(또는 산맥, <see cref="UseMountainSaw"/>) 레일 톱날(지름 3칸, bladeScale 2). start는 레일 시작(칼날 중심), length만큼 오른쪽(angle 0)으로 왕복한다.
		/// 칼날 중심은 바닥 윗면 + 1.5(천장 톱날은 천장 밑면 − 1.5)에 둔다. 죽는 범위가 면에서 0.26~2.74칸이라
		/// 점프(정점 약 2.33칸)로는 못 넘고 면에 판 1칸 홈에 숨어 지나 보낸다. 죽는 범위는 칼날 중심에서 1.24칸(레일 양끝에서도 그만큼 더 나간다).
		/// </summary>
		public void Saw(string name, float startX, float startY, float length)
		{
			GameObject go = Place(UseMountainSaw ? MountainSawPath : CaveSawPath, name, _hazards, new Vector2(startX, startY));
			if (go == null)
			{
				return;
			}

			global::RailSaw saw = go.GetComponent<global::RailSaw>();
			SerializedObject so = new SerializedObject(saw);
			so.FindProperty("length").floatValue = length;
			so.ApplyModifiedPropertiesWithoutUndo();
			InvokeLayout(saw, "ApplyLayout");
		}

		/// <summary>색 발판(3 x 1, 번짐이 닿는 동안만 나타나 단단하다). angle 90이면 세로(1 x 3). 그림은 <see cref="UseCaveColorPlatform"/>로 고른다(동작은 같다).</summary>
		public void ColorPlatform(string name, float x, float y, float angle = 0f)
		{
			Place(UseCaveColorPlatform ? CaveColorPlatformPath : ColorPlatformPath, name, _puzzle, new Vector2(x, y), angle);
		}

		/// <summary>회색 벽(1 x 3, 번짐이 닿는 동안 사라진다). 충돌 폭은 0.9칸이라 빛을 가리는 데 쓰면 양옆 0.05칸으로 빛이 샌다(필요하면 넓힌다).</summary>
		public GameObject GrayWall(string name, float x, float y)
		{
			return Place(GrayWallPath, name, _puzzle, new Vector2(x, y));
		}

		/// <summary>번짐 문(1 x 3, 수정이 빛나는 동안만 위로 열린다).</summary>
		public global::PoweredGate PoweredGate(string name, float x, float y)
		{
			GameObject go = Place(PoweredGatePath, name, _puzzle, new Vector2(x, y));
			return go != null ? go.GetComponent<global::PoweredGate>() : null;
		}

		/// <summary>색 수정. latch면 한 번 켜지면 유지, 아니면 빛이 닿는 동안만(Hold). targets에 신호를 보낸다.</summary>
		public void Crystal(string name, float x, float y, bool latch, params MonoBehaviour[] targets)
		{
			GameObject go = Place(ColorCrystalPath, name, _puzzle, new Vector2(x, y));
			if (go == null)
			{
				return;
			}

			SerializedObject so = new SerializedObject(go.GetComponent<global::ColorCrystal>());
			so.FindProperty("mode").enumValueIndex = (int)(latch ? global::ColorCrystal.CrystalMode.Latch : global::ColorCrystal.CrystalMode.Hold);
			SerializedProperty list = so.FindProperty("targets");
			list.arraySize = 0;
			foreach (MonoBehaviour target in targets)
			{
				if (target == null)
				{
					continue;
				}

				list.arraySize++;
				list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = target;
			}

			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>용암(닿으면 죽는 KillTilemap에 LavaPool 타일). 안쪽 좌표 칸 범위. 용암 칸의 벽 타일은 비워 둔다.</summary>
		public void Lava(int x, int y, int w, int h)
		{
			if (_kill == null)
			{
				_notes.Add("KillTilemap을 찾지 못해 용암을 칠하지 못했습니다");
				return;
			}

			if (_lavaTile == null)
			{
				_lavaTile = AssetDatabase.LoadAssetAtPath<TileBase>(LavaTilePath);
			}

			Carve(x, y, w, h);
			TileBase[] tiles = new TileBase[w * h];
			for (int i = 0; i < tiles.Length; i++)
			{
				tiles[i] = _lavaTile;
			}

			_kill.SetTilesBlock(new BoundsInt(x, y, 0, w, h, 1), tiles);
		}

		/// <summary>
		/// 쿵쿵이(2 x 1). 중력 방향으로 밑(폭 1.53칸)에 코기가 보이면 0.2초 안에 닿게 내리찍고, 단단한 것(바닥, 상자)에 닿으면 천천히 돌아간다.
		/// 상자 없이는 못 지나간다(달리기, 꾀기 금지, progress.md 3-75장): 쿵쿵이마다 상자를 앞세워 밀고 지나가게 만든다.
		/// 천장에 매달 때는 ceilingBottom(천장 아랫면)을 주면 윗면이 천장에 붙는다. 바닥에 놓으면(floor=true) 뒤집힌 코기에게 위로 찍는다.
		/// </summary>
		public void Crusher(string name, float x, float surfaceY, bool onFloor = false)
		{
			Place(CrusherPath, name, _hazards, new Vector2(x, onFloor ? surfaceY + 0.5f : surfaceY - 0.5f));
		}

		/// <summary>꽃 점프대(1 x 1, 번짐이 닿아야 피고, 점프로 올라서야 약 3.3칸 튕긴다). 바닥 윗면에 놓는다(윗면이 바닥 + 1).</summary>
		public void BouncePad(string name, float x, float floorTop)
		{
			Place(BouncePadPath, name, _puzzle, new Vector2(x, floorTop + 0.5f));
		}

		/// <summary>이동 발판(3 x 1). 전원(수정)이 켜진 동안 travel만큼 왕복한다. center는 시작 위치의 그림 가운데.</summary>
		public global::PoweredMover Mover(string name, float x, float y, float travelX, float travelY, float speed)
		{
			GameObject go = Place(PoweredMoverPath, name, _puzzle, new Vector2(x, y));
			if (go == null)
			{
				return null;
			}

			global::PoweredMover mover = go.GetComponent<global::PoweredMover>();
			SerializedObject so = new SerializedObject(mover);
			so.FindProperty("travel").vector2Value = new Vector2(travelX, travelY);
			so.FindProperty("speed").floatValue = speed;
			so.FindProperty("startPowered").boolValue = false;
			so.ApplyModifiedPropertiesWithoutUndo();
			return mover;
		}

		/// <summary>쇠창살 레버(당길 때마다 열고 닫음, oneWay면 한 번만). onFlag를 주면 영구(다른 방의 창살이 따른다).</summary>
		public void GateLever(string name, float x, float floorTop, MonoBehaviour gate, bool oneWay, string onFlag)
		{
			GameObject go = Place(IronGateLeverPath, name, _puzzle, new Vector2(x, floorTop + 1f));
			if (go == null)
			{
				return;
			}

			SerializedObject so = new SerializedObject(go.GetComponent<PowerSwitch>());
			so.FindProperty("oneWay").boolValue = oneWay;
			so.FindProperty("startOn").boolValue = false;
			so.FindProperty("onFlagId").stringValue = onFlag ?? string.Empty;
			SerializedProperty targets = so.FindProperty("targets");
			targets.arraySize = gate != null ? 1 : 0;
			if (gate != null)
			{
				targets.GetArrayElementAtIndex(0).objectReferenceValue = gate;
			}

			so.ApplyModifiedPropertiesWithoutUndo();
		}

		// ---- 불꽃과 빛 장치(분홍 산맥, progress.md 3-76장)

		/// <summary>
		/// 불꽃(VolcanoFlame). 지형과 상자의 겉면을 따라 돈다(clockwise면 윗면에서 오른쪽으로). 겉면에서 0.5칸 떨어진 곳(윗면이면 윗면 + 0.5)에 놓는다.
		/// 바닥과 이어진 겉면에 놓으면 방 전체를 돌므로 떠 있는 바위(다른 지형에서 2칸 이상 떨어진)에 놓는다. 닿은 레버를 켜고 끄고, 봉화를 켠다.
		/// 한 바퀴 시간 = (바위 둘레 + π) / speed. 띠(불꽃이 지나는 곳)는 바위 겉면에서 1칸이다.
		/// </summary>
		public void Fireball(string name, float x, float y, bool clockwise, float speed = 5f)
		{
			GameObject go = Place(FireballPath, name, _hazards, new Vector2(x, y));
			if (go == null)
			{
				return;
			}

			SurfaceCrawler crawler = go.GetComponent<SurfaceCrawler>();
			SerializedObject so = new SerializedObject(crawler);
			so.FindProperty("moveClockwise").boolValue = clockwise;
			so.FindProperty("speed").floatValue = speed;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>
		/// 불꽃이 치는 레버(IronGateLever 프리팹, 당길 때마다 켜고 끈다). center는 레버 그림 가운데(2칸 높이): 바위 윗면에 세우면 (x, 윗면 + 1),
		/// 바위 밑면에 거꾸로 매달면 angle 180으로 (x, 밑면 − 1). 불꽃이 한 바퀴 돌 때마다 한 번 쳐서 대상이 번갈아 켜지고 꺼진다(박자 장치).
		/// </summary>
		public PowerSwitch FireLever(string name, float x, float centerY, float angle, bool startOn, MonoBehaviour target)
		{
			GameObject go = Place(IronGateLeverPath, name, _puzzle, new Vector2(x, centerY), angle);
			if (go == null)
			{
				return null;
			}

			PowerSwitch lever = go.GetComponent<PowerSwitch>();
			SerializedObject so = new SerializedObject(lever);
			so.FindProperty("oneWay").boolValue = false;
			so.FindProperty("startOn").boolValue = startOn;
			so.FindProperty("onFlagId").stringValue = string.Empty;
			so.FindProperty("focusCamera").boolValue = false;
			SetTargets(so.FindProperty("targets"), target);
			so.ApplyModifiedPropertiesWithoutUndo();
			return lever;
		}

		/// <summary>
		/// 발판 스위치(2칸 폭). x는 두 칸의 경계(정수), surface는 바닥 윗면(천장이면 천장 밑면, ceiling = true로 180도).
		/// powerWhilePressed면 눌린 동안 대상에 전원을 넣고(빛 대포, 문, 봉화 내리기), 아니면 끈다. playerCanPress를 끄면 상자만 누른다.
		/// </summary>
		public global::PressurePlate PressurePlate(string name, float x, float surface, bool ceiling, bool powerWhilePressed, bool playerCanPress, params MonoBehaviour[] targets)
		{
			GameObject go = Place(PressurePlatePath, name, _puzzle, new Vector2(x, surface), ceiling ? 180f : 0f);
			if (go == null)
			{
				return null;
			}

			global::PressurePlate plate = go.GetComponent<global::PressurePlate>();
			SerializedObject so = new SerializedObject(plate);
			so.FindProperty("powerWhilePressed").boolValue = powerWhilePressed;
			so.FindProperty("playerCanPress").boolValue = playerCanPress;
			SetTargets(so.FindProperty("targets"), targets);
			so.ApplyModifiedPropertiesWithoutUndo();
			return plate;
		}

		/// <summary>
		/// 빛 대포(1칸 단단한 블록). cell은 블록 칸(왼쪽 아래), angle은 쏘는 방향(0 오른쪽, 90 위, 180 왼쪽, -90 아래).
		/// 빛줄기는 블록 앞면에서 시작해 칸 가운데 줄(cell + 0.5)을 지난다. startPowered를 끄고 발판이나 레버의 대상으로 넣어 켠다.
		/// </summary>
		public LaserEmitter LightEmitter(string name, int cellX, int cellY, float angle, bool startPowered)
		{
			GameObject go = Place(LightBeamSetup.EmitterPath, name, _puzzle, new Vector2(cellX + 0.5f, cellY + 0.5f), angle);
			if (go == null)
			{
				return null;
			}

			LaserEmitter emitter = go.GetComponent<LaserEmitter>();
			SerializedObject so = new SerializedObject(emitter);
			so.FindProperty("startPowered").boolValue = startPowered;
			so.ApplyModifiedPropertiesWithoutUndo();
			return emitter;
		}

		/// <summary>빛 받이(1칸 단단한 블록). latch면 한 번 닿으면 계속 켜짐(방 기억), invert면 닿는 동안 대상을 끈다.</summary>
		public LaserReceiver LightReceiver(string name, int cellX, int cellY, bool latch, bool invert, params MonoBehaviour[] targets)
		{
			GameObject go = Place(LightBeamSetup.ReceiverPath, name, _puzzle, new Vector2(cellX + 0.5f, cellY + 0.5f));
			if (go == null)
			{
				return null;
			}

			LaserReceiver receiver = go.GetComponent<LaserReceiver>();
			SerializedObject so = new SerializedObject(receiver);
			so.FindProperty("latch").boolValue = latch;
			so.FindProperty("invertSignal").boolValue = invert;
			SetTargets(so.FindProperty("targets"), targets);
			so.ApplyModifiedPropertiesWithoutUndo();
			return receiver;
		}

		/// <summary>
		/// 회전 거울(1칸 트리거, 코기와 상자는 지나간다). cell은 칸(왼쪽 아래), slash면 '/'(오른쪽으로 오던 빛이 위로), 아니면 '\'.
		/// playerCanRotate면 E로, fireRotates면 불꽃이 지날 때마다 돈다. 레버나 발판의 대상으로 넣으면 전원이 들어온 동안 반대 모양이다.
		/// </summary>
		public global::RotatingMirror RotatingMirror(string name, int cellX, int cellY, bool slash, bool playerCanRotate, bool fireRotates)
		{
			GameObject go = Place(LightBeamSetup.RotatingMirrorPath, name, _puzzle, new Vector2(cellX + 0.5f, cellY + 0.5f));
			if (go == null)
			{
				return null;
			}

			SetMirrorShape(go, slash, "Plate");
			global::RotatingMirror rotating = go.GetComponent<global::RotatingMirror>();
			SerializedObject so = new SerializedObject(rotating);
			so.FindProperty("playerCanRotate").boolValue = playerCanRotate;
			so.FindProperty("fireRotates").boolValue = fireRotates;
			so.ApplyModifiedPropertiesWithoutUndo();
			return rotating;
		}

		/// <summary>거울 상자(밀 수 있는 상자에 양면 거울). followsGravity면 반전을 따르는 상자. slash면 '/', 아니면 '\'. 불꽃은 다른 상자처럼 겉면을 탄다.</summary>
		public void MirrorCube(string name, float x, float floorTop, bool followsGravity, bool slash)
		{
			GameObject go = Place(followsGravity ? LightBeamSetup.MirrorCubeFollowPath : LightBeamSetup.MirrorCubeFixedPath, name, _puzzle, new Vector2(x, floorTop + 0.5f));
			if (go != null)
			{
				SetMirrorShape(go, slash, "MirrorPlate");
			}
		}

		private static void SetMirrorShape(GameObject go, bool slash, string plateName)
		{
			LaserMirror mirror = go.GetComponent<LaserMirror>();
			SerializedObject so = new SerializedObject(mirror);
			so.FindProperty("slash").boolValue = slash;
			so.ApplyModifiedPropertiesWithoutUndo();
			Transform plate = go.transform.Find(plateName);
			if (plate != null)
			{
				plate.localRotation = Quaternion.Euler(0f, 0f, slash ? 0f : -90f);
			}
		}

		/// <summary>서 있는 봉화. 루트는 바닥 윗면(그림 아래 가운데). 트리거(받침부터 불길까지)는 바닥 + 0.05 ~ 1.35라 바닥 + 0.5 높이의 빛줄기가 닿는다. 불이나 빛이 닿으면 litFlag를 켠다.</summary>
		public Beacon Beacon(string name, float x, float floorTop, string litFlag, string toast)
		{
			GameObject go = Place(LightBeamSetup.BeaconPath, name, _puzzle, new Vector2(x, floorTop));
			return go != null ? SetupBeacon(go, litFlag, toast, 0f, 0f) : null;
		}

		/// <summary>
		/// 매달린 봉화. center는 바구니 가운데(트리거는 center − 0.48 ~ + 0.38). 사슬은 바구니 위 chainLength칸(천장에 닿게).
		/// lowerDistance > 0이면 발판이나 레버의 대상으로 넣어 전원이 들어온 동안 그만큼 내려온다.
		/// </summary>
		public Beacon HangingBeacon(string name, float x, float centerY, string litFlag, string toast, float chainLength, float lowerDistance)
		{
			GameObject go = Place(LightBeamSetup.HangingBeaconPath, name, _puzzle, new Vector2(x, centerY));
			return go != null ? SetupBeacon(go, litFlag, toast, chainLength, lowerDistance) : null;
		}

		/// <summary>
		/// 봉화 문(정의 Style = Beacon)의 number번 열쇠를 맡는 서 있는 문 봉화(돌기둥 위 금빛 왕관 그릇, 문의 불꽃 무늬, 1.5칸 폭, progress.md 3-80장).
		/// 루트는 바닥 윗면. 트리거는 바닥 + 0.05 ~ 1.75(위에서 오는 빛은 그릇 테두리에서 멈춘다). 불꽃과 빛으로만 켜진다.
		/// </summary>
		public global::Beacon DoorBeacon(string name, float x, float floorTop, KeyDoorDefinition door, int number)
		{
			GameObject go = Place(LightBeamSetup.DoorBeaconPath, name, _puzzle, new Vector2(x, floorTop));
			global::Beacon beacon = go != null ? SetupBeacon(go, null, null, 0f, 0f) : null;
			BeaconKey(beacon, door, number);
			return beacon;
		}

		/// <summary>
		/// 매달린 문 봉화. center와 트리거는 보통 매달린 봉화와 같고(그릇 테두리 높이도 같다) 그림 밑에 문의 불꽃 무늬가 매달린다.
		/// 사슬은 그림 위 고리(center + 0.97)에서 시작하므로 같은 천장에 닿게 하려면 보통 매달린 봉화보다 chainLength가 0.52칸 짧다.
		/// </summary>
		public global::Beacon HangingDoorBeacon(string name, float x, float centerY, KeyDoorDefinition door, int number, float chainLength, float lowerDistance)
		{
			GameObject go = Place(LightBeamSetup.HangingDoorBeaconPath, name, _puzzle, new Vector2(x, centerY));
			global::Beacon beacon = go != null ? SetupBeacon(go, null, null, chainLength, lowerDistance) : null;
			BeaconKey(beacon, door, number);
			return beacon;
		}

		/// <summary>봉화가 타오를 때 전원을 넣을 대상(쇠창살, 문, 빛 대포 등). 플래그 없는 봉화는 화로처럼 이번 방문 동안만 켜져 있다.</summary>
		public void BeaconTargets(global::Beacon beacon, params MonoBehaviour[] targets)
		{
			if (beacon == null)
			{
				return;
			}

			SerializedObject so = new SerializedObject(beacon);
			SetTargets(so.FindProperty("targets"), targets);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>
		/// 봉화가 봉화 문(정의 Style = Beacon)의 number번 열쇠를 맡게 한다. 타오르면 그 열쇠를 얻고 문에 불꽃 표시가 생기는 것을 보여 준다.
		/// 타오른 기록은 열쇠 플래그라 봉화의 litFlag와 toast는 비워서 만든다(progress.md 3-79장).
		/// </summary>
		public void BeaconKey(global::Beacon beacon, KeyDoorDefinition door, int number)
		{
			if (beacon == null || door == null)
			{
				_notes.Add("봉화 문 정의나 봉화가 없어 봉화 열쇠를 정하지 못했습니다");
				return;
			}

			SerializedObject so = new SerializedObject(beacon);
			so.FindProperty("keyDoor").objectReferenceValue = door;
			so.FindProperty("keyNumber").intValue = number;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		private global::Beacon SetupBeacon(GameObject go, string litFlag, string toast, float chainLength, float lowerDistance)
		{
			global::Beacon beacon = go.GetComponent<global::Beacon>();
			SerializedObject so = new SerializedObject(beacon);
			so.FindProperty("litFlagId").stringValue = litFlag ?? string.Empty;
			so.FindProperty("litToast").stringValue = toast ?? string.Empty;
			if (chainLength > 0f)
			{
				so.FindProperty("chainLength").floatValue = chainLength;
			}

			so.FindProperty("lowerDistance").floatValue = lowerDistance;
			so.ApplyModifiedPropertiesWithoutUndo();
			InvokeLayout(beacon, "ApplyLayout");
			return beacon;
		}

		private static void SetTargets(SerializedProperty list, params MonoBehaviour[] targets)
		{
			list.arraySize = 0;
			if (targets == null)
			{
				return;
			}

			foreach (MonoBehaviour target in targets)
			{
				if (target == null)
				{
					continue;
				}

				list.arraySize++;
				list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = target;
			}
		}

		private GameObject Place(string path, string name, Transform parent, Vector2 position, float angle = 0f)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			if (prefab == null)
			{
				_notes.Add("프리팹이 없습니다: " + path);
				return null;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = name;
			go.transform.SetParent(parent, false);
			go.transform.position = new Vector3(position.x, position.y, 0f);
			go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
			return go;
		}

		/// <summary>지름길 빗장. E로 풀면 door_cave_shortcut_open이 켜진다(영구).</summary>
		public void Latch(string name, float x, float floorTop)
		{
			GameObject go = NewInteractable(name, _puzzle, x, floorTop + 0.5f, new Vector2(2f, 2f));
			NewSpriteChild(go.transform, "Visual", LatchSprite, 1, baseOnFloorY: floorTop);

			NpcDialogue npc = go.AddComponent<NpcDialogue>();
			SerializedObject so = new SerializedObject(npc);
			so.FindProperty("speakerName").stringValue = string.Empty;
			so.FindProperty("facePlayer").boolValue = false;
			so.FindProperty("bobHeight").floatValue = 0f;
			SerializedProperty stages = so.FindProperty("stages");
			stages.arraySize = 2;
			SetStage(stages.GetArrayElementAtIndex(0), "빗장 걸림",
				null, new[] { FlagIds.DoorCaveShortcutOpen },
				new[] { "굵은 빗장이 걸려 있다.", "벗겨 내자 어딘가에서 무거운 문이 풀리는 소리가 났다." },
				FlagIds.DoorCaveShortcutOpen);
			SetStage(stages.GetArrayElementAtIndex(1), "빗장 풀림",
				new[] { FlagIds.DoorCaveShortcutOpen }, null,
				new[] { "빗장은 이미 벗겨져 있다." }, null);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>오두막 그림(충돌 없는 배경). 광장의 열쇠 문 뒤에 놓는다.</summary>
		public void HutDecor(float centerX, float floorTop)
		{
			NewSpriteChild(_decor, "HutVisual", HutSprite, -1, baseOnFloorY: floorTop, worldX: centerX);
		}

		/// <summary>
		/// 갇혀 있던 이(오두막 안, NpcDialogue). 처음 말을 걸면 npc_cave_captive_freed를 켜서 오두막 뒷문(쇠창살)을 연다.
		/// 대사는 임시다. 정체(허브의 손전등으로 할지)는 정하지 않았다.
		/// </summary>
		public void Captive(string name, float x, float floorTop)
		{
			GameObject go = NewInteractable(name, _puzzle, x, floorTop + 1f, new Vector2(2.5f, 2.4f));
			NewSpriteChild(go.transform, "Visual", NpcSprite, 2, baseOnFloorY: floorTop);

			NpcDialogue npc = go.AddComponent<NpcDialogue>();
			SerializedObject so = new SerializedObject(npc);
			so.FindProperty("speakerName").stringValue = "갇혀 있던 이";
			SerializedProperty stages = so.FindProperty("stages");
			stages.arraySize = 2;
			SetStage(stages.GetArrayElementAtIndex(0), "구출",
				null, new[] { FlagIds.NpcCaveCaptiveFreed },
				new[]
				{
					"(임시) 문을 열어 줘서 고마워! 꼼짝없이 갇혀 있었어.",
					"뒷문을 열어 둘게. 갱도를 따라 내려가면 우물 바닥이야.",
					"우물 바닥의 승강기를 움직이면 동굴 입구까지 한 번에 올라갈 수 있어.",
				},
				FlagIds.NpcCaveCaptiveFreed);
			SetStage(stages.GetArrayElementAtIndex(1), "구출 후",
				new[] { FlagIds.NpcCaveCaptiveFreed }, null,
				new[] { "(임시) 우물 바닥의 승강기 레버를 찾아 봐." }, null);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>챕터 끝의 틈(RiftPlug 프리팹). 막으면 restoredFlag(area_*_restored)가 켜진다.</summary>
		public void RiftPlug(float x, string restoredFlag)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RiftPlugPath);
			if (prefab == null)
			{
				_notes.Add("RiftPlug 프리팹이 없어 SLOT_RiftPlug만 만들었습니다");
				Slot("SLOT_RiftPlug", x, 2f);
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = "Rift";
			go.transform.SetParent(_puzzle, false);
			// 높이는 프리팹이 가진 값(바닥 y=0 기준)을 그대로 쓰고 x만 맞춘다.
			go.transform.position = new Vector3(x, prefab.transform.position.y, 0f);

			RiftPlug plug = go.GetComponent<RiftPlug>();
			SerializedObject so = new SerializedObject(plug);
			so.FindProperty("restoredFlagId").stringValue = restoredFlag;
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		// ---- 내부 도우미

		private GameObject NewInteractable(string name, Transform parent, float x, float y, Vector2 triggerSize)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(parent, false);
			go.transform.position = new Vector3(x, y, 0f);
			int layer = LayerMask.NameToLayer("Interactable");
			if (layer >= 0)
			{
				go.layer = layer;
			}

			BoxCollider2D box = go.AddComponent<BoxCollider2D>();
			box.isTrigger = true;
			box.size = triggerSize;
			return go;
		}

		private GameObject NewSpriteChild(Transform parent, string name, string spritePath, int sortingOrder, float? baseOnFloorY = null, float? worldX = null)
		{
			Sprite sprite = LoadSprite(spritePath);
			GameObject go = new GameObject(name);
			go.transform.SetParent(parent, false);

			SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
			sr.sprite = sprite;
			sr.sortingOrder = sortingOrder;
			SetLit(sr);

			Vector3 position = parent.position;
			if (worldX.HasValue)
			{
				position.x = worldX.Value;
			}

			if (baseOnFloorY.HasValue && sprite != null)
			{
				// 그림의 바닥이 바닥면에 닿도록(피벗이 어디든 맞는다).
				position.y = baseOnFloorY.Value - sprite.bounds.min.y;
			}

			go.transform.position = position;
			return go;
		}

		private static Sprite LoadSprite(string path)
		{
			Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
			if (sprite == null)
			{
				Debug.LogWarning(Tag + "임시 그림을 찾지 못했습니다: " + path);
			}

			return sprite;
		}

		private static void SetLit(SpriteRenderer renderer)
		{
			Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
			if (lit != null)
			{
				renderer.sharedMaterial = lit;
			}
		}

		private static void SetStage(SerializedProperty stage, string label, string[] requires, string[] forbids, string[] lines, string setFlagAfter)
		{
			stage.FindPropertyRelative("label").stringValue = label;
			SetStrings(stage.FindPropertyRelative("requiresFlags"), requires);
			SetStrings(stage.FindPropertyRelative("forbidsFlags"), forbids);
			SetStrings(stage.FindPropertyRelative("lines"), lines);
			stage.FindPropertyRelative("setFlagAfter").stringValue = setFlagAfter ?? string.Empty;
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

		private GameObject FindRoot(string name)
		{
			foreach (GameObject root in Scene.GetRootGameObjects())
			{
				if (root.name == name)
				{
					return root;
				}
			}

			return null;
		}

		private Transform NewGroup(string name, Transform parent)
		{
			GameObject go = new GameObject(name);
			if (parent == null)
			{
				SceneManager.MoveGameObjectToScene(go, Scene);
			}
			else
			{
				go.transform.SetParent(parent, false);
			}

			go.transform.position = Vector3.zero;
			return go.transform;
		}
	}

}
