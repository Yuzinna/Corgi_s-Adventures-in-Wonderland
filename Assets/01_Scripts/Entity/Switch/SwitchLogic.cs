using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

public enum eSwitch
{
	Floating,
	Inverse
}

public enum eSwitchOrientation
{
	Upright,
	Inverted
}

public class SwitchLogic : MonoBehaviour, IInteractable, IInteractionGate, IFireActivatable, ILaserTarget
{
	[Header("스위치 종류")]
	[SerializeField] public eSwitch switchType;

	[Header("스위치 위치")]
	[SerializeField] public eSwitchOrientation orientation;

	[Header("비주얼 옵션")]
	[SerializeField] private Sprite[] spriteOn;
	[SerializeField] private Sprite[] spriteOff;
	[Tooltip("On/Off 스프라이트가 여러 장일 때 초당 몇 프레임으로 재생할지 정합니다.")]
	[SerializeField] private float visualFrameRate = 8f;

	[Header("중력 스위치 상호작용 상태 표시")]
	[Tooltip("현재 중력 방향에서 누를 수 있는 Inverse Switch에 사용할 머테리얼입니다.")]
	[SerializeField] private Material interactableMaterial;
	[Tooltip("현재 중력 방향에서 누를 수 없는 Inverse Switch에 사용할 머테리얼입니다.")]
	[SerializeField] private Material unavailableMaterial;
	[Tooltip("현재 중력 방향에서 누를 수 있는 Inverse Switch에 곱해질 색입니다.")]
	[SerializeField] private Color interactableColor = Color.white;
	[Tooltip("현재 중력 방향에서 누를 수 없는 Inverse Switch에 곱해질 색입니다.")]
	[SerializeField] private Color unavailableColor = Color.white;

	[Header("레이저 중력 스위치 안정화")]
	[Tooltip("레이저가 Inverse Switch를 켜고 끌 때 이 시간만큼 신호가 유지되어야 실제 중력 전환을 적용합니다. 상자/레이저가 떨릴 때 중력이 프레임 단위로 왕복하는 것을 막습니다.")]
	[SerializeField] private float laserInverseDebounceDuration = 0.12f;

	[Header("Floating Switch 시간 제한")]
	[Tooltip("Floating Switch 위에 표시되는 카운트다운 바의 루트 오브젝트입니다.")]
	[SerializeField] private Transform durationBarRoot;
	[Tooltip("카운트다운에서 실제로 줄어드는 Fill 오브젝트입니다. X 스케일이 남은 시간 비율로 줄어듭니다.")]
	[SerializeField] private Transform durationBarFill;
	[Tooltip("Floating Switch가 한 번 켜진 뒤 유지되는 시간입니다.")]
	[SerializeField] private float floatingDuration = 20f;
	[Tooltip("플레이어가 직접 누른 Floating Switch를 토글이 아니라 제한시간 방식으로 동작시킵니다.")]
	[SerializeField] private bool timedFloatingManualMode = true;
	[Tooltip("Floating Switch를 플레이어 콜라이더가 실제로 닿아 있을 때만 E로 작동시킵니다.")]
	[SerializeField] private bool requirePlayerColliderOverlapForFloating = true;

	[Header("Floating Switch 해금 조건")]
	[Tooltip("비워 두면 항상 누를 수 있습니다. 값이 있으면 이 진행 플래그(GameFlags)가 켜져 있어야 누를 수 있습니다. 예: companion_slime_joined (허브에서 슬라임이 합류한 뒤).")]
	[FlagId(FlagRole.Requires)] [SerializeField] private string requiredFlagId;

	[Header("Floating Switch 종료 카메라 연출")]
	[Tooltip("시간이 끝나 심상의 경계가 다시 뚫릴 때, 마지막으로 활성화한 경계를 카메라로 보여줍니다.")]
	[SerializeField] private bool focusCameraOnFloatingExpired = true;
	[Tooltip("심상의 경계 종료 연출에서 카메라 중앙에 둘 위치 보정값입니다.")]
	[SerializeField] private Vector3 expiredFocusOffset = Vector3.zero;
	[Tooltip("카메라가 플레이어에서 심상의 경계까지 이동하는 시간입니다.")]
	[SerializeField] private float expiredCameraMoveDuration = 0.35f;
	[Tooltip("심상의 경계가 다시 뚫린 뒤 잠깐 보여주는 시간입니다.")]
	[SerializeField] private float expiredViewHoldDuration = 0.35f;
	[Tooltip("카메라가 다시 플레이어에게 돌아오는 시간입니다.")]
	[SerializeField] private float expiredCameraReturnDuration = 0.35f;
	[Tooltip("심상의 경계 종료 연출 중 플레이어 조작/물리를 잠깐 멈춥니다.")]
	[SerializeField] private bool pausePlayerDuringExpiredCamera = true;
	[Tooltip("심상의 경계 종료 연출 중 Cinemachine Confiner2D를 잠시 꺼서 경계가 화면 중앙에 오도록 합니다.")]
	[SerializeField] private bool disableConfinerDuringExpiredCamera = true;
	[Tooltip("심상의 경계를 보여줄 때 카메라 Orthographic Size를 줄입니다.")]
	[SerializeField] private bool zoomCameraOnFloatingExpired = true;
	[Tooltip("심상의 경계를 보여줄 때 사용할 Orthographic Size입니다.")]
	[SerializeField] private float expiredFocusOrthographicSize = 3f;

	[Header("SFX")]
	[SerializeField] private AudioClip switchOnClip;
	[SerializeField] private AudioClip switchOffClip;
	[Tooltip("레이저 때문에 잠겨서 안 눌릴 때 나는 에러 소리 (삐빅!)")]
	[SerializeField] private AudioClip errorClip;
	[SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

	private Transform Top;
	private SpriteRenderer _spriteRenderer;
	private Collider2D _interactionCollider;
	private bool _lastCanInteractVisualState;
	private bool _hasInteractionVisualState;
	private bool _isOn;
	private bool _isLaserHitting;
	private bool _pendingLaserPower;
	private Coroutine _laserPowerDebounceRoutine;
	private Coroutine _floatingTimerRoutine;
	private bool _isEndingTimedFloating;
	// 이 스위치가 GravityManager의 부유 잠금을 쥐고 있는지. 스위치마다 최대 1개만 건다.
	// (겹쳐 눌러도 두 번 걸리지 않고, 풀 때 다른 스위치의 잠금을 건드리지 않는다.)
	private bool _holdsFloatingLock;
	private float _floatingRemaining;
	private Vector3 _durationFillOriginalScale = Vector3.one;
	private int _visualFrameIndex;
	private float _visualTimer;

	private CinemachineCamera _expiredVirtualCamera;
	private Transform _expiredOriginalFollow;
	private Transform _expiredOriginalLookAt;
	private CinemachineConfiner2D _expiredConfiner;
	private bool _expiredOriginalConfinerEnabled;
	private float _expiredOriginalOrthographicSize;
	private Transform _expiredPlayer;
	private Rigidbody2D _expiredPlayerRigidbody;
	private PlayerLogic _expiredPlayerLogic;
	private Vector2 _expiredOriginalPlayerVelocity;
	private bool _expiredOriginalPlayerSimulated;
	private bool _expiredOriginalPlayerLogicEnabled;
	private bool _expiredCameraFocusActive;

	private static SwitchLogic _timedFloatingOwner;
	private static SwitchLogic _expiredCameraFocusOwner;
	private static float _globalFloatingRemaining;
	private static float _globalFloatingDuration = 20f;

	public bool IsOn => _isOn;

	/// <summary>지금 제한시간 부유를 돌리고 있는(실제로 눌린) Floating Switch. 없으면 null.</summary>
	public static SwitchLogic TimedFloatingOwner => _timedFloatingOwner;

	public float FloatingRemaining => GetDisplayedFloatingRemaining();
	public float FloatingDuration => GetDisplayedFloatingDuration();

	private void Awake()
	{
		Top = transform;
		_spriteRenderer = Top.GetComponent<SpriteRenderer>();
		_interactionCollider = GetComponent<Collider2D>();
		if (durationBarFill != null)
		{
			_durationFillOriginalScale = durationBarFill.localScale;
		}
	}

	private void Start()
	{
		Initialize();
		SubscribeToGravityEvents();
		StartInitialFloatingTimerIfNeeded();
		UpdateDurationBarVisual();
	}

	private void StartInitialFloatingTimerIfNeeded()
	{
		if (switchType != eSwitch.Floating ||
			!timedFloatingManualMode ||
			GravityManager.Instance == null ||
			!GravityManager.Instance.IsFloatingEnabled ||
			_timedFloatingOwner != null)
		{
			return;
		}

		// GravityManager의 씬 초기값으로 이미 켜진 Floating 상태도
		// 플레이어가 직접 스위치를 누른 것처럼 최대 제한시간부터 시작합니다.
		StartTimedFloating();
	}

	private void Update()
	{
		UpdateSpriteAnimation();
		UpdateDurationBarVisual();
	}

	private void OnDestroy()
	{
		UnsubscribeFromGravityEvents();
		if (_laserPowerDebounceRoutine != null)
		{
			StopCoroutine(_laserPowerDebounceRoutine);
			_laserPowerDebounceRoutine = null;
		}
		RestoreExpiredCameraFocusIfNeeded();
		if (_timedFloatingOwner == this)
		{
			_timedFloatingOwner = null;
			_globalFloatingRemaining = 0f;
		}
	}

	public void Initialize()
	{
		if (GravityManager.Instance != null)
		{
			UpdateStateFromGravityManager();
		}
		else
		{
			_isOn = false;
		}

		_visualFrameIndex = 0;
		UpdateVisual(true);
		UpdateInteractionStateVisual(true);
	}

	private void SetIsOn(bool newState)
	{
		if (_isOn == newState)
		{
			return;
		}

		_isOn = newState;
		_visualFrameIndex = 0;
		_visualTimer = 0f;
		UpdateVisual(true);
		UpdateInteractionStateVisual(false);
		PlaySwitchSfx(_isOn);
	}

	private void SubscribeToGravityEvents()
	{
		if (GravityManager.Instance == null) return;

		if (switchType == eSwitch.Floating)
		{
			GravityManager.Instance.OnFloatingStateChanged += OnFloatingStateChange;
		}
		else if (switchType == eSwitch.Inverse)
		{
			GravityManager.Instance.OnGravityDirectionChanged += OnGravityDirectionChange;
		}
	}

	private void UnsubscribeFromGravityEvents()
	{
		if (GravityManager.Instance == null) return;

		if (switchType == eSwitch.Floating)
		{
			GravityManager.Instance.OnFloatingStateChanged -= OnFloatingStateChange;
		}
		else if (switchType == eSwitch.Inverse)
		{
			GravityManager.Instance.OnGravityDirectionChanged -= OnGravityDirectionChange;
		}
	}

	private void OnFloatingStateChange(bool isEnabled)
	{
		SetIsOn(isEnabled);

		if (!isEnabled && _floatingTimerRoutine != null && !_isEndingTimedFloating)
		{
			StopTimedFloatingVisual();
		}
	}

	private void OnGravityDirectionChange(eGravityDirection newDirection)
	{
		SetIsOn(newDirection == eGravityDirection.Inverse);
		UpdateInteractionStateVisual(false);
	}

	private void UpdateStateFromGravityManager()
	{
		if (GravityManager.Instance == null) return;

		if (switchType == eSwitch.Floating)
		{
			_isOn = GravityManager.Instance.IsFloatingEnabled;
		}
		else if (switchType == eSwitch.Inverse)
		{
			_isOn = GravityManager.Instance.CurrentDirection == eGravityDirection.Inverse;
		}

		UpdateInteractionStateVisual(true);
	}

	public void Interact(PlayerLogic player)
	{
		if (GravityManager.Instance == null) return;

		// 플레이어의 E는 PlayerLogic가 IInteractionGate로 먼저 걸러 대화창을 띄운다. 다른 경로로 직접 불려도 안전하게 막는다.
		if (player != null && !CanInteract(player))
		{
			OnInteractBlocked(player);
			return;
		}

		if (player != null && switchType == eSwitch.Floating && !CanFloatingSwitchBePressedBy(player))
		{
			return;
		}

		if (player != null && switchType != eSwitch.Floating && !CheckInteractionCondition(GravityManager.Instance.CurrentDirection))
		{
			Debug.LogWarning($"[SwitchLogic-{switchType}] 스위치 방향이 중력과 맞지 않아 누를 수 없습니다.");
			return;
		}

		bool targetState = !_isOn;
		bool success = TryApplyManualEffect(targetState);

		if (!success)
		{
			PlayErrorSfx();
		}
	}

	#region IInteractionGate
	/// <summary>Floating Switch는 해금 조건(requiredFlagId)이 맞아야 누를 수 있다. 문구는 같은 오브젝트의 InteractionDialogue.blockedLines에 적는다.</summary>
	public bool CanInteract(PlayerLogic player)
	{
		return switchType != eSwitch.Floating || HasRequiredFlag();
	}

	public void OnInteractBlocked(PlayerLogic player)
	{
		PlayErrorSfx();
	}

	public string BlockedFallbackLine => "아직 아무 일도 일어나지 않는다.";
	#endregion

	#region IFireActivatable
	/// <summary>불꽃(SurfaceCrawler)이 닿으면 눌린다. Floating(구멍)은 불꽃으로 누를 수 없다.</summary>
	public bool CanBeActivatedByFire => switchType != eSwitch.Floating;

	public void ActivateByFire()
	{
		Interact(null);
	}
	#endregion

	private bool HasRequiredFlag()
	{
		return string.IsNullOrEmpty(requiredFlagId) || GameFlags.Has(requiredFlagId);
	}

	private void PlayErrorSfx()
	{
		if (SfxManager.Instance != null && errorClip != null)
		{
			SfxManager.Instance.PlaySfx(errorClip, sfxVolume, 0f);
		}
	}

	public void SetLaserPower(bool powerOn)
	{
		if (switchType == eSwitch.Inverse && laserInverseDebounceDuration > 0f)
		{
			if (_isLaserHitting == powerOn && _laserPowerDebounceRoutine == null)
			{
				return;
			}

			_pendingLaserPower = powerOn;
			if (_laserPowerDebounceRoutine != null)
			{
				StopCoroutine(_laserPowerDebounceRoutine);
			}

			_laserPowerDebounceRoutine = StartCoroutine(ApplyLaserPowerAfterDebounce(powerOn));
			return;
		}

		ApplyLaserPowerImmediate(powerOn);
	}

	private IEnumerator ApplyLaserPowerAfterDebounce(bool expectedPower)
	{
		yield return new WaitForSeconds(laserInverseDebounceDuration);

		if (_pendingLaserPower == expectedPower)
		{
			ApplyLaserPowerImmediate(expectedPower);
		}

		_laserPowerDebounceRoutine = null;
	}

	private void ApplyLaserPowerImmediate(bool powerOn)
	{
		if (_isLaserHitting == powerOn) return;

		_isLaserHitting = powerOn;
		ApplyLaserEffect(powerOn);
	}

	private bool TryApplyManualEffect(bool targetState)
	{
		if (switchType == eSwitch.Floating)
		{
			if (timedFloatingManualMode)
			{
				// 제한시간 방식은 ON 상태에서 다시 눌러도 끄지 않고,
				// 현재 카운트다운을 처음 설정된 최대 시간으로 충전합니다.
				if (_timedFloatingOwner != null &&
				    _timedFloatingOwner._floatingTimerRoutine != null &&
				    !_timedFloatingOwner._isEndingTimedFloating)
				{
					_timedFloatingOwner.RefreshTimedFloatingTimer();
					return true;
				}

				StartTimedFloating();
				return true;
			}

			return GravityManager.Instance.TryChangeFloatingManual(targetState);
		}

		eGravityDirection direction = targetState ? eGravityDirection.Inverse : eGravityDirection.Normal;
		return GravityManager.Instance.TryChangeDirectionManual(direction);
	}

	private bool CanFloatingSwitchBePressedBy(PlayerLogic player)
	{
		if (!requirePlayerColliderOverlapForFloating)
		{
			return true;
		}

		if (_interactionCollider == null || player == null)
		{
			return false;
		}

		Collider2D playerCollider = player.GetComponent<Collider2D>();
		if (playerCollider == null)
		{
			return false;
		}

		ColliderDistance2D distance = _interactionCollider.Distance(playerCollider);
		return distance.isOverlapped;
	}

	private void StartTimedFloating()
	{
		// 이 스위치의 잠금을 먼저 쥐고 나서 이전 타이머를 정리한다(그 사이 부유가 한 번 꺼졌다 켜지지 않도록).
		AcquireFloatingLock();

		if (_expiredCameraFocusOwner != null && _expiredCameraFocusOwner != this)
		{
			_expiredCameraFocusOwner.StopTimedFloatingVisual();
		}

		if (_timedFloatingOwner != null && _timedFloatingOwner != this)
		{
			_timedFloatingOwner.StopTimedFloatingVisual();
		}

		if (_floatingTimerRoutine != null)
		{
			// 같은 스위치의 타이머를 새로 시작한다. 잠금은 그대로 이어 쓴다.
			StopTimedFloatingVisual(false);
		}

		_timedFloatingOwner = this;
		_globalFloatingDuration = Mathf.Max(0.01f, floatingDuration);
		_floatingTimerRoutine = StartCoroutine(TimedFloatingRoutine());
	}

	private void RefreshTimedFloatingTimer()
	{
		_floatingRemaining = Mathf.Max(0.01f, floatingDuration);
		_globalFloatingDuration = _floatingRemaining;
		_globalFloatingRemaining = _floatingRemaining;
		UpdateDurationBarVisual();
		PlaySwitchSfx(true);
	}

	private void AcquireFloatingLock()
	{
		if (_holdsFloatingLock || GravityManager.Instance == null)
		{
			return;
		}

		_holdsFloatingLock = true;
		GravityManager.Instance.SetFloatingAndLock(true, true);
	}

	private void ReleaseFloatingLock()
	{
		if (!_holdsFloatingLock)
		{
			return;
		}

		_holdsFloatingLock = false;
		if (GravityManager.Instance != null)
		{
			GravityManager.Instance.SetFloatingAndLock(false, false);
		}
	}

	/// <param name="releaseLock">true면 이 스위치가 쥔 부유 잠금도 푼다(타이머를 중간에 끊을 때 잠금이 남지 않도록).</param>
	private void StopTimedFloatingVisual(bool releaseLock = true)
	{
		if (_floatingTimerRoutine != null)
		{
			StopCoroutine(_floatingTimerRoutine);
			_floatingTimerRoutine = null;
		}

		RestoreExpiredCameraFocusIfNeeded();
		_isEndingTimedFloating = false;
		_floatingRemaining = 0f;
		if (_timedFloatingOwner == this)
		{
			_timedFloatingOwner = null;
			_globalFloatingRemaining = 0f;
		}
		UpdateDurationBarVisual();

		// 타이머를 끊은 다음에 푼다(풀면서 오는 부유 해제 이벤트가 이 정리를 다시 부르지 않도록).
		if (releaseLock)
		{
			ReleaseFloatingLock();
		}
	}

	private IEnumerator TimedFloatingRoutine()
	{
		_floatingRemaining = Mathf.Max(0.01f, floatingDuration);
		_globalFloatingDuration = _floatingRemaining;
		_globalFloatingRemaining = _floatingRemaining;
		UpdateDurationBarVisual();

		while (_floatingRemaining > 0f && GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled)
		{
			_floatingRemaining -= Time.deltaTime;
			if (_timedFloatingOwner == this)
			{
				_globalFloatingRemaining = Mathf.Max(0f, _floatingRemaining);
			}
			UpdateDurationBarVisual();
			yield return null;
		}

		_floatingRemaining = 0f;
		if (_timedFloatingOwner == this)
		{
			_globalFloatingRemaining = 0f;
		}
		UpdateDurationBarVisual();

		_isEndingTimedFloating = true;
		yield return FloatingExpiredCameraRoutine();

		ReleaseFloatingLock();

		if (expiredViewHoldDuration > 0f && _expiredCameraFocusActive)
		{
			yield return new WaitForSeconds(expiredViewHoldDuration);
		}

		yield return ReturnCameraAfterExpiredRoutine();

		_isEndingTimedFloating = false;
		_floatingTimerRoutine = null;
		if (_timedFloatingOwner == this)
		{
			_timedFloatingOwner = null;
		}
	}

	private IEnumerator FloatingExpiredCameraRoutine()
	{
		if (!focusCameraOnFloatingExpired || ShouldSkipFloatingExpiredCameraForClearDoor())
		{
			yield break;
		}

		if (!CameraFocusSequenceLock.TryAcquire(this))
		{
			_expiredCameraFocusActive = false;
			yield break;
		}

		_expiredCameraFocusActive = true;

		_expiredVirtualCamera = FindFirstObjectByType<CinemachineCamera>();
		_expiredPlayer = GameObject.FindGameObjectWithTag("Player")?.transform;
		if (_expiredVirtualCamera == null || _expiredPlayer == null)
		{
			_expiredCameraFocusActive = false;
			CameraFocusSequenceLock.Release(this);
			yield break;
		}

		_expiredOriginalFollow = _expiredVirtualCamera.Follow;
		_expiredOriginalLookAt = _expiredVirtualCamera.LookAt;
		_expiredConfiner = _expiredVirtualCamera.GetComponent<CinemachineConfiner2D>();
		_expiredOriginalConfinerEnabled = _expiredConfiner != null && _expiredConfiner.enabled;
		_expiredOriginalOrthographicSize = _expiredVirtualCamera.Lens.OrthographicSize;
		_expiredCameraFocusOwner = this;

		if (pausePlayerDuringExpiredCamera)
		{
			_expiredPlayerRigidbody = _expiredPlayer.GetComponent<Rigidbody2D>();
			_expiredPlayerLogic = _expiredPlayer.GetComponent<PlayerLogic>();

			if (_expiredPlayerRigidbody != null)
			{
				_expiredOriginalPlayerVelocity = _expiredPlayerRigidbody.linearVelocity;
				_expiredOriginalPlayerSimulated = _expiredPlayerRigidbody.simulated;
				_expiredPlayerRigidbody.linearVelocity = Vector2.zero;
				_expiredPlayerRigidbody.simulated = false;
			}

			if (_expiredPlayerLogic != null)
			{
				_expiredOriginalPlayerLogicEnabled = _expiredPlayerLogic.enabled;
				_expiredPlayerLogic.enabled = false;
			}
		}

		Vector3 startPosition = _expiredVirtualCamera.transform.position;
		Vector3 focusPosition = transform.position + expiredFocusOffset;
		focusPosition.z = startPosition.z;

		_expiredVirtualCamera.Follow = null;
		_expiredVirtualCamera.LookAt = null;
		if (disableConfinerDuringExpiredCamera && _expiredConfiner != null)
		{
			_expiredConfiner.enabled = false;
		}

		float targetSize = zoomCameraOnFloatingExpired ? expiredFocusOrthographicSize : _expiredOriginalOrthographicSize;
		yield return MoveCameraRoutine(_expiredVirtualCamera, startPosition, focusPosition, _expiredOriginalOrthographicSize, targetSize, expiredCameraMoveDuration);
	}

	private bool ShouldSkipFloatingExpiredCameraForClearDoor()
	{
		ClearDoor clearDoor = FindFirstObjectByType<ClearDoor>();
		return clearDoor != null && (clearDoor.IsOpen || clearDoor.IsUnlocking);
	}

	private IEnumerator ReturnCameraAfterExpiredRoutine()
	{
		if (!_expiredCameraFocusActive || _expiredVirtualCamera == null || _expiredPlayer == null)
		{
			yield break;
		}

		Vector3 returnStart = _expiredVirtualCamera.transform.position;
		Vector3 playerPosition = _expiredPlayer.position;
		playerPosition.z = returnStart.z;

		yield return MoveCameraRoutine(_expiredVirtualCamera, returnStart, playerPosition, _expiredVirtualCamera.Lens.OrthographicSize, _expiredOriginalOrthographicSize, expiredCameraReturnDuration);

		_expiredVirtualCamera.Follow = _expiredOriginalFollow;
		_expiredVirtualCamera.LookAt = _expiredOriginalLookAt;
		if (_expiredConfiner != null)
		{
			_expiredConfiner.enabled = _expiredOriginalConfinerEnabled;
		}
		_expiredVirtualCamera.Lens.OrthographicSize = _expiredOriginalOrthographicSize;

		if (pausePlayerDuringExpiredCamera)
		{
			if (_expiredPlayerLogic != null)
			{
				_expiredPlayerLogic.enabled = _expiredOriginalPlayerLogicEnabled;
			}

			if (_expiredPlayerRigidbody != null)
			{
				_expiredPlayerRigidbody.simulated = _expiredOriginalPlayerSimulated;
				_expiredPlayerRigidbody.linearVelocity = _expiredOriginalPlayerVelocity;
			}
		}

		_expiredVirtualCamera = null;
		_expiredPlayer = null;
		_expiredPlayerRigidbody = null;
		_expiredPlayerLogic = null;
		_expiredConfiner = null;
		_expiredCameraFocusActive = false;
		if (_expiredCameraFocusOwner == this)
		{
			_expiredCameraFocusOwner = null;
		}
		CameraFocusSequenceLock.Release(this);
	}

	private void RestoreExpiredCameraFocusIfNeeded()
	{
		if (!_expiredCameraFocusActive)
		{
			return;
		}

		if (_expiredVirtualCamera != null)
		{
			_expiredVirtualCamera.Follow = _expiredOriginalFollow != null ? _expiredOriginalFollow : _expiredPlayer;
			_expiredVirtualCamera.LookAt = _expiredOriginalLookAt;
			_expiredVirtualCamera.Lens.OrthographicSize = _expiredOriginalOrthographicSize;
		}

		if (_expiredConfiner != null)
		{
			_expiredConfiner.enabled = _expiredOriginalConfinerEnabled;
		}

		if (pausePlayerDuringExpiredCamera)
		{
			if (_expiredPlayerLogic != null)
			{
				_expiredPlayerLogic.enabled = _expiredOriginalPlayerLogicEnabled || !_expiredPlayerLogic.enabled;
			}

			if (_expiredPlayerRigidbody != null)
			{
				_expiredPlayerRigidbody.simulated = _expiredOriginalPlayerSimulated || !_expiredPlayerRigidbody.simulated;
				_expiredPlayerRigidbody.linearVelocity = _expiredOriginalPlayerVelocity;
			}
		}

		_expiredVirtualCamera = null;
		_expiredPlayer = null;
		_expiredPlayerRigidbody = null;
		_expiredPlayerLogic = null;
		_expiredConfiner = null;
		_expiredCameraFocusActive = false;
		if (_expiredCameraFocusOwner == this)
		{
			_expiredCameraFocusOwner = null;
		}
		CameraFocusSequenceLock.Release(this);
	}

	private IEnumerator MoveCameraRoutine(CinemachineCamera virtualCamera, Vector3 from, Vector3 to, float fromSize, float toSize, float duration)
	{
		if (virtualCamera == null)
		{
			yield break;
		}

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

	private void ApplyLaserEffect(bool targetState)
	{
		if (switchType == eSwitch.Floating)
		{
			if (targetState)
			{
				if (timedFloatingManualMode)
				{
					StartTimedFloating();
				}
				else
				{
					AcquireFloatingLock();
				}

				return;
			}

			// 타이머가 돌고 있었다면 잠금도 함께 풀린다. 타이머 없이 레이저만 걸었던 잠금도 여기서 풀고,
			// 이미 풀렸다면(타이머가 끝난 뒤 등) 아무 일도 없다. 다른 스위치의 잠금은 건드리지 않는다.
			StopTimedFloatingVisual();
			ReleaseFloatingLock();
		}
		else
		{
			eGravityDirection direction = targetState ? eGravityDirection.Inverse : eGravityDirection.Normal;
			GravityManager.Instance.SetDirectionAndLock(direction, targetState);
		}
	}

	private bool CheckInteractionCondition(eGravityDirection currentDirection)
	{
		if (orientation == eSwitchOrientation.Upright) return currentDirection == eGravityDirection.Normal;
		if (orientation == eSwitchOrientation.Inverted) return currentDirection == eGravityDirection.Inverse;
		return true;
	}

	private void UpdateInteractionStateVisual(bool force)
	{
		if (_spriteRenderer == null || switchType != eSwitch.Inverse || GravityManager.Instance == null)
		{
			return;
		}

		bool canInteract = CheckInteractionCondition(GravityManager.Instance.CurrentDirection);
		if (!force && _hasInteractionVisualState && canInteract == _lastCanInteractVisualState)
		{
			return;
		}

		_hasInteractionVisualState = true;
		_lastCanInteractVisualState = canInteract;

		Material targetMaterial = canInteract ? interactableMaterial : unavailableMaterial;
		if (targetMaterial != null)
		{
			_spriteRenderer.sharedMaterial = targetMaterial;
		}

		_spriteRenderer.color = canInteract ? interactableColor : unavailableColor;
	}

	private void PlaySwitchSfx(bool isOn)
	{
		if (SfxManager.Instance == null) return;

		AudioClip clip = isOn ? switchOnClip : switchOffClip;
		if (clip != null)
		{
			SfxManager.Instance.PlaySfx(clip, sfxVolume);
		}
	}

	private void UpdateSpriteAnimation()
	{
		Sprite[] frames = GetCurrentFrames();
		if (frames == null || frames.Length <= 1 || visualFrameRate <= 0f)
		{
			return;
		}

		_visualTimer += Time.deltaTime;
		float frameInterval = 1f / visualFrameRate;
		if (_visualTimer < frameInterval)
		{
			return;
		}

		_visualTimer -= frameInterval;
		_visualFrameIndex = (_visualFrameIndex + 1) % frames.Length;
		UpdateVisual(false);
	}

	private void UpdateVisual(bool resetFrame)
	{
		Sprite[] frames = GetCurrentFrames();
		if (_spriteRenderer == null || frames == null || frames.Length == 0)
		{
			return;
		}

		if (resetFrame)
		{
			_visualFrameIndex = 0;
		}

		_spriteRenderer.sprite = frames[Mathf.Clamp(_visualFrameIndex, 0, frames.Length - 1)];
	}

	private Sprite[] GetCurrentFrames()
	{
		return _isOn ? spriteOn : spriteOff;
	}

	private void UpdateDurationBarVisual()
	{
		float displayedRemaining = GetDisplayedFloatingRemaining();
		float displayedDuration = GetDisplayedFloatingDuration();
		bool shouldShow = switchType == eSwitch.Floating && timedFloatingManualMode && displayedRemaining > 0f;

		if (durationBarRoot != null)
		{
			durationBarRoot.gameObject.SetActive(shouldShow);
		}

		if (durationBarFill != null)
		{
			float ratio = displayedDuration <= 0f ? 0f : Mathf.Clamp01(displayedRemaining / displayedDuration);
			durationBarFill.localScale = new Vector3(_durationFillOriginalScale.x * ratio, _durationFillOriginalScale.y, _durationFillOriginalScale.z);
		}
	}

	private float GetDisplayedFloatingRemaining()
	{
		if (switchType == eSwitch.Floating && timedFloatingManualMode)
		{
			return _globalFloatingRemaining;
		}

		return _floatingRemaining;
	}

	private float GetDisplayedFloatingDuration()
	{
		if (switchType == eSwitch.Floating && timedFloatingManualMode)
		{
			return _globalFloatingDuration;
		}

		return floatingDuration;
	}
}
