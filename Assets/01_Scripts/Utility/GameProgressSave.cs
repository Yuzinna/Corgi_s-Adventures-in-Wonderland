using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgressSave
{
	public const string LastPlayedSceneKey = "LastPlayedScene";
	private const string LegacyLastPlayedStageKey = "LastPlayedStage";
	private const string MapScenePrefix = "map";
	// 새 게임을 시작하는 첫 방(탐험형 튜토리얼 1). Synopsis 씬의 IntroCutscene.nextSceneName과 같은 이름이어야 한다.
	private const string FirstPlayableSceneName = "Meadow_Start";
	private const string MainMenuSceneName = "MainMenu";

	private static bool _isStageSelectSession;
	private static bool _openStageSelectPanelOnMainMenu;
	private static int _stageSelectReturnChapterIndex = -1;

	public static string FirstPlayableScene => FirstPlayableSceneName;
	public static bool IsStageSelectSession => _isStageSelectSession;

	public static bool HasSavedScene()
	{
		return !string.IsNullOrEmpty(GetLastPlayedScene());
	}

	public static string GetLastPlayedScene()
	{
		string savedScene = PlayerPrefs.GetString(LastPlayedSceneKey, "");
		if (!string.IsNullOrEmpty(savedScene))
		{
			return savedScene;
		}

		return GetLegacySavedScene();
	}

	public static void SaveScene(string sceneName)
	{
		if (_isStageSelectSession)
		{
			return;
		}

		if (string.IsNullOrEmpty(sceneName))
		{
			return;
		}

		PlayerPrefs.SetString(LastPlayedSceneKey, sceneName);
		PlayerPrefs.Save();
	}

	public static void ClearSavedProgress()
	{
		PlayerPrefs.DeleteKey(LastPlayedSceneKey);
		PlayerPrefs.DeleteKey(LegacyLastPlayedStageKey);
		SavePointProgress.ClearCheckpoint();
		PlayerPrefs.Save();

		_isStageSelectSession = false;
		_openStageSelectPanelOnMainMenu = false;
		_stageSelectReturnChapterIndex = -1;
	}

	public static void SaveCurrentSceneIfPlayableMap()
	{
		if (_isStageSelectSession)
		{
			return;
		}

		string sceneName = SceneManager.GetActiveScene().name;
		if (IsPlayableMapScene(sceneName))
		{
			SaveScene(sceneName);
		}
	}

	public static void StartNewGame()
	{
		BeginStorySession();
		SavePointProgress.ClearCheckpoint();
		SaveScene(FirstPlayableSceneName);
	}

	public static void BeginStorySession()
	{
		SavePointProgress.ClearStageSelectCheckpoint();
		_isStageSelectSession = false;
		_openStageSelectPanelOnMainMenu = false;
		_stageSelectReturnChapterIndex = -1;
	}

	public static void BeginContinueSession()
	{
		SavePointProgress.ClearStageSelectCheckpoint();
		_isStageSelectSession = false;
		_openStageSelectPanelOnMainMenu = false;
		_stageSelectReturnChapterIndex = -1;
	}

	public static void BeginStageSelectSession(string sceneName)
	{
		SavePointProgress.ClearStageSelectCheckpoint();
		_isStageSelectSession = true;
		_openStageSelectPanelOnMainMenu = false;
		_stageSelectReturnChapterIndex = GetChapterIndexFromSceneName(sceneName);
	}

	public static void RequestStageSelectReturnToMenu()
	{
		if (!_isStageSelectSession)
		{
			return;
		}

		SavePointProgress.ClearStageSelectCheckpoint();
		_openStageSelectPanelOnMainMenu = true;
		_isStageSelectSession = false;
	}

	public static bool ConsumeOpenStageSelectPanelOnMainMenu()
	{
		if (SceneManager.GetActiveScene().name != MainMenuSceneName)
		{
			return false;
		}

		bool shouldOpen = _openStageSelectPanelOnMainMenu;
		_openStageSelectPanelOnMainMenu = false;
		return shouldOpen;
	}

	public static bool TryConsumeStageSelectReturnChapterIndex(out int chapterIndex)
	{
		chapterIndex = _stageSelectReturnChapterIndex;
		if (chapterIndex < 0)
		{
			chapterIndex = 0;
			return false;
		}

		_stageSelectReturnChapterIndex = -1;
		return true;
	}

	public static bool IsPlayableMapScene(string sceneName)
	{
		return !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith(MapScenePrefix);
	}

	private static int GetChapterIndexFromSceneName(string sceneName)
	{
		if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith(MapScenePrefix))
		{
			return 0;
		}

		string remaining = sceneName.Substring(MapScenePrefix.Length);
		if (remaining.Length == 0 || !int.TryParse(remaining[0].ToString(), out int chapterNumber))
		{
			return 0;
		}

		return Mathf.Clamp(chapterNumber - 1, 0, 2);
	}

	private static string GetLegacySavedScene()
	{
		string legacyStage = PlayerPrefs.GetString(LegacyLastPlayedStageKey, "");
		if (!string.IsNullOrEmpty(legacyStage))
		{
			if (legacyStage.StartsWith(MapScenePrefix))
			{
				return legacyStage;
			}

			return MapScenePrefix + legacyStage;
		}

		int legacyStageNumber = PlayerPrefs.GetInt(LegacyLastPlayedStageKey, 0);
		if (legacyStageNumber > 0)
		{
			return MapScenePrefix + "1-" + legacyStageNumber;
		}

		return "";
	}
}
