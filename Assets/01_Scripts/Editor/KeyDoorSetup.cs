using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 열쇠 문(KeyDoor)과 그 열쇠(KeyDoorKey) 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Key Door.
/// 문 그림은 Tools/sprite_gen/make_key_door.py가 만든 Assets/02_Resources/Sprites/Props/KeyDoor/ 의 PNG를 쓰고,
/// 열쇠 그림과 효과음은 예전 맵의 DoorKey.prefab(Doors/Key)에서 읽어 그대로 쓴다(원본은 고치지 않는다).
/// 프리팹은 Assets/04_Prefabs/Prefabs/Doors/KeyDoor/ 에, 문 정의 에셋을 둘 폴더는 그 아래 Definitions/ 에 만든다.
///
/// - KeyDoor.prefab: 루트(문 아래 가운데, Interactable 레이어, 트리거, RoomExit 문, KeyDoor) + Locked/Open 그림(2 x 3칸)
///   + Slots(플레이할 때 열쇠 구멍을 만든다) + Entrance(이 방으로 돌아올 때 도착 지점).
/// - KeyDoorKey.prefab: 루트(트리거, KeyDoorKey) + Visual(DoorKey 그림).
/// - BeaconDoor.prefab: KeyDoor의 변형. 열쇠 구멍 대신 불그릇(분홍 산맥의 봉화 문, 메뉴 Corgi/Setup Beacon Door로 따로 다시 만들 수 있다).
/// 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결과 덮어쓴 값은 유지된다.
/// </summary>
public static class KeyDoorSetup
{
	public const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Doors/KeyDoor";
	public const string DefinitionFolder = PrefabFolder + "/Definitions";
	public const string DoorPath = PrefabFolder + "/KeyDoor.prefab";
	public const string KeyPath = PrefabFolder + "/KeyDoorKey.prefab";

	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/KeyDoor";
	private const string OldKeyPrefabPath = "Assets/04_Prefabs/Prefabs/Doors/Key/DoorKey.prefab";
	private const string DoorSoundFolder = "Assets/04_Prefabs/Prefabs/Doors/ClearDoor/Sounds/";
	private const string InsertSoundName = "Retro Weapon Reload Plasma 06";
	private const string OpenSoundName = "Retro Success Melody 04 - electric piano 2";
	private const string GlowMaterialPath = "Assets/Resources/Effects/SparkleUnlit.mat";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 16f;

	[MenuItem("Corgi/Setup Key Door")]
	public static void Setup()
	{
		ConfigureImporter($"{SpriteFolder}/key_door_closed.png", SpriteAlignment.BottomCenter);
		ConfigureImporter($"{SpriteFolder}/key_door_open.png", SpriteAlignment.BottomCenter);
		ConfigureImporter($"{SpriteFolder}/key_slot_empty.png", SpriteAlignment.Center);
		ConfigureImporter($"{SpriteFolder}/key_slot_filled.png", SpriteAlignment.Center);

		Sprite closed = LoadSprite("key_door_closed");
		Sprite open = LoadSprite("key_door_open");
		Sprite slotEmpty = LoadSprite("key_slot_empty");
		Sprite slotFilled = LoadSprite("key_slot_filled");
		if (closed == null || open == null || slotEmpty == null || slotFilled == null)
		{
			Debug.LogError($"[KeyDoorSetup] 그림을 찾지 못했습니다: {SpriteFolder}/key_door_*.png (python -B Tools/sprite_gen/make_key_door.py {SpriteFolder} 로 생성)");
			return;
		}

		if (!ReadOldKey(out Sprite keySprite, out Material keyMaterial, out int keyOrder, out AudioClip keySfx))
		{
			return;
		}

		EnsureFolder(PrefabFolder);
		EnsureFolder(DefinitionFolder);

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		BuildDoor(closed, open, slotEmpty, slotFilled, lit);
		BuildKey(keySprite, keyMaterial != null ? keyMaterial : lit, keyOrder, keySfx);

		BuildBeaconDoor();

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[KeyDoorSetup] 만들었습니다: {DoorPath}, {KeyPath}, {BeaconDoorPath}. 문 정의는 {DefinitionFolder}에서 Create/Corgi/Key Door로 만듭니다.");
	}

	public const string BeaconDoorPath = PrefabFolder + "/BeaconDoor.prefab";

	/// <summary>
	/// 봉화 문(BeaconDoor.prefab): 열쇠 문(KeyDoor.prefab)의 변형. 열쇠 구멍 대신 돌 불그릇(꺼진 불씨 / 작은 불꽃)이고,
	/// 불이 붙은 그릇 둘레는 원래 색으로 보인다. 정의는 Style = Beacon, 열쇠는 봉화(Beacon의 Key Door 칸)가 맡는다(progress.md 3-79장).
	/// 열쇠 문을 다시 만들어도(Setup Key Door) 변형이라 같이 따라간다.
	/// 열쇠를 맡는 문 봉화(DoorBeacon, DoorBeacon_Hanging, <see cref="LightBeamSetup.BuildDoorBeacons"/>)도 함께 만든다(progress.md 3-80장).
	/// </summary>
	[MenuItem("Corgi/Setup Beacon Door")]
	public static void BuildBeaconDoor()
	{
		ConfigureImporter($"{SpriteFolder}/flame_slot_empty.png", SpriteAlignment.Center);
		ConfigureImporter($"{SpriteFolder}/flame_slot_filled.png", SpriteAlignment.Center);
		Sprite empty = LoadSprite("flame_slot_empty");
		Sprite filled = LoadSprite("flame_slot_filled");
		GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPath);
		if (empty == null || filled == null || basePrefab == null)
		{
			Debug.LogError($"[KeyDoorSetup] 봉화 문을 만들 재료가 없습니다: {SpriteFolder}/flame_slot_*.png(make_key_door.py) 또는 {DoorPath}(Setup Key Door).");
			return;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
		try
		{
			instance.name = "BeaconDoor";
			SerializedObject door = new SerializedObject(instance.GetComponent<KeyDoor>());
			door.FindProperty("slotEmptySprite").objectReferenceValue = empty;
			door.FindProperty("slotFilledSprite").objectReferenceValue = filled;
			door.FindProperty("filledSlotGlowRadius").floatValue = 0.9f;
			door.ApplyModifiedPropertiesWithoutUndo();
			PrefabUtility.SaveAsPrefabAsset(instance, BeaconDoorPath);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}

		Debug.Log($"[KeyDoorSetup] 봉화 문을 만들었습니다: {BeaconDoorPath}");
		LightBeamSetup.BuildDoorBeacons();
	}

	private static void BuildDoor(Sprite closed, Sprite open, Sprite slotEmpty, Sprite slotFilled, Material lit)
	{
		GameObject root = new GameObject("KeyDoor");
		try
		{
			int interactable = LayerMask.NameToLayer(InteractableDefaults.LayerName);
			if (interactable >= 0)
			{
				root.layer = interactable;
			}
			else
			{
				Debug.LogWarning($"[KeyDoorSetup] '{InteractableDefaults.LayerName}' 레이어가 없어 문이 E로 상호작용되지 않습니다.");
			}

			// 문 앞에 서 있으면 E가 닿는 범위(문 폭보다 조금 좁게, 키 높이).
			BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
			trigger.isTrigger = true;
			trigger.offset = new Vector2(0f, 1.2f);
			trigger.size = new Vector2(1.6f, 2.4f);

			RoomExit exit = root.AddComponent<RoomExit>();
			SerializedObject exitObject = new SerializedObject(exit);
			exitObject.FindProperty("type").enumValueIndex = (int)RoomExitType.Door;
			exitObject.FindProperty("fadeDuration").floatValue = 0.35f;
			exitObject.ApplyModifiedPropertiesWithoutUndo();

			GameObject locked = AddSprite(root.transform, "Locked", closed, lit, 0).gameObject;
			GameObject opened = AddSprite(root.transform, "Open", open, lit, 0).gameObject;
			opened.SetActive(false);

			GameObject slots = new GameObject("Slots");
			slots.transform.SetParent(root.transform, false);

			// 이 문 너머의 방에서 돌아올 때 도착 지점(문 발밑). ID는 씬에서 from_{그 방 이름} 규칙으로 적는다.
			GameObject entrance = new GameObject("Entrance");
			entrance.transform.SetParent(root.transform, false);
			entrance.AddComponent<RoomEntrance>();

			KeyDoor door = root.AddComponent<KeyDoor>();
			SerializedObject doorObject = new SerializedObject(door);
			doorObject.FindProperty("lockedVisual").objectReferenceValue = locked;
			doorObject.FindProperty("openVisual").objectReferenceValue = opened;
			doorObject.FindProperty("slotRoot").objectReferenceValue = slots.transform;
			doorObject.FindProperty("slotEmptySprite").objectReferenceValue = slotEmpty;
			doorObject.FindProperty("slotFilledSprite").objectReferenceValue = slotFilled;
			doorObject.FindProperty("slotFilledMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
			doorObject.FindProperty("insertSfx").objectReferenceValue = LoadSound(InsertSoundName);
			doorObject.FindProperty("openSfx").objectReferenceValue = LoadSound(OpenSoundName);
			doorObject.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, DoorPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static void BuildKey(Sprite sprite, Material material, int order, AudioClip sfx)
	{
		GameObject root = new GameObject("KeyDoorKey");
		try
		{
			BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
			trigger.isTrigger = true;
			trigger.size = new Vector2(1f, 0.9f);

			SpriteRenderer visual = AddSprite(root.transform, "Visual", sprite, material, order);

			KeyDoorKey key = root.AddComponent<KeyDoorKey>();
			SerializedObject keyObject = new SerializedObject(key);
			keyObject.FindProperty("visual").objectReferenceValue = visual.transform;
			keyObject.FindProperty("pickupSfx").objectReferenceValue = sfx;
			keyObject.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, KeyPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>예전 맵의 열쇠(DoorKey.prefab)에서 그림, 머티리얼, 그리는 순서, 효과음을 읽는다. 원본은 고치지 않는다.</summary>
	private static bool ReadOldKey(out Sprite sprite, out Material material, out int order, out AudioClip sfx)
	{
		sprite = null;
		material = null;
		order = 3;
		sfx = null;

		GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(OldKeyPrefabPath);
		SpriteRenderer renderer = source != null ? source.GetComponentInChildren<SpriteRenderer>(true) : null;
		if (renderer == null || renderer.sprite == null)
		{
			Debug.LogError($"[KeyDoorSetup] 열쇠 그림을 읽을 DoorKey 프리팹을 찾지 못했습니다: {OldKeyPrefabPath}");
			return false;
		}

		sprite = renderer.sprite;
		material = renderer.sharedMaterial;
		order = renderer.sortingOrder;
		DoorKey oldKey = source.GetComponent<DoorKey>();
		sfx = oldKey != null ? oldKey.getSfx : null;
		return true;
	}

	private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, int order)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sortingOrder = order;
		if (material != null)
		{
			renderer.sharedMaterial = material;
		}

		return renderer;
	}

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
	}

	private static AudioClip LoadSound(string name)
	{
		AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{DoorSoundFolder}{name}.wav");
		if (clip == null)
		{
			Debug.LogWarning($"[KeyDoorSetup] 효과음을 찾지 못해 비워 둡니다: {DoorSoundFolder}{name}.wav");
		}

		return clip;
	}

	private static void EnsureFolder(string path)
	{
		if (AssetDatabase.IsValidFolder(path))
		{
			return;
		}

		string parent = Path.GetDirectoryName(path).Replace('\\', '/');
		EnsureFolder(parent);
		AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU. 문은 아래 가운데, 열쇠 구멍은 가운데가 피벗이다.</summary>
	private static void ConfigureImporter(string path, SpriteAlignment alignment)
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
			|| settings.spriteAlignment != (int)alignment;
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
		settings.spriteAlignment = (int)alignment;
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
	}
}
