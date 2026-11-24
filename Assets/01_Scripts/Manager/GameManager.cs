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

	/// <summary>일시정지 메뉴가 열려 있는지. 시간을 멈추는 다른 이유(대화창, 재시작 연출)는 포함하지 않는다. 상태는 GameTime의 정지 목록에서 읽는다.</summary>
	public bool IsPaused => GameTime.IsFrozenBy(this);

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

	/// <summary>Esc 입력(PlayerInput의 Pause 액션)이 부르는 유일한 진입점. 하단 대화창이 열려 있는 동안은 Esc를 무시한다.</summary>
	public void TogglePause()
	{
		if (DialogueBox.IsOpen) return;

		SetPaused(!IsPaused);
	}

	/// <summary>일시정지를 켜거나 끈다. 시간은 GameTime이 멈추고 풀며, 다른 이유로 멈춰 있으면 풀어도 계속 멈춰 있다.</summary>
	public void SetPaused(bool paused)
	{
		if (paused == IsPaused) return;

		if (paused)
		{
			GameTime.Freeze(this);
		}
		else
		{
			GameTime.Unfreeze(this);
		}

		OnPauseToggled?.Invoke(paused);

		Debug.Log(paused ? "Game Paused" : "Game Resumed");
	}

	public void RestartCurrentStage()
	{
		GameTime.ResetToNormal();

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

		GameTime.ResetToNormal();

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
