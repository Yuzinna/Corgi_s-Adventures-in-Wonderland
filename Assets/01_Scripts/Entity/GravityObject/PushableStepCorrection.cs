using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PushableStepCorrection : MonoBehaviour
{
	[Header("낮은 턱 보정")]
	[Tooltip("켜두면 상자가 타일맵과 플랫폼 사이의 작은 높이 차이(턱)에 걸렸을 때 턱 위로 들어 올립니다. 플레이어와 같은 방식(StepUpSolver)입니다.")]
	[SerializeField] private bool enableStepCorrection = true;

	[Tooltip("상자가 저절로 올라설 수 있는 가장 높은 턱(상자 바닥 기준, 칸)입니다. 이보다 높은 것은 벽으로 보고 막힙니다. 위에 쌓인 상자도 함께 올라갑니다.")]
	[SerializeField] private float maxStepCorrectionHeight = 0.12f;

	[Tooltip("이 속도 이상으로 좌우 이동 중일 때만 턱 보정을 시도합니다. 정지 중인 상자가 혼자 들썩이는 것을 막습니다.")]
	[SerializeField] private float minimumHorizontalSpeed = 0.05f;

	[Tooltip("상자가 거의 멈춰 있어도 플레이어가 옆에서 밀고 있으면 턱 보정을 시도합니다.")]
	[SerializeField] private bool usePlayerPushDirection = true;

	[Header("연쇄 밀기 보조")]
	[Tooltip("켜두면 플레이어가 상자를 밀 때 붙어 있는 다른 상자도 같은 방향으로 살짝 밀어줍니다.")]
	[SerializeField] private bool enablePushAssist = true;

	[Tooltip("플레이어가 상자를 미는 중일 때 상자에 보장해 줄 최소 좌우 속도입니다.")]
	[SerializeField] private float pushAssistSpeed = 2.8f;

	[Tooltip("앞쪽에 붙어 있는 다른 상자를 찾는 거리입니다. 상자 사이가 딱 붙어 있으면 0.08~0.16 정도면 충분합니다.")]
	[SerializeField] private float pushAssistCheckDistance = 0.12f;

	[Tooltip("한 번에 몇 개의 상자까지 연쇄로 밀어줄지 정합니다.")]
	[SerializeField] private int maxPushAssistChainLength = 3;

	[Tooltip("밀기 방향 앞의 높은 턱이나 벽에 막혔는지 검사할 거리입니다. 막혀 있으면 쌓인 큐브에도 속도를 전달하지 않습니다.")]
	[SerializeField, Min(0.01f)] private float blockedTerrainCheckDistance = 0.05f;

	[Header("Shift 큐브 끌기")]
	[Tooltip("WallDetectTrigger 안의 플레이어가 Shift를 누르고 큐브 반대 방향으로 이동하면 큐브를 끕니다.")]
	[SerializeField] private bool enableWallPull = true;

	[Header("쌓인 큐브 운반 보정")]
	[Tooltip("플레이어가 아래 큐브를 밀 때 그 위(역중력에서는 아래)에 안정적으로 쌓인 큐브도 같은 가로 속도로 함께 운반합니다. 큐브 마찰을 0으로 유지하기 위한 보정입니다.")]
	[SerializeField] private bool enableStackCarry = true;

	[Tooltip("쌓인 큐브의 접촉 여부를 찾기 위해 중력 반대 방향으로 검사할 거리입니다. 큐브 콜라이더 사이의 미세한 여유를 포함해야 합니다.")]
	[SerializeField, Min(0.01f)] private float stackCarryCheckDistance = 0.08f;

	[Tooltip("쌓인 큐브로 인정할 최소 가로 겹침 비율입니다. 0.1이면 윗면에 조금이라도 안정적으로 걸친 큐브를 함께 이동시킵니다.")]
	[SerializeField, Range(0.1f, 1f)] private float stackCarryMinimumHorizontalOverlap = 0.1f;

	[Header("작은 턱 / 코너 보정 - 충돌 레이어")]
	[Tooltip("상자가 바닥/플랫폼/다른 상자로 판단할 레이어입니다. 일반적으로 Ground와 Pushable을 포함합니다.")]
	[SerializeField] private LayerMask standableLayers;

	[Tooltip("연쇄 밀기 대상으로 판단할 상자 레이어입니다. 비워두면 현재 오브젝트의 레이어를 사용합니다.")]
	[SerializeField] private LayerMask pushableLayers;

	private Rigidbody2D _rb;
	private Collider2D _col;
	private Collider2D _wallDetectTrigger;
	private GravityObjectLogic _gravityObjectLogic;
	private readonly RaycastHit2D[] _castHits = new RaycastHit2D[8];
	private readonly RaycastHit2D[] _raycastHits = new RaycastHit2D[8];
	private readonly ContactPoint2D[] _contactPoints = new ContactPoint2D[8];
	private float _activePlayerPushDirection;
	private bool _hasActivePushAssist;
	private float _lastPushAssistFixedTime = float.NegativeInfinity;
	private readonly List<Rigidbody2D> _liftedStackBodies = new List<Rigidbody2D>();
	private readonly List<Collider2D> _liftedStackColliders = new List<Collider2D>();
	private const float SidePushMinimumHorizontalNormal = 0.45f;
	// 턱을 오를 때 함께 들어 올리는 쌓인 상자의 최대 수. 더 높이 쌓여 있으면 맨 위 상자의 머리 위 검사가 그 위 상자에 막혀 오르지 않는다.
	private const int MaxLiftedStack = 8;
	private const float SidePushMaximumVerticalNormal = 0.75f;
	private const float SidePushMinimumVerticalOverlapRatio = 0.2f;
	public bool CanBePushed => _gravityObjectLogic == null || _gravityObjectLogic.IsPushable;

	private void Awake()
	{
		_rb = GetComponent<Rigidbody2D>();
		_col = GetComponent<Collider2D>();
		_wallDetectTrigger = FindWallDetectTrigger();
		_gravityObjectLogic = GetComponent<GravityObjectLogic>();

		if (pushableLayers.value == 0)
		{
			pushableLayers = 1 << gameObject.layer;
		}
	}

	private void FixedUpdate()
	{
		TryApplyWallPull();
		TryApplyPushAssist();
		TryApplyStepCorrection();
		StopResidualPushVelocityIfNeeded();
	}

	public void RequestPushFromPlayer(float pushDirection, float desiredSpeed)
	{
		if (!CanBePushed || !enablePushAssist || _rb == null || _col == null || Mathf.Abs(pushDirection) < 0.01f)
		{
			return;
		}

		float speed = Mathf.Max(pushAssistSpeed, Mathf.Abs(desiredSpeed));
		_activePlayerPushDirection = Mathf.Sign(pushDirection);
		ApplyPushVelocityToChain(_activePlayerPushDirection, speed, Mathf.Max(1, maxPushAssistChainLength));
	}

	/// <summary>
	/// 앞에 낮은 턱이 있으면 상자를 턱 위로 들어 올린다. 계산은 플레이어와 같은 StepUpSolver다.
	/// 위에 쌓인 상자도 함께 들어 올린다(따로 두면 아래 상자만 턱에 걸리거나, 아래 상자가 위 상자를 파고든다).
	/// 예전 방식(바닥 0.03 위에서 앞으로 레이를 쏘고 0.075씩 들어 올림)은 높이 0.03~0.04의 턱을 보지 못했고
	/// 0.15보다 높은 턱은 들렸다 떨어지기를 되풀이하며 넘지 못했다(progress.md 3-39장).
	/// </summary>
	private void TryApplyStepCorrection()
	{
		if (!enableStepCorrection || _rb == null || _col == null)
		{
			return;
		}

		// X가 고정된 상자(밀 수 없는 상태)는 앞으로 갈 수 없으므로 들어 올리지 않는다.
		if ((_rb.constraints & RigidbodyConstraints2D.FreezePositionX) != 0)
		{
			return;
		}

		if (!TryGetCorrectionMoveDirection(out float moveDirection))
		{
			return;
		}

		Vector2 up = GetStepUpDirection();
		if (!IsGrounded(up))
		{
			return;
		}

		// 밀기 보조가 이번 스텝의 속도를 이미 정했다. 턱에 막혀 멈춰 있어도 턱을 찾을 수 있게 최소 속도를 둔다.
		float velocityX = _rb.linearVelocity.x;
		float speed = Mathf.Sign(velocityX) == moveDirection ? Mathf.Abs(velocityX) : 0f;
		float travel = moveDirection * Mathf.Max(speed, minimumHorizontalSpeed) * Time.fixedDeltaTime;

		if (!StepUpSolver.TryMeasureStep(_col, maxStepCorrectionHeight, standableLayers, travel, up, out float lift))
		{
			return;
		}

		CollectLiftedStack();
		if (!StepUpSolver.CanShift(_col, up, lift, travel, _liftedStackBodies))
		{
			return;
		}

		for (int i = 0; i < _liftedStackColliders.Count; i++)
		{
			if (!StepUpSolver.CanShift(_liftedStackColliders[i], up, lift, travel, _liftedStackBodies))
			{
				return;
			}
		}

		StepUpSolver.Lift(_rb, up, lift);
		for (int i = 0; i < _liftedStackBodies.Count; i++)
		{
			StepUpSolver.Lift(_liftedStackBodies[i], up, lift);
		}
	}

	/// <summary>이 상자 위(중력 반대쪽)에 차례로 쌓여 있는 상자들을 모은다. 함께 들어 올리고, 서로를 막는 것으로 보지 않는다.</summary>
	private void CollectLiftedStack()
	{
		_liftedStackBodies.Clear();
		_liftedStackColliders.Clear();

		PushableStepCorrection current = this;
		for (int i = 0; i < MaxLiftedStack; i++)
		{
			PushableStepCorrection above = current.FindPushableRestingOnTop();
			if (above == null || above == this || above._rb == null || _liftedStackBodies.Contains(above._rb))
			{
				return;
			}

			_liftedStackBodies.Add(above._rb);
			_liftedStackColliders.Add(above._col);
			current = above;
		}
	}

	private void TryApplyPushAssist()
	{
		_activePlayerPushDirection = 0f;

		if (!CanBePushed || !enablePushAssist || _rb == null || _col == null)
		{
			return;
		}

		if (!TryGetPlayerPushDirection(out float pushDirection))
		{
			return;
		}

		_activePlayerPushDirection = pushDirection;
		ApplyPushVelocityToChain(pushDirection, Mathf.Max(0.01f, pushAssistSpeed), Mathf.Max(1, maxPushAssistChainLength));
	}

	private void TryApplyWallPull()
	{
		if (!enableWallPull || !CanBePushed || !enablePushAssist ||
			_rb == null || _col == null || _wallDetectTrigger == null)
		{
			return;
		}

		Bounds triggerBounds = _wallDetectTrigger.bounds;
		Collider2D[] hits = Physics2D.OverlapBoxAll(triggerBounds.center, triggerBounds.size, 0f);

		for (int i = 0; i < hits.Length; i++)
		{
			Collider2D hit = hits[i];
			if (hit == null || hit.isTrigger || IsOwnCollider(hit))
			{
				continue;
			}

			PlayerLogic player = hit.GetComponentInParent<PlayerLogic>();
			if (player == null || !player.IsPullHeld || Mathf.Abs(player.MoveX) < 0.01f)
			{
				continue;
			}

			float playerSide = hit.bounds.center.x - _col.bounds.center.x;
			if (Mathf.Abs(playerSide) < 0.01f)
			{
				continue;
			}

			float pullDirection = Mathf.Sign(playerSide);
			float playerMoveDirection = Mathf.Sign(player.MoveX);
			if (playerMoveDirection != pullDirection)
			{
				continue;
			}

			_activePlayerPushDirection = pullDirection;
			float pullSpeed = Mathf.Max(0.01f, Mathf.Abs(player.MoveX * player.moveSpeed));
			ApplyPushVelocityToChain(
				pullDirection,
				pullSpeed,
				Mathf.Max(1, maxPushAssistChainLength),
				true);
			return;
		}
	}

	private Collider2D FindWallDetectTrigger()
	{
		Collider2D[] childColliders = GetComponentsInChildren<Collider2D>(true);
		for (int i = 0; i < childColliders.Length; i++)
		{
			Collider2D childCollider = childColliders[i];
			if (childCollider != null && childCollider.isTrigger && childCollider.name == "WallDetectTrigger")
			{
				return childCollider;
			}
		}

		return null;
	}

	private void ApplyPushVelocityToChain(
		float pushDirection,
		float speed,
		int remainingDepth,
		bool matchHorizontalSpeed = false)
	{
		// 스위치 상태는 플레이어가 처음 미는 진입점에서만 검사합니다.
		// 여기까지 전달된 요청은 이미 허용된 상자의 연쇄/쌓임 운반이므로,
		// 윗상자도 같은 속도를 받아 떨어지지 않게 해야 합니다.
		if (remainingDepth <= 0 || _rb == null || _col == null)
		{
			return;
		}

		if (IsBlockedByUnpushableTerrain(pushDirection))
		{
			// 아랫상자가 높은 턱이나 벽에 막혀 실제로 이동할 수 없다면
			// 적층 운반도 시작하지 않아 윗상자만 미끄러지는 현상을 막습니다.
			return;
		}

		_hasActivePushAssist = true;
		_lastPushAssistFixedTime = Time.fixedTime;

		Vector2 velocity = _rb.linearVelocity;
		if (_gravityObjectLogic != null)
		{
			_gravityObjectLogic.RequestExternalPushAssist();
		}

		if (matchHorizontalSpeed ||
			Mathf.Abs(velocity.x) < speed ||
			Mathf.Sign(velocity.x) != Mathf.Sign(pushDirection))
		{
			velocity.x = pushDirection * speed;
			_rb.linearVelocity = velocity;
		}

		PushableStepCorrection next = FindNextPushable(pushDirection);
		if (next != null && next != this)
		{
			next.ReceivePushAssist(pushDirection, speed, remainingDepth - 1, matchHorizontalSpeed);
		}

		PushableStepCorrection stacked = FindStackedPushable();
		if (stacked != null && stacked != this)
		{
			stacked.ReceivePushAssist(pushDirection, speed, remainingDepth - 1, matchHorizontalSpeed);
		}
	}

	private bool IsBlockedByUnpushableTerrain(float pushDirection)
	{
		Bounds bounds = _col.bounds;
		Vector2 stepUpDirection = GetStepUpDirection();
		float gravitySideY = stepUpDirection.y > 0f ? bounds.min.y : bounds.max.y;
		float probeHeight = Mathf.Max(0.01f, maxStepCorrectionHeight) + 0.02f;
		float probeY = gravitySideY + stepUpDirection.y * probeHeight;
		probeY = Mathf.Clamp(probeY, bounds.min.y + 0.05f, bounds.max.y - 0.05f);

		float frontX = pushDirection > 0f ? bounds.max.x : bounds.min.x;
		Vector2 direction = Vector2.right * Mathf.Sign(pushDirection);
		Vector2 origin = new Vector2(frontX - direction.x * 0.01f, probeY);
		float distance = Mathf.Max(0.01f, blockedTerrainCheckDistance + 0.01f);
		RaycastHit2D hit = FindFirstExternalRaycastHit(origin, direction, distance, standableLayers);
		if (hit.collider == null)
		{
			return false;
		}

		// 다른 큐브는 지형 장애물이 아니라 기존 연쇄 밀기 대상으로 처리합니다.
		PushableStepCorrection pushable = hit.collider.GetComponentInParent<PushableStepCorrection>();
		if (pushable != null && pushable != this)
		{
			return false;
		}

		return Vector2.Dot(hit.normal, -direction) > 0.45f;
	}

	private void StopResidualPushVelocityIfNeeded()
	{
		if (_rb == null || !_hasActivePushAssist)
		{
			return;
		}

		// PlayerLogic과 각 상자의 FixedUpdate 실행 순서는 보장되지 않습니다.
		// bool을 프레임 시작에 초기화하면 상자 업데이트 뒤에 들어온 요청 기록이
		// 유실될 수 있으므로, 마지막 요청이 현재 물리 스텝의 것인지 시간으로 확인합니다.
		if (Time.fixedTime - _lastPushAssistFixedTime < Time.fixedDeltaTime * 0.5f)
		{
			return;
		}

		_hasActivePushAssist = false;
		if (Mathf.Abs(_rb.linearVelocity.x) >= 0.01f)
		{
			// 단차 아래로 떨어져 바닥 고정이 풀려도 마지막 밀기 속도가
			// 공중과 아래층까지 계속 남지 않도록 즉시 제거합니다.
			_rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
		}
	}

	private void ReceivePushAssist(
		float pushDirection,
		float speed,
		int remainingDepth,
		bool matchHorizontalSpeed = false)
	{
		_activePlayerPushDirection = pushDirection;
		ApplyPushVelocityToChain(pushDirection, speed, remainingDepth, matchHorizontalSpeed);
	}

	private PushableStepCorrection FindNextPushable(float pushDirection)
	{
		Bounds bounds = _col.bounds;
		float frontX = pushDirection > 0f ? bounds.max.x : bounds.min.x;
		float distance = Mathf.Max(0.001f, pushAssistCheckDistance);
		Vector2 center = new Vector2(frontX + pushDirection * distance * 0.5f, bounds.center.y);
		Vector2 size = new Vector2(distance, bounds.size.y * 0.82f);

		Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, pushableLayers);
		float nearestDistance = float.MaxValue;
		PushableStepCorrection nearest = null;

		for (int i = 0; i < hits.Length; i++)
		{
			Collider2D hit = hits[i];
			if (hit == null || hit.isTrigger || IsOwnCollider(hit))
			{
				continue;
			}

			PushableStepCorrection pushable = hit.GetComponentInParent<PushableStepCorrection>();
			if (pushable == null || pushable == this)
			{
				continue;
			}

			float distanceToHit = Mathf.Abs(hit.bounds.center.x - bounds.center.x);
			if (distanceToHit < nearestDistance)
			{
				nearestDistance = distanceToHit;
				nearest = pushable;
			}
		}

		return nearest;
	}

	private PushableStepCorrection FindStackedPushable()
	{
		return enableStackCarry ? FindPushableRestingOnTop() : null;
	}

	/// <summary>이 상자 바로 위(역중력에서는 아래)에 올라앉은 상자. 없으면 null.</summary>
	private PushableStepCorrection FindPushableRestingOnTop()
	{
		if (_col == null)
		{
			return null;
		}

		Bounds ownBounds = _col.bounds;
		Vector2 stackDirection = GetStepUpDirection();
		float checkDistance = Mathf.Max(0.01f, stackCarryCheckDistance);
		float stackSideY = stackDirection.y > 0f ? ownBounds.max.y : ownBounds.min.y;
		Vector2 center = new Vector2(
			ownBounds.center.x,
			stackSideY + stackDirection.y * checkDistance * 0.5f);
		Vector2 size = new Vector2(ownBounds.size.x * 0.98f, checkDistance);

		Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, pushableLayers);
		PushableStepCorrection nearest = null;
		float nearestVerticalDistance = float.MaxValue;
		const float verticalContactTolerance = 0.03f;

		for (int i = 0; i < hits.Length; i++)
		{
			Collider2D hit = hits[i];
			if (hit == null || hit.isTrigger || IsOwnCollider(hit))
			{
				continue;
			}

			PushableStepCorrection stacked = hit.GetComponentInParent<PushableStepCorrection>();
			if (stacked == null || stacked == this || stacked._col == null)
			{
				continue;
			}

			Bounds stackedBounds = stacked._col.bounds;
			float horizontalOverlap = Mathf.Min(ownBounds.max.x, stackedBounds.max.x) -
				Mathf.Max(ownBounds.min.x, stackedBounds.min.x);
			float requiredOverlap = Mathf.Min(ownBounds.size.x, stackedBounds.size.x) *
				Mathf.Clamp01(stackCarryMinimumHorizontalOverlap);
			if (horizontalOverlap < requiredOverlap)
			{
				continue;
			}

			float verticalDistance = stackDirection.y > 0f
				? stackedBounds.min.y - ownBounds.max.y
				: ownBounds.min.y - stackedBounds.max.y;
			if (verticalDistance < -verticalContactTolerance || verticalDistance > checkDistance + verticalContactTolerance)
			{
				continue;
			}

			if (verticalDistance < nearestVerticalDistance)
			{
				nearestVerticalDistance = verticalDistance;
				nearest = stacked;
			}
		}

		return nearest;
	}

	private Vector2 GetStepUpDirection()
	{
		return _rb.gravityScale >= 0f ? Vector2.up : Vector2.down;
	}

	private bool TryGetCorrectionMoveDirection(out float moveDirection)
	{
		moveDirection = 0f;

		if (Mathf.Abs(_activePlayerPushDirection) > 0.01f)
		{
			moveDirection = Mathf.Sign(_activePlayerPushDirection);
			return true;
		}

		float horizontalSpeed = _rb.linearVelocity.x;
		if (Mathf.Abs(horizontalSpeed) >= Mathf.Max(0.001f, minimumHorizontalSpeed))
		{
			moveDirection = Mathf.Sign(horizontalSpeed);
			return true;
		}

		if (!usePlayerPushDirection || _col == null)
		{
			return false;
		}

		return TryGetPlayerPushDirection(out moveDirection);
	}

	private bool TryGetPlayerPushDirection(out float moveDirection)
	{
		moveDirection = 0f;

		int contactCount = _col.GetContacts(_contactPoints);
		for (int i = 0; i < contactCount; i++)
		{
			Collider2D other = GetOtherColliderFromContact(_contactPoints[i]);
			if (other == null || !other.CompareTag("Player"))
			{
				continue;
			}

			PlayerLogic player = other.GetComponent<PlayerLogic>();
			if (player == null || Mathf.Abs(player.MoveX) < 0.01f)
			{
				continue;
			}

			if (!IsValidPlayerSidePushContact(_contactPoints[i], other))
			{
				continue;
			}

			float playerDirection = Mathf.Sign(player.MoveX);
			float playerRelativeX = other.bounds.center.x - _col.bounds.center.x;
			bool playerIsPushingTowardBox =
				(playerRelativeX < 0f && playerDirection > 0f) ||
				(playerRelativeX > 0f && playerDirection < 0f);

			if (!playerIsPushingTowardBox)
			{
				continue;
			}

			moveDirection = playerDirection;
			return true;
		}

		return false;
	}

	private bool IsValidPlayerSidePushContact(ContactPoint2D contact, Collider2D playerCollider)
	{
		if (playerCollider == null || _col == null)
		{
			return false;
		}

		Vector2 normal = contact.normal;
		if (Mathf.Abs(normal.x) < SidePushMinimumHorizontalNormal || Mathf.Abs(normal.y) > SidePushMaximumVerticalNormal)
		{
			return false;
		}

		Bounds playerBounds = playerCollider.bounds;
		Bounds boxBounds = _col.bounds;
		float verticalOverlap = Mathf.Min(playerBounds.max.y, boxBounds.max.y) - Mathf.Max(playerBounds.min.y, boxBounds.min.y);
		float requiredOverlap = Mathf.Min(playerBounds.size.y, boxBounds.size.y) * SidePushMinimumVerticalOverlapRatio;

		return verticalOverlap > requiredOverlap;
	}

	private Collider2D GetOtherColliderFromContact(ContactPoint2D contact)
	{
		if (contact.collider != null && contact.collider != _col)
		{
			return contact.collider;
		}

		if (contact.otherCollider != null && contact.otherCollider != _col)
		{
			return contact.otherCollider;
		}

		return null;
	}

	private bool IsGrounded(Vector2 stepUpDirection)
	{
		Vector2 gravityDirection = -stepUpDirection;
		return HasExternalColliderCastHit(gravityDirection, 0.05f, standableLayers);
	}

	private ContactFilter2D CreateStepCorrectionFilter(LayerMask layerMask)
	{
		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(layerMask);
		filter.useLayerMask = true;
		filter.useTriggers = false;
		return filter;
	}

	private RaycastHit2D FindFirstExternalRaycastHit(Vector2 origin, Vector2 direction, float distance, LayerMask layerMask)
	{
		int hitCount = Physics2D.RaycastNonAlloc(origin, direction, _raycastHits, distance, layerMask);
		float nearestDistance = float.MaxValue;
		RaycastHit2D nearestHit = default;

		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _raycastHits[i];
			if (hit.collider == null || hit.collider.isTrigger || IsOwnCollider(hit.collider))
			{
				continue;
			}

			if (hit.distance < nearestDistance)
			{
				nearestDistance = hit.distance;
				nearestHit = hit;
			}
		}

		return nearestHit;
	}

	private bool HasExternalColliderCastHit(Vector2 direction, float distance, LayerMask layerMask)
	{
		int hitCount = _col.Cast(direction, CreateStepCorrectionFilter(layerMask), _castHits, distance);
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hit = _castHits[i].collider;
			if (hit == null || IsOwnCollider(hit))
			{
				continue;
			}

			return true;
		}

		return false;
	}

	private bool IsOwnCollider(Collider2D other)
	{
		if (other == null)
		{
			return false;
		}

		return other == _col || other.transform == transform || other.transform.IsChildOf(transform);
	}
}
