using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class TutorialSign : MonoBehaviour
{
	[Header("표지판 UI")]
	[SerializeField] private CanvasGroup tutorialCanvasGroup;
	[SerializeField] private float fadeSpeed = 3f;

	[Header("표지판 텍스트")]
	[SerializeField] private TextMeshProUGUI signText;
	[SerializeField, Min(1)] private int maxCharactersPerPage = 50;
	[SerializeField] private KeyCode nextPageKey = KeyCode.E;
	[SerializeField] private bool resetToFirstPageOnEnter = true;
	[Tooltip("TMP 텍스트 안에 이 문자열을 넣으면 해당 위치에서 다음 페이지로 넘어갑니다. 예: 첫 문장[page]두 번째 문장")]
	[SerializeField] private string manualPageBreakToken = "[page]";

	[Header("가독성 / 자동 크기 조절")]
	[SerializeField] private bool useAutoSize = true;
	[SerializeField] private float autoSizeMinFontSize = 28f;
	[SerializeField] private float autoSizeMaxFontSize = 48f;
	[SerializeField] private string pageHintFormat = "\n<size=60%>({0}/{1})  E</size>";

	private int playerLayer;
	private Coroutine fadeCoroutine;
	private bool playerInside;
	private readonly List<string> pages = new List<string>();
	private int currentPageIndex;

	private void Start()
	{
		playerLayer = LayerMask.NameToLayer("Player");
		InitializeTextPages();

		if (tutorialCanvasGroup != null)
		{
			tutorialCanvasGroup.alpha = 0f;
		}
	}

	private void Update()
	{
		if (!playerInside) return;
		if (pages.Count <= 1) return;
		if (!Input.GetKeyDown(nextPageKey)) return;

		ShowNextPage();
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (collision.gameObject.layer != playerLayer) return;

		playerInside = true;

		if (resetToFirstPageOnEnter)
		{
			currentPageIndex = 0;
			RefreshPageText();
		}

		StartFade(1f);
	}

	private void OnTriggerExit2D(Collider2D collision)
	{
		if (collision.gameObject.layer != playerLayer) return;

		playerInside = false;
		StartFade(0f);
	}

	private void InitializeTextPages()
	{
		if (signText == null)
		{
			signText = GetComponentInChildren<TextMeshProUGUI>(true);
		}

		if (signText == null)
		{
			return;
		}

		SplitTextIntoPages(signText.text, maxCharactersPerPage, pages);
		currentPageIndex = 0;

		ApplyReadableTextSettings();
		RefreshPageText();
	}

	private void ApplyReadableTextSettings()
	{
		if (signText == null) return;

		signText.textWrappingMode = TextWrappingModes.Normal;
		signText.overflowMode = TextOverflowModes.Ellipsis;

		if (useAutoSize)
		{
			signText.enableAutoSizing = true;
			signText.fontSizeMin = autoSizeMinFontSize;
			signText.fontSizeMax = autoSizeMaxFontSize;
		}
		else
		{
			signText.enableAutoSizing = false;
			signText.fontSize = autoSizeMaxFontSize;
		}
	}

	private void SplitTextIntoPages(string text, int maxCharacters, List<string> result)
	{
		result.Clear();

		if (string.IsNullOrWhiteSpace(text))
		{
			result.Add(string.Empty);
			return;
		}

		string normalizedText = text.Replace("\r\n", "\n").Trim();

		if (TrySplitByManualPageBreak(normalizedText, result))
		{
			return;
		}

		string[] paragraphs = normalizedText.Split('\n');
		StringBuilder pageBuilder = new StringBuilder();

		foreach (string paragraph in paragraphs)
		{
			string trimmedParagraph = paragraph.Trim();
			if (string.IsNullOrEmpty(trimmedParagraph))
			{
				TryAppendChunk("\n", maxCharacters, pageBuilder, result);
				continue;
			}

			string[] words = trimmedParagraph.Split(' ');
			foreach (string word in words)
			{
				if (string.IsNullOrWhiteSpace(word)) continue;

				if (word.Length > maxCharacters)
				{
					FlushPage(pageBuilder, result);
					SplitLongWord(word, maxCharacters, result);
					continue;
				}

				string prefix = pageBuilder.Length == 0 || pageBuilder[pageBuilder.Length - 1] == '\n'
					? string.Empty
					: " ";
				TryAppendChunk(prefix + word, maxCharacters, pageBuilder, result);
			}

			TryAppendChunk("\n", maxCharacters, pageBuilder, result);
		}

		FlushPage(pageBuilder, result);

		if (result.Count == 0)
		{
			result.Add(string.Empty);
		}
	}

	private bool TrySplitByManualPageBreak(string text, List<string> result)
	{
		if (string.IsNullOrEmpty(manualPageBreakToken)) return false;
		if (!text.Contains(manualPageBreakToken)) return false;

		string[] manualPages = text.Split(new[] { manualPageBreakToken }, System.StringSplitOptions.None);
		foreach (string manualPage in manualPages)
		{
			string page = manualPage.Trim();
			if (!string.IsNullOrEmpty(page))
			{
				result.Add(page);
			}
		}

		if (result.Count == 0)
		{
			result.Add(string.Empty);
		}

		return true;
	}

	private void SplitLongWord(string word, int maxCharacters, List<string> result)
	{
		for (int i = 0; i < word.Length; i += maxCharacters)
		{
			int length = Mathf.Min(maxCharacters, word.Length - i);
			result.Add(word.Substring(i, length));
		}
	}

	private void TryAppendChunk(string chunk, int maxCharacters, StringBuilder pageBuilder, List<string> result)
	{
		if (pageBuilder.Length > 0 && pageBuilder.Length + chunk.Length > maxCharacters)
		{
			FlushPage(pageBuilder, result);
			chunk = chunk.TrimStart();
		}

		pageBuilder.Append(chunk);
	}

	private void FlushPage(StringBuilder pageBuilder, List<string> result)
	{
		string page = pageBuilder.ToString().Trim();
		pageBuilder.Clear();

		if (!string.IsNullOrEmpty(page))
		{
			result.Add(page);
		}
	}

	private void ShowNextPage()
	{
		currentPageIndex = (currentPageIndex + 1) % pages.Count;
		RefreshPageText();
	}

	private void RefreshPageText()
	{
		if (signText == null || pages.Count == 0) return;

		currentPageIndex = Mathf.Clamp(currentPageIndex, 0, pages.Count - 1);
		string pageText = pages[currentPageIndex];

		if (pages.Count > 1 && !string.IsNullOrEmpty(pageHintFormat))
		{
			pageText += string.Format(pageHintFormat, currentPageIndex + 1, pages.Count);
		}

		signText.text = pageText;
		signText.ForceMeshUpdate();
	}

	private void StartFade(float targetAlpha)
	{
		if (tutorialCanvasGroup == null) return;

		if (fadeCoroutine != null)
		{
			StopCoroutine(fadeCoroutine);
		}

		fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
	}

	private IEnumerator FadeRoutine(float targetAlpha)
	{
		while (!Mathf.Approximately(tutorialCanvasGroup.alpha, targetAlpha))
		{
			tutorialCanvasGroup.alpha = Mathf.MoveTowards(
				tutorialCanvasGroup.alpha,
				targetAlpha,
				fadeSpeed * Time.deltaTime
			);

			yield return null;
		}

		tutorialCanvasGroup.alpha = targetAlpha;
	}
}
