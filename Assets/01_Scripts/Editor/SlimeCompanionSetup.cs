using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// PlayerOrigin 프리팹 아래에 어깨 위 슬라임 동료(SlimeCompanion)를 만들어 붙이는 설정 도구.
/// 메뉴: Corgi/Setup Slime Companion. 이미 붙어 있으면 스프라이트와 연결만 갱신한다(여러 번 실행해도 안전).
/// 슬라임 동료는 FlagIds.CompanionSlimeJoined 플래그가 켜지기 전에는 보이지 않으므로, 설정만으로 기존 맵 동작은 바뀌지 않는다.
/// 스프라이트는 Tools/sprite_gen/make_slime_companion.py가 만든 Assets/02_Resources/Sprites/Companion/Slime/*.png를 쓴다.
/// </summary>
public static class SlimeCompanionSetup
{
	private const string PlayerPrefabPath = "Assets/04_Prefabs/Prefabs/Characters/Player/PlayerOrigin.prefab";
	private const string SlimeSpriteFolder = "Assets/02_Resources/Sprites/Companion/Slime";
	private const string SpriteLitDefaultPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string ChildName = "SlimeCompanion";
	private const float PixelsPerUnit = 16f;

	[MenuItem("Corgi/Setup Slime Companion")]
	public static void Setup()
	{
		Sprite[] idleFrames = LoadFrames("slime_idle_");
		Sprite[] flyFrames = LoadFrames("slime_fly_");
		if (idleFrames.Length == 0)
		{
			Debug.LogError($"[SlimeCompanionSetup] 슬라임 스프라이트를 찾지 못했습니다: {SlimeSpriteFolder}/slime_idle_*.png");
			return;
		}

		GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
		try
		{
			PlayerLogic playerLogic = root.GetComponent<PlayerLogic>();
			SpriteRenderer playerRenderer = root.GetComponent<SpriteRenderer>();
			if (playerLogic == null || playerRenderer == null)
			{
				Debug.LogError("[SlimeCompanionSetup] PlayerOrigin에 PlayerLogic 또는 SpriteRenderer가 없어 중단합니다.");
				return;
			}

			Transform existing = root.transform.Find(ChildName);
			bool created = existing == null;
			GameObject child = created ? new GameObject(ChildName) : existing.gameObject;
			if (created)
			{
				child.transform.SetParent(root.transform, false);
			}

			// 슬라임 아트가 이미 코기 대비 작게 그려져 있으므로 스케일은 1이다.
			child.transform.localScale = Vector3.one;

			SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
			if (renderer == null)
			{
				renderer = child.AddComponent<SpriteRenderer>();
			}

			renderer.sprite = idleFrames[0];
			renderer.sortingLayerID = playerRenderer.sortingLayerID;
			renderer.sortingOrder = playerRenderer.sortingOrder + 1;

			// 코기는 자체 머티리얼(회색화 값)을 쓰므로 슬라임은 기본 스프라이트 머티리얼을 쓴다.
			Material litDefault = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitDefaultPath);
			if (litDefault != null)
			{
				renderer.sharedMaterial = litDefault;
			}

			PlayerCompanionSlime companion = child.GetComponent<PlayerCompanionSlime>();
			if (companion == null)
			{
				companion = child.AddComponent<PlayerCompanionSlime>();
			}

			SerializedObject serialized = new SerializedObject(companion);
			serialized.FindProperty("player").objectReferenceValue = playerLogic;
			serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
			AssignSprites(serialized.FindProperty("idleFrames"), idleFrames);
			AssignSprites(serialized.FindProperty("flyFrames"), flyFrames);
			serialized.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
			Debug.Log($"[SlimeCompanionSetup] {PlayerPrefabPath}의 {ChildName}을 {(created ? "추가" : "갱신")}했습니다(idle {idleFrames.Length}개, fly {flyFrames.Length}개). 어깨 위치는 PlayerCompanionSlime의 Shoulder Offset으로 조정하세요.");
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	private static void AssignSprites(SerializedProperty array, Sprite[] sprites)
	{
		array.arraySize = sprites.Length;
		for (int i = 0; i < sprites.Length; i++)
		{
			array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
		}
	}

	/// <summary>폴더에서 이름이 prefix로 시작하는 PNG를 임포트 설정을 맞춘 뒤 번호 순서로 가져온다.</summary>
	private static Sprite[] LoadFrames(string prefix)
	{
		List<Sprite> sprites = new List<Sprite>();
		foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SlimeSpriteFolder }))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			if (!System.IO.Path.GetFileNameWithoutExtension(path).StartsWith(prefix))
			{
				continue;
			}

			ConfigureImporter(path);
			Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
			if (sprite != null)
			{
				sprites.Add(sprite);
			}
		}

		sprites.Sort((a, b) => ExtractTrailingNumber(a.name).CompareTo(ExtractTrailingNumber(b.name)));
		return sprites.ToArray();
	}

	/// <summary>도트가 번지지 않도록 코기 스프라이트와 같은 방식(Point, 무압축, 16 PPU)으로 임포트한다.</summary>
	private static void ConfigureImporter(string path)
	{
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			return;
		}

		bool changed = false;
		changed |= Set(importer.textureType != TextureImporterType.Sprite, () => importer.textureType = TextureImporterType.Sprite);
		changed |= Set(importer.spriteImportMode != SpriteImportMode.Single, () => importer.spriteImportMode = SpriteImportMode.Single);
		changed |= Set(!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit), () => importer.spritePixelsPerUnit = PixelsPerUnit);
		changed |= Set(importer.filterMode != FilterMode.Point, () => importer.filterMode = FilterMode.Point);
		changed |= Set(importer.textureCompression != TextureImporterCompression.Uncompressed, () => importer.textureCompression = TextureImporterCompression.Uncompressed);
		changed |= Set(importer.mipmapEnabled, () => importer.mipmapEnabled = false);
		changed |= Set(!importer.alphaIsTransparency, () => importer.alphaIsTransparency = true);

		if (changed)
		{
			importer.SaveAndReimport();
		}
	}

	private static bool Set(bool needsChange, System.Action apply)
	{
		if (needsChange)
		{
			apply();
		}

		return needsChange;
	}

	private static int ExtractTrailingNumber(string name)
	{
		int end = name.Length;
		int start = end;
		while (start > 0 && char.IsDigit(name[start - 1]))
		{
			start--;
		}

		return start < end && int.TryParse(name.Substring(start), out int value) ? value : 0;
	}
}
