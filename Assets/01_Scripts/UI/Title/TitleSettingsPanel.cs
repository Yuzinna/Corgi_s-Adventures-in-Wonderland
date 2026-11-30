using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴의 설정 창(progress.md 3-85장). 탭 셋: 소리(전체, 배경음, 효과음), 조작(키 바꾸기), 화면(전체 화면, 해상도).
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
	[SerializeField] private TitleCycleButton resolutionButton;
	[SerializeField] private TMP_Text resolutionValue;

	[Header("공통")]
	[SerializeField] private Button closeButton;

	private readonly List<KeyRow> _keyRows = new List<KeyRow>();
	private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
	private int _page;
	private bool _audioDirty;
	private InputActionRebindingExtensions.RebindingOperation _rebind;
	private int _rebindEndFrame = -10;
	private int _resolutionIndex;

	private sealed class KeyRow
	{
		public InputBindings.Slot Slot;
		public Button Button;
		public TMP_Text Key;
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

		if (resolutionButton != null)
		{
			resolutionButton.Cycled += CycleResolution;
		}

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

		CollectResolutions();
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

	private void CollectResolutions()
	{
		_resolutions.Clear();
		foreach (Resolution resolution in Screen.resolutions)
		{
			Vector2Int size = new Vector2Int(resolution.width, resolution.height);
			if (size.y >= 720 && !_resolutions.Contains(size))
			{
				_resolutions.Add(size);
			}
		}

		Vector2Int current = new Vector2Int(Screen.width, Screen.height);
		if (!_resolutions.Contains(current))
		{
			_resolutions.Add(current);
		}

		_resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
		_resolutionIndex = Mathf.Max(0, _resolutions.IndexOf(current));
	}

	private void CycleResolution(int direction)
	{
		if (_resolutions.Count == 0)
		{
			return;
		}

		_resolutionIndex = (_resolutionIndex + direction + _resolutions.Count) % _resolutions.Count;
		Vector2Int size = _resolutions[_resolutionIndex];
		Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
		RefreshScreen();
	}

	private void RefreshScreen(bool? fullOverride = null)
	{
		bool full = fullOverride ?? Screen.fullScreenMode != FullScreenMode.Windowed;
		if (fullscreenValue != null)
		{
			fullscreenValue.text = full ? "◀ 켬 ▶" : "◀ 끔 ▶";
		}

		if (resolutionValue != null)
		{
			Vector2Int size = _resolutions.Count > 0 ? _resolutions[_resolutionIndex] : new Vector2Int(Screen.width, Screen.height);
			resolutionValue.text = "◀ " + size.x + " x " + size.y + " ▶";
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
				items.Add(resolutionButton);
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
