using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 엔딩 크레딧: 검은 화면(<see cref="ScreenCurtain"/>, 보통 앞의 ScreenFadeOutStep이 덮어 둔다) 위로 글이 아래에서 위로 천천히 올라가고,
/// 다 올라가면 가운데에 끝 문구가 떴다가 다음 씬(기본 메인 메뉴)으로 간다(progress.md 3-84장). 앞에서 덮지 않았으면 여기서 바로 검게 덮는다.
/// 크레딧 글은 메인 메뉴의 "만든 사람들"과 같은 <c>Assets/Resources/Credits.txt</c>(<see cref="CreditsText"/>)를 읽는다. 이름은 그 파일에서 고친다.
/// "## "로 시작하는 줄은 큰 제목, "# "로 시작하는 줄은 작은 노란 제목, 빈 줄은 간격이다.
/// BGM을 정하면 크레딧이 시작할 때 틀고, 끝 문구가 사라질 때 줄인다.
/// </summary>
[AddComponentMenu("Corgi/Story/Credits Step")]
public class CreditsStep : StoryStep
{
	[Tooltip("비우면 Assets/Resources/Credits.txt(메인 메뉴의 만든 사람들과 같은 글)를 쓴다. 이 엔딩만 다른 글을 쓸 때만 채운다. \"## \"로 시작하면 큰 제목, \"# \"로 시작하면 작은 노란 제목, 빈 줄은 간격.")]
	[TextArea(4, 40)]
	[SerializeField] private string credits = string.Empty;

	[Tooltip("글자 크기(화면 1080 기준).")]
	[SerializeField, Min(10f)] private float fontSize = 46f;

	[Tooltip("올라가는 빠르기(화면 1080 기준 초당 픽셀).")]
	[SerializeField, Min(10f)] private float scrollSpeed = 75f;

	[Tooltip("다 올라간 뒤 가운데에 뜨는 문구.")]
	[SerializeField] private string endText = "끝";

	[SerializeField, Min(0f)] private float endFadeSeconds = 1.5f;
	[SerializeField, Min(0f)] private float endHoldSeconds = 4f;

	[Tooltip("크레딧 동안 틀 BGM. 비우면 바꾸지 않는다.")]
	[SerializeField] private AudioClip bgm;

	[SerializeField, Range(0f, 1f)] private float bgmVolume = 0.8f;

	[Tooltip("끝난 뒤 갈 씬(기본은 탐험형 메인 메뉴 Menu_Title). 비우면 이 씬에 검은 화면으로 남는다.")]
	[SerializeField] private string nextScene = SceneTransitionManager.TitleSceneName;

	public override IEnumerator Run(StoryContext context)
	{
		ScreenCurtain curtain = ScreenCurtain.Ensure();
		curtain.CoverBlack();

		if (bgm != null && BgmManager.Instance != null)
		{
			BgmManager.Instance.PlayTemporaryBgm(bgm, bgmVolume, 0f);
		}

		yield return Scroll(curtain);
		yield return ShowEnd(curtain);

		if (string.IsNullOrEmpty(nextScene))
		{
			yield break;
		}

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(nextScene);
		}
		else
		{
			GameTime.ResetToNormal();
			SceneManager.LoadScene(nextScene);
		}
	}

	private IEnumerator Scroll(ScreenCurtain curtain)
	{
		const float Width = 1400f;
		TMP_Text text = curtain.AddText("Credits", fontSize, TextAlignmentOptions.Top);
		text.lineSpacing = 25f;
		text.text = CreditsText.Format(string.IsNullOrWhiteSpace(credits) ? CreditsText.Load() : credits);

		RectTransform rect = text.rectTransform;
		rect.anchorMin = new Vector2(0.5f, 0f);
		rect.anchorMax = new Vector2(0.5f, 0f);
		rect.pivot = new Vector2(0.5f, 1f);
		float height = text.GetPreferredValues(text.text, Width, 0f).y;
		rect.sizeDelta = new Vector2(Width, height);

		// 글의 윗변이 화면 아랫변에서 출발해 글의 아랫변이 화면 윗변을 넘을 때까지 올라간다.
		float y = 0f;
		float endY = ScreenCurtain.ReferenceSize.y + height;
		while (y < endY)
		{
			y += scrollSpeed * Time.deltaTime;
			rect.anchoredPosition = new Vector2(0f, y);
			yield return null;
		}

		Destroy(text.gameObject);
	}

	private IEnumerator ShowEnd(ScreenCurtain curtain)
	{
		if (string.IsNullOrWhiteSpace(endText))
		{
			yield break;
		}

		TMP_Text text = curtain.AddText("End", fontSize * 1.6f, TextAlignmentOptions.Center);
		text.text = endText;
		RectTransform rect = text.rectTransform;
		rect.anchorMin = new Vector2(0.5f, 0.5f);
		rect.anchorMax = new Vector2(0.5f, 0.5f);
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.sizeDelta = new Vector2(1200f, 300f);
		rect.anchoredPosition = Vector2.zero;

		yield return FadeText(text, 0f, 1f, endFadeSeconds);
		yield return new WaitForSeconds(endHoldSeconds);

		if (bgm != null && BgmManager.Instance != null)
		{
			BgmManager.Instance.FadeOutBgm(Mathf.Max(0.5f, endFadeSeconds));
		}

		yield return FadeText(text, 1f, 0f, endFadeSeconds);
	}

	private static IEnumerator FadeText(TMP_Text text, float from, float to, float seconds)
	{
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.deltaTime;
			text.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds));
			yield return null;
		}

		text.alpha = to;
	}
}
