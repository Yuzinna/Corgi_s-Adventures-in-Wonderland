using UnityEngine;
using System.Collections.Generic;
using Unity.Cinemachine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(CinemachineImpulseSource))]
public class PlayerLogic : MonoBehaviour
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

	private CinemachineImpulseSource _impulseSource;

	[SerializeField] private bool _isGrounded;
	[SerializeField] private bool _isPushing;

	private bool _jumpInputReceived = false;
	private bool _isMovementLocked;
	private IInteractable _forcedInteractable;
	private int _facingDir = 1;
	private float _conveyorSpeed = 0f;
	// Keep the previous belt speed very briefly while adjacent belt contacts are exchanged.
	// Without this, OnCollisionExit from the previous belt can clear the speed before
	// OnCollisionStay from the next belt is received.
	private readonly HashSet<SurfaceEffector2D> _activeConveyorEffectors = new();
	private const float ConveyorContactGraceTime = 0.05f;
	private float _conveyorContactGraceTimer;
	private float _gravityChangeJumpLockTimer;

	// 착지 연출 계산용
	private float _particleCooldownTimer;
	private float _peakY; // 공중에서 도달한 가장 높은(또는 가장 낮은) Y 지점
	private const float HardLandCooldown = 0.2f;

	// 물리 쿼리 결과를 담는 재사용 버퍼. 매 프레임 배열을 새로 만들지 않기 위한 것이다.
	private const int QueryBufferSize = 32;
	private readonly Collider2D[] _overlapBuffer = new Collider2D[QueryBufferSize];
	private readonly RaycastHit2D[] _castBuffer = new RaycastHit2D[QueryBufferSize];
	private readonly PushableStepCorrection[] _frontPushables = new PushableStepCorrection[8];

	private static readonly int AnimHashSpeed = Animator.StringToHash("Speed");
	private static readonly int AnimHashIsGrounded = Animator.StringToHash("IsGrounded");
	private static readonly int AnimHashIsPushing = Animator.StringToHash("IsPushing");
	private static readonly int AnimHashYSpeed = Animator.StringToHash("YSpeed");
	private static readonly int AnimHashAlive = Animator.StringToHash("Alive");
	private const float PushableStandingSurfaceTolerance = 0.08f;
	private const float PushableStandingHorizontalOverlap = 0.05f;
	private const float FrontPushableCheckOffset = 0.06f;
	private const float FrontPushableCheckWidth = 0.12f;
	private const float FrontPushableCheckHeightScale = 0.72f;
	#endregion

	#region [2. Unity Lifecycle]
	private void Awake()
	{
		_rb = GetComponent<Rigidbody2D>();
		_col = GetComponent<Collider2D>();
		_playerDeath = GetComponent<PlayerDeath>();
		_impulseSource = GetComponent<CinemachineImpulseSource>();

		if (_animator == null) _animator = GetComponent<Animator>();
		if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

		if (audioSourceSFX != null) audioSourceSFX.volume = 0.6f;
	}

	private void Start()
	{
		if (_animator != null) _animator.SetBool(AnimHashAlive, true);
		if (GravityManager.Instance != null)
		{
			ApplyGravityDirection(GravityManager.Instance.CurrentDirection);
		}
		_peakY = transform.position.y;
	}

	private void Update()
	{
		UpdateLoopSfxVolume();
		if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
		UpdateDirectionVisuals();
		bool hasMoveInput = !_isMovementLocked && Mathf.Abs(MoveX) > 0.01f;
		_isPushing = ShouldShowPushingAnimation(hasMoveInput);
		UpdateAnimation();
	}

	private void FixedUpdate()
	{
		if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
		if (_playerDeath != null && _playerDeath.IsDead) return;
		if (_rb == null) return;

		if (_particleCooldownTimer > 0f) _particleCooldownTimer -= Time.fixedDeltaTime;
		if (_gravityChangeJumpLockTimer > 0f) _gravityChangeJumpLockTimer -= Time.fixedDeltaTime;
		UpdateConveyorContactState();

		bool previousGrounded = _isGrounded;
		_isGrounded = GroundCheck();
		UpdateFallTracking(previousGrounded);

		bool hasMoveInput = !_isMovementLocked && Mathf.Abs(MoveX) > 0.01f;
		HandleMovementPhysics(hasMoveInput);
		HandleJumpPhysics();
	}
	#endregion

	#region [3. Input Methods]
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

		if (GameManager.Instance != null && !GameManager.Instance.IsPaused)
		{
			_jumpInputReceived = true;
		}
	}

	public void OnInputInteract()
	{
		if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

		if (_forcedInteractable != null)
		{
			_forcedInteractable.Interact(this);
			return;
		}

		// 1. 플레이어 중심에서 반경 안의 모든 '상호작용 물체'를 스캔합니다.
		int hitCount = Physics2D.OverlapCircle(transform.position, interactRadius, CreateFilter(interactLayer), _overlapBuffer);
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
	/// <summary>
	/// 모든 물리 쿼리에 쓰는 필터. NoFilter로 시작해 트리거 포함 여부를 기존 기본 동작(포함)과 같게 유지하고,
	/// 트리거 제외는 각 호출부의 isTrigger 검사가 맡는다.
	/// </summary>
	private static ContactFilter2D CreateFilter(LayerMask mask)
	{
		ContactFilter2D filter = ContactFilter2D.noFilter;
		filter.SetLayerMask(mask);
		return filter;
	}

	private void PlaySfx(AudioClip clip, float volume = 1f)
	{
		if (clip == null) return;

		// SfxManager가 있으면 우선 사용하고, 없으면 플레이어의 AudioSource로 재생한다.
		if (SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, volume);
		}
		else if (audioSourceSFX != null)
		{
			audioSourceSFX.PlayOneShot(clip);
		}
	}

	/// <summary>공중에서 가장 높이(또는 낮게) 간 지점을 갱신하고, 착지하는 순간 추락 거리에 따라 연출을 재생한다.</summary>
	private void UpdateFallTracking(bool previousGrounded)
	{
		if (!_isGrounded)
		{
			// 중력 방향에 따라 가장 높은(뒤집힌 중력이면 가장 낮은) 지점을 갱신
			if (GravityDirection == 1f)
			{
				_peakY = Mathf.Max(_peakY, transform.position.y);
			}
			else
			{
				_peakY = Mathf.Min(_peakY, transform.position.y);
			}
			return;
		}

		// 착지하는 순간
		if (!previousGrounded)
		{
			float fallDistance = Mathf.Abs(transform.position.y - _peakY);
			if (fallDistance >= minFallDistanceForImpulse && _particleCooldownTimer <= 0f)
			{
				PlayHardLanding();
				_particleCooldownTimer = HardLandCooldown;
			}
		}

		// 땅에 서 있는 동안은 현재 위치를 피크 지점으로 초기화
		_peakY = transform.position.y;
	}

	private void PlayHardLanding()
	{
		if (landDustParticle != null)
		{
			landDustParticle.transform.position = _col.bounds.center;
			float rotZ = (GravityDirection == -1f) ? 180f : 0f;
			landDustParticle.transform.rotation = Quaternion.Euler(0, 0, rotZ);
			landDustParticle.Play();
		}

		if (_impulseSource != null)
		{
			_impulseSource.GenerateImpulse();
		}

		PlaySfx(hardLandSound);
	}

	private void HandleMovementPhysics(bool isMoving)
	{
		Vector2 v = _rb.linearVelocity;
		v.x = (_isMovementLocked ? 0f : MoveX * moveSpeed) + _conveyorSpeed;
		_rb.linearVelocity = v;

		if (_isMovementLocked)
		{
			_jumpInputReceived = false;
			if (audioSourceLoop != null && audioSourceLoop.isPlaying)
			{
				audioSourceLoop.Stop();
			}
			return;
		}

		RequestPushToFrontPushable(isMoving);
		TryApplyStepCorrection(isMoving);

		if (audioSourceLoop != null)
		{
			if (_isGrounded && isMoving)
			{
				if (!audioSourceLoop.isPlaying)
				{
					audioSourceLoop.clip = walkSound;
					audioSourceLoop.loop = true;
					audioSourceLoop.Play();
				}
			}
			else if (audioSourceLoop.isPlaying)
			{
				audioSourceLoop.Stop();
			}
		}
	}

	private void RequestPushToFrontPushable(bool isMoving)
	{
		if (!isMoving || !_isGrounded)
		{
			return;
		}

		float moveDirection = Mathf.Sign(MoveX);
		int count = CollectFrontPushables(moveDirection);
		for (int i = 0; i < count; i++)
		{
			PushableStepCorrection pushable = _frontPushables[i];
			if (!pushable.CanBePushed)
			{
				continue;
			}

			pushable.RequestPushFromPlayer(moveDirection, Mathf.Abs(MoveX * moveSpeed));
		}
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
		return CollectFrontPushables(Mathf.Sign(MoveX)) > 0;
	}

	/// <summary>
	/// 이동 방향 바로 앞에 있는 밀 수 있는 물체를 _frontPushables에 모으고 개수를 돌려준다.
	/// 밀기 요청과 밀기 애니메이션 판정이 같은 검사를 쓰도록 한 곳에 모았다.
	/// </summary>
	private int CollectFrontPushables(float moveDirection)
	{
		if (_col == null || Mathf.Approximately(moveDirection, 0f))
		{
			return 0;
		}

		Bounds bounds = _col.bounds;
		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		Vector2 center = new Vector2(frontX + moveDirection * FrontPushableCheckOffset, bounds.center.y);
		Vector2 size = new Vector2(FrontPushableCheckWidth, bounds.size.y * FrontPushableCheckHeightScale);

		int hitCount = Physics2D.OverlapBox(center, size, 0f, CreateFilter(pushableLayers), _overlapBuffer);
		int found = 0;
		for (int i = 0; i < hitCount && found < _frontPushables.Length; i++)
		{
			Collider2D hit = _overlapBuffer[i];
			if (hit == null || hit.isTrigger || hit == _col || hit.transform.IsChildOf(transform))
			{
				continue;
			}

			if (IsStandingOnPushable(hit))
			{
				continue;
			}

			if (!IsMovingTowardPushable(hit, moveDirection))
			{
				continue;
			}

			PushableStepCorrection pushable = hit.GetComponentInParent<PushableStepCorrection>();
			if (pushable == null)
			{
				continue;
			}

			_frontPushables[found++] = pushable;
		}

		return found;
	}

	private bool IsStandingOnPushable(Collider2D pushableCollider)
	{
		if (pushableCollider == null || _col == null)
		{
			return false;
		}

		Bounds playerBounds = _col.bounds;
		Bounds pushableBounds = pushableCollider.bounds;

		float playerGravitySide = GravityDirection >= 0f ? playerBounds.min.y : playerBounds.max.y;
		float pushableStandingSurface = GravityDirection >= 0f ? pushableBounds.max.y : pushableBounds.min.y;
		bool isNearStandingSurface = GravityDirection >= 0f
			? playerGravitySide >= pushableStandingSurface - PushableStandingSurfaceTolerance
			: playerGravitySide <= pushableStandingSurface + PushableStandingSurfaceTolerance;

		if (!isNearStandingSurface)
		{
			return false;
		}

		float horizontalOverlap = Mathf.Min(playerBounds.max.x, pushableBounds.max.x) - Mathf.Max(playerBounds.min.x, pushableBounds.min.x);
		return horizontalOverlap > PushableStandingHorizontalOverlap;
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
			PlaySfx(isFloating ? floatingJumpSound : normalJumpSound, jumpSfxVolume);
		}
		_jumpInputReceived = false;
	}

	private void UpdateLoopSfxVolume()
	{
		if (audioSourceLoop == null)
		{
			return;
		}

		audioSourceLoop.volume = SfxManager.Instance != null
			? SfxManager.Instance.MasterVolume
			: 1f;
	}

	private bool GroundCheck()
	{
		Vector2 rayStart = transform.TransformPoint(groundCheckOffset);

		float boxWidth = _col.bounds.size.x * 0.8f;
		Vector2 size = new Vector2(boxWidth, 0.1f);

		int hitCount = Physics2D.BoxCast(rayStart, size, 0f, Vector2.down * GravityDirection, CreateFilter(standableLayers), _castBuffer, groundCheckDistance);
		Vector2 groundNormal = Vector2.up * GravityDirection;

		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _castBuffer[i];
			if (hit.collider == null || hit.collider == _col || hit.collider.isTrigger || hit.collider.transform.IsChildOf(transform))
			{
				continue;
			}

			if (Vector2.Dot(hit.normal, groundNormal) >= minimumGroundNormal)
			{
				return true;
			}
		}

		return false;
	}

	private void TryApplyStepCorrection(bool isMoving)
	{
		if (!enableStepCorrection || !isMoving || !_isGrounded || _col == null || _rb == null)
		{
			return;
		}

		float moveDirection = Mathf.Sign(MoveX);
		if (Mathf.Approximately(moveDirection, 0f))
		{
			return;
		}

		Bounds bounds = _col.bounds;
		Vector2 horizontalDirection = Vector2.right * moveDirection;
		Vector2 stepUpDirection = Vector2.up * GravityDirection;

		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		float gravitySideY = GravityDirection > 0f ? bounds.min.y : bounds.max.y;
		float bottomInset = Mathf.Max(0.001f, stepCorrectionBottomInset);
		float maxStepHeight = Mathf.Max(0.001f, maxStepCorrectionHeight);
		float checkDistance = Mathf.Max(0.001f, stepCorrectionCheckDistance);

		Vector2 lowerCheckOrigin = new Vector2(frontX, gravitySideY + bottomInset * GravityDirection);
		Vector2 upperCheckOrigin = new Vector2(frontX, gravitySideY + maxStepHeight * GravityDirection);

		RaycastHit2D lowerHit = FindFirstStepCorrectionHit(lowerCheckOrigin, horizontalDirection, checkDistance);
		if (lowerHit.collider == null)
		{
			return;
		}

		RaycastHit2D upperHit = FindFirstStepCorrectionHit(upperCheckOrigin, horizontalDirection, checkDistance);
		if (upperHit.collider != null)
		{
			return;
		}

		if (HasBlockingStepCorrectionCastHit(stepUpDirection, maxStepHeight))
		{
			return;
		}

		int searchSteps = Mathf.Max(1, stepCorrectionSearchSteps);
		for (int i = 1; i <= searchSteps; i++)
		{
			float correctionHeight = maxStepHeight * i / searchSteps;
			Vector2 correction = stepUpDirection * correctionHeight;

			if (CanFitAfterStepCorrection(correction))
			{
				_rb.position += correction;
				return;
			}
		}
	}

	private ContactFilter2D CreateStepCorrectionFilter()
	{
		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(standableLayers);
		filter.useLayerMask = true;
		filter.useTriggers = false;
		return filter;
	}

	private bool CanFitAfterStepCorrection(Vector2 correction)
	{
		Bounds bounds = _col.bounds;
		Vector2 center = (Vector2)bounds.center + correction;
		Vector2 size = new Vector2(
			Mathf.Max(0.01f, bounds.size.x * 0.92f),
			Mathf.Max(0.01f, bounds.size.y * 0.92f)
		);

		int hitCount = Physics2D.OverlapBox(center, size, 0f, CreateFilter(standableLayers), _overlapBuffer);
		for (int i = 0; i < hitCount; i++)
		{
			if (ShouldIgnoreStepCorrectionHit(_overlapBuffer[i]))
			{
				continue;
			}

			return false;
		}

		return true;
	}

	private bool HasBlockingStepCorrectionCastHit(Vector2 direction, float distance)
	{
		int hitCount = _col.Cast(direction, CreateStepCorrectionFilter(), _castBuffer, distance);
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hitCollider = _castBuffer[i].collider;
			if (ShouldIgnoreStepCorrectionHit(hitCollider))
			{
				continue;
			}

			if (!IsBlockingHeadroomHit(_castBuffer[i], direction))
			{
				continue;
			}

			return true;
		}

		return false;
	}

	private bool IsBlockingHeadroomHit(RaycastHit2D hit, Vector2 stepUpDirection)
	{
		if (hit.collider == null)
		{
			return false;
		}

		Vector2 expectedCeilingNormal = -stepUpDirection.normalized;
		return Vector2.Dot(hit.normal, expectedCeilingNormal) > 0.45f;
	}

	/// <summary>레이를 쏴서 무시 대상이 아닌 가장 가까운 충돌을 돌려준다. 없으면 collider가 null인 기본값.</summary>
	private RaycastHit2D FindFirstStepCorrectionHit(Vector2 origin, Vector2 direction, float distance)
	{
		int hitCount = Physics2D.Raycast(origin, direction, CreateFilter(standableLayers), _castBuffer, distance);
		RaycastHit2D closest = default;
		float closestDistance = float.MaxValue;
		for (int i = 0; i < hitCount; i++)
		{
			if (ShouldIgnoreStepCorrectionHit(_castBuffer[i].collider))
			{
				continue;
			}

			if (_castBuffer[i].distance < closestDistance)
			{
				closestDistance = _castBuffer[i].distance;
				closest = _castBuffer[i];
			}
		}

		return closest;
	}

	private bool ShouldIgnoreStepCorrectionHit(Collider2D hit)
	{
		if (hit == null || hit == _col || hit.isTrigger || hit.transform.IsChildOf(transform))
		{
			return true;
		}

		return IsCurrentStandingPushableSupport(hit);
	}

	private bool IsCurrentStandingPushableSupport(Collider2D hit)
	{
		PushableStepCorrection pushable = hit.GetComponentInParent<PushableStepCorrection>();
		if (pushable == null)
		{
			return false;
		}

		Collider2D pushableRootCollider = pushable.GetComponent<Collider2D>();
		if (pushableRootCollider != null && IsStandingOnPushable(pushableRootCollider))
		{
			return true;
		}

		return IsStandingOnPushable(hit);
	}
	#endregion

	#region [5. Visuals & Gravity & Collision]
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

		if (_spriteRenderer != null)
		{
			Vector3 currentScale = _spriteRenderer.transform.localScale;
			_spriteRenderer.transform.localScale = new Vector3(
				Mathf.Abs(currentScale.x),
				nextGravityDirection * Mathf.Abs(currentScale.y),
				Mathf.Abs(currentScale.z));
		}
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

		if (_spriteRenderer != null)
		{
			_spriteRenderer.flipX = (_facingDir == -1);
		}
	}

	private void UpdateAnimation()
	{
		if (_animator == null) return;

		float speedX = Mathf.Abs(MoveX * moveSpeed);
		float speedY = _rb.linearVelocity.y * GravityDirection;

		_animator.SetFloat(AnimHashSpeed, speedX);
		_animator.SetBool(AnimHashIsGrounded, _isGrounded);
		_animator.SetBool(AnimHashIsPushing, _isPushing);
		_animator.SetFloat(AnimHashYSpeed, speedY);
	}

	private void OnCollisionStay2D(Collision2D other)
	{
		UpdateConveyorSpeed(other);

		if (_isMovementLocked)
		{
			return;
		}

		int layerMask = 1 << other.gameObject.layer;
		if ((layerMask & pushableLayers) == 0)
		{
			return;
		}

		if (Mathf.Abs(MoveX) <= 0.01f || !HasSideContact(other))
		{
			return;
		}

		float moveDirection = Mathf.Sign(MoveX);
		if (IsStandingOnPushable(other.collider) || !IsMovingTowardPushable(other.collider, moveDirection))
		{
			return;
		}

		PushableStepCorrection pushable = other.gameObject.GetComponentInParent<PushableStepCorrection>();
		if (pushable != null)
		{
			pushable.RequestPushFromPlayer(moveDirection, Mathf.Abs(MoveX * moveSpeed));
		}
	}

	/// <summary>접촉면 중에 옆면(수평에 가까운 노멀)이 하나라도 있는지 확인한다.</summary>
	private static bool HasSideContact(Collision2D collision)
	{
		for (int i = 0; i < collision.contactCount; i++)
		{
			Vector2 normal = collision.GetContact(i).normal;
			if (Mathf.Abs(normal.x) > 0.5f && Mathf.Abs(normal.y) < 0.5f)
			{
				return true;
			}
		}

		return false;
	}

	private bool IsMovingTowardPushable(Collider2D pushableCollider, float moveDirection)
	{
		if (pushableCollider == null || _col == null || Mathf.Abs(moveDirection) < 0.01f)
		{
			return false;
		}

		float playerCenterX = _col.bounds.center.x;
		float pushableCenterX = pushableCollider.bounds.center.x;
		const float centerTolerance = 0.01f;

		return moveDirection > 0f
			? playerCenterX < pushableCenterX - centerTolerance
			: playerCenterX > pushableCenterX + centerTolerance;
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
			if (audioSourceLoop != null && audioSourceLoop.isPlaying)
			{
				audioSourceLoop.Stop();
			}
		}
	}

	public void SetForcedInteractable(IInteractable interactable)
	{
		_forcedInteractable = interactable;
	}

	private void OnCollisionEnter2D(Collision2D other)
	{
		UpdateConveyorSpeed(other);
	}

	private void OnCollisionExit2D(Collision2D other)
	{
		SurfaceEffector2D effector = other.gameObject.GetComponent<SurfaceEffector2D>();
		if (effector != null)
		{
			_activeConveyorEffectors.Remove(effector);
			_conveyorContactGraceTimer = ConveyorContactGraceTime;
		}
	}

	private void UpdateConveyorSpeed(Collision2D collision)
	{
		SurfaceEffector2D effector = collision.gameObject.GetComponent<SurfaceEffector2D>();
		if (effector != null)
		{
			_activeConveyorEffectors.Add(effector);
			_conveyorSpeed = effector.speed;
			_conveyorContactGraceTimer = ConveyorContactGraceTime;
		}
	}

	private void UpdateConveyorContactState()
	{
		_activeConveyorEffectors.RemoveWhere(effector => effector == null || !effector.isActiveAndEnabled);
		if (_activeConveyorEffectors.Count > 0)
		{
			return;
		}

		if (_conveyorContactGraceTimer > 0f)
		{
			_conveyorContactGraceTimer -= Time.fixedDeltaTime;
			return;
		}

		_conveyorSpeed = 0f;
	}
	#endregion
}
