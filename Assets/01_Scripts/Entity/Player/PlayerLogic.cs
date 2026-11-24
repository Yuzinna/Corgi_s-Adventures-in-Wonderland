using UnityEngine;
using Unity.Cinemachine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(CinemachineImpulseSource))]
public class PlayerLogic : MonoBehaviour, IPlayerFeedbackSettings
{
	#region [1. Variables / Settings]
	[Header("Movement & Jump")]
	public float moveSpeed = 5f;
	[Header("Jump Settings")]
	[SerializeField] private float _baseJumpForce = 12f;
	public float floatingJumpMultiplier = 1.3f;

	public float CurrentJumpForce
	{
		get
		{
			bool isFloating = GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
			// 탐험형 방(RoomInfo가 있는 방)은 기본으로 보너스가 없다. 색의 효과는 ColorRestoredObject가 맡는다.
			return isFloating && RoomInfo.CurrentRestoredJumpBonus ? _baseJumpForce * floatingJumpMultiplier : _baseJumpForce;
		}
	}

	[Header("중력 전환 안정화")]
	[Tooltip("중력 방향이 바뀐 직후 이 시간 동안 점프 입력을 무시합니다. 레이저 중력 스위치가 빠르게 바뀔 때 점프 연타로 벽을 뚫는 현상을 막습니다.")]
	[SerializeField] private float gravityChangeJumpLockDuration = 0.15f;

	[Header("Layer Settings")]
	public LayerMask interactLayer;
	public LayerMask pushableLayers;
	public LayerMask standableLayers;

	[Header("상호작용")]
	[Tooltip("E 키로 상호작용할 수 있는 반경입니다. 이 안에서 가장 가까운 IInteractable 하나만 실행됩니다.")]
	[SerializeField] private float interactRadius = 1.5f;

	[Header("Ground Check")]
	public Vector3 groundCheckOffset;
	public float groundCheckDistance = 1f;
	[Tooltip("GroundCheck에서 바닥으로 인정할 최소 노멀 값입니다. 0.65면 벽/측면 접촉은 바닥으로 보지 않고, 실제 중력 반대 방향 면만 바닥으로 인정합니다.")]
	[SerializeField] private float minimumGroundNormal = 0.65f;

	[Header("작은 턱 / 코너 보정 - 기본")]
	[Tooltip("켜두면 타일맵과 개별 플랫폼 사이의 아주 작은 높이 차이에 걸렸을 때 플레이어를 살짝 위/아래로 보정합니다.")]
	[SerializeField] private bool enableStepCorrection = true;

	[Header("작은 턱 / 코너 보정 - 검사 범위")]
	[Tooltip("플레이어가 자동으로 넘어갈 수 있는 최대 턱 높이입니다. 너무 높이면 낮은 벽을 타고 오르는 것처럼 보일 수 있습니다.")]
	[SerializeField] private float maxStepCorrectionHeight = 0.12f;

	[Tooltip("이동 방향 앞쪽으로 턱이 있는지 확인하는 거리입니다. 너무 짧으면 큐브 위처럼 동적인 지지면에서 턱을 늦게 감지할 수 있고, 너무 길면 먼 벽에도 반응할 수 있습니다.")]
	[SerializeField] private float stepCorrectionCheckDistance = 0.24f;

	[Tooltip("콜라이더의 바닥 쪽 모서리에서 살짝 안쪽으로 들어와 검사하는 값입니다. 접촉면의 미세한 떨림을 줄입니다.")]
	[SerializeField] private float stepCorrectionBottomInset = 0.03f;

	[Header("작은 턱 / 코너 보정 - 안정성")]
	[Tooltip("최대 보정 높이를 몇 단계로 나누어 안전한 위치를 찾을지 정합니다. 높을수록 세밀하지만 검사 횟수가 늘어납니다.")]
	[SerializeField] private int stepCorrectionSearchSteps = 4;

	[Header("Visual & Audio")]
	[SerializeField] private Animator _animator;
	[SerializeField] private SpriteRenderer _spriteRenderer;
	public AudioSource audioSourceSFX;
	public AudioSource audioSourceLoop;
	public AudioClip walkSound;
	public AudioClip normalJumpSound;
	public AudioClip floatingJumpSound;
	public AudioClip hardLandSound;
	[SerializeField, Range(0f, 1f)] private float jumpSfxVolume = 0.6f;

	[Header("파티클(자식 오브젝트)")]
	public ParticleSystem landDustParticle;

	[Header("추락 진동 설정")]
	[Tooltip("이 거리 이상 추락해야 착지 진동과 파티클이 발생합니다.")]
	public float minFallDistanceForImpulse = 3f;

	/// <summary>현재 좌우 입력 값입니다(-1~1). 이동이 잠겨 있으면 항상 0입니다. 입력은 SetMoveInput으로만 넣습니다.</summary>
	public float MoveX { get; private set; }

	/// <summary>현재 중력 방향입니다. 1이면 아래(Normal), -1이면 위(Inverse)입니다.</summary>
	public float GravityDirection { get; private set; } = 1f;

	public bool IsPullHeld { get; private set; }

	/// <summary>지금 바닥(중력 방향 기준)에 서 있는지.</summary>
	public bool IsGrounded => _isGrounded;

	/// <summary>코기가 바라보는 좌우 방향입니다. 오른쪽이 1, 왼쪽이 -1입니다.</summary>
	public int FacingDir => _facingDir;

	/// <summary>이동이 잠겨 있는지. 잠근 호출자가 하나라도 남아 있으면 true(LockMovement, UnlockMovement).</summary>
	public bool IsMovementLocked => _movementLock.IsLocked;

	// --- State Variables ---
	private Rigidbody2D _rb;
	private Collider2D _col;
	private PlayerDeath _playerDeath;

	[SerializeField] private bool _isGrounded;
	[SerializeField] private bool _isPushing;

	private bool _jumpInputReceived = false;
	private readonly OwnerLock _movementLock = new OwnerLock(IsOwnerAlive);
	private int _facingDir = 1;
	private readonly ConveyorContact _conveyor = new ConveyorContact();
	private float _gravityChangeJumpLockTimer;

	// 협력 객체: 이 컴포넌트가 상태와 판단을 맡고, 감지와 겉모습, 피드백, 상호작용은 아래 객체들이 맡는다(Awake에서 만든다).
	private PlayerFeedback _feedback;
	private PlayerVisuals _visuals;
	private PlayerPushSensor _pushSensor;
	private PlayerGroundSensor _groundSensor;
	private PlayerInteractor _interactor;

	/// <summary>다른 컴포넌트의 Awake가 먼저 AddForcedInteractable을 불러도 안전하도록 처음 쓸 때 만든다.</summary>
	private PlayerInteractor Interactor => _interactor ??= new PlayerInteractor(this);

	#endregion

	#region [2. Unity Lifecycle]
	private void Awake()
	{
		_rb = GetComponent<Rigidbody2D>();
		_col = GetComponent<Collider2D>();
		_playerDeath = GetComponent<PlayerDeath>();
		_pushSensor = new PlayerPushSensor(transform, _col);
		_groundSensor = new PlayerGroundSensor(transform, _col, _rb, _pushSensor);

		if (_animator == null) _animator = GetComponent<Animator>();
		if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

		_visuals = new PlayerVisuals(_animator, _spriteRenderer);
		_feedback = new PlayerFeedback(this, _col, GetComponent<CinemachineImpulseSource>());
	}

	private void Start()
	{
		_visuals.MarkAlive();
		if (GravityManager.Instance != null)
		{
			ApplyGravityDirection(GravityManager.Instance.CurrentDirection);
		}
		_feedback.ResetFallTracking(transform.position.y);
	}

	private void Update()
	{
		_feedback.UpdateLoopVolume();
		if (IsGamePaused) return;
		UpdateDirectionVisuals();
		bool hasMoveInput = !IsMovementLocked && Mathf.Abs(MoveX) > 0.01f;
		_isPushing = ShouldShowPushingAnimation(hasMoveInput);
		UpdateAnimation();
	}

	private void FixedUpdate()
	{
		if (IsGamePaused) return;
		if (_playerDeath != null && _playerDeath.IsDead) return;
		if (_rb == null) return;

		_feedback.Tick(Time.fixedDeltaTime);
		if (_gravityChangeJumpLockTimer > 0f) _gravityChangeJumpLockTimer -= Time.fixedDeltaTime;
		_conveyor.Tick(Time.fixedDeltaTime);

		bool previousGrounded = _isGrounded;
		_isGrounded = GroundCheck();
		_feedback.TrackFall(_isGrounded, previousGrounded, transform.position.y, GravityDirection);

		bool hasMoveInput = !IsMovementLocked && Mathf.Abs(MoveX) > 0.01f;
		HandleMovementPhysics(hasMoveInput);
		HandleJumpPhysics();
	}
	#endregion

	#region [3. Input Methods]
	/// <summary>일시정지 중인지. GameManager가 없는 씬(단독 테스트 등)은 일시정지가 없는 것으로 본다. 모든 입력 진입점이 같은 기준을 쓴다.</summary>
	private static bool IsGamePaused => GameManager.Instance != null && GameManager.Instance.IsPaused;

	/// <summary>PlayerInput이 좌우 입력을 넘겨줄 때 호출합니다. 이동이 잠겨 있으면 0으로 처리합니다.</summary>
	public void SetMoveInput(float x)
	{
		MoveX = IsMovementLocked ? 0f : x;
	}

	public void SetPullHeld(bool held)
	{
		IsPullHeld = held && !IsMovementLocked;
	}

	public void OnInputJump()
	{
		if (IsMovementLocked) return;
		if (_gravityChangeJumpLockTimer > 0f) return;

		if (!IsGamePaused)
		{
			_jumpInputReceived = true;
		}
	}

	/// <summary>E 키. 누구에게 말을 걸지 고르고 실행하는 일은 PlayerInteractor가 하고, 반경과 레이어는 이 컴포넌트의 인스펙터 값을 그대로 넘긴다.</summary>
	public void OnInputInteract()
	{
		if (IsGamePaused) return;

		Interactor.Interact(new InteractionScanSettings(interactRadius, interactLayer));
	}

	public void OnInputDropThrough()
	{
		if (IsGamePaused) return;
		if (IsMovementLocked) return;
		if (!_isGrounded) return;

		Vector2 rayStart = transform.TransformPoint(groundCheckOffset);
		RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down * GravityDirection, groundCheckDistance, standableLayers);

		if (hit.collider != null)
		{
			SinglePlatformLogic platform = hit.collider.GetComponent<SinglePlatformLogic>();
			if (platform != null)
			{
				platform.DisableCollisionForDrop(_col);
			}
		}
	}
	#endregion

	#region [4. Physics Logic]
	private void HandleMovementPhysics(bool isMoving)
	{
		Vector2 v = _rb.linearVelocity;
		v.x = (IsMovementLocked ? 0f : MoveX * moveSpeed) + _conveyor.Speed;
		_rb.linearVelocity = v;

		if (IsMovementLocked)
		{
			_jumpInputReceived = false;
			_feedback.StopWalkLoop();
			return;
		}

		RequestPushToFrontPushable(isMoving);
		TryApplyStepCorrection(isMoving);

		_feedback.UpdateWalkLoop(_isGrounded && isMoving);
	}

	private void RequestPushToFrontPushable(bool isMoving)
	{
		if (!isMoving || !_isGrounded)
		{
			return;
		}

		_pushSensor.RequestPushToFront(MoveX, moveSpeed, GravityDirection, pushableLayers);
	}

	private bool ShouldShowPushingAnimation(bool hasMoveInput)
	{
		if (!_isGrounded || !hasMoveInput)
		{
			return false;
		}

		// 실제 이동 가능 여부와 애니메이션은 별개입니다. FloatingSwitch가 OFF라
		// 상자가 고정되어 있어도, 플레이어가 상자를 향해 힘을 주고 있으면
		// 걷기 대신 밀기 애니메이션을 보여줍니다.
		return _pushSensor.HasPushableAhead(Mathf.Sign(MoveX), GravityDirection, pushableLayers);
	}

	private void HandleJumpPhysics()
	{
		if (_gravityChangeJumpLockTimer > 0f)
		{
			_jumpInputReceived = false;
			return;
		}

		if (_isGrounded && _jumpInputReceived)
		{
			_rb.linearVelocity = new Vector2(_rb.linearVelocity.x, 0f);
			_rb.AddForce(Vector2.up * GravityDirection * CurrentJumpForce, ForceMode2D.Impulse);

			bool isFloating = GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
			_feedback.PlayJump(isFloating);
		}
		_jumpInputReceived = false;
	}

	/// <summary>발밑에 서 있을 수 있는 바닥이 있는지. 판정은 PlayerGroundSensor가 하고, 설정 값은 이 컴포넌트의 인스펙터 필드를 그대로 넘긴다.</summary>
	private bool GroundCheck()
	{
		return _groundSensor.IsGrounded(
			new GroundProbeSettings(groundCheckOffset, groundCheckDistance, minimumGroundNormal, standableLayers),
			GravityDirection);
	}

	private void TryApplyStepCorrection(bool isMoving)
	{
		if (!isMoving || !_isGrounded)
		{
			return;
		}

		_groundSensor.TryCorrectStep(
			new StepCorrectionSettings(enableStepCorrection, maxStepCorrectionHeight, stepCorrectionCheckDistance, stepCorrectionBottomInset, stepCorrectionSearchSteps, standableLayers),
			Mathf.Sign(MoveX),
			GravityDirection);
	}
	#endregion

	#region [5. Visuals & Gravity & Collision]
	// 피드백 설정: 인스펙터 필드를 PlayerFeedback이 읽는 인터페이스로 노출한다(필드 이름과 프리팹 값은 그대로).
	AudioSource IPlayerFeedbackSettings.SfxSource => audioSourceSFX;
	AudioSource IPlayerFeedbackSettings.LoopSource => audioSourceLoop;
	AudioClip IPlayerFeedbackSettings.WalkSound => walkSound;
	AudioClip IPlayerFeedbackSettings.NormalJumpSound => normalJumpSound;
	AudioClip IPlayerFeedbackSettings.FloatingJumpSound => floatingJumpSound;
	AudioClip IPlayerFeedbackSettings.HardLandSound => hardLandSound;
	float IPlayerFeedbackSettings.JumpSfxVolume => jumpSfxVolume;
	ParticleSystem IPlayerFeedbackSettings.LandDustParticle => landDustParticle;
	float IPlayerFeedbackSettings.MinFallDistanceForImpulse => minFallDistanceForImpulse;

	/// <summary>GravityManager가 중력 방향이 바뀔 때 호출한다. 중력 스케일과 스프라이트 상하 반전을 맞춘다.</summary>
	public void ApplyGravityDirection(eGravityDirection direction)
	{
		if (_rb == null || GravityManager.Instance == null) return;

		float nextGravityDirection = direction == eGravityDirection.Normal ? 1f : -1f;
		bool directionChanged = !Mathf.Approximately(GravityDirection, nextGravityDirection);
		if (directionChanged)
		{
			_jumpInputReceived = false;
			_gravityChangeJumpLockTimer = Mathf.Max(_gravityChangeJumpLockTimer, gravityChangeJumpLockDuration);
		}

		GravityDirection = nextGravityDirection;
		_rb.gravityScale = nextGravityDirection * GravityManager.Instance.normalGravityScale;

		_visuals.ApplyGravityFlip(nextGravityDirection);
	}

	private void UpdateDirectionVisuals()
	{
		if (MoveX > 0.01f)
		{
			_facingDir = 1;
		}
		else if (MoveX < -0.01f)
		{
			_facingDir = -1;
		}

		_visuals.SetFacing(_facingDir);
	}

	private void UpdateAnimation()
	{
		_visuals.UpdateAnimation(MoveX, moveSpeed, _rb.linearVelocity.y, GravityDirection, _isGrounded, _isPushing);
	}

	private void OnCollisionStay2D(Collision2D other)
	{
		_conveyor.OnContact(other);

		if (IsMovementLocked)
		{
			return;
		}

		_pushSensor.HandleCollisionStay(other, MoveX, moveSpeed, GravityDirection, pushableLayers);
	}

	/// <summary>
	/// owner 몫의 이동 잠금을 건다(대화창, 연출, 사망 등). 잠그는 순간 걷던 것을 멈춘다.
	/// 같은 owner가 다시 불러도 한 번으로 치고, 다른 호출자가 건 잠금은 owner가 풀어도 그대로 남는다.
	/// 반드시 같은 owner(보통 this)로 UnlockMovement를 불러 풀어야 한다.
	/// </summary>
	public void LockMovement(object owner)
	{
		_movementLock.Acquire(owner);

		IsPullHeld = false;
		MoveX = 0f;
		_jumpInputReceived = false;
		if (_rb != null)
		{
			_rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
		}
		_feedback?.StopWalkLoop();
	}

	/// <summary>owner 몫의 이동 잠금을 푼다. 다른 호출자의 잠금이 남아 있으면 계속 잠겨 있다. owner가 걸지 않았다면 아무 일도 없다.</summary>
	public void UnlockMovement(object owner)
	{
		_movementLock.Release(owner);
	}

	/// <summary>잠금을 건 호출자가 파괴됐는데 풀지 못한 경우에도 플레이어가 영영 잠기지 않게, 파괴된 호출자의 잠금은 없는 것으로 본다.</summary>
	private static bool IsOwnerAlive(object owner)
	{
		return !(owner is UnityEngine.Object unityObject) || unityObject != null;
	}

	/// <summary>
	/// E 입력을 이 대상이 가로채게 한다(대화창, 엔딩 연출). 여러 대상이 겹치면 가장 나중에 올린 대상이 받고,
	/// 그 대상이 RemoveForcedInteractable로 빠지면 이전 대상이 다시 받는다.
	/// </summary>
	public void AddForcedInteractable(IInteractable interactable)
	{
		Interactor.AddForcedTarget(interactable);
	}

	/// <summary>올려 둔 강제 상호작용을 뺀다. 올린 적 없으면 아무 일도 없고, 다른 대상이 올린 것은 그대로 남는다.</summary>
	public void RemoveForcedInteractable(IInteractable interactable)
	{
		Interactor.RemoveForcedTarget(interactable);
	}

	private void OnCollisionEnter2D(Collision2D other)
	{
		_conveyor.OnContact(other);
	}

	private void OnCollisionExit2D(Collision2D other)
	{
		_conveyor.OnExit(other);
	}
	#endregion
}
