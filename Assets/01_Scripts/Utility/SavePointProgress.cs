using UnityEngine;

public static class SavePointProgress
{
	private const string BaseSceneKey = "SavePoint.BaseScene";
	private const string MiddleSceneKey = "SavePoint.MiddleScene";
	private const string PositionXKey = "SavePoint.PositionX";
	private const string PositionYKey = "SavePoint.PositionY";
	private const string PositionZKey = "SavePoint.PositionZ";
	private const string MiddleSuffix = "Middle";

	// Stage Select에서는 스토리 모드의 PlayerPrefs 체크포인트를 덮어쓰지 않고
	// 현재 선택 플레이가 끝날 때까지만 임시 체크포인트를 유지합니다.
	private static bool _hasStageSelectCheckpoint;
	private static string _stageSelectBaseSceneName = "";
	private static string _stageSelectMiddleSceneName = "";
	private static Vector3 _stageSelectPosition;

	public static bool TryActivate(string currentSceneName, Vector3 savePointPosition, out string middleSceneName)
	{
		middleSceneName = GetMiddleSceneName(currentSceneName);
		if (string.IsNullOrEmpty(middleSceneName))
		{
			return false;
		}

		if (!Application.CanStreamedLevelBeLoaded(middleSceneName))
		{
			Debug.LogError($"[SavePoint] Middle 씬을 로드할 수 없습니다: {middleSceneName}");
			return false;
		}

		string baseSceneName = RemoveMiddleSuffix(currentSceneName);
		if (GameProgressSave.IsStageSelectSession)
		{
			_hasStageSelectCheckpoint = true;
			_stageSelectBaseSceneName = baseSceneName;
			_stageSelectMiddleSceneName = middleSceneName;
			_stageSelectPosition = savePointPosition;
			return true;
		}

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

		restartSceneName = GetSavedMiddleSceneName();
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

		position = GameProgressSave.IsStageSelectSession
			? _stageSelectPosition
			: new Vector3(
				PlayerPrefs.GetFloat(PositionXKey),
				PlayerPrefs.GetFloat(PositionYKey),
				PlayerPrefs.GetFloat(PositionZKey));
		return true;
	}

	public static bool IsSavedBaseScene(string sceneName)
	{
		string savedBaseScene = GetSavedBaseSceneName();
		return !string.IsNullOrEmpty(savedBaseScene) && sceneName == savedBaseScene;
	}

	public static bool IsSavedMiddleScene(string sceneName)
	{
		string savedMiddleScene = GetSavedMiddleSceneName();
		return !string.IsNullOrEmpty(savedMiddleScene) && sceneName == savedMiddleScene;
	}

	public static void ClearStageSelectCheckpoint()
	{
		_hasStageSelectCheckpoint = false;
		_stageSelectBaseSceneName = "";
		_stageSelectMiddleSceneName = "";
		_stageSelectPosition = default;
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

		string baseSceneName = GetSavedBaseSceneName();
		string middleSceneName = GetSavedMiddleSceneName();
		return !string.IsNullOrEmpty(baseSceneName) &&
			(sceneName == baseSceneName || sceneName == middleSceneName);
	}

	private static string GetSavedBaseSceneName()
	{
		if (GameProgressSave.IsStageSelectSession)
		{
			return _hasStageSelectCheckpoint ? _stageSelectBaseSceneName : "";
		}

		return PlayerPrefs.GetString(BaseSceneKey, "");
	}

	private static string GetSavedMiddleSceneName()
	{
		if (GameProgressSave.IsStageSelectSession)
		{
			return _hasStageSelectCheckpoint ? _stageSelectMiddleSceneName : "";
		}

		return PlayerPrefs.GetString(MiddleSceneKey, "");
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
