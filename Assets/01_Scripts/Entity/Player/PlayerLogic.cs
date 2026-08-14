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
			return isFloating ? _baseJumpForce * floatingJumpMultiplier : _baseJumpForce;
		}
	}

	[Header("Gravity State")]
	public float _gravityDirection = 1f;

	[Header("중력 전환 안정화")]
	[Tooltip("중력 방향이 바뀐 직후 이 시간 동안 점프 입력을 무시합니다. 레이저 중력 스위치가 빠르게 바뀔 때 점프 연타로 벽을 뚫는 현상을 막습니다.")]
	[SerializeField] private float gravityChangeJumpLockDuration = 0.15f;

	[Header("Layer Settings")]
	public LayerMask interactLayer;
	public LayerMask pushableLayers;
	public LayerMask standableLayers;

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

	// --- State Variables ---
	private Rigidbody2D _rb;
	private Collider2D _col;
	private PlayerDeath _playerDeath;

	private CinemachineImpulseSource _impulseSource;

	[SerializeField] private bool _isGrounded;
	[SerializeField] private bool _isPushing;
	private bool _isCollidingWithPushable;

	[HideInInspector] public float _moveX;
	public bool IsPullHeld { get; private set; }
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

	// ?대? 怨꾩궛??
	private float _particleCooldownTimer;
	private float _peakY; // 怨듭쨷?먯꽌 ?꾨떖??媛???믪?/??? Y 吏??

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
		if (audioSourceLoop != null) audioSourceLoop.volume = 1.0f;
	}

	private void Start()
	{
		if (_animator != null) _animator.SetBool(AnimHashAlive, true);
		if (GravityManager.Instance != null)
		{
			ApplyGravityAndFloatingState(GravityManager.Instance.CurrentDirection, GravityManager.Instance.IsFloatingEnabled);
		}
		_peakY = transform.position.y;
	}

	private void Update()
	{
		UpdateLoopSfxVolume();
		if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
		UpdateDirectionVisuals();
		bool hasMoveInput = !_isMovementLocked && Mathf.Abs(_moveX) > 0.01f;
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

		if (!_isGrounded)
		{
			// 怨듭쨷?????덈뒗 ?숈븞 以묐젰 諛⑺뼢???곕씪 媛???믪?(?먮뒗 ???) 吏?먯쓣 媛깆떊
			if (_gravityDirection == 1f)
			{
				_peakY = Mathf.Max(_peakY, transform.position.y);
			}
			else
			{
				_peakY = Mathf.Min(_peakY, transform.position.y);
			}
		}
		else
		{
			// 李⑹??섎뒗 ?쒓컙
			if (!previousGrounded)
			{
				float fallDistance = Mathf.Abs(transform.position.y - _peakY);

				if (fallDistance >= minFallDistanceForImpulse && _particleCooldownTimer <= 0f)
				{
					if (landDustParticle != null)
					{
						landDustParticle.transform.position = _col.bounds.center;
						float rotZ = (_gravityDirection == -1f) ? 180f : 0f;
						landDustParticle.transform.rotation = Quaternion.Euler(0, 0, rotZ);
						landDustParticle.Play();
					}

					if (_impulseSource != null)
					{
						_impulseSource.GenerateImpulse();
					}

					// ?렦 [異붽??? 媛뺥븳 異붾씫 ???ъ슫???ъ깮
					if (hardLandSound != null)
					{
						// SfxManager媛 議댁옱?섎㈃ ?곗꽑 ?ъ슜, ?놁쑝硫??뚮젅?댁뼱??AudioSource ?ъ슜
						if (SfxManager.Instance != null)
						{
							SfxManager.Instance.PlaySfx(hardLandSound);
						}
						else if (audioSourceSFX != null)
						{
							audioSourceSFX.PlayOneShot(hardLandSound);
						}
					}

					_particleCooldownTimer = 0.2f;
				}
			}
			// ?낆뿉 ?우븘 ?덈뒗 ?숈븞? ?꾩옱 ?꾩튂瑜??쇳겕 吏?먯쑝濡?珥덇린??
			_peakY = transform.position.y;
		}

		bool hasMoveInput = !_isMovementLocked && Mathf.Abs(_moveX) > 0.01f;
		_isPushing = ShouldShowPushingAnimation(hasMoveInput);

		HandleMovementPhysics(hasMoveInput);
		HandleJumpPhysics();
	}
	#endregion

	#region [3. Input Methods]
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

		// 1. 肄붽린 以묒떖?먯꽌 諛섍꼍 1.5f ?댁쓽 紐⑤뱺 '?곹샇?묒슜 臾쇱껜'瑜??ㅼ틪?⑸땲?? (1.5f???꾩슂??議곗젅 媛??
		Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 1.5f, interactLayer);

		if (hits.Length == 0) return; // 二쇰????꾨Т寃껊룄 ?놁쑝硫?痍⑥냼

		IInteractable closestInteractable = null;
		float minDistance = float.MaxValue;

		// 2. ?ㅼ틪??臾쇱껜?ㅼ쓣 ?섎굹???뺤씤?댁꽌 肄붽린??'媛??媛源뚯슫' ??????섎굹瑜?李얠뒿?덈떎!
		foreach (Collider2D hit in hits)
		{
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

		// 3. 李얠? 媛??媛源뚯슫 ?寃잛뿉寃뚮쭔 ?곹샇?묒슜(留먭구湲?or ?ㅼ쐞移??꾨Ⅴ湲????ㅽ뻾?⑸땲??
		if (closestInteractable != null)
		{
			closestInteractable.Interact(this);
		}
	}

	public void OnInputDropThrough()
	{
		if (_isMovementLocked) return;
		if (!_isGrounded) return;

		Vector2 rayStart = transform.TransformPoint(groundCheckOffset);
		RaycastHit2D hit = Physics2D.Raycast(rayStart, Vector2.down * _gravityDirection, groundCheckDistance, standableLayers);

		if (hit.collider != null)
		{
			SinglePlatformLogic platform = hit.collider.GetComponent<SinglePlatformLogic>();
			if (platform != null)
			{
				platform.DisableCollisionForDrop(GetComponent<Collider2D>());
			}
		}
	}
	#endregion

	#region [4. Physics Logic]
	private void HandleMovementPhysics(bool isMoving)
	{
		Vector2 v = _rb.linearVelocity;
		v.x = (_isMovementLocked ? 0f : _moveX * moveSpeed) + _conveyorSpeed;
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
		if (!isMoving || !_isGrounded || _col == null)
		{
			return;
		}

		float moveDirection = Mathf.Sign(_moveX);
		if (Mathf.Approximately(moveDirection, 0f))
		{
			return;
		}

		Bounds bounds = _col.bounds;
		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		Vector2 center = new Vector2(frontX + moveDirection * FrontPushableCheckOffset, bounds.center.y);
		Vector2 size = new Vector2(FrontPushableCheckWidth, bounds.size.y * FrontPushableCheckHeightScale);

		Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, pushableLayers);
		for (int i = 0; i < hits.Length; i++)
		{
			Collider2D hit = hits[i];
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
			if (pushable == null || !pushable.CanBePushed)
			{
				continue;
			}

			pushable.RequestPushFromPlayer(moveDirection, Mathf.Abs(_moveX * moveSpeed));
		}
	}

	private bool ShouldShowPushingAnimation(bool hasMoveInput)
	{
		if (!_isGrounded || !hasMoveInput)
		{
			return false;
		}

		return HasFrontPushableToPush();
	}

	private bool HasFrontPushableToPush()
	{
		if (_col == null)
		{
			return false;
		}

		float moveDirection = Mathf.Sign(_moveX);
		if (Mathf.Approximately(moveDirection, 0f))
		{
			return false;
		}

		Bounds bounds = _col.bounds;
		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		Vector2 center = new Vector2(frontX + moveDirection * FrontPushableCheckOffset, bounds.center.y);
		Vector2 size = new Vector2(FrontPushableCheckWidth, bounds.size.y * FrontPushableCheckHeightScale);

		Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, pushableLayers);
		for (int i = 0; i < hits.Length; i++)
		{
			Collider2D hit = hits[i];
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
			// 실제 이동 가능 여부와 애니메이션은 별개입니다. FloatingSwitch가 OFF라
			// 상자가 고정되어 있어도, 플레이어가 상자를 향해 힘을 주고 있으면
			// 걷기 대신 밀기 애니메이션을 보여줍니다.
			if (pushable == null)
			{
				continue;
			}

			return true;
		}

		return false;
	}

	private bool IsStandingOnPushable(Collider2D pushableCollider)
	{
		if (pushableCollider == null || _col == null)
		{
			return false;
		}

		Bounds playerBounds = _col.bounds;
		Bounds pushableBounds = pushableCollider.bounds;

		float playerGravitySide = _gravityDirection >= 0f ? playerBounds.min.y : playerBounds.max.y;
		float pushableStandingSurface = _gravityDirection >= 0f ? pushableBounds.max.y : pushableBounds.min.y;
		bool isNearStandingSurface = _gravityDirection >= 0f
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
			_rb.AddForce(Vector2.up * _gravityDirection * CurrentJumpForce, ForceMode2D.Impulse);

			bool isFloating = GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
			AudioClip jumpClip = isFloating ? floatingJumpSound : normalJumpSound;
			if (jumpClip != null)
			{
				if (SfxManager.Instance != null)
				{
					SfxManager.Instance.PlaySfx(jumpClip, jumpSfxVolume);
				}
				else if (audioSourceSFX != null)
				{
					audioSourceSFX.PlayOneShot(jumpClip);
				}
			}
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

		RaycastHit2D[] hits = Physics2D.BoxCastAll(rayStart, size, 0f, Vector2.down * _gravityDirection, groundCheckDistance, standableLayers);
		Vector2 groundNormal = Vector2.up * _gravityDirection;

		for (int i = 0; i < hits.Length; i++)
		{
			RaycastHit2D hit = hits[i];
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

		float moveDirection = Mathf.Sign(_moveX);
		if (Mathf.Approximately(moveDirection, 0f))
		{
			return;
		}

		Bounds bounds = _col.bounds;
		Vector2 horizontalDirection = Vector2.right * moveDirection;
		Vector2 stepUpDirection = Vector2.up * _gravityDirection;

		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		float gravitySideY = _gravityDirection > 0f ? bounds.min.y : bounds.max.y;
		float bottomInset = Mathf.Max(0.001f, stepCorrectionBottomInset);
		float maxStepHeight = Mathf.Max(0.001f, maxStepCorrectionHeight);
		float checkDistance = Mathf.Max(0.001f, stepCorrectionCheckDistance);

		Vector2 lowerCheckOrigin = new Vector2(frontX, gravitySideY + bottomInset * _gravityDirection);
		Vector2 upperCheckOrigin = new Vector2(frontX, gravitySideY + maxStepHeight * _gravityDirection);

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

		Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, standableLayers);
		for (int i = 0; i < hits.Length; i++)
		{
			Collider2D hit = hits[i];
			if (ShouldIgnoreStepCorrectionHit(hit))
			{
				continue;
			}

			return false;
		}

		return true;
	}

	private bool HasBlockingStepCorrectionCastHit(Vector2 direction, float distance)
	{
		RaycastHit2D[] hits = new RaycastHit2D[8];
		int hitCount = _col.Cast(direction, CreateStepCorrectionFilter(), hits, distance);
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hitCollider = hits[i].collider;
			if (ShouldIgnoreStepCorrectionHit(hitCollider))
			{
				continue;
			}

			if (!IsBlockingHeadroomHit(hits[i], direction))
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

	private RaycastHit2D FindFirstStepCorrectionHit(Vector2 origin, Vector2 direction, float distance)
	{
		RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, distance, standableLayers);
		for (int i = 0; i < hits.Length; i++)
		{
			if (ShouldIgnoreStepCorrectionHit(hits[i].collider))
			{
				continue;
			}

			return hits[i];
		}

		return default;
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
	public void ApplyGravityAndFloatingState(eGravityDirection direction, bool isFloating)
	{
		if (_rb == null) return;

		float nextGravityDirection = direction == eGravityDirection.Normal ? 1f : -1f;
		bool directionChanged = !Mathf.Approximately(_gravityDirection, nextGravityDirection);
		if (directionChanged)
		{
			_jumpInputReceived = false;
			_gravityChangeJumpLockTimer = Mathf.Max(_gravityChangeJumpLockTimer, gravityChangeJumpLockDuration);
		}

		if (direction == eGravityDirection.Normal)
		{
			_gravityDirection = 1f;
			_rb.gravityScale = GravityManager.Instance.normalGravityScale;

			if (_spriteRenderer != null)
			{
				Vector3 currentScale = _spriteRenderer.transform.localScale;
				_spriteRenderer.transform.localScale = new Vector3(Mathf.Abs(currentScale.x), Mathf.Abs(currentScale.y), Mathf.Abs(currentScale.z));
			}
		}
		else
		{
			_gravityDirection = -1f;
			_rb.gravityScale = -GravityManager.Instance.normalGravityScale;

			if (_spriteRenderer != null)
			{
				Vector3 currentScale = _spriteRenderer.transform.localScale;
				_spriteRenderer.transform.localScale = new Vector3(Mathf.Abs(currentScale.x), -Mathf.Abs(currentScale.y), Mathf.Abs(currentScale.z));
			}
		}
	}

	private void UpdateDirectionVisuals()
	{
		if (_isMovementLocked)
		{
			_moveX = 0f;
		}

		if (_moveX > 0.01f)
		{
			_facingDir = 1;
		}
		else if (_moveX < -0.01f)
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

		float speedX = Mathf.Abs(_moveX * moveSpeed);
		float speedY = _rb.linearVelocity.y * _gravityDirection;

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
		if ((layerMask & pushableLayers) != 0)
		{
			bool sideContact = false;
			foreach (var contact in other.contacts)
			{
				if (Mathf.Abs(contact.normal.x) > 0.5f && Mathf.Abs(contact.normal.y) < 0.5f)
				{
					sideContact = true;
					break;
				}
			}
			_isCollidingWithPushable = sideContact;
			if (sideContact &&
			    Mathf.Abs(_moveX) > 0.01f &&
			    !IsStandingOnPushable(other.collider) &&
			    IsMovingTowardPushable(other.collider, Mathf.Sign(_moveX)))
			{
				PushableStepCorrection pushable = other.gameObject.GetComponentInParent<PushableStepCorrection>();
				if (pushable != null)
				{
					pushable.RequestPushFromPlayer(Mathf.Sign(_moveX), Mathf.Abs(_moveX * moveSpeed));
				}
			}
		}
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
			_moveX = 0f;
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
		int layerMask = 1 << other.gameObject.layer;
		if ((layerMask & pushableLayers) != 0)
		{
			_isCollidingWithPushable = false;
		}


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
