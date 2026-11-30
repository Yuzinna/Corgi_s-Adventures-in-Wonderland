using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴(Menu_Title)의 고를 수 있는 칸 하나의 모습(progress.md 3-85장). 고르면 글자가 노랗게 되고 발바닥 표시가 붙으며 살짝 오른쪽으로 나온다.
/// 마우스를 올리면 그 칸을 고른다(키보드와 마우스가 같은 표시를 쓴다). 고를 때 소리는 <see cref="TitleSounds"/>가 낸다.
/// 같은 오브젝트의 Selectable(Button, Slider 등)이 꺼져 있으면(interactable = false) 흐리게 보인다.
/// </summary>
[DisallowMultipleComponent]
public class TitleSelectable : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, ISubmitHandler, IPointerClickHandler
{
	public static readonly Color NormalColor = new Color32(0xE8, 0xE4, 0xF4, 0xFF);
	public static readonly Color SelectedColor = new Color32(0xFF, 0xE3, 0x8A, 0xFF);
	public static readonly Color DisabledColor = new Color32(0x9A, 0x96, 0xB4, 0xB0);

	[Tooltip("고르면 색이 바뀌는 글자.")]
	[SerializeField] private TMP_Text label;

	[Tooltip("고르면 보이는 표시(발바닥). 비워도 된다.")]
	[SerializeField] private GameObject cursor;

	[Tooltip("고르면 오른쪽으로 나오는 거리(캔버스 단위). 0이면 움직이지 않는다.")]
	[SerializeField] private float selectedShift = 12f;

	[Tooltip("고르면 같이 노랗게 칠할 그림(키 모양 칸 등). 비워도 된다.")]
	[SerializeField] private Graphic tintTarget;

	[SerializeField] private Color tintNormal = Color.white;
	[SerializeField] private Color tintSelected = new Color32(0xFF, 0xE3, 0x8A, 0xFF);

	private Selectable _selectable;
	private RectTransform _shiftTarget;
	private Vector2 _basePosition;
	private bool _hasBase;
	private bool _selected;
	private float _shift;

	public bool IsSelected => _selected;

	public TMP_Text Label => label;

	public void Configure(TMP_Text labelText, GameObject cursorObject, float shift)
	{
		label = labelText;
		cursor = cursorObject;
		selectedShift = shift;
	}

	private void Awake()
	{
		_selectable = GetComponent<Selectable>();
		_shiftTarget = label != null ? label.rectTransform : null;
		if (cursor != null)
		{
			cursor.SetActive(false);
		}
	}

	private void OnEnable()
	{
		_selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
		Refresh(true);
	}

	private void OnDisable()
	{
		_selected = false;
		_shift = 0f;
		ApplyShift();
	}

	public void OnSelect(BaseEventData eventData)
	{
		bool wasSelected = _selected;
		_selected = true;
		Refresh(false);
		if (!wasSelected)
		{
			TitleSounds.PlayMove();
		}
	}

	public void OnDeselect(BaseEventData eventData)
	{
		_selected = false;
		Refresh(false);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (_selectable != null && _selectable.IsInteractable() && EventSystem.current != null)
		{
			EventSystem.current.SetSelectedGameObject(gameObject);
		}
	}

	public void OnSubmit(BaseEventData eventData)
	{
		if (_selectable == null || _selectable.IsInteractable())
		{
			TitleSounds.PlayConfirm();
		}
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left && (_selectable == null || _selectable.IsInteractable()))
		{
			TitleSounds.PlayConfirm();
		}
	}

	private void Update()
	{
		Refresh(false);

		float target = _selected ? selectedShift : 0f;
		if (!Mathf.Approximately(_shift, target))
		{
			_shift = Mathf.MoveTowards(_shift, target, Time.unscaledDeltaTime * selectedShift * 10f);
			ApplyShift();
		}
	}

	private void Refresh(bool immediate)
	{
		bool interactable = _selectable == null || _selectable.IsInteractable();
		bool lit = _selected && interactable;

		if (label != null)
		{
			label.color = !interactable ? DisabledColor : (lit ? SelectedColor : NormalColor);
		}

		if (cursor != null && cursor.activeSelf != lit)
		{
			cursor.SetActive(lit);
		}

		if (tintTarget != null)
		{
			tintTarget.color = lit ? tintSelected : tintNormal;
		}

		if (immediate)
		{
			_shift = lit ? selectedShift : 0f;
			ApplyShift();
		}
	}

	private void ApplyShift()
	{
		if (_shiftTarget == null || Mathf.Approximately(selectedShift, 0f))
		{
			return;
		}

		if (!_hasBase)
		{
			_basePosition = _shiftTarget.anchoredPosition;
			_hasBase = true;
		}

		_shiftTarget.anchoredPosition = _basePosition + new Vector2(Mathf.Round(_shift / 4f) * 4f, 0f);
	}
}
