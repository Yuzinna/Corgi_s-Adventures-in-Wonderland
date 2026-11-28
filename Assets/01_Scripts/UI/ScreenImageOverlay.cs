using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 위에 그림 한 장(게임 로고 등)을 서서히 띄웠다가 사라지게 하는 오버레이. 부르면 스스로 캔버스를 만들고 끝나면 지운다.
/// 도트가 번지지 않게 화면 높이의 heightFraction에 가장 가까운 정수 배율로 키운다(그림의 임포트 설정은 Point, 무압축).
/// 화면 회색화(후처리)를 받지 않는 오버레이 캔버스라 원래 색으로 보인다. 정렬 순서 460은 HUD(400)와 대화창(450)보다 위다.
/// 시간은 게임 시간이라 일시정지 중에는 멈춘다.
/// </summary>
public sealed class ScreenImageOverlay : MonoBehaviour
{
	private const int SortingOrder = 460;

	private CanvasGroup _group;
	private float _fadeIn;
	private float _hold;
	private float _fadeOut;
	private float _elapsed;

	/// <summary>보여 주기가 끝났다(사라진 뒤 오브젝트가 지워지면 null이 된다).</summary>
	public bool IsDone => this == null || _elapsed >= _fadeIn + _hold + _fadeOut;

	/// <summary>
	/// 그림을 띄운다. anchor는 그림 가운데가 올 화면 위치(0~1), heightFraction은 화면 높이에 대한 그림 높이의 목표 비율.
	/// 그림이 없으면 null.
	/// </summary>
	public static ScreenImageOverlay Show(Sprite sprite, float fadeIn, float hold, float fadeOut, float heightFraction, Vector2 anchor)
	{
		if (sprite == null)
		{
			return null;
		}

		GameObject go = new GameObject("ScreenImageOverlay");
		Canvas canvas = go.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = SortingOrder;
		canvas.pixelPerfect = true;

		CanvasGroup group = go.AddComponent<CanvasGroup>();
		group.alpha = 0f;
		group.interactable = false;
		group.blocksRaycasts = false;

		GameObject imageObject = new GameObject("Image");
		imageObject.transform.SetParent(go.transform, false);
		Image image = imageObject.AddComponent<Image>();
		image.sprite = sprite;
		image.raycastTarget = false;

		// 화면 높이의 목표 비율에 가장 가까운 정수 배율(최소 1).
		float targetHeight = Mathf.Max(1f, Screen.height * Mathf.Clamp01(heightFraction));
		int scale = Mathf.Max(1, Mathf.RoundToInt(targetHeight / Mathf.Max(1f, sprite.rect.height)));
		RectTransform rect = image.rectTransform;
		rect.anchorMin = anchor;
		rect.anchorMax = anchor;
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.anchoredPosition = Vector2.zero;
		rect.sizeDelta = new Vector2(sprite.rect.width * scale, sprite.rect.height * scale);

		ScreenImageOverlay overlay = go.AddComponent<ScreenImageOverlay>();
		overlay._group = group;
		overlay._fadeIn = Mathf.Max(0f, fadeIn);
		overlay._hold = Mathf.Max(0f, hold);
		overlay._fadeOut = Mathf.Max(0f, fadeOut);
		return overlay;
	}

	private void Update()
	{
		_elapsed += Time.deltaTime;
		float alpha;
		if (_elapsed < _fadeIn)
		{
			alpha = _fadeIn > 0f ? _elapsed / _fadeIn : 1f;
		}
		else if (_elapsed < _fadeIn + _hold)
		{
			alpha = 1f;
		}
		else
		{
			float t = _elapsed - _fadeIn - _hold;
			alpha = _fadeOut > 0f ? 1f - t / _fadeOut : 0f;
		}

		_group.alpha = Mathf.Clamp01(alpha);
		if (IsDone)
		{
			Destroy(gameObject);
		}
	}
}
