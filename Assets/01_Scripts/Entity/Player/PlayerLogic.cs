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

	// --- State Variables ---
	private Rigidbody2D _rb;
	private Collider2D _col;
	private PlayerDeath _playerDeath;

	[SerializeField] private bool _isGrounded;
	[SerializeField] private bool _isPushing;

	private bool _jumpInputReceived = false;
	private bool _isMovementLocked;
	private IInteractable _forcedInteractable;
	private int _facingDir = 1;
	private readonly ConveyorContact _conveyor = new ConveyorContact();
	private float _gravityChangeJumpLockTimer;

	// 협력 객체: 이 컴포넌트가 상태와 판단을 맡고, 감지와 겉모습, 피드백은 아래 객체들이 맡는다(Awake에서 만든다).
	private PlayerFeedback _feedback;
	private PlayerVisuals _visuals;

	// 물리 쿼리 결과를 담는 재사용 버퍼. 매 프레임 배열을 새로 만들지 않기 위한 것이다.
	private const int QueryBufferSize = 32;
	private readonly Collider2D[] _overlapBuffer = new Collider2D[QueryBufferSize];
	private PlayerPushSensor _pushSensor;
	private PlayerGroundSensor _groundSensor;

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
		bool hasMoveInput = !_isMovementLocked && Mathf.Abs(MoveX) > 0.01f;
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

		bool hasMoveInput = !_isMovementLocked && Mathf.Abs(MoveX) > 0.01f;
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
		MoveX = _isMovementLocked ? 0f : x;
	}

	public void SetPullHeld(bool held)
	{
		IsPullHeld = held && !_isMovementLocked;
	}

	public void OnInputJump()
	{
		if (_isMovementLocked) return;
		if (_gravityChangeJumpLockTimer > 0f) return;

		if (!IsGamePaused)
		{
			_jumpInputReceived = true;
		}
	}

	public void OnInputInteract()
	{
		if (IsGamePaused) return;

		if (_forcedInteractable != null)
		{
			_forcedInteractable.Interact(this);
			return;
		}

		// 1. 플레이어 중심에서 반경 안의 모든 '상호작용 물체'를 스캔합니다.
		int hitCount = Physics2D.OverlapCircle(transform.position, interactRadius, PlayerPhysics.CreateFilter(interactLayer), _overlapBuffer);
		if (hitCount == 0) return; // 주변에 아무것도 없으면 취소

		IInteractable closestInteractable = null;
		float minDistance = float.MaxValue;

		// 2. 스캔된 물체 중 가장 가까운 대상 하나를 찾습니다.
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hit = _overlapBuffer[i];
			if (hit == null) continue;

			IInteractable interactable = hit.GetComponent<IInteractable>();
			if (interactable != null)
			{
				float distance = Vector2.Distance(transform.position, hit.transform.position);
				if (distance < minDistance)
				{
					minDistance = distance;
					closestInteractable = interactable;
				}
			}
		}

		// 3. 찾은 대상에게만 상호작용(말걸기, 스위치 누르기 등)을 실행합니다.
		if (closestInteractable != null)
		{
			// 스스로 상호작용 가능 여부를 관리하는 대상(IInteractionGate)이 막혀 있으면 Interact 대신
			// 대상 고유의 반응 + 하단 대화창(InteractionDialogue 또는 기본 문구)을 보인다.
			if (closestInteractable is IInteractionGate gate && !gate.CanInteract(this))
			{
				gate.OnInteractBlocked(this);
				InteractionDialogue.ShowBlocked(closestInteractable as Component, gate.BlockedFallbackLine, this);
				return;
			}

			closestInteractable.Interact(this);
		}
	}

	public void OnInputDropThrough()
	{
		if (IsGamePaused) return;
		if (_isMovementLocked) return;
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
		v.x = (_isMovementLocked ? 0f : MoveX * moveSpeed) + _conveyor.Speed;
		_rb.linearVelocity = v;

		if (_isMovementLocked)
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

		if (_isMovementLocked)
		{
			return;
		}

		_pushSensor.HandleCollisionStay(other, MoveX, moveSpeed, GravityDirection, pushableLayers);
	}

	public void SetMovementLocked(bool locked)
	{
		_isMovementLocked = locked;
		if (locked)
		{
			IsPullHeld = false;
			MoveX = 0f;
			_jumpInputReceived = false;
			if (_rb != null)
			{
				_rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
			}
			_feedback?.StopWalkLoop();
		}
	}

	public void SetForcedInteractable(IInteractable interactable)
	{
		_forcedInteractable = interactable;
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
