using System.Collections;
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
	private Coroutine _cameraZoomRoutine;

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

		// 탐험형: 방 이동으로 들어왔거나 이 방에서 죽었다면 입구에서 나타난다. 없으면 기존 방식(PlayerStart 등).
		RoomEntrance entrance = RoomEntrance.ResolveSpawnEntrance(true);
		Transform startPoint = entrance != null ? entrance.transform : GetSpawnPoint();
		if (startPoint == null)
		{
			return;
		}

		GameProgressSave.SaveCurrentSceneIfPlayableMap();

		Vector3 spawnPos = startPoint.position + Vector3.up;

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

		if (entrance != null && entrance.SpawnVelocity != Vector2.zero)
		{
			Rigidbody2D entranceRb = _playerInstance.GetComponent<Rigidbody2D>();
			if (entranceRb != null)
			{
				entranceRb.linearVelocity = entrance.SpawnVelocity;
			}
		}

		SetupCamera(_playerInstance.transform);
	}

	private void SetupCamera(Transform playerTransform)
	{
		CinemachineCamera virtualCam = GameObject.FindAnyObjectByType<CinemachineCamera>();
		if (virtualCam != null)
		{
			CinemachineConfiner2D confiner = virtualCam.GetComponent<CinemachineConfiner2D>();
			// Keep the normal gameplay lens inside the boundary as well.  Otherwise
			// restoring the old lens after a restart can expose map exterior again.
			SetCameraOrthographicSize(virtualCam, confiner, ClampOrthographicSizeToConfiner(virtualCam.Lens.OrthographicSize, confiner));
			virtualCam.Follow = playerTransform;
			virtualCam.LookAt = playerTransform;
			RestoreCameraZoomAfterRestartIfNeeded(virtualCam, playerTransform);
			// The player is recreated at a distant position after restart/death.
			// Let Cinemachine snap its own state to the new target; do not write to
			// the virtual camera transform or the output camera directly.
			virtualCam.CancelDamping(true);
		}
	}

	private void RestoreCameraZoomAfterRestartIfNeeded(CinemachineCamera virtualCam, Transform playerTransform)
	{
		if (StageRestartManager.Instance == null)
		{
			return;
		}

		if (!StageRestartManager.Instance.ConsumeRestartCameraZoomRestore(out float zoomedOrthographicSize, out float zoomOutDuration))
		{
			return;
		}

		CinemachineConfiner2D confiner = virtualCam.GetComponent<CinemachineConfiner2D>();
		float originalOrthographicSize = ClampOrthographicSizeToConfiner(virtualCam.Lens.OrthographicSize, confiner);
		float startOrthographicSize = Mathf.Min(originalOrthographicSize, zoomedOrthographicSize);

		if (_cameraZoomRoutine != null)
		{
			StopCoroutine(_cameraZoomRoutine);
			_cameraZoomRoutine = null;
		}

		SetCameraOrthographicSize(virtualCam, confiner, startOrthographicSize);
		_cameraZoomRoutine = StartCoroutine(ZoomCameraRoutine(virtualCam, playerTransform, startOrthographicSize, originalOrthographicSize, zoomOutDuration));
	}

	private IEnumerator ZoomCameraRoutine(CinemachineCamera virtualCam, Transform playerTransform, float fromSize, float toSize, float duration)
	{
		if (virtualCam == null)
		{
			_cameraZoomRoutine = null;
			yield break;
		}

		CinemachineConfiner2D confiner = virtualCam.GetComponent<CinemachineConfiner2D>();
		fromSize = ClampOrthographicSizeToConfiner(fromSize, confiner);
		toSize = ClampOrthographicSizeToConfiner(toSize, confiner);
		SetCameraOrthographicSize(virtualCam, confiner, fromSize);
		virtualCam.CancelDamping(true);

		if (duration <= 0f)
		{
			SetCameraOrthographicSize(virtualCam, confiner, toSize);
			virtualCam.CancelDamping(true);
			_cameraZoomRoutine = null;
			yield break;
		}

		float elapsedTime = 0f;
		while (elapsedTime < duration)
		{
			if (virtualCam == null)
			{
				_cameraZoomRoutine = null;
				yield break;
			}

			elapsedTime += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsedTime / duration);
			float easedT = Mathf.SmoothStep(0f, 1f, t);
			float currentSize = Mathf.Lerp(fromSize, toSize, easedT);
			SetCameraOrthographicSize(virtualCam, confiner, currentSize);
			virtualCam.CancelDamping(true);
			yield return null;
		}

		if (virtualCam != null)
		{
			SetCameraOrthographicSize(virtualCam, confiner, toSize);
			virtualCam.CancelDamping(true);
		}

		_cameraZoomRoutine = null;
	}

	private float ClampOrthographicSizeToConfiner(float requestedSize, CinemachineConfiner2D confiner)
	{
		if (confiner == null || confiner.BoundingShape2D == null || requestedSize <= 0f)
		{
			return requestedSize;
		}

		Bounds bounds = confiner.BoundingShape2D.bounds;
		float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
		const float boundaryPadding = 0.02f;
		float maxFromHeight = Mathf.Max(0.5f, bounds.extents.y - boundaryPadding);
		float maxFromWidth = Mathf.Max(0.5f, (bounds.extents.x - boundaryPadding) / aspect);
		return Mathf.Min(requestedSize, maxFromHeight, maxFromWidth);
	}

	private void SetCameraOrthographicSize(CinemachineCamera virtualCam, CinemachineConfiner2D confiner, float orthographicSize)
	{
		if (virtualCam == null)
		{
			return;
		}

		if (!Mathf.Approximately(virtualCam.Lens.OrthographicSize, orthographicSize))
		{
			virtualCam.Lens.OrthographicSize = orthographicSize;
		}

		// Confiner2D keeps a lens-dependent cache, so it must be refreshed for
		// every step of the restart zoom rather than only at the start/end.
		confiner?.InvalidateLensCache();
	}

	private Transform GetSpawnPoint()
	{
		if (StageRestartManager.Instance != null)
		{
			Transform restartSpawnPoint = StageRestartManager.Instance.GetRestartSpawnPoint();
			bool hasSavedCheckpoint = SavePointProgress.IsSavedMiddleScene(SceneManager.GetActiveScene().name);
			if (restartSpawnPoint != null &&
				(StageRestartManager.Instance.ShouldSkipNextStageEntrySequence() || hasSavedCheckpoint))
			{
				return restartSpawnPoint;
			}
		}

		GameObject startObj = GameObject.FindWithTag("PlayerStart");
		return startObj != null ? startObj.transform : null;
	}
}
