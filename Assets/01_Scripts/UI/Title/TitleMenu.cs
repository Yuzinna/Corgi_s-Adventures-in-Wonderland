using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 탐험형 게임의 메인 메뉴(씬 World/MainMenu/Menu_Title, 빌드 0번, progress.md 3-85장).
/// 이어하기: 세이브(save_1.json)를 불러와 저장한 세이브 포인트에서 시작한다. 세이브가 없으면 흐리게 보이고 고를 수 없다.
/// 처음부터: 프롤로그(Menu_Prologue, <see cref="PrologueDirector"/>) → 튜토리얼 1. 세이브가 있으면 먼저 묻는다(세이브는 새 게임에서 처음 저장할 때 덮어쓴다, 동굴이야기와 같다).
/// 설정(소리, 조작, 화면), 만든 사람들, 게임 종료. 키보드(방향키와 Enter, Esc)와 마우스 모두 된다.
/// 배경(<see cref="TitleBackdrop"/>)은 세이브에서 되찾은 지역만큼 색이 돌아와 있다.
/// </summary>
public class TitleMenu : MonoBehaviour
{
	[Header("메뉴")]
	[SerializeField] private Button continueButton;
	[SerializeField] private Button newGameButton;
	[SerializeField] private Button settingsButton;
	[SerializeField] private Button creditsButton;
	[SerializeField] private Button quitButton;

	[Header("이어하기 칸")]
	[Tooltip("세이브 포인트의 방과 플레이 시간.")]
	[SerializeField] private TMP_Text continueInfo;
	[Tooltip("되찾은 지역 보석: 초원, 동굴, 분홍 산맥 순서.")]
	[SerializeField] private Image[] areaGems;
	[SerializeField] private Sprite[] litGemSprites;
	[SerializeField] private Sprite emptyGemSprite;
	[Tooltip("찾은 주민 수(0명이면 숨긴다).")]
	[SerializeField] private TMP_Text villagerInfo;

	[Header("창")]
	[SerializeField] private TitleSettingsPanel settingsPanel;
	[SerializeField] private TitleCreditsPanel creditsPanel;
	[SerializeField] private TitleConfirmDialog confirmDialog;

	[Header("그 밖")]
	[SerializeField] private TitleBackdrop backdrop;
	[Tooltip("메뉴 전체(나타날 때 서서히 보인다).")]
	[SerializeField] private CanvasGroup menuGroup;
	[Tooltip("화면 아래의 짧은 알림(세이브를 읽지 못했을 때 등).")]
	[SerializeField] private TMP_Text messageText;
	[SerializeField] private InputSystemUIInputModule uiInputModule;

	[Header("소리")]
	[SerializeField] private AudioClip moveSound;
	[SerializeField, Range(0f, 1f)] private float moveVolume = 0.6f;
	[SerializeField] private AudioClip confirmSound;
	[SerializeField, Range(0f, 1f)] private float confirmVolume = 0.8f;

	[Header("씬")]
	[Tooltip("처음부터를 고르면 가는 씬(프롤로그 Menu_Prologue, progress.md 3-87장. 끝나면 튜토리얼 1로 간다).")]
	[SerializeField] private string newGameScene = "Menu_Prologue";

	[SerializeField, Min(0f)] private float fadeInSeconds = 0.8f;

	private bool _hasSave;
	private bool _busy;
	private GameObject _lastMenuSelection;
	private float _messageUntil;

	private void Start()
	{
		GameTime.ResetToNormal();
		TitleSounds.Configure(moveSound, moveVolume, confirmSound, confirmVolume);
		TitleSounds.Quiet(0.5f);

		Bind(continueButton, OnContinue);
		Bind(newGameButton, OnNewGame);
		Bind(settingsButton, OnSettings);
		Bind(creditsButton, OnCredits);
		Bind(quitButton, OnQuit);

		HidePanel(settingsPanel);
		HidePanel(creditsPanel);
		HidePanel(confirmDialog);

		SaveSummary summary = ReadSave();
		ShowSaveInfo(summary);
		if (backdrop != null)
		{
			backdrop.Apply(summary);
		}

		BuildMenuNavigation();
		SelectMenu(_hasSave ? continueButton : newGameButton);
		SetMessage(string.Empty, 0f);
		StartCoroutine(FadeIn());
	}

	private void OnEnable()
	{
		InputAction cancel = CancelAction;
		if (cancel != null)
		{
			cancel.performed += OnCancelPerformed;
		}
	}

	private void OnDisable()
	{
		InputAction cancel = CancelAction;
		if (cancel != null)
		{
			cancel.performed -= OnCancelPerformed;
		}
	}

	private InputAction CancelAction => uiInputModule != null && uiInputModule.cancel != null ? uiInputModule.cancel.action : null;

	private void Update()
	{
		if (messageText != null && messageText.text.Length > 0 && Time.unscaledTime > _messageUntil)
		{
			messageText.text = string.Empty;
		}

		// 마우스로 빈 곳을 누르면 고른 칸이 사라진다. 키보드로 바로 이어 고를 수 있게 마지막 칸을 다시 고른다.
		EventSystem events = EventSystem.current;
		if (events == null || _busy)
		{
			return;
		}

		GameObject current = events.currentSelectedGameObject;
		TitlePanel top = TopPanel();
		if (top != null)
		{
			if (current == null || !current.activeInHierarchy || !current.transform.IsChildOf(top.transform))
			{
				GameObject fallback = top.SelectionFallback();
				if (fallback != null && fallback != current)
				{
					events.SetSelectedGameObject(fallback);
				}
			}

			return;
		}

		if (current != null && current.activeInHierarchy && IsMenuButton(current))
		{
			_lastMenuSelection = current;
			return;
		}

		if (current == null || !current.activeInHierarchy)
		{
			SelectMenu(_lastMenuSelection != null ? _lastMenuSelection.GetComponent<Selectable>() : newGameButton);
		}
	}

	private void OnCancelPerformed(InputAction.CallbackContext context)
	{
		if (_busy)
		{
			return;
		}

		TitlePanel top = TopPanel();
		if (top != null)
		{
			top.OnCancel();
			return;
		}

		// 메뉴에서 Esc는 "게임 종료" 칸으로 옮겨 간다(바로 끄지 않는다).
		SelectMenu(quitButton);
	}

	private TitlePanel TopPanel()
	{
		if (confirmDialog != null && confirmDialog.IsOpen) return confirmDialog;
		if (settingsPanel != null && settingsPanel.IsOpen) return settingsPanel;
		if (creditsPanel != null && creditsPanel.IsOpen) return creditsPanel;
		return null;
	}

	// --- 세이브 ----------------------------------------------------------------------------------------------------------------------

	private SaveSummary ReadSave()
	{
		_hasSave = false;
		if (!SaveSystem.Exists())
		{
			return null;
		}

		if (!SaveSystem.TryLoad(out SaveData data) || string.IsNullOrEmpty(data.sceneName))
		{
			return null;
		}

		_hasSave = true;
		return SaveSummary.From(data);
	}

	private void ShowSaveInfo(SaveSummary summary)
	{
		if (continueButton != null)
		{
			continueButton.interactable = _hasSave;
		}

		if (continueInfo != null)
		{
			continueInfo.text = summary != null
				? PlaceName(summary) + "   " + SaveSummary.FormatPlayTime(summary.PlayTime)
				: SaveSystem.Exists() ? "세이브를 읽지 못했다" : "아직 기록이 없다";
		}

		bool[] restored = summary != null
			? new[] { summary.MeadowRestored, summary.CaveRestored, summary.PinkMountainRestored }
			: new bool[3];
		for (int i = 0; areaGems != null && i < areaGems.Length; i++)
		{
			if (areaGems[i] == null)
			{
				continue;
			}

			areaGems[i].gameObject.SetActive(summary != null);
			areaGems[i].sprite = restored[i] && litGemSprites != null && i < litGemSprites.Length ? litGemSprites[i] : emptyGemSprite;
		}

		if (villagerInfo != null)
		{
			bool show = summary != null && summary.VillagersRescued > 0;
			villagerInfo.gameObject.SetActive(show);
			if (show)
			{
				villagerInfo.text = "주민 " + summary.VillagersRescued + "/" + LostVillagers.Total;
			}
		}
	}

	/// <summary>세이브 포인트가 있는 방 이름. 옛 세이브(방 이름 없음)는 씬 이름의 앞부분으로 지역 이름을 쓴다.</summary>
	private static string PlaceName(SaveSummary summary)
	{
		if (!string.IsNullOrEmpty(summary.RoomName))
		{
			return summary.RoomName;
		}

		string scene = summary.SceneName ?? string.Empty;
		RoomArea area = scene.StartsWith("Hub_") ? RoomArea.Hub
			: scene.StartsWith("Meadow_") ? RoomArea.Meadow
			: scene.StartsWith("Cave_") ? RoomArea.Cave
			: scene.StartsWith("PinkMountain_") ? RoomArea.PinkMountain
			: scene.StartsWith("Final_") ? RoomArea.Final
			: RoomArea.None;
		string label = RoomInfo.AreaLabel(area);
		return string.IsNullOrEmpty(label) ? scene : label;
	}

	// --- 메뉴 동작 -------------------------------------------------------------------------------------------------------------------

	private void OnContinue()
	{
		if (_busy || !_hasSave)
		{
			return;
		}

		GameSession.Reset();
		if (!GameSession.LoadFromDisk())
		{
			SetMessage("세이브를 읽지 못했다.", 3f);
			return;
		}

		string scene = GameSession.SceneName;
		if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
		{
			SetMessage("세이브한 방(" + scene + ")을 찾지 못했다. 빌드 설정을 확인하세요.", 4f);
			GameSession.Reset();
			return;
		}

		_busy = true;
		SetMenuInteractable(false);
		if (SceneTransitionManager.Instance != null)
		{
			// 저장한 세이브 포인트(입구 ID)에서 나타난다. 방 이동과 같은 길(PlayerSpawner, 방 기억)을 쓴다.
			SceneTransitionManager.Instance.LoadRoom(scene, GameSession.SavePointId, 0.6f);
		}
		else
		{
			GameSession.IsExploration = true;
			GameSession.PendingEntranceId = GameSession.SavePointId;
			SceneManager.LoadScene(scene);
		}
	}

	private void OnNewGame()
	{
		if (_busy)
		{
			return;
		}

		if (_hasSave && confirmDialog != null)
		{
			OpenPanel(() => confirmDialog.Show(
				"처음부터 시작할까요?\n<size=75%>지금 기록은 새 게임에서 처음 저장할 때 지워진다.</size>",
				"처음부터", "그만두기", StartNewGame, () => SelectMenu(newGameButton)));
			return;
		}

		StartNewGame();
	}

	private void StartNewGame()
	{
		if (_busy)
		{
			return;
		}

		_busy = true;
		SetMenuInteractable(false);
		GameTime.ResetToNormal();
		// 이전 판의 플래그, 능력, 진행 상태가 남지 않도록 새 게임 상태로 되돌린다. 디스크의 세이브는 첫 저장 때 덮어쓴다.
		GameSession.Reset();

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(newGameScene);
		}
		else
		{
			SceneManager.LoadScene(newGameScene);
		}
	}

	private void OnSettings()
	{
		if (!_busy && settingsPanel != null)
		{
			OpenPanel(() => settingsPanel.Open(() => SelectMenu(settingsButton)));
		}
	}

	private void OnCredits()
	{
		if (!_busy && creditsPanel != null)
		{
			OpenPanel(() => creditsPanel.Open(() => SelectMenu(creditsButton)));
		}
	}

	private void OnQuit()
	{
		if (_busy)
		{
			return;
		}

		_busy = true;
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit();
#endif
	}

	// --- 도우미 ----------------------------------------------------------------------------------------------------------------------

	private void OpenPanel(System.Action open)
	{
		open();
	}

	private void SelectMenu(Selectable target)
	{
		if (target == null || EventSystem.current == null)
		{
			return;
		}

		if (!target.IsInteractable())
		{
			target = newGameButton;
		}

		EventSystem.current.SetSelectedGameObject(null);
		EventSystem.current.SetSelectedGameObject(target.gameObject);
		_lastMenuSelection = target.gameObject;
	}

	private bool IsMenuButton(GameObject target)
	{
		return (continueButton != null && target == continueButton.gameObject)
			|| (newGameButton != null && target == newGameButton.gameObject)
			|| (settingsButton != null && target == settingsButton.gameObject)
			|| (creditsButton != null && target == creditsButton.gameObject)
			|| (quitButton != null && target == quitButton.gameObject);
	}

	/// <summary>위아래로만 옮겨 다니고, 고를 수 없는 이어하기는 건너뛴다. 맨 끝에서는 반대쪽 끝으로 돈다.</summary>
	private void BuildMenuNavigation()
	{
		System.Collections.Generic.List<Selectable> items = new System.Collections.Generic.List<Selectable>();
		foreach (Button button in new[] { continueButton, newGameButton, settingsButton, creditsButton, quitButton })
		{
			if (button != null && button.IsInteractable())
			{
				items.Add(button);
			}
		}

		for (int i = 0; i < items.Count; i++)
		{
			items[i].navigation = new Navigation
			{
				mode = Navigation.Mode.Explicit,
				selectOnUp = items[(i - 1 + items.Count) % items.Count],
				selectOnDown = items[(i + 1) % items.Count],
			};
		}
	}

	private void SetMenuInteractable(bool interactable)
	{
		if (menuGroup != null)
		{
			menuGroup.interactable = interactable;
		}
	}

	private void SetMessage(string text, float seconds)
	{
		if (messageText == null)
		{
			return;
		}

		messageText.text = text;
		_messageUntil = Time.unscaledTime + seconds;
	}

	private static void Bind(Button button, UnityEngine.Events.UnityAction action)
	{
		if (button != null)
		{
			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(action);
		}
	}

	private static void HidePanel(TitlePanel panel)
	{
		if (panel != null)
		{
			CanvasGroup group = panel.GetComponent<CanvasGroup>();
			if (group != null)
			{
				group.alpha = 0f;
				group.interactable = false;
				group.blocksRaycasts = false;
			}

			panel.gameObject.SetActive(false);
		}
	}

	private IEnumerator FadeIn()
	{
		if (menuGroup == null)
		{
			yield break;
		}

		menuGroup.alpha = 0f;
		float elapsed = 0f;
		while (elapsed < fadeInSeconds)
		{
			elapsed += Time.unscaledDeltaTime;
			menuGroup.alpha = Mathf.Clamp01(elapsed / fadeInSeconds);
			yield return null;
		}

		menuGroup.alpha = 1f;
	}
}
