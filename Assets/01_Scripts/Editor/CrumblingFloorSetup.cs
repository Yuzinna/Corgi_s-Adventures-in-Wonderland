using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 균열 바닥(CrumblingFloor) 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Crumbling Floor.
/// 그림은 Tools/sprite_gen/make_crumbling_floor.py가 만든 Assets/02_Resources/Sprites/Props/CrumblingFloor/ 의 PNG를 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Puzzle/CrumblingFloor/CrumblingFloor.prefab 에 만든다.
///
/// 구성: 루트(Ground 레이어, BoxCollider2D, CrumblingFloor, CinemachineImpulseSource) + 자식 Visual(Tiled 그림) + 자식 Dust(먼지 파티클 프리팹).
/// 효과음(균열 시작, 붕괴)은 임시로 Retro 팩의 클립을 연결한다. 인스펙터에서 바꿀 수 있다.
/// 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class CrumblingFloorSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/CrumblingFloor";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Puzzle/CrumblingFloor";
	private const string PrefabPath = PrefabFolder + "/CrumblingFloor.prefab";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string DustPrefabPath = "Assets/06_Particles/LandGroundParticle.prefab";
	private const string CrackSfxPath = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/LoftSand.wav";
	private const string CollapseSfxPath = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/LoftImpact.wav";
	private const float PixelsPerUnit = 16f;

	private static readonly string[] FloorFrames = { "crumble_floor_0", "crumble_floor_1", "crumble_floor_2" };
	private static readonly string[] Chunks = { "crumble_chunk_a", "crumble_chunk_b", "crumble_chunk_c" };

	[MenuItem("Corgi/Setup Crumbling Floor")]
	public static void Setup()
	{
		foreach (string name in FloorFrames)
		{
			ConfigureImporter($"{SpriteFolder}/{name}.png");
		}

		foreach (string name in Chunks)
		{
			ConfigureImporter($"{SpriteFolder}/{name}.png");
		}

		Sprite[] frames = LoadSprites(FloorFrames);
		Sprite[] chunks = LoadSprites(Chunks);
		if (frames == null || chunks == null)
		{
			Debug.LogError($"[CrumblingFloorSetup] 그림을 찾지 못했습니다: {SpriteFolder} (python -B Tools/sprite_gen/make_crumbling_floor.py {SpriteFolder} 로 생성)");
			return;
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		GameObject dustPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DustPrefabPath);
		AudioClip crackSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(CrackSfxPath);
		AudioClip collapseSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(CollapseSfxPath);
		if (dustPrefab == null)
		{
			Debug.LogWarning($"[CrumblingFloorSetup] 먼지 파티클 프리팹이 없어 먼지 없이 만듭니다: {DustPrefabPath}");
		}

		GameObject root = new GameObject("CrumblingFloor");
		try
		{
			int ground = LayerMask.NameToLayer("Ground");
			if (ground >= 0)
			{
				root.layer = ground;
			}
			else
			{
				Debug.LogWarning("[CrumblingFloorSetup] 'Ground' 레이어가 없어 레이어를 지정하지 못했습니다. 코기가 밟지 못할 수 있습니다.");
			}

			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.size = new Vector2(2.98f, 1f);

			GameObject visualObject = new GameObject("Visual");
			visualObject.transform.SetParent(root.transform, false);
			visualObject.layer = root.layer;
			SpriteRenderer visual = visualObject.AddComponent<SpriteRenderer>();
			visual.sprite = frames[0];
			visual.drawMode = SpriteDrawMode.Tiled;
			visual.tileMode = SpriteTileMode.Continuous;
			visual.size = new Vector2(3f, 1f);
			if (lit != null)
			{
				visual.sharedMaterial = lit;
			}

			ParticleSystem dust = null;
			if (dustPrefab != null)
			{
				GameObject dustObject = (GameObject)PrefabUtility.InstantiatePrefab(dustPrefab, root.transform);
				dustObject.name = "Dust";
				dustObject.transform.localPosition = new Vector3(0f, 0.5f, 0f);
				dust = dustObject.GetComponent<ParticleSystem>();
				if (dust == null)
				{
					dust = dustObject.GetComponentInChildren<ParticleSystem>();
				}
			}

			CinemachineImpulseSource impulse = root.AddComponent<CinemachineImpulseSource>();

			CrumblingFloor floor = root.AddComponent<CrumblingFloor>();
			SerializedObject so = new SerializedObject(floor);
			so.FindProperty("width").intValue = 3;
			so.FindProperty("visual").objectReferenceValue = visual;
			SetSprites(so.FindProperty("crackFrames"), frames);
			SetSprites(so.FindProperty("chunkSprites"), chunks);
			so.FindProperty("crackSfx").objectReferenceValue = crackSfx;
			so.FindProperty("collapseSfx").objectReferenceValue = collapseSfx;
			so.FindProperty("dust").objectReferenceValue = dust;
			so.FindProperty("impulse").objectReferenceValue = impulse;
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[CrumblingFloorSetup] 만들었습니다: {PrefabPath}. 씬에 놓고 Width(칸 수)를 정하세요. 루트가 그림의 중심이라 홀수 폭은 칸 중심(x.5)에 놓으면 격자에 맞습니다."
			+ (crackSfx == null || collapseSfx == null ? " (효과음 클립을 찾지 못해 비워 뒀습니다.)" : string.Empty));
	}

	private static void SetSprites(SerializedProperty array, Sprite[] sprites)
	{
		array.arraySize = sprites.Length;
		for (int i = 0; i < sprites.Length; i++)
		{
			array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
		}
	}

	private static Sprite[] LoadSprites(string[] names)
	{
		Sprite[] sprites = new Sprite[names.Length];
		for (int i = 0; i < names.Length; i++)
		{
			sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{names[i]}.png");
			if (sprites[i] == null)
			{
				return null;
			}
		}

		return sprites;
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU. Tiled로 늘리려면 메시 타입이 FullRect여야 한다.</summary>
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
			|| settings.spriteMeshType != SpriteMeshType.FullRect;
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
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
	}
}
