using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 탐험형 방(RoomInfo가 있는 씬)의 일시정지 메뉴(progress.md 3-94장). PauseCanvas 프리팹 안의 WorldPause이고, 보이고 숨는 때는 <see cref="PauseMenuLogic"/>가 정한다
/// (옛 맵 Last/는 예전 화면 그대로). 모양은 메인 메뉴(Menu_Title)와 같다: 발바닥 표시가 붙는 줄, 갈무리 글꼴, 같은 설정 창.
/// - 보이는 것: "일시정지", 찾은 잃어버린 주민 수(n / 10)와 주민 칸(찾은 주민은 원래 그림, 못 찾은 주민은 그림자), 이어하기 / 설정 / 메인 메뉴로.
///   스테이지 번호, 방 이름, 예전 음량 막대는 없다(음량은 설정 창의 소리 쪽).
/// - 설정은 메인 메뉴와 같은 창(<see cref="TitleSettingsPanel"/>: 소리, 조작, 화면)이다. 메인 메뉴로는 확인 창을 거친다(마지막 저장 뒤의 진행은 사라진다).
/// - 키보드: 방향키로 고르고 Enter로 결정. Esc는 열린 창(설정, 확인)을 먼저 닫고(<see cref="TryConsumeBack"/>, GameManager.TogglePause가 부른다), 없으면 일시정지를 푼다.
/// HUD 알림과 능력 줄(sortingOrder 400) 위에 그리도록 자기 캔버스(420)를 갖는다. 조립은 메뉴 Tools/Corgi/Menu/Build World Pause Menu(PauseMenuSetup).
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class WorldPauseMenu : MonoBehaviour
{
	[Header("줄")]
	[Tooltip("제목, 찾은 주민, 줄이 든 창. 설정 창이나 확인 창이 열려 있는 동안은 숨긴다(창이 반투명이라 겹쳐 보이지 않게).")]
	[SerializeField] private GameObject window;
	[SerializeField] private Button resumeButton;
	[SerializeField] private Button settingsButton;
	[SerializeField] private Button mainMenuButton;

	[Header("찾은 주민")]
	[SerializeField] private TMP_Text villagerCount;

	[Tooltip("주민 칸. 순서는 LostVillagers.RescuedFlags와 같다.")]
	[SerializeField] private Image[] villagerIcons;

	[Tooltip("못 찾은 주민의 그림자 색.")]
	[SerializeField] private Color missingColor = new Color(0.1f, 0.09f, 0.16f, 0.85f);

	[Tooltip("{0} = 찾은 수, {1} = 전체 수.")]
	[SerializeField] private string villagerFormat = "찾은 주민  {0} / {1}";

	[Header("창")]
	[SerializeField] private TitleSettingsPanel settingsPanel;
	[SerializeField] private TitleConfirmDialog confirmDialog;
	[SerializeField, TextArea] private string mainMenuQuestion = "메인 메뉴로 돌아갈까?\n마지막으로 저장한 뒤의 진행은 사라진다.";
	[SerializeField] private string mainMenuYes = "메인 메뉴로";
	[SerializeField] private string mainMenuNo = "그만두기";

	[Header("소리")]
	[SerializeField] private AudioClip moveSound;
	[SerializeField] private AudioClip confirmSound;

	[SerializeField, Min(0f)] private float fadeSeconds = 0.12f;

	private static WorldPauseMenu s_shown;

	private CanvasGroup _group;
	private Coroutine _fade;
	private GameObject _lastSelection;
	private bool _shown;
	private bool _leaving;

	/// <summary>
	/// Esc(일시정지 키)가 들어왔을 때 GameManager.TogglePause가 먼저 부른다. 일시정지 메뉴 안의 창(설정, 확인)이 열려 있으면 그 창이 Esc를 받고 true를 돌려준다
	/// (일시정지를 풀지 않는다). 키를 바꾸는 중의 Esc는 바꾸기 취소라 창도 닫지 않는다.
	/// </summary>
	public static bool TryConsumeBack()
	{
		return s_shown != null && s_shown.HandleBack();
	}

	private void Awake()
	{
		_group = GetComponent<CanvasGroup>();
		_group.alpha = 0f;
		_group.interactable = false;
		_group.blocksRaycasts = false;

		if (resumeButton != null)
		{
			resumeButton.onClick.AddListener(Resume);
		}

		if (settingsButton != null)
		{
			settingsButton.onClick.AddListener(OpenSettings);
		}

		if (mainMenuButton != null)
		{
			mainMenuButton.onClick.AddListener(AskMainMenu);
		}

		BuildNavigation();
	}

	private void OnDisable()
	{
		if (s_shown == this)
		{
			s_shown = null;
		}
	}

	/// <summary>처음 상태(숨김)로 바로 돌린다. PauseMenuLogic이 방을 시작할 때 부른다.</summary>
	public void HideImmediate()
	{
		_shown = false;
		if (_fade != null)
		{
			StopCoroutine(_fade);
			_fade = null;
		}

		CloseChildPanels();
		gameObject.SetActive(false);
	}

	/// <summary>일시정지 상태를 따라 보이거나 숨는다(PauseMenuLogic이 프레임마다 부른다, 바뀔 때만 일한다).</summary>
	public void SetVisible(bool visible)
	{
		if (visible == _shown)
		{
			return;
		}

		_shown = visible;
		if (visible)
		{
			gameObject.SetActive(true);
			s_shown = this;
			_leaving = false;
			SetWindowVisible(true);
			RefreshVillagers();
			TitleSounds.Configure(moveSound, 0.6f, confirmSound, 0.8f);
			TitleSounds.Quiet(0.15f);
			_lastSelection = resumeButton != null ? resumeButton.gameObject : null;
			Select(_lastSelection);
			StartFade(1f);
			return;
		}

		if (s_shown == this)
		{
			s_shown = null;
		}

		CloseChildPanels();
		if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
			&& EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
		{
			EventSystem.current.SetSelectedGameObject(null);
		}

		StartFade(0f);
	}

	private void Update()
	{
		// 마우스로 빈 곳을 누르면 고른 칸이 사라진다. 키보드로 바로 이어 고를 수 있게 마지막 칸을 다시 고른다(메인 메뉴와 같다).
		EventSystem events = EventSystem.current;
		if (!_shown || _leaving || events == null)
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

		if (current != null && current.activeInHierarchy && IsRow(current))
		{
			_lastSelection = current;
			return;
		}

		Select(_lastSelection != null ? _lastSelection : (resumeButton != null ? resumeButton.gameObject : null));
	}

	private bool HandleBack()
	{
		if (_leaving)
		{
			return true;
		}

		TitlePanel top = TopPanel();
		if (top == null)
		{
			return false;
		}

		top.OnCancel();
		return true;
	}

	private TitlePanel TopPanel()
	{
		if (confirmDialog != null && confirmDialog.IsOpen) return confirmDialog;
		if (settingsPanel != null && settingsPanel.IsOpen) return settingsPanel;
		return null;
	}

	private void CloseChildPanels()
	{
		if (confirmDialog != null && confirmDialog.IsOpen)
		{
			confirmDialog.Close();
		}

		if (settingsPanel != null && settingsPanel.IsOpen)
		{
			settingsPanel.Close();
		}
	}

	// --- 줄 -------------------------------------------------------------------------------------------------------------------------

	private void Resume()
	{
		if (_leaving || TopPanel() != null)
		{
			return;
		}

		if (GameManager.Instance != null)
		{
			GameManager.Instance.SetPaused(false);
		}
	}

	private void OpenSettings()
	{
		if (_leaving || settingsPanel == null || TopPanel() != null)
		{
			return;
		}

		SetWindowVisible(false);
		settingsPanel.Open(() => ReturnTo(settingsButton));
	}

	private void AskMainMenu()
	{
		if (_leaving || TopPanel() != null)
		{
			return;
		}

		if (confirmDialog == null)
		{
			GoToMainMenu();
			return;
		}

		SetWindowVisible(false);
		confirmDialog.Show(mainMenuQuestion, mainMenuYes, mainMenuNo, GoToMainMenu, () => ReturnTo(mainMenuButton));
	}

	// 창(설정, 확인)이 닫혔다. 일시정지 창을 다시 보이고 그 창을 연 줄을 고른다(메뉴를 나가는 중이면 그대로 둔다).
	private void ReturnTo(Button row)
	{
		if (_leaving)
		{
			return;
		}

		SetWindowVisible(true);
		if (_shown)
		{
			Select(row != null ? row.gameObject : null);
		}
	}

	private void SetWindowVisible(bool visible)
	{
		if (window != null && window.activeSelf != visible)
		{
			window.SetActive(visible);
		}
	}

	private void GoToMainMenu()
	{
		_leaving = true;
		PauseMenuLogic logic = GetComponentInParent<PauseMenuLogic>(true);
		if (logic != null)
		{
			logic.GoToMainMenu();
			return;
		}

		GameTime.ResetToNormal();
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadMainMenu();
		}
	}

	private bool IsRow(GameObject target)
	{
		return (resumeButton != null && target == resumeButton.gameObject)
			|| (settingsButton != null && target == settingsButton.gameObject)
			|| (mainMenuButton != null && target == mainMenuButton.gameObject);
	}

	private void BuildNavigation()
	{
		Selectable[] rows = { resumeButton, settingsButton, mainMenuButton };
		for (int i = 0; i < rows.Length; i++)
		{
			if (rows[i] == null)
			{
				continue;
			}

			rows[i].navigation = new Navigation
			{
				mode = Navigation.Mode.Explicit,
				selectOnUp = rows[(i + rows.Length - 1) % rows.Length],
				selectOnDown = rows[(i + 1) % rows.Length],
			};
		}
	}

	// --- 찾은 주민 ------------------------------------------------------------------------------------------------------------------

	private void RefreshVillagers()
	{
		int found = LostVillagers.CountRescued(GameFlags.Has);
		if (villagerCount != null)
		{
			villagerCount.text = string.Format(villagerFormat, found, LostVillagers.Total);
		}

		if (villagerIcons == null)
		{
			return;
		}

		for (int i = 0; i < villagerIcons.Length; i++)
		{
			Image icon = villagerIcons[i];
			if (icon == null)
			{
				continue;
			}

			bool rescued = i < LostVillagers.RescuedFlags.Count && GameFlags.Has(LostVillagers.RescuedFlags[i]);
			icon.color = rescued ? Color.white : missingColor;
		}
	}

	// --- 보이기 ---------------------------------------------------------------------------------------------------------------------

	private static void Select(GameObject target)
	{
		if (EventSystem.current == null)
		{
			return;
		}

		EventSystem.current.SetSelectedGameObject(null);
		if (target != null)
		{
			EventSystem.current.SetSelectedGameObject(target);
		}
	}

	private void StartFade(float target)
	{
		if (_fade != null)
		{
			StopCoroutine(_fade);
			_fade = null;
		}

		if (!gameObject.activeInHierarchy)
		{
			_group.alpha = target;
			return;
		}

		_fade = StartCoroutine(Fade(target));
	}

	private IEnumerator Fade(float target)
	{
		// 일시정지 중이라 시간이 멈춰 있다(멈추지 않은 시간으로 센다).
		_group.interactable = target > 0f;
		_group.blocksRaycasts = target > 0f;

		float start = _group.alpha;
		float elapsed = 0f;
		while (elapsed < fadeSeconds)
		{
			elapsed += Time.unscaledDeltaTime;
			_group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / Mathf.Max(0.0001f, fadeSeconds)));
			yield return null;
		}

		_group.alpha = target;
		_fade = null;
		if (target <= 0f)
		{
			gameObject.SetActive(false);
		}
	}
}
