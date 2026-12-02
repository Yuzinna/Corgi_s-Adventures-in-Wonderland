using System;
using UnityEngine;
using UnityEngine.SceneManagement;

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

	private void Update()
	{
		// 플레이 시간: 탐험형 방에 있는 동안 센다(일시정지 메뉴를 연 동안은 빼고 대화와 연출은 넣는다).
		// 세이브 포인트에서 함께 저장되고 메인 메뉴의 이어하기 칸에 보인다(progress.md 3-85장). 창을 내렸다 올린 한 프레임은 1초까지만 센다.
		if (Instance == this && RoomInfo.HasActiveRoom && !IsPaused)
		{
			GameSession.PlayTime += Mathf.Min(Time.unscaledDeltaTime, 1f);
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

	/// <summary>
	/// Esc 입력(PlayerInput의 Pause 액션)이 부르는 유일한 진입점. 하단 대화창이 열려 있거나 엔딩 장막(ScreenCurtain)이 덮여 있는 동안은 Esc를 무시한다.
	/// 일시정지 메뉴 안의 창(설정, 확인)이 열려 있으면 Esc는 그 창을 닫는다(<see cref="WorldPauseMenu.TryConsumeBack"/>, progress.md 3-94장).
	/// </summary>
	public void TogglePause()
	{
		if (DialogueBox.IsOpen || ScreenCurtain.IsCovering) return;
		if (IsPaused && WorldPauseMenu.TryConsumeBack()) return;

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
			SceneManager.LoadScene(SceneTransitionManager.MainMenuSceneFor(lastPlayedScene));
		}
	}
}
