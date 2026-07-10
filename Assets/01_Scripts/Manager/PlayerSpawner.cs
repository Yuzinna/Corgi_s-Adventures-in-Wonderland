using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns player spawn/reposition and Cinemachine target setup after scene loads.
/// GameManager keeps game state responsibility, while PlayerSpawner owns player placement.
/// </summary>
public class PlayerSpawner : MonoBehaviour
{
	public static PlayerSpawner Instance { get; private set; }

	[Header("Player Settings")]
	[SerializeField] private GameObject playerPrefab;

	private GameObject _playerInstance;
	private bool _hasWarnedMissingPrefab;

	public GameObject PlayerInstance => _playerInstance;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			if (transform.parent == null)
			{
				DontDestroyOnLoad(gameObject);
			}
		}
		else if (Instance != this)
		{
			Destroy(this);
		}
	}

	private void OnEnable()
	{
		if (Instance != this)
		{
			return;
		}

		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void Start()
	{
		SpawnPlayerAndSetupCamera();
	}

	public void Initialize(GameObject prefab)
	{
		if (prefab != null)
		{
			playerPrefab = prefab;
			_hasWarnedMissingPrefab = false;
		}
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		SpawnPlayerAndSetupCamera();
	}

	public void SpawnPlayerAndSetupCamera()
	{
		if (playerPrefab == null)
		{
			if (!_hasWarnedMissingPrefab)
			{
				Debug.LogWarning("[PlayerSpawner] Missing player prefab. Spawn skipped.");
				_hasWarnedMissingPrefab = true;
			}
			return;
		}

		GameObject startObj = GameObject.FindWithTag("PlayerStart");
		if (startObj == null)
		{
			return;
		}

		GameProgressSave.SaveCurrentSceneIfPlayableMap();

		Vector3 spawnPos = startObj.transform.position + Vector3.up;

		if (_playerInstance == null)
		{
			_playerInstance = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
		}
		else
		{
			_playerInstance.transform.position = spawnPos;

			Rigidbody2D rb = _playerInstance.GetComponent<Rigidbody2D>();
			if (rb != null)
			{
				rb.linearVelocity = Vector2.zero;
			}
		}

		SetupCamera(_playerInstance.transform);
	}

	private void SetupCamera(Transform playerTransform)
	{
		CinemachineCamera virtualCam = GameObject.FindAnyObjectByType<CinemachineCamera>();
		if (virtualCam != null)
		{
			virtualCam.Follow = playerTransform;
			virtualCam.LookAt = playerTransform;
		}
	}
}
