using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 쇠창살 문(IronGate)과 그 레버 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Iron Gate.
/// 그림은 Tools/sprite_gen/make_iron_gate.py가 만든 Assets/02_Resources/Sprites/Props/IronGate/ 의 PNG를 쓰고,
/// 레버는 엘리베이터 레버 그림(Sprites/Props/Elevator/elevator_lever_*.png, make_elevator.py)을 같이 쓴다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Puzzle/IronGate/ 에 만든다.
///
/// - IronGate.prefab: 루트(IronGate, 카메라 흔들림) + Bars(Ground 레이어, 3/4칸 폭 BoxCollider2D)
///   + Bars/Body(Tiled 창살) + Bars/Tips(창끝) + Housing(천장 덮개) + Dust(쾅 닫힐 때 먼지).
/// - IronGateLever.prefab: 전원 스위치(PowerSwitch.prefab)의 변형. 당길 때마다 열고 닫는다(One Way 꺼짐). 그림과 콜라이더(1 x 2칸)만 다르다.
/// - 효과음은 임시로 Retro 팩의 클립을 연결한다(인스펙터에서 바꿀 수 있다).
/// 다시 실행하면 프리팹을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class IronGateSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/IronGate";
	private const string LeverSpriteFolder = "Assets/02_Resources/Sprites/Props/Elevator";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Puzzle/IronGate";
	private const string GatePath = PrefabFolder + "/IronGate.prefab";
	private const string LeverPath = PrefabFolder + "/IronGateLever.prefab";
	private const string SwitchBasePath = "Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/PowerSwitch.prefab";
	private const string DustPrefabPath = "Assets/06_Particles/LandGroundParticle.prefab";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string SoundFolder = "Assets/ThirdParty/Corgi/Retro/Retro/Sounds/";
	private const float PixelsPerUnit = 16f;

	private const float DefaultHeight = 3f;

	/// <summary>창살 콜라이더 폭(칸). 그림의 바깥 두 창살 사이(12px)와 같다.</summary>
	private const float BarsWidth = 0.75f;

	private static readonly string[] SpriteNames = { "iron_gate_bars", "iron_gate_tips", "iron_gate_housing" };

	[MenuItem("Corgi/Setup Iron Gate")]
	public static void Setup()
	{
		foreach (string name in SpriteNames)
		{
			ConfigureImporter($"{SpriteFolder}/{name}.png");
		}

		foreach (string name in SpriteNames)
		{
			if (LoadSprite(SpriteFolder, name) == null)
			{
				Debug.LogError($"[IronGateSetup] 그림을 찾지 못했습니다: {SpriteFolder}/{name}.png (python -B Tools/sprite_gen/make_iron_gate.py {SpriteFolder} 로 생성)");
				return;
			}
		}

		if (LoadSprite(LeverSpriteFolder, "elevator_lever_off") == null || LoadSprite(LeverSpriteFolder, "elevator_lever_on") == null)
		{
			Debug.LogError($"[IronGateSetup] 레버 그림을 찾지 못했습니다: {LeverSpriteFolder}/elevator_lever_off.png (메뉴 Corgi/Setup Elevator를 먼저 실행)");
			return;
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		BuildGate(lit);
		BuildLever();

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[IronGateSetup] 만들었습니다: {GatePath}, {LeverPath}. 문 루트를 통로 칸 가운데(x.5), 바닥 윗면에 놓고 Height를 천장까지의 높이로 맞춘 뒤, 레버의 Targets에 문을 끌어다 놓으세요.");
	}

	private static void BuildGate(Material lit)
	{
		GameObject root = new GameObject("IronGate");
		try
		{
			Sprite barsSprite = LoadSprite(SpriteFolder, "iron_gate_bars");
			Sprite tipsSprite = LoadSprite(SpriteFolder, "iron_gate_tips");
			Sprite housingSprite = LoadSprite(SpriteFolder, "iron_gate_housing");
			float tipsHeight = tipsSprite.bounds.size.y;

			// ---- bars (collider + body + tips)
			GameObject barsObject = new GameObject("Bars");
			barsObject.transform.SetParent(root.transform, false);
			int ground = LayerMask.NameToLayer("Ground");
			if (ground >= 0)
			{
				barsObject.layer = ground;
			}
			else
			{
				Debug.LogWarning("[IronGateSetup] 'Ground' 레이어가 없어 창살 레이어를 지정하지 못했습니다. 레이저와 코기를 막지 못할 수 있습니다.");
			}

			BoxCollider2D collider = barsObject.AddComponent<BoxCollider2D>();
			collider.size = new Vector2(BarsWidth, DefaultHeight);
			collider.offset = new Vector2(0f, DefaultHeight * 0.5f);

			SpriteRenderer body = AddSprite(barsObject.transform, "Body", barsSprite, lit, 2, new Vector3(0f, tipsHeight, 0f));
			body.drawMode = SpriteDrawMode.Tiled;
			body.tileMode = SpriteTileMode.Continuous;
			body.size = new Vector2(1f, DefaultHeight - tipsHeight);
			body.gameObject.layer = barsObject.layer;

			SpriteRenderer tips = AddSprite(barsObject.transform, "Tips", tipsSprite, lit, 2, Vector3.zero);
			tips.gameObject.layer = barsObject.layer;

			// ---- housing under the ceiling (no collider)
			SpriteRenderer housing = AddSprite(root.transform, "Housing", housingSprite, lit, 4, new Vector3(0f, DefaultHeight, 0f));

			// ---- dust and camera shake when it slams shut
			ParticleSystem dust = null;
			GameObject dustPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DustPrefabPath);
			if (dustPrefab != null)
			{
				GameObject dustObject = (GameObject)PrefabUtility.InstantiatePrefab(dustPrefab, root.transform);
				dustObject.name = "Dust";
				dustObject.transform.localPosition = new Vector3(0f, 0.05f, 0f);
				dust = dustObject.GetComponent<ParticleSystem>();
				if (dust == null)
				{
					dust = dustObject.GetComponentInChildren<ParticleSystem>();
				}

				if (dust != null)
				{
					ParticleSystem.MainModule main = dust.main;
					main.playOnAwake = false;
				}
			}
			else
			{
				Debug.LogWarning($"[IronGateSetup] 먼지 프리팹이 없어 비워 둡니다: {DustPrefabPath}");
			}

			CinemachineImpulseSource impulse = root.AddComponent<CinemachineImpulseSource>();

			IronGate gate = root.AddComponent<IronGate>();
			SerializedObject so = new SerializedObject(gate);
			so.FindProperty("height").floatValue = DefaultHeight;
			so.FindProperty("barsCollider").objectReferenceValue = collider;
			so.FindProperty("barsBody").objectReferenceValue = body;
			so.FindProperty("barsTips").objectReferenceValue = tips;
			so.FindProperty("housing").objectReferenceValue = housing;
			so.FindProperty("openSfx").objectReferenceValue = LoadSound("Scrape-wav");
			so.FindProperty("openedSfx").objectReferenceValue = LoadSound("LoftThump");
			so.FindProperty("slamSfx").objectReferenceValue = LoadSound("LoftImpact");
			so.FindProperty("dust").objectReferenceValue = dust;
			so.FindProperty("impulse").objectReferenceValue = impulse;
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, GatePath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static void BuildLever()
	{
		GameObject baseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwitchBasePath);
		if (baseAsset == null)
		{
			Debug.LogError($"[IronGateSetup] 원본 프리팹이 없습니다: {SwitchBasePath} (메뉴 Corgi/Setup Electric Barrier로 먼저 만드세요)");
			return;
		}

		GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(baseAsset);
		try
		{
			instance.name = "IronGateLever";
			Sprite on = LoadSprite(LeverSpriteFolder, "elevator_lever_on");
			Sprite off = LoadSprite(LeverSpriteFolder, "elevator_lever_off");

			BoxCollider2D col = instance.GetComponent<BoxCollider2D>();
			if (col != null)
			{
				col.size = new Vector2(1f, 2f);
				col.offset = Vector2.zero;
			}

			PowerSwitch lever = instance.GetComponent<PowerSwitch>();
			SerializedObject so = new SerializedObject(lever);
			so.FindProperty("spriteOn").objectReferenceValue = on;
			so.FindProperty("spriteOff").objectReferenceValue = off;
			so.FindProperty("startOn").boolValue = false;
			so.FindProperty("oneWay").boolValue = false;
			so.FindProperty("toggleSfx").objectReferenceValue = LoadSound("LoftMechanism");
			so.ApplyModifiedPropertiesWithoutUndo();

			SpriteRenderer renderer = so.FindProperty("spriteRenderer").objectReferenceValue as SpriteRenderer;
			if (renderer != null)
			{
				renderer.sprite = off;
			}

			PrefabUtility.SaveAsPrefabAsset(instance, LeverPath);
		}
		finally
		{
			Object.DestroyImmediate(instance);
		}
	}

	// ------------------------------------------------------------ helpers

	private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, int order, Vector3 localPosition)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		go.transform.localPosition = localPosition;
		SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sortingOrder = order;
		if (material != null)
		{
			renderer.sharedMaterial = material;
		}

		return renderer;
	}

	private static Sprite LoadSprite(string folder, string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{name}.png");
	}

	private static AudioClip LoadSound(string name)
	{
		AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundFolder}{name}.wav");
		if (clip == null)
		{
			Debug.LogWarning($"[IronGateSetup] 효과음을 찾지 못해 비워 둡니다: {SoundFolder}{name}.wav");
		}

		return clip;
	}

	/// <summary>도트가 번지지 않도록 Point, 무압축, 16 PPU, 피벗은 아래 가운데. Tiled로 늘리려면 메시 타입이 FullRect여야 한다.</summary>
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
			|| settings.spriteMeshType != SpriteMeshType.FullRect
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
		settings.spriteMeshType = SpriteMeshType.FullRect;
		settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
	}
}
