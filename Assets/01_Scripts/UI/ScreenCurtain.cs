using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 전체를 덮는 장막(엔딩). 지금 화면을 한 장 찍어 그 위에 덮고, 점점 흐리게 하며 검게 만든 뒤(<see cref="FadeOut"/>) 그 위에 글(엔딩 크레딧)을 올린다.
/// 부르면 스스로 캔버스를 만들고 씬이 바뀌면 함께 사라진다. 정렬 순서 470은 HUD(400), 대화창(450), 그림 오버레이(460)보다 위다.
/// 덮여 있는 동안(<see cref="IsCovering"/>)은 Esc 일시정지와 R 재시작을 받지 않는다(GameManager.TogglePause, PlayerInput.OnRestart).
/// 흐림은 찍은 화면의 밉맵을 읽는 셰이더(Resources/Effects/ScreenBlurFade)가 맡는다. 셰이더가 없으면 흐리지 않고 어두워지기만 한다.
/// 시간은 게임 시간이다(덮여 있는 동안에는 일시정지가 막혀 멈추지 않는다).
/// </summary>
public sealed class ScreenCurtain : MonoBehaviour
{
	private const int SortingOrder = 470;
	private const string BlurShaderPath = "Effects/ScreenBlurFade";
	private static readonly int BlurId = Shader.PropertyToID("_Blur");

	/// <summary>글을 놓는 기준 화면 크기(CanvasScaler). 글자 크기와 위치는 이 크기 기준이다.</summary>
	public static readonly Vector2 ReferenceSize = new Vector2(1920f, 1080f);

	private static ScreenCurtain s_instance;

	private RawImage _shot;
	private Image _black;
	private RectTransform _content;
	private Texture2D _texture;
	private Material _material;

	/// <summary>장막이 화면을 덮고 있다(씬이 바뀌면 사라진다).</summary>
	public static bool IsCovering => s_instance != null;

	/// <summary>글을 올릴 곳(화면 전체, 기준 크기 <see cref="ReferenceSize"/>).</summary>
	public RectTransform Content => _content;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		s_instance = null;
	}

	/// <summary>장막을 만들거나 있는 것을 돌려준다. 처음 만들 때는 아직 아무것도 덮지 않는다.</summary>
	public static ScreenCurtain Ensure()
	{
		if (s_instance == null)
		{
			GameObject go = new GameObject("ScreenCurtain");
			s_instance = go.AddComponent<ScreenCurtain>();
			s_instance.Build();
		}

		return s_instance;
	}

	private void Build()
	{
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = SortingOrder;

		CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = ReferenceSize;
		scaler.matchWidthOrHeight = 1f;

		_shot = CreateFull<RawImage>("Shot");
		_shot.enabled = false;

		_black = CreateFull<Image>("Black");
		_black.color = new Color(0f, 0f, 0f, 0f);

		GameObject content = new GameObject("Content", typeof(RectTransform));
		content.transform.SetParent(transform, false);
		_content = (RectTransform)content.transform;
		Stretch(_content);
	}

	private T CreateFull<T>(string objectName) where T : Graphic
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform));
		go.transform.SetParent(transform, false);
		T graphic = go.AddComponent<T>();
		graphic.raycastTarget = false;
		Stretch(graphic.rectTransform);
		return graphic;
	}

	private static void Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}

	/// <summary>
	/// 지금 화면을 찍어 덮고 seconds 동안 흐리게 하며 검게 만든다. 흐림은 앞쪽에서 빨리, 어둠은 뒤쪽에서 진하게 와서 "흐려지다가 검어진다".
	/// blur는 끝의 흐림 정도(밉맵 단계, 0이면 어두워지기만). 끝나면 완전히 검은 화면이다.
	/// </summary>
	public IEnumerator FadeOut(float seconds, float blur)
	{
		// 찍은 화면에 이번 프레임이 다 그려진 뒤 찍는다.
		yield return new WaitForEndOfFrame();
		Capture();

		float elapsed = 0f;
		float duration = Mathf.Max(0.01f, seconds);
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			ApplyFade(Mathf.Clamp01(elapsed / duration), blur);
			yield return null;
		}

		ApplyFade(1f, blur);
		_shot.enabled = false;
	}

	/// <summary>찍은 화면 없이 바로 검게 덮는다(앞에서 FadeOut을 하지 않았을 때).</summary>
	public void CoverBlack()
	{
		_shot.enabled = false;
		_black.color = Color.black;
	}

	private void ApplyFade(float t, float blur)
	{
		float blurT = 1f - (1f - t) * (1f - t);
		float darkT = t * t * (3f - 2f * t);
		if (_material != null)
		{
			_material.SetFloat(BlurId, blur * blurT);
		}

		_black.color = new Color(0f, 0f, 0f, darkT);
	}

	private void Capture()
	{
		Texture2D raw = ScreenCapture.CaptureScreenshotAsTexture();
		if (raw == null)
		{
			return;
		}

		// 흐림은 밉맵으로 하므로 밉맵이 있는 그림으로 옮긴다.
		_texture = new Texture2D(raw.width, raw.height, TextureFormat.RGBA32, true);
		_texture.SetPixels32(raw.GetPixels32());
		_texture.Apply(true, false);
		_texture.filterMode = FilterMode.Trilinear;
		_texture.wrapMode = TextureWrapMode.Clamp;
		Destroy(raw);

		Shader shader = Resources.Load<Shader>(BlurShaderPath);
		if (shader != null && shader.isSupported)
		{
			_material = new Material(shader);
			_shot.material = _material;
		}

		_shot.texture = _texture;
		_shot.enabled = true;
	}

	/// <summary>
	/// 장막 위에 글 한 덩어리를 만든다(글꼴은 대화창, HUD와 같다). 위치와 크기는 부르는 쪽이 RectTransform으로 정한다(기준 크기 1920x1080).
	/// </summary>
	public TMP_Text AddText(string objectName, float fontSize, TextAlignmentOptions alignment)
	{
		GameObject go = new GameObject(objectName, typeof(RectTransform));
		go.transform.SetParent(_content, false);
		TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
		TMP_FontAsset font = HudOverlay.ResolveFont();
		if (font != null)
		{
			text.font = font;
		}

		text.fontSize = fontSize;
		text.alignment = alignment;
		text.color = Color.white;
		text.richText = true;
		text.raycastTarget = false;
		text.textWrappingMode = TextWrappingModes.Normal;
		return text;
	}

	private void OnDestroy()
	{
		if (s_instance == this)
		{
			s_instance = null;
		}

		if (_texture != null)
		{
			Destroy(_texture);
		}

		if (_material != null)
		{
			Destroy(_material);
		}
	}
}
