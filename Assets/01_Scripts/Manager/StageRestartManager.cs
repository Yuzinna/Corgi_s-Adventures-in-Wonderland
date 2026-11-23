using System.Collections;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageRestartManager : MonoBehaviour
{
	public static StageRestartManager Instance { get; private set; }

	[Header("Timing")]
	[SerializeField] private float vanishDuration = 0.18f;
	[SerializeField] private float cameraMoveDuration = 0.35f;
	[SerializeField] private Vector3 cameraTargetOffset = Vector3.up;
	[SerializeField] private bool disableConfinerDuringRestartCameraMove = false;

	[Header("Restart Camera Zoom")]
	[SerializeField] private bool zoomInDuringRestartCameraMove = true;
	[SerializeField, Min(0.5f)] private float restartMoveOrthographicSize = 2.5f;
	[SerializeField, Min(0f)] private float restartZoomOutDuration = 0.4f;

	[Header("All In 1 Sprite Shader")]
	[SerializeField] private Material vanishMaterialTemplate;
	[SerializeField] private Color vanishFlashColor = new Color(0.55f, 0.95f, 1f, 1f);
	[SerializeField] private float vanishFlashGlow = 4f;

	[Header("SFX")]
	[SerializeField] private AudioClip restartSfx;
	[SerializeField, Range(0f, 1f)] private float restartSfxVolume = 0.8f;

	private Coroutine restartRoutine;
	private bool skipNextStageEntrySequence;
	private bool restoreRestartCameraZoomAfterSpawn;
	private CinemachineCamera frozenDeathCamera;
	private Transform frozenDeathCameraPreviousFollow;
	private Transform frozenDeathCameraPreviousLookAt;
	private CinemachineConfiner2D frozenDeathConfiner;
	private bool frozenDeathConfinerPreviousEnabled;
	private CinemachineImpulseListener frozenDeathImpulseListener;
	private bool frozenDeathImpulseListenerPreviousEnabled;
	private GameObject restartCameraTargetObject;
	private GameObject deathCameraTargetObject;
	private GameObject checkpointSpawnPointObject;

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

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	public void RestartCurrentStage()
	{
		if (restartRoutine != null || IsRestartBlockedByClearSequence())
		{
			return;
		}

		restartRoutine = StartCoroutine(RestartCurrentStageRoutine());
	}

	public void RestartCurrentStageAfterDeath()
	{
		if (restartRoutine != null || IsRestartBlockedByClearSequence())
		{
			return;
		}

		restartRoutine = StartCoroutine(RestartCurrentStageAfterDeathRoutine());
	}

	public void FreezeCameraForDeath()
	{
		CinemachineCamera virtualCam = GameObject.FindAnyObjectByType<CinemachineCamera>();
		if (virtualCam == null || frozenDeathCamera == virtualCam)
		{
			return;
		}

		frozenDeathCamera = virtualCam;
		frozenDeathCameraPreviousFollow = virtualCam.Follow;
		frozenDeathCameraPreviousLookAt = virtualCam.LookAt;
		frozenDeathConfiner = virtualCam.GetComponent<CinemachineConfiner2D>();
		frozenDeathConfinerPreviousEnabled = frozenDeathConfiner != null && frozenDeathConfiner.enabled;
		frozenDeathImpulseListener = virtualCam.GetComponent<CinemachineImpulseListener>();
		frozenDeathImpulseListenerPreviousEnabled = frozenDeathImpulseListener != null && frozenDeathImpulseListener.enabled;
		CinemachineFollow followComponent = virtualCam.GetComponent<CinemachineFollow>();

		// 사망 직전 화면 위치를 독립 타깃으로 고정합니다. Follow을 null로
		// 비우면 Confiner가 이전 추적 상태를 보정하며 떨 수 있습니다.
		if (deathCameraTargetObject == null)
		{
			deathCameraTargetObject = new GameObject("__DeathCameraTarget");
		}

		Vector3 frozenPosition = GetCurrentCameraPosition(virtualCam);
		frozenPosition = ClampCameraPositionToConfiner(
			frozenPosition,
			frozenDeathConfiner,
			virtualCam.Lens.OrthographicSize);
		float targetZ = frozenDeathCameraPreviousFollow != null
			? frozenDeathCameraPreviousFollow.position.z
			: frozenPosition.z;
		deathCameraTargetObject.transform.position = new Vector3(frozenPosition.x, frozenPosition.y, targetZ);

		virtualCam.Follow = deathCameraTargetObject.transform;
		virtualCam.LookAt = deathCameraTargetObject.transform;
		if (followComponent != null)
		{
			TrackerSettings frozenTrackerSettings = followComponent.TrackerSettings;
			frozenTrackerSettings.PositionDamping = Vector3.zero;
			followComponent.TrackerSettings = frozenTrackerSettings;
		}

		// KillTilemap에 긴 추락 후 충돌할 때 발생하는 착지 임펄스가
		// 사망 카메라를 흔들지 않도록, 재시작 직전까지 수신을 멈춥니다.
		if (frozenDeathImpulseListener != null)
		{
			frozenDeathImpulseListener.enabled = false;
		}

		// 죽는 플레이어가 CameraBoundary 밖으로 계속 움직여도 사망 대기 중에는
		// 카메라에 개입하지 못하도록 Confiner도 잠시 정지합니다.
		if (frozenDeathConfiner != null)
		{
			frozenDeathConfiner.enabled = false;
		}

		virtualCam.transform.position = frozenPosition;
		virtualCam.CancelDamping(true);
	}

	private bool IsRestartBlockedByClearSequence()
	{
		if (SceneTransitionManager.Instance != null && SceneTransitionManager.Instance.IsSceneTransitioning)
		{
			return true;
		}

		ClearDoor[] doors = FindObjectsByType<ClearDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		for (int i = 0; i < doors.Length; i++)
		{
			if (doors[i] != null && doors[i].IsUnlocking)
			{
				return true;
			}
		}

		return false;
	}

	public bool ConsumeSkipNextStageEntrySequence()
	{
		bool hasSavedCheckpoint = SavePointProgress.IsSavedMiddleScene(SceneManager.GetActiveScene().name);
		bool shouldSkip = skipNextStageEntrySequence || hasSavedCheckpoint;
		skipNextStageEntrySequence = false;
		return shouldSkip;
	}

	public bool ShouldSkipNextStageEntrySequence()
	{
		return skipNextStageEntrySequence;
	}

	public bool ConsumeRestartCameraZoomRestore(out float zoomedOrthographicSize, out float zoomOutDuration)
	{
		bool shouldRestore = restoreRestartCameraZoomAfterSpawn;
		restoreRestartCameraZoomAfterSpawn = false;
		zoomedOrthographicSize = restartMoveOrthographicSize;
		zoomOutDuration = restartZoomOutDuration;
		return shouldRestore && zoomInDuringRestartCameraMove;
	}

	public Transform GetRestartSpawnPoint()
	{
		// 탐험형: 이 방에 마지막으로 들어온 입구가 부활 위치다. (Middle 씬/세이브 포인트 분기는 건너뛴다)
		RoomEntrance entrance = RoomEntrance.ResolveSpawnEntrance(false);
		if (entrance != null)
		{
			return entrance.transform;
		}

		string activeSceneName = SceneManager.GetActiveScene().name;
		bool isSavedBaseScene = SavePointProgress.IsSavedBaseScene(activeSceneName);
		bool isSavedMiddleScene = SavePointProgress.IsSavedMiddleScene(activeSceneName);

		if (isSavedBaseScene || isSavedMiddleScene)
		{
			SavePointLogic sceneSavePoint = FindFirstObjectByType<SavePointLogic>(FindObjectsInactive.Exclude);
			if (sceneSavePoint != null)
			{
				return sceneSavePoint.SpawnPoint;
			}
		}

		// Middle 씬에 SavePoint가 아직 배치되지 않은 경우에만 원본에서 저장한
		// 좌표를 대체값으로 사용합니다. 원본 씬 직접 실행에는 적용하지 않습니다.
		if (isSavedMiddleScene &&
			SavePointProgress.TryGetSpawnPosition(activeSceneName, out Vector3 checkpointPosition))
		{
			if (checkpointSpawnPointObject == null)
			{
				checkpointSpawnPointObject = new GameObject("__SavePointSpawnPoint");
			}

			checkpointSpawnPointObject.transform.position = checkpointPosition;
			return checkpointSpawnPointObject.transform;
		}

		GameObject restartSpawnPoint = GameObject.Find("RestartSpawnPoint");
		if (restartSpawnPoint != null)
		{
			return restartSpawnPoint.transform;
		}

		GameObject landPoint = GameObject.Find("LandPoint");
		if (landPoint != null)
		{
			return landPoint.transform;
		}

		GameObject startObj = GameObject.FindWithTag("PlayerStart");
		return startObj != null ? startObj.transform : null;
	}

	private IEnumerator RestartCurrentStageRoutine()
	{
		Time.timeScale = 0f;
		PlayRestartSfx();

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		string restartScene = GetRestartSceneIdentifier();
		GameObject player = GameObject.FindWithTag("Player");
		Transform startPoint = GetRestartSpawnPoint();

		if (player != null)
		{
			DisablePlayerControl(player);
			yield return VanishPlayer(player);
		}

		if (startPoint != null)
		{
			yield return MoveCameraToPlayerStart(startPoint.position + cameraTargetOffset);
		}

		Time.timeScale = 1f;
		restartRoutine = null;
		skipNextStageEntrySequence = true;
		restoreRestartCameraZoomAfterSpawn = zoomInDuringRestartCameraMove;
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.SkipNextSceneFadeIn();
		}
		SceneManager.LoadScene(restartScene);
	}

	private IEnumerator RestartCurrentStageAfterDeathRoutine()
	{
		Time.timeScale = 0f;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		string restartScene;
		Transform startPoint;

		if (TryGetSavePointRespawn(out string savePointScene, out string savePointEntranceId))
		{
			// 탐험형: 이 방이 SavePoint 부활로 설정돼 있으면 마지막 세이브 포인트의 방으로 간다.
			// 플래그(진행 상황)는 메모리에 그대로 둔다. 다른 방이면 카메라 이동은 건너뛴다.
			restartScene = savePointScene;
			GameSession.PendingEntranceId = savePointEntranceId;
			bool sameScene = savePointScene == SceneManager.GetActiveScene().name;
			RoomEntrance target = sameScene ? RoomEntrance.Find(savePointEntranceId) : null;
			startPoint = target != null ? target.transform : null;
		}
		else
		{
			restartScene = GetRestartSceneIdentifier();
			startPoint = GetRestartSpawnPoint();
		}

		if (startPoint != null)
		{
			yield return MoveCameraToPlayerStart(startPoint.position + cameraTargetOffset);
		}
		else
		{
			ClearFrozenDeathCamera();
		}

		Time.timeScale = 1f;
		restartRoutine = null;
		skipNextStageEntrySequence = true;
		restoreRestartCameraZoomAfterSpawn = zoomInDuringRestartCameraMove;
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.SkipNextSceneFadeIn();
		}
		SceneManager.LoadScene(restartScene);
	}

	/// <summary>
	/// 현재 방이 RespawnMode.SavePoint이고, 저장된 세이브 포인트(씬과 입구 ID)가 있으며 그 씬을 불러올 수 있을 때 true.
	/// 하나라도 빠지면 false가 되어 기존의 "방 입구 부활"로 대체된다.
	/// </summary>
	private static bool TryGetSavePointRespawn(out string sceneName, out string entranceId)
	{
		sceneName = GameSession.SceneName;
		entranceId = GameSession.SavePointId;

		if (!GameSession.IsExploration ||
			RoomInfo.CurrentRespawnMode != RespawnMode.SavePoint ||
			string.IsNullOrEmpty(sceneName) ||
			string.IsNullOrEmpty(entranceId))
		{
			return false;
		}

		if (!Application.CanStreamedLevelBeLoaded(sceneName))
		{
			Debug.LogWarning($"[StageRestartManager] Save point scene '{sceneName}' is not in the build settings. Respawning at the room entrance instead.");
			return false;
		}

		return true;
	}

	private string GetRestartSceneIdentifier()
	{
		Scene activeScene = SceneManager.GetActiveScene();
		if (SavePointProgress.TryGetRestartSceneName(activeScene.name, out string middleSceneName))
		{
			return middleSceneName;
		}

		return activeScene.path;
	}

	private void PlayRestartSfx()
	{
		if (restartSfx == null || SfxManager.Instance == null)
		{
			return;
		}

		SfxManager.Instance.PlaySfx(restartSfx, restartSfxVolume);
	}

	private void DisablePlayerControl(GameObject player)
	{
		PlayerInput input = player.GetComponent<PlayerInput>();
		if (input != null)
		{
			input.enabled = false;
		}

		PlayerLogic logic = player.GetComponent<PlayerLogic>();
		if (logic != null)
		{
			logic.enabled = false;
		}

		Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
		if (rb != null)
		{
			rb.linearVelocity = Vector2.zero;
			rb.angularVelocity = 0f;
			rb.simulated = false;
		}
	}

	private IEnumerator VanishPlayer(GameObject player)
	{
		SpriteRenderer[] renderers = player.GetComponentsInChildren<SpriteRenderer>(true);
		if (renderers.Length == 0)
		{
			yield break;
		}

		Material[] effectMaterials = new Material[renderers.Length];
		Color[] fallbackColors = new Color[renderers.Length];

		for (int i = 0; i < renderers.Length; i++)
		{
			fallbackColors[i] = renderers[i].color;
			effectMaterials[i] = TryAssignAllIn1EffectMaterial(renderers[i]);
		}

		float elapsedTime = 0f;
		float duration = Mathf.Max(0.01f, vanishDuration);

		while (elapsedTime < duration)
		{
			elapsedTime += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsedTime / duration);
			float easedT = Mathf.SmoothStep(0f, 1f, t);

			for (int i = 0; i < renderers.Length; i++)
			{
				if (renderers[i] == null)
				{
					continue;
				}

				if (effectMaterials[i] != null)
				{
					AnimateAllIn1Vanish(effectMaterials[i], easedT);
				}
				else
				{
					Color color = fallbackColors[i];
					color.a = Mathf.Lerp(fallbackColors[i].a, 0f, easedT);
					renderers[i].color = color;
				}
			}

			yield return null;
		}

		foreach (SpriteRenderer spriteRenderer in renderers)
		{
			if (spriteRenderer != null)
			{
				spriteRenderer.enabled = false;
			}
		}
	}

	private Material TryAssignAllIn1EffectMaterial(SpriteRenderer spriteRenderer)
	{
		if (spriteRenderer == null || vanishMaterialTemplate == null)
		{
			return null;
		}

		Material material = new Material(vanishMaterialTemplate);
		if (spriteRenderer.sharedMaterial != null)
		{
			material.renderQueue = spriteRenderer.sharedMaterial.renderQueue;
		}

		material.EnableKeyword("FADE_ON");
		material.EnableKeyword("HITEFFECT_ON");

		SetFloatIfPresent(material, "_Alpha", 1f);
		SetFloatIfPresent(material, "_FadeAmount", -0.1f);
		SetFloatIfPresent(material, "_FadeBurnWidth", 0.08f);
		SetFloatIfPresent(material, "_FadeBurnTransition", 0.12f);
		SetFloatIfPresent(material, "_FadeBurnGlow", 1.5f);
		SetColorIfPresent(material, "_HitEffectColor", vanishFlashColor);
		SetFloatIfPresent(material, "_HitEffectGlow", vanishFlashGlow);
		SetFloatIfPresent(material, "_HitEffectBlend", 0.75f);

		spriteRenderer.material = material;
		return material;
	}

	private void AnimateAllIn1Vanish(Material material, float t)
	{
		SetFloatIfPresent(material, "_FadeAmount", Mathf.Lerp(-0.1f, 1f, t));
		SetFloatIfPresent(material, "_Alpha", Mathf.Lerp(1f, 0f, t));
		SetFloatIfPresent(material, "_HitEffectBlend", Mathf.Lerp(0.75f, 0f, t));
		SetFloatIfPresent(material, "_FadeBurnGlow", Mathf.Lerp(1.5f, 3.5f, t));
	}

	private void SetFloatIfPresent(Material material, string propertyName, float value)
	{
		if (material.HasProperty(propertyName))
		{
			material.SetFloat(propertyName, value);
		}
	}

	private void SetColorIfPresent(Material material, string propertyName, Color value)
	{
		if (material.HasProperty(propertyName))
		{
			material.SetColor(propertyName, value);
		}
	}

	private IEnumerator MoveCameraToPlayerStart(Vector3 targetPosition)
	{
		CinemachineCamera virtualCam = GameObject.FindAnyObjectByType<CinemachineCamera>();
		if (virtualCam == null || cameraMoveDuration <= 0f)
		{
			yield break;
		}

		Transform previousFollow = virtualCam.Follow;
		CinemachineConfiner2D confiner = virtualCam.GetComponent<CinemachineConfiner2D>();
		CinemachineFollow followComponent = virtualCam.GetComponent<CinemachineFollow>();
		if (followComponent != null)
		{
			TrackerSettings restartTrackerSettings = followComponent.TrackerSettings;
			restartTrackerSettings.PositionDamping = Vector3.zero;
			followComponent.TrackerSettings = restartTrackerSettings;
		}

		if (frozenDeathCamera == virtualCam)
		{
			previousFollow = frozenDeathCameraPreviousFollow;
		}

		// The camera must remain a Cinemachine-followed camera during this move.
		// Driving its Transform directly bypasses the Confiner for a frame.
		if (restartCameraTargetObject == null)
		{
			restartCameraTargetObject = new GameObject("__RestartCameraTarget");
		}

		float followTargetZ = previousFollow != null ? previousFollow.position.z : 0f;
		Vector3 startPosition = GetCurrentCameraPosition(virtualCam);
		startPosition.z = followTargetZ;
		targetPosition.z = followTargetZ;
		restartCameraTargetObject.transform.position = startPosition;
		virtualCam.Follow = restartCameraTargetObject.transform;
		virtualCam.LookAt = restartCameraTargetObject.transform;
		if (confiner != null)
		{
			confiner.enabled = true;
		}

		float startOrthographicSize = ClampOrthographicSizeToConfiner(virtualCam.Lens.OrthographicSize, confiner);
		float targetOrthographicSize = zoomInDuringRestartCameraMove
			? Mathf.Min(startOrthographicSize, restartMoveOrthographicSize)
			: startOrthographicSize;
		SetCameraOrthographicSize(virtualCam, confiner, startOrthographicSize);
		virtualCam.CancelDamping(true);

		float elapsedTime = 0f;
		while (elapsedTime < cameraMoveDuration)
		{
			elapsedTime += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsedTime / cameraMoveDuration);
			float easedT = Mathf.SmoothStep(0f, 1f, t);
			float currentOrthographicSize = Mathf.Lerp(startOrthographicSize, targetOrthographicSize, easedT);
			restartCameraTargetObject.transform.position = Vector3.Lerp(startPosition, targetPosition, easedT);
			SetCameraOrthographicSize(virtualCam, confiner, currentOrthographicSize);
			virtualCam.CancelDamping(true);
			yield return null;
		}

		SetCameraOrthographicSize(virtualCam, confiner, targetOrthographicSize);
		restartCameraTargetObject.transform.position = targetPosition;
		virtualCam.CancelDamping(true);
		// This coroutine is always followed immediately by a scene reload.  Do
		// not restore the old player target here: doing so exposes one frame of
		// the old player position before the new scene replaces the camera.

		if (frozenDeathCamera == virtualCam)
		{
			ClearFrozenDeathCamera();
		}
	}

	private void ClearFrozenDeathCamera()
	{
		if (frozenDeathConfiner != null)
		{
			frozenDeathConfiner.enabled = frozenDeathConfinerPreviousEnabled;
		}

		if (frozenDeathImpulseListener != null)
		{
			frozenDeathImpulseListener.enabled = frozenDeathImpulseListenerPreviousEnabled;
		}

		frozenDeathCamera = null;
		frozenDeathCameraPreviousFollow = null;
		frozenDeathCameraPreviousLookAt = null;
		frozenDeathConfiner = null;
		frozenDeathConfinerPreviousEnabled = false;
		frozenDeathImpulseListener = null;
		frozenDeathImpulseListenerPreviousEnabled = false;
	}

	private Vector3 GetCurrentCameraPosition(CinemachineCamera virtualCam)
	{
		if (Camera.main != null)
		{
			return Camera.main.transform.position;
		}

		return virtualCam.transform.position;
	}

	private Vector3 ClampCameraPositionToConfiner(Vector3 position, CinemachineConfiner2D confiner, float orthographicSize)
	{
		if (confiner == null || confiner.BoundingShape2D == null || orthographicSize <= 0f)
		{
			return position;
		}

		Bounds bounds = confiner.BoundingShape2D.bounds;
		float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
		float halfHeight = orthographicSize;
		float halfWidth = halfHeight * aspect;

		float minX = bounds.min.x + halfWidth;
		float maxX = bounds.max.x - halfWidth;
		float minY = bounds.min.y + halfHeight;
		float maxY = bounds.max.y - halfHeight;

		if (minX > maxX)
		{
			position.x = bounds.center.x;
		}
		else
		{
			position.x = Mathf.Clamp(position.x, minX, maxX);
		}

		if (minY > maxY)
		{
			position.y = bounds.center.y;
		}
		else
		{
			position.y = Mathf.Clamp(position.y, minY, maxY);
		}

		return position;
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

		// Confiner2D deliberately does not rebuild this cache automatically when
		// the lens changes. Without this call it keeps constraining the old zoom.
		confiner?.InvalidateLensCache();
	}
}
