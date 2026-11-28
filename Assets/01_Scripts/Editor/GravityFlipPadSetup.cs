using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 반전 표시(GravityFlipPad) 프리팹 두 개를 만드는 설정 도구. 메뉴: Corgi/Setup Gravity Flip Pads.
/// 거꾸로 발바닥(중력 반전)은 이 표시 위에 서 있을 때만 쓸 수 있다.
///
/// - GravityFlipPad_Floor: 바닥 표시. 그림은 Retro 팩 RetroProps1.png의 RetroProps1_5(파란 블록, 위쪽 화살표).
/// - GravityFlipPad_Ceiling: 천장 표시. 그림은 RetroProps2.png의 RetroFallingBlock(주황 블록, 아래쪽 화살표).
/// 둘 다 1칸 크기의 단단한 블록(Ground 레이어, BoxCollider2D 1x1)이고 루트가 칸 가운데다.
/// 프리팹은 Assets/04_Prefabs/Prefabs/Abilities/GravityFlipPad/ 에 만든다. 다시 실행하면 프리팹을 새로 만든다.
/// </summary>
public static class GravityFlipPadSetup
{
	private const string Tag = "[GravityFlipPadSetup] ";
	private const string PropsFolder = "Assets/ThirdParty/Corgi/Retro/Retro/Sprites/RetroProps/";
	public const string PrefabFolder = "Assets/04_Prefabs/Prefabs/Abilities/GravityFlipPad";
	private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const int SortingOrder = 1;

	[MenuItem("Corgi/Setup Gravity Flip Pads")]
	public static void Setup()
	{
		Sprite floorSprite = LoadSubSprite(PropsFolder + "RetroProps1.png", "RetroProps1_5");
		Sprite ceilingSprite = LoadSubSprite(PropsFolder + "RetroProps2.png", "RetroFallingBlock");
		if (floorSprite == null || ceilingSprite == null)
		{
			return;
		}

		int ground = LayerMask.NameToLayer("Ground");
		if (ground < 0)
		{
			Debug.LogError(Tag + "'Ground' 레이어가 없습니다.");
			return;
		}

		Directory.CreateDirectory(PrefabFolder);
		AssetDatabase.Refresh();

		Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
		Build("GravityFlipPad_Floor", GravityFlipPadSide.Floor, floorSprite, lit, ground);
		Build("GravityFlipPad_Ceiling", GravityFlipPadSide.Ceiling, ceilingSprite, lit, ground);

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log(Tag + $"만들었습니다: {PrefabFolder}/GravityFlipPad_Floor.prefab, GravityFlipPad_Ceiling.prefab. " +
			"바닥 표시는 (x.5, 바닥 윗면 − 0.5), 천장 표시는 (x.5, 천장 아랫면 + 0.5)에 놓습니다(타일 한 칸을 대신한다).");
	}

	private static void Build(string name, GravityFlipPadSide side, Sprite sprite, Material lit, int layer)
	{
		GameObject root = new GameObject(name);
		try
		{
			root.layer = layer;

			SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
			renderer.sprite = sprite;
			renderer.sortingOrder = SortingOrder;
			if (lit != null)
			{
				renderer.sharedMaterial = lit;
			}

			BoxCollider2D box = root.AddComponent<BoxCollider2D>();
			box.size = Vector2.one;
			box.offset = Vector2.zero;

			GravityFlipPad pad = root.AddComponent<GravityFlipPad>();
			SerializedObject so = new SerializedObject(pad);
			so.FindProperty("side").enumValueIndex = (int)side;
			so.FindProperty("surface").objectReferenceValue = box;
			so.FindProperty("spriteRenderer").objectReferenceValue = renderer;
			so.ApplyModifiedPropertiesWithoutUndo();

			PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{name}.prefab");
		}
		finally
		{
			Object.DestroyImmediate(root);
		}
	}

	private static Sprite LoadSubSprite(string sheetPath, string spriteName)
	{
		foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
		{
			if (asset is Sprite sprite && sprite.name == spriteName)
			{
				return sprite;
			}
		}

		Debug.LogError(Tag + $"그림을 찾지 못했습니다: {sheetPath} 의 {spriteName}");
		return null;
	}
}
