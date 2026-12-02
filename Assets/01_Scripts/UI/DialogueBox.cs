using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 쯔꾸르/동굴이야기식 하단 대화창. 조사할 수 있는 물건에 E를 누르면 게임이 잠시 멈추고(GameTime.Freeze)
/// 화면 아래 네모난 창에 문구가 한 글자씩 나온다. E로 다음 줄로 넘기고, 마지막 줄에서 E를 누르면 닫히고 게임이 다시 흐른다.
/// 필요할 때 스스로 만들어지고 씬이 바뀌면 사라진다(HudOverlay와 같은 방식).
/// 사용: DialogueBox.Show(new[] { "여기엔 아무것도 없다." }). 열려 있는 동안은 DialogueBox.IsOpen이 true다.
/// 입력은 플레이어의 "강제 상호작용 대상"(PlayerLogic.AddForcedInteractable)으로 받으므로 새 키 바인딩이 필요 없다.
/// 열려 있는 동안 막아야 하는 입력(Esc 일시정지, Q 능력, R 재시작)은 각 입력 처리부가 IsOpen을 확인한다.
/// </summary>
public class DialogueBox : MonoBehaviour, IInteractable
{
	private const string BoxSpritePath = "UI/DialogueBox";
	private const string ArrowSpritePath = "UI/DialogueArrow";

	private const float CharactersPerSecond = 45f;

	private static DialogueBox _instance;

	// 창 높이(캔버스 1080 기준). 플레이어가 이 영역 안에 있으면 창이 코기를 가리므로 위쪽에 띄운다.
	private const float BoxHeight = 300f;
	private const float BoxMargin = 40f;
	private const float PlayerClearViewportY = 0.42f;

	private Image _box;
	private RectTransform _boxRect;
	private TMP_Text _text;
	private Image _arrow;
	private RectTransform _arrowRect;
	private float _arrowBaseY;

	// 말하는 사람 이름표. 창과 같은 그림을 쓰고, 창이 아래에 있으면 윗변 위에, 위에 있으면 아랫변 아래에 붙는다.
	private const float NameTagHeight = 96f;
	private const float NameTagSidePadding = 34f;
	private Image _nameTag;
	private RectTransform _nameTagRect;
	private TMP_Text _nameText;

	private string[] _lines;
	private int _lineIndex;
	private bool _isOpen;
	private bool _isTyping;
	private Coroutine _typing;
	private PlayerLogic _player;
	private Action _onClose;

	/// <summary>대화창이 열려 있다. 열려 있는 동안 게임은 멈춰 있고, 일시정지/능력/재시작 입력은 무시돼야 한다.</summary>
	public static bool IsOpen => _instance != null && _instance._isOpen;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		_instance = null;
	}

	/// <summary>
	/// 대화창을 열고 게임을 멈춘다. 이미 열려 있으면 무시한다. 닫힐 때 onClose를 부른다.
	/// player를 넘기지 않으면 씬에서 플레이어를 찾는다(플레이어가 없으면 화면 위 토스트로 대신 보인다).
	/// keepVisible: 창이 가리지 않아야 할 대상(카메라가 다른 사람을 비추는 대화 등). 비우면 코기. 그 대상이 화면 아래쪽이면 창이 위로 간다.
	/// </summary>
	public static void Show(string[] lines, Action onClose = null, PlayerLogic player = null, string speaker = null, Transform keepVisible = null)
	{
		if (IsOpen)
		{
			return;
		}

		string[] cleaned = CleanLines(lines);
		if (cleaned.Length == 0)
		{
			return;
		}

		if (player == null)
		{
			player = FindFirstObjectByType<PlayerLogic>();
		}

		if (player == null)
		{
			// 입력을 받을 플레이어가 없으면 멈추지 않고 알림으로만 보인다.
			string joined = string.Join(" ", cleaned);
			HudOverlay.Toast(string.IsNullOrWhiteSpace(speaker) ? joined : speaker + ": " + joined, 2.5f);
			onClose?.Invoke();
			return;
		}

		Ensure().Open(cleaned, onClose, player, speaker, keepVisible);
	}

	private static string[] CleanLines(string[] lines)
	{
		if (lines == null)
		{
			return Array.Empty<string>();
		}

		int count = 0;
		for (int i = 0; i < lines.Length; i++)
		{
			if (!string.IsNullOrWhiteSpace(lines[i]))
			{
				count++;
			}
		}

		string[] result = new string[count];
		int index = 0;
		for (int i = 0; i < lines.Length; i++)
		{
			if (!string.IsNullOrWhiteSpace(lines[i]))
			{
				// 글 속의 {Interact} 같은 표시는 지금 키 이름으로 바꾼다(키 설정, progress.md 3-85장).
				result[index++] = InputBindings.FormatKeys(lines[i]);
			}
		}

		return result;
	}

	private static DialogueBox Ensure()
	{
		if (_instance == null)
		{
			GameObject go = new GameObject("DialogueBox");
			_instance = go.AddComponent<DialogueBox>();
		}

		return _instance;
	}

	private void Awake()
	{
		Canvas canvas = gameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 450;

		CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.matchWidthOrHeight = 0.5f;

		BuildBox();
		_box.gameObject.SetActive(false);
	}

	private void BuildBox()
	{
		// 화면 아래, 가로로 넓은 창. 왼쪽 아래 능력 안내 줄(HudOverlay)도 가려질 만큼 넓게 잡는다.
		GameObject boxObject = new GameObject("Box");
		boxObject.transform.SetParent(transform, false);
		_boxRect = boxObject.AddComponent<RectTransform>();
		PlaceBox(false);

		_box = boxObject.AddComponent<Image>();
		_box.sprite = Resources.Load<Sprite>(BoxSpritePath);
		_box.type = Image.Type.Sliced;
		_box.raycastTarget = false;
		if (_box.sprite == null)
		{
			Debug.LogWarning($"[DialogueBox] Resources/{BoxSpritePath} 스프라이트를 찾지 못했습니다. 단색 상자로 보입니다.");
			_box.color = new Color(0.95f, 0.92f, 0.95f, 1f);
		}

		GameObject textObject = new GameObject("Text");
		textObject.transform.SetParent(boxObject.transform, false);
		RectTransform textRect = textObject.AddComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = new Vector2(70f, 50f);
		textRect.offsetMax = new Vector2(-110f, -45f);

		TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
		TMP_FontAsset font = HudOverlay.ResolveFont();
		if (font != null)
		{
			text.font = font;
		}

		text.fontSize = 46f;
		text.alignment = TextAlignmentOptions.TopLeft;
		text.color = new Color(0.16f, 0.1f, 0.18f, 1f);
		text.raycastTarget = false;
		text.textWrappingMode = TextWrappingModes.Normal;
		text.lineSpacing = 12f;
		_text = text;

		// "다음 줄이 있다/닫는다"를 알리는 깜박이는 화살표(오른쪽 아래).
		GameObject arrowObject = new GameObject("Arrow");
		arrowObject.transform.SetParent(boxObject.transform, false);
		_arrowRect = arrowObject.AddComponent<RectTransform>();
		_arrowRect.anchorMin = new Vector2(1f, 0f);
		_arrowRect.anchorMax = new Vector2(1f, 0f);
		_arrowRect.pivot = new Vector2(1f, 0f);
		_arrowBaseY = 48f;
		_arrowRect.anchoredPosition = new Vector2(-60f, _arrowBaseY);
		_arrowRect.sizeDelta = new Vector2(52f, 52f);

		_arrow = arrowObject.AddComponent<Image>();
		_arrow.sprite = Resources.Load<Sprite>(ArrowSpritePath);
		_arrow.raycastTarget = false;
		_arrow.preserveAspect = true;
		_arrow.gameObject.SetActive(false);

		BuildNameTag(boxObject.transform);
	}

	private void BuildNameTag(Transform parent)
	{
		GameObject tagObject = new GameObject("NameTag");
		tagObject.transform.SetParent(parent, false);
		_nameTagRect = tagObject.AddComponent<RectTransform>();
		_nameTagRect.sizeDelta = new Vector2(300f, NameTagHeight);

		_nameTag = tagObject.AddComponent<Image>();
		_nameTag.sprite = Resources.Load<Sprite>(BoxSpritePath);
		_nameTag.type = Image.Type.Sliced;
		_nameTag.raycastTarget = false;
		if (_nameTag.sprite == null)
		{
			_nameTag.color = new Color(0.95f, 0.92f, 0.95f, 1f);
		}

		GameObject nameTextObject = new GameObject("Text");
		nameTextObject.transform.SetParent(tagObject.transform, false);
		RectTransform nameTextRect = nameTextObject.AddComponent<RectTransform>();
		nameTextRect.anchorMin = Vector2.zero;
		nameTextRect.anchorMax = Vector2.one;
		nameTextRect.offsetMin = Vector2.zero;
		nameTextRect.offsetMax = Vector2.zero;

		TextMeshProUGUI nameText = nameTextObject.AddComponent<TextMeshProUGUI>();
		TMP_FontAsset font = HudOverlay.ResolveFont();
		if (font != null)
		{
			nameText.font = font;
		}

		nameText.fontSize = 34f;
		nameText.alignment = TextAlignmentOptions.Center;
		nameText.color = new Color(0.16f, 0.1f, 0.18f, 1f);
		nameText.raycastTarget = false;
		nameText.textWrappingMode = TextWrappingModes.NoWrap;
		_nameText = nameText;

		tagObject.SetActive(false);
	}

	/// <summary>이름이 비어 있으면 이름표를 숨긴다. 창이 아래에 있으면 윗변에, 위에 있으면 아랫변에 붙인다.</summary>
	private void ShowNameTag(string speaker, bool boxAtTop)
	{
		if (_nameTag == null)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(speaker))
		{
			_nameTag.gameObject.SetActive(false);
			return;
		}

		_nameText.text = speaker;
		_nameText.ForceMeshUpdate();
		_nameTagRect.sizeDelta = new Vector2(_nameText.preferredWidth + NameTagSidePadding * 2f + 40f, NameTagHeight);

		if (boxAtTop)
		{
			_nameTagRect.anchorMin = new Vector2(0f, 0f);
			_nameTagRect.anchorMax = new Vector2(0f, 0f);
			_nameTagRect.pivot = new Vector2(0f, 1f);
			_nameTagRect.anchoredPosition = new Vector2(60f, 8f);
		}
		else
		{
			_nameTagRect.anchorMin = new Vector2(0f, 1f);
			_nameTagRect.anchorMax = new Vector2(0f, 1f);
			_nameTagRect.pivot = new Vector2(0f, 0f);
			_nameTagRect.anchoredPosition = new Vector2(60f, -8f);
		}

		_nameTag.gameObject.SetActive(true);
	}

	/// <summary>기본은 화면 아래. 플레이어가 화면 아래쪽에 있어 창에 가려질 것 같으면 위쪽에 띄운다.</summary>
	private void PlaceBox(bool atTop)
	{
		if (atTop)
		{
			_boxRect.anchorMin = new Vector2(0f, 1f);
			_boxRect.anchorMax = new Vector2(1f, 1f);
			_boxRect.pivot = new Vector2(0.5f, 1f);
			_boxRect.offsetMin = new Vector2(BoxMargin, -(BoxMargin + BoxHeight));
			_boxRect.offsetMax = new Vector2(-BoxMargin, -BoxMargin);
		}
		else
		{
			_boxRect.anchorMin = new Vector2(0f, 0f);
			_boxRect.anchorMax = new Vector2(1f, 0f);
			_boxRect.pivot = new Vector2(0.5f, 0f);
			_boxRect.offsetMin = new Vector2(BoxMargin, BoxMargin);
			_boxRect.offsetMax = new Vector2(-BoxMargin, BoxMargin + BoxHeight);
		}
	}

	private static bool IsInLowerScreen(Transform target)
	{
		Camera cam = Camera.main;
		if (cam == null || target == null)
		{
			return false;
		}

		return cam.WorldToViewportPoint(target.position).y < PlayerClearViewportY;
	}

	private void Open(string[] lines, Action onClose, PlayerLogic player, string speaker, Transform keepVisible)
	{
		_lines = lines;
		_lineIndex = 0;
		_onClose = onClose;
		_player = player;
		_isOpen = true;

		GameTime.Freeze(this);

		_player.LockMovement(this);
		_player.AddForcedInteractable(this);

		bool boxAtTop = IsInLowerScreen(keepVisible != null ? keepVisible : player.transform);
		PlaceBox(boxAtTop);
		ShowNameTag(speaker, boxAtTop);
		_box.gameObject.SetActive(true);
		ShowLine();
	}

	private void ShowLine()
	{
		if (_typing != null)
		{
			StopCoroutine(_typing);
		}

		_arrow.gameObject.SetActive(false);
		_text.text = _lines[_lineIndex];
		_text.maxVisibleCharacters = 0;
		_typing = StartCoroutine(TypeRoutine());
	}

	// timeScale이 0이라 WaitForSeconds를 쓰지 않고 프레임마다 unscaledDeltaTime으로 센다.
	private IEnumerator TypeRoutine()
	{
		_isTyping = true;
		_text.ForceMeshUpdate();
		int total = _text.textInfo.characterCount;
		float shown = 0f;
		int visible = 0;
		int typedSinceSound = 0;
		GameSounds sounds = GameSounds.Current;
		int every = Mathf.Max(1, sounds.typeEveryCharacters);
		while (shown < total)
		{
			yield return null;
			shown += CharactersPerSecond * Time.unscaledDeltaTime;
			int next = Mathf.Min(total, Mathf.FloorToInt(shown));
			_text.maxVisibleCharacters = next;

			// 글자 소리(progress.md 3-97장): 새로 보인 글자 중 띄어쓰기가 아닌 것을 세어 몇 글자마다 한 번.
			for (; visible < next; visible++)
			{
				if (char.IsWhiteSpace(_text.textInfo.characterInfo[visible].character))
				{
					continue;
				}

				if (++typedSinceSound >= every)
				{
					typedSinceSound = 0;
					sounds.dialogueType.Play();
				}
			}
		}

		FinishTyping();
	}

	private void FinishTyping()
	{
		if (_typing != null)
		{
			StopCoroutine(_typing);
			_typing = null;
		}

		_isTyping = false;
		_text.maxVisibleCharacters = int.MaxValue;
		_arrow.gameObject.SetActive(true);
	}

	/// <summary>E 입력. 글자가 나오는 중이면 한 번에 다 보이고, 다 보인 뒤에는 다음 줄로 넘어가거나 닫는다.</summary>
	public void Interact(PlayerLogic player)
	{
		if (!_isOpen)
		{
			return;
		}

		GameSounds.Play(s => s.dialogueNext);
		if (_isTyping)
		{
			FinishTyping();
			return;
		}

		_lineIndex++;
		if (_lineIndex >= _lines.Length)
		{
			Close();
			return;
		}

		ShowLine();
	}

	private void Close()
	{
		if (!_isOpen)
		{
			return;
		}

		_isOpen = false;
		_isTyping = false;
		if (_typing != null)
		{
			StopCoroutine(_typing);
			_typing = null;
		}

		_box.gameObject.SetActive(false);

		GameTime.Unfreeze(this);
		if (_player != null)
		{
			_player.RemoveForcedInteractable(this);
			_player.UnlockMovement(this);
		}

		Action onClose = _onClose;
		_onClose = null;
		_player = null;
		onClose?.Invoke();
	}

	private void Update()
	{
		if (!_isOpen || !_arrow.gameObject.activeSelf)
		{
			return;
		}

		// 화살표가 위아래로 살짝 움직인다(멈춘 게임에서도 보이도록 unscaled 시간).
		float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 7f)) * 6f;
		_arrowRect.anchoredPosition = new Vector2(-60f, _arrowBaseY + bob);
	}

	private void OnDestroy()
	{
		if (_instance == this)
		{
			_instance = null;
		}

		// 대화 중에 씬이 사라지면(방 이동, 재시작) 멈춘 시간을 풀어 준다.
		if (_isOpen)
		{
			_isOpen = false;
			GameTime.Unfreeze(this);
		}
	}
}
