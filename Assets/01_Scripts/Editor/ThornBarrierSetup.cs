using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 초원용 가시덩굴 벽(ThornBarrier)과 나무 레버(WoodLever) 프리팹을 만드는 설정 도구.
/// 전기벽(금속 기둥과 번개)과 금속 레버는 초원 분위기와 맞지 않아서, 같은 오브젝트를 나무 말뚝 사이의 가시덩굴과 꽃 달린 나무 레버로 그린다.
///
/// - 프리팹은 ElectricBarrier / PowerSwitch의 변형(Prefab Variant)이다. 코드와 동작(닿으면 사망, 상자가 막으면 그 뒤가 안전, 전원으로 켜고 끔,
///   Length, Targets)은 전혀 같고 스프라이트, 불꽃 입자 색, 조명 색만 바꾼다. 그래서 원본(ElectricBarrier)을 고치면 이쪽도 따라온다.
/// - 그림은 Tools/sprite_gen/make_thorn_barrier.py가 만든 Assets/02_Resources/Sprites/Props/ThornBarrier/*.png.
/// - 메뉴 Corgi/Setup Thorn Barrier: 임포트 설정과 프리팹 두 개(Assets/04_Prefabs/Prefabs/Hazards/ThornBarrier/)를 만든다. 다시 실행하면 새로 만든다.
/// - 메뉴 Corgi/Apply Thorn Barrier To Meadow Rooms: 초원 방(Meadow_Start 2, Meadow_C01)에 놓인 ElectricBarrier와 PowerSwitch 인스턴스를
///   새 프리팹으로 바꾼다. 인스턴스에 한 수정(Length, Targets, 위치)과 다른 오브젝트에서 이 오브젝트로의 연결은 유지된다.
/// </summary>
public static class ThornBarrierSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/ThornBarrier";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Hazards/ThornBarrier";
	private const string BarrierBasePath = "Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/ElectricBarrier.prefab";
	private const string RetroSoundFolder = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/";
	private const string SwitchBasePath = "Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/PowerSwitch.prefab";
	private const string BarrierPath = PrefabFolder + "/ThornBarrier.prefab";
	private const string LeverPath = PrefabFolder + "/WoodLever.prefab";
	private const float PixelsPerUnit = 16f;

	private static readonly string[] MeadowScenes =
	{
		"Assets/00_Scenes/World/01_Meadow/Meadow_Start 2.unity",
		"Assets/00_Scenes/World/01_Meadow/Meadow_C01.unity",
	};

	[MenuItem("Corgi/Setup Thorn Barrier")]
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
			Debug.LogError($"[ThornBarrierSetup] 스프라이트를 찾지 못했습니다: {SpriteFolder} (python -B Tools/sprite_gen/make_thorn_barrier.py {SpriteFolder} 로 생성)");
			return;
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();
		BuildBarrier(beamFrames, postOn, postOff, flareFrames);
		BuildLever(switchOn, switchOff);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[ThornBarrierSetup] 만들었습니다: {BarrierPath}, {LeverPath}");
	}

	private static void BuildBarrier(Sprite[] beamFrames, Sprite[] postOn, Sprite postOff, Sprite[] flareFrames)
	{
		GameObject baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BarrierBasePath);
		if (baseAsset == null)
		{
			Debug.LogError($"[ThornBarrierSetup] 원본 프리팹이 없습니다: {BarrierBasePath} (메뉴 Corgi/Setup Electric Barrier로 먼저 만드세요)");
			return;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(baseAsset);
		try
		{
			instance.name = "ThornBarrier";
			ElectricBarrier barrier = instance.GetComponent<ElectricBarrier>();
			SerializedObject so = new SerializedObject(barrier);
			AssignSprites(so.FindProperty("beamFrames"), beamFrames);
			AssignSprites(so.FindProperty("postOnFrames"), postOn);
			AssignSprites(so.FindProperty("flareFrames"), flareFrames);
			so.FindProperty("postOff").objectReferenceValue = postOff;
			// 덩굴은 지직거리지 않는다: 상자에 막히면 바람 같은 살랑임, 닿으면 풀 베는 소리(전기벽의 지지직과 구별, progress.md 3-97장).
			so.FindProperty("blockedLoopSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(RetroSoundFolder + "WindLoop.wav");
			so.FindProperty("zapSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(RetroSoundFolder + "GrassCut.wav");
			so.FindProperty("beamFrameInterval").vector2Value = new Vector2(0.18f, 0.32f);     // 번개처럼 번쩍이지 않고 살랑거린다
			so.FindProperty("postPulseInterval").floatValue = 0.6f;
			so.ApplyModifiedPropertiesWithoutUndo();

			SetSprite(so.FindProperty("startPost"), postOn[0]);
			SetSprite(so.FindProperty("endPost"), postOn[0]);
			SetSprite(so.FindProperty("beam"), beamFrames[0]);
			SetSprite(so.FindProperty("flare"), flareFrames[0]);

			TintSparks(so.FindProperty("sparks").objectReferenceValue as ParticleSystem);
			Light2D glow = so.FindProperty("glow").objectReferenceValue as Light2D;
			if (glow != null)
			{
				glow.color = new Color(0.55f, 0.9f, 0.35f);
				glow.intensity = 0.3f;
				glow.pointLightOuterRadius = 2f;
			}

			PrefabUtility.SaveAsPrefabAsset(instance, BarrierPath);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}
	}

	private static void BuildLever(Sprite on, Sprite off)
	{
		GameObject baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwitchBasePath);
		if (baseAsset == null)
		{
			Debug.LogError($"[ThornBarrierSetup] 원본 프리팹이 없습니다: {SwitchBasePath} (메뉴 Corgi/Setup Electric Barrier로 먼저 만드세요)");
			return;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(baseAsset);
		try
		{
			instance.name = "WoodLever";
			PowerSwitch lever = instance.GetComponent<PowerSwitch>();
			SerializedObject so = new SerializedObject(lever);
			so.FindProperty("spriteOn").objectReferenceValue = on;
			so.FindProperty("spriteOff").objectReferenceValue = off;
			so.ApplyModifiedPropertiesWithoutUndo();
			SetSprite(so.FindProperty("spriteRenderer"), on);
			PrefabUtility.SaveAsPrefabAsset(instance, LeverPath);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}
	}

	/// <summary>번개 불꽃(청록, 흰색, 주황)을 잎사귀와 가시 조각(초록, 연두, 연노랑)으로 바꾼다. 천천히 떨어지게 한다.</summary>
	private static void TintSparks(ParticleSystem sparks)
	{
		if (sparks == null)
		{
			return;
		}

		ParticleSystem.MainModule main = sparks.main;
		Gradient colors = new Gradient();
		colors.SetKeys(
			new[]
			{
				new GradientColorKey(new Color(0.12f, 0.74f, 0.45f), 0f),
				new GradientColorKey(new Color(0.36f, 0.89f, 0.6f), 0.5f),
				new GradientColorKey(new Color(0.96f, 0.9f, 0.63f), 1f),
			},
			new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
		ParticleSystem.MinMaxGradient startColor = new ParticleSystem.MinMaxGradient(colors);
		startColor.mode = ParticleSystemGradientMode.RandomColor;
		main.startColor = startColor;
		main.gravityModifier = 0.7f;
		main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
		main.startSize = new ParticleSystem.MinMaxCurve(2f / PixelsPerUnit, 3f / PixelsPerUnit);
	}

	// ------------------------------------------------------------ apply to the meadow rooms

	[MenuItem("Corgi/Apply Thorn Barrier To Meadow Rooms")]
	public static void ApplyToMeadowRooms()
	{
		if (EditorApplication.isPlaying)
		{
			Debug.LogWarning("[ThornBarrierSetup] 플레이 중에는 실행하지 않습니다.");
			return;
		}

		GameObject baseBarrier = AssetDatabase.LoadAssetAtPath<GameObject>(BarrierBasePath);
		GameObject baseSwitch = AssetDatabase.LoadAssetAtPath<GameObject>(SwitchBasePath);
		GameObject thorn = AssetDatabase.LoadAssetAtPath<GameObject>(BarrierPath);
		GameObject lever = AssetDatabase.LoadAssetAtPath<GameObject>(LeverPath);
		if (baseBarrier == null || baseSwitch == null || thorn == null || lever == null)
		{
			Debug.LogError("[ThornBarrierSetup] 프리팹이 없습니다. 메뉴 Corgi/Setup Thorn Barrier를 먼저 실행하세요.");
			return;
		}

		int barriers = 0;
		int switches = 0;
		foreach (string scenePath in MeadowScenes)
		{
			if (!File.Exists(scenePath))
			{
				Debug.LogWarning($"[ThornBarrierSetup] 씬이 없습니다: {scenePath}");
				continue;
			}

			Scene scene = SceneManager.GetSceneByPath(scenePath);
			bool wasLoaded = scene.IsValid() && scene.isLoaded;
			if (!wasLoaded)
			{
				scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
			}

			int changed = 0;
			foreach (GameObject go in CollectInstanceRoots(scene))
			{
				GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
				GameObject replacement = source == baseBarrier ? thorn : (source == baseSwitch ? lever : null);
				if (replacement == null)
				{
					continue;
				}

				PrefabUtility.ReplacePrefabAssetOfPrefabInstance(go, replacement,
					new PrefabReplacingSettings { logInfo = false, objectMatchMode = ObjectMatchMode.ByHierarchy },
					InteractionMode.AutomatedAction);
				changed++;
				if (replacement == thorn) barriers++; else switches++;
			}

			if (changed > 0)
			{
				EditorSceneManager.SaveScene(scene);
			}

			if (!wasLoaded)
			{
				EditorSceneManager.CloseScene(scene, true);
			}
		}

		AssetDatabase.SaveAssets();
		Debug.Log($"[ThornBarrierSetup] 초원 방에서 전기벽 {barriers}개, 스위치 {switches}개를 가시덩굴 벽과 나무 레버로 바꿨습니다.");
	}

	private static List<GameObject> CollectInstanceRoots(Scene scene)
	{
		List<GameObject> result = new List<GameObject>();
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
			{
				if (PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject))
				{
					result.Add(t.gameObject);
				}
			}
		}

		return result;
	}

	// ------------------------------------------------------------ helpers

	private static void SetSprite(SerializedProperty rendererProperty, Sprite sprite)
	{
		SpriteRenderer renderer = rendererProperty.objectReferenceValue as SpriteRenderer;
		if (renderer != null)
		{
			renderer.sprite = sprite;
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

	private static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{name}.png");
	}

	private static Sprite[] LoadSprites(string prefix)
	{
		List<Sprite> list = new List<Sprite>();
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
