using UnityEditor;
using UnityEngine;

/// <summary>
/// 레일 톱날(RailSaw) 프리팹 3종(초원, 동굴, 분홍 산맥 팔레트)을 만드는 설정 도구. 메뉴: Corgi/Setup Rail Saw.
/// 스프라이트는 Tools/sprite_gen/make_rail_saw.py가 만든 Assets/02_Resources/Sprites/Props/RailSaw/*.png를 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Hazards/RailSaw/ 에 만든다. 직선(RailSaw_*)과 경로형 예시(RailSawPath_*: 닫힌 ㅁ자) 두 종류다.
/// 다시 실행하면 프리팹을 처음부터 다시 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스는 연결이 유지된다.
/// 크기 배율(RailSaw.bladeScale)은 팔레트마다 정한다: 동굴, 분홍 산맥은 2(지름 3칸, 점프로 못 넘음), 초원 가시 열매는 1.
/// </summary>
public static class RailSawSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/RailSaw";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Hazards/RailSaw";
	private const string LoopClipPath = "Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/Sounds/white_noise_long.wav";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 16f;

	private struct Skin
	{
		public string key;          // 스프라이트 파일 이름에 들어가는 키
		public string prefabName;
		public Color sparkA;
		public Color sparkB;
		public float bladeScale;    // RailSaw.bladeScale
	}

	private static readonly Skin[] Skins =
	{
		new Skin { key = "meadow", prefabName = "RailSaw_Meadow", sparkA = new Color(0.96f, 0.91f, 0.63f), sparkB = new Color(0.61f, 0.82f, 0.35f), bladeScale = 1f },
		new Skin { key = "cave", prefabName = "RailSaw_Cave", sparkA = new Color(0.85f, 0.96f, 1f), sparkB = new Color(0.5f, 0.77f, 1f), bladeScale = 2f },
		new Skin { key = "mountain", prefabName = "RailSaw_Mountain", sparkA = new Color(1f, 0.82f, 0.48f), sparkB = new Color(1f, 0.48f, 0.54f), bladeScale = 2f },
	};

	[MenuItem("Corgi/Setup Rail Saw")]
	public static void Setup()
	{
		ConfigureAllImporters();
		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder("Assets/04_Prefabs/Prefabs/Hazards", "RailSaw");
		}

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		Material particle = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
		AudioClip loopClip = AssetDatabase.LoadAssetAtPath<AudioClip>(LoopClipPath);

		int built = 0;
		foreach (Skin skin in Skins)
		{
			Sprite[] frames = LoadFrames(skin.key);
			Sprite rail = LoadSprite($"rail_{skin.key}");
			Sprite cap = LoadSprite($"cap_{skin.key}");
			if (frames.Length == 0 || rail == null || cap == null)
			{
				Debug.LogError($"[RailSawSetup] '{skin.key}' 스프라이트를 찾지 못했습니다: {SpriteFolder} (python Tools/sprite_gen/make_rail_saw.py {SpriteFolder} 로 생성)");
				continue;
			}

			Sprite[] corners = LoadCorners(skin.key);
			if (corners.Length < 4)
			{
				Debug.LogError($"[RailSawSetup] '{skin.key}' 모서리 스프라이트(corner_{skin.key}_ld/lu/rd/ru)를 찾지 못했습니다. make_rail_saw.py를 다시 실행하세요.");
				continue;
			}

			Build(skin, frames, rail, cap, corners, lit, particle, loopClip, false);
			Build(skin, frames, rail, cap, corners, lit, particle, loopClip, true);
			built += 2;
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[RailSawSetup] 프리팹 {built}개를 만들었습니다(직선 RailSaw_*, 경로형 RailSawPath_*): {PrefabFolder}");
	}

	/// <summary>path가 false면 직선 톱날(RailSaw_*), true면 경로형 예시(RailSawPath_*: 닫힌 ㅁ자)를 만든다. 동작은 같은 RailSaw 스크립트다.</summary>
	private static void Build(Skin skin, Sprite[] frames, Sprite rail, Sprite cap, Sprite[] corners, Material lit, Material particleMaterial, AudioClip loopClip, bool path)
	{
		string prefabName = path ? skin.prefabName.Replace("RailSaw_", "RailSawPath_") : skin.prefabName;
		GameObject root = new GameObject(prefabName);
		try
		{
			AudioSource loop = root.AddComponent<AudioSource>();
			loop.playOnAwake = false;
			loop.loop = true;
			loop.spatialBlend = 0f;

			SpriteRenderer railRenderer = AddSprite(root.transform, "Rail", rail, lit, 0);
			railRenderer.drawMode = SpriteDrawMode.Tiled;
			railRenderer.tileMode = SpriteTileMode.Continuous;
			SpriteRenderer capStart = AddSprite(root.transform, "CapStart", cap, lit, 1);
			SpriteRenderer capEnd = AddSprite(root.transform, "CapEnd", cap, lit, 1);
			SpriteRenderer blade = AddSprite(root.transform, "Blade", frames[0], lit, 2);
			ParticleSystem sparks = AddSparks(root.transform, particleMaterial, skin.sparkA, skin.sparkB);

			RailSaw saw = root.AddComponent<RailSaw>();
			SerializedObject so = new SerializedObject(saw);
			so.FindProperty("rail").objectReferenceValue = railRenderer;
			so.FindProperty("capStart").objectReferenceValue = capStart;
			so.FindProperty("capEnd").objectReferenceValue = capEnd;
			so.FindProperty("blade").objectReferenceValue = blade;
			so.FindProperty("sparks").objectReferenceValue = sparks;
			so.FindProperty("loopSource").objectReferenceValue = loop;
			so.FindProperty("jamLoopSfx").objectReferenceValue = loopClip;
			so.FindProperty("bladeScale").floatValue = skin.bladeScale;
			blade.transform.localScale = new Vector3(skin.bladeScale, skin.bladeScale, 1f);
			SerializedProperty cornerArray = so.FindProperty("cornerSprites");
			cornerArray.arraySize = corners.Length;
			for (int i = 0; i < corners.Length; i++)
			{
				cornerArray.GetArrayElementAtIndex(i).objectReferenceValue = corners[i];
			}

			if (path)
			{
				// 경로형 예시: 닫힌 ㅁ자(5x3칸). 직선용 레일과 막이는 끄고, 실행 중과 미리보기에서는 경로 그림이 자동으로 만들어진다.
				Vector2[] square = { new Vector2(0f, 0f), new Vector2(5f, 0f), new Vector2(5f, -3f), new Vector2(0f, -3f) };
				SerializedProperty pointArray = so.FindProperty("points");
				pointArray.arraySize = square.Length;
				for (int i = 0; i < square.Length; i++)
				{
					pointArray.GetArrayElementAtIndex(i).vector2Value = square[i];
				}

				so.FindProperty("closed").boolValue = true;
				railRenderer.enabled = false;
				capStart.enabled = false;
				capEnd.enabled = false;
			}
			SerializedProperty array = so.FindProperty("bladeFrames");
			array.arraySize = frames.Length;
			for (int i = 0; i < frames.Length; i++)
			{
				array.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
			}

			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{prefabName}.prefab");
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

	/// <summary>상자에 걸린 접촉점에서 튀는 도트 불꽃. 1~2픽셀 네모 입자, 팔레트 두 색 중 무작위.</summary>
	private static ParticleSystem AddSparks(Transform parent, Material material, Color a, Color b)
	{
		GameObject go = new GameObject("Sparks");
		go.transform.SetParent(parent, false);
		ParticleSystem ps = go.AddComponent<ParticleSystem>();
		ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

		ParticleSystem.MainModule main = ps.main;
		main.loop = true;
		main.playOnAwake = false;
		main.duration = 1f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 4f);
		main.startSize = new ParticleSystem.MinMaxCurve(1f / PixelsPerUnit, 2f / PixelsPerUnit);
		main.gravityModifier = 1.4f;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = 60;
		main.startColor = new ParticleSystem.MinMaxGradient(a, b);

		ParticleSystem.EmissionModule emission = ps.emission;
		emission.enabled = true;
		emission.rateOverTime = 30f;

		ParticleSystem.ShapeModule shape = ps.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.radius = 0.05f;

		ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
		size.enabled = true;
		size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

		ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
		renderer.renderMode = ParticleSystemRenderMode.Billboard;
		renderer.sharedMaterial = material;
		renderer.sortingOrder = 4;
		return ps;
	}

	/// <summary>직각 모서리 4장을 ld, lu, rd, ru 순서로 가져온다(RailSaw.cornerSprites의 순서).</summary>
	private static Sprite[] LoadCorners(string skinKey)
	{
		string[] orients = { "ld", "lu", "rd", "ru" };
		System.Collections.Generic.List<Sprite> list = new System.Collections.Generic.List<Sprite>();
		foreach (string orient in orients)
		{
			Sprite sprite = LoadSprite($"corner_{skinKey}_{orient}");
			if (sprite != null)
			{
				list.Add(sprite);
			}
		}

		return list.ToArray();
	}

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
	}

	private static Sprite[] LoadFrames(string skinKey)
	{
		System.Collections.Generic.List<Sprite> list = new System.Collections.Generic.List<Sprite>();
		for (int i = 0; i < 16; i++)
		{
			Sprite sprite = LoadSprite($"saw_{skinKey}_{i}");
			if (sprite == null)
			{
				break;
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
