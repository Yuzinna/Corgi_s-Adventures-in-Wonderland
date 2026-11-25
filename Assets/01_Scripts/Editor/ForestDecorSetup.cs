using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 숲 배경 장식(작은 나무, 그루터기, 고목, 잎 더미) 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Forest Decor.
/// 그림은 Tools/sprite_gen/make_forest_decor.py가 만든 Assets/02_Resources/Sprites/Props/ForestDecor/ 의 PNG를 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/World/Decor/ 에 만든다.
///
/// - 기존 장식(Grasslands 시트의 Tree1/2, Bush, TreeStump)과 같은 8 PPU다. 도트 크기가 맞아서 같은 방에 섞어 놓아도 어울린다.
///   (16 PPU인 Retro 소품보다 도트가 두 배 크다. 크기를 바꾸고 싶으면 PixelsPerUnit를 바꾸거나 인스턴스의 Scale을 쓴다.)
/// - 피벗은 그림의 바닥 중앙이다. 바닥 타일의 윗면 y에 놓으면 그대로 땅 위에 선다(기존 장식은 중심 피벗이라 높이/2를 더해야 했다).
/// - 충돌이 없고 소팅 오더가 음수라서 타일맵(0)과 코기 뒤에 그려진다. 겹치는 장식끼리는 큰 것이 더 뒤(더 작은 값)에 있다.
/// - 머티리얼은 Sprite-Lit-Default라서 방의 조명을 받는다(어두운 방에서 장식만 밝게 떠 보이지 않는다).
/// 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class ForestDecorSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/ForestDecor";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/World/Decor";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 8f;

	private struct Entry
	{
		public string prefabName;
		public string spriteName;
		public int sortingOrder;

		public Entry(string prefabName, string spriteName, int sortingOrder)
		{
			this.prefabName = prefabName;
			this.spriteName = spriteName;
			this.sortingOrder = sortingOrder;
		}
	}

	private static readonly Entry[] Entries =
	{
		new Entry("ForestAncientTree", "forest_ancient_tree", -4),
		new Entry("ForestSmallTree", "forest_small_tree", -3),
		new Entry("ForestStump", "forest_stump", -2),
		new Entry("ForestLeafPile_A", "forest_leaf_pile_a", -2),
		new Entry("ForestLeafPile_B", "forest_leaf_pile_b", -2),
	};

	[MenuItem("Corgi/Setup Forest Decor")]
	public static void Setup()
	{
		foreach (Entry entry in Entries)
		{
			ConfigureImporter($"{SpriteFolder}/{entry.spriteName}.png");
		}

		foreach (Entry entry in Entries)
		{
			if (LoadSprite(entry.spriteName) == null)
			{
				Debug.LogError($"[ForestDecorSetup] 그림을 찾지 못했습니다: {SpriteFolder}/{entry.spriteName}.png (python -B Tools/sprite_gen/make_forest_decor.py {SpriteFolder} 로 생성)");
				return;
			}
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		foreach (Entry entry in Entries)
		{
			GameObject root = new GameObject(entry.prefabName);
			try
			{
				SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
				renderer.sprite = LoadSprite(entry.spriteName);
				renderer.sortingOrder = entry.sortingOrder;
				if (lit != null)
				{
					renderer.sharedMaterial = lit;
				}

				PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{entry.prefabName}.prefab");
			}
			finally
			{
				Object.DestroyImmediate(root);
			}
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[ForestDecorSetup] 프리팹 {Entries.Length}개를 만들었습니다: {PrefabFolder}. 피벗이 바닥 중앙이라 바닥 윗면 y에 놓으면 땅 위에 섭니다.");
	}

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 8 PPU. 피벗은 바닥 중앙.</summary>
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
		settings.spritePivot = new Vector2(0.5f, 0f);
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
	}
}
