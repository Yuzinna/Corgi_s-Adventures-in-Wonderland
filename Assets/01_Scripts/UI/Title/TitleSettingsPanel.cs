using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴의 설정 창(progress.md 3-85장). 탭 셋: 소리(전체, 배경음, 효과음), 조작(키 바꾸기), 화면(전체 화면, 16:9 해상도 목록).
/// 해상도는 목록에서 바로 고른다(progress.md 3-99장): 씬의 해상도 줄(resolutionButton)을 견본으로 실행 중에 줄을 만들고, 모니터보다 큰 것은 뺀다.
/// 값은 <see cref="GameSettings"/>(settings.json)에 저장한다. 소리는 창을 닫을 때, 키는 바꿀 때마다 쓴다.
/// 키 바꾸기: 줄을 고르고 누르면 다음에 누르는 키가 그 줄의 키가 된다(Esc는 취소). 다른 줄이 쓰던 키면 두 줄의 키를 맞바꾼다.
/// 키 줄은 <see cref="InputBindings.Slots"/>에서 실행 중에 만든다(코드의 목록과 늘 같다). 일시정지(Esc)는 바꿀 수 없다.
/// </summary>
public class TitleSettingsPanel : TitlePanel
{
	private const int SoundPage = 0;
	private const int KeysPage = 1;
	private const int ScreenPage = 2;

	[Header("탭과 쪽")]
	[SerializeField] private Button[] tabs;
	[SerializeField] private GameObject[] pages;

	[Header("소리")]
	[Tooltip("전체, 배경음, 효과음 순서. 0~20(한 칸 5%).")]
	[SerializeField] private Slider[] volumeSliders;
	[SerializeField] private TMP_Text[] volumeValues;

	[Header("조작")]
	[Tooltip("키 줄 견본(꺼 둔다). 줄마다 복제한다. 자식에 Label, Key(글자), Keycap(그림)이 있어야 한다.")]
	[SerializeField] private Button keyRowTemplate;
	[SerializeField] private RectTransform keyRowParent;
	[SerializeField] private Button resetKeysButton;
	[SerializeField] private TMP_Text keyStatus;

	[Header("화면")]
	[SerializeField] private TitleCycleButton fullscreenButton;
	[SerializeField] private TMP_Text fullscreenValue;
	[Tooltip("해상도 줄 견본. 실행 중에 숨기고 그 자리에 제목과 16:9 해상도 줄들을 만든다.")]
	[SerializeField] private TitleCycleButton resolutionButton;
	[SerializeField] private TMP_Text resolutionValue;

	/// <summary>고를 수 있는 16:9 해상도(작은 것부터). 모니터보다 큰 것은 목록에서 뺀다.</summary>
	private static readonly Vector2Int[] WideResolutions =
	{
		new Vector2Int(1280, 720),
		new Vector2Int(1366, 768),
		new Vector2Int(1600, 900),
		new Vector2Int(1920, 1080),
		new Vector2Int(2560, 1440),
		new Vector2Int(3840, 2160),
	};

	private const float ResolutionHeadingHeight = 56f;
	private const float ResolutionRowHeight = 60f;
	private const float ResolutionRowSpacing = 64f;

	[Header("공통")]
	[SerializeField] private Button closeButton;

	private readonly List<KeyRow> _keyRows = new List<KeyRow>();
	private readonly List<ResolutionRow> _resolutionRows = new List<ResolutionRow>();
	private int _page;
	private bool _audioDirty;
	private InputActionRebindingExtensions.RebindingOperation _rebind;
	private int _rebindEndFrame = -10;
	private Vector2Int? _chosenResolution;

	private sealed class KeyRow
	{
		public InputBindings.Slot Slot;
		public Button Button;
		public TMP_Text Key;
	}

	private sealed class ResolutionRow
	{
		public Vector2Int Size;
		public Button Button;
		public TMP_Text Value;
	}

	public bool IsRebinding => _rebind != null;

	protected override void Awake()
	{
		base.Awake();

		if (tabs != null)
		{
			for (int i = 0; i < tabs.Length; i++)
			{
				int page = i;
				if (tabs[i] != null)
				{
					tabs[i].onClick.AddListener(() => ShowPage(page));
				}
			}
		}

		if (volumeSliders != null)
		{
			for (int i = 0; i < volumeSliders.Length; i++)
			{
				int index = i;
				Slider slider = volumeSliders[i];
				if (slider == null)
				{
					continue;
				}

				slider.minValue = 0f;
				slider.maxValue = 20f;
				slider.wholeNumbers = true;
				slider.onValueChanged.AddListener(value => OnVolumeChanged(index, value));
			}
		}

		BuildKeyRows();

		if (resetKeysButton != null)
		{
			resetKeysButton.onClick.AddListener(ResetKeys);
		}

		if (fullscreenButton != null)
		{
			fullscreenButton.Cycled += _ => ToggleFullscreen();
		}

		BuildResolutionRows();

		if (closeButton != null)
		{
			closeButton.onClick.AddListener(Close);
		}
	}

	protected override void OnOpened()
	{
		float[] volumes = { GameAudioSettings.MasterVolume, GameAudioSettings.BgmVolume, GameAudioSettings.SfxVolume };
		for (int i = 0; volumeSliders != null && i < volumeSliders.Length; i++)
		{
			if (volumeSliders[i] != null)
			{
				volumeSliders[i].SetValueWithoutNotify(Mathf.Round(volumes[i] * 20f));
				SetVolumeText(i, volumeSliders[i].value);
			}
		}

		_chosenResolution = null;
		RefreshKeys();
		RefreshScreen();
		SetStatus(string.Empty);
		ShowPage(SoundPage);
		firstSelected = tabs != null && tabs.Length > 0 ? tabs[0] : closeButton;
	}

	protected override void OnClosing()
	{
		CancelRebind();
		if (_audioDirty)
		{
			_audioDirty = false;
			GameSettings.Save();
		}
	}

	private void OnDisable()
	{
		CancelRebind();
	}

	public override void OnCancel()
	{
		// 키를 바꾸는 중의 Esc는 바꾸기 취소다(같은 눌림으로 창까지 닫지 않는다).
		if (IsRebinding || Time.frameCount - _rebindEndFrame <= 2)
		{
			return;
		}

		Close();
	}

	protected override void Update()
	{
		base.Update();
		if (!IsOpen || IsRebinding || tabs == null || EventSystem.current == null)
		{
			return;
		}

		// 탭을 키보드로 고르기만 해도 그 쪽을 보여 준다.
		GameObject current = EventSystem.current.currentSelectedGameObject;
		for (int i = 0; i < tabs.Length; i++)
		{
			if (tabs[i] != null && current == tabs[i].gameObject && _page != i)
			{
				ShowPage(i);
			}
		}
	}

	private void ShowPage(int page)
	{
		if (IsRebinding)
		{
			return;
		}

		_page = page;
		for (int i = 0; pages != null && i < pages.Length; i++)
		{
			if (pages[i] != null)
			{
				pages[i].SetActive(i == page);
			}
		}

		for (int i = 0; tabs != null && i < tabs.Length; i++)
		{
			TMP_Text label = tabs[i] != null ? tabs[i].GetComponentInChildren<TMP_Text>(true) : null;
			if (label != null)
			{
				label.fontStyle = i == page ? FontStyles.Underline : FontStyles.Normal;
			}
		}

		BuildNavigation();
	}

	// --- 소리 ----------------------------------------------------------------------------------------------------------------------

	private void OnVolumeChanged(int index, float value)
	{
		float volume = value / 20f;
		switch (index)
		{
			case 0: GameAudioSettings.SetMasterVolume(volume); break;
			case 1: GameAudioSettings.SetBgmVolume(volume); break;
			default:
				GameAudioSettings.SetSfxVolume(volume);
				TitleSounds.PlayMove(); // 효과음은 바꾼 크기로 바로 들려 준다.
				break;
		}

		_audioDirty = true;
		SetVolumeText(index, value);
	}

	private void SetVolumeText(int index, float value)
	{
		if (volumeValues != null && index < volumeValues.Length && volumeValues[index] != null)
		{
			volumeValues[index].text = Mathf.RoundToInt(value * 5f) + "%";
		}
	}

	// --- 조작 ----------------------------------------------------------------------------------------------------------------------

	private void BuildKeyRows()
	{
		if (keyRowTemplate == null || keyRowParent == null)
		{
			return;
		}

		keyRowTemplate.gameObject.SetActive(false);
		RectTransform templateRect = (RectTransform)keyRowTemplate.transform;
		float rowHeight = templateRect.rect.height;

		for (int i = 0; i < InputBindings.Slots.Length; i++)
		{
			InputBindings.Slot slot = InputBindings.Slots[i];
			Button row = Instantiate(keyRowTemplate, keyRowParent);
			row.name = "Key_" + slot.ActionName + (string.IsNullOrEmpty(slot.CompositePart) ? string.Empty : "_" + slot.CompositePart);
			row.gameObject.SetActive(true);

			RectTransform rect = (RectTransform)row.transform;
			rect.anchoredPosition = templateRect.anchoredPosition + Vector2.down * rowHeight * i;

			TMP_Text label = FindText(row.transform, "Label");
			if (label != null)
			{
				label.text = slot.Fixed ? slot.Label + " (바꿀 수 없음)" : slot.Label;
			}

			KeyRow keyRow = new KeyRow { Slot = slot, Button = row, Key = FindText(row.transform, "Key") };
			row.interactable = !slot.Fixed;
			row.onClick.AddListener(() => StartRebind(keyRow));
			_keyRows.Add(keyRow);
		}
	}

	private static TMP_Text FindText(Transform root, string childName)
	{
		foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
		{
			if (text.name == childName)
			{
				return text;
			}
		}

		return null;
	}

	private void RefreshKeys()
	{
		InputActionAsset asset = InputBindings.CurrentAsset;
		foreach (KeyRow row in _keyRows)
		{
			if (row.Key == null)
			{
				continue;
			}

			InputAction action = InputBindings.FindAction(asset, row.Slot.ActionName);
			row.Key.text = action != null && InputBindings.TryGetBindingIndex(action, row.Slot.CompositePart, out int index)
				? InputBindings.KeyLabel(action, index)
				: InputBindings.KeyLabel(row.Slot.ActionName, row.Slot.CompositePart);
		}
	}

	private void StartRebind(KeyRow row)
	{
		if (IsRebinding || row.Slot.Fixed)
		{
			return;
		}

		InputActionAsset asset = InputBindings.CurrentAsset;
		InputAction action = InputBindings.FindAction(asset, row.Slot.ActionName);
		if (action == null || !InputBindings.TryGetBindingIndex(action, row.Slot.CompositePart, out int bindingIndex))
		{
			SetStatus("키 설정을 불러오지 못했다(InputManager 없음).");
			return;
		}

		InputActionMap map = action.actionMap;
		bool mapWasEnabled = map.enabled;
		map.Disable();

		if (row.Key != null)
		{
			row.Key.text = "...";
		}

		SetStatus("새로 쓸 키를 누르세요. (Esc: 취소)");
		if (EventSystem.current != null)
		{
			EventSystem.current.sendNavigationEvents = false;
		}

		string swapped = null;
		bool reserved = false;
		_rebind = action.PerformInteractiveRebinding(bindingIndex)
			.WithControlsHavingToMatchPath("<Keyboard>")
			.WithControlsExcluding("<Keyboard>/anyKey")
			.WithCancelingThrough("<Keyboard>/escape")
			.OnMatchWaitForAnother(0.05f)
			.OnApplyBinding((operation, path) =>
			{
				if (InputBindings.IsReservedPath(asset, path))
				{
					reserved = true;
					return;
				}

				swapped = InputBindings.ApplyWithSwap(asset, action, bindingIndex, path);
			})
			.OnComplete(operation =>
			{
				FinishRebind(map, mapWasEnabled, row);
				if (reserved)
				{
					SetStatus("그 키는 일시정지 키라 쓸 수 없다.");
				}
				else
				{
					InputBindings.Save(asset);
					SetStatus(swapped != null ? "'" + swapped + "'와(과) 키를 맞바꿨다." : "바꿨다.");
				}
			})
			.OnCancel(operation =>
			{
				FinishRebind(map, mapWasEnabled, row);
				SetStatus("바꾸지 않았다.");
			})
			.Start();
	}

	private void FinishRebind(InputActionMap map, bool mapWasEnabled, KeyRow row)
	{
		if (_rebind != null)
		{
			_rebind.Dispose();
			_rebind = null;
		}

		_rebindEndFrame = Time.frameCount;
		if (mapWasEnabled)
		{
			map.Enable();
		}

		RefreshKeys();
		if (isActiveAndEnabled)
		{
			StartCoroutine(RestoreNavigationNextFrame(row != null ? row.Button.gameObject : null));
		}
		else if (EventSystem.current != null)
		{
			EventSystem.current.sendNavigationEvents = true;
		}
	}

	private IEnumerator RestoreNavigationNextFrame(GameObject reselect)
	{
		// 바꾸려고 누른 키(Enter, Space, 방향키)가 같은 눌림으로 메뉴를 움직이거나 다시 누르지 않게 한 프레임 쉰다.
		yield return null;
		if (EventSystem.current != null)
		{
			EventSystem.current.sendNavigationEvents = true;
			if (reselect != null)
			{
				Select(reselect);
			}
		}
	}

	private void CancelRebind()
	{
		if (_rebind != null)
		{
			_rebind.Cancel();
		}

		if (_rebind != null)
		{
			_rebind.Dispose();
			_rebind = null;
		}

		if (EventSystem.current != null)
		{
			EventSystem.current.sendNavigationEvents = true;
		}
	}

	private void ResetKeys()
	{
		if (IsRebinding)
		{
			return;
		}

		InputActionAsset asset = InputBindings.CurrentAsset;
		if (asset == null)
		{
			return;
		}

		asset.RemoveAllBindingOverrides();
		InputBindings.Save(asset);
		RefreshKeys();
		SetStatus("기본 키로 되돌렸다.");
	}

	private void SetStatus(string text)
	{
		if (keyStatus != null)
		{
			keyStatus.text = text;
		}
	}

	// --- 화면 ----------------------------------------------------------------------------------------------------------------------

	private void ToggleFullscreen()
	{
		bool full = Screen.fullScreenMode != FullScreenMode.Windowed;
		Screen.fullScreenMode = full ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
		RefreshScreen(!full);
	}

	/// <summary>
	/// 씬의 해상도 줄을 견본으로 "해상도 (16:9)" 제목과 해상도마다 한 줄씩 만든다(한 번만). 줄을 누르면(클릭, Enter) 그 해상도로 바꾼다.
	/// 줄은 견본 자리부터 아래로 놓고, 그 아래의 안내 글(Note)은 목록 밑으로 옮긴다.
	/// </summary>
	private void BuildResolutionRows()
	{
		if (resolutionButton == null || _resolutionRows.Count > 0)
		{
			return;
		}

		RectTransform template = (RectTransform)resolutionButton.transform;
		RectTransform page = template.parent as RectTransform;
		resolutionButton.gameObject.SetActive(false);
		float top = template.anchoredPosition.y;

		TMP_Text templateLabel = FindText(template, "Label");
		if (templateLabel != null)
		{
			TMP_Text heading = Instantiate(templateLabel, page);
			heading.name = "ResolutionHeading";
			heading.text = "해상도 (16:9)";
			RectTransform rect = heading.rectTransform;
			float width = template.sizeDelta.x - 56f;
			rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
			rect.pivot = new Vector2(0.5f, 1f);
			rect.sizeDelta = new Vector2(width, ResolutionHeadingHeight);
			rect.anchoredPosition = new Vector2(template.anchoredPosition.x + 28f, top); // 줄의 글자(왼쪽 56 안쪽)와 왼쪽을 맞춘다.
		}

		List<Vector2Int> sizes = AvailableResolutions();
		float firstY = top - ResolutionHeadingHeight - 4f;
		for (int i = 0; i < sizes.Count; i++)
		{
			Vector2Int size = sizes[i];
			TitleCycleButton row = Instantiate(resolutionButton, page);
			row.name = "Resolution_" + size.x + "x" + size.y;
			row.gameObject.SetActive(true);

			RectTransform rect = (RectTransform)row.transform;
			rect.sizeDelta = new Vector2(template.sizeDelta.x, ResolutionRowHeight);
			rect.anchoredPosition = new Vector2(template.anchoredPosition.x, firstY - i * ResolutionRowSpacing);

			TMP_Text label = FindText(row.transform, "Label");
			if (label != null)
			{
				label.text = size.x + " x " + size.y;
			}

			TMP_Text value = FindText(row.transform, "Value");
			if (value != null)
			{
				value.text = string.Empty;
			}

			row.onClick.AddListener(() => ChooseResolution(size));
			_resolutionRows.Add(new ResolutionRow { Size = size, Button = row, Value = value });
		}

		Transform note = page != null ? page.Find("Note") : null;
		if (note is RectTransform noteRect)
		{
			noteRect.anchoredPosition = new Vector2(noteRect.anchoredPosition.x, firstY - sizes.Count * ResolutionRowSpacing - 12f);
		}
	}

	/// <summary>
	/// 게임 창이 있는 모니터의 해상도보다 크지 않은 16:9 해상도. 모니터를 알 수 없거나 모두 크면 가장 작은 것 하나는 남긴다.
	/// (Display.main.systemWidth는 에디터에서 게임 뷰 크기를 돌려주므로 쓰지 않는다.)
	/// </summary>
	private static List<Vector2Int> AvailableResolutions()
	{
		DisplayInfo display = Screen.mainWindowDisplayInfo;
		int maxWidth = display.width;
		int maxHeight = display.height;
		if (maxWidth <= 0 || maxHeight <= 0)
		{
			maxWidth = Screen.currentResolution.width;
			maxHeight = Screen.currentResolution.height;
		}

		List<Vector2Int> sizes = new List<Vector2Int>();
		foreach (Vector2Int size in WideResolutions)
		{
			if (maxWidth <= 0 || (size.x <= maxWidth && size.y <= maxHeight))
			{
				sizes.Add(size);
			}
		}

		if (sizes.Count == 0)
		{
			sizes.Add(WideResolutions[0]);
		}

		return sizes;
	}

	private void ChooseResolution(Vector2Int size)
	{
		Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
		_chosenResolution = size; // Screen.width는 다음 프레임에 바뀌므로 고른 값을 표시에 쓴다.
		RefreshScreen();
	}

	private void RefreshScreen(bool? fullOverride = null)
	{
		bool full = fullOverride ?? Screen.fullScreenMode != FullScreenMode.Windowed;
		if (fullscreenValue != null)
		{
			fullscreenValue.text = full ? "◀ 켬 ▶" : "◀ 끔 ▶";
		}

		Vector2Int current = _chosenResolution ?? new Vector2Int(Screen.width, Screen.height);
		foreach (ResolutionRow row in _resolutionRows)
		{
			if (row.Value != null)
			{
				row.Value.text = row.Size == current ? "사용 중" : string.Empty;
			}
		}
	}

	// --- 키보드 고르기 순서 -----------------------------------------------------------------------------------------------------------

	private void BuildNavigation()
	{
		List<Selectable> items = new List<Selectable>();
		switch (_page)
		{
			case SoundPage:
				if (volumeSliders != null)
				{
					items.AddRange(volumeSliders);
				}

				break;
			case KeysPage:
				foreach (KeyRow row in _keyRows)
				{
					if (!row.Slot.Fixed)
					{
						items.Add(row.Button);
					}
				}

				items.Add(resetKeysButton);
				break;
			default:
				items.Add(fullscreenButton);
				foreach (ResolutionRow row in _resolutionRows)
				{
					items.Add(row.Button);
				}

				break;
		}

		items.RemoveAll(item => item == null);
		Selectable tab = tabs != null && _page < tabs.Length ? tabs[_page] : null;
		Selectable first = items.Count > 0 ? items[0] : closeButton;
		Selectable last = items.Count > 0 ? items[items.Count - 1] : tab;

		for (int i = 0; tabs != null && i < tabs.Length; i++)
		{
			SetNavigation(tabs[i], null, first, i > 0 ? tabs[i - 1] : null, i < tabs.Length - 1 ? tabs[i + 1] : null);
		}

		for (int i = 0; i < items.Count; i++)
		{
			SetNavigation(items[i], i > 0 ? items[i - 1] : tab, i < items.Count - 1 ? items[i + 1] : closeButton, null, null);
		}

		SetNavigation(closeButton, last, null, null, null);
	}

	private static void SetNavigation(Selectable target, Selectable up, Selectable down, Selectable left, Selectable right)
	{
		if (target == null)
		{
			return;
		}

		Navigation navigation = new Navigation
		{
			mode = Navigation.Mode.Explicit,
			selectOnDown = down,
			selectOnUp = up,
			selectOnLeft = left,
			selectOnRight = right,
		};
		target.navigation = navigation;
	}
}
