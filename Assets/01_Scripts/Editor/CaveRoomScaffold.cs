using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

/// <summary>
/// 동굴(챕터 2) 방의 "틀"을 만드는 에디터 도구. 연결된 방, 문과 입구, 진행 플래그, 조명, 체크포인트, 단순한 지형 뼈대만 만든다.
/// 퍼즐과 함정은 채우지 않는다(방마다 Slots 그룹에 SLOT_* 빈 오브젝트로 자리만 표시한다).
///
/// 메뉴
/// - Tools/Corgi/Cave/Build Chapter Frame : 동굴 방 8개(Cave_C01~C03, P01~P03, Ability, Rift)를 만든다.
///   이미 있는 씬은 덮어쓰지 않고 건너뛴다. 예외는 Cave_C01: 루트에 PlaceholderRoom이 있는 임시 방일 때만 교체한다.
///   (파일 내용만 바꾸고 .meta를 유지하므로 빌드 설정과 튜토리얼 2의 문 연결이 그대로 유효하다.)
/// - Tools/Corgi/Cave/New Cave Room... : 이름, 크기, 좌우 문 대상을 정해 같은 구조의 빈 방 하나를 만든다.
/// - Tools/Corgi/Cave/Make RiftPlug Prefab : Meadow_Rift의 틈을 복제해 재사용 프리팹(World/Rift/RiftPlug)으로 만든다.
///
/// 방 구조: {씬 이름}Root 아래에 Doors, Checkpoints, Signs, Decor, Lights, Hazards, Puzzle, Slots 그룹과 RoomInfo가 있다.
/// 좌표: 방 안쪽이 x 0..W-1, y 0..H-1이고 바닥 윗면이 y=0이다(벽과 바닥은 두께 3). 지형은 RootGrid/WallTilemap에 RetroCave 룰 타일로 칠한다.
/// 씬 파일은 Template.unity를 복사해 만든다(기존 방과 같은 방식).
/// </summary>
public static class CaveRoomScaffold
{
	private const string Tag = "[CaveRoomScaffold] ";

	private const string TemplatePath = "Assets/00_Scenes/template/Template.unity";
	private const string CaveFolder = "Assets/00_Scenes/World/02_Cave";
	private const string MeadowRiftScene = "Assets/00_Scenes/World/01_Meadow/Meadow_Rift.unity";
	private const string RuleTilePath = "Assets/02_Resources/Tilemap/RetroCave/RetroCave_rules_0.asset";

	private const string PrefabRoot = "Assets/04_Prefabs/Prefabs/";
	private const string OpenDoorPath = PrefabRoot + "Doors/ClearDoor/OpenDoor.prefab";
	private const string GatedDoorPath = PrefabRoot + "Doors/ClearDoor/GatedDoor.prefab";
	private const string SavePointPath = PrefabRoot + "World/SavePoint/RoomSavePoint.prefab";
	private const string SignPath = PrefabRoot + "World/Sign/Sign.prefab";
	private const string TorchPath = PrefabRoot + "World/Torch/Torch.prefab";
	private const string BackgroundPath = PrefabRoot + "World/Backgrounds/cave/CaveBackground.prefab";
	private const string PlayerStartPath = PrefabRoot + "Characters/PlayerStart.prefab";
	private const string RiftPlugFolder = PrefabRoot + "World/Rift";
	private const string RiftPlugPath = RiftPlugFolder + "/RiftPlug.prefab";

	// 임시 그림(전용 그림이 생기면 교체한다).
	private const string HutSprite = "Assets/02_Resources/Sprites/Props/HubProps/hut_a.png";
	private const string NpcSprite = "Assets/02_Resources/Sprites/Props/HubProps/flashlight.png";
	private const string SealedDoorSprite = "Assets/02_Resources/Sprites/Props/TutorialProps/sealed_door.png";
	private const string LatchSprite = "Assets/02_Resources/Sprites/Props/TutorialProps/crate.png";
	private const string PartSprite = "Assets/02_Resources/Sprites/Props/TutorialProps/jar.png";
	private const string GemSprite = "Assets/02_Resources/Sprites/Props/HubProps/gem_cave.png";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

	private const int WallThickness = 3;
	private const float DarkGlobalLight = 0.5f;

	// ------------------------------------------------------------------ 메뉴

	[MenuItem("Tools/Corgi/Cave/Build Chapter Frame")]
	public static void BuildChapterFrame()
	{
		if (!CanRun())
		{
			return;
		}

		EnsureRiftPlugPrefab();

		string[] names = { "Cave_C01", "Cave_C02", "Cave_C03", "Cave_P01", "Cave_P02", "Cave_P03", "Cave_Ability", "Cave_Rift" };
		int built = 0;
		int skipped = 0;
		foreach (string name in names)
		{
			if (BuildRoom(name))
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

	/// <summary>"New Cave Room..." 창이 부르는 입구. 좌우 문 대상 씬이 비어 있으면 그 문은 만들지 않는다.</summary>
	public static bool BuildBlankRoom(string sceneName, int width, int height, string leftDoorTarget, string rightDoorTarget)
	{
		if (!CanRun())
		{
			return false;
		}

		return BuildRoom(sceneName, new BlankOptions
		{
			width = Mathf.Max(24, width),
			height = Mathf.Max(14, height),
			leftTarget = leftDoorTarget,
			rightTarget = rightDoorTarget,
		});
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

	private static bool BuildRoom(string sceneName, BlankOptions? blank = null)
	{
		string path = $"{CaveFolder}/{sceneName}.unity";
		bool exists = File.Exists(path);
		if (exists)
		{
			bool placeholder = sceneName == "Cave_C01" && IsPlaceholderScene(path);
			if (!placeholder)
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

		if (!AssetDatabase.IsValidFolder(CaveFolder))
		{
			Debug.LogError($"{Tag}폴더가 없습니다: {CaveFolder}");
			return false;
		}

		// 템플릿 내용만 복사한다. 이미 있는 씬(임시 방)이면 .meta(GUID)는 그대로 남는다.
		File.Copy(Path.GetFullPath(TemplatePath), Path.GetFullPath(path), true);
		AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

		Scene previousActive = SceneManager.GetActiveScene();
		Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
		try
		{
			SceneManager.SetActiveScene(scene);
			Ctx c = new Ctx(sceneName, scene);
			if (blank.HasValue)
			{
				BuildBlank(c, blank.Value);
			}
			else
			{
				BuildPreset(c);
			}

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

	// ------------------------------------------------------------------ 방 목록

	private static void BuildPreset(Ctx c)
	{
		switch (c.SceneName)
		{
			case "Cave_C01": BuildC01(c); break;
			case "Cave_C02": BuildC02(c); break;
			case "Cave_C03": BuildC03(c); break;
			case "Cave_P01": BuildP01(c); break;
			case "Cave_P02": BuildP02(c); break;
			case "Cave_P03": BuildP03(c); break;
			case "Cave_Ability": BuildAbility(c); break;
			case "Cave_Rift": BuildRift(c); break;
			default:
				throw new InvalidOperationException("알 수 없는 동굴 방: " + c.SceneName);
		}
	}

	/// <summary>Cave_C01: 입구 야영지. 평지에 화톳불. 튜토리얼 2에서 들어오는 방이라 문과 입구 이름을 바꾸지 않는다.</summary>
	private static void BuildC01(Ctx c)
	{
		c.Setup(36, 14, "동굴 야영지");
		c.Spawn(6.5f, 0f);

		c.Door("Door_ToMeadowStart2", 3.5f, 0f, "Meadow_Start 2");
		c.Door("Door_ToC02", 32.5f, 0f, "Cave_C02");
		c.Door("Door_Shortcut_ToC03", 26.5f, 0f, "Cave_C03", null, FlagIds.DoorCaveShortcutOpen, "반대편에서 빗장이 걸려 있다.");

		c.SavePoint("Bonfire", 15.5f, 0f, "save_cave_c01");
		c.Torch(9.5f, 2.2f);
		c.Torch(21.5f, 2.2f);
		c.Torch(29.5f, 2.2f);
		c.Sign("Sign_Camp", 7.5f, 0f, "(임시) 동굴 입구다.\n불가에서 쉬어 가자. [E] 저장");
	}

	/// <summary>
	/// Cave_C02: 망자의 거리. 윗길(지붕, 윗면 y=12)과 그 아래 아랫길(거리)이 겹쳐 있다.
	/// 윗길은 중간(x 50~61)이 골짜기로 끊겨 있고, 골짜기에서 오른쪽 계단을 올라 이어진다. 골짜기 바닥에서 왼쪽으로 가면 아랫길(막다른 곳)이다.
	/// 윗길 중간(x 38~40)의 구멍으로도 아랫길로 떨어질 수 있다. 오른쪽 끝에서 계단으로 내려가 출구(y=0)에 닿는다.
	/// 모든 단차는 1칸이라 능력 없이 지나갈 수 있다. 위험물과 함정은 Slots 위치에 채운다.
	/// </summary>
	private static void BuildC02(Ctx c)
	{
		c.Setup(104, 24, "망자의 거리");

		c.Fill(0, 9, 50, 3);          // 윗길(지붕) 왼쪽: x 0..49
		c.Carve(38, 9, 3, 3);         // 윗길의 낙하 구멍 x 38..40
		for (int i = 0; i < 12; i++)  // 골짜기 계단(아랫길 → 윗길): x 50..61, 높이 1..12
		{
			c.Fill(50 + i, 0, 1, i + 1);
		}

		c.Fill(62, 0, 2, 12);         // 윗길 오른쪽 x 62..63 (아래는 채움)
		for (int i = 0; i < 11; i++)  // 내려가는 계단: x 64..74, 높이 11..1
		{
			c.Fill(64 + i, 0, 1, 11 - i);
		}

		c.Spawn(6.5f, 12f);
		c.Door("Door_ToC01", 3.5f, 12f, "Cave_C01");
		c.Door("Door_ToC03", 100.5f, 0f, "Cave_C03");

		c.Checkpoint("Checkpoint_Roof", 30.5f, 12f, "save_cave_c02_a");
		c.Checkpoint("Checkpoint_Exit", 84.5f, 0f, "save_cave_c02_b");

		foreach (float x in new[] { 12.5f, 24.5f, 36.5f, 46.5f })
		{
			c.Torch(x, 14.2f);
		}

		foreach (float x in new[] { 10.5f, 25.5f, 40.5f })
		{
			c.Torch(x, 3.2f);
		}

		c.Torch(80.5f, 2.2f);
		c.Torch(92.5f, 2.2f);

		c.Sign("Sign_Street", 8.5f, 12f, "(임시) 지붕 위의 길과 아래의 거리가 있다.");
		c.Slot("SLOT_Gap_UpperLane", 24.5f, 12.5f);
		c.Slot("SLOT_Hazard_Street", 25.5f, 1f);
		c.Slot("SLOT_StreetReward", 3.5f, 1f);
		c.Slot("SLOT_Hazard_Descent", 69.5f, 6f);
	}

	/// <summary>Cave_C03: 광장. 화톳불, 지름길 빗장과 문, 잠긴 오두막과 갇힌 이, 재료 방 문 3개, 능력 방 문.</summary>
	private static void BuildC03(Ctx c)
	{
		c.Setup(72, 16, "동굴 광장");
		c.Spawn(6.5f, 0f);

		c.Door("Door_ToC02", 3.5f, 0f, "Cave_C02");
		c.SavePoint("Bonfire", 10.5f, 0f, "save_cave_c03");

		// 지름길: 빗장을 풀면 야영지(C01)로 가는 문이 C03와 C01 양쪽에서 열린다.
		c.Latch("ShortcutLatch", 15.5f, 0f);
		c.Door("Door_Shortcut_ToC01", 19.5f, 0f, "Cave_C01", null, FlagIds.DoorCaveShortcutOpen, "빗장이 걸려 있다.");

		// 잠긴 오두막과 갇힌 이.
		c.Hut(33.5f, 0f);

		// 재료 방 문 3개.
		c.Door("Door_ToP01", 45.5f, 0f, "Cave_P01");
		c.Door("Door_ToP02", 51.5f, 0f, "Cave_P02");
		c.Door("Door_ToP03", 57.5f, 0f, "Cave_P03");

		// 갇힌 이를 구하면 능력 방으로 가는 문이 열린다.
		c.Door("Door_ToAbility", 67.5f, 0f, "Cave_Ability", null, FlagIds.NpcCaveCaptiveFreed, "굳게 잠겨 있다.");

		c.Torch(13.5f, 2.2f);
		c.Torch(27.5f, 2.2f);
		c.Torch(48.5f, 2.2f);
		c.Torch(63.5f, 2.2f);
		c.Sign("Sign_Plaza", 8.5f, 0f, "(임시) 광장이다.\n오두막에 누군가 갇혀 있다. 재료 세 개가 필요하다.");
		c.Slot("SLOT_Plaza_Decor", 40.5f, 1f);
	}

	private static void BuildP01(Ctx c)
	{
		c.Setup(40, 14, "재료 방 A");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC03", 3.5f, 0f, "Cave_C03");
		c.Fill(18, 0, 5, 1);
		c.Checkpoint("Checkpoint_A", 14.5f, 0f, "save_cave_p01_a");
		c.KeyItem("KeyItem_PartA", 35.5f, 0.9f, FlagIds.ItemCavePartA, "재료 A");
		c.Torch(10.5f, 2.2f);
		c.Torch(30.5f, 2.2f);
		c.Slot("SLOT_Puzzle", 20.5f, 3f);
	}

	private static void BuildP02(Ctx c)
	{
		c.Setup(40, 14, "재료 방 B");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC03", 3.5f, 0f, "Cave_C03");
		c.Fill(16, 0, 1, 1);
		c.Fill(17, 0, 1, 2);
		c.Fill(18, 0, 1, 3);
		c.Fill(19, 0, 21, 3);
		c.Checkpoint("Checkpoint_A", 12.5f, 0f, "save_cave_p02_a");
		c.KeyItem("KeyItem_PartB", 36.5f, 3.9f, FlagIds.ItemCavePartB, "재료 B");
		c.Torch(10.5f, 2.2f);
		c.Torch(28.5f, 5.2f);
		c.Slot("SLOT_Puzzle", 26.5f, 6f);
	}

	private static void BuildP03(Ctx c)
	{
		c.Setup(40, 20, "재료 방 C");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC03", 3.5f, 0f, "Cave_C03");
		for (int i = 0; i < 12; i++)
		{
			c.Fill(10 + i, 0, 1, i + 1);
		}

		c.Fill(22, 0, 18, 12);
		c.Checkpoint("Checkpoint_A", 6.5f, 0f, "save_cave_p03_a");
		c.KeyItem("KeyItem_PartC", 36.5f, 12.9f, FlagIds.ItemCavePartC, "재료 C");
		c.Torch(8.5f, 2.2f);
		c.Torch(30.5f, 14.2f);
		c.Slot("SLOT_Puzzle", 14.5f, 8f);
	}

	/// <summary>Cave_Ability: 능력 획득 방의 빈 슬롯. 능력 ID가 정해지면 SLOT 자리에 AbilityPickup 프리팹을 놓는다.</summary>
	private static void BuildAbility(Ctx c)
	{
		c.Setup(48, 20, "동굴 끝 (능력 방)");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC03", 3.5f, 0f, "Cave_C03");

		for (int i = 0; i < 6; i++)   // 알코브로 오르는 계단 x 24..29, 높이 1..6
		{
			c.Fill(24 + i, 0, 1, i + 1);
		}

		c.Fill(30, 0, 18, 6);         // 알코브 x 30..47, 윗면 y=6
		c.Door("Door_ToRift", 45.5f, 6f, "Cave_Rift");

		c.SavePoint("Bonfire", 10.5f, 0f, "save_cave_ability");
		c.Checkpoint("Checkpoint_Alcove", 33.5f, 6f, "save_cave_ability_a");
		c.Torch(14.5f, 2.2f);
		c.Torch(36.5f, 8.2f);

		c.Slot("SLOT_AbilityPickup", 38.5f, 7f);
		c.Slot("SLOT_AbilityExit", 44.5f, 18f);
		c.Slot("SLOT_AbilityTest", 18.5f, 1f);
	}

	/// <summary>Cave_Rift: 챕터 끝. 종합 시험 구간 슬롯 + 틈(area_cave_restored를 켠다) + 막은 뒤 열리는 허브 지름길 문.</summary>
	private static void BuildRift(Ctx c)
	{
		c.Setup(80, 14, "동굴의 틈");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToAbility", 3.5f, 0f, "Cave_Ability");

		c.Checkpoint("Checkpoint_A", 20.5f, 0f, "save_cave_rift_a");
		c.Checkpoint("Checkpoint_B", 40.5f, 0f, "save_cave_rift_b");
		c.Checkpoint("Checkpoint_C", 62.5f, 0f, "save_cave_rift_c");

		c.RiftPlug(72.5f);
		c.Door("Door_ToHub_Shortcut", 77.5f, 0f, "Hub_Village", "from_Meadow_Start 2", FlagIds.AreaCaveRestored, "아직 열리지 않는다");

		foreach (float x in new[] { 12.5f, 30.5f, 50.5f, 68.5f })
		{
			c.Torch(x, 2.2f);
		}

		c.Slot("SLOT_TestSection1", 28.5f, 1f);
		c.Slot("SLOT_TestSection2", 48.5f, 1f);
		c.Slot("SLOT_TestSection3", 58.5f, 1f);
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

	private sealed class Ctx
	{
		public readonly string SceneName;
		public readonly Scene Scene;
		public int Width;
		public int Height;

		private string _displayName;
		private Tilemap _wall;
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

		public Ctx(string sceneName, Scene scene)
		{
			SceneName = sceneName;
			Scene = scene;
		}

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

				// 스크립트로 칠한 타일맵은 콜라이더가 안 생길 수 있어서 껐다 켜고 합친 콜라이더를 다시 만든다(progress.md 5장).
				TilemapCollider2D tilemapCollider = _wall.GetComponent<TilemapCollider2D>();
				if (tilemapCollider != null)
				{
					tilemapCollider.enabled = false;
					tilemapCollider.enabled = true;
				}

				CompositeCollider2D composite = _wall.GetComponent<CompositeCollider2D>();
				if (composite != null)
				{
					composite.GenerateGeometry();
				}

				EditorUtility.SetDirty(_wall);
			}
		}

		// ---- 지형

		/// <summary>안쪽 좌표(x, y, 폭, 높이)를 단단한 타일로 채운다. 바닥 윗면이 y=0이다.</summary>
		public void Fill(int x, int y, int w, int h)
		{
			SetBlock(x, y, w, h, _tile);
		}

		/// <summary>채워 둔 타일을 비운다(구멍을 낸다).</summary>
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
			_tile = AssetDatabase.LoadAssetAtPath<TileBase>(RuleTilePath);
			if (_tile == null)
			{
				_notes.Add("RuleTile을 찾지 못해 지형을 칠하지 못했습니다: " + RuleTilePath);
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
			GameObject go = FindRoot("Global Light 2D");
			Light2D light = go != null ? go.GetComponent<Light2D>() : null;
			if (light == null)
			{
				_notes.Add("Global Light 2D를 찾지 못했습니다");
				return;
			}

			light.intensity = DarkGlobalLight;
			EditorUtility.SetDirty(light);
		}

		private void PlaceBackground()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BackgroundPath);
			if (prefab == null)
			{
				_notes.Add("동굴 배경 프리팹이 없습니다");
				return;
			}

			GameObject bg = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			bg.transform.position = Vector3.zero;

			Vector2 center = new Vector2(Width * 0.5f, Height * 0.5f);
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
			so.FindProperty("area").enumValueIndex = (int)RoomArea.Cave;
			so.FindProperty("displayName").stringValue = _displayName;
			so.FindProperty("respawnMode").enumValueIndex = (int)RespawnMode.Entrance;
			so.FindProperty("restoredJumpBonus").boolValue = false;
			// 광장(오두막)과 같은 방에서 우회하지 못하게 막는 것은 방 안의 충돌체로 한다. 능력은 기본 허용.
			so.FindProperty("allowGravityFlip").boolValue = true;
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
		/// 문 하나. arrivalId는 이 문 안의 입구 ID(다른 방에서 이 문으로 넘어와 도착하는 자리)이고,
		/// 비우면 from_{대상 씬} 규칙으로 정한다. targetEntranceId는 대상 방에서 도착할 입구를 직접 지정할 때만 쓴다.
		/// requiredFlag가 있으면 조건부 문(GatedDoor)이다.
		/// </summary>
		public void Door(string name, float x, float floorTop, string targetScene, string targetEntranceId = null, string requiredFlag = null, string lockedMessage = null)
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

			RoomExit exit = go.GetComponent<RoomExit>();
			SerializedObject exitObject = new SerializedObject(exit);
			exitObject.FindProperty("targetScene").stringValue = targetScene;
			exitObject.FindProperty("targetEntranceId").stringValue = targetEntranceId ?? string.Empty;
			if (gated)
			{
				exitObject.FindProperty("requiredFlagId").stringValue = requiredFlag;
				if (!string.IsNullOrEmpty(lockedMessage))
				{
					exitObject.FindProperty("lockedMessage").stringValue = lockedMessage;
				}
			}

			exitObject.ApplyModifiedPropertiesWithoutUndo();

			// 이 문으로 넘어와 도착하는 자리의 ID. 대상 방에서 온 것이므로 from_{대상 씬}이다.
			Transform entranceTransform = go.transform.Find("Entrance");
			RoomEntrance entrance = entranceTransform != null ? entranceTransform.GetComponent<RoomEntrance>() : null;
			if (entrance != null)
			{
				SerializedObject entranceObject = new SerializedObject(entrance);
				entranceObject.FindProperty("entranceId").stringValue = RoomEntrance.IdFromScene(targetScene);
				entranceObject.ApplyModifiedPropertiesWithoutUndo();
			}

			_doorCount++;
		}

		/// <summary>화톳불(E로 저장하는 세이브 포인트). entranceId는 방 안에서 유일해야 한다.</summary>
		public void SavePoint(string name, float x, float floorTop, string entranceId)
		{
			PlaceSavePoint(name, x, floorTop, entranceId, _decor, false);
		}

		/// <summary>자동 체크포인트(닿으면 이 방의 부활 위치가 된다). 세이브 포인트 프리팹에 RoomCheckpoint를 붙인 것이다.</summary>
		public void Checkpoint(string name, float x, float floorTop, string entranceId)
		{
			PlaceSavePoint(name, x, floorTop, entranceId, _checkpoints, true);
		}

		private void PlaceSavePoint(string name, float x, float floorTop, string entranceId, Transform parent, bool checkpoint)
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

			if (checkpoint && go.GetComponent<RoomCheckpoint>() == null)
			{
				go.AddComponent<RoomCheckpoint>();
			}

			_saveCount++;
		}

		public void Torch(float x, float y)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TorchPath);
			if (prefab == null)
			{
				return;
			}

			GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Scene);
			go.name = "Torch";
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

		/// <summary>키 아이템(재료). 닿으면 플래그를 켜고 영구히 사라진다.</summary>
		public void KeyItem(string name, float x, float y, string flag, string itemName)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(_puzzle, false);
			go.transform.position = new Vector3(x, y, 0f);

			CircleCollider2D col = go.AddComponent<CircleCollider2D>();
			col.isTrigger = true;
			col.radius = 0.6f;

			GameObject visual = NewSpriteChild(go.transform, "Visual", PartSprite, 2);

			KeyItemPickup pickup = go.AddComponent<KeyItemPickup>();
			EnsurePersistentId(go);
			SerializedObject so = new SerializedObject(pickup);
			so.FindProperty("grantFlag").stringValue = flag;
			so.FindProperty("itemName").stringValue = itemName;
			so.FindProperty("visual").objectReferenceValue = visual != null ? visual.transform : null;
			so.ApplyModifiedPropertiesWithoutUndo();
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

		/// <summary>
		/// 잠긴 오두막과 갇힌 이. 재료 3개(item_cave_part_a/b/c_collected)가 모이면 FlagGate가 열려 창살이 사라진다.
		/// 갇힌 이와 대화하면(재료 3개 + 구출 전) npc_cave_captive_freed가 켜지고 능력 방 문이 열린다.
		/// 창살 충돌체는 방 높이 전체라 중력 반전으로 넘어갈 수 없다.
		/// </summary>
		public void Hut(float centerX, float floorTop)
		{
			GameObject root = new GameObject("CaptiveHut");
			root.transform.SetParent(_puzzle, false);

			// 오두막 그림(충돌 없는 배경).
			NewSpriteChild(root.transform, "HutVisual", HutSprite, -1, baseOnFloorY: floorTop, worldX: centerX + 2.5f);

			// 창살(닫혀 있을 때만 켜진다): 그림과 방 높이 전체의 충돌체.
			GameObject bars = new GameObject("HutBars");
			bars.transform.SetParent(root.transform, false);
			bars.transform.position = new Vector3(centerX - 2f, floorTop, 0f);
			NewSpriteChild(bars.transform, "Visual", SealedDoorSprite, 3, baseOnFloorY: floorTop);
			int ground = LayerMask.NameToLayer("Ground");
			if (ground >= 0)
			{
				bars.layer = ground;
			}

			BoxCollider2D blocker = bars.AddComponent<BoxCollider2D>();
			blocker.size = new Vector2(1f, Height);
			blocker.offset = new Vector2(0f, Height * 0.5f);

			// 재료 표시등 3개(재료를 얻을 때마다 하나씩 켜진다).
			GameObject[] indicators = new GameObject[3];
			for (int i = 0; i < 3; i++)
			{
				GameObject gem = new GameObject("Indicator_" + (char)('A' + i));
				gem.transform.SetParent(root.transform, false);
				gem.transform.position = new Vector3(centerX - 3f + i, floorTop + 3.2f, 0f);
				SpriteRenderer sr = gem.AddComponent<SpriteRenderer>();
				sr.sprite = LoadSprite(GemSprite);
				sr.sortingOrder = 4;
				SetLit(sr);
				gem.SetActive(false);
				indicators[i] = gem;
			}

			FlagGate gate = root.AddComponent<FlagGate>();
			SerializedObject gateObject = new SerializedObject(gate);
			SerializedProperty flags = gateObject.FindProperty("requiredFlagIds");
			flags.arraySize = 3;
			flags.GetArrayElementAtIndex(0).stringValue = FlagIds.ItemCavePartA;
			flags.GetArrayElementAtIndex(1).stringValue = FlagIds.ItemCavePartB;
			flags.GetArrayElementAtIndex(2).stringValue = FlagIds.ItemCavePartC;
			SerializedProperty inds = gateObject.FindProperty("indicators");
			inds.arraySize = 3;
			for (int i = 0; i < 3; i++)
			{
				inds.GetArrayElementAtIndex(i).objectReferenceValue = indicators[i];
			}

			gateObject.FindProperty("closedVisual").objectReferenceValue = bars;
			gateObject.ApplyModifiedPropertiesWithoutUndo();

			// 갇힌 이: 대화 반경(1.5)에 들도록 창살 바로 뒤에 두고 트리거를 넓게 잡는다.
			GameObject captive = NewInteractable("CaptiveNpc", root.transform, centerX, floorTop + 1f, new Vector2(5f, 2.4f));
			captive.transform.position = new Vector3(centerX, floorTop + 1f, 0f);
			NewSpriteChild(captive.transform, "Visual", NpcSprite, 2, baseOnFloorY: floorTop);

			NpcDialogue npc = captive.AddComponent<NpcDialogue>();
			SerializedObject so = new SerializedObject(npc);
			so.FindProperty("speakerName").stringValue = "갇힌 이";
			SerializedProperty stages = so.FindProperty("stages");
			stages.arraySize = 3;
			SetStage(stages.GetArrayElementAtIndex(0), "구출",
				new[] { FlagIds.ItemCavePartA, FlagIds.ItemCavePartB, FlagIds.ItemCavePartC },
				new[] { FlagIds.NpcCaveCaptiveFreed },
				new[] { "(임시) 재료를 다 모았구나. 고마워!", "이제 나갈 수 있어. 동굴 안쪽 문이 열릴 거야." },
				FlagIds.NpcCaveCaptiveFreed);
			SetStage(stages.GetArrayElementAtIndex(1), "구출 후",
				new[] { FlagIds.NpcCaveCaptiveFreed }, null,
				new[] { "(임시) 구해 줘서 고마워. 안쪽은 아직 위험하니 조심해." }, null);
			SetStage(stages.GetArrayElementAtIndex(2), "갇힘",
				null, new[] { FlagIds.NpcCaveCaptiveFreed },
				new[] { "(임시) 살려 줘! 창살을 열려면 재료 세 개가 필요해.", "재료는 광장 곳곳의 방에 흩어져 있어." }, null);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		/// <summary>동굴의 틈(RiftPlug 프리팹). 막으면 area_cave_restored가 켜진다.</summary>
		public void RiftPlug(float x)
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
			so.FindProperty("restoredFlagId").stringValue = FlagIds.AreaCaveRestored;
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
