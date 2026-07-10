using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgressSave
{
	public const string LastPlayedSceneKey = "LastPlayedScene";
	private const string LegacyLastPlayedStageKey = "LastPlayedStage";
	private const string MapScenePrefix = "map";
	private const string FirstPlayableSceneName = "map1-1";

	public static string FirstPlayableScene => FirstPlayableSceneName;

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
		if (string.IsNullOrEmpty(sceneName))
		{
			return;
		}

		PlayerPrefs.SetString(LastPlayedSceneKey, sceneName);
		PlayerPrefs.Save();
	}

	public static void SaveCurrentSceneIfPlayableMap()
	{
		string sceneName = SceneManager.GetActiveScene().name;
		if (IsPlayableMapScene(sceneName))
		{
			SaveScene(sceneName);
		}
	}

	public static void StartNewGame()
	{
		SaveScene(FirstPlayableSceneName);
	}

	public static bool IsPlayableMapScene(string sceneName)
	{
		return !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith(MapScenePrefix);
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
