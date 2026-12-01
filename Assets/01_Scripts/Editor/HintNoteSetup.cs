using UnityEditor;
using UnityEngine;

/// <summary>
/// 힌트 쪽지 프리팹(World/HintNote/HintNote)을 만든다. 메뉴 Corgi/Setup Hint Note, Room Builder "힌트 쪽지 (종이비행기)" (progress.md 3-90장).
/// 바닥에 내려앉은 종이비행기에 아이의 크레용 글씨가 적혀 있다: 가까이서 E를 누르면 대화창에 힌트가 뜬다(ExamineObject + InteractionDialogue).
/// 표지판(가까이 가면 저절로 뜨는 말풍선)과 달리 읽고 싶을 때만 읽는 힌트이고, 허공의 반짝임 대신 눈에 보이는 물건이 반짝임을 띄운다.
/// - 그림: Tools/sprite_gen/make_hint_note.py(16x16, 피벗 바닥 가운데). 가끔 먼 날개 끝이 바람에 한 칸 들린다(SpriteFlipbook).
/// - 반짝임(InteractSparkle)은 ExamineObject가 시작할 때 스스로 붙인다(트리거 안에서 뜬다).
/// - 문구는 InteractionDialogue의 Lines. 첫 줄은 쪽지를 읽는다는 안내, 둘째 줄부터 힌트를 적는다.
/// 다시 실행하면 프리팹을 새로 만든다(이미 놓인 것은 프리팹 연결이라 그림과 콜라이더가 따라오고, 씬에서 고친 문구는 그대로다).
/// </summary>
public static class HintNoteSetup
{
	private const string SpriteFolder = "Assets/02_Resources/Sprites/Props/HintProps";
	private const string PrefabFolder = "Assets/04_Prefabs/Prefabs/World/HintNote";
	public const string PrefabPath = PrefabFolder + "/HintNote.prefab";
	private const float PixelsPerUnit = 16f;

	private static readonly string[] DefaultLines =
	{
		"종이비행기에 삐뚤빼뚤한 글씨가 적혀 있다.",
		"(여기에 힌트를 적는다)",
	};

	[MenuItem("Corgi/Setup Hint Note")]
	public static void Setup()
	{
		Sprite resting = ImportSprite("hint_plane_0");
		Sprite lifted = ImportSprite("hint_plane_1");
		if (resting == null || lifted == null)
		{
			Debug.LogError("[HintNoteSetup] 그림이 없습니다. Tools/sprite_gen/make_hint_note.py " + SpriteFolder + " 를 먼저 실행하세요.");
			return;
		}

		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder("Assets/04_Prefabs/Prefabs/World", "HintNote");
		}

		GameObject root = new GameObject("HintNote");
		try
		{
			BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
			trigger.isTrigger = true;
			trigger.size = new Vector2(1.4f, 1.2f);
			trigger.offset = new Vector2(0f, 0.5f);

			ExamineObject examine = root.AddComponent<ExamineObject>();
			InteractableDefaults.Apply(examine);

			InteractionDialogue dialogue = root.GetComponent<InteractionDialogue>();
			SerializedObject so = new SerializedObject(dialogue);
			SerializedProperty lines = so.FindProperty("lines");
			lines.arraySize = DefaultLines.Length;
			for (int i = 0; i < DefaultLines.Length; i++)
			{
				lines.GetArrayElementAtIndex(i).stringValue = DefaultLines[i];
			}

			so.ApplyModifiedPropertiesWithoutUndo();

			GameObject plane = new GameObject("Plane");
			plane.transform.SetParent(root.transform, false);
			plane.layer = root.layer;
			SpriteRenderer renderer = plane.AddComponent<SpriteRenderer>();
			renderer.sprite = resting;
			renderer.sortingOrder = 1;

			// 대부분 가만히 있다가 2초에 한 번쯤 먼 날개 끝이 들린다.
			SpriteFlipbook flipbook = plane.AddComponent<SpriteFlipbook>();
			SerializedObject fso = new SerializedObject(flipbook);
			Sprite[] frames = { resting, resting, resting, resting, resting, resting, lifted, resting };
			SerializedProperty frameProperty = fso.FindProperty("frames");
			frameProperty.arraySize = frames.Length;
			for (int i = 0; i < frames.Length; i++)
			{
				frameProperty.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
			}

			fso.FindProperty("framesPerSecond").floatValue = 4f;
			fso.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
			Debug.Log("[HintNoteSetup] " + PrefabPath + "를 만들었습니다.");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static Sprite ImportSprite(string name)
	{
		string path = SpriteFolder + "/" + name + ".png";
		AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			return null;
		}

		importer.textureType = TextureImporterType.Sprite;
		importer.spriteImportMode = SpriteImportMode.Single;
		importer.spritePixelsPerUnit = PixelsPerUnit;
		importer.filterMode = FilterMode.Point;
		importer.textureCompression = TextureImporterCompression.Uncompressed;
		importer.mipmapEnabled = false;
		importer.alphaIsTransparency = true;

		TextureImporterSettings settings = new TextureImporterSettings();
		importer.ReadTextureSettings(settings);
		settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
		importer.SetTextureSettings(settings);
		importer.SaveAndReimport();
		return AssetDatabase.LoadAssetAtPath<Sprite>(path);
	}
}
