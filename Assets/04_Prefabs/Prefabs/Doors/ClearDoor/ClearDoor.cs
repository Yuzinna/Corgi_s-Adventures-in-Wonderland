using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

[RequireComponent(typeof(Collider2D))]
public class ClearDoor : MonoBehaviour
{
	[Header("클리어 연출")]
	[SerializeField] private ParticleSystem unlockParticle;
	[SerializeField] private SpriteRenderer glowLeft;
	[SerializeField] private SpriteRenderer glowRight;

	[Header("사운드")]
	public AudioClip unlockSfx;
	public AudioClip clearSfx;

	[Header("다음 스테이지 설정")]
	[SerializeField] private string nextSceneName;

	[Header("열쇠 조건")]
	[Tooltip("켜두면 씬에 열쇠가 하나도 없을 때 문을 연출(카메라 이동, 파티클, 효과음) 없이 처음부터 열린 상태로 만듭니다. 엔딩/연출 씬처럼 문이 열리면 안 되는 곳에서는 꺼두세요.")]
	[SerializeField] private bool autoUnlockWhenNoKeys = true;

	[Header("색상 복원 영역")]
	[Tooltip("모든 열쇠를 먹은 뒤, 문 주변에서 원래 색이 돌아오는 반경입니다.")]
	[SerializeField] private float restoreColorRadius = 3.5f;
	[Tooltip("문 주변 색상 복원 경계가 부드럽게 섞이는 폭입니다.")]
	[SerializeField] private float restoreColorFeather = 0.75f;

	[Header("마지막 열쇠 카메라 연출")]
	[Tooltip("마지막 열쇠를 먹었을 때 카메라가 문을 먼저 보여준 뒤 문을 열지 정합니다.")]
	[SerializeField] private bool focusCameraOnUnlock = true;
	[Tooltip("문을 카메라 중앙에 둘 때 추가로 더할 위치 보정값입니다.")]
	[SerializeField] private Vector3 cameraFocusOffset = Vector3.zero;
	[Tooltip("카메라가 플레이어에서 문까지 이동하는 시간입니다.")]
	[SerializeField] private float cameraMoveToDoorDuration = 0.45f;
	[Tooltip("문이 열린 뒤 문 화면을 잠깐 보여주는 시간입니다.")]
	[SerializeField] private float unlockViewHoldDuration = 0.45f;
	[Tooltip("카메라가 다시 플레이어에게 돌아오는 시간입니다.")]
	[SerializeField] private float cameraReturnDuration = 0.35f;
	[Tooltip("문 연출 중 플레이어 조작/물리를 잠깐 멈춥니다.")]
	[SerializeField] private bool pausePlayerDuringUnlockCamera = true;
	[Tooltip("문 연출 중 Cinemachine Confiner2D를 잠시 꺼서 문이 화면 중앙에 오도록 합니다.")]
	[SerializeField] private bool disableConfinerDuringUnlockCamera = true;
	[Tooltip("문을 보여줄 때 카메라 Orthographic Size를 줄입니다.")]
	[SerializeField] private bool zoomCameraOnUnlock = true;
	[Tooltip("문을 보여줄 때 사용할 Orthographic Size입니다.")]
	[SerializeField] private float doorFocusOrthographicSize = 3f;

	private int _totalKeys;
	private int _collectedKeys;
	private bool _isOpen;
	private bool _isUnlocking;

	public bool IsOpen => _isOpen;
	public bool IsUnlocking => _isUnlocking;
	public int RemainingKeys => Mathf.Max(0, _totalKeys - _collectedKeys);
	public event System.Action<int> OnRemainingKeysChanged;

	private void Start()
	{
		DoorKey[] keysInMap = FindObjectsByType<DoorKey>(FindObjectsSortMode.None);
		_totalKeys = keysInMap.Length;
		OnRemainingKeysChanged?.Invoke(RemainingKeys);

		if (unlockParticle != null && unlockParticle.isPlaying)
		{
			unlockParticle.Stop();
		}

		SetGlowActive(false);

		if (_totalKeys == 0 && autoUnlockWhenNoKeys)
		{
			// 열쇠가 없는 맵은 열리는 연출(카메라 이동, 파티클, 효과음)을 보여줄 이유가 없다.
			// 플레이 시작부터 이미 열려 있는 상태로 둔다.
			OpenInstantly();
		}
	}

	/// <summary>
	/// 카메라 이동, 파티클, 효과음 없이 문을 열린 상태로 만든다.
	/// 열쇠가 없는 맵과, 이미 해결된 방에 다시 들어왔을 때(탐험형의 영구 해결 플래그)처럼
	/// 연출 없이 열려 있어야 하는 경우에 쓴다. 이미 열렸거나 연출 중이면 아무것도 하지 않는다.
	/// </summary>
	public void OpenInstantly()
	{
		if (_isOpen || _isUnlocking)
		{
			return;
		}

		UnlockDoorVisuals(false);
	}

	public void AddKey()
	{
		_collectedKeys++;
		OnRemainingKeysChanged?.Invoke(RemainingKeys);
		if (_collectedKeys >= _totalKeys && !_isOpen && !_isUnlocking)
		{
			BeginUnlockSequence();
		}
	}

	private void BeginUnlockSequence()
	{
		if (_isOpen || _isUnlocking)
		{
			return;
		}

		if (focusCameraOnUnlock)
		{
			StartCoroutine(UnlockDoorCameraRoutine());
		}
		else
		{
			UnlockDoorVisuals();
		}
	}

	private IEnumerator UnlockDoorCameraRoutine()
	{
		_isUnlocking = true;

		while (!CameraFocusSequenceLock.TryAcquire(this))
		{
			yield return null;
		}

		CinemachineCamera virtualCamera = FindFirstObjectByType<CinemachineCamera>();
		Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;

		if (virtualCamera == null || player == null)
		{
			UnlockDoorVisuals();
			_isUnlocking = false;
			CameraFocusSequenceLock.Release(this);
			yield break;
		}

		Transform originalFollow = virtualCamera.Follow;
		Transform originalLookAt = virtualCamera.LookAt;
		CinemachineConfiner2D confiner = virtualCamera.GetComponent<CinemachineConfiner2D>();
		bool originalConfinerEnabled = confiner != null && confiner.enabled;
		float originalOrthographicSize = virtualCamera.Lens.OrthographicSize;
		Vector3 startPosition = virtualCamera.transform.position;
		Vector3 doorPosition = transform.position + cameraFocusOffset;
		doorPosition.z = startPosition.z;

		Rigidbody2D playerRigidbody = player.GetComponent<Rigidbody2D>();
		PlayerLogic playerLogic = player.GetComponent<PlayerLogic>();
		Vector2 originalVelocity = Vector2.zero;
		bool originalSimulated = true;
		bool originalPlayerLogicEnabled = false;

		if (pausePlayerDuringUnlockCamera)
		{
			if (playerRigidbody != null)
			{
				originalVelocity = playerRigidbody.linearVelocity;
				originalSimulated = playerRigidbody.simulated;
				playerRigidbody.linearVelocity = Vector2.zero;
				playerRigidbody.simulated = false;
			}

			if (playerLogic != null)
			{
				originalPlayerLogicEnabled = playerLogic.enabled;
				playerLogic.enabled = false;
			}
		}

		virtualCamera.Follow = null;
		virtualCamera.LookAt = null;
		if (disableConfinerDuringUnlockCamera && confiner != null)
		{
			confiner.enabled = false;
		}

		yield return MoveCameraRoutine(virtualCamera, startPosition, doorPosition, originalOrthographicSize, zoomCameraOnUnlock ? doorFocusOrthographicSize : originalOrthographicSize, cameraMoveToDoorDuration);

		UnlockDoorVisuals();

		if (unlockViewHoldDuration > 0f)
		{
			yield return new WaitForSeconds(unlockViewHoldDuration);
		}

		Vector3 returnStart = virtualCamera.transform.position;
		Vector3 playerPosition = player.position;
		playerPosition.z = returnStart.z;
		yield return MoveCameraRoutine(virtualCamera, returnStart, playerPosition, virtualCamera.Lens.OrthographicSize, originalOrthographicSize, cameraReturnDuration);

		virtualCamera.Follow = originalFollow;
		virtualCamera.LookAt = originalLookAt;
		if (confiner != null)
		{
			confiner.enabled = originalConfinerEnabled;
		}
		virtualCamera.Lens.OrthographicSize = originalOrthographicSize;

		if (pausePlayerDuringUnlockCamera)
		{
			if (playerLogic != null)
			{
				playerLogic.enabled = originalPlayerLogicEnabled;
			}

			if (playerRigidbody != null)
			{
				playerRigidbody.simulated = originalSimulated;
				playerRigidbody.linearVelocity = originalVelocity;
			}
		}

		_isUnlocking = false;
		CameraFocusSequenceLock.Release(this);
	}

	private IEnumerator MoveCameraRoutine(CinemachineCamera virtualCamera, Vector3 from, Vector3 to, float fromSize, float toSize, float duration)
	{
		if (duration <= 0f)
		{
			virtualCamera.transform.position = to;
			virtualCamera.Lens.OrthographicSize = toSize;
			yield break;
		}

		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * t * (3f - 2f * t);
			virtualCamera.transform.position = Vector3.Lerp(from, to, eased);
			virtualCamera.Lens.OrthographicSize = Mathf.Lerp(fromSize, toSize, eased);
			yield return null;
		}

		virtualCamera.transform.position = to;
		virtualCamera.Lens.OrthographicSize = toSize;
	}

	/// <param name="playEffects">false면 파티클과 효과음 없이 열린 상태(빛, 색상 복원 영역)만 적용한다.</param>
	private void UnlockDoorVisuals(bool playEffects = true)
	{
		if (_isOpen)
		{
			return;
		}

		_isOpen = true;
		SetGlowActive(true);

		if (playEffects)
		{
			if (unlockParticle != null)
			{
				unlockParticle.Play();
			}

			if (unlockSfx != null && SfxManager.Instance != null)
			{
				SfxManager.Instance.PlaySfx(unlockSfx);
			}
		}

		if (WorldColorStateManager.Instance != null)
		{
			WorldColorStateManager.Instance.SetDoorRestoreZone(transform, restoreColorRadius, restoreColorFeather);
		}
	}

	private void SetGlowActive(bool active)
	{
		if (glowLeft != null)
		{
			glowLeft.gameObject.SetActive(active);
		}
		if (glowRight != null)
		{
			glowRight.gameObject.SetActive(active);
		}
	}

	private void OnTriggerEnter2D(Collider2D col)
	{
		if (!_isOpen || !col.CompareTag("Player"))
		{
			return;
		}

		if (clearSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clearSfx);
		}

		// 탐험형 퍼즐 방: 일방통행(nextSceneName) 대신 "해결됨" 플래그를 켜고 지정한 방으로 돌아간다.
		PuzzleRoomLink roomLink = GetComponent<PuzzleRoomLink>();
		if (roomLink != null)
		{
			roomLink.OnCleared();
			return;
		}

		if (GameProgressSave.IsStageSelectSession)
		{
			GameProgressSave.RequestStageSelectReturnToMenu();
			if (SceneTransitionManager.Instance != null)
			{
				SceneTransitionManager.Instance.LoadMainMenu();
			}
			else
			{
				SimpleLoadingManager.LoadScene("MainMenu");
			}
			return;
		}

		if (!string.IsNullOrEmpty(nextSceneName))
		{
			Debug.Log($"[ClearDoor] 페이드 아웃을 시작하며 [{nextSceneName}] 로딩 시퀀스에 진입합니다.");
			if (SceneTransitionManager.Instance != null)
			{
				SceneTransitionManager.Instance.FadeOutToLoadingScene(nextSceneName);
			}
			else
			{
				SimpleLoadingManager.LoadScene(nextSceneName);
			}
		}
		else
		{
			Debug.LogWarning("[ClearDoor] 다음 씬 이름이 입력되지 않았습니다! 인스펙터를 확인하세요.");
		}
	}
}
