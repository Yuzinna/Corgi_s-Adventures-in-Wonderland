using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
	[Header("버튼 연결")]
	[SerializeField] private Button newGameButton;
	[SerializeField] private Button continueButton;
	[SerializeField] private Button stageSelectButton;
	[SerializeField] private Button exitButton;

	[Header("연결할 패널")]
	[SerializeField] private GameObject mainMenuPanel;
	[SerializeField] private GameObject stageSelectPanel;

	private void Start()
	{
		// 1. 버튼 이벤트 연결
		if (newGameButton != null) newGameButton.onClick.AddListener(ClickNewGame);
		if (continueButton != null) continueButton.onClick.AddListener(ClickContinue);
		if (stageSelectButton != null) stageSelectButton.onClick.AddListener(ClickStageSelect);
		if (exitButton != null) exitButton.onClick.AddListener(ClickExit);

		// 2. 패널 초기 상태 설정 (깔끔하게 한 번만)
		if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(false);

		// 3. 💡 이어하기 버튼 활성화 세팅 (수정된 핵심 로직)
		if (continueButton != null)
		{
			continueButton.interactable = GameProgressSave.HasSavedScene();
		}
	}

	// [새로시작] 처음부터 시작
	private void ClickNewGame()
	{
		Time.timeScale = 1f;

		GameProgressSave.StartNewGame();

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene("Synopsis");
		}
	}

	// [이어하기] 마지막 스테이지부터 시작
	private void ClickContinue()
	{
		Time.timeScale = 1f;

		string lastPlayedScene = GameProgressSave.GetLastPlayedScene();

		// 💡 만약 예외적으로 데이터가 비어있다면 함수를 실행하지 않고 탈출 (무한 로딩 방지)
		if (string.IsNullOrEmpty(lastPlayedScene)) return;

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(lastPlayedScene);
		}
	}

	// [스테이지 선택] 패널 열기
	private void ClickStageSelect()
	{
		if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(true);
	}

	public void ClickBackToMenu()
	{
		if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
		if (stageSelectPanel != null) stageSelectPanel.SetActive(false);
	}

	// 💡 앞서 분리한 StageSelectController가 이 기능을 가져갔으므로 
	// 메인메뉴 스크립트에서는 이 함수를 지우거나 주석 처리하셔도 됩니다.
	public void ClickSelectStageButton(int stageNumber)
	{
		Time.timeScale = 1f;
		string sceneName = "map1-" + stageNumber;
		GameProgressSave.SaveScene(sceneName);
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
