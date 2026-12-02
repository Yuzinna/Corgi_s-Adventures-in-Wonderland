using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 엔딩 컷씬(씬 World/MainMenu/Menu_Epilogue, progress.md 3-95장). 허브 꼭대기 문(Door_ToFinal)을 지나 화면이 검어지면 온다.
/// 프롤로그(<see cref="PrologueDirector"/>)의 짝으로, 꿈에서 깨어나 프롤로그의 그 방에서 아침을 맞는다:
/// 1. 원래 색으로 돌아온 원더랜드(메인 메뉴와 같은 구도, 친구들도 모두 제자리)에서 슬라임이 환하게 빛나며 꿈에서 깨어난다(빛).
/// 2. 아침의 코기 방(프롤로그의 같은 방, 햇살): 코기가 눈을 뜨고 일어나 뛰고, 곁의 슬라임 공이 아주 잠깐 파랗게 반짝인다.
/// 3. 검은 화면에 "Thank you for Playing!"이 아래에서 올라와 가운데에 멈췄다가 사라지고 → 메인 메뉴(<see cref="nextScene"/>).
/// 건너뛰기(길게 누르기)는 이야기를 건너뛰어 마지막 글로 가고, 마지막 글에서 다시 길게 누르면 메인 메뉴로 간다. 넘기기는 마지막 글을 바로 가운데로 올린다.
/// 배치는 메뉴 Tools/Corgi/Menu/Build Epilogue Scene(EpilogueSetup)이 만든다. 글은 인스펙터의 Lines와 Thanks Message에서 고친다.
/// </summary>
public class EpilogueDirector : StorybookDirector
{
	[Header("글 (차례대로: 깨어남, 아침, 장난감, 슬라임)")]
	[SerializeField, TextArea(2, 4)] private string[] lines =
	{
		"이제, 꿈에서 깨어날 시간이었다.",
		"눈을 뜨니 아침이었다.",
		"장난감 친구들은 모두 그 자리에 있었다.",
		"그리고 곁의 슬라임 공이, 아주 잠깐 파랗게 반짝였다.",
	};

	[Header("꿈")]
	[Tooltip("화면이 밝아진 뒤 슬라임이 빛나기 시작할 때까지 원더랜드를 보여 주는 시간(초).")]
	[SerializeField, Min(0f)] private float dreamHoldSeconds = 0.8f;

	[Header("아침 방")]
	[Tooltip("방의 코기(처음에는 Sleep Frames로 잠들어 있다).")]
	[SerializeField] private Image roomCorgi;
	[SerializeField] private Sprite[] sleepFrames;
	[Tooltip("누운 채 눈을 뜬 그림(잠든 그림과 크기가 같다).")]
	[SerializeField] private Sprite wakeSprite;
	[Tooltip("일어선 코기(게임 속 서 있는 그림). 일어나면 이것으로 움직인다.")]
	[SerializeField] private Sprite[] standFrames;

	[Header("마지막 글")]
	[SerializeField] private TMP_Text thanksText;
	[SerializeField] private string thanksMessage = "Thank you for Playing!";
	[Tooltip("화면 아래에서 가운데까지 올라오는 시간(초).")]
	[SerializeField, Min(0.1f)] private float thanksScrollSeconds = 4.5f;
	[Tooltip("가운데에 머무는 시간(초). 넘기기를 누르면 바로 사라진다.")]
	[SerializeField, Min(0f)] private float thanksHoldSeconds = 4f;
	[SerializeField, Min(0.1f)] private float thanksFadeSeconds = 1.8f;

	[Header("곡")]
	[SerializeField] private AudioClip endingBgm;

	[Header("다음")]
	[Tooltip("끝나면 갈 씬(탐험형 메인 메뉴).")]
	[SerializeField] private string nextScene = SceneTransitionManager.TitleSceneName;

	private Coroutine _story;
	private bool _inThanks;

	protected override string[] Lines => lines;

	private void Start()
	{
		InitStorybook();

		// 꿈: 허브에서 막 되찾은 원래 색 그대로, 틈은 닫혀 있고 친구들은 모두 제자리에 있다.
		SetActive(roomScene, false);
		SetActive(dreamScene, true);
		CurrentGrey = 0f;
		foreach (RectTransform rift in rifts)
		{
			if (rift != null)
			{
				rift.gameObject.SetActive(false);
			}
		}

		SetAlpha(dreamSlimeGlow, 0.6f);

		// 방: 코기는 잠들어 있고 슬라임 공은 그냥 장난감이다.
		SetAlpha(roomSlimeGlow, 0f);
		if (roomCorgi != null && sleepFrames != null && sleepFrames.Length > 0)
		{
			roomCorgi.sprite = sleepFrames[0];
		}

		if (thanksText != null)
		{
			thanksText.text = thanksMessage;
			thanksText.alpha = 0f;
		}

		// 허브에서 곡을 줄여 끈 채로 오므로 바로 튼다(씬을 불러올 때 BgmManager가 메뉴 곡을 틀어도 같은 프레임에 바뀐다).
		PlayBgm(endingBgm, 0f);
		Push();
		_story = StartCoroutine(Story());
	}

	// --- 이야기 -------------------------------------------------------------------------------------------------------------------

	private IEnumerator Story()
	{
		// 1. 꿈에서 깨어남
		Coroutine glint = StartCoroutine(Glint());
		yield return Fade(blackout, 1f, 0f, 2f);
		yield return WaitUnscaled(dreamHoldSeconds);
		StopCoroutine(glint);
		StartCoroutine(SlimeShines(2.4f));
		yield return Say(0, false);
		StartCoroutine(FadeGroup(narrationGroup, 1f, 0f, 0.6f));
		yield return Fade(flash, 0f, 1f, 1.4f);
		SetActive(dreamScene, false);
		SetActive(roomScene, true);
		yield return WaitUnscaled(0.3f);
		yield return Fade(flash, 1f, 0f, 1.8f);

		// 2. 아침
		Coroutine wake = StartCoroutine(WakeUp());
		yield return Say(1);
		yield return wake;
		yield return Say(2);
		StartCoroutine(SlimeWinks());
		yield return Say(3);

		// 3. 마지막 글
		yield return Thanks(1.8f);
		Finish();
	}

	/// <summary>꿈속 슬라임이 점점 환하게 빛나며 빛이 커진다(이어서 화면이 빛으로 덮인다).</summary>
	private IEnumerator SlimeShines(float seconds)
	{
		if (dreamSlimeGlow == null)
		{
			yield break;
		}

		float from = dreamSlimeGlow.color.a;
		RectTransform rect = dreamSlimeGlow.rectTransform;
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			SetAlpha(dreamSlimeGlow, Mathf.Lerp(from, 1f, t));
			rect.localScale = Vector3.one * Mathf.Lerp(1f, 2.6f, t * t);
			yield return null;
		}
	}

	/// <summary>잠든 코기가 눈을 뜨고, 한 번 깜빡이고, 일어서서 두 번 뛴다.</summary>
	private IEnumerator WakeUp()
	{
		if (roomCorgi == null)
		{
			yield break;
		}

		UISpriteAnimator animator = roomCorgi.GetComponent<UISpriteAnimator>();
		yield return WaitUnscaled(1.4f);
		if (animator != null)
		{
			animator.enabled = false;
		}

		Sprite shut = sleepFrames != null && sleepFrames.Length > 0 ? sleepFrames[0] : roomCorgi.sprite;
		SetSpriteKeepFeet(roomCorgi, wakeSprite);
		yield return WaitUnscaled(0.7f);
		SetSpriteKeepFeet(roomCorgi, shut);
		yield return WaitUnscaled(0.14f);
		SetSpriteKeepFeet(roomCorgi, wakeSprite);
		yield return WaitUnscaled(0.8f);

		if (standFrames == null || standFrames.Length == 0)
		{
			yield break;
		}

		SetSpriteKeepFeet(roomCorgi, standFrames[0]);
		if (animator != null)
		{
			animator.Configure(standFrames, 6f, 1.2f);
			animator.enabled = true;
		}

		yield return WaitUnscaled(0.5f);
		yield return Hop(roomCorgi, corgiJumpSprite, 2, 6f);
	}

	/// <summary>그림을 바꾸며 크기를 그림에 맞추고 가로 가운데와 아랫변(발)은 그대로 둔다.</summary>
	private static void SetSpriteKeepFeet(Image image, Sprite sprite)
	{
		if (image == null || sprite == null)
		{
			return;
		}

		RectTransform rect = image.rectTransform;
		Vector2 size = new Vector2(sprite.rect.width, sprite.rect.height) * ArtPixel;
		float bottom = rect.anchoredPosition.y - rect.sizeDelta.y * rect.pivot.y;
		rect.sizeDelta = size;
		rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, bottom + size.y * rect.pivot.y);
		image.sprite = sprite;
	}

	/// <summary>슬라임 공이 두 번 파랗게 반짝이고 살짝 들썩인다(꿈이 꿈만은 아니었다는 듯).</summary>
	private IEnumerator SlimeWinks()
	{
		yield return WaitUnscaled(0.9f);
		RectTransform body = roomSlime != null ? roomSlime.rectTransform : null;
		Vector2 start = body != null ? body.anchoredPosition : Vector2.zero;
		for (int k = 0; k < 2; k++)
		{
			float elapsed = 0f;
			const float seconds = 0.8f;
			while (elapsed < seconds)
			{
				elapsed += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(elapsed / seconds);
				float pulse = Mathf.Sin(t * Mathf.PI);
				SetAlpha(roomSlimeGlow, pulse * 0.9f);
				if (roomSlimeGlow != null)
				{
					roomSlimeGlow.rectTransform.localScale = Vector3.one * (0.7f + 0.45f * pulse);
				}

				if (body != null)
				{
					body.anchoredPosition = Snap(start + Vector2.up * (pulse > 0.6f && k == 0 ? ArtPixel : 0f));
				}

				yield return null;
			}

			yield return WaitUnscaled(0.25f);
		}

		if (body != null)
		{
			body.anchoredPosition = start;
		}

		SetAlpha(roomSlimeGlow, 0f);
	}

	// --- 마지막 글 -----------------------------------------------------------------------------------------------------------------

	/// <summary>검은 화면에 마지막 글이 아래에서 올라와 가운데에 멈췄다가 사라진다.</summary>
	private IEnumerator Thanks(float blackoutSeconds)
	{
		_inThanks = true;
		ResetSkip();
		if (hint != null)
		{
			hint.enabled = false;
		}

		StartCoroutine(FadeGroup(narrationGroup, narrationGroup != null ? narrationGroup.alpha : 0f, 0f, 0.4f));
		yield return Fade(blackout, blackout != null ? blackout.color.a : 0f, 1f, blackoutSeconds);
		SetActive(roomScene, false);
		SetActive(dreamScene, false);
		if (thanksText == null)
		{
			yield break;
		}

		// 글의 윗변이 화면 아랫변에서 출발해 글 가운데가 화면 가운데에 올 때까지 올라간다(끝으로 갈수록 느리게).
		RectTransform rect = thanksText.rectTransform;
		RectTransform canvas = rect.parent as RectTransform;
		float half = canvas != null ? canvas.rect.height * 0.5f : 540f;
		float height = rect.rect.height;
		float startY = -half - height * 0.5f;
		thanksText.alpha = 1f;
		ConsumeAdvance();
		float elapsed = 0f;
		while (elapsed < thanksScrollSeconds)
		{
			if (ConsumeAdvance())
			{
				break;
			}

			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / thanksScrollSeconds);
			float eased = 1f - (1f - t) * (1f - t) * (1f - t);
			rect.anchoredPosition = new Vector2(0f, Mathf.Round(Mathf.Lerp(startY, 0f, eased)));
			yield return null;
		}

		rect.anchoredPosition = Vector2.zero;
		float end = Time.unscaledTime + thanksHoldSeconds;
		while (Time.unscaledTime < end && !ConsumeAdvance())
		{
			yield return null;
		}

		FadeOutBgm(thanksFadeSeconds + 0.6f);
		elapsed = 0f;
		while (elapsed < thanksFadeSeconds)
		{
			elapsed += Time.unscaledDeltaTime;
			thanksText.alpha = 1f - Mathf.Clamp01(elapsed / thanksFadeSeconds);
			yield return null;
		}

		thanksText.alpha = 0f;
		yield return WaitUnscaled(0.6f);
	}

	// --- 끝 ----------------------------------------------------------------------------------------------------------------------

	protected override void OnSkip()
	{
		if (Finishing)
		{
			return;
		}

		if (_inThanks)
		{
			FadeOutBgm(1f);
			Finish();
			return;
		}

		// 이야기를 멈추고(곁가지 연출까지) 마지막 글로 간다. 곡은 그대로 이어진다.
		StopAllCoroutines();
		_story = StartCoroutine(SkipToThanks());
	}

	private IEnumerator SkipToThanks()
	{
		yield return Thanks(0.6f);
		Finish();
	}

	private void Finish()
	{
		if (Finishing)
		{
			return;
		}

		Finishing = true;
		SetSkipBar(0f);
		SetAlpha(blackout, 1f);

		// 화면이 이미 검으므로 로딩 화면 없이 바로 간다(SceneTransitionManager가 메인 메뉴를 검은 화면에서 밝힌다).
		GameTime.ResetToNormal();
		SceneManager.LoadScene(nextScene);
	}
}
