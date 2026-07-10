using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
	MainMenu,
	Playing,
	Paused,
	StageClear,
	GameOver
}

public class GameManager : MonoBehaviour
{
	public static GameManager Instance { get; private set; }

	[Header("Player Settings")]
	public GameObject playerPrefab;

	private PlayerSpawner _playerSpawner;
	private StageRestartManager _stageRestartManager;

	public bool IsPaused { get; set; }
	public event Action<bool> OnPauseToggled;

	public string lastPlayedScene { get; private set; } = "";

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			if (transform.parent == null)
			{
				DontDestroyOnLoad(gameObject);
			}

			EnsurePlayerSpawner();
			EnsureStageRestartManager();
		}
		else
		{
			Destroy(gameObject);
		}
	}

	private void EnsurePlayerSpawner()
	{
		_playerSpawner = GetComponent<PlayerSpawner>();
		if (_playerSpawner == null)
		{
			Debug.LogError("[GameManager] PlayerSpawner is missing on the GameManager prefab object.");
			return;
		}

		_playerSpawner.Initialize(playerPrefab);
	}

	private void EnsureStageRestartManager()
	{
		_stageRestartManager = GetComponent<StageRestartManager>();
		if (_stageRestartManager == null)
		{
			Debug.LogError("[GameManager] StageRestartManager is missing on the GameManager prefab object.");
		}
	}

	public void TogglePause()
	{
		IsPaused = !IsPaused;
		Time.timeScale = IsPaused ? 0f : 1f;
		OnPauseToggled?.Invoke(IsPaused);

		Debug.Log(IsPaused ? "Game Paused" : "Game Resumed");
	}

	public void RestartCurrentStage()
	{
		Time.timeScale = 1f;
		IsPaused = false;

		if (_stageRestartManager != null)
		{
			_stageRestartManager.RestartCurrentStage();
		}
		else
		{
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
		}
	}

	public void LoadMainMenu()
	{
		lastPlayedScene = SceneManager.GetActiveScene().name;
		GameProgressSave.SaveCurrentSceneIfPlayableMap();

		Time.timeScale = 1f;
		IsPaused = false;

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadMainMenu();
		}
		else
		{
			SceneManager.LoadScene("MainMenu");
		}
	}
}
