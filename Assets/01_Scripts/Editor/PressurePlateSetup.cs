using UnityEditor;
using UnityEngine;

/// <summary>
/// 발판 스위치(PressurePlate) 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Pressure Plate.
/// 그림은 Tools/sprite_gen/make_pressure_plate.py가 만든 Assets/02_Resources/Sprites/Props/PressurePlate/*.png(32x6, 16 PPU)를 쓴다.
/// 피벗은 바닥 윗면 선(아래에서 4/6)이라 프리팹 루트를 바닥 윗면에 놓는다. 소리는 쇠창살·엘리베이터 레버와 같은 기계 소리를 쓴다.
/// 다시 실행하면 프리팹을 처음부터 다시 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스는 연결이 유지된다.
/// </summary>
public static class PressurePlateSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/PressurePlate";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Puzzle/PressurePlate";
	private const string PrefabPath = PrefabFolder + "/PressurePlate.prefab";
	private const string ClickSoundPath = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/LoftMechanism.wav";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 16f;
	private static readonly Vector2 Pivot = new Vector2(0.5f, 4f / 6f);

	[MenuItem("Corgi/Setup Pressure Plate")]
	public static void Setup()
	{
		ConfigureImporters();
		Sprite up = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/pressure_plate_up.png");
		Sprite down = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + "/pressure_plate_down.png");
		if (up == null || down == null)
		{
			Debug.LogError($"[PressurePlateSetup] 그림을 찾지 못했습니다: {SpriteFolder} (python -B Tools/sprite_gen/make_pressure_plate.py {SpriteFolder} 로 생성)");
			return;
		}

		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder("Assets/04_Prefabs/Prefabs/Puzzle", "PressurePlate");
		}

		GameObject root = new GameObject("PressurePlate");
		try
		{
			SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
			renderer.sprite = up;
			renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
			renderer.sortingOrder = 2;

			PressurePlate plate = root.AddComponent<PressurePlate>();
			SerializedObject so = new SerializedObject(plate);
			so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
			so.FindProperty("spriteUp").objectReferenceValue = up;
			so.FindProperty("spriteDown").objectReferenceValue = down;
			AudioClip click = LeverSound();
			so.FindProperty("pressSfx").objectReferenceValue = click;
			so.FindProperty("releaseSfx").objectReferenceValue = click;
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}

		AssetDatabase.SaveAssets();
		Debug.Log($"[PressurePlateSetup] 프리팹을 만들었습니다: {PrefabPath}");
	}

	/// <summary>쇠창살 레버, 엘리베이터 레버와 같은 기계 소리(LoftMechanism). 없으면 소리 없이 만든다.</summary>
	private static AudioClip LeverSound()
	{
		return AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSoundPath);
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU, 피벗은 바닥 윗면 선.</summary>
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

			TextureImporterSettings settings = new TextureImporterSettings();
			importer.ReadTextureSettings(settings);
			bool dirty = importer.textureType != TextureImporterType.Sprite
				|| importer.spriteImportMode != SpriteImportMode.Single
				|| !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
				|| importer.filterMode != FilterMode.Point
				|| importer.textureCompression != TextureImporterCompression.Uncompressed
				|| importer.mipmapEnabled
				|| settings.spriteAlignment != (int)SpriteAlignment.Custom
				|| settings.spritePivot != Pivot;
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
			settings.spriteAlignment = (int)SpriteAlignment.Custom;
			settings.spritePivot = Pivot;
			settings.spriteMeshType = SpriteMeshType.FullRect;
			importer.SetTextureSettings(settings);
			importer.SaveAndReimport();
		}
	}
}
