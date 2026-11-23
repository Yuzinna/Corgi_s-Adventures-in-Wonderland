using UnityEditor;
using UnityEngine;

/// <summary>
/// 하단 대화창(DialogueBox) 준비 도구. 메뉴: Corgi/Setup Dialogue Box.
/// 1) Assets/Resources/UI/DialogueBox.png, DialogueArrow.png의 임포트 설정을 맞춘다(Point, 무압축, 9-slice 테두리 6px, PPU 20).
///    PPU 20이라 1920x1080 캔버스에서 도트 한 칸이 5픽셀로 커진다. 원본은 Ninja Adventure 팩(CC0)의 DialogueBoxSimple/Arrow.
/// 2) 조사 오브젝트 프리팹 Assets/04_Prefabs/Prefabs/World/ExamineSpot/ExamineSpot.prefab을 만든다
///    (트리거 콜라이더 + ExamineObject, 레이어 Interactable). 다시 실행하면 프리팹을 새로 만든다(손으로 한 수정은 사라진다).
/// </summary>
public static class DialogueSetup
{
	private const string ResourceFolder = "Assets/Resources/UI";
	private const string PrefabParent = "Assets/04_Prefabs/Prefabs/World";
	private const string PrefabFolder = PrefabParent + "/ExamineSpot";
	private const string PrefabPath = PrefabFolder + "/ExamineSpot.prefab";

	[MenuItem("Corgi/Setup Dialogue Box")]
	public static void Setup()
	{
		ConfigureImporter(ResourceFolder + "/DialogueBox.png", 6);
		ConfigureImporter(ResourceFolder + "/DialogueArrow.png", 0);
		CreateExamineSpotPrefab();
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log("[DialogueSetup] 대화창 이미지 설정과 ExamineSpot 프리팹을 갱신했습니다.");
	}

	private static void ConfigureImporter(string path, int border)
	{
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			Debug.LogError($"[DialogueSetup] 이미지를 찾지 못했습니다: {path}");
			return;
		}

		importer.textureType = TextureImporterType.Sprite;
		importer.spriteImportMode = SpriteImportMode.Single;
		importer.spritePixelsPerUnit = 20f;
		importer.spriteBorder = new Vector4(border, border, border, border);
		importer.filterMode = FilterMode.Point;
		importer.textureCompression = TextureImporterCompression.Uncompressed;
		importer.mipmapEnabled = false;
		importer.alphaIsTransparency = true;
		importer.SaveAndReimport();
	}

	private static void CreateExamineSpotPrefab()
	{
		if (!AssetDatabase.IsValidFolder(PrefabFolder))
		{
			AssetDatabase.CreateFolder(PrefabParent, "ExamineSpot");
		}

		GameObject root = new GameObject("ExamineSpot");
		try
		{
			BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
			trigger.isTrigger = true;
			trigger.size = new Vector2(1.5f, 1.5f);

			root.AddComponent<ExamineObject>();

			int interactableLayer = LayerMask.NameToLayer("Interactable");
			if (interactableLayer >= 0)
			{
				root.layer = interactableLayer;
			}
			else
			{
				Debug.LogWarning("[DialogueSetup] 'Interactable' 레이어가 없습니다. 프리팹의 레이어를 직접 지정하세요.");
			}

			PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}
}
