using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 그림책처럼 넘어가는 컷씬(프롤로그 <see cref="PrologueDirector"/>, 엔딩 <see cref="EpilogueDirector"/>)의 공통 부분.
/// 화면 아래의 타자기 글(넘기기와 길게 눌러 건너뛰기), 코기 방과 원더랜드(메인 메뉴와 같은 그림) 두 장면, 원더랜드의 회색과 색 원
/// (셰이더 Corgi/UI/TitleColorReveal의 전역 값, 원의 가운데는 하늘의 틈), 검은 막과 빛, BGM, 그림 칸 단위로 움직이는 도우미를 맡는다.
/// 그림 한 칸 = 캔버스 4단위(메인 메뉴와 같다). 시간은 모두 unscaled라 일시정지와 상관없다.
/// 배치는 Tools/Corgi/Menu/Build Prologue Scene / Build Epilogue Scene(PrologueSetup, EpilogueSetup)이 같은 도우미로 만든다.
/// 필드 이름을 바꾸면 이미 만든 씬의 연결이 끊어진다(Unity는 이름으로 저장한다).
/// </summary>
public abstract class StorybookDirector : MonoBehaviour
{
	protected const int RevealCount = 5;
	protected const float ArtPixel = 4f;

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

	[Header("글 넘기기")]
	[SerializeField, Min(1f)] private float charsPerSecond = 24f;
	[Tooltip("글이 다 나온 뒤 기다리는 시간 = 이 값 + 글자 수 x Seconds Per Char(초). 넘기기를 누르면 바로 다음으로.")]
	[SerializeField, Min(0f)] private float holdBase = 1.6f;
	[SerializeField, Min(0f)] private float secondsPerChar = 0.05f;
	[SerializeField] protected TMP_Text narration;
	[SerializeField] protected CanvasGroup narrationGroup;
	[Tooltip("글 뒤의 어두운 띠. 마지막 글(검은 화면)에서는 감춘다.")]
	[SerializeField] protected Graphic narrationBand;
	[Tooltip("마지막 글 칸의 아래 높이(캔버스 아래에서). 칸 높이가 160이라 460이면 글이 화면 가운데에 온다.")]
	[SerializeField] private float finalLineY = 460f;
	[Tooltip("오른쪽 아래의 조작 안내. {Interact}는 지금 키 이름으로 바뀐다.")]
	[SerializeField] protected TMP_Text hint;
	[SerializeField] private string hintFormat = "{Interact} 다음   ·   길게 누르면 건너뛰기";
	[Tooltip("건너뛰기를 누르고 있는 동안 차는 막대.")]
	[SerializeField] private RectTransform skipBar;
	[SerializeField, Min(10f)] private float skipBarWidth = 220f;

	[Header("장면")]
	[SerializeField] protected GameObject roomScene;
	[SerializeField] protected GameObject dreamScene;
	[Tooltip("꿈 장면의 640 x 270 그림 층들의 부모.")]
	[SerializeField] protected RectTransform dreamArt;
	[SerializeField] private RawImage[] cloudLayers;
	[SerializeField] private float cloudSpeed = 0.005f;

	[Header("방")]
	[SerializeField] protected Image roomSlime;
	[SerializeField] protected Image roomSlimeGlow;
	[SerializeField] protected Sprite[] slimeIdleFrames;

	[Header("꿈")]
	[SerializeField] protected Image corgi;
	[SerializeField] protected Sprite corgiJumpSprite;
	[Tooltip("꿈속 슬라임 묶음(자식: 빛, 슬라임). 묶음째 날아간다.")]
	[SerializeField] protected RectTransform dreamSlime;
	[SerializeField] protected Image dreamSlimeGlow;
	[Tooltip("틈으로 빨려 가는(엔딩에서는 틈에서 돌아오는) 친구들. Friend Rift의 같은 칸이 그 친구의 틈 번호다.")]
	[SerializeField] protected RectTransform[] friends;
	[SerializeField] protected int[] friendRift;
	[Tooltip("하늘의 틈(초원, 동굴, 분홍 산맥 위). 색 원의 가운데다.")]
	[SerializeField] protected RectTransform[] rifts;
	[Tooltip("잿빛 세상의 회색 정도.")]
	[SerializeField, Range(0f, 1f)] protected float grey = 0.9f;
	[SerializeField, Min(0f)] private float edgeSoftness = 9f;
	[SerializeField, Min(0f)] private float edgeSteps = 3f;

	[Header("화면")]
	[Tooltip("검은 막(처음과 끝).")]
	[SerializeField] protected Image blackout;
	[Tooltip("장면이 바뀔 때의 빛.")]
	[SerializeField] protected Image flash;
	[Tooltip("흔들 것(꿈 그림).")]
	[SerializeField] protected RectTransform shakeTarget;

	[Header("소리")]
	[SerializeField, Range(0f, 1f)] private float bgmVolume = 0.7f;

	[Header("건너뛰기")]
	[SerializeField, Min(0.2f)] private float holdToSkipSeconds = 1.2f;
	[SerializeField] private InputSystemUIInputModule uiInputModule;

	/// <summary>틈마다의 색 원 반지름(그림 칸). 0이면 원이 없다.</summary>
	protected readonly float[] Radius = new float[RevealCount];

	/// <summary>지금 원더랜드에 걸린 회색(0이면 원래 색).</summary>
	protected float CurrentGrey;

	/// <summary>true면 입력(넘기기, 건너뛰기)을 받지 않는다. 다음 씬으로 가는 중.</summary>
	protected bool Finishing;

	/// <summary>흔들기가 돌아올 자리.</summary>
	protected Vector2 ShakeBase;

	private bool _advance;
	private float _skipHeld;
	private bool _skipArmed;

	/// <summary>대사(차례대로). 이야기마다 기본 글이 다르므로 각자 인스펙터 칸을 둔다.</summary>
	protected abstract string[] Lines { get; }

	/// <summary>건너뛰기 키를 다 눌렀다.</summary>
	protected abstract void OnSkip();

	/// <summary>Start에서 먼저 부른다. 검은 막으로 시작하고 글, 빛, 건너뛰기 막대를 비운다.</summary>
	protected void InitStorybook()
	{
		GameTime.ResetToNormal();
		CurrentGrey = 0f;
		if (shakeTarget != null)
		{
			ShakeBase = shakeTarget.anchoredPosition;
		}

		SetAlpha(blackout, 1f);
		SetAlpha(flash, 0f);
		if (narrationGroup != null)
		{
			narrationGroup.alpha = 0f;
		}

		if (hint != null)
		{
			hint.text = InputBindings.FormatKeys(hintFormat);
		}

		SetSkipBar(0f);
	}

	protected virtual void OnDestroy()
	{
		// 메인 메뉴가 같은 전역 값을 쓰므로 비운다.
		Shader.SetGlobalFloat(GreyId, 0f);
		for (int i = 0; i < RevealCount; i++)
		{
			Shader.SetGlobalVector(RevealIds[i], Vector4.zero);
		}
	}

	protected virtual void Update()
	{
		ReadInput();
		ScrollClouds();
		Push();
	}

	// --- 입력 ---------------------------------------------------------------------------------------------------------------------

	private void ReadInput()
	{
		if (Finishing)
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
			OnSkip();
		}
	}

	/// <summary>건너뛰기를 처음부터 다시 세게 한다(키를 놓았다가 새로 눌러야 한다).</summary>
	protected void ResetSkip()
	{
		_skipHeld = 0f;
		_skipArmed = false;
		_advance = false;
		SetSkipBar(0f);
	}

	private static bool Pressed(InputAction action)
	{
		return action != null && action.enabled && action.WasPressedThisFrame();
	}

	private static bool Held(InputAction action)
	{
		return action != null && action.enabled && action.IsPressed();
	}

	protected bool ConsumeAdvance()
	{
		bool value = _advance;
		_advance = false;
		return value;
	}

	// --- 글 ----------------------------------------------------------------------------------------------------------------------

	/// <summary>한 줄을 타자기처럼 쓰고 기다린 뒤 지운다. fadeOut이 false면 지우지 않고 바로 넘어간다(다음 연출과 겹칠 때).</summary>
	protected IEnumerator Say(int index, bool fadeOut = true)
	{
		string[] lines = Lines;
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
	protected void CentreNarration()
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

	// --- 움직임 -------------------------------------------------------------------------------------------------------------------

	protected IEnumerator Shake(float seconds, float amount)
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
			shakeTarget.anchoredPosition = ShakeBase + offset;
			yield return WaitUnscaled(0.04f);
		}

		shakeTarget.anchoredPosition = ShakeBase;
	}

	protected static IEnumerator ScaleX(RectTransform target, float from, float to, float seconds)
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

	/// <summary>제자리에서 두어 번 들썩인다(날아가기 전).</summary>
	protected static IEnumerator Bob(RectTransform target)
	{
		Vector2 start = target.anchoredPosition;
		for (int k = 0; k < 3; k++)
		{
			target.anchoredPosition = start + Vector2.up * ArtPixel * (k % 2 == 0 ? 2f : 0f);
			yield return WaitUnscaled(0.09f);
		}
	}

	/// <summary>start에서 end로 활처럼 휘어 가는 길의 t(0..1) 자리. 처음과 끝은 느리고, 처음에는 좌우로 살짝 흔들린다.</summary>
	protected static Vector2 ArcPoint(Vector2 start, Vector2 end, float t)
	{
		Vector2 control = new Vector2((start.x + end.x) * 0.5f, Mathf.Max(start.y, end.y) + 40f * ArtPixel);
		float eased = t * t * (3f - 2f * t);
		Vector2 a = Vector2.Lerp(start, control, eased);
		Vector2 b = Vector2.Lerp(control, end, eased);
		Vector2 p = Vector2.Lerp(a, b, eased);
		p.x += Mathf.Sin(t * 18f) * ArtPixel * (1f - t);
		return p;
	}

	/// <summary>target에서 들썩인 뒤 활처럼 휘어 goal로 날아간다. vanish면 작아지며 사라진다.</summary>
	protected IEnumerator Fly(RectTransform target, RectTransform goal, float seconds, bool vanish)
	{
		if (target == null || goal == null)
		{
			yield break;
		}

		Vector2 start = target.anchoredPosition;
		Vector3 baseScale = target.localScale;
		yield return Bob(target);

		Vector2 end = LocalPositionOf(goal, target.parent as RectTransform);
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			target.anchoredPosition = Snap(ArcPoint(start, end, t));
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

	/// <summary>
	/// 뛰는 그림으로 바꿔 count번 깡충 뛴다(그림을 넘기는 UISpriteAnimator는 그동안 멈춘다). 끝나면 원래 그림으로 돌아온다.
	/// </summary>
	protected static IEnumerator Hop(Image image, Sprite jumpSprite, int count, float heightArtPixels)
	{
		if (image == null)
		{
			yield break;
		}

		UISpriteAnimator animator = image.GetComponent<UISpriteAnimator>();
		Sprite idle = image.sprite;
		RectTransform rect = image.rectTransform;
		Vector2 start = rect.anchoredPosition;
		for (int hop = 0; hop < count; hop++)
		{
			if (animator != null)
			{
				animator.enabled = false;
			}

			if (jumpSprite != null)
			{
				image.sprite = jumpSprite;
			}

			float elapsed = 0f;
			const float seconds = 0.45f;
			while (elapsed < seconds)
			{
				elapsed += Time.unscaledDeltaTime;
				float t = Mathf.Clamp01(elapsed / seconds);
				rect.anchoredPosition = Snap(start + Vector2.up * (Mathf.Sin(t * Mathf.PI) * heightArtPixels * ArtPixel));
				yield return null;
			}

			rect.anchoredPosition = start;
			image.sprite = idle;
			if (animator != null)
			{
				animator.enabled = true;
			}

			yield return WaitUnscaled(0.35f);
		}
	}

	/// <summary>꿈속 슬라임의 빛이 천천히 숨 쉬듯 깜빡인다(멈출 때까지).</summary>
	protected IEnumerator Glint()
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

	// --- 화면과 소리 ---------------------------------------------------------------------------------------------------------------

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

	/// <summary>회색과 원을 셰이더 전역 값으로 넘긴다(화면 픽셀 단위, TitleBackdrop과 같은 방식). 원의 가운데는 틈(rifts)이다.</summary>
	protected void Push()
	{
		float scale = dreamArt != null ? Mathf.Abs(dreamArt.lossyScale.x) : 1f;
		float artPixel = ArtPixel * scale;
		Shader.SetGlobalFloat(GreyId, CurrentGrey);
		Shader.SetGlobalFloat(PixelId, artPixel);
		Shader.SetGlobalFloat(EdgeStepsId, edgeSteps);
		for (int i = 0; i < RevealCount; i++)
		{
			RectTransform point = rifts != null && i < rifts.Length ? rifts[i] : null;
			if (point == null || Radius[i] <= 0.01f)
			{
				Shader.SetGlobalVector(RevealIds[i], Vector4.zero);
				continue;
			}

			Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, point.position);
			Shader.SetGlobalVector(RevealIds[i], new Vector4(screen.x, screen.y, Radius[i] * artPixel, edgeSoftness * artPixel));
		}
	}

	protected void SetSkipBar(float t)
	{
		if (skipBar == null)
		{
			return;
		}

		skipBar.sizeDelta = new Vector2(skipBarWidth * t, skipBar.sizeDelta.y);
		skipBar.gameObject.SetActive(t > 0.001f);
	}

	protected void PlayBgm(AudioClip clip, float fade)
	{
		if (clip != null && BgmManager.Instance != null)
		{
			BgmManager.Instance.PlayTemporaryBgm(clip, bgmVolume, fade);
		}
	}

	protected static void FadeOutBgm(float seconds)
	{
		if (BgmManager.Instance != null)
		{
			BgmManager.Instance.FadeOutBgm(seconds);
		}
	}

	// --- 도우미 -------------------------------------------------------------------------------------------------------------------

	protected static Vector2 LocalPositionOf(RectTransform target, RectTransform space)
	{
		if (space == null)
		{
			return target.anchoredPosition;
		}

		Vector3 local = space.InverseTransformPoint(target.position);
		return new Vector2(local.x, local.y);
	}

	protected static Vector2 Snap(Vector2 position)
	{
		return new Vector2(Mathf.Round(position.x / ArtPixel) * ArtPixel, Mathf.Round(position.y / ArtPixel) * ArtPixel);
	}

	protected static IEnumerator Fade(Graphic graphic, float from, float to, float seconds)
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

	protected static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float seconds)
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

	protected static IEnumerator WaitUnscaled(float seconds)
	{
		float end = Time.unscaledTime + seconds;
		while (Time.unscaledTime < end)
		{
			yield return null;
		}
	}

	protected static void SetAlpha(Graphic graphic, float alpha)
	{
		if (graphic == null)
		{
			return;
		}

		Color color = graphic.color;
		color.a = alpha;
		graphic.color = color;
	}

	protected static void SetActive(GameObject target, bool active)
	{
		if (target != null && target.activeSelf != active)
		{
			target.SetActive(active);
		}
	}
}
