using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴의 "만든 사람들"(progress.md 3-85장). 엔딩 크레딧과 같은 글(<see cref="CreditsText"/>, Assets/Resources/Credits.txt)이 천천히 올라가고
/// 끝나면 다시 아래에서 올라온다. Esc나 닫기 버튼으로 닫는다.
/// </summary>
public class TitleCreditsPanel : TitlePanel
{
	[Tooltip("올라가는 글. 가려 주는 영역(RectMask2D) 안에 둔다.")]
	[SerializeField] private TMP_Text text;

	[Tooltip("글이 보이는 영역.")]
	[SerializeField] private RectTransform viewport;

	[SerializeField] private Button closeButton;

	[Tooltip("올라가는 빠르기(캔버스 단위/초).")]
	[SerializeField, Min(1f)] private float scrollSpeed = 70f;

	private float _height;
	private float _y;

	protected override void Awake()
	{
		base.Awake();
		if (closeButton != null)
		{
			closeButton.onClick.AddListener(Close);
		}
	}

	protected override void OnOpened()
	{
		if (text == null || viewport == null)
		{
			return;
		}

		text.text = CreditsText.Format(CreditsText.Load());
		RectTransform rect = text.rectTransform;
		rect.anchorMin = new Vector2(0.5f, 0f);
		rect.anchorMax = new Vector2(0.5f, 0f);
		rect.pivot = new Vector2(0.5f, 1f);
		float width = viewport.rect.width;
		_height = text.GetPreferredValues(text.text, width, 0f).y;
		rect.sizeDelta = new Vector2(width, _height);
		_y = viewport.rect.height * 0.35f;
		rect.anchoredPosition = new Vector2(0f, _y);
	}

	protected override void Update()
	{
		base.Update();
		if (!IsOpen || text == null || viewport == null)
		{
			return;
		}

		// 글의 윗변이 영역 아래에서 올라와 글의 아랫변이 영역 위를 넘으면 다시 아래에서 시작한다.
		_y += scrollSpeed * Time.unscaledDeltaTime;
		if (_y > viewport.rect.height + _height)
		{
			_y = 0f;
		}

		text.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Round(_y));
	}
}
