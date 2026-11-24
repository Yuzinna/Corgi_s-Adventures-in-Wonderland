using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MainMenuController : MonoBehaviour
{
	[Header("버튼 연결")]
	[SerializeField] private Button newGameButton;
	[SerializeField] private Button storyModeButton;
	[SerializeField] private Button continueButton;
	[SerializeField] private Button stageSelectButton;
	[SerializeField] private Button modeSelectBackButton;
	[SerializeField] private Button settingButton;
	[SerializeField] private Button exitButton;

	[Header("연결할 패널")]
	[SerializeField] private GameObject mainMenuPanel;
	[SerializeField] private GameObject gameModeSelectPanel;
	[SerializeField] private GameObject stageSelectPanel;
	[SerializeField] private GameObject settingPanel;

	[Header("설정 패널")]
	[SerializeField] private Slider bgmSlider;
	[SerializeField] private Slider sfxSlider;
	[SerializeField] private Button settingBackButton;

	[Header("버튼 색상")]
	[SerializeField] private Color buttonHighlightedColor = new Color(1f, 0.89411765f, 0.5411765f, 1f);
	[SerializeField] private Color buttonSelectedColor = new Color(1f, 0.8117647f, 0.3529412f, 1f);

	[Header("버튼 사운드")]
	[SerializeField] private AudioClip buttonHoverSound;
	[SerializeField] private AudioClip buttonClickSound;
	[SerializeField, Range(0f, 1f)] private float buttonHoverVolume = 0.6f;
	[SerializeField, Range(0f, 1f)] private float buttonClickVolume = 0.8f;

	[Header("전시장 운영")]
	[SerializeField] private bool enableF12ProgressReset = true;

	private GameObject _panelBeforeSettings;

	private void Start()
	{
		AutoAssignMissingReferences();
		ApplyButtonColorStyle();
		ApplyButtonSoundFeedback();

		// 1. 버튼 이벤트 연결
		SetupButton(newGameButton, ClickGameStart);
		SetupButton(storyModeButton, ClickStoryMode);
		SetupButton(continueButton, ClickContinue);
		SetupButton(stageSelectButton, ClickStageSelect);
		SetupButton(modeSelectBackButton, ClickBackFromModeSelect);
		SetupButton(settingButton, ClickSettings);
		SetupButton(settingBackButton, ClickBackFromSettings);
		SetupButton(exitButton, ClickExit);

		SetupVolumeSlider(bgmSlider, GetCurrentBgmVolume(), SetBgmVolume);
		SetupVolumeSlider(sfxSlider, GetCurrentSfxVolume(), SetSfxVolume);

		// 2. 패널 초기 상태 설정 (깔끔하게 한 번만)
		if (GameProgressSave.ConsumeOpenStageSelectPanelOnMainMenu())
		{
			ShowStageSelect();
		}
		else
		{
			ShowMainMenu();
		}

		RefreshContinueButton();
	}

	private void Update()
	{
		if (!enableF12ProgressReset)
		{
			return;
		}

		if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
		{
			ClearContinueProgressFromMainMenu();
		}
	}

	private void SetupButton(Button button, UnityEngine.Events.UnityAction action)
	{
		if (button == null) return;

		button.onClick.RemoveAllListeners();
		button.onClick.AddListener(action);
	}

	private void ShowMainMenu()
	{
		if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
		if (gameModeSelectPanel != null) gameModeSelectPanel.SetActive(false);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
		if (settingPanel != null) settingPanel.SetActive(false);
	}

	private void ShowGameModeSelect()
	{
		if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
		if (gameModeSelectPanel != null) gameModeSelectPanel.SetActive(true);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
		if (settingPanel != null) settingPanel.SetActive(false);
	}

	private void ShowStageSelect()
	{
		if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
		if (gameModeSelectPanel != null) gameModeSelectPanel.SetActive(false);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(true);
		if (settingPanel != null) settingPanel.SetActive(false);
	}

	private void ShowSettings()
	{
		_panelBeforeSettings = GetCurrentVisiblePanel();

		if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
		if (gameModeSelectPanel != null) gameModeSelectPanel.SetActive(false);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
		if (settingPanel != null) settingPanel.SetActive(true);
	}

	private void AutoAssignMissingReferences()
	{
		if (mainMenuPanel == null) mainMenuPanel = FindGameObjectByName("MainMenuPanel");
		if (gameModeSelectPanel == null) gameModeSelectPanel = FindGameObjectByName("GameModeSelectPanel");
		if (stageSelectPanel == null) stageSelectPanel = FindGameObjectByName("StageSelectPanel");
		if (settingPanel == null) settingPanel = FindGameObjectByName("SettingPanel");

		if (newGameButton == null) newGameButton = FindButtonByName("GameStartButton");
		if (storyModeButton == null) storyModeButton = FindButtonByName("StoryModeButton");
		if (continueButton == null) continueButton = FindButtonByName("ContinueButton");
		if (stageSelectButton == null) stageSelectButton = FindButtonByName("StageSelectButton");
		if (modeSelectBackButton == null) modeSelectBackButton = FindButtonByName("BackButton");
		if (settingButton == null) settingButton = FindButtonByName("SettingButton");
		if (settingBackButton == null) settingBackButton = FindButtonInPanel(settingPanel, "BackButton");

		if (bgmSlider == null) bgmSlider = FindSliderInPanel("Bgm");
		if (sfxSlider == null) sfxSlider = FindSliderInPanel("Sfx");
	}

	private GameObject FindGameObjectByName(string objectName)
	{
		Transform[] transforms = GetComponentsInChildren<Transform>(true);
		foreach (Transform target in transforms)
		{
			if (target.name == objectName)
			{
				return target.gameObject;
			}
		}

		return null;
	}

	private Button FindButtonByName(string buttonName)
	{
		Transform[] transforms = GetComponentsInChildren<Transform>(true);
		foreach (Transform target in transforms)
		{
			if (target.name == buttonName && target.TryGetComponent(out Button button))
			{
				return button;
			}
		}

		return null;
	}

	private Button FindButtonInPanel(GameObject panel, string buttonName)
	{
		if (panel == null) return null;

		Button[] buttons = panel.GetComponentsInChildren<Button>(true);
		foreach (Button button in buttons)
		{
			if (button.name == buttonName)
			{
				return button;
			}
		}

		return null;
	}

	private Slider FindSliderInPanel(string parentName)
	{
		if (settingPanel == null) return null;

		Transform[] transforms = settingPanel.GetComponentsInChildren<Transform>(true);
		foreach (Transform target in transforms)
		{
			if (target.name != parentName) continue;

			Slider slider = target.GetComponentInChildren<Slider>(true);
			if (slider != null)
			{
				return slider;
			}
		}

		return null;
	}

	private void SetupVolumeSlider(Slider slider, float value, UnityEngine.Events.UnityAction<float> action)
	{
		if (slider == null) return;

		slider.minValue = 0f;
		slider.maxValue = 1f;
		slider.wholeNumbers = false;
		slider.SetValueWithoutNotify(Mathf.Clamp01(value));
		slider.onValueChanged.RemoveListener(action);
		slider.onValueChanged.AddListener(action);
	}

	private void ApplyButtonColorStyle()
	{
		ApplyButtonColorStyle(newGameButton);
		ApplyButtonColorStyle(settingButton);
		ApplyButtonColorStyle(exitButton);

		ApplyButtonColorStyleInPanel(gameModeSelectPanel);
		ApplyButtonColorStyleInPanel(stageSelectPanel);
	}

	private void ApplyButtonColorStyleInPanel(GameObject panel)
	{
		if (panel == null) return;

		Button[] buttons = panel.GetComponentsInChildren<Button>(true);
		foreach (Button button in buttons)
		{
			ApplyButtonColorStyle(button);
		}
	}

	private void ApplyButtonColorStyle(Button button)
	{
		if (button == null) return;

		ColorBlock colors = button.colors;
		colors.highlightedColor = buttonHighlightedColor;
		colors.selectedColor = buttonSelectedColor;
		button.colors = colors;
	}

	private void ApplyButtonSoundFeedback()
	{
		ApplyButtonSoundFeedback(newGameButton);
		ApplyButtonSoundFeedback(settingButton);
		ApplyButtonSoundFeedback(exitButton);

		ApplyButtonSoundFeedbackInPanel(gameModeSelectPanel);
		ApplyButtonSoundFeedbackInPanel(stageSelectPanel);
		ApplyButtonSoundFeedbackInPanel(settingPanel);
	}

	private void ApplyButtonSoundFeedbackInPanel(GameObject panel)
	{
		if (panel == null) return;

		Button[] buttons = panel.GetComponentsInChildren<Button>(true);
		foreach (Button button in buttons)
		{
			ApplyButtonSoundFeedback(button);
		}
	}

	private void ApplyButtonSoundFeedback(Button button)
	{
		if (button == null) return;

		UIButtonSoundFeedback feedback = button.GetComponent<UIButtonSoundFeedback>();
		if (feedback == null)
		{
			feedback = button.gameObject.AddComponent<UIButtonSoundFeedback>();
		}

		feedback.Configure(buttonHoverSound, buttonClickSound, buttonHoverVolume, buttonClickVolume);
	}

	private float GetCurrentBgmVolume()
	{
		return BgmManager.Instance != null ? BgmManager.Instance._volume : 0.5f;
	}

	private float GetCurrentSfxVolume()
	{
		return SfxManager.Instance != null ? SfxManager.Instance._volume : 1f;
	}

	private void SetBgmVolume(float volume)
	{
		if (BgmManager.Instance != null)
		{
			BgmManager.Instance.SetMasterVolume(Mathf.Clamp01(volume));
		}
	}

	private void SetSfxVolume(float volume)
	{
		if (SfxManager.Instance != null)
		{
			SfxManager.Instance.SetMasterVolume(volume);
		}
	}

	private GameObject GetCurrentVisiblePanel()
	{
		if (mainMenuPanel != null && mainMenuPanel.activeSelf) return mainMenuPanel;
		if (gameModeSelectPanel != null && gameModeSelectPanel.activeSelf) return gameModeSelectPanel;
		if (stageSelectPanel != null && stageSelectPanel.activeSelf) return stageSelectPanel;
		return mainMenuPanel;
	}

	// [게임 시작] 모드 선택 패널 열기
	private void ClickGameStart()
	{
		ShowGameModeSelect();
	}

	// [스토리 모드] 처음부터 시작
	private void ClickStoryMode()
	{
		GameTime.ResetToNormal();

		// 이전 판의 플래그, 능력, 진행 상태가 남지 않도록 새 게임 상태로 되돌린다.
		GameSession.Reset();
		GameProgressSave.StartNewGame();

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene("Synopsis");
		}
	}

	// [이어하기] 마지막 스테이지부터 시작
	private void ClickContinue()
	{
		GameTime.ResetToNormal();

		string lastPlayedScene = GameProgressSave.GetLastPlayedScene();

		// 💡 만약 예외적으로 데이터가 비어있다면 함수를 실행하지 않고 탈출 (무한 로딩 방지)
		if (string.IsNullOrEmpty(lastPlayedScene)) return;

		if (SceneTransitionManager.Instance != null)
		{
			GameProgressSave.BeginContinueSession();
			SceneTransitionManager.Instance.LoadScene(lastPlayedScene);
		}
	}

	private void ClearContinueProgressFromMainMenu()
	{
		GameProgressSave.ClearSavedProgress();
		RefreshContinueButton();
		Debug.Log("[MainMenu] Continue save data cleared by F12.");
	}

	private void RefreshContinueButton()
	{
		if (continueButton != null)
		{
			continueButton.interactable = GameProgressSave.HasSavedScene();
		}
	}

	// [스테이지 선택] 패널 열기
	private void ClickStageSelect()
	{
		ShowStageSelect();
	}

	private void ClickBackFromModeSelect()
	{
		ShowMainMenu();
	}

	private void ClickSettings()
	{
		ShowSettings();
	}

	private void ClickBackFromSettings()
	{
		CloseSettingsPanel();
	}

	public void CloseSettingsPanel()
	{
		if (settingPanel != null) settingPanel.SetActive(false);

		if (_panelBeforeSettings != null)
		{
			_panelBeforeSettings.SetActive(true);
		}
		else
		{
			ShowMainMenu();
		}
	}

	public void ClickBackToMenu()
	{
		ShowGameModeSelect();
	}

	public void OpenMainMenuPanel()
	{
		ShowMainMenu();
	}

	public void OpenGameModeSelectPanel()
	{
		ShowGameModeSelect();
	}

	public void OpenStageSelectPanel()
	{
		ShowStageSelect();
	}

	// 💡 앞서 분리한 StageSelectController가 이 기능을 가져갔으므로 
	// 메인메뉴 스크립트에서는 이 함수를 지우거나 주석 처리하셔도 됩니다.
	public void ClickSelectStageButton(int stageNumber)
	{
		GameTime.ResetToNormal();
		string sceneName = "map1-" + stageNumber;
		GameProgressSave.BeginStageSelectSession(sceneName);
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(sceneName);
		}
	}

	// [게임 종료]
	private void ClickExit()
	{
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
	}
}

[RequireComponent(typeof(Button))]
public class UIButtonSoundFeedback : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
	[SerializeField] private AudioClip hoverSound;
	[SerializeField] private AudioClip clickSound;
	[SerializeField, Range(0f, 1f)] private float hoverVolume = 0.6f;
	[SerializeField, Range(0f, 1f)] private float clickVolume = 0.8f;
	[SerializeField] private bool playHoverOnlyWhenInteractable = true;
	[SerializeField] private bool playClickOnlyWhenInteractable = true;

	private Button _button;

	private void Awake()
	{
		_button = GetComponent<Button>();
	}

	public void Configure(AudioClip hoverClip, AudioClip clickClip, float hoverClipVolume, float clickClipVolume)
	{
		hoverSound = hoverClip;
		clickSound = clickClip;
		hoverVolume = Mathf.Clamp01(hoverClipVolume);
		clickVolume = Mathf.Clamp01(clickClipVolume);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (playHoverOnlyWhenInteractable && _button != null && !_button.interactable) return;

		Play(hoverSound, hoverVolume);
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (playClickOnlyWhenInteractable && _button != null && !_button.interactable) return;

		Play(clickSound, clickVolume);
	}

	private void Play(AudioClip clip, float volume)
	{
		if (clip == null) return;

		if (SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, volume);
		}
	}
}
