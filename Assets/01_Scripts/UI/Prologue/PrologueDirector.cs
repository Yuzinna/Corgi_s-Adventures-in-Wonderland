using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 처음부터를 고르면 나오는 프롤로그(씬 World/MainMenu/Menu_Prologue, progress.md 3-87장). 끝나면 튜토리얼 1(<see cref="nextScene"/>)로 간다.
/// 1. 밤의 코기 방: 장난감 친구들(허브 주민과 잃어버린 주민) 곁에서 코기가 잠든다.
/// 2. 슬라임 공이 파랗게 빛나고 꿈이 열린다: 메인 메뉴와 같은 원더랜드 그림이 원래 색으로, 친구들이 살아 움직인다.
/// 3. 하늘에 심상의 틈 셋이 벌어지고 색이 틈으로 빨려 들어간다(셰이더 Corgi/UI/TitleColorReveal의 원이 틈으로 줄어든다). 친구들도 틈으로, 슬라임은 큰 나무(허브)로 날아간다.
/// 4. 잿빛 세상에 파란 빛 하나만 남는다(메인 메뉴의 처음 화면과 같은 구도). 5. 검은 화면의 마지막 글 → 튜토리얼 1.
/// 그림 한 칸 = 캔버스 4단위(메인 메뉴와 같다). 시간은 모두 unscaled라 일시정지와 상관없다.
/// 조작: 살펴보기(E)·점프·Enter·클릭으로 글을 넘기고, 키를 누르고 있으면 건너뛴다(이 씬에서 새로 누른 키만, 마우스는 넘기기만). 키 이름은 지금 키 설정을 따른다.
/// 배치는 메뉴 Tools/Corgi/Menu/Build Prologue Scene(PrologueSetup)이 만든다. 글은 인스펙터의 Lines에서 고친다.
/// </summary>
public class PrologueDirector : MonoBehaviour
{
	private const int RevealCount = 5;
	private const float ArtPixel = 4f;

	private static readonly int GreyId = Shader.PropertyToID("_TitleGrey");
	private static readonly int PixelId = Shader.PropertyToID("_TitlePixel");
	private static readonly int EdgeStepsId = Shader.PropertyToID("_TitleEdgeSteps");
	private static readonly int[] RevealIds =
	{
		Shader.PropertyToID("_TitleReveal0"),
		Shader.PropertyToID("_TitleReveal1"),
		Shader.PropertyToID("_TitleReveal2"),
		Shader.PropertyToID("_TitleReveal3"),
		Shader.PropertyToID("_TitleReveal4"),
	};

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

	[SerializeField, Min(1f)] private float charsPerSecond = 24f;
	[Tooltip("글이 다 나온 뒤 기다리는 시간 = 이 값 + 글자 수 x Seconds Per Char(초). 넘기기를 누르면 바로 다음으로.")]
	[SerializeField, Min(0f)] private float holdBase = 1.6f;
	[SerializeField, Min(0f)] private float secondsPerChar = 0.05f;
	[SerializeField] private TMP_Text narration;
	[SerializeField] private CanvasGroup narrationGroup;
	[Tooltip("글 뒤의 어두운 띠. 마지막 글(검은 화면)에서는 감춘다.")]
	[SerializeField] private Graphic narrationBand;
	[Tooltip("마지막 글 칸의 아래 높이(캔버스 아래에서). 칸 높이가 160이라 460이면 글이 화면 가운데에 온다.")]
	[SerializeField] private float finalLineY = 460f;
	[Tooltip("오른쪽 아래의 조작 안내. {Interact}는 지금 키 이름으로 바뀐다.")]
	[SerializeField] private TMP_Text hint;
	[SerializeField] private string hintFormat = "{Interact} 다음   ·   길게 누르면 건너뛰기";
	[Tooltip("건너뛰기를 누르고 있는 동안 차는 막대.")]
	[SerializeField] private RectTransform skipBar;
	[SerializeField, Min(10f)] private float skipBarWidth = 220f;

	[Header("장면")]
	[SerializeField] private GameObject roomScene;
	[SerializeField] private GameObject dreamScene;
	[Tooltip("꿈 장면의 640 x 270 그림 층들의 부모. 가로로 움직여 세상을 훑는다.")]
	[SerializeField] private RectTransform dreamArt;
	[Tooltip("꿈이 열릴 때 그림을 민 양(그림 칸). +80이면 왼쪽 끝(0~480칸)이 보인다.")]
	[SerializeField] private float dreamPanFrom = 80f;
	[Tooltip("훑기가 끝난 자리(그림 칸). 메인 메뉴와 같은 -30이면 110~590칸이 보인다.")]
	[SerializeField] private float dreamPanTo = -30f;
	[SerializeField, Min(0.1f)] private float dreamPanSeconds = 10f;
	[SerializeField] private RawImage[] cloudLayers;
	[SerializeField] private float cloudSpeed = 0.005f;

	[Header("방")]
	[SerializeField] private Image roomSlime;
	[SerializeField] private Image roomSlimeGlow;
	[SerializeField] private Sprite[] slimeIdleFrames;
	[Tooltip("코기 머리 위에서 떠오르는 z 글자들(크기순).")]
	[SerializeField] private Image[] zLetters;
	[SerializeField] private RectTransform zOrigin;

	[Header("꿈")]
	[SerializeField] private Image corgi;
	[SerializeField] private Sprite corgiJumpSprite;
	[Tooltip("꿈속 슬라임 묶음(자식: 빛, 슬라임). 묶음째 큰 나무로 날아간다.")]
	[SerializeField] private RectTransform dreamSlime;
	[SerializeField] private Image dreamSlimeGlow;
	[Tooltip("슬라임이 날아가 머무는 자리(큰 나무 아래 마을).")]
	[SerializeField] private RectTransform slimeHome;
	[Tooltip("틈으로 빨려 가는 친구들. Friend Rift의 같은 칸이 갈 틈 번호다.")]
	[SerializeField] private RectTransform[] friends;
	[SerializeField] private int[] friendRift;
	[Tooltip("하늘의 틈(초원, 동굴, 분홍 산맥 위). 색이 이 가운데로 빨려 들어간다.")]
	[SerializeField] private RectTransform[] rifts;
	[Tooltip("색 빠짐이 시작할 때 틈마다의 원 반지름(그림 칸). 화면에서 가장 가까운 틈까지 가장 먼 곳(약 250칸)보다 조금 크게 두면 가장자리부터 바로 회색이 번진다.")]
	[SerializeField] private float drainStartRadius = 270f;
	[SerializeField, Min(0.1f)] private float drainSeconds = 3.8f;
	[SerializeField, Range(0f, 1f)] private float grey = 0.9f;
	[SerializeField, Min(0f)] private float edgeSoftness = 9f;
	[SerializeField, Min(0f)] private float edgeSteps = 3f;

	[Header("화면")]
	[Tooltip("검은 막(처음과 끝).")]
	[SerializeField] private Image blackout;
	[Tooltip("꿈이 열릴 때의 파란 빛.")]
	[SerializeField] private Image flash;
	[Tooltip("틈이 벌어질 때 흔들 것(꿈 그림).")]
	[SerializeField] private RectTransform shakeTarget;

	[Header("소리")]
	[SerializeField] private AudioClip peacefulBgm;
	[SerializeField] private AudioClip riftBgm;
	[SerializeField, Range(0f, 1f)] private float bgmVolume = 0.7f;

	[Header("다음")]
	[SerializeField] private string nextScene = "Meadow_Start";
	[SerializeField, Min(0.2f)] private float holdToSkipSeconds = 1.2f;
	[SerializeField] private InputSystemUIInputModule uiInputModule;

	private readonly float[] _radius = new float[RevealCount];
	private float _currentGrey;
	private bool _advance;
	private bool _finishing;
	private float _skipHeld;
	private bool _skipArmed;
	private Coroutine _story;
	private Vector2 _shakeBase;
	private float _panOffset;

	private void Start()
	{
		GameTime.ResetToNormal();
		_currentGrey = 0f;
		_panOffset = dreamPanFrom;
		if (shakeTarget != null)
		{
			_shakeBase = shakeTarget.anchoredPosition;
		}

		SetActive(roomScene, true);
		SetActive(dreamScene, false);
		SetAlpha(blackout, 1f);
		SetAlpha(flash, 0f);
		SetAlpha(roomSlimeGlow, 0f);
		SetAlpha(dreamSlimeGlow, 0f);
		if (narrationGroup != null)
		{
			narrationGroup.alpha = 0f;
		}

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

		if (hint != null)
		{
			hint.text = InputBindings.FormatKeys(hintFormat);
		}

		SetSkipBar(0f);
		PlayBgm(peacefulBgm, 1.2f);
		Push();
		_story = StartCoroutine(Story());
	}

	private void OnDestroy()
	{
		// 메인 메뉴가 같은 전역 값을 쓰므로 비운다.
		Shader.SetGlobalFloat(GreyId, 0f);
		for (int i = 0; i < RevealCount; i++)
		{
			Shader.SetGlobalVector(RevealIds[i], Vector4.zero);
		}
	}

	// --- 입력 ---------------------------------------------------------------------------------------------------------------------

	private void Update()
	{
		ReadInput();
		ScrollClouds();
		Push();
	}

	private void ReadInput()
	{
		if (_finishing)
		{
			return;
		}

		InputActionAsset asset = InputBindings.CurrentAsset;
		InputAction interact = InputBindings.FindAction(asset, "Interact");
		InputAction jump = InputBindings.FindAction(asset, "Jump");
		InputAction submit = uiInputModule != null && uiInputModule.submit != null ? uiInputModule.submit.action : null;
		InputAction click = uiInputModule != null && uiInputModule.leftClick != null ? uiInputModule.leftClick.action : null;

		bool keyPressed = Pressed(interact) || Pressed(jump) || Pressed(submit);
		if (keyPressed || Pressed(click))
		{
			_advance = true;
		}

		// 건너뛰기는 이 씬에서 새로 누른 키를 누르고 있을 때만 센다. 메뉴에서 누른 채 넘어온 키나
		// 눌린 채로 읽히는 마우스 버튼(에디터에서 창 포커스가 바뀔 때)은 세지 않는다.
		bool held = Held(interact) || Held(jump) || Held(submit);
		if (!held)
		{
			_skipArmed = false;
		}
		else if (keyPressed)
		{
			_skipArmed = true;
		}

		_skipHeld = held && _skipArmed ? _skipHeld + Time.unscaledDeltaTime : 0f;
		SetSkipBar(Mathf.Clamp01((_skipHeld - 0.25f) / Mathf.Max(0.01f, holdToSkipSeconds - 0.25f)));
		if (_skipHeld >= holdToSkipSeconds)
		{
			Skip();
		}
	}

	private static bool Pressed(InputAction action)
	{
		return action != null && action.enabled && action.WasPressedThisFrame();
	}

	private static bool Held(InputAction action)
	{
		return action != null && action.enabled && action.IsPressed();
	}

	private bool ConsumeAdvance()
	{
		bool value = _advance;
		_advance = false;
		return value;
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

	/// <summary>한 줄을 타자기처럼 쓰고 기다린 뒤 지운다. fadeOut이 false면 지우지 않고 바로 넘어간다(다음 연출과 겹칠 때).</summary>
	private IEnumerator Say(int index, bool fadeOut = true)
	{
		if (narration == null || lines == null || index >= lines.Length)
		{
			yield break;
		}

		string text = InputBindings.FormatKeys(lines[index] ?? string.Empty);
		narration.text = text;
		narration.maxVisibleCharacters = 0;
		narration.ForceMeshUpdate();
		int total = narration.textInfo.characterCount;
		ConsumeAdvance();
		yield return FadeGroup(narrationGroup, narrationGroup != null ? narrationGroup.alpha : 0f, 1f, 0.25f);

		float shown = 0f;
		while (shown < total)
		{
			if (ConsumeAdvance())
			{
				break;
			}

			shown += charsPerSecond * Time.unscaledDeltaTime;
			narration.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
			yield return null;
		}

		narration.maxVisibleCharacters = total;
		float hold = holdBase + total * secondsPerChar;
		float end = Time.unscaledTime + hold;
		while (Time.unscaledTime < end && !ConsumeAdvance())
		{
			yield return null;
		}

		if (fadeOut)
		{
			yield return FadeGroup(narrationGroup, 1f, 0f, 0.35f);
		}
	}

	/// <summary>마지막 글은 검은 화면 가운데에 띠 없이 놓는다.</summary>
	private void CentreNarration()
	{
		if (narrationBand != null)
		{
			narrationBand.enabled = false;
		}

		if (narration != null)
		{
			RectTransform rect = narration.rectTransform;
			rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, finalLineY);
			narration.alignment = TextAlignmentOptions.Center;
		}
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
			_shakeBase = position;
		}
	}

	private IEnumerator Shake(float seconds, float amount)
	{
		if (shakeTarget == null)
		{
			yield break;
		}

		float end = Time.unscaledTime + seconds;
		while (Time.unscaledTime < end)
		{
			float k = (end - Time.unscaledTime) / seconds;
			Vector2 offset = new Vector2(Random.Range(-1, 2), Random.Range(-1, 2)) * amount * ArtPixel * Mathf.Ceil(k * 2f);
			shakeTarget.anchoredPosition = _shakeBase + offset;
			yield return WaitUnscaled(0.04f);
		}

		shakeTarget.anchoredPosition = _shakeBase;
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

	private static IEnumerator ScaleX(RectTransform target, float from, float to, float seconds)
	{
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			float eased = from < to ? 1f - (1f - t) * (1f - t) : t * t;
			target.localScale = new Vector3(Mathf.Lerp(from, to, eased), 1f, 1f);
			yield return null;
		}

		target.localScale = new Vector3(to, 1f, 1f);
	}

	/// <summary>회색을 켜고, 화면을 덮는 큰 원들(틈 가운데)을 0으로 줄인다: 색이 틈으로 빨려 들어가는 것처럼 보인다.</summary>
	private IEnumerator Drain()
	{
		_currentGrey = grey;
		int count = Mathf.Min(RevealCount, rifts.Length);
		for (int i = 0; i < count; i++)
		{
			_radius[i] = drainStartRadius;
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
				_radius[i] = drainStartRadius * (1f - local * local * (3f - 2f * local) * 0.35f - local * 0.65f);
			}

			yield return null;
		}

		for (int i = 0; i < RevealCount; i++)
		{
			_radius[i] = 0f;
		}
	}

	private IEnumerator PullFriends()
	{
		if (corgi != null && corgiJumpSprite != null)
		{
			StartCoroutine(CorgiStartles());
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

	/// <summary>target에서 들썩인 뒤 활처럼 휘어 goal로 날아간다. vanish면 작아지며 사라진다.</summary>
	private IEnumerator Fly(RectTransform target, RectTransform goal, float seconds, bool vanish)
	{
		if (target == null || goal == null)
		{
			yield break;
		}

		Vector2 start = target.anchoredPosition;
		Vector3 baseScale = target.localScale;

		// 제자리에서 두어 번 들썩인다.
		for (int k = 0; k < 3; k++)
		{
			target.anchoredPosition = start + Vector2.up * ArtPixel * (k % 2 == 0 ? 2f : 0f);
			yield return WaitUnscaled(0.09f);
		}

		Vector2 end = LocalPositionOf(goal, target.parent as RectTransform);
		Vector2 control = new Vector2((start.x + end.x) * 0.5f, Mathf.Max(start.y, end.y) + 40f * ArtPixel);
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			float eased = t * t * (3f - 2f * t);
			Vector2 a = Vector2.Lerp(start, control, eased);
			Vector2 b = Vector2.Lerp(control, end, eased);
			Vector2 p = Vector2.Lerp(a, b, eased);
			p.x += Mathf.Sin(t * 18f) * ArtPixel * (1f - t);
			target.anchoredPosition = Snap(p);
			if (vanish)
			{
				float s = Mathf.Lerp(1f, 0.2f, Mathf.Clamp01((t - 0.35f) / 0.65f));
				target.localScale = new Vector3(baseScale.x * s, baseScale.y * s, 1f);
			}

			yield return null;
		}

		target.anchoredPosition = Snap(end);
		if (vanish)
		{
			target.gameObject.SetActive(false);
		}
	}

	private IEnumerator CorgiStartles()
	{
		UISpriteAnimator animator = corgi.GetComponent<UISpriteAnimator>();
		Sprite idle = corgi.sprite;
		RectTransform rect = corgi.rectTransform;
		Vector2 start = rect.anchoredPosition;
		for (int hop = 0; hop < 2; hop++)
		{
			if (animator != null)
			{
				animator.enabled = false;
			}

			corgi.sprite = corgiJumpSprite;
			float elapsed = 0f;
			const float seconds = 0.45f;
			while (elapsed < seconds)
			{
				elapsed += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(elapsed / seconds);
				rect.anchoredPosition = Snap(start + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 7f * ArtPixel));
				yield return null;
			}

			rect.anchoredPosition = start;
			corgi.sprite = idle;
			if (animator != null)
			{
				animator.enabled = true;
			}

			yield return WaitUnscaled(0.35f);
		}
	}

	private IEnumerator Glint()
	{
		if (dreamSlimeGlow == null)
		{
			yield break;
		}

		float start = dreamSlimeGlow.color.a;
		float elapsed = 0f;
		while (true)
		{
			elapsed += Time.unscaledDeltaTime;
			float blend = Mathf.Clamp01(elapsed / 1.2f);
			SetAlpha(dreamSlimeGlow, Mathf.Lerp(start, 0.6f + 0.35f * Mathf.Sin(elapsed * 3.2f), blend));
			yield return null;
		}
	}

	// --- 끝 ----------------------------------------------------------------------------------------------------------------------

	private void Skip()
	{
		if (_finishing)
		{
			return;
		}

		StartCoroutine(SkipRoutine());
	}

	private IEnumerator SkipRoutine()
	{
		_finishing = true;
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
		_finishing = true;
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

	// --- 도우미 -------------------------------------------------------------------------------------------------------------------

	private void ScrollClouds()
	{
		if (cloudLayers == null || dreamScene == null || !dreamScene.activeInHierarchy)
		{
			return;
		}

		foreach (RawImage layer in cloudLayers)
		{
			if (layer == null)
			{
				continue;
			}

			Rect uv = layer.uvRect;
			uv.x = Mathf.Repeat(Time.unscaledTime * cloudSpeed, 1f);
			layer.uvRect = uv;
		}
	}

	/// <summary>회색과 원을 셰이더 전역 값으로 넘긴다(화면 픽셀 단위, TitleBackdrop과 같은 방식).</summary>
	private void Push()
	{
		float scale = dreamArt != null ? Mathf.Abs(dreamArt.lossyScale.x) : 1f;
		float artPixel = ArtPixel * scale;
		Shader.SetGlobalFloat(GreyId, _currentGrey);
		Shader.SetGlobalFloat(PixelId, artPixel);
		Shader.SetGlobalFloat(EdgeStepsId, edgeSteps);
		for (int i = 0; i < RevealCount; i++)
		{
			RectTransform point = rifts != null && i < rifts.Length ? rifts[i] : null;
			if (point == null || _radius[i] <= 0.01f)
			{
				Shader.SetGlobalVector(RevealIds[i], Vector4.zero);
				continue;
			}

			Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, point.position);
			Shader.SetGlobalVector(RevealIds[i], new Vector4(screen.x, screen.y, _radius[i] * artPixel, edgeSoftness * artPixel));
		}
	}

	private static Vector2 LocalPositionOf(RectTransform target, RectTransform space)
	{
		if (space == null)
		{
			return target.anchoredPosition;
		}

		Vector3 local = space.InverseTransformPoint(target.position);
		return new Vector2(local.x, local.y);
	}

	private static Vector2 Snap(Vector2 position)
	{
		return new Vector2(Mathf.Round(position.x / ArtPixel) * ArtPixel, Mathf.Round(position.y / ArtPixel) * ArtPixel);
	}

	private void SetSkipBar(float t)
	{
		if (skipBar == null)
		{
			return;
		}

		skipBar.sizeDelta = new Vector2(skipBarWidth * t, skipBar.sizeDelta.y);
		skipBar.gameObject.SetActive(t > 0.001f);
	}

	private void PlayBgm(AudioClip clip, float fade)
	{
		if (clip != null && BgmManager.Instance != null)
		{
			BgmManager.Instance.PlayTemporaryBgm(clip, bgmVolume, fade);
		}
	}

	private static void FadeOutBgm(float seconds)
	{
		if (BgmManager.Instance != null)
		{
			BgmManager.Instance.FadeOutBgm(seconds);
		}
	}

	private static IEnumerator Fade(Graphic graphic, float from, float to, float seconds)
	{
		if (graphic == null)
		{
			yield break;
		}

		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			SetAlpha(graphic, Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds)));
			yield return null;
		}

		SetAlpha(graphic, to);
	}

	private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float seconds)
	{
		if (group == null)
		{
			yield break;
		}

		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds));
			yield return null;
		}

		group.alpha = to;
	}

	private static IEnumerator WaitUnscaled(float seconds)
	{
		float end = Time.unscaledTime + seconds;
		while (Time.unscaledTime < end)
		{
			yield return null;
		}
	}

	private static void SetAlpha(Graphic graphic, float alpha)
	{
		if (graphic == null)
		{
			return;
		}

		Color color = graphic.color;
		color.a = alpha;
		graphic.color = color;
	}

	private static void SetActive(GameObject target, bool active)
	{
		if (target != null && target.activeSelf != active)
		{
			target.SetActive(active);
		}
	}
}
