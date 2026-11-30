using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 빛 장치와 봉화 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Light Beam Devices.
/// 그림은 Tools/sprite_gen/make_light_beam.py가 만든 Assets/02_Resources/Sprites/Props/LightBeam/*.png(16 PPU)를 쓴다.
///   python -B Tools/sprite_gen/make_light_beam.py Assets/02_Resources/Sprites/Props/LightBeam
///
/// 만드는 것(Assets/04_Prefabs/Prefabs/Puzzle/LightBeam/):
/// - LightBeam: 옛 레이저(Hazards/PowerSupply/Lazer/laser.prefab)의 변형. 그림만 금색 빛줄기로 바꿨다(전기벽의 하늘색과 헷갈리지 않게).
/// - LightEmitter(빛 대포, <see cref="LaserEmitter"/>): 1칸 단단한 블록. 오른쪽(루트의 +x)으로 쏜다. 돌려서 방향을 정한다.
/// - LightReceiver(빛 받이, <see cref="LaserReceiver"/>): 1칸 단단한 블록.
/// - Beacon(서 있는 봉화)과 Beacon_Hanging(매달린 봉화, 사슬과 내리기), <see cref="Beacon"/>.
/// 다시 실행하면 프리팹을 처음부터 다시 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스는 연결이 유지된다.
///
/// 거울은 따로 메뉴 Corgi/Setup Light Mirrors로 만든다(위 장치를 다시 만들지 않는다):
/// - RotatingMirror(회전 거울, <see cref="RotatingMirror"/> + <see cref="LaserMirror"/>): 1칸 트리거(Interactable). 틀은 그대로, 자식 Plate가 돈다.
/// - MirrorCube_Follow / MirrorCube_Fixed(거울 상자): 반전을 따르는 상자(inverseOnCube)와 따르지 않는 상자(InverseOffcube)의 변형에
///   <see cref="LaserMirror"/>와 '/' 거울판 그림(자식 MirrorPlate)을 더했다. '\'는 놓은 뒤 Is Slash를 끄고 거울판을 -90도 돌린다.
/// </summary>
public static class LightBeamSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/LightBeam";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Puzzle/LightBeam";
	public const string BeamPath = PrefabFolder + "/LightBeam.prefab";
	public const string EmitterPath = PrefabFolder + "/LightEmitter.prefab";
	public const string ReceiverPath = PrefabFolder + "/LightReceiver.prefab";
	public const string BeaconPath = PrefabFolder + "/Beacon.prefab";
	public const string HangingBeaconPath = PrefabFolder + "/Beacon_Hanging.prefab";
	private const string OldLaserPath = "Assets/04_Prefabs/Prefabs/Hazards/PowerSupply/Lazer/laser.prefab";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
	private const string IgniteSoundPath = "Assets/02_Resources/Ninja Adventure - Asset Pack/Sounds/Game/Fire.wav";
	private const string ReceiverOnSoundPath = "Assets/02_Resources/Audio/SE/Portal/power_up_2.wav";
	private const string ReceiverOffSoundPath = "Assets/04_Prefabs/Prefabs/Puzzle/Switch/Sounds/power_down_2.wav";
	private const string MirrorSoundPath = "Assets/02_Resources/Audio/SE/Mirror/glass click.mp3";
	private const string FollowCubePath = "Assets/04_Prefabs/Prefabs/Puzzle/Cube/inverseOnCube.prefab";
	private const string FixedCubePath = "Assets/04_Prefabs/Prefabs/Puzzle/Cube/InverseOffcube.prefab";
	public const string RotatingMirrorPath = PrefabFolder + "/RotatingMirror.prefab";
	public const string MirrorCubeFollowPath = PrefabFolder + "/MirrorCube_Follow.prefab";
	public const string MirrorCubeFixedPath = PrefabFolder + "/MirrorCube_Fixed.prefab";
	private const float PixelsPerUnit = 16f;

	[MenuItem("Corgi/Setup Light Beam Devices")]
	public static void Setup()
	{
		ConfigureImporters();
		if (LoadSprite("light_beam") == null || LoadSprite("beacon_unlit") == null)
		{
			Debug.LogError($"[LightBeamSetup] 그림을 찾지 못했습니다: {SpriteFolder} (python -B Tools/sprite_gen/make_light_beam.py {SpriteFolder} 로 생성)");
			return;
		}

		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder("Assets/04_Prefabs/Prefabs/Puzzle", "LightBeam");
		}

		GameObject beam = BuildBeam();
		if (beam == null)
		{
			return;
		}

		BuildEmitter(beam);
		BuildReceiver();
		BuildBeacon(false);
		BuildBeacon(true);
		AssetDatabase.SaveAssets();
		Debug.Log($"[LightBeamSetup] 프리팹을 만들었습니다: {PrefabFolder}");
	}

	[MenuItem("Corgi/Setup Light Mirrors")]
	public static void SetupMirrors()
	{
		ConfigureImporters();
		if (LoadSprite("mirror_frame") == null || LoadSprite("mirror_plate") == null || LoadSprite("mirror_cube_plate") == null)
		{
			Debug.LogError($"[LightBeamSetup] 거울 그림을 찾지 못했습니다: {SpriteFolder} (python -B Tools/sprite_gen/make_light_beam.py {SpriteFolder} 로 생성)");
			return;
		}

		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder("Assets/04_Prefabs/Prefabs/Puzzle", "LightBeam");
		}

		BuildRotatingMirror();
		BuildMirrorCube(FollowCubePath, MirrorCubeFollowPath, "MirrorCube_Follow");
		BuildMirrorCube(FixedCubePath, MirrorCubeFixedPath, "MirrorCube_Fixed");
		AssetDatabase.SaveAssets();
		Debug.Log($"[LightBeamSetup] 거울 프리팹을 만들었습니다: {PrefabFolder}");
	}

	// ---- 회전 거울: 틀(루트, 돌지 않음) + 거울판(자식 Plate, '/'로 그림)

	private static void BuildRotatingMirror()
	{
		GameObject root = new GameObject("RotatingMirror");
		try
		{
			root.layer = LayerMask.NameToLayer("Interactable");
			SpriteRenderer frame = root.AddComponent<SpriteRenderer>();
			frame.sprite = LoadSprite("mirror_frame");
			frame.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
			frame.sortingOrder = 3;

			// 1칸 트리거: 빛줄기는 멈춰 대각선에서 꺾이고(Laser.StopsBeam), 코기와 상자는 지나가며, 불꽃이 지나가면 닿는다.
			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.isTrigger = true;
			box.size = Vector2.one;

			GameObject plateGo = new GameObject("Plate");
			plateGo.layer = root.layer;
			plateGo.transform.SetParent(root.transform, false);
			SpriteRenderer plate = plateGo.AddComponent<SpriteRenderer>();
			plate.sprite = LoadSprite("mirror_plate");
			plate.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
			plate.sortingOrder = 4;

			LaserMirror mirror = root.AddComponent<LaserMirror>();
			mirror.IsSlash = true;

			RotatingMirror rotating = root.AddComponent<RotatingMirror>();
			SerializedObject so = new SerializedObject(rotating);
			so.FindProperty("plate").objectReferenceValue = plateGo.transform;
			so.FindProperty("rotateSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(MirrorSoundPath);
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, RotatingMirrorPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	// ---- 거울 상자: 상자 프리팹의 변형 + LaserMirror + 거울판 그림

	private static void BuildMirrorCube(string basePath, string path, string name)
	{
		GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
		if (basePrefab == null)
		{
			Debug.LogError("[LightBeamSetup] 상자 프리팹이 없습니다: " + basePath);
			return;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
		try
		{
			instance.name = name;
			instance.transform.localPosition = Vector3.zero;
			SpriteRenderer cubeRenderer = instance.GetComponent<SpriteRenderer>();

			GameObject plateGo = new GameObject("MirrorPlate");
			plateGo.transform.SetParent(instance.transform, false);
			SpriteRenderer plate = plateGo.AddComponent<SpriteRenderer>();
			plate.sprite = LoadSprite("mirror_cube_plate");
			if (cubeRenderer != null)
			{
				plate.sharedMaterial = cubeRenderer.sharedMaterial;
				plate.sortingLayerID = cubeRenderer.sortingLayerID;
				plate.sortingOrder = cubeRenderer.sortingOrder + 1;
			}

			LaserMirror mirror = instance.AddComponent<LaserMirror>();
			mirror.IsSlash = true;

			PrefabUtility.SaveAsPrefabAsset(instance, path);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}
	}

	// ---- 빛줄기: 옛 레이저의 변형(반사 토막도 이 변형으로 만든다)

	private static GameObject BuildBeam()
	{
		GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OldLaserPath);
		if (basePrefab == null)
		{
			Debug.LogError("[LightBeamSetup] 옛 레이저 프리팹이 없습니다: " + OldLaserPath);
			return null;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
		try
		{
			instance.name = "LightBeam";
			instance.transform.localPosition = Vector3.zero;
			instance.transform.localRotation = Quaternion.identity;
			SpriteRenderer renderer = instance.GetComponent<SpriteRenderer>();
			renderer.sprite = LoadSprite("light_beam");
			renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
			renderer.color = Color.white;
			renderer.sortingOrder = 5;

			ParticleSystem spark = instance.GetComponentInChildren<ParticleSystem>(true);
			if (spark != null)
			{
				ParticleSystem.MainModule main = spark.main;
				main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.35f), new Color(1f, 0.97f, 0.8f));
			}

			PrefabUtility.SaveAsPrefabAsset(instance, BeamPath);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}

		// 반사 토막을 만들 원본(Laser.prefab)을 자기 자신으로 맞춘다. 옛 레이저와 같은 방식이다:
		// 프리팹 안의 자기 참조라 씬에 놓으면 그 인스턴스 자신을 가리키고, 반사 토막은 그 인스턴스를 복제해 만든다.
		GameObject contents = PrefabUtility.LoadPrefabContents(BeamPath);
		try
		{
			Laser laser = contents.GetComponent<Laser>();
			SerializedObject so = new SerializedObject(laser);
			so.FindProperty("prefab").objectReferenceValue = laser;
			so.ApplyModifiedPropertiesWithoutUndo();
			PrefabUtility.SaveAsPrefabAsset(contents, BeamPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(contents);
		}

		return AssetDatabase.LoadAssetAtPath<GameObject>(BeamPath);
	}

	// ---- 빛 대포

	private static void BuildEmitter(GameObject beamPrefab)
	{
		GameObject root = NewSolidBlock("LightEmitter", LoadSprite("light_emitter_off"));
		try
		{
			GameObject beam = (GameObject)PrefabUtility.InstantiatePrefab(beamPrefab);
			beam.name = "Beam";
			beam.transform.SetParent(root.transform, false);
			beam.transform.localPosition = new Vector3(0.55f, 0f, 0f);   // 블록 앞면 바로 앞(블록 콜라이더 안에서 시작하면 빔이 바로 멈춘다)
			beam.transform.localRotation = Quaternion.identity;
			beam.SetActive(false);

			LaserEmitter emitter = root.AddComponent<LaserEmitter>();
			SerializedObject so = new SerializedObject(emitter);
			so.FindProperty("beam").objectReferenceValue = beam.GetComponent<Laser>();
			so.FindProperty("startPowered").boolValue = true;
			so.FindProperty("spriteRenderer").objectReferenceValue = root.GetComponent<SpriteRenderer>();
			so.FindProperty("spriteOn").objectReferenceValue = LoadSprite("light_emitter_on");
			so.FindProperty("spriteOff").objectReferenceValue = LoadSprite("light_emitter_off");
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, EmitterPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	// ---- 빛 받이

	private static void BuildReceiver()
	{
		GameObject root = NewSolidBlock("LightReceiver", LoadSprite("light_receiver_off"));
		try
		{
			LaserReceiver receiver = root.AddComponent<LaserReceiver>();
			SerializedObject so = new SerializedObject(receiver);
			so.FindProperty("spriteRenderer").objectReferenceValue = root.GetComponent<SpriteRenderer>();
			so.FindProperty("spriteOff").objectReferenceValue = LoadSprite("light_receiver_off");
			so.FindProperty("spriteOn").objectReferenceValue = LoadSprite("light_receiver_on");
			so.FindProperty("onSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ReceiverOnSoundPath);
			so.FindProperty("offSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ReceiverOffSoundPath);
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, ReceiverPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>1칸 단단한 블록(Ground 레이어, 1 x 1 콜라이더). 빛줄기는 Ground에서 멈추고, 불꽃은 그 겉면을 탄다.</summary>
	private static GameObject NewSolidBlock(string name, Sprite sprite)
	{
		GameObject root = new GameObject(name);
		root.layer = LayerMask.NameToLayer("Ground");
		SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		renderer.sortingOrder = 3;
		BoxCollider2D box = root.AddComponent<BoxCollider2D>();
		box.size = Vector2.one;
		return root;
	}

	// ---- 봉화

	private static void BuildBeacon(bool hanging)
	{
		string prefix = hanging ? "beacon_hang_" : "beacon_";
		GameObject root = new GameObject(hanging ? "Beacon_Hanging" : "Beacon");
		try
		{
			root.layer = LayerMask.NameToLayer("Interactable");
			SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
			renderer.sprite = LoadSprite(prefix + "unlit");
			renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
			renderer.sortingOrder = 2;

			// 트리거(불꽃이 지나가며 닿고, 빛줄기가 멈추고, 코기가 살펴본다). 매달린 봉화는 바구니와 불길(가운데 − 0.48 ~ + 0.38),
			// 서 있는 봉화는 받침부터 불길까지(바닥 + 0.05 ~ 1.35, 바닥 + 0.5 높이의 빛줄기가 닿는다).
			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.isTrigger = true;
			box.size = hanging ? new Vector2(0.9f, 0.85f) : new Vector2(0.9f, 1.3f);
			box.offset = hanging ? new Vector2(0f, -0.05f) : new Vector2(0f, 0.7f);

			GameObject lightGo = new GameObject("Glow");
			lightGo.transform.SetParent(root.transform, false);
			lightGo.transform.localPosition = hanging ? new Vector3(0f, 0.1f, 0f) : new Vector3(0f, 1.1f, 0f);
			Light2D glow = lightGo.AddComponent<Light2D>();
			glow.lightType = Light2D.LightType.Point;
			glow.color = Color.white;                    // 빛 규칙(progress.md 3-43장): 흰색, 세기 1, AlphaBlend, 혼합 방식 0
			glow.intensity = 1f;
			glow.pointLightInnerRadius = 0f;
			glow.pointLightOuterRadius = 4f;
			glow.falloffIntensity = 0.5f;
			glow.overlapOperation = Light2D.OverlapOperation.AlphaBlend;
			glow.blendStyleIndex = 0;
			glow.enabled = false;

			SpriteRenderer chain = null;
			if (hanging)
			{
				GameObject chainGo = new GameObject("Chain");
				chainGo.transform.SetParent(root.transform, false);
				chain = chainGo.AddComponent<SpriteRenderer>();
				chain.sprite = LoadSprite("beacon_chain");
				chain.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
				chain.sortingOrder = 1;
				chain.drawMode = SpriteDrawMode.Tiled;
				chain.size = new Vector2(1f, 3f);
				chainGo.transform.localPosition = new Vector3(0f, 0.45f + 1.5f, 0f);

				Rigidbody2D body = root.AddComponent<Rigidbody2D>();
				body.bodyType = RigidbodyType2D.Kinematic;
				body.useFullKinematicContacts = true;    // 불꽃(키네마틱)과 닿아야 한다
				body.interpolation = RigidbodyInterpolation2D.Interpolate;
			}

			Beacon beacon = root.AddComponent<Beacon>();
			SerializedObject so = new SerializedObject(beacon);
			so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
			so.FindProperty("spriteUnlit").objectReferenceValue = LoadSprite(prefix + "unlit");
			SerializedProperty frames = so.FindProperty("spriteLit");
			frames.arraySize = 3;
			for (int i = 0; i < 3; i++)
			{
				frames.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(prefix + "lit_" + i);
			}

			so.FindProperty("glowLight").objectReferenceValue = glow;
			so.FindProperty("igniteSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(IgniteSoundPath);
			if (hanging)
			{
				so.FindProperty("chain").objectReferenceValue = chain;
				so.FindProperty("chainLength").floatValue = 3f;
				so.FindProperty("chainAnchorOffset").floatValue = 0.45f;
			}

			so.ApplyModifiedPropertiesWithoutUndo();
			PrefabUtility.SaveAsPrefabAsset(root, hanging ? HangingBeaconPath : BeaconPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	// ---- 그림

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/" + name + ".png");
	}

	/// <summary>
	/// 도트가 번지지 않도록 Point, 무압축, 16 PPU, 타일 그리기용 FullRect.
	/// 피벗: 빛줄기는 왼쪽 가운데(빔이 앞으로 자란다), 서 있는 봉화는 아래 가운데(바닥 윗면에 놓는다), 나머지는 가운데.
	/// </summary>
	private static void ConfigureImporters()
	{
		foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder }))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
			if (importer == null)
			{
				continue;
			}

			string file = System.IO.Path.GetFileNameWithoutExtension(path);
			Vector2 pivot = file == "light_beam" ? new Vector2(0f, 0.5f)
				: file.StartsWith("beacon_") && !file.StartsWith("beacon_hang") && file != "beacon_chain" ? new Vector2(0.5f, 0f)
				: new Vector2(0.5f, 0.5f);

			TextureImporterSettings settings = new TextureImporterSettings();
			importer.ReadTextureSettings(settings);
			bool dirty = importer.textureType != TextureImporterType.Sprite
				|| importer.spriteImportMode != SpriteImportMode.Single
				|| !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
				|| importer.filterMode != FilterMode.Point
				|| importer.textureCompression != TextureImporterCompression.Uncompressed
				|| importer.mipmapEnabled
				|| settings.spriteAlignment != (int)SpriteAlignment.Custom
				|| settings.spritePivot != pivot
				|| settings.spriteMeshType != SpriteMeshType.FullRect;
			if (!dirty)
			{
				continue;
			}

			importer.textureType = TextureImporterType.Sprite;
			importer.spriteImportMode = SpriteImportMode.Single;
			importer.spritePixelsPerUnit = PixelsPerUnit;
			importer.filterMode = FilterMode.Point;
			importer.textureCompression = TextureImporterCompression.Uncompressed;
			importer.mipmapEnabled = false;
			importer.alphaIsTransparency = true;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.ReadTextureSettings(settings);
			settings.spriteAlignment = (int)SpriteAlignment.Custom;
			settings.spritePivot = pivot;
			settings.spriteMeshType = SpriteMeshType.FullRect;
			importer.SetTextureSettings(settings);
			importer.SaveAndReimport();
		}
	}
}
