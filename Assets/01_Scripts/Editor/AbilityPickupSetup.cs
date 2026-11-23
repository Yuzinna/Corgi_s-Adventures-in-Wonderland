using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 능력 획득 오브젝트(AbilityPickup) 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Ability Pickup.
/// 그림은 Tools/sprite_gen/make_ability_icon.py가 만든 Assets/02_Resources/Sprites/Props/Ability/gravity_paw(.png, _glow.png)를 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Abilities/Ability/AbilityPickup_GravityFlip.prefab. 거꾸로 발바닥(ability_gravity_flip)을 준다.
/// 다시 실행하면 프리팹을 새로 만든다(손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class AbilityPickupSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/Ability";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Abilities/Ability";
	private const string PrefabPath = PrefabFolder + "/AbilityPickup_GravityFlip.prefab";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 16f;

	[MenuItem("Corgi/Setup Ability Pickup")]
	public static void Setup()
	{
		ConfigureImporter(SpriteFolder + "/gravity_paw.png");
		ConfigureImporter(SpriteFolder + "/gravity_paw_glow.png");

		Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/gravity_paw.png");
		Sprite glow = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/gravity_paw_glow.png");
		if (icon == null || glow == null)
		{
			Debug.LogError($"[AbilityPickupSetup] 그림을 찾지 못했습니다: {SpriteFolder} (python Tools/sprite_gen/make_ability_icon.py {SpriteFolder} 로 생성)");
			return;
		}

		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder("Assets/04_Prefabs/Prefabs/Abilities", "Ability");
		}

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);

		GameObject root = new GameObject("AbilityPickup_GravityFlip");
		try
		{
			CircleCollider2D trigger = root.AddComponent<CircleCollider2D>();
			trigger.isTrigger = true;
			trigger.radius = 0.6f;

			GameObject visual = new GameObject("Visual");
			visual.transform.SetParent(root.transform, false);

			SpriteRenderer haloRenderer = AddSprite(visual.transform, "Halo", glow, lit, 1);
			haloRenderer.color = new Color(0.7f, 0.82f, 1f, 0.55f);
			haloRenderer.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
			AddSprite(visual.transform, "Icon", icon, lit, 2);

			GameObject lightObject = new GameObject("Glow");
			lightObject.transform.SetParent(root.transform, false);
			Light2D light = lightObject.AddComponent<Light2D>();
			light.lightType = Light2D.LightType.Point;
			light.color = new Color(0.72f, 0.66f, 1f);
			light.intensity = 0.9f;
			light.pointLightInnerRadius = 0f;
			light.pointLightOuterRadius = 3f;

			// PersistentId는 AbilityPickup이 요구해서 함께 붙는다. 프리팹 원본에는 ID를 두지 않는다(씬 인스턴스가 각자 받는다).
			AbilityPickup pickup = root.AddComponent<AbilityPickup>();
			SerializedObject so = new SerializedObject(pickup);
			so.FindProperty("visual").objectReferenceValue = visual.transform;
			so.ApplyModifiedPropertiesWithoutUndo();

			PersistentId persistentId = root.GetComponent<PersistentId>();
			if (persistentId != null)
			{
				SerializedObject idObject = new SerializedObject(persistentId);
				idObject.FindProperty("id").stringValue = string.Empty;
				idObject.ApplyModifiedPropertiesWithoutUndo();
			}

			PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[AbilityPickupSetup] 만들었습니다: {PrefabPath}");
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
