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
///   일렁임과 둘레의 원래 색(<see cref="LightBeamShimmer"/> + <see cref="ColorGlow"/>)은 <see cref="AddBeamShimmer"/>가 붙인다(메뉴 Corgi/Setup Light Beam Shimmer, progress.md 3-81장).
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
	public const string DoorBeaconPath = "Assets/04_Prefabs/Prefabs/Doors/KeyDoor/DoorBeacon.prefab";
	public const string HangingDoorBeaconPath = "Assets/04_Prefabs/Prefabs/Doors/KeyDoor/DoorBeacon_Hanging.prefab";

	/// <summary>문 봉화(서 있는 것)의 트리거 꼭대기(바닥 위 칸). 위에서 오는 빛줄기가 여기서 멈춘다(왕관 그릇 테두리).</summary>
	public const float DoorBeaconTriggerTop = 1.75f;

	/// <summary>매달린 문 봉화에서 사슬이 붙는 높이(가운데 위 칸, 그림 위 고리). 보통 매달린 봉화는 0.45.</summary>
	public const float HangingDoorBeaconChainAnchor = 0.97f;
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

		AddBeamShimmer();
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

	// ---- 빛줄기 일렁임과 원래 색

	/// <summary>
	/// 빛줄기(LightBeam.prefab)에 일렁임(<see cref="LightBeamShimmer"/>, 물결 그림 light_beam_wave_0~3)과
	/// 빛줄기를 따라가는 원래 색(<see cref="ColorGlow"/>, 선 모양, 반경 0.6칸)을 붙인다. 프리팹을 다시 만들지 않고 그 자리에서 더하므로
	/// 빛 대포 안의 빛줄기와 씬에 놓은 것이 모두 따라온다. 다시 실행하면 값만 맞춘다(progress.md 3-81장).
	/// </summary>
	[MenuItem("Corgi/Setup Light Beam Shimmer")]
	public static void AddBeamShimmer()
	{
		ConfigureImporters();
		if (LoadSprite("light_beam_wave_0") == null || AssetDatabase.LoadAssetAtPath<GameObject>(BeamPath) == null)
		{
			Debug.LogError($"[LightBeamSetup] 빛줄기 일렁임을 붙일 재료가 없습니다: {SpriteFolder}/light_beam_wave_*.png(make_light_beam.py) 또는 {BeamPath}(Setup Light Beam Devices).");
			return;
		}

		GameObject contents = PrefabUtility.LoadPrefabContents(BeamPath);
		try
		{
			ColorGlow glow = contents.GetComponent<ColorGlow>();
			if (glow == null)
			{
				glow = contents.AddComponent<ColorGlow>();
			}

			SerializedObject glowObject = new SerializedObject(glow);
			glowObject.FindProperty("radius").floatValue = 0.6f;
			glowObject.FindProperty("softness").floatValue = 0.4f;
			glowObject.FindProperty("offset").vector2Value = Vector2.zero;
			glowObject.FindProperty("flicker").floatValue = 0.06f;
			glowObject.FindProperty("flickerSpeed").floatValue = 4f;
			glowObject.FindProperty("growSeconds").floatValue = 0.12f;
			glowObject.ApplyModifiedPropertiesWithoutUndo();

			LightBeamShimmer shimmer = contents.GetComponent<LightBeamShimmer>();
			if (shimmer == null)
			{
				shimmer = contents.AddComponent<LightBeamShimmer>();
			}

			SerializedObject so = new SerializedObject(shimmer);
			SerializedProperty frames = so.FindProperty("frames");
			frames.arraySize = 4;
			for (int i = 0; i < 4; i++)
			{
				frames.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite("light_beam_wave_" + i);
			}

			so.FindProperty("frameSeconds").floatValue = 0.09f;
			so.FindProperty("glow").objectReferenceValue = glow;
			so.ApplyModifiedPropertiesWithoutUndo();
			PrefabUtility.SaveAsPrefabAsset(contents, BeamPath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(contents);
		}

		Debug.Log($"[LightBeamSetup] 빛줄기에 일렁임과 원래 색을 붙였습니다: {BeamPath}");
	}

	// ---- 봉화

	/// <summary>
	/// 봉화가 타오르는 동안 둘레를 원래 색으로 보이게 하는 <see cref="ColorGlow"/>를 붙인다(꺼진 채, 봉화가 켠다. progress.md 3-78장).
	/// 중심은 불길(Glow 빛과 같은 자리). 이미 있으면 값만 맞춘다.
	/// </summary>
	public static void AddBeaconColorGlow(GameObject root, bool hanging)
	{
		ColorGlow glow = root.GetComponent<ColorGlow>();
		if (glow == null)
		{
			glow = root.AddComponent<ColorGlow>();
		}

		SerializedObject so = new SerializedObject(glow);
		so.FindProperty("radius").floatValue = 2.5f;
		so.FindProperty("softness").floatValue = 0.6f;
		so.FindProperty("offset").vector2Value = hanging ? new Vector2(0f, 0.1f) : new Vector2(0f, 1.1f);
		so.FindProperty("flicker").floatValue = 0.1f;
		so.ApplyModifiedPropertiesWithoutUndo();
		glow.enabled = false;
	}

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
			AddBeaconColorGlow(root, hanging);
			PrefabUtility.SaveAsPrefabAsset(root, hanging ? HangingBeaconPath : BeaconPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	// ---- 문 봉화(봉화 문의 열쇠)

	/// <summary>
	/// 문 봉화(DoorBeacon, DoorBeacon_Hanging): 봉화 문(<see cref="KeyDoorDefinition.Style"/> = Beacon)의 열쇠를 맡는 봉화.
	/// Beacon / Beacon_Hanging의 변형이라 동작은 같고(불꽃과 빛으로만 켜진다) 그림만 다르다: 돌기둥 위의 금빛 왕관 그릇과
	/// 봉화 문의 불그릇과 같은 불꽃 무늬(타오르면 문처럼 작은 불꽃이 생긴다). 회색 세계에서도 보통 봉화와 한눈에 구별되게
	/// 크기(1.5칸 폭)와 모양을 키우고, 반짝임(<see cref="InteractSparkle"/>)과 더 넓은 원래 색(3칸)을 붙였다.
	/// 서 있는 것의 트리거는 바닥 + 0.05 ~ 1.75(그릇 테두리까지, 위에서 오는 빛이 그릇에서 멈춘다), 매달린 것은 보통 매달린 봉화와 같다
	/// (그릇 테두리 높이도 같다. 사슬은 그림 위 고리 <see cref="HangingDoorBeaconChainAnchor"/>에서 시작하므로 같은 천장에 닿으려면
	/// Chain Length가 0.52칸 짧다). 메뉴 Corgi/Setup Beacon Door가 봉화 문과 함께 만든다. progress.md 3-80장.
	/// </summary>
	public static void BuildDoorBeacons()
	{
		ConfigureImporters();
		GameObject standing = AssetDatabase.LoadAssetAtPath<GameObject>(BeaconPath);
		GameObject hanging = AssetDatabase.LoadAssetAtPath<GameObject>(HangingBeaconPath);
		if (LoadSprite("door_beacon_unlit") == null || LoadSprite("door_beacon_hang_unlit") == null || standing == null || hanging == null)
		{
			Debug.LogError($"[LightBeamSetup] 문 봉화를 만들 재료가 없습니다: {SpriteFolder}/door_beacon_*.png(make_light_beam.py) 또는 {BeaconPath}, {HangingBeaconPath}(Setup Light Beam Devices).");
			return;
		}

		BuildDoorBeacon(standing, false);
		BuildDoorBeacon(hanging, true);
		Debug.Log($"[LightBeamSetup] 문 봉화를 만들었습니다: {DoorBeaconPath}, {HangingDoorBeaconPath}");
	}

	private static void BuildDoorBeacon(GameObject basePrefab, bool hanging)
	{
		string prefix = hanging ? "door_beacon_hang_" : "door_beacon_";
		GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
		try
		{
			root.name = hanging ? "DoorBeacon_Hanging" : "DoorBeacon";
			root.GetComponent<SpriteRenderer>().sprite = LoadSprite(prefix + "unlit");

			if (!hanging)
			{
				BoxCollider2D box = root.GetComponent<BoxCollider2D>();
				box.size = new Vector2(0.9f, DoorBeaconTriggerTop - 0.05f);
				box.offset = new Vector2(0f, (DoorBeaconTriggerTop + 0.05f) * 0.5f);
			}

			// 불길 가운데: 서 있는 것은 바닥 + 1.75(그릇 위), 매달린 것은 가운데 + 0.3.
			Vector2 flameAt = hanging ? new Vector2(0f, 0.3f) : new Vector2(0f, 1.75f);
			Transform glowTransform = root.transform.Find("Glow");
			if (glowTransform != null)
			{
				glowTransform.localPosition = flameAt;
				Light2D light = glowTransform.GetComponent<Light2D>();
				if (light != null)
				{
					light.pointLightOuterRadius = 5f;
				}
			}

			Beacon beacon = root.GetComponent<Beacon>();
			SerializedObject so = new SerializedObject(beacon);
			so.FindProperty("spriteUnlit").objectReferenceValue = LoadSprite(prefix + "unlit");
			SerializedProperty frames = so.FindProperty("spriteLit");
			frames.arraySize = 3;
			for (int i = 0; i < 3; i++)
			{
				frames.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(prefix + "lit_" + i);
			}

			so.FindProperty("unlitLine").stringValue = "봉화 문의 불그릇과 같은 무늬가 새겨진 봉화다.\n불씨나 빛이 닿으면 타오를 것 같다.";
			so.FindProperty("litLine").stringValue = "봉화가 타오르고 있다.\n봉화 문의 불그릇에도 불이 옮겨 붙었다.";
			if (hanging)
			{
				so.FindProperty("chainAnchorOffset").floatValue = HangingDoorBeaconChainAnchor;
			}

			so.ApplyModifiedPropertiesWithoutUndo();

			if (hanging)
			{
				Transform chain = root.transform.Find("Chain");
				if (chain != null)
				{
					chain.GetComponent<SpriteRenderer>().sprite = LoadSprite("door_beacon_chain");
				}

				beacon.ApplyLayout();
			}

			ColorGlow glow = root.GetComponent<ColorGlow>();
			if (glow != null)
			{
				SerializedObject glowObject = new SerializedObject(glow);
				glowObject.FindProperty("radius").floatValue = 3f;
				glowObject.FindProperty("offset").vector2Value = flameAt;
				glowObject.ApplyModifiedPropertiesWithoutUndo();
			}

			// 봉화 문의 열쇠라는 표시: 살펴보기 문구가 문과 이어 준다(코기는 E로 켤 수 없다).
			if (root.GetComponent<InteractSparkle>() == null)
			{
				root.AddComponent<InteractSparkle>();
			}

			PrefabUtility.SaveAsPrefabAsset(root, hanging ? HangingDoorBeaconPath : DoorBeaconPath);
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
	/// 피벗: 빛줄기와 그 물결 그림은 왼쪽 가운데(빔이 앞으로 자란다), 서 있는 봉화와 문 봉화는 아래 가운데(바닥 윗면에 놓는다), 나머지는 가운데.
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
			Vector2 pivot = file == "light_beam" || file.StartsWith("light_beam_wave_") ? new Vector2(0f, 0.5f)
				: file.StartsWith("beacon_") && !file.StartsWith("beacon_hang") && file != "beacon_chain" ? new Vector2(0.5f, 0f)
				: file.StartsWith("door_beacon_") && !file.StartsWith("door_beacon_hang") && file != "door_beacon_chain" ? new Vector2(0.5f, 0f)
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
