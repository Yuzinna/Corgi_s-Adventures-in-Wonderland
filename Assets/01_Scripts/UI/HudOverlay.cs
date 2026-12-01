using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면에 잠깐 뜨는 안내 문구(토스트)와 능력 안내 줄을 그리는 가벼운 오버레이. 필요할 때 스스로 만들어지고 씬이 바뀌면 사라진다.
/// 글꼴은 씬의 GameplayHUD가 쓰는 글꼴을 따라가서 한글이 깨지지 않는다(HUD가 없으면 TMP 기본 글꼴).
/// 사용: HudOverlay.Toast("문구"), HudOverlay.SetAbilityLine("[Q] 색 번짐", usable).
/// </summary>
public class HudOverlay : MonoBehaviour
{
	private static HudOverlay _instance;

	private TMP_Text _toast;
	private TMP_Text _abilityLine;
	private float _toastEndTime;
	private float _toastFade = 0.5f;

	/// <summary>화면 위쪽에 문구를 잠깐 보인다. 이미 떠 있으면 바꿔 끼운다.</summary>
	public static void Toast(string message, float seconds = 2.5f)
	{
		if (string.IsNullOrEmpty(message))
		{
			return;
		}

		HudOverlay overlay = Ensure();
		// 글 속의 {ColorBloom} 같은 표시는 지금 키 이름으로 바꾼다(키 설정, progress.md 3-85장).
		overlay._toast.text = InputBindings.FormatKeys(message);
		overlay._toast.color = Color.white;
		overlay._toast.gameObject.SetActive(true);
		overlay._toastEndTime = Time.unscaledTime + seconds;
	}

	/// <summary>화면 왼쪽 아래의 능력 안내 줄. text가 비어 있으면 숨긴다. usable이 false면 회색으로 보인다.</summary>
	public static void SetAbilityLine(string text, bool usable)
	{
		if (string.IsNullOrEmpty(text) && _instance == null)
		{
			return;
		}

		HudOverlay overlay = Ensure();
		bool visible = !string.IsNullOrEmpty(text);
		overlay._abilityLine.gameObject.SetActive(visible);
		if (visible)
		{
			overlay._abilityLine.text = text;
			overlay._abilityLine.color = usable ? new Color(1f, 1f, 1f, 0.95f) : new Color(0.6f, 0.6f, 0.6f, 0.7f);
		}
	}

	private static HudOverlay Ensure()
	{
		if (_instance == null)
		{
			GameObject go = new GameObject("HudOverlay");
			_instance = go.AddComponent<HudOverlay>();
		}

		return _instance;
	}

	private void Awake()
	{
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 400;

		CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.matchWidthOrHeight = 0.5f;

		TMP_FontAsset font = ResolveFont();
		_toast = CreateText("Toast", font, 40f, TextAlignmentOptions.Center,
			new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1500f, 130f));
		_abilityLine = CreateText("AbilityLine", font, 30f, TextAlignmentOptions.BottomLeft,
			new Vector2(0f, 0f), new Vector2(48f, 36f), new Vector2(900f, 60f));
		_toast.gameObject.SetActive(false);
		_abilityLine.gameObject.SetActive(false);
	}

	private void OnDestroy()
	{
		if (_instance == this)
		{
			_instance = null;
		}
	}

	private void Update()
	{
		if (_toast == null || !_toast.gameObject.activeSelf)
		{
			return;
		}

		float remaining = _toastEndTime - Time.unscaledTime;
		if (remaining <= 0f)
		{
			_toast.gameObject.SetActive(false);
			return;
		}

		Color color = _toast.color;
		color.a = Mathf.Clamp01(remaining / _toastFade);
		_toast.color = color;
	}

	/// <summary>씬의 GameplayHUD가 쓰는 글꼴(한글 도트 폰트). 없으면 null. DialogueBox도 같은 글꼴을 쓴다.</summary>
	internal static TMP_FontAsset ResolveFont()
	{
		GameplayHUD hud = FindFirstObjectByType<GameplayHUD>(FindObjectsInactive.Include);
		if (hud != null)
		{
			TMP_Text sample = hud.GetComponentInChildren<TMP_Text>(true);
			if (sample != null && sample.font != null)
			{
				return sample.font;
			}
		}

		return null;
	}

	private TMP_Text CreateText(string name, TMP_FontAsset font, float size, TextAlignmentOptions alignment,
		Vector2 anchor, Vector2 position, Vector2 box)
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(transform, false);
		RectTransform rect = go.AddComponent<RectTransform>();
		rect.anchorMin = anchor;
		rect.anchorMax = anchor;
		rect.pivot = anchor;
		rect.anchoredPosition = position;
		rect.sizeDelta = box;

		TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
		if (font != null)
		{
			text.font = font;
		}

		text.fontSize = size;
		text.alignment = alignment;
		text.raycastTarget = false;
		text.textWrappingMode = TextWrappingModes.Normal;
		text.outlineWidth = 0.2f;
		text.outlineColor = new Color32(0, 0, 0, 220);
		return text;
	}
}
