using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 새 전기벽(ElectricBarrier)과 전원 스위치(PowerSwitch) 프리팹을 만드는 설정 도구.
/// 메뉴: Corgi/Setup Electric Barrier. 프리팹은 기존 전기벽과 같은 폴더(Assets/04_Prefabs/Prefabs/Hazards/ElectricWall)에 만든다.
/// 스프라이트는 Tools/sprite_gen/make_electric_barrier.py가 만든 Assets/02_Resources/Sprites/Props/ElectricBarrier/*.png를 쓴다.
/// 다시 실행하면 두 프리팹을 처음부터 다시 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스는 연결이 유지된다.
/// </summary>
public static class ElectricBarrierSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/ElectricBarrier";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Hazards/ElectricWall";
	private const string BarrierPrefabPath = PrefabFolder + "/ElectricBarrier.prefab";
	private const string SwitchPrefabPath = PrefabFolder + "/PowerSwitch.prefab";
	private const string PathPrefabPath = PrefabFolder + "/ElectricBarrierPath.prefab";
	private const string LoopClipPath = PrefabFolder + "/Sounds/white_noise_long.wav";
	private const string ZapClipPath = "Assets/04_Prefabs/Prefabs/Hazards/PowerSupply/Lazer/이걸 사용/laser-rifle_uvJVY5a.mp3";  // 닿아 죽을 때(progress.md 3-97장)
	private const string ToggleClipPath = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/LoftMechanism.wav";               // 레버 당김(다른 레버와 같은 소리)
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
	private const float PixelsPerUnit = 16f;

	[MenuItem("Corgi/Setup Electric Barrier")]
	public static void Setup()
	{
		ConfigureAllImporters();

		Sprite[] beamFrames = LoadSprites("beam_");
		Sprite[] postOn = LoadSprites("post_on_");
		Sprite[] flareFrames = LoadSprites("flare_");
		Sprite postOff = LoadSprite("post_off");
		Sprite switchOn = LoadSprite("switch_on");
		Sprite switchOff = LoadSprite("switch_off");
		if (beamFrames.Length == 0 || postOn.Length == 0 || postOff == null || flareFrames.Length == 0 || switchOn == null || switchOff == null)
		{
			Debug.LogError($"[ElectricBarrierSetup] 스프라이트를 찾지 못했습니다: {SpriteFolder} (python Tools/sprite_gen/make_electric_barrier.py {SpriteFolder} 로 생성)");
			return;
		}

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		Material unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
		Material particle = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
		AudioClip loopClip = AssetDatabase.LoadAssetAtPath<AudioClip>(LoopClipPath);

		BuildBarrier(beamFrames, postOn, postOff, flareFrames, lit, unlit, particle, loopClip);
		BuildBarrierPath();
		BuildSwitch(switchOn, switchOff, lit);

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[ElectricBarrierSetup] 만들었습니다: {BarrierPrefabPath}, {PathPrefabPath}, {SwitchPrefabPath}");
	}

	private static void BuildBarrier(Sprite[] beamFrames, Sprite[] postOn, Sprite postOff, Sprite[] flareFrames,
		Material lit, Material unlit, Material particleMaterial, AudioClip loopClip)
	{
		GameObject root = new GameObject("ElectricBarrier");
		try
		{
			BoxCollider2D hazard = root.AddComponent<BoxCollider2D>();
			hazard.isTrigger = true;

			AudioSource loop = root.AddComponent<AudioSource>();
			loop.playOnAwake = false;
			loop.loop = true;
			loop.spatialBlend = 0f;

			SpriteRenderer startPost = AddSprite(root.transform, "StartPost", postOn[0], lit, 0);
			SpriteRenderer endPost = AddSprite(root.transform, "EndPost", postOn[0], lit, 0);
			SpriteRenderer beam = AddSprite(root.transform, "Beam", beamFrames[0], unlit, 1);
			beam.drawMode = SpriteDrawMode.Tiled;
			beam.tileMode = SpriteTileMode.Continuous;
			SpriteRenderer flare = AddSprite(root.transform, "Flare", flareFrames[0], unlit, 3);
			ParticleSystem sparks = AddSparks(root.transform, particleMaterial);
			Light2D glow = AddGlow(root.transform);

			ElectricBarrier barrier = root.AddComponent<ElectricBarrier>();
			SerializedObject so = new SerializedObject(barrier);
			so.FindProperty("startPost").objectReferenceValue = startPost;
			so.FindProperty("endPost").objectReferenceValue = endPost;
			so.FindProperty("beam").objectReferenceValue = beam;
			so.FindProperty("flare").objectReferenceValue = flare;
			so.FindProperty("sparks").objectReferenceValue = sparks;
			so.FindProperty("glow").objectReferenceValue = glow;
			so.FindProperty("loopSource").objectReferenceValue = loop;
			AssignSprites(so.FindProperty("beamFrames"), beamFrames);
			AssignSprites(so.FindProperty("postOnFrames"), postOn);
			AssignSprites(so.FindProperty("flareFrames"), flareFrames);
			so.FindProperty("postOff").objectReferenceValue = postOff;
			so.FindProperty("blockedLoopSfx").objectReferenceValue = loopClip;
			so.FindProperty("zapSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ZapClipPath);
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, BarrierPrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>경로형 전기벽(ㄱ자 예시). 구간마다 ElectricBarrier 프리팹을 놓는 컨테이너라서 위에서 만든 직선 프리팹이 먼저 있어야 한다.</summary>
	private static void BuildBarrierPath()
	{
		AssetDatabase.ImportAsset(BarrierPrefabPath);
		ElectricBarrier segment = AssetDatabase.LoadAssetAtPath<ElectricBarrier>(BarrierPrefabPath);
		if (segment == null)
		{
			Debug.LogError($"[ElectricBarrierSetup] 직선 전기벽 프리팹을 읽지 못해 경로형을 만들지 못했습니다: {BarrierPrefabPath}");
			return;
		}

		GameObject root = new GameObject("ElectricBarrierPath");
		try
		{
			ElectricBarrierPath path = root.AddComponent<ElectricBarrierPath>();
			SerializedObject so = new SerializedObject(path);
			so.FindProperty("segmentPrefab").objectReferenceValue = segment;
			so.ApplyModifiedPropertiesWithoutUndo();
			PrefabUtility.SaveAsPrefabAsset(root, PathPrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static void BuildSwitch(Sprite on, Sprite off, Material lit)
	{
		GameObject root = new GameObject("PowerSwitch");
		try
		{
			int interactable = LayerMask.NameToLayer("Interactable");
			if (interactable >= 0)
			{
				root.layer = interactable;
			}
			else
			{
				Debug.LogWarning("[ElectricBarrierSetup] 'Interactable' 레이어가 없어 PowerSwitch 레이어를 지정하지 못했습니다.");
			}

			BoxCollider2D col = root.AddComponent<BoxCollider2D>();
			col.isTrigger = true;
			col.size = new Vector2(1f, 1f);

			SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
			renderer.sprite = on;
			renderer.sharedMaterial = lit;
			renderer.sortingOrder = 1;

			PowerSwitch powerSwitch = root.AddComponent<PowerSwitch>();
			SerializedObject so = new SerializedObject(powerSwitch);
			so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
			so.FindProperty("spriteOn").objectReferenceValue = on;
			so.FindProperty("spriteOff").objectReferenceValue = off;
			so.FindProperty("toggleSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ToggleClipPath);
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, SwitchPrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, int order)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sharedMaterial = material;
		renderer.sortingOrder = order;
		return renderer;
	}

	/// <summary>상자와 맞닿은 지점에서 튀는 도트 불꽃. 1~2픽셀 크기의 네모 입자라 도트 화풍과 맞는다.</summary>
	private static ParticleSystem AddSparks(Transform parent, Material material)
	{
		GameObject go = new GameObject("Sparks");
		go.transform.SetParent(parent, false);
		ParticleSystem ps = go.AddComponent<ParticleSystem>();
		ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		ParticleSystem.MainModule main = ps.main;
		main.loop = true;
		main.playOnAwake = false;
		main.duration = 1f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 4.5f);
		main.startSize = new ParticleSystem.MinMaxCurve(1f / PixelsPerUnit, 2f / PixelsPerUnit);
		main.gravityModifier = 1.4f;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = 80;

		Gradient colors = new Gradient();
		colors.SetKeys(
			new[]
			{
				new GradientColorKey(new Color(0.39f, 0.97f, 1f), 0f),
				new GradientColorKey(Color.white, 0.5f),
				new GradientColorKey(new Color(1f, 0.76f, 0.42f), 1f),
			},
			new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
		ParticleSystem.MinMaxGradient startColor = new ParticleSystem.MinMaxGradient(colors);
		startColor.mode = ParticleSystemGradientMode.RandomColor;
		main.startColor = startColor;

		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = true;
		emission.rateOverTime = 28f;

		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.radius = 0.04f;

		ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
		size.enabled = true;
		size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

		ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
		renderer.renderMode = ParticleSystemRenderMode.Billboard;
		renderer.sharedMaterial = material;
		renderer.sortingOrder = 4;
		return ps;
	}

	private static Light2D AddGlow(Transform parent)
	{
		GameObject go = new GameObject("Glow");
		go.transform.SetParent(parent, false);
		Light2D light = go.AddComponent<Light2D>();
		light.lightType = Light2D.LightType.Point;
		light.color = new Color(0.39f, 0.97f, 1f);
		light.intensity = 0.8f;
		light.pointLightInnerRadius = 0f;
		light.pointLightOuterRadius = 2.5f;
		return light;
	}

	private static void AssignSprites(SerializedProperty array, Sprite[] sprites)
	{
		array.arraySize = sprites.Length;
		for (int i = 0; i < sprites.Length; i++)
		{
			array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
		}
	}

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
	}

	/// <summary>이름이 prefix로 시작하는 PNG를 번호 순서로 가져온다.</summary>
	private static Sprite[] LoadSprites(string prefix)
	{
		System.Collections.Generic.List<Sprite> list = new System.Collections.Generic.List<Sprite>();
		for (int i = 0; i < 32; i++)
		{
			Sprite sprite = LoadSprite(prefix + i);
			if (sprite == null)
			{
				if (i > 0) break;
				continue;
			}

			list.Add(sprite);
		}

		return list.ToArray();
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU. 타일 모드용으로 메시는 FullRect.</summary>
	private static void ConfigureAllImporters()
	{
		foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteFolder }))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
			if (importer == null)
			{
				continue;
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
			importer.ReadTextureSettings(settings);
			settings.spriteMeshType = SpriteMeshType.FullRect;
			importer.SetTextureSettings(settings);
			importer.SaveAndReimport();
		}
	}
}
