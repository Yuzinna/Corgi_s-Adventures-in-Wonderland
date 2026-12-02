using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 잃어버린 주민(수집 요소) 10명의 프리팹을 만들고 허브에 세우는 설정 도구.
///
/// 메뉴 Corgi/Setup Lost Villagers: 그림 임포트 설정을 맞추고 주민마다 프리팹 두 개를 만든다.
///  - Characters/Villagers/Lost/LostVillager_{이름}.prefab: 맵 곳곳의 방에 놓는 쪽. StoryEvent(E, 한 번만, 끝나면 숨김)
///    + 단계(고맙다는 대사 → 떠오르며 사라짐 → npc_{이름}_rescued 켜기 → "(찾은 수/10)" 알림). 조사 반짝임이 붙어 있다.
///  - Characters/Villagers/Hub/HubVillager_{이름}.prefab: 허브에 세우는 쪽. FlagGate가 플래그가 켜졌을 때만 주민(NpcDialogue)을 켠다.
/// 메뉴 Tools/Corgi/Villagers/Place Hub Villagers: 열려 있는 Hub_Village의 HubRoom/Villagers 아래에 허브 쪽 프리팹 10개를
///   정해 둔 자리에 놓는다(이미 있는 주민은 건너뛴다). 놓은 뒤 씬을 저장한다.
///
/// 그림: 7명은 Tools/sprite_gen/make_villagers.py가 만든 Assets/02_Resources/Sprites/Characters/Villagers/villager_*.png,
///   3명(솜 유령, 꼬마 우주인, 감자 병정)은 Retro 팩의 RetroGhost, RetroSpacemanIdle, RetroSwordsman(칼 없는 대기 프레임)을 쓴다.
/// 대사와 자리는 아래 표(Villagers)에 있다. 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 고친 대사는 사라지니 표를 고친다).
/// 주민을 더하면 FlagIds, LostVillagers.RescuedFlags, 이 표를 같이 고친다.
/// </summary>
public static class LostVillagerSetup
{
	private const string Tag = "[LostVillagerSetup] ";
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Characters/Villagers";
	private const string RetroFolder = "Assets/ThirdParty/Corgi/Retro/Retro/Sprites/RetroEnemies";
	public const string PrefabRoot = "Assets/04_Prefabs/Prefabs/";
	public const string LostFolder = "Characters/Villagers/Lost";
	public const string HubFolder = "Characters/Villagers/Hub";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string HubSceneName = "Hub_Village";
	private const float PixelsPerUnit = 16f;
	private const int SortingOrder = 5;

	// 생성한 그림의 기본 순서(0 기본, 1 숨쉬기, 2 깜빡임). 같은 그림을 여러 번 넣어 깜빡임을 드물게 한다.
	private static readonly int[] DrawnSequence = { 0, 1, 0, 1, 0, 0, 2 };

	public sealed class Villager
	{
		public string Key;          // 프리팹 이름과 그림 이름(villager_{Key}_n)
		public string Name;         // 대화창 이름표
		public string Flag;         // FlagIds 상수
		public string RetroSheet;   // 비어 있으면 생성한 그림을 쓴다
		public string[] RetroFrames;
		public float Fps = 3f;
		public float VisualY;       // 그림의 피벗에서 발까지(Retro 그림은 피벗이 가운데라 띄운다)
		public string[] Thanks;     // 찾았을 때
		public string Toast;        // "(n/10)" 앞의 문구
		public string[] HubLines;   // 허브에서 말을 걸면
		public Vector2 HubSlot;     // 허브 자리(발 위치)
	}

	/// <summary>주민 표. 순서는 LostVillagers.RescuedFlags와 같다. 허브 자리: 마을 바닥 y 0, 첫 가지 발판 y 1.05, 중턱 광장 y 10.</summary>
	public static readonly IReadOnlyList<Villager> Villagers = new[]
	{
		new Villager
		{
			Key = "Ghost", Name = "솜 유령", Flag = FlagIds.VillagerGhostRescued,
			RetroSheet = "RetroGhost", RetroFrames = new[] { "RetroGhost_0", "RetroGhost_1" }, Fps = 2.5f, VisualY = 0.85f,
			Thanks = new[] { "어둡고 추웠어... 찾아 줘서 고마워.", "나 먼저 마을로 돌아가 있을게!" },
			Toast = "솜 유령이 마을로 돌아갔다",
			HubLines = new[] { "여기는 따뜻하고 밝아서 좋아.", "원래는 이불 속에 숨어 사는 걸 좋아했어." },
			HubSlot = new Vector2(-17f, 10f),
		},
		new Villager
		{
			Key = "Spaceman", Name = "꼬마 우주인", Flag = FlagIds.VillagerSpacemanRescued,
			RetroSheet = "RetroSpacemanIdle", RetroFrames = new[] { "RetroSpacemanIdle_0", "RetroSpacemanIdle_1", "RetroSpacemanIdle_2", "RetroSpacemanIdle_3" }, Fps = 5f, VisualY = 0.75f,
			Thanks = new[] { "삐빅... 구조 신호 수신 완료!", "고마워, 대원! 기지로, 아니 마을로 귀환한다!" },
			Toast = "꼬마 우주인이 마을로 돌아갔다",
			HubLines = new[] { "이 마을이 내 새 기지야.", "길이 막히면 위를 봐. 높은 곳에 길이 숨어 있기도 해." },
			HubSlot = new Vector2(17f, 10f),
		},
		new Villager
		{
			Key = "Potato", Name = "감자 병정", Flag = FlagIds.VillagerPotatoRescued,
			RetroSheet = "RetroSwordsman", RetroFrames = new[] { "RetroSwordsman_0", "RetroSwordsman_1", "RetroSwordsman_2", "RetroSwordsman_1" }, Fps = 4f, VisualY = 0.875f,
			Thanks = new[] { "칼을 잃어버려서 꼼짝도 못 하고 있었다...", "은혜는 잊지 않겠다! 마을로 돌아가 보초를 서지!" },
			Toast = "감자 병정이 마을로 돌아갔다",
			HubLines = new[] { "마을은 내가 지킨다! ...칼은 없지만.", "보초 근무 중 이상 없음!" },
			HubSlot = new Vector2(6.3f, 0f),
		},
		new Villager
		{
			Key = "Duck", Name = "고무 오리", Flag = FlagIds.VillagerDuckRescued,
			Thanks = new[] { "꽥! 물이 하나도 없는 곳이라 너무 무서웠어.", "고마워! 마을로 둥둥 떠서 돌아갈게!" },
			Toast = "고무 오리가 마을로 돌아갔다",
			HubLines = new[] { "꽥꽥! 목욕 시간이 제일 좋아.", "여기에도 언젠가 물웅덩이가 생기면 좋겠다." },
			HubSlot = new Vector2(-16.5f, 0f),
		},
		new Villager
		{
			Key = "Robot", Name = "태엽 로봇", Flag = FlagIds.VillagerRobotRescued,
			Thanks = new[] { "태엽이... 다 풀려서... 움직일 수가 없었어...", "끼릭끼릭! 다시 감아 줘서 고마워. 마을로 돌아갈게!" },
			Toast = "태엽 로봇이 마을로 돌아갔다",
			HubLines = new[] { "끼릭, 끼릭. 오늘도 태엽은 가득!", "너무 오래 걸으면 또 멈출지도 몰라." },
			HubSlot = new Vector2(16.5f, 0f),
		},
		new Villager
		{
			Key = "Dice", Name = "주사위", Flag = FlagIds.VillagerDiceRescued,
			Thanks = new[] { "데굴데굴 구르다 보니 여기까지 와 버렸어.", "고마워! 이번엔 마을까지 똑바로 굴러갈게!" },
			Toast = "주사위가 마을로 돌아갔다",
			HubLines = new[] { "오늘의 운세는... 6! 좋은 일이 생길 거야.", "다른 주사위 친구는 어디 있을까?" },
			HubSlot = new Vector2(-8.5f, 1.05f),
		},
		new Villager
		{
			Key = "Sock", Name = "짝짝이 양말", Flag = FlagIds.VillagerSockRescued,
			Thanks = new[] { "내 짝을 찾다가 길을 잃었어...", "짝은 못 찾았지만, 너를 찾았네! 마을로 돌아갈게." },
			Toast = "짝짝이 양말이 마을로 돌아갔다",
			HubLines = new[] { "짝은 아직 못 찾았어. 그래도 여기 친구들이 있으니까 괜찮아.", "혹시 오른발 양말을 보면 알려 줘." },
			HubSlot = new Vector2(-11f, 10f),
		},
		new Villager
		{
			Key = "Dino", Name = "공룡 인형", Flag = FlagIds.VillagerDinoRescued,
			Thanks = new[] { "크앙! ...무서웠지? 사실 나도 무서웠어.", "고마워! 마을로 돌아가서 다시 용감해질게!" },
			Toast = "공룡 인형이 마을로 돌아갔다",
			HubLines = new[] { "크앙! 마을은 내가 지킨다!", "...감자 병정이 먼저 그 말을 했다고?" },
			HubSlot = new Vector2(11f, 10f),
		},
		new Villager
		{
			Key = "Crayon", Name = "크레용", Flag = FlagIds.VillagerCrayonRescued,
			Thanks = new[] { "색이 다 빠져서 아무것도 그릴 수가 없었어.", "고마워! 마을로 돌아가서 다시 그림을 그릴래." },
			Toast = "크레용이 마을로 돌아갔다",
			HubLines = new[] { "색이 돌아오면 마을 벽에 큰 그림을 그릴 거야.", "무슨 색으로 칠할지 벌써 고민 중이야." },
			HubSlot = new Vector2(3f, 10f),
		},
		new Villager
		{
			Key = "Yarn", Name = "털실 뭉치", Flag = FlagIds.VillagerYarnRescued,
			Thanks = new[] { "실이 엉켜서 빠져나갈 수가 없었어...", "풀어 줘서 고마워! 데굴데굴, 마을로 돌아갈게." },
			Toast = "털실 뭉치가 마을로 돌아갔다",
			HubLines = new[] { "엉키지 않게 조심조심 지내고 있어.", "목도리를 떠 줄까? ...다 뜨려면 한참 걸려." },
			HubSlot = new Vector2(8.5f, 1.05f),
		},
	};

	public static string LostPrefabRelative(Villager v) => $"{LostFolder}/LostVillager_{v.Key}.prefab";
	public static string HubPrefabRelative(Villager v) => $"{HubFolder}/HubVillager_{v.Key}.prefab";

	// ------------------------------------------------------------------ 프리팹 만들기

	[MenuItem("Corgi/Setup Lost Villagers")]
	public static void Setup()
	{
		if (Villagers.Count != LostVillagers.Total)
		{
			Debug.LogError(Tag + $"주민 표({Villagers.Count}명)와 LostVillagers.RescuedFlags({LostVillagers.Total}개)의 수가 다릅니다. 두 곳을 같이 고치세요.");
			return;
		}

		foreach (Villager v in Villagers)
		{
			if (string.IsNullOrEmpty(v.RetroSheet))
			{
				for (int i = 0; i < 3; i++)
				{
					ConfigureImporter(DrawnPath(v, i));
				}
			}
		}

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		int interactable = LayerMask.NameToLayer(InteractableDefaults.LayerName);
		if (interactable < 0)
		{
			Debug.LogError(Tag + $"'{InteractableDefaults.LayerName}' 레이어가 없습니다.");
			return;
		}

		Directory.CreateDirectory(PrefabRoot + LostFolder);
		Directory.CreateDirectory(PrefabRoot + HubFolder);
		AssetDatabase.Refresh();

		int built = 0;
		foreach (Villager v in Villagers)
		{
			Sprite[] frames = LoadFrames(v);
			if (frames == null)
			{
				continue;
			}

			BuildLost(v, frames, lit, interactable);
			BuildHub(v, frames, lit, interactable);
			built++;
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log(Tag + $"주민 {built}명의 프리팹을 만들었습니다: {PrefabRoot}{LostFolder}, {PrefabRoot}{HubFolder}. " +
			"Hub_Village를 열고 메뉴 Tools/Corgi/Villagers/Place Hub Villagers로 허브에 세운 뒤, 잃어버린 주민은 Room Builder의 '수집' 칸에서 맵 곳곳의 방에 놓으세요.");
	}

	private static void BuildLost(Villager v, Sprite[] frames, Material lit, int interactable)
	{
		GameObject root = new GameObject("LostVillager_" + v.Key);
		try
		{
			root.layer = interactable;
			AddTrigger(root);

			StoryEvent storyEvent = root.AddComponent<StoryEvent>();
			SerializedObject so = new SerializedObject(storyEvent);
			so.FindProperty("trigger").enumValueIndex = (int)StoryTrigger.Interact;
			so.FindProperty("once").enumValueIndex = (int)StoryOnce.Persistent;
			so.FindProperty("hideWhenDone").boolValue = true;
			so.FindProperty("lockPlayer").boolValue = true;
			so.ApplyModifiedPropertiesWithoutUndo();

			root.AddComponent<InteractSparkle>();

			SpriteRenderer visual = AddVisual(root.transform, v, frames, lit);

			Transform steps = new GameObject("Steps").transform;
			steps.SetParent(root.transform, false);

			DialogueStep dialogue = NewStep<DialogueStep>(steps, "1_Thanks");
			SerializedObject d = new SerializedObject(dialogue);
			d.FindProperty("speaker").stringValue = v.Name;
			SetStrings(d.FindProperty("lines"), v.Thanks);
			d.ApplyModifiedPropertiesWithoutUndo();

			VanishStep vanish = NewStep<VanishStep>(steps, "2_ReturnToHub");
			SerializedObject va = new SerializedObject(vanish);
			va.FindProperty("target").objectReferenceValue = visual.transform;
			va.ApplyModifiedPropertiesWithoutUndo();

			SetFlagStep setFlag = NewStep<SetFlagStep>(steps, "3_SetRescued");
			SerializedObject f = new SerializedObject(setFlag);
			f.FindProperty("flagId").stringValue = v.Flag;
			f.ApplyModifiedPropertiesWithoutUndo();

			VillagerCountToastStep toast = NewStep<VillagerCountToastStep>(steps, "4_CountToast");
			SerializedObject t = new SerializedObject(toast);
			t.FindProperty("message").stringValue = v.Toast;
			t.ApplyModifiedPropertiesWithoutUndo();

			GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, PrefabRoot + LostPrefabRelative(v));
			ClearPersistentId(asset);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static void BuildHub(Villager v, Sprite[] frames, Material lit, int interactable)
	{
		GameObject root = new GameObject("HubVillager_" + v.Key);
		try
		{
			GameObject resident = new GameObject(v.Key);
			resident.transform.SetParent(root.transform, false);
			resident.layer = interactable;
			AddTrigger(resident);

			SpriteRenderer visual = AddVisual(resident.transform, v, frames, lit);

			NpcDialogue npc = resident.AddComponent<NpcDialogue>();
			SerializedObject n = new SerializedObject(npc);
			n.FindProperty("speakerName").stringValue = v.Name;
			n.FindProperty("spriteRenderer").objectReferenceValue = visual;
			n.FindProperty("facePlayer").boolValue = true;
			SerializedProperty stages = n.FindProperty("stages");
			stages.arraySize = 1;
			SerializedProperty stage = stages.GetArrayElementAtIndex(0);
			stage.FindPropertyRelative("label").stringValue = "마을에서";
			SetStrings(stage.FindPropertyRelative("requiresFlags"), new string[0]);
			SetStrings(stage.FindPropertyRelative("forbidsFlags"), new string[0]);
			SetStrings(stage.FindPropertyRelative("lines"), v.HubLines);
			stage.FindPropertyRelative("setFlagAfter").stringValue = string.Empty;
			n.ApplyModifiedPropertiesWithoutUndo();

			FlagGate gate = root.AddComponent<FlagGate>();
			SerializedObject g = new SerializedObject(gate);
			SetStrings(g.FindProperty("requiredFlagIds"), new[] { v.Flag });
			g.FindProperty("openVisual").objectReferenceValue = resident;
			g.ApplyModifiedPropertiesWithoutUndo();

			// 찾기 전에는 보이지 않는다. 플레이 중에는 FlagGate가 플래그에 맞춰 켜고 끈다.
			resident.SetActive(false);

			PrefabUtility.SaveAsPrefabAsset(root, PrefabRoot + HubPrefabRelative(v));
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	// ------------------------------------------------------------------ 허브에 세우기

	[MenuItem("Tools/Corgi/Villagers/Place Hub Villagers")]
	public static void PlaceInHub()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != HubSceneName)
		{
			Debug.LogError(Tag + $"{HubSceneName} 씬을 열고(활성 씬) 다시 실행하세요. 지금 활성 씬: {scene.name}");
			return;
		}

		GameObject hubRoom = null;
		foreach (GameObject go in scene.GetRootGameObjects())
		{
			if (go.name == "HubRoom")
			{
				hubRoom = go;
				break;
			}
		}

		if (hubRoom == null)
		{
			Debug.LogError(Tag + "HubRoom을 찾지 못했습니다.");
			return;
		}

		Transform group = hubRoom.transform.Find("Villagers");
		if (group == null)
		{
			GameObject groupObject = new GameObject("Villagers");
			Undo.RegisterCreatedObjectUndo(groupObject, "Place Hub Villagers");
			groupObject.transform.SetParent(hubRoom.transform, false);
			group = groupObject.transform;
		}

		int placed = 0;
		int skipped = 0;
		foreach (Villager v in Villagers)
		{
			string name = "HubVillager_" + v.Key;
			if (group.Find(name) != null)
			{
				skipped++;
				continue;
			}

			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + HubPrefabRelative(v));
			if (prefab == null)
			{
				Debug.LogError(Tag + $"프리팹이 없습니다: {PrefabRoot}{HubPrefabRelative(v)}. 메뉴 Corgi/Setup Lost Villagers를 먼저 실행하세요.");
				return;
			}

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
			Undo.RegisterCreatedObjectUndo(instance, "Place Hub Villagers");
			instance.name = name;
			instance.transform.position = new Vector3(v.HubSlot.x, v.HubSlot.y, 0f);
			placed++;
		}

		EditorSceneManager.MarkSceneDirty(scene);
		Selection.activeTransform = group;
		Debug.Log(Tag + $"허브에 주민 {placed}명을 세웠습니다(이미 있던 {skipped}명은 그대로). HubRoom/Villagers에서 자리를 확인하고 씬을 저장하세요.");
	}

	// ------------------------------------------------------------------ 도우미

	private static string DrawnPath(Villager v, int frame) => $"{SpriteFolder}/villager_{v.Key.ToLowerInvariant()}_{frame}.png";

	/// <summary>주민의 대표 그림(첫 장). 일시정지 메뉴의 주민 칸이 쓴다. 그림이 없으면 null.</summary>
	internal static Sprite PortraitSprite(Villager v)
	{
		Sprite[] frames = LoadFrames(v);
		return frames != null && frames.Length > 0 ? frames[0] : null;
	}

	private static Sprite[] LoadFrames(Villager v)
	{
		List<Sprite> frames = new List<Sprite>();
		if (string.IsNullOrEmpty(v.RetroSheet))
		{
			Sprite[] drawn = new Sprite[3];
			for (int i = 0; i < 3; i++)
			{
				drawn[i] = AssetDatabase.LoadAssetAtPath<Sprite>(DrawnPath(v, i));
				if (drawn[i] == null)
				{
					Debug.LogError(Tag + $"그림을 찾지 못했습니다: {DrawnPath(v, i)} (python -B Tools/sprite_gen/make_villagers.py {SpriteFolder} 로 생성)");
					return null;
				}
			}

			foreach (int index in DrawnSequence)
			{
				frames.Add(drawn[index]);
			}

			return frames.ToArray();
		}

		string sheetPath = $"{RetroFolder}/{v.RetroSheet}.png";
		Dictionary<string, Sprite> byName = new Dictionary<string, Sprite>();
		foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
		{
			if (asset is Sprite sprite)
			{
				byName[sprite.name] = sprite;
			}
		}

		foreach (string frameName in v.RetroFrames)
		{
			if (!byName.TryGetValue(frameName, out Sprite sprite))
			{
				Debug.LogError(Tag + $"Retro 그림을 찾지 못했습니다: {sheetPath} 의 {frameName}");
				return null;
			}

			frames.Add(sprite);
		}

		return frames.ToArray();
	}

	private static void AddTrigger(GameObject go)
	{
		BoxCollider2D box = go.AddComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = new Vector2(1.2f, 1.4f);
		box.offset = new Vector2(0f, 0.7f);
	}

	private static SpriteRenderer AddVisual(Transform parent, Villager v, Sprite[] frames, Material lit)
	{
		GameObject go = new GameObject("Visual");
		go.transform.SetParent(parent, false);
		go.transform.localPosition = new Vector3(0f, v.VisualY, 0f);
		SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = frames[0];
		renderer.sortingOrder = SortingOrder;
		if (lit != null)
		{
			renderer.sharedMaterial = lit;
		}

		SpriteFlipbook flipbook = go.AddComponent<SpriteFlipbook>();
		SerializedObject so = new SerializedObject(flipbook);
		SerializedProperty list = so.FindProperty("frames");
		list.arraySize = frames.Length;
		for (int i = 0; i < frames.Length; i++)
		{
			list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
		}

		so.FindProperty("framesPerSecond").floatValue = v.Fps;
		so.ApplyModifiedPropertiesWithoutUndo();
		return renderer;
	}

	// 프리팹 원본에는 ID를 두지 않는다(씬에 놓은 인스턴스가 각자 받는다). 만드는 도중에 붙은 ID를 저장된 에셋에서 지운다.
	// 에셋에서는 PersistentId.OnValidate가 ID를 다시 채우지 않는다(프리팹 에셋은 건너뛴다).
	private static void ClearPersistentId(GameObject asset)
	{
		PersistentId persistentId = asset != null ? asset.GetComponent<PersistentId>() : null;
		if (persistentId == null)
		{
			return;
		}

		SerializedObject so = new SerializedObject(persistentId);
		so.FindProperty("id").stringValue = string.Empty;
		so.ApplyModifiedPropertiesWithoutUndo();
		EditorUtility.SetDirty(asset);
	}

	private static T NewStep<T>(Transform parent, string name) where T : StoryStep
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		return go.AddComponent<T>();
	}

	private static void SetStrings(SerializedProperty property, string[] values)
	{
		property.arraySize = values.Length;
		for (int i = 0; i < values.Length; i++)
		{
			property.GetArrayElementAtIndex(i).stringValue = values[i];
		}
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU, 피벗은 아래 가운데(발이 루트 위치에 온다).</summary>
	private static void ConfigureImporter(string path)
	{
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			return;
		}

		TextureImporterSettings settings = new TextureImporterSettings();
		importer.ReadTextureSettings(settings);
		bool dirty = importer.textureType != TextureImporterType.Sprite
			|| importer.spriteImportMode != SpriteImportMode.Single
			|| !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
			|| importer.filterMode != FilterMode.Point
			|| importer.textureCompression != TextureImporterCompression.Uncompressed
			|| importer.mipmapEnabled
			|| !importer.alphaIsTransparency
			|| settings.spriteAlignment != (int)SpriteAlignment.BottomCenter;
		if (!dirty)
		{
			return;
		}

		importer.textureType = TextureImporterType.Sprite;
		importer.spriteImportMode = SpriteImportMode.Single;
		importer.spritePixelsPerUnit = PixelsPerUnit;
		importer.filterMode = FilterMode.Point;
		importer.textureCompression = TextureImporterCompression.Uncompressed;
		importer.mipmapEnabled = false;
		importer.alphaIsTransparency = true;
		importer.ReadTextureSettings(settings);
		settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
	}
}
