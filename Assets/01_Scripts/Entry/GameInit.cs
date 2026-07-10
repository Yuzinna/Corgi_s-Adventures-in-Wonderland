using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameInit : MonoBehaviour
{
	[Header("Player Settings")]
	[Tooltip("플레이어 프리팹을 연결합니다.")]
	public GameObject playerPrefab;

	public static GameInit Instance { get; private set; }

	public event Action OnInitCompleted;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			DontDestroyOnLoad(gameObject);
		}
		else
		{
			Destroy(gameObject);
		}
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		InitGame();
		StartFadeIn();
	}

	public void InitGame()
	{
		PlayerSpawner spawner = PlayerSpawner.Instance;
		if (spawner == null)
		{
			spawner = GetComponentInChildren<PlayerSpawner>();
		}

		if (spawner == null)
		{
			Debug.LogError("[GameInit] PlayerSpawner is missing on the Init prefab.");
			return;
		}

		spawner.Initialize(playerPrefab);
		spawner.SpawnPlayerAndSetupCamera();
		OnInitCompleted?.Invoke();
	}

	public void StartFadeIn()
	{
		// SceneTransitionManager handles scene fade-in through its sceneLoaded subscription.
	}
}
