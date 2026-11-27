using UnityEditor;
using UnityEngine;

/// <summary>
/// 조사 표시 반짝임(InteractSparkle) 준비 도구. 메뉴: Corgi/Setup Interact Sparkle.
/// 1) Assets/Resources/Effects/InteractSparkle/interact_sparkle_0~3.png의 임포트 설정을 맞춘다(Point, 무압축, 16 PPU).
///    그림은 Tools/sprite_gen/make_interact_sparkle.py가 만든다.
/// 2) 조명을 받지 않는 머티리얼 Assets/Resources/Effects/SparkleUnlit.mat을 만든다(없을 때만. 어두운 동굴에서도 반짝임이 보이도록).
/// 여러 번 실행해도 안전하다.
/// </summary>
public static class InteractSparkleSetup
{
	private const string SpriteFolder = "Assets/Resources/Effects/InteractSparkle";
	private const string MaterialPath = "Assets/Resources/Effects/SparkleUnlit.mat";
	private const string UnlitShaderName = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
	private const float PixelsPerUnit = 16f;
	private const int FrameCount = 4;

	[MenuItem("Corgi/Setup Interact Sparkle")]
	public static void Setup()
	{
		for (int i = 0; i < FrameCount; i++)
		{
			ConfigureImporter($"{SpriteFolder}/interact_sparkle_{i}.png");
		}

		EnsureMaterial();
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log("[InteractSparkleSetup] 반짝임 그림 설정과 머티리얼을 확인했습니다.");
	}

	private static void ConfigureImporter(string path)
	{
		TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
		if (importer == null)
		{
			Debug.LogError($"[InteractSparkleSetup] 그림을 찾지 못했습니다: {path} (python -B Tools/sprite_gen/make_interact_sparkle.py {SpriteFolder})");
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

	private static void EnsureMaterial()
	{
		if (AssetDatabase.LoadAssetAtPath<Material>(MaterialPath) != null)
		{
			return;
		}

		Shader shader = Shader.Find(UnlitShaderName);
		if (shader == null)
		{
			Debug.LogError($"[InteractSparkleSetup] 셰이더를 찾지 못했습니다: {UnlitShaderName}");
			return;
		}

		AssetDatabase.CreateAsset(new Material(shader), MaterialPath);
	}
}
