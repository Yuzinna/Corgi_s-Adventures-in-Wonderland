using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 엘리베이터(Elevator)와 엘리베이터 레버 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Elevator.
/// 그림은 Tools/sprite_gen/make_elevator.py가 만든 Assets/02_Resources/Sprites/Props/Elevator/ 의 PNG를 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Puzzle/Elevator/ 에 만든다.
///
/// - Elevator.prefab: 루트(Elevator, 반복음용 AudioSource) + Car(Ground 레이어, Kinematic Rigidbody2D, 3 x 1칸 BoxCollider2D, 그림, 등 조명)
///   + Pulley(천장 도르래) + ChainLeft/ChainRight(Tiled 쇠사슬) + CallPlate_Bottom/CallPlate_Top(호출 발판).
/// - ElevatorLever.prefab: 전원 스위치(PowerSwitch.prefab)의 변형. 한 번만 켜지고(One Way) 그림과 콜라이더(1 x 2칸)만 다르다.
/// - 효과음은 임시로 Retro 팩의 클립을 연결한다(인스펙터에서 바꿀 수 있다). 움직이는 동안의 반복음은 비워 둔다.
/// 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class ElevatorSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/Elevator";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Puzzle/Elevator";
	private const string ElevatorPath = PrefabFolder + "/Elevator.prefab";
	private const string LeverPath = PrefabFolder + "/ElevatorLever.prefab";
	private const string SwitchBasePath = "Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/PowerSwitch.prefab";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string SoundFolder = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/";
	private const float PixelsPerUnit = 16f;

	private const float DefaultTravel = 6f;
	private const float DefaultPulleyHeight = 3.5f;

	private static readonly string[] SpriteNames =
	{
		"elevator_car_off", "elevator_car_on", "elevator_chain", "elevator_pulley_0", "elevator_pulley_1",
		"elevator_lever_off", "elevator_lever_on", "elevator_plate_up", "elevator_plate_down",
	};

	[MenuItem("Corgi/Setup Elevator")]
	public static void Setup()
	{
		foreach (string name in SpriteNames)
		{
			ConfigureImporter($"{SpriteFolder}/{name}.png", name == "elevator_chain" ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
		}

		foreach (string name in SpriteNames)
		{
			if (LoadSprite(name) == null)
			{
				Debug.LogError($"[ElevatorSetup] 그림을 찾지 못했습니다: {SpriteFolder}/{name}.png (python -B Tools/sprite_gen/make_elevator.py {SpriteFolder} 로 생성)");
				return;
			}
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		BuildElevator(lit);
		BuildLever();

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[ElevatorSetup] 만들었습니다: {ElevatorPath}, {LeverPath}. 엘리베이터 루트를 통로 가운데(x.5), 아래층 바닥 윗면에 놓고 Travel Height를 맞춘 뒤, 레버의 Targets에 엘리베이터를 끌어다 놓으세요.");
	}

	private static void BuildElevator(Material lit)
	{
		GameObject root = new GameObject("Elevator");
		try
		{
			AudioSource loop = root.AddComponent<AudioSource>();
			loop.playOnAwake = false;
			loop.loop = true;
			loop.spatialBlend = 0f;

			// ---- car
			GameObject carObject = new GameObject("Car");
			carObject.transform.SetParent(root.transform, false);
			int ground = LayerMask.NameToLayer("Ground");
			if (ground >= 0)
			{
				carObject.layer = ground;
			}
			else
			{
				Debug.LogWarning("[ElevatorSetup] 'Ground' 레이어가 없어 바닥판 레이어를 지정하지 못했습니다. 코기가 밟지 못할 수 있습니다.");
			}

			Rigidbody2D carBody = carObject.AddComponent<Rigidbody2D>();
			carBody.bodyType = RigidbodyType2D.Kinematic;
			carBody.interpolation = RigidbodyInterpolation2D.Interpolate;
			BoxCollider2D carCollider = carObject.AddComponent<BoxCollider2D>();
			carCollider.size = new Vector2(2.98f, 1f);
			carCollider.offset = new Vector2(0f, -0.5f);

			SpriteRenderer carRenderer = AddSprite(carObject.transform, "Visual", LoadSprite("elevator_car_off"), lit, 3, new Vector3(0f, -0.5f, 0f));
			carRenderer.gameObject.layer = carObject.layer;

			GameObject lampObject = new GameObject("Lamp");
			lampObject.transform.SetParent(carObject.transform, false);
			lampObject.transform.localPosition = new Vector3(0f, -0.6f, 0f);
			Light2D lamp = lampObject.AddComponent<Light2D>();
			lamp.lightType = Light2D.LightType.Point;
			lamp.color = new Color(1f, 0.78f, 0.42f);
			lamp.intensity = 0.9f;
			lamp.pointLightInnerRadius = 0f;
			lamp.pointLightOuterRadius = 2.5f;
			lamp.enabled = false;

			// ---- pulley and chains
			SpriteRenderer pulley = AddSprite(root.transform, "Pulley", LoadSprite("elevator_pulley_0"), lit, 2, new Vector3(0f, DefaultTravel + DefaultPulleyHeight, 0f));
			SpriteRenderer chainLeft = AddChain(root.transform, "ChainLeft", lit, -1.25f);
			SpriteRenderer chainRight = AddChain(root.transform, "ChainRight", lit, 1.25f);

			// ---- call plates
			AddPlate(root.transform, "CallPlate_Bottom", ElevatorEnd.Bottom, lit, new Vector3(-2.5f, 0f, 0f));
			AddPlate(root.transform, "CallPlate_Top", ElevatorEnd.Top, lit, new Vector3(2.5f, DefaultTravel, 0f));

			Elevator elevator = root.AddComponent<Elevator>();
			SerializedObject so = new SerializedObject(elevator);
			so.FindProperty("travelHeight").floatValue = DefaultTravel;
			so.FindProperty("pulleyHeight").floatValue = DefaultPulleyHeight;
			so.FindProperty("car").objectReferenceValue = carBody;
			so.FindProperty("carCollider").objectReferenceValue = carCollider;
			so.FindProperty("carRenderer").objectReferenceValue = carRenderer;
			so.FindProperty("carSpriteOff").objectReferenceValue = LoadSprite("elevator_car_off");
			so.FindProperty("carSpriteOn").objectReferenceValue = LoadSprite("elevator_car_on");
			so.FindProperty("lampLight").objectReferenceValue = lamp;
			so.FindProperty("pulley").objectReferenceValue = pulley;
			SerializedProperty frames = so.FindProperty("pulleyFrames");
			frames.arraySize = 2;
			frames.GetArrayElementAtIndex(0).objectReferenceValue = LoadSprite("elevator_pulley_0");
			frames.GetArrayElementAtIndex(1).objectReferenceValue = LoadSprite("elevator_pulley_1");
			SerializedProperty chains = so.FindProperty("chains");
			chains.arraySize = 2;
			chains.GetArrayElementAtIndex(0).objectReferenceValue = chainLeft;
			chains.GetArrayElementAtIndex(1).objectReferenceValue = chainRight;
			so.FindProperty("loopSource").objectReferenceValue = loop;
			so.FindProperty("departSfx").objectReferenceValue = LoadSound("LoftBump");
			so.FindProperty("arriveSfx").objectReferenceValue = LoadSound("LoftThump");
			so.FindProperty("lockedSfx").objectReferenceValue = LoadSound("KoalaLocked");
			so.FindProperty("crushSfx").objectReferenceValue = LoadSound("KoalaImpact");
			// 움직이는 동안의 반복음은 컨베이어와 같은 돌 끄는 소리(progress.md 3-97장).
			so.FindProperty("moveLoopSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/04_Prefabs/Prefabs/Puzzle/Belt/Sounds/stone_push_long.wav");
			so.ApplyModifiedPropertiesWithoutUndo();

			// 쇠사슬 길이를 처음 모습(바닥판이 아래 끝)에 맞춘다.
			float length = DefaultTravel + DefaultPulleyHeight - 2f / 16f;
			chainLeft.size = new Vector2(chainLeft.size.x, length);
			chainRight.size = new Vector2(chainRight.size.x, length);

			PrefabUtility.SaveAsPrefabAsset(root, ElevatorPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static SpriteRenderer AddChain(Transform parent, string name, Material lit, float x)
	{
		SpriteRenderer chain = AddSprite(parent, name, LoadSprite("elevator_chain"), lit, 1, new Vector3(x, 0f, 0f));
		chain.drawMode = SpriteDrawMode.Tiled;
		chain.tileMode = SpriteTileMode.Continuous;
		chain.size = new Vector2(5f / PixelsPerUnit, 1f);
		return chain;
	}

	private static void AddPlate(Transform parent, string name, ElevatorEnd end, Material lit, Vector3 localPosition)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		go.transform.localPosition = localPosition;

		BoxCollider2D box = go.AddComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = new Vector2(0.9f, 0.4f);
		box.offset = new Vector2(0f, 0.2f);

		// 그림(16x5, 가운데 피벗)의 윗변이 바닥 윗면보다 1px 위에 오도록 1.5px 내린다.
		SpriteRenderer renderer = AddSprite(go.transform, "Visual", LoadSprite("elevator_plate_up"), lit, 2, new Vector3(0f, -1.5f / PixelsPerUnit, 0f));

		ElevatorCallPlate plate = go.AddComponent<ElevatorCallPlate>();
		SerializedObject so = new SerializedObject(plate);
		so.FindProperty("end").enumValueIndex = (int)end;
		so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
		so.FindProperty("spriteUp").objectReferenceValue = LoadSprite("elevator_plate_up");
		so.FindProperty("spriteDown").objectReferenceValue = LoadSprite("elevator_plate_down");
		so.FindProperty("pressSfx").objectReferenceValue = LoadSound("LoftTinySelect");
		so.ApplyModifiedPropertiesWithoutUndo();
	}

	private static void BuildLever()
	{
		GameObject baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwitchBasePath);
		if (baseAsset == null)
		{
			Debug.LogError($"[ElevatorSetup] 원본 프리팹이 없습니다: {SwitchBasePath} (메뉴 Corgi/Setup Electric Barrier로 먼저 만드세요)");
			return;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(baseAsset);
		try
		{
			instance.name = "ElevatorLever";
			Sprite on = LoadSprite("elevator_lever_on");
			Sprite off = LoadSprite("elevator_lever_off");

			BoxCollider2D col = instance.GetComponent<BoxCollider2D>();
			if (col != null)
			{
				col.size = new Vector2(1f, 2f);
				col.offset = Vector2.zero;
			}

			PowerSwitch lever = instance.GetComponent<PowerSwitch>();
			SerializedObject so = new SerializedObject(lever);
			so.FindProperty("spriteOn").objectReferenceValue = on;
			so.FindProperty("spriteOff").objectReferenceValue = off;
			so.FindProperty("startOn").boolValue = false;
			so.FindProperty("oneWay").boolValue = true;
			so.FindProperty("toggleSfx").objectReferenceValue = LoadSound("LoftMechanism");
			so.ApplyModifiedPropertiesWithoutUndo();

			SpriteRenderer renderer = so.FindProperty("spriteRenderer").objectReferenceValue as SpriteRenderer;
			if (renderer != null)
			{
				renderer.sprite = off;
			}

			PrefabUtility.SaveAsPrefabAsset(instance, LeverPath);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}
	}

	// ------------------------------------------------------------ helpers

	private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, int order, Vector3 localPosition)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		go.transform.localPosition = localPosition;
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
		AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFolder}{name}.wav");
		if (clip == null)
		{
			Debug.LogWarning($"[ElevatorSetup] 효과음을 찾지 못해 비워 둡니다: {SoundFolder}{name}.wav");
		}

		return clip;
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU. Tiled로 늘리려면 메시 타입이 FullRect여야 한다.</summary>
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
			|| settings.spriteMeshType != SpriteMeshType.FullRect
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
		settings.spriteMeshType = SpriteMeshType.FullRect;
		settings.spriteAlignment = (int)alignment;
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
	}
}
