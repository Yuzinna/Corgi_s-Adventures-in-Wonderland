using UnityEngine;

public static class SavePointProgress
{
	private const string BaseSceneKey = "SavePoint.BaseScene";
	private const string MiddleSceneKey = "SavePoint.MiddleScene";
	private const string PositionXKey = "SavePoint.PositionX";
	private const string PositionYKey = "SavePoint.PositionY";
	private const string PositionZKey = "SavePoint.PositionZ";
	private const string MiddleSuffix = "Middle";

	public static bool TryActivate(string currentSceneName, Vector3 savePointPosition, out string middleSceneName)
	{
		middleSceneName = GetMiddleSceneName(currentSceneName);
		if (GameProgressSave.IsStageSelectSession || string.IsNullOrEmpty(middleSceneName))
		{
			return false;
		}

		if (!Application.CanStreamedLevelBeLoaded(middleSceneName))
		{
			Debug.LogError($"[SavePoint] Middle 씬을 로드할 수 없습니다: {middleSceneName}");
			return false;
		}

		string baseSceneName = RemoveMiddleSuffix(currentSceneName);
		PlayerPrefs.SetString(BaseSceneKey, baseSceneName);
		PlayerPrefs.SetString(MiddleSceneKey, middleSceneName);
		PlayerPrefs.SetFloat(PositionXKey, savePointPosition.x);
		PlayerPrefs.SetFloat(PositionYKey, savePointPosition.y);
		PlayerPrefs.SetFloat(PositionZKey, savePointPosition.z);
		PlayerPrefs.Save();

		// 저장 직후 게임을 종료해도 이어하기가 Middle 씬에서 시작되도록 합니다.
		GameProgressSave.SaveScene(middleSceneName);
		return true;
	}

	public static bool TryGetRestartSceneName(string currentSceneName, out string restartSceneName)
	{
		restartSceneName = "";
		if (!MatchesSavedScene(currentSceneName))
		{
			return false;
		}

		restartSceneName = PlayerPrefs.GetString(MiddleSceneKey, "");
		return !string.IsNullOrEmpty(restartSceneName) &&
			Application.CanStreamedLevelBeLoaded(restartSceneName);
	}

	public static bool TryGetSpawnPosition(string currentSceneName, out Vector3 position)
	{
		position = default;
		if (!IsSavedMiddleScene(currentSceneName))
		{
			return false;
		}

		position = new Vector3(
			PlayerPrefs.GetFloat(PositionXKey),
			PlayerPrefs.GetFloat(PositionYKey),
			PlayerPrefs.GetFloat(PositionZKey));
		return true;
	}

	public static bool IsSavedBaseScene(string sceneName)
	{
		string savedBaseScene = PlayerPrefs.GetString(BaseSceneKey, "");
		return !string.IsNullOrEmpty(savedBaseScene) && sceneName == savedBaseScene;
	}

	public static bool IsSavedMiddleScene(string sceneName)
	{
		string savedMiddleScene = PlayerPrefs.GetString(MiddleSceneKey, "");
		return !string.IsNullOrEmpty(savedMiddleScene) && sceneName == savedMiddleScene;
	}

	public static void ClearCheckpoint()
	{
		PlayerPrefs.DeleteKey(BaseSceneKey);
		PlayerPrefs.DeleteKey(MiddleSceneKey);
		PlayerPrefs.DeleteKey(PositionXKey);
		PlayerPrefs.DeleteKey(PositionYKey);
		PlayerPrefs.DeleteKey(PositionZKey);
		PlayerPrefs.Save();
	}

	private static bool MatchesSavedScene(string sceneName)
	{
		if (string.IsNullOrEmpty(sceneName))
		{
			return false;
		}

		string baseSceneName = PlayerPrefs.GetString(BaseSceneKey, "");
		string middleSceneName = PlayerPrefs.GetString(MiddleSceneKey, "");
		return !string.IsNullOrEmpty(baseSceneName) &&
			(sceneName == baseSceneName || sceneName == middleSceneName);
	}

	private static string GetMiddleSceneName(string sceneName)
	{
		if (string.IsNullOrEmpty(sceneName))
		{
			return "";
		}

		return sceneName.EndsWith(MiddleSuffix)
			? sceneName
			: sceneName + MiddleSuffix;
	}

	private static string RemoveMiddleSuffix(string sceneName)
	{
		if (!string.IsNullOrEmpty(sceneName) && sceneName.EndsWith(MiddleSuffix))
		{
			return sceneName.Substring(0, sceneName.Length - MiddleSuffix.Length);
		}

		return sceneName;
	}
}
