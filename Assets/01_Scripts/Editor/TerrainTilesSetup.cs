using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 초원(챕터 1)과 용암 산(챕터 3)용 지형 타일을 만드는 설정 도구. 메뉴: Corgi/Setup Terrain Tiles.
///
/// 그림은 Tools/sprite_gen/make_terrain_tiles.py가 만든 Assets/02_Resources/Sprites/Tiles/ 의 PNG 4장(tiles_*.png)과
/// 규칙 설명 tiles_spec.json이다(python -B make_terrain_tiles.py Assets/02_Resources/Sprites/Tiles). 이 도구가 하는 일:
///   1. 시트를 16x16 스프라이트로 잘라 임포트한다(16 PPU, Point, 무압축). 다시 실행해도 스프라이트 ID가 유지돼서 씬에 칠한 타일이 깨지지 않는다.
///   2. spec대로 룰 타일(RuleTile)과 애니메이션 타일(AnimatedTile)을 Assets/02_Resources/Tilemap/{Meadow, PinkMountain, Lava}/ 에 만든다.
///      이미 있으면 같은 에셋을 갱신한다(GUID 유지).
///   3. 만든 타일을 Assets/02_Resources/Tilemap/RetroPalette.prefab(타일 팔레트) 아래쪽에 한 칸씩 추가한다. 기존 타일은 건드리지 않는다.
/// 룰은 8방향 이웃을 모두 보는 47조각이다(평지, 모서리, 안쪽 모서리, 기둥, 천장, 외톨이). 충돌은 Grid(칸 단위 사각형)이고,
/// 얇은 발판 MeadowLedge만 Sprite 충돌(그림 높이만큼)이다.
/// </summary>
public static class TerrainTilesSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Tiles";
	private const string TileRoot = "Assets/02_Resources/Tilemap";
	private const string PalettePath = "Assets/02_Resources/Tilemap/RetroPalette.prefab";
	private const float PixelsPerUnit = 16f;

	[Serializable]
	private class SpecRoot
	{
		public SheetSpec[] sheets;
		public TileSpec[] tiles;
	}

	[Serializable]
	private class SheetSpec
	{
		public string name;
		public string png;
		public int columns;
		public int cell;
		public string[] sprites;
	}

	[Serializable]
	private class RuleSpec
	{
		public int[] neighbors;
		public string[] sprites;
		public string output;
		public float speed;
	}

	[Serializable]
	private class TileSpec
	{
		public string type;
		public string name;
		public string folder;
		public string sheet;
		public string collider;
		public string defaultSprite;
		public float speed;
		public string[] sprites;
		public RuleSpec[] rules;
	}

	/// <summary>팔레트에 놓는 순서: 한 줄에 같은 종류끼리, 칸 사이를 하나씩 띄운다(같은 룰 타일이 서로 붙어 모양이 바뀌지 않게).</summary>
	private static readonly string[][] PaletteRows =
	{
		new[] { "MeadowGrass", "MeadowSoil", "MeadowStone", "MeadowLedge" },
		new[] { "MeadowGrassTuft", "MeadowTallGrass", "MeadowFlowerPink", "MeadowFlowerYellow", "MeadowFlowerWhite", "MeadowFlowerBlue", "MeadowVine" },
		new[] { "PinkRock", "MagmaRock", "BasaltBrick", "LavaPool", "LavaFall" },
	};

	private const int PaletteFirstX = -2;
	private const int PaletteFirstY = -9;
	private const int PaletteRowStep = 2;
	private const int PaletteColumnStep = 2;

	[MenuItem("Corgi/Setup Terrain Tiles")]
	public static void Setup()
	{
		string specPath = $"{SpriteFolder}/tiles_spec.json";
		if (!File.Exists(specPath))
		{
			Debug.LogError($"[TerrainTilesSetup] {specPath} 가 없습니다. python -B Tools/sprite_gen/make_terrain_tiles.py {SpriteFolder} 로 먼저 만드세요.");
			return;
		}

		SpecRoot spec = JsonUtility.FromJson<SpecRoot>(File.ReadAllText(specPath));
		if (spec == null || spec.sheets == null || spec.tiles == null)
		{
			Debug.LogError("[TerrainTilesSetup] tiles_spec.json을 읽지 못했습니다.");
			return;
		}

		AssetDatabase.Refresh();
		Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
		foreach (SheetSpec sheet in spec.sheets)
		{
			if (!ImportSheet(sheet))
			{
				return;
			}

			string path = $"{SpriteFolder}/{sheet.png}";
			foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
			{
				sprites[sprite.name] = sprite;
			}
		}

		Dictionary<string, TileBase> tiles = new Dictionary<string, TileBase>();
		foreach (TileSpec tile in spec.tiles)
		{
			TileBase asset = tile.type == "rule" ? BuildRuleTile(tile, sprites) : BuildAnimatedTile(tile, sprites);
			if (asset == null)
			{
				return;
			}

			tiles[tile.name] = asset;
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		AddToPalette(tiles);
		Debug.Log($"[TerrainTilesSetup] 스프라이트 시트 {spec.sheets.Length}장, 타일 {spec.tiles.Length}개를 만들고 타일 팔레트({PalettePath})에 추가했습니다. 폴더: {TileRoot}/(Meadow, PinkMountain, Lava)");
	}

	// ------------------------------------------------------------ sprites

	private static bool ImportSheet(SheetSpec sheet)
	{
		string path = $"{SpriteFolder}/{sheet.png}";
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			Debug.LogError($"[TerrainTilesSetup] 시트를 찾지 못했습니다: {path}");
			return false;
		}

		importer.textureType = TextureImporterType.Sprite;
		importer.spriteImportMode = SpriteImportMode.Multiple;
		importer.spritePixelsPerUnit = PixelsPerUnit;
		importer.filterMode = FilterMode.Point;
		importer.textureCompression = TextureImporterCompression.Uncompressed;
		importer.mipmapEnabled = false;
		importer.alphaIsTransparency = true;
		importer.isReadable = false;
		importer.npotScale = TextureImporterNPOTScale.None;
		TextureImporterSettings settings = new TextureImporterSettings();
		importer.ReadTextureSettings(settings);
		settings.spriteMeshType = SpriteMeshType.FullRect;
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();

		int rows = (sheet.sprites.Length + sheet.columns - 1) / sheet.columns;
		int height = rows * sheet.cell;

		SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
		factories.Init();
		ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
		provider.InitSpriteEditorDataProvider();

		Dictionary<string, GUID> existing = new Dictionary<string, GUID>();
		foreach (SpriteRect old in provider.GetSpriteRects())
		{
			existing[old.name] = old.spriteID;
		}

		SpriteRect[] rects = new SpriteRect[sheet.sprites.Length];
		List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();
		for (int i = 0; i < sheet.sprites.Length; i++)
		{
			int col = i % sheet.columns;
			int row = i / sheet.columns;
			string spriteName = sheet.sprites[i];
			SpriteRect rect = new SpriteRect
			{
				name = spriteName,
				rect = new Rect(col * sheet.cell, height - (row + 1) * sheet.cell, sheet.cell, sheet.cell),
				alignment = SpriteAlignment.Center,
				pivot = new Vector2(0.5f, 0.5f),
				spriteID = existing.TryGetValue(spriteName, out GUID id) ? id : GUID.Generate(),
			};
			rects[i] = rect;
			pairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
		}

		provider.SetSpriteRects(rects);
		ISpriteNameFileIdDataProvider nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
		if (nameProvider != null)
		{
			nameProvider.SetNameFileIdPairs(pairs);
		}

		provider.Apply();
		importer.SaveAndReimport();
		return true;
	}

	// ------------------------------------------------------------ tiles

	private static Tile.ColliderType ColliderOf(string name)
	{
		switch (name)
		{
			case "Grid": return Tile.ColliderType.Grid;
			case "Sprite": return Tile.ColliderType.Sprite;
			default: return Tile.ColliderType.None;
		}
	}

	private static Sprite[] Resolve(string[] names, Dictionary<string, Sprite> sprites, string owner)
	{
		Sprite[] result = new Sprite[names.Length];
		for (int i = 0; i < names.Length; i++)
		{
			if (!sprites.TryGetValue(names[i], out result[i]))
			{
				Debug.LogError($"[TerrainTilesSetup] {owner}: 스프라이트 '{names[i]}'를 찾지 못했습니다.");
				return null;
			}
		}

		return result;
	}

	private static string AssetPathFor(TileSpec tile)
	{
		string dir = $"{TileRoot}/{tile.folder}";
		Directory.CreateDirectory(dir);
		return $"{dir}/{tile.name}.asset";
	}

	private static T LoadOrCreate<T>(string path) where T : ScriptableObject
	{
		T asset = AssetDatabase.LoadAssetAtPath<T>(path);
		if (asset == null)
		{
			asset = ScriptableObject.CreateInstance<T>();
			AssetDatabase.CreateAsset(asset, path);
		}

		return asset;
	}

	private static TileBase BuildRuleTile(TileSpec spec, Dictionary<string, Sprite> sprites)
	{
		string path = AssetPathFor(spec);
		RuleTile tile = LoadOrCreate<RuleTile>(path);
		Sprite defaultSprite;
		if (!sprites.TryGetValue(spec.defaultSprite, out defaultSprite))
		{
			Debug.LogError($"[TerrainTilesSetup] {spec.name}: 기본 스프라이트 '{spec.defaultSprite}'를 찾지 못했습니다.");
			return null;
		}

		Tile.ColliderType collider = ColliderOf(spec.collider);
		tile.m_DefaultSprite = defaultSprite;
		tile.m_DefaultColliderType = collider;
		tile.m_TilingRules = new List<RuleTile.TilingRule>();
		for (int i = 0; i < spec.rules.Length; i++)
		{
			RuleSpec rule = spec.rules[i];
			Sprite[] ruleSprites = Resolve(rule.sprites, sprites, spec.name);
			if (ruleSprites == null)
			{
				return null;
			}

			RuleTile.TilingRule tiling = new RuleTile.TilingRule
			{
				m_Id = i,
				m_Sprites = ruleSprites,
				m_ColliderType = collider,
				m_RuleTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
				m_RandomTransform = RuleTile.TilingRuleOutput.Transform.Fixed,
				m_MinAnimationSpeed = rule.speed > 0f ? rule.speed : 1f,
				m_MaxAnimationSpeed = rule.speed > 0f ? rule.speed : 1f,
				m_PerlinScale = 0.5f,
				m_Neighbors = new List<int>(rule.neighbors),
			};
			switch (rule.output)
			{
				case "Animation": tiling.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Animation; break;
				case "Random": tiling.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random; break;
				default: tiling.m_Output = RuleTile.TilingRuleOutput.OutputSprite.Single; break;
			}

			tile.m_TilingRules.Add(tiling);
		}

		EditorUtility.SetDirty(tile);
		return tile;
	}

	private static TileBase BuildAnimatedTile(TileSpec spec, Dictionary<string, Sprite> sprites)
	{
		string path = AssetPathFor(spec);
		AnimatedTile tile = LoadOrCreate<AnimatedTile>(path);
		Sprite[] frames = Resolve(spec.sprites, sprites, spec.name);
		if (frames == null)
		{
			return null;
		}

		tile.m_AnimatedSprites = frames;
		tile.m_MinSpeed = spec.speed;
		tile.m_MaxSpeed = spec.speed;
		tile.m_AnimationStartTime = 0f;
		tile.m_TileColliderType = ColliderOf(spec.collider);
		EditorUtility.SetDirty(tile);
		return tile;
	}

	// ------------------------------------------------------------ palette

	private static void AddToPalette(Dictionary<string, TileBase> tiles)
	{
		GameObject root = PrefabUtility.LoadPrefabContents(PalettePath);
		try
		{
			Tilemap tilemap = root.GetComponentInChildren<Tilemap>();
			if (tilemap == null)
			{
				Debug.LogError($"[TerrainTilesSetup] 팔레트에서 Tilemap을 찾지 못했습니다: {PalettePath}");
				return;
			}

			for (int row = 0; row < PaletteRows.Length; row++)
			{
				for (int col = 0; col < PaletteRows[row].Length; col++)
				{
					string name = PaletteRows[row][col];
					if (!tiles.TryGetValue(name, out TileBase tile))
					{
						continue;
					}

					Vector3Int cell = new Vector3Int(PaletteFirstX + col * PaletteColumnStep, PaletteFirstY - row * PaletteRowStep, 0);
					tilemap.SetTile(cell, tile);
				}
			}

			tilemap.CompressBounds();
			PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}
}
