using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PushableStepCorrection : MonoBehaviour
{
	[Header("작은 턱 / 코너 보정 - 기본")]
	[Tooltip("켜두면 상자가 타일맵과 플랫폼 사이의 아주 작은 높이 차이에 걸렸을 때 살짝 위/아래로 보정합니다.")]
	[SerializeField] private bool enableStepCorrection = true;

	[Header("작은 턱 / 코너 보정 - 검사 범위")]
	[Tooltip("상자가 자동으로 넘어갈 수 있는 최대 턱 높이입니다. 너무 높이면 낮은 벽을 타고 오르는 것처럼 보일 수 있습니다.")]
	[SerializeField] private float maxStepCorrectionHeight = 0.12f;

	[Tooltip("상자가 이동하는 방향 앞쪽으로 턱이 있는지 확인하는 거리입니다.")]
	[SerializeField] private float stepCorrectionCheckDistance = 0.12f;

	[Tooltip("상자 콜라이더의 바닥 쪽 모서리에서 살짝 안쪽으로 들어와 검사하는 값입니다. 접촉면의 미세한 떨림을 줄입니다.")]
	[SerializeField] private float stepCorrectionBottomInset = 0.03f;

	[Header("작은 턱 / 코너 보정 - 안정성")]
	[Tooltip("최대 보정 높이를 몇 단계로 나누어 안전한 위치를 찾을지 정합니다. 높을수록 세밀하지만 검사 횟수가 늘어납니다.")]
	[SerializeField] private int stepCorrectionSearchSteps = 4;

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

	[Header("쌓인 큐브 운반 보정")]
	[Tooltip("플레이어가 아래 큐브를 밀 때 그 위(역중력에서는 아래)에 안정적으로 쌓인 큐브도 같은 가로 속도로 함께 운반합니다. 큐브 마찰을 0으로 유지하기 위한 보정입니다.")]
	[SerializeField] private bool enableStackCarry = true;

	[Tooltip("쌓인 큐브의 접촉 여부를 찾기 위해 중력 반대 방향으로 검사할 거리입니다. 큐브 콜라이더 사이의 미세한 여유를 포함해야 합니다.")]
	[SerializeField, Min(0.01f)] private float stackCarryCheckDistance = 0.08f;

	[Tooltip("쌓인 큐브로 인정할 최소 가로 겹침 비율입니다. 0.7이면 두 큐브 폭의 70% 이상이 겹칠 때만 함께 이동합니다.")]
	[SerializeField, Range(0.1f, 1f)] private float stackCarryMinimumHorizontalOverlap = 0.7f;

	[Header("작은 턱 / 코너 보정 - 충돌 레이어")]
	[Tooltip("상자가 바닥/플랫폼/다른 상자로 판단할 레이어입니다. 일반적으로 Ground와 Pushable을 포함합니다.")]
	[SerializeField] private LayerMask standableLayers;

	[Tooltip("연쇄 밀기 대상으로 판단할 상자 레이어입니다. 비워두면 현재 오브젝트의 레이어를 사용합니다.")]
	[SerializeField] private LayerMask pushableLayers;

	private Rigidbody2D _rb;
	private Collider2D _col;
	private GravityObjectLogic _gravityObjectLogic;
	private readonly RaycastHit2D[] _castHits = new RaycastHit2D[8];
	private readonly RaycastHit2D[] _raycastHits = new RaycastHit2D[8];
	private readonly ContactPoint2D[] _contactPoints = new ContactPoint2D[8];
	private float _activePlayerPushDirection;
	private bool _receivedPushAssistThisFixedFrame;
	private bool _receivedPushAssistLastFixedFrame;
	private const float SidePushMinimumHorizontalNormal = 0.45f;
	private const float SidePushMaximumVerticalNormal = 0.75f;
	private const float SidePushMinimumVerticalOverlapRatio = 0.2f;

	private void Awake()
	{
		_rb = GetComponent<Rigidbody2D>();
		_col = GetComponent<Collider2D>();
		_gravityObjectLogic = GetComponent<GravityObjectLogic>();

		if (pushableLayers.value == 0)
		{
			pushableLayers = 1 << gameObject.layer;
		}
	}

	private void FixedUpdate()
	{
		bool hadPushAssistLastFixedFrame = _receivedPushAssistLastFixedFrame;
		_receivedPushAssistThisFixedFrame = false;
		TryApplyPushAssist();
		TryApplyStepCorrection();
		StopResidualPushVelocityIfNeeded(hadPushAssistLastFixedFrame);
		_receivedPushAssistLastFixedFrame = _receivedPushAssistThisFixedFrame;
	}

	public void RequestPushFromPlayer(float pushDirection, float desiredSpeed)
	{
		if (!enablePushAssist || _rb == null || _col == null || Mathf.Abs(pushDirection) < 0.01f)
		{
			return;
		}

		float speed = Mathf.Max(pushAssistSpeed, Mathf.Abs(desiredSpeed));
		_activePlayerPushDirection = Mathf.Sign(pushDirection);
		ApplyPushVelocityToChain(_activePlayerPushDirection, speed, Mathf.Max(1, maxPushAssistChainLength));
	}

	private void TryApplyStepCorrection()
	{
		if (!enableStepCorrection || _rb == null || _col == null)
		{
			return;
		}

		if (!TryGetCorrectionMoveDirection(out float moveDirection))
		{
			return;
		}

		Vector2 stepUpDirection = GetStepUpDirection();
		if (!IsGrounded(stepUpDirection))
		{
			return;
		}

		Bounds bounds = _col.bounds;
		Vector2 horizontalDirection = Vector2.right * moveDirection;

		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		float gravitySideY = stepUpDirection.y > 0f ? bounds.min.y : bounds.max.y;
		float bottomInset = Mathf.Max(0.001f, stepCorrectionBottomInset);
		float maxStepHeight = Mathf.Max(0.001f, maxStepCorrectionHeight);
		float checkDistance = Mathf.Max(0.001f, stepCorrectionCheckDistance);

		Vector2 lowerCheckOrigin = new Vector2(frontX, gravitySideY + bottomInset * stepUpDirection.y);
		Vector2 upperCheckOrigin = new Vector2(frontX, gravitySideY + maxStepHeight * stepUpDirection.y);

		RaycastHit2D lowerHit = FindFirstExternalRaycastHit(lowerCheckOrigin, horizontalDirection, checkDistance, standableLayers);
		if (lowerHit.collider == null)
		{
			return;
		}

		RaycastHit2D upperHit = FindFirstExternalRaycastHit(upperCheckOrigin, horizontalDirection, checkDistance, standableLayers);
		if (upperHit.collider != null)
		{
			return;
		}

		if (HasExternalColliderCastHit(stepUpDirection, maxStepHeight, standableLayers))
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

	private void TryApplyPushAssist()
	{
		_activePlayerPushDirection = 0f;

		if (!enablePushAssist || _rb == null || _col == null)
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

	private void ApplyPushVelocityToChain(float pushDirection, float speed, int remainingDepth)
	{
		if (remainingDepth <= 0 || _rb == null || _col == null)
		{
			return;
		}

		_receivedPushAssistThisFixedFrame = true;

		Vector2 velocity = _rb.linearVelocity;
		if (_gravityObjectLogic != null)
		{
			_gravityObjectLogic.RequestExternalPushAssist();
		}

		if (Mathf.Abs(velocity.x) < speed || Mathf.Sign(velocity.x) != Mathf.Sign(pushDirection))
		{
			velocity.x = pushDirection * speed;
			_rb.linearVelocity = velocity;
		}

		PushableStepCorrection next = FindNextPushable(pushDirection);
		if (next != null && next != this)
		{
			next.ReceivePushAssist(pushDirection, speed, remainingDepth - 1);
		}

		PushableStepCorrection stacked = FindStackedPushable();
		if (stacked != null && stacked != this)
		{
			stacked.ReceivePushAssist(pushDirection, speed, remainingDepth - 1);
		}
	}

	private void StopResidualPushVelocityIfNeeded(bool hadPushAssistLastFixedFrame)
	{
		if (_rb == null || _receivedPushAssistThisFixedFrame || !hadPushAssistLastFixedFrame)
		{
			return;
		}

		if (Mathf.Abs(_rb.linearVelocity.x) < 0.01f)
		{
			return;
		}

		// 플레이어 밀기 또는 쌓인 큐브 운반으로 받은 속도는, 입력이 끝난
		// 첫 물리 프레임에 반드시 멈춥니다. 위 큐브는 접촉 판정이 한 프레임
		// 늦어질 수 있어 바닥 판정에 의존하면 관성처럼 한 번 더 미끄러집니다.
		_rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
	}

	private void ReceivePushAssist(float pushDirection, float speed, int remainingDepth)
	{
		_activePlayerPushDirection = pushDirection;
		ApplyPushVelocityToChain(pushDirection, speed, remainingDepth);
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
			if (hit == null || IsOwnCollider(hit))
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
		if (!enableStackCarry || _col == null)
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
			if (hit == null || IsOwnCollider(hit))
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
			if (player == null || Mathf.Abs(player._moveX) < 0.01f)
			{
				continue;
			}

			if (!IsValidPlayerSidePushContact(_contactPoints[i], other))
			{
				continue;
			}

			float playerDirection = Mathf.Sign(player._moveX);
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
			if (hit == null || IsOwnCollider(hit))
			{
				continue;
			}

			return false;
		}

		return true;
	}

	private RaycastHit2D FindFirstExternalRaycastHit(Vector2 origin, Vector2 direction, float distance, LayerMask layerMask)
	{
		int hitCount = Physics2D.RaycastNonAlloc(origin, direction, _raycastHits, distance, layerMask);
		float nearestDistance = float.MaxValue;
		RaycastHit2D nearestHit = default;

		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _raycastHits[i];
			if (hit.collider == null || IsOwnCollider(hit.collider))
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
