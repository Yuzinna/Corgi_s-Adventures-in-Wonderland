using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 색 번짐에 반응하는 사물의 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Color Props.
/// 그림은 Tools/sprite_gen/make_color_props.py가 만든 Assets/02_Resources/Sprites/Props/ColorProps/ 의 PNG를 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Puzzle/ColorProps/ 에 만든다.
///
/// 만드는 것:
///  - ColorPlatform  색이 닿아야 단단해지는 발판(ColorRestoredObject ColorOnly)
///  - ColorPlatform_Cave  동굴 그림의 색 발판. ColorPlatform 프리팹을 복사해 그림만 바꾼다(동작과 충돌 크기는 같다)
///  - GrayWall       색이 닿으면 뚫리는 회색 벽(ColorRestoredObject GrayOnly)
///  - ColorCrystal   색이 닿으면 켜져서 연결된 전원 장치에 신호를 보내는 수정(ColorCrystal)
///  - PoweredGate    전원이 들어오면 열리는 문(PoweredGate)
///  - PoweredMover   전원이 있는 동안 움직이는 발판(PoweredMover)
///  - ColorBouncePad 색이 닿아야 피어나 위로 튕겨 주는 꽃 점프대(ColorRestoredObject + ColorBouncePad)
///  - ColorLamp      색이 닿으면 불이 켜지는 등(ColorLight)
/// 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class ColorPropsSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/ColorProps";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Puzzle/ColorProps";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 16f;

	private static readonly string[] SpriteNames =
	{
		"crystal_off", "crystal_on", "gate_color", "mover_color", "bounce_pad_idle", "bounce_pad_squash",
		"lamp_off", "lamp_on", "color_platform", "color_platform_cave", "gray_wall",
	};

	[MenuItem("Corgi/Setup Color Props")]
	public static void Setup()
	{
		foreach (string name in SpriteNames)
		{
			ConfigureImporter($"{SpriteFolder}/{name}.png");
		}

		if (LoadSprite("crystal_off") == null)
		{
			Debug.LogError($"[ColorPropsSetup] 그림을 찾지 못했습니다: {SpriteFolder} (python Tools/sprite_gen/make_color_props.py {SpriteFolder} 로 생성)");
			return;
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);

		BuildColorPlatform(lit);
		BuildCaveColorPlatform();
		BuildGrayWall(lit);
		BuildColorCrystal(lit);
		BuildPoweredGate(lit);
		BuildPoweredMover(lit);
		BuildBouncePad(lit);
		BuildLamp(lit);

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[ColorPropsSetup] 프리팹 8개를 만들었습니다: {PrefabFolder}");
	}

	/// <summary>
	/// 동굴 그림의 색 발판(ColorPlatform_Cave). 지금 있는 ColorPlatform 프리팹을 그대로 복사해 그림만 color_platform_cave로 바꾼다.
	/// 그래서 충돌 크기, 번짐 반응, 회색일 때 투명도 같은 동작은 ColorPlatform과 같다. 이것만 다시 만들 때도 부른다(다른 프리팹은 건드리지 않는다).
	/// </summary>
	public static void BuildCaveColorPlatform()
	{
		ConfigureImporter($"{SpriteFolder}/color_platform_cave.png");
		Sprite sprite = LoadSprite("color_platform_cave");
		string basePath = $"{PrefabFolder}/ColorPlatform.prefab";
		if (sprite == null || AssetDatabase.LoadAssetAtPath<GameObject>(basePath) == null)
		{
			Debug.LogError($"[ColorPropsSetup] 동굴 색 발판을 만들지 못했습니다: color_platform_cave.png 또는 {basePath}가 없습니다.");
			return;
		}

		GameObject root = PrefabUtility.LoadPrefabContents(basePath);
		try
		{
			root.name = "ColorPlatform_Cave";
			root.GetComponent<SpriteRenderer>().sprite = sprite;
			Save(root, "ColorPlatform_Cave");
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	// ------------------------------------------------------------------ prefabs

	/// <summary>색이 닿아야 단단해지는 발판. 3 x 1칸.</summary>
	private static void BuildColorPlatform(Material lit)
	{
		GameObject root = NewRoot("ColorPlatform", "color_platform", lit, ground: true);
		try
		{
			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.size = new Vector2(2.95f, 0.65f);
			box.offset = new Vector2(0f, -0.015f);
			ColorRestoredObject restored = root.AddComponent<ColorRestoredObject>();
			SetDormantAlpha(restored, 0f); // 회색일 때는 보이지 않는다.
			Save(root, "ColorPlatform");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>색이 닿으면 뚫리는 회색 벽. 1 x 3칸.</summary>
	private static void BuildGrayWall(Material lit)
	{
		GameObject root = NewRoot("GrayWall", "gray_wall", lit, ground: true);
		try
		{
			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.size = new Vector2(0.9f, 2.95f);
			ColorRestoredObject restored = root.AddComponent<ColorRestoredObject>();
			SerializedObject so = new SerializedObject(restored);
			so.FindProperty("mode").enumValueIndex = (int)ColorRestoredObject.ColorMode.GrayOnly;
			so.ApplyModifiedPropertiesWithoutUndo();
			SetDormantAlpha(restored, 0f); // 색이 닿으면 완전히 사라진다.
			Save(root, "GrayWall");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>색 수정. 연결할 장치(targets)와 모드(Latch/Hold), 신호 뒤집기는 씬에서 정한다.</summary>
	private static void BuildColorCrystal(Material lit)
	{
		GameObject root = NewRoot("ColorCrystal", "crystal_off", lit, ground: false);
		try
		{
			GameObject glowObject = new GameObject("Glow");
			glowObject.transform.SetParent(root.transform, false);
			glowObject.transform.localPosition = new Vector3(0f, 0.15f, 0f);
			Light2D glow = glowObject.AddComponent<Light2D>();
			glow.lightType = Light2D.LightType.Point;
			glow.color = new Color(0.31f, 0.89f, 0.76f);
			glow.intensity = 0f;
			glow.pointLightInnerRadius = 0f;
			glow.pointLightOuterRadius = 2.5f;

			ColorCrystal crystal = root.AddComponent<ColorCrystal>();
			SerializedObject so = new SerializedObject(crystal);
			so.FindProperty("spriteRenderer").objectReferenceValue = root.GetComponent<SpriteRenderer>();
			so.FindProperty("spriteOff").objectReferenceValue = LoadSprite("crystal_off");
			so.FindProperty("spriteOn").objectReferenceValue = LoadSprite("crystal_on");
			so.FindProperty("glowLight").objectReferenceValue = glow;
			so.ApplyModifiedPropertiesWithoutUndo();
			Save(root, "ColorCrystal");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>전원 문. 1 x 3칸, 닫힌 위치가 프리팹 위치이고 위로 올라가며 열린다.</summary>
	private static void BuildPoweredGate(Material lit)
	{
		GameObject root = new GameObject("PoweredGate");
		try
		{
			GameObject body = new GameObject("Body");
			body.transform.SetParent(root.transform, false);
			SetGround(body);
			SpriteRenderer renderer = body.AddComponent<SpriteRenderer>();
			renderer.sprite = LoadSprite("gate_color");
			if (lit != null)
			{
				renderer.sharedMaterial = lit;
			}

			BoxCollider2D box = body.AddComponent<BoxCollider2D>();
			box.size = new Vector2(0.9f, 2.95f);
			Rigidbody2D rb = body.AddComponent<Rigidbody2D>();
			rb.bodyType = RigidbodyType2D.Kinematic;

			PoweredGate gate = root.AddComponent<PoweredGate>();
			SerializedObject so = new SerializedObject(gate);
			so.FindProperty("body").objectReferenceValue = body.transform;
			so.ApplyModifiedPropertiesWithoutUndo();
			Save(root, "PoweredGate");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>전원 이동 발판. 3 x 1칸. 이동량은 씬에서 정한다(기본 오른쪽 4칸).</summary>
	private static void BuildPoweredMover(Material lit)
	{
		GameObject root = NewRoot("PoweredMover", "mover_color", lit, ground: true);
		try
		{
			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.size = new Vector2(2.9f, 0.65f);
			box.offset = new Vector2(0f, -0.03f);
			Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
			rb.bodyType = RigidbodyType2D.Kinematic;
			root.AddComponent<PoweredMover>();
			Save(root, "PoweredMover");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>꽃 점프대. 색이 닿아야 피어나 단단해지고, 위에서 밟으면 튕겨 올린다.</summary>
	private static void BuildBouncePad(Material lit)
	{
		GameObject root = NewRoot("ColorBouncePad", "bounce_pad_idle", lit, ground: true);
		try
		{
			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.size = new Vector2(0.95f, 0.7f);
			box.offset = new Vector2(0f, 0.025f);
			root.AddComponent<ColorRestoredObject>();

			ColorBouncePad pad = root.AddComponent<ColorBouncePad>();
			SerializedObject so = new SerializedObject(pad);
			so.FindProperty("spriteRenderer").objectReferenceValue = root.GetComponent<SpriteRenderer>();
			so.FindProperty("spriteIdle").objectReferenceValue = LoadSprite("bounce_pad_idle");
			so.FindProperty("spriteSquash").objectReferenceValue = LoadSprite("bounce_pad_squash");
			so.FindProperty("bounceSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/ThirdParty/Corgi/Retro/Retro/Sounds/LoftSpring.wav");
			so.ApplyModifiedPropertiesWithoutUndo();
			Save(root, "ColorBouncePad");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	/// <summary>색 등. 회색일 때는 꺼져 있고 색이 닿으면 켜진다.</summary>
	private static void BuildLamp(Material lit)
	{
		GameObject root = NewRoot("ColorLamp", "lamp_off", lit, ground: false);
		try
		{
			GameObject lightObject = new GameObject("Light");
			lightObject.transform.SetParent(root.transform, false);
			lightObject.transform.localPosition = new Vector3(0f, 0.3f, 0f);
			Light2D light = lightObject.AddComponent<Light2D>();
			light.lightType = Light2D.LightType.Point;
			light.color = new Color(1f, 0.9f, 0.6f);
			light.intensity = 1.1f;
			light.pointLightInnerRadius = 0f;
			light.pointLightOuterRadius = 4f;

			ColorLight colorLight = root.AddComponent<ColorLight>();
			SerializedObject so = new SerializedObject(colorLight);
			SerializedProperty lights = so.FindProperty("lights");
			lights.arraySize = 1;
			lights.GetArrayElementAtIndex(0).objectReferenceValue = light;
			so.FindProperty("spriteRenderer").objectReferenceValue = root.GetComponent<SpriteRenderer>();
			so.FindProperty("spriteOff").objectReferenceValue = LoadSprite("lamp_off");
			so.FindProperty("spriteOn").objectReferenceValue = LoadSprite("lamp_on");
			so.ApplyModifiedPropertiesWithoutUndo();
			Save(root, "ColorLamp");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	// ------------------------------------------------------------------ helpers

	private static GameObject NewRoot(string name, string spriteName, Material lit, bool ground)
	{
		GameObject root = new GameObject(name);
		if (ground)
		{
			SetGround(root);
		}

		SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
		renderer.sprite = LoadSprite(spriteName);
		if (lit != null)
		{
			renderer.sharedMaterial = lit;
		}

		return root;
	}

	/// <summary>코기가 밟고 설 수 있는 Ground 레이어.</summary>
	private static void SetGround(GameObject go)
	{
		int ground = LayerMask.NameToLayer("Ground");
		if (ground >= 0)
		{
			go.layer = ground;
		}
		else
		{
			Debug.LogWarning("[ColorPropsSetup] 'Ground' 레이어가 없어 레이어를 지정하지 못했습니다. 코기가 밟지 못할 수 있습니다.");
		}
	}

	private static void SetDormantAlpha(ColorRestoredObject restored, float alpha)
	{
		SerializedObject so = new SerializedObject(restored);
		so.FindProperty("dormantAlpha").floatValue = alpha;
		so.ApplyModifiedPropertiesWithoutUndo();
	}

	private static void Save(GameObject root, string prefabName)
	{
		PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{prefabName}.prefab");
	}

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU.</summary>
	private static void ConfigureImporter(string path)
	{
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			return;
		}

		bool dirty = importer.textureType != TextureImporterType.Sprite
			|| importer.spriteImportMode != SpriteImportMode.Single
			|| !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
			|| importer.filterMode != FilterMode.Point
			|| importer.textureCompression != TextureImporterCompression.Uncompressed
			|| importer.mipmapEnabled
			|| !importer.alphaIsTransparency;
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
		importer.SaveAndReimport();
	}
}
