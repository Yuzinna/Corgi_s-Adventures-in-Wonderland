using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public class NPCGuideLogic : MonoBehaviour, IInteractable
{
	[Header("기본 대사 - 처음 말을 걸었을 때")]
	[TextArea(2, 5)]
	[Tooltip("플레이어가 처음 상호작용했을 때 순서대로 출력되는 기본 대사입니다.")]
	public string[] dialogues;

	[Header("반복 대사 - 기본 대사를 모두 본 뒤")]
	[TextArea(2, 5)]
	[Tooltip("기본 대사를 끝까지 본 뒤 다시 말을 걸었을 때 사용할 대사입니다. 비어 있으면 기본 대사를 다시 사용합니다.")]
	public string[] repeatDialogues;

	[Header("상태 대사 - 심상의 틈을 막은 직후")]
	[TextArea(2, 5)]
	[Tooltip("Floating Switch가 켜져 코기와 세계가 색을 되찾은 상태에서 사용할 수 있는 대사 슬롯입니다.")]
	public string[] floatingRestoredDialogues;

	[Header("상태 대사 - 심상의 틈 효과가 끝난 뒤")]
	[TextArea(2, 5)]
	[Tooltip("Floating Switch 지속시간이 끝나 다시 무채색 상태로 돌아왔을 때 사용할 수 있는 대사 슬롯입니다.")]
	public string[] floatingExpiredDialogues;

	[Header("상태 대사 - 클리어 문이 열린 뒤")]
	[TextArea(2, 5)]
	[Tooltip("모든 열쇠를 모아 ClearDoor가 열린 뒤 사용할 수 있는 대사 슬롯입니다.")]
	public string[] doorUnlockedDialogues;

	[Header("UI 연결")]
	public GameObject speechBubble;
	public TextMeshProUGUI dialogueText;
	[SerializeField] private GameObject ePromptRoot;

	[Header("말풍선 크기 제한")]
	[Tooltip("말풍선이 가로로 커질 수 있는 최대 길이입니다. 이 값을 넘으면 줄바꿈으로 세로 확장됩니다.")]
	public float maxBubbleWidth = 300f;
	[Tooltip("대사 텍스트에 붙은 LayoutElement입니다. 긴 대사의 최대 가로폭을 제한하는 데 사용합니다.")]
	public LayoutElement textLayoutElement;

	[Header("말풍선 위치 보정")]
	[Tooltip("대사가 여러 줄이 되어 말풍선이 커질 때, 말풍선의 아래쪽 기준선을 유지하기 위해 위로 보정합니다.")]
	[SerializeField] private bool keepBubbleBottomAnchored = true;
	[Tooltip("E 프롬프트가 말풍선 아래쪽에서 떨어지는 거리입니다.")]
	[SerializeField] private float ePromptBottomPadding = 18f;
	[Tooltip("말풍선이 세로로 커질 때 추가로 위로 올릴 비율입니다. 0이면 기준선만 유지하고, 값이 클수록 더 위로 갑니다.")]
	[SerializeField, Range(0f, 1f)] private float extraVerticalLiftRatio = 0.15f;

	[Header("연출 설정")]
	public float typingSpeed = 0.05f;

	[Header("사운드")]
	[SerializeField] private AudioClip dialogueStartSFX;

	private int _currentIndex;
	private bool _isPlayerInRange;
	private bool _isTyping;
	private bool _isWaitingToTalk = true;
	private bool _hasCompletedDefaultDialogues;

	private SpriteRenderer _spriteRenderer;
	private Transform _playerTransform;
	private Coroutine _typingCoroutine;
	private RectTransform _bubbleRect;
	private RectTransform _ePromptRect;
	private Vector2 _baseBubbleAnchoredPosition;
	private Vector2 _baseEPromptAnchoredPosition;
	private float _baseBubbleHeight;
	private string[] _activeDialogues;

	private void Awake()
	{
		_spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		if (speechBubble != null)
		{
			_bubbleRect = speechBubble.GetComponent<RectTransform>();
		}
		if (ePromptRoot != null)
		{
			_ePromptRect = ePromptRoot.GetComponent<RectTransform>();
		}
	}

	private void Start()
	{
		if (_bubbleRect != null)
		{
			_baseBubbleAnchoredPosition = _bubbleRect.anchoredPosition;
			_baseBubbleHeight = _bubbleRect.rect.height;
		}
		if (_ePromptRect != null)
		{
			_baseEPromptAnchoredPosition = _ePromptRect.anchoredPosition;
		}

		SetBubbleVisible(false);
	}

	private void Update()
	{
		if (_isPlayerInRange && _playerTransform != null && _spriteRenderer != null)
		{
			_spriteRenderer.flipX = _playerTransform.position.x < transform.position.x;
		}
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (!collision.CompareTag("Player")) return;

		_isPlayerInRange = true;
		_playerTransform = collision.transform;
		_currentIndex = 0;
		_isWaitingToTalk = true;
		_activeDialogues = ChooseDialogues();
		ShowWaitBubble();
	}

	private void OnTriggerExit2D(Collider2D collision)
	{
		if (!collision.CompareTag("Player")) return;

		_isPlayerInRange = false;
		_playerTransform = null;
		_currentIndex = 0;
		_isWaitingToTalk = true;

		if (_typingCoroutine != null)
		{
			StopCoroutine(_typingCoroutine);
			_typingCoroutine = null;
		}

		SetBubbleVisible(false);
	}

	public void Interact(PlayerLogic player)
	{
		if (!_isPlayerInRange) return;

		if (_isWaitingToTalk)
		{
			_isWaitingToTalk = false;
			_activeDialogues = ChooseDialogues();
			_currentIndex = 0;

			if (dialogueStartSFX != null && SfxManager.Instance != null)
			{
				SfxManager.Instance.PlaySfx(dialogueStartSFX);
			}

			ShowDialogue();
			return;
		}

		if (_isTyping)
		{
			if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
			dialogueText.maxVisibleCharacters = 99999;
			_isTyping = false;
			return;
		}

		_currentIndex++;
		if (_activeDialogues != null && _currentIndex < _activeDialogues.Length)
		{
			ShowDialogue();
		}
		else
		{
			if (_activeDialogues == dialogues)
			{
				_hasCompletedDefaultDialogues = true;
			}

			_currentIndex = 0;
			_isWaitingToTalk = true;
			ShowWaitBubble();
		}
	}

	public void BeginExternalDialogue(Transform playerTransform)
	{
		_isPlayerInRange = true;
		_playerTransform = playerTransform;
		_currentIndex = 0;
		_isWaitingToTalk = false;
		_activeDialogues = ChooseDialogues();

		if (dialogueStartSFX != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(dialogueStartSFX);
		}

		ShowDialogue();
	}

	public bool ContinueExternalDialogue()
	{
		if (!HasDialogues(_activeDialogues))
		{
			SetBubbleVisible(false);
			return true;
		}

		if (_isTyping)
		{
			if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
			dialogueText.maxVisibleCharacters = 99999;
			_isTyping = false;
			return false;
		}

		_currentIndex++;
		if (_currentIndex < _activeDialogues.Length)
		{
			ShowDialogue();
			return false;
		}

		if (_activeDialogues == dialogues)
		{
			_hasCompletedDefaultDialogues = true;
		}

		EndExternalDialogue();
		return true;
	}

	public void EndExternalDialogue()
	{
		_currentIndex = 0;
		_isWaitingToTalk = true;
		_isPlayerInRange = false;
		_playerTransform = null;

		if (_typingCoroutine != null)
		{
			StopCoroutine(_typingCoroutine);
			_typingCoroutine = null;
		}

		SetBubbleVisible(false);
	}

	private string[] ChooseDialogues()
	{
		if (TryFindOpenDoor() && HasDialogues(doorUnlockedDialogues)) return doorUnlockedDialogues;
		if (GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled && HasDialogues(floatingRestoredDialogues)) return floatingRestoredDialogues;
		if (_hasCompletedDefaultDialogues && HasDialogues(repeatDialogues)) return repeatDialogues;
		return dialogues;
	}

	private bool TryFindOpenDoor()
	{
		ClearDoor door = FindFirstObjectByType<ClearDoor>();
		return door != null && door.IsOpen;
	}

	private bool HasDialogues(string[] target)
	{
		return target != null && target.Length > 0;
	}

	private void SetBubbleVisible(bool visible)
	{
		if (speechBubble != null) speechBubble.SetActive(visible);
		if (ePromptRoot != null) ePromptRoot.SetActive(visible);
	}

	private void ShowWaitBubble()
	{
		SetBubbleVisible(true);
		if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
		SetTextAndRefreshLayout("...");
		dialogueText.maxVisibleCharacters = 99999;
		_isTyping = false;
	}

	private void ShowDialogue()
	{
		if (!HasDialogues(_activeDialogues)) return;

		SetBubbleVisible(true);
		if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
		_typingCoroutine = StartCoroutine(TypewriterEffect(_activeDialogues[_currentIndex]));
	}

	private IEnumerator TypewriterEffect(string sentence)
	{
		_isTyping = true;
		SetTextAndRefreshLayout(sentence);
		dialogueText.maxVisibleCharacters = 0;

		dialogueText.ForceMeshUpdate();
		int totalChars = dialogueText.textInfo.characterCount;

		for (int i = 0; i <= totalChars; i++)
		{
			dialogueText.maxVisibleCharacters = i;
			yield return new WaitForSeconds(typingSpeed);
		}

		_isTyping = false;
	}

	private void SetTextAndRefreshLayout(string textContent)
	{
		if (dialogueText == null) return;

		dialogueText.text = textContent;
		if (textLayoutElement != null)
		{
			textLayoutElement.enabled = false;
			dialogueText.ForceMeshUpdate();

			if (dialogueText.preferredWidth > maxBubbleWidth)
			{
				textLayoutElement.enabled = true;
				textLayoutElement.preferredWidth = maxBubbleWidth;
			}
		}

		if (_bubbleRect != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(_bubbleRect);
			ApplyBubbleAndPromptPosition();
		}
	}

	private void ApplyBubbleAndPromptPosition()
	{
		if (_bubbleRect == null) return;

		float currentHeight = _bubbleRect.rect.height;
		float extraHeight = Mathf.Max(0f, currentHeight - _baseBubbleHeight);

		if (keepBubbleBottomAnchored)
		{
			_bubbleRect.anchoredPosition = _baseBubbleAnchoredPosition + Vector2.up * (extraHeight * (0.5f + extraVerticalLiftRatio));
		}

		if (_ePromptRect != null)
		{
			float promptY = _bubbleRect.anchoredPosition.y - currentHeight * 0.5f - ePromptBottomPadding;
			_ePromptRect.anchoredPosition = new Vector2(_baseEPromptAnchoredPosition.x, promptY);
		}
	}
}
