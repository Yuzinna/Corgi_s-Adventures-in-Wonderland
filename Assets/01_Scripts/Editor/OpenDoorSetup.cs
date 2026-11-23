using UnityEditor;
using UnityEngine;

/// <summary>
/// 열린 문(OpenDoor) 프리팹을 만드는 설정 도구. 메뉴: Corgi/Setup Open Door.
/// 방과 방을 잇는 문이다: 열린 문 그림(위/아래 2장) + RoomExit(문, E로 이동) + 도착 지점용 RoomEntrance 한 세트.
/// 그림은 Tools/sprite_gen/make_open_door.py가 만든 ClearDoor 폴더의 OpenDoor_Upper/Lower.png를 쓴다.
/// 빛(Glow)은 ClearDoor.prefab에서 읽어 그대로 복사하며 ClearDoor 쪽은 수정하지 않는다.
/// 같은 메뉴가 조건부 문 GatedDoor.prefab(닫힌 문 그림 + 열린 문 그림 + DoorGate, 조건이 맞으면 열린 모양)도 만든다.
/// 다시 실행하면 OpenDoor.prefab을 새로 만든다(프리팹에 손으로 한 수정은 사라진다). 씬에 놓은 인스턴스의 연결은 유지된다.
/// </summary>
public static class OpenDoorSetup
{
	private const string DoorFolder = "Assets/04_Prefabs/Prefabs/Doors/ClearDoor";
	private const string UpperPath = DoorFolder + "/OpenDoor_Upper.png";
	private const string LowerPath = DoorFolder + "/OpenDoor_Lower.png";
	private const string ClearDoorPrefabPath = DoorFolder + "/ClearDoor.prefab";
	private const string OpenDoorPrefabPath = DoorFolder + "/OpenDoor.prefab";
	private const string GatedDoorPrefabPath = DoorFolder + "/GatedDoor.prefab";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const float PixelsPerUnit = 16f;

	[MenuItem("Corgi/Setup Open Door")]
	public static void Setup()
	{
		ConfigureImporter(UpperPath);
		ConfigureImporter(LowerPath);

		Sprite upper = AssetDatabase.LoadAssetAtPath<Sprite>(UpperPath);
		Sprite lower = AssetDatabase.LoadAssetAtPath<Sprite>(LowerPath);
		if (upper == null || lower == null)
		{
			Debug.LogError($"[OpenDoorSetup] 열린 문 그림을 찾지 못했습니다: {UpperPath}, {LowerPath} (python Tools/sprite_gen/make_open_door.py {DoorFolder} 로 생성)");
			return;
		}

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);

		// ClearDoor의 열린 상태 빛(좌우)을 읽어 둔다. 원본은 수정하지 않는다.
		GlowInfo[] glows = ReadGlows();

		GameObject root = new GameObject("OpenDoor");
		try
		{
			int interactable = LayerMask.NameToLayer("Interactable");
			if (interactable >= 0)
			{
				root.layer = interactable;
			}
			else
			{
				Debug.LogWarning("[OpenDoorSetup] 'Interactable' 레이어가 없어 레이어를 지정하지 못했습니다. 문이 E로 상호작용되지 않습니다.");
			}

			// ClearDoor와 같은 크기와 위치의 트리거. 문 1칸 x 2칸.
			BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
			trigger.isTrigger = true;
			trigger.offset = new Vector2(0f, -0.5f);
			trigger.size = new Vector2(1f, 2f);

			RoomExit exit = root.AddComponent<RoomExit>();
			SerializedObject exitObject = new SerializedObject(exit);
			exitObject.FindProperty("type").enumValueIndex = (int)RoomExitType.Door;
			exitObject.FindProperty("fadeDuration").floatValue = 0.35f;
			exitObject.ApplyModifiedPropertiesWithoutUndo();

			AddSprite(root.transform, "Upper", upper, lit, new Vector3(0f, 0f, 0f));
			AddSprite(root.transform, "Lower", lower, lit, new Vector3(0f, -1f, 0f));

			foreach (GlowInfo glow in glows)
			{
				SpriteRenderer renderer = AddSprite(root.transform, glow.name, glow.sprite, glow.material != null ? glow.material : lit, glow.position);
				renderer.color = glow.color;
				renderer.flipX = glow.flipX;
				renderer.flipY = glow.flipY;
				renderer.sortingOrder = glow.sortingOrder;
				renderer.transform.localScale = glow.scale;
			}

			// 이 방으로 넘어왔을 때 플레이어가 나타날 자리(문 발밑). ID는 씬에서 from_{출발 씬 이름} 규칙으로 적는다.
			GameObject entrance = new GameObject("Entrance");
			entrance.transform.SetParent(root.transform, false);
			entrance.transform.localPosition = new Vector3(0f, -1.5f, 0f);
			entrance.AddComponent<RoomEntrance>();

			PrefabUtility.SaveAsPrefabAsset(root, OpenDoorPrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}

		BuildGatedDoor(upper, lower, lit, glows);

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"[OpenDoorSetup] 만들었습니다: {OpenDoorPrefabPath}, {GatedDoorPrefabPath} (빛 {glows.Length}개 복사). 씬에서 RoomExit의 Target Scene과 Entrance의 Entrance Id를 채우세요. GatedDoor는 Required Flag Id도 채웁니다.");
	}

	/// <summary>
	/// 조건부 문(GatedDoor). 조건(RoomExit의 Required Flag Id)이 안 맞으면 닫힌 문(ClearDoor의 그림), 맞으면 열린 문 그림이다.
	/// 닫힌 문의 그림은 ClearDoor.prefab에서 읽어 그대로 쓴다(원본은 수정하지 않는다).
	/// 쓰는 법: 씬에 놓고 RoomExit의 Target Scene, Required Flag Id(예: area_meadow_restored 또는 ability_gravity_flip)를 채운다.
	/// </summary>
	private static void BuildGatedDoor(Sprite openUpper, Sprite openLower, Material lit, GlowInfo[] glows)
	{
		GameObject source = PrefabUtility.LoadPrefabContents(ClearDoorPrefabPath);
		Sprite closedUpper = null;
		Sprite closedLower = null;
		try
		{
			Transform u = source.transform.Find("Upper");
			Transform l = source.transform.Find("Lower");
			closedUpper = u != null && u.GetComponent<SpriteRenderer>() != null ? u.GetComponent<SpriteRenderer>().sprite : null;
			closedLower = l != null && l.GetComponent<SpriteRenderer>() != null ? l.GetComponent<SpriteRenderer>().sprite : null;
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(source);
		}

		if (closedUpper == null || closedLower == null)
		{
			Debug.LogError("[OpenDoorSetup] ClearDoor.prefab에서 닫힌 문 그림(Upper/Lower)을 읽지 못해 GatedDoor를 만들지 못했습니다.");
			return;
		}

		GameObject root = new GameObject("GatedDoor");
		try
		{
			int interactable = LayerMask.NameToLayer("Interactable");
			if (interactable >= 0)
			{
				root.layer = interactable;
			}

			BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
			trigger.isTrigger = true;
			trigger.offset = new Vector2(0f, -0.5f);
			trigger.size = new Vector2(1f, 2f);

			RoomExit exit = root.AddComponent<RoomExit>();
			SerializedObject exitObject = new SerializedObject(exit);
			exitObject.FindProperty("type").enumValueIndex = (int)RoomExitType.Door;
			exitObject.FindProperty("fadeDuration").floatValue = 0.35f;
			exitObject.FindProperty("lockedMessage").stringValue = "아직 열리지 않는다";
			exitObject.ApplyModifiedPropertiesWithoutUndo();

			GameObject locked = new GameObject("Locked");
			locked.transform.SetParent(root.transform, false);
			AddSprite(locked.transform, "Upper", closedUpper, lit, new Vector3(0f, 0f, 0f));
			AddSprite(locked.transform, "Lower", closedLower, lit, new Vector3(0f, -1f, 0f));

			GameObject open = new GameObject("Open");
			open.transform.SetParent(root.transform, false);
			AddSprite(open.transform, "Upper", openUpper, lit, new Vector3(0f, 0f, 0f));
			AddSprite(open.transform, "Lower", openLower, lit, new Vector3(0f, -1f, 0f));
			foreach (GlowInfo glow in glows)
			{
				SpriteRenderer renderer = AddSprite(open.transform, glow.name, glow.sprite, glow.material != null ? glow.material : lit, glow.position);
				renderer.color = glow.color;
				renderer.flipX = glow.flipX;
				renderer.flipY = glow.flipY;
				renderer.sortingOrder = glow.sortingOrder;
				renderer.transform.localScale = glow.scale;
			}

			DoorGate gate = root.AddComponent<DoorGate>();
			SerializedObject gateObject = new SerializedObject(gate);
			gateObject.FindProperty("lockedVisual").objectReferenceValue = locked;
			gateObject.FindProperty("openVisual").objectReferenceValue = open;
			gateObject.ApplyModifiedPropertiesWithoutUndo();

			GameObject entrance = new GameObject("Entrance");
			entrance.transform.SetParent(root.transform, false);
			entrance.transform.localPosition = new Vector3(0f, -1.5f, 0f);
			entrance.AddComponent<RoomEntrance>();

			PrefabUtility.SaveAsPrefabAsset(root, GatedDoorPrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private struct GlowInfo
	{
		public string name;
		public Sprite sprite;
		public Color color;
		public Material material;
		public Vector3 position;
		public Vector3 scale;
		public int sortingOrder;
		public bool flipX;
		public bool flipY;
	}

	private static GlowInfo[] ReadGlows()
	{
		GameObject source = PrefabUtility.LoadPrefabContents(ClearDoorPrefabPath);
		try
		{
			System.Collections.Generic.List<GlowInfo> list = new System.Collections.Generic.List<GlowInfo>();
			foreach (string childName in new[] { "RetroDoorGlowLeft", "RetroDoorGlowRight" })
			{
				Transform child = source.transform.Find(childName);
				SpriteRenderer renderer = child != null ? child.GetComponent<SpriteRenderer>() : null;
				if (renderer == null)
				{
					Debug.LogWarning($"[OpenDoorSetup] ClearDoor에서 '{childName}'을 찾지 못해 빛을 건너뜁니다.");
					continue;
				}

				list.Add(new GlowInfo
				{
					name = childName,
					sprite = renderer.sprite,
					color = renderer.color,
					material = renderer.sharedMaterial,
					position = child.localPosition,
					scale = child.localScale,
					sortingOrder = renderer.sortingOrder,
					flipX = renderer.flipX,
					flipY = renderer.flipY,
				});
			}

			return list.ToArray();
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(source);
		}
	}

	private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Material material, Vector3 localPosition)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		go.transform.localPosition = localPosition;
		SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		if (material != null)
		{
			renderer.sharedMaterial = material;
		}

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
