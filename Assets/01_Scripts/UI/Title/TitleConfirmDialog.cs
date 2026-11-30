using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴의 확인 창(처음부터 시작할 때 세이브가 있으면, progress.md 3-85장). 처음에는 안전한 쪽(아니오)을 고른 채로 뜬다. Esc는 아니오.
/// </summary>
public class TitleConfirmDialog : TitlePanel
{
	[SerializeField] private TMP_Text message;
	[SerializeField] private Button yesButton;
	[SerializeField] private Button noButton;
	[SerializeField] private TMP_Text yesLabel;
	[SerializeField] private TMP_Text noLabel;

	private Action _onYes;

	protected override void Awake()
	{
		base.Awake();
		if (yesButton != null)
		{
			yesButton.onClick.AddListener(Yes);
		}

		if (noButton != null)
		{
			noButton.onClick.AddListener(Close);
		}
	}

	public void Show(string text, string yes, string no, Action onYes, Action onClosed)
	{
		if (message != null)
		{
			message.text = text;
		}

		if (yesLabel != null)
		{
			yesLabel.text = yes;
		}

		if (noLabel != null)
		{
			noLabel.text = no;
		}

		_onYes = onYes;
		firstSelected = noButton;
		Open(onClosed);
	}

	private void Yes()
	{
		Action callback = _onYes;
		_onYes = null;
		Close();
		callback?.Invoke();
	}
}
