using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 갈무리11 TMP 폰트 에셋(Galmuri11 SDF)의 글자 그림(아틀라스)을 다시 굽는다. 메뉴 Tools/Corgi/Fonts/Rebuild Galmuri11 Atlas (progress.md 3-88장).
///
/// 원래 에셋은 한글 12,054자를 4096 텍스처 한 장에 넣으려고 샘플 크기 40, 글자 사이 여백 0으로 구워져 있었다.
/// SDF 글꼴은 글자 둘레에 거리 정보를 담을 여백이 있어야 해서, 여백이 0이면 화면에서 줄여 그릴 때 옆 글자가 섞여
/// 글자 둘레에 잡티가 끼고 어떤 글자는 뒤에 흰 네모가 생긴다(씬 뷰처럼 크게 보면 잘 안 보이고 게임 뷰에서 보인다).
/// 또 갈무리11은 12px 격자의 도트 글꼴이라 40(3.33배)에서는 도트 경계가 정수로 떨어지지 않아 가장자리가 뭉개진다.
/// 그래서 정확히 2배인 24pt, 여백 4(_GradientScale 5)로 같은 글자들을 다시 굽는다. 이 크기면 4096 한 장에 들어간다.
///
/// 같은 에셋 파일 안에서 고쳐 쓰므로(폰트 에셋, 재질, 아틀라스 텍스처의 GUID와 fileID 유지) 이 폰트를 쓰는 씬과 프리팹은 그대로다.
/// 글자 표, 글리프 표, 커닝, 얼굴 정보(줄 높이 등, 24pt 기준), 아틀라스 그림, 재질 값을 새로 구운 임시 에셋에서 옮긴다.
/// </summary>
public static class FontAtlasRebuild
{
	public const string FontAssetPath = "Assets/TextMesh Pro/Fonts/Korean/Galmuri11 SDF.asset";
	public const string SourceFontPath = "Assets/TextMesh Pro/Fonts/Korean/Galmuri11.ttf";

	/// <summary>갈무리11의 도트 격자(12px)의 2배.</summary>
	public const int SamplingPointSize = 24;
	public const int Padding = 4;
	public const int AtlasSize = 4096;

	private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

	[MenuItem("Tools/Corgi/Fonts/Rebuild Galmuri11 Atlas")]
	private static void RebuildFromMenu()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			EditorUtility.DisplayDialog("폰트 다시 굽기", "플레이를 끈 뒤에 실행하세요.", "확인");
			return;
		}

		if (!EditorUtility.DisplayDialog("폰트 다시 굽기",
			FontAssetPath + "의 글자 그림을 " + SamplingPointSize + "pt, 여백 " + Padding + "로 다시 굽습니다. 쓰는 씬과 프리팹은 그대로입니다. 1분쯤 걸릴 수 있습니다.",
			"다시 굽기", "취소"))
		{
			return;
		}

		Debug.Log("[FontAtlasRebuild] " + Rebuild());
	}

	/// <summary>다시 굽고 결과 요약을 돌려준다.</summary>
	public static string Rebuild()
	{
		TMP_FontAsset target = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
		Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
		if (target == null || source == null)
		{
			return "폰트 에셋이나 원본 글꼴을 찾지 못했다.";
		}

		uint[] unicodes = target.characterTable.Select(character => character.unicode).Distinct().ToArray();
		TMP_FontAsset baked = TMP_FontAsset.CreateFontAsset(source, SamplingPointSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
		try
		{
			baked.TryAddCharacters(unicodes, out uint[] missing, true);
			if (baked.atlasTextures == null || baked.atlasTextures.Length != 1)
			{
				return "아틀라스가 한 장에 들어가지 않았다. 바꾸지 않았다.";
			}

			int lost = missing != null ? missing.Length : 0;
			if (baked.characterTable.Count < unicodes.Length * 0.99f)
			{
				return "글자가 너무 많이 빠졌다(" + baked.characterTable.Count + "/" + unicodes.Length + "). 바꾸지 않았다.";
			}

			CopyInto(target, baked);
			return "다시 구움: " + target.characterTable.Count + "/" + unicodes.Length + "자, " + SamplingPointSize + "pt, 여백 " + Padding
				+ (lost > 0 ? ", 글꼴에 없는 글자 " + lost + "개는 뺐다" : string.Empty);
		}
		finally
		{
			foreach (Texture2D texture in baked.atlasTextures ?? new Texture2D[0])
			{
				Object.DestroyImmediate(texture);
			}

			Object.DestroyImmediate(baked.material);
			Object.DestroyImmediate(baked);
		}
	}

	private static void CopyInto(TMP_FontAsset target, TMP_FontAsset baked)
	{
		// 글리프와 글자: 임시 에셋을 가리키지 않게 새로 만든다.
		List<Glyph> glyphs = baked.glyphTable.Select(glyph => new Glyph(glyph)).ToList();
		Dictionary<uint, Glyph> byIndex = glyphs.ToDictionary(glyph => glyph.index);
		List<TMP_Character> characters = baked.characterTable
			.Where(character => byIndex.ContainsKey(character.glyphIndex))
			.Select(character => new TMP_Character(character.unicode, target, byIndex[character.glyphIndex]))
			.ToList();

		target.faceInfo = baked.faceInfo;
		Set(target, "m_GlyphTable", glyphs);
		Set(target, "m_CharacterTable", characters);
		Set(target, "m_FontFeatureTable", Get(baked, "m_FontFeatureTable"));
		Set(target, "m_UsedGlyphRects", new List<GlyphRect>((List<GlyphRect>)Get(baked, "m_UsedGlyphRects")));
		Set(target, "m_FreeGlyphRects", new List<GlyphRect>((List<GlyphRect>)Get(baked, "m_FreeGlyphRects")));
		Set(target, "m_AtlasPadding", Padding);
		Set(target, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
		Set(target, "m_AtlasPopulationMode", AtlasPopulationMode.Static);
		Set(target, "m_AtlasWidth", AtlasSize);
		Set(target, "m_AtlasHeight", AtlasSize);
		Set(target, "m_AtlasTextureIndex", 0);
		Set(target, "m_IsMultiAtlasTexturesEnabled", false);

		// 아틀라스 그림: 같은 텍스처 오브젝트에 픽셀만 옮긴다(재질과 fileID 유지).
		Texture2D atlas = target.atlasTexture;
		Texture2D fresh = baked.atlasTextures[0];
		// 읽기 가능으로 바꾼 뒤 저장 공간을 새로 잡아야 CPU 쪽 픽셀을 쓸 수 있다(원래 읽기 불가라 CPU 사본이 없다).
		SetReadable(atlas, true);
		atlas.Reinitialize(fresh.width, fresh.height, fresh.format, false);
		atlas.SetPixelData(fresh.GetPixelData<byte>(0), 0);
		atlas.Apply(false);
		SetReadable(atlas, false);

		Material material = target.material;
		material.SetTexture(ShaderUtilities.ID_MainTex, atlas);
		material.SetFloat(ShaderUtilities.ID_TextureWidth, atlas.width);
		material.SetFloat(ShaderUtilities.ID_TextureHeight, atlas.height);
		material.SetFloat(ShaderUtilities.ID_GradientScale, Padding + 1);
		material.SetFloat(ShaderUtilities.ID_WeightNormal, target.normalStyle);
		material.SetFloat(ShaderUtilities.ID_WeightBold, target.boldStyle);
		ShaderUtilities.UpdateShaderRatios(material);

		target.ReadFontAssetDefinition();
		EditorUtility.SetDirty(atlas);
		EditorUtility.SetDirty(material);
		EditorUtility.SetDirty(target);
		AssetDatabase.SaveAssets();
		TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, target);
	}

	private static void SetReadable(Texture2D texture, bool readable)
	{
		SerializedObject so = new SerializedObject(texture);
		SerializedProperty property = so.FindProperty("m_IsReadable");
		if (property != null && property.boolValue != readable)
		{
			property.boolValue = readable;
			so.ApplyModifiedPropertiesWithoutUndo();
		}
	}

	private static object Get(TMP_FontAsset asset, string field)
	{
		return typeof(TMP_FontAsset).GetField(field, Fields).GetValue(asset);
	}

	private static void Set(TMP_FontAsset asset, string field, object value)
	{
		typeof(TMP_FontAsset).GetField(field, Fields).SetValue(asset, value);
	}
}
