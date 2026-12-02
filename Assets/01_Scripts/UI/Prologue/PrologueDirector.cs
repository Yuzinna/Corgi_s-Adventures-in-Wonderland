using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 처음부터를 고르면 나오는 프롤로그(씬 World/MainMenu/Menu_Prologue, progress.md 3-87장). 끝나면 튜토리얼 1(<see cref="nextScene"/>)로 간다.
/// 1. 밤의 코기 방: 장난감 친구들(허브 주민과 잃어버린 주민) 곁에서 코기가 잠든다.
/// 2. 슬라임 공이 파랗게 빛나고 꿈이 열린다: 메인 메뉴와 같은 원더랜드 그림이 원래 색으로, 친구들이 살아 움직인다.
/// 3. 하늘에 심상의 틈 셋이 벌어지고 색이 틈으로 빨려 들어간다(셰이더 Corgi/UI/TitleColorReveal의 원이 틈으로 줄어든다). 친구들도 틈으로, 슬라임은 큰 나무(허브)로 날아간다.
/// 4. 잿빛 세상에 파란 빛 하나만 남는다(메인 메뉴의 처음 화면과 같은 구도). 5. 검은 화면의 마지막 글 → 튜토리얼 1.
/// 엔딩(<see cref="EpilogueDirector"/>, Menu_Epilogue)이 이것을 거꾸로 되짚는다. 글, 건너뛰기, 색 원 같은 공통 부분은 <see cref="StorybookDirector"/>.
/// 조작: 살펴보기(E)·점프·Enter·클릭으로 글을 넘기고, 키를 누르고 있으면 건너뛴다(이 씬에서 새로 누른 키만, 마우스는 넘기기만). 키 이름은 지금 키 설정을 따른다.
/// 배치는 메뉴 Tools/Corgi/Menu/Build Prologue Scene(PrologueSetup)이 만든다. 글은 인스펙터의 Lines에서 고친다.
/// </summary>
public class PrologueDirector : StorybookDirector
{
	[Header("글 (차례대로: 방, 꿈 둘, 틈 둘, 잿빛, 마지막)")]
	[SerializeField, TextArea(2, 4)] private string[] lines =
	{
		"그날 밤도 코기는 장난감 친구들 곁에서 잠이 들었다.",
		"꿈속의 원더랜드에서는 친구들도 모두 살아 움직였다.",
		"색으로 가득한 그곳에서, 코기와 친구들은 언제나 함께였다.",
		"그런데 어느 날, 하늘에 틈이 벌어졌다.",
		"색도, 친구들도 그 틈 너머로 빨려 들어가 버렸다.",
		"잿빛만 남은 세상.\n하지만 저 멀리, 작고 파란 빛 하나가 아직 꺼지지 않고 있었다.",
		"코기는 친구들을 찾아 길을 나섰다.",
	};

	[Header("꿈 훑기")]
	[Tooltip("꿈이 열릴 때 그림을 민 양(그림 칸). +80이면 왼쪽 끝(0~480칸)이 보인다.")]
	[SerializeField] private float dreamPanFrom = 80f;
	[Tooltip("훑기가 끝난 자리(그림 칸). 메인 메뉴와 같은 -30이면 110~590칸이 보인다.")]
	[SerializeField] private float dreamPanTo = -30f;
	[SerializeField, Min(0.1f)] private float dreamPanSeconds = 10f;

	[Header("잠든 코기")]
	[Tooltip("코기 머리 위에서 떠오르는 z 글자들(크기순).")]
	[SerializeField] private Image[] zLetters;
	[SerializeField] private RectTransform zOrigin;

	[Header("틈")]
	[Tooltip("슬라임이 날아가 머무는 자리(큰 나무 아래 마을).")]
	[SerializeField] private RectTransform slimeHome;
	[Tooltip("색 빠짐이 시작할 때 틈마다의 원 반지름(그림 칸). 화면에서 가장 가까운 틈까지 가장 먼 곳(약 250칸)보다 조금 크게 두면 가장자리부터 바로 회색이 번진다.")]
	[SerializeField] private float drainStartRadius = 270f;
	[SerializeField, Min(0.1f)] private float drainSeconds = 3.8f;

	[Header("곡")]
	[SerializeField] private AudioClip peacefulBgm;
	[SerializeField] private AudioClip riftBgm;

	[Header("다음")]
	[SerializeField] private string nextScene = "Meadow_Start";

	private Coroutine _story;
	private float _panOffset;

	protected override string[] Lines => lines;

	private void Start()
	{
		InitStorybook();
		_panOffset = dreamPanFrom;

		SetActive(roomScene, true);
		SetActive(dreamScene, false);
		SetAlpha(roomSlimeGlow, 0f);
		SetAlpha(dreamSlimeGlow, 0f);

		foreach (RectTransform rift in rifts)
		{
			if (rift != null)
			{
				rift.localScale = new Vector3(0f, 1f, 1f);
				rift.gameObject.SetActive(false);
			}
		}

		foreach (Image z in zLetters)
		{
			SetAlpha(z, 0f);
		}

		PlayBgm(peacefulBgm, 1.2f);
		Push();
		_story = StartCoroutine(Story());
	}

	// --- 이야기 -------------------------------------------------------------------------------------------------------------------

	private IEnumerator Story()
	{
		// 1. 방
		Coroutine zzz = StartCoroutine(Zzz());
		yield return Fade(blackout, 1f, 0f, 2.2f);
		yield return Say(0);
		yield return SlimeAwakens();
		StopCoroutine(zzz);

		// 2. 꿈
		yield return Fade(flash, 0f, 1f, 1.1f);
		SetActive(roomScene, false);
		SetActive(dreamScene, true);
		_panOffset = dreamPanFrom;
		ApplyPan();
		Coroutine pan = StartCoroutine(Pan());
		yield return Fade(flash, 1f, 0f, 1.4f);
		yield return Say(1);
		yield return Say(2);
		yield return pan;

		// 3. 틈
		PlayBgm(riftBgm, 0.6f);
		StartCoroutine(Shake(0.8f, 1f));
		yield return OpenRifts();
		yield return Say(3, false);
		Coroutine drain = StartCoroutine(Drain());
		StartCoroutine(PullFriends());
		StartCoroutine(SlimeFlees());
		yield return Say(4);
		yield return drain;
		yield return CloseRifts();

		// 4. 잿빛
		StartCoroutine(Glint());
		yield return Say(5);

		// 5. 끝
		FadeOutBgm(2.4f);
		yield return Fade(blackout, 0f, 1f, 1.8f);
		CentreNarration();
		yield return Say(6);
		Finish();
	}

	private IEnumerator Zzz()
	{
		if (zLetters == null || zLetters.Length == 0 || zOrigin == null)
		{
			yield break;
		}

		int next = 0;
		while (true)
		{
			StartCoroutine(FloatZ(zLetters[next % zLetters.Length]));
			next++;
			yield return WaitUnscaled(0.85f);
		}
	}

	private IEnumerator FloatZ(Image z)
	{
		if (z == null)
		{
			yield break;
		}

		RectTransform rect = z.rectTransform;
		Vector2 start = zOrigin.anchoredPosition;
		float seconds = 2.4f;
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = elapsed / seconds;
			float x = start.x + t * 22f * ArtPixel + Mathf.Sin(t * 6f) * 2f * ArtPixel;
			float y = start.y + t * 26f * ArtPixel;
			rect.anchoredPosition = Snap(new Vector2(x, y));
			SetAlpha(z, Mathf.Sin(t * Mathf.PI));
			yield return null;
		}

		SetAlpha(z, 0f);
	}

	private IEnumerator SlimeAwakens()
	{
		if (roomSlime == null)
		{
			yield break;
		}

		UISpriteAnimator animator = roomSlime.GetComponent<UISpriteAnimator>();
		if (animator == null && slimeIdleFrames != null && slimeIdleFrames.Length > 0)
		{
			animator = roomSlime.gameObject.AddComponent<UISpriteAnimator>();
			animator.Configure(slimeIdleFrames, 8f, 0.2f);
		}

		Color from = roomSlime.color;
		float seconds = 2.6f;
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			roomSlime.color = Color.Lerp(from, Color.white, Mathf.Clamp01(t * 2f));
			float pulse = 0.55f + 0.45f * Mathf.Sin(elapsed * 7f);
			SetAlpha(roomSlimeGlow, Mathf.Clamp01(t * 1.6f) * pulse);
			if (roomSlimeGlow != null)
			{
				roomSlimeGlow.rectTransform.localScale = Vector3.one * (0.85f + 0.5f * t);
			}

			yield return null;
		}
	}

	private IEnumerator Pan()
	{
		float elapsed = 0f;
		while (elapsed < dreamPanSeconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / dreamPanSeconds);
			float eased = t * t * (3f - 2f * t);
			_panOffset = Mathf.Lerp(dreamPanFrom, dreamPanTo, eased);
			ApplyPan();
			yield return null;
		}

		_panOffset = dreamPanTo;
		ApplyPan();
	}

	private void ApplyPan()
	{
		if (dreamArt == null)
		{
			return;
		}

		// 그림 한 칸 단위로 움직여 도트가 흔들리지 않게 한다.
		Vector2 position = dreamArt.anchoredPosition;
		position.x = Mathf.Round(_panOffset) * ArtPixel;
		dreamArt.anchoredPosition = position;
		if (shakeTarget == dreamArt)
		{
			ShakeBase = position;
		}
	}

	private IEnumerator OpenRifts()
	{
		for (int i = 0; i < rifts.Length; i++)
		{
			if (rifts[i] == null)
			{
				continue;
			}

			rifts[i].gameObject.SetActive(true);
			StartCoroutine(ScaleX(rifts[i], 0f, 1f, 0.45f));
			yield return WaitUnscaled(0.38f);
		}

		yield return WaitUnscaled(0.3f);
	}

	private IEnumerator CloseRifts()
	{
		for (int i = rifts.Length - 1; i >= 0; i--)
		{
			if (rifts[i] != null)
			{
				StartCoroutine(ScaleX(rifts[i], 1f, 0f, 0.35f));
			}

			yield return WaitUnscaled(0.18f);
		}

		yield return WaitUnscaled(0.4f);
		foreach (RectTransform rift in rifts)
		{
			if (rift != null)
			{
				rift.gameObject.SetActive(false);
			}
		}
	}

	/// <summary>회색을 켜고, 화면을 덮는 큰 원들(틈 가운데)을 0으로 줄인다: 색이 틈으로 빨려 들어가는 것처럼 보인다.</summary>
	private IEnumerator Drain()
	{
		CurrentGrey = grey;
		int count = Mathf.Min(RevealCount, rifts.Length);
		for (int i = 0; i < count; i++)
		{
			Radius[i] = drainStartRadius;
		}

		float elapsed = 0f;
		while (elapsed < drainSeconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / drainSeconds);
			for (int i = 0; i < count; i++)
			{
				// 틈마다 조금씩 늦게 시작해 한꺼번에 빠지지 않게 한다. 거의 고르게 줄어들어 회색이 가장자리부터 틈으로 번져 간다.
				float local = Mathf.Clamp01(t * 1.12f - i * 0.04f);
				Radius[i] = drainStartRadius * (1f - local * local * (3f - 2f * local) * 0.35f - local * 0.65f);
			}

			yield return null;
		}

		for (int i = 0; i < RevealCount; i++)
		{
			Radius[i] = 0f;
		}
	}

	private IEnumerator PullFriends()
	{
		if (corgi != null && corgiJumpSprite != null)
		{
			StartCoroutine(Hop(corgi, corgiJumpSprite, 2, 7f));
		}

		for (int i = 0; i < friends.Length; i++)
		{
			RectTransform friend = friends[i];
			if (friend == null)
			{
				continue;
			}

			int riftIndex = friendRift != null && i < friendRift.Length ? Mathf.Clamp(friendRift[i], 0, rifts.Length - 1) : i % rifts.Length;
			StartCoroutine(Fly(friend, rifts[riftIndex], 1.5f, true));
			yield return WaitUnscaled(0.16f);
		}
	}

	private IEnumerator SlimeFlees()
	{
		if (dreamSlime == null || slimeHome == null)
		{
			yield break;
		}

		yield return WaitUnscaled(0.9f);
		StartCoroutine(Fade(dreamSlimeGlow, 0f, 0.8f, 0.6f));
		yield return Fly(dreamSlime, slimeHome, 2.2f, false);
	}

	// --- 끝 ----------------------------------------------------------------------------------------------------------------------

	protected override void OnSkip()
	{
		if (Finishing)
		{
			return;
		}

		StartCoroutine(SkipRoutine());
	}

	private IEnumerator SkipRoutine()
	{
		Finishing = true;
		if (_story != null)
		{
			StopCoroutine(_story);
		}

		SetSkipBar(1f);
		FadeOutBgm(1f);
		float from = blackout != null ? blackout.color.a : 0f;
		StartCoroutine(FadeGroup(narrationGroup, narrationGroup != null ? narrationGroup.alpha : 0f, 0f, 0.3f));
		yield return Fade(blackout, from, 1f, 0.6f);
		Finish();
	}

	private void Finish()
	{
		Finishing = true;
		SetSkipBar(0f);
		if (BgmManager.Instance != null)
		{
			BgmManager.Instance.CrossFadeToSceneBgm(nextScene, 1.5f);
		}

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadRoom(nextScene, null, 0.4f);
		}
		else
		{
			GameSession.IsExploration = true;
			GameSession.PendingEntranceId = null;
			SceneManager.LoadScene(nextScene);
		}
	}
}
