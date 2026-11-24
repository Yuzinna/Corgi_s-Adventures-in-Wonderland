using UnityEngine;

/// <summary>
/// 플레이어가 상자(밀 수 있는 물체)를 밀 때 필요한 감지와 요청. PlayerLogic에서 "밀기"의 책임만 떼어 냈다.
/// - 이동 방향 바로 앞의 밀 수 있는 물체 찾기(밀기 요청과 밀기 애니메이션 판정이 같은 검사를 쓴다)
/// - 상자 위에 서 있는 중인지, 상자 쪽으로 움직이는 중인지 판정(바닥 센서의 턱 보정도 이 판정을 쓴다)
/// - 옆면에 부딪혔을 때의 밀기 요청
/// 상태는 재사용 버퍼뿐이다. 레이어 마스크와 이동 속도 같은 설정은 PlayerLogic가 호출할 때 넘겨 준다
/// (인스펙터에서 플레이 중에 바꾼 값이 그대로 반영되도록 복사해 두지 않는다).
/// </summary>
public sealed class PlayerPushSensor
{
	private const int BufferSize = 32;
	private const float StandingSurfaceTolerance = 0.08f;
	private const float StandingHorizontalOverlap = 0.05f;
	private const float FrontCheckOffset = 0.06f;
	private const float FrontCheckWidth = 0.12f;
	private const float FrontCheckHeightScale = 0.72f;

	private readonly Transform _transform;
	private readonly Collider2D _collider;
	private readonly Collider2D[] _overlapBuffer = new Collider2D[BufferSize];
	private readonly PushableStepCorrection[] _frontPushables = new PushableStepCorrection[8];

	public PlayerPushSensor(Transform playerTransform, Collider2D playerCollider)
	{
		_transform = playerTransform;
		_collider = playerCollider;
	}

	/// <summary>
	/// 이동 방향 앞에 밀 수 있는 물체가 있는지(밀기 애니메이션용). 실제로 밀 수 있는 상태인지와는 별개다.
	/// </summary>
	public bool HasPushableAhead(float moveDirection, float gravityDirection, LayerMask pushableLayers)
	{
		return CollectFront(moveDirection, gravityDirection, pushableLayers) > 0;
	}

	/// <summary>이동 방향 바로 앞의 상자들에게 밀어 달라고 요청한다. 밀 수 없는 상태의 상자는 건너뛴다.</summary>
	public void RequestPushToFront(float moveX, float moveSpeed, float gravityDirection, LayerMask pushableLayers)
	{
		float moveDirection = Mathf.Sign(moveX);
		int count = CollectFront(moveDirection, gravityDirection, pushableLayers);
		for (int i = 0; i < count; i++)
		{
			PushableStepCorrection pushable = _frontPushables[i];
			if (!pushable.CanBePushed)
			{
				continue;
			}

			pushable.RequestPushFromPlayer(moveDirection, Mathf.Abs(moveX * moveSpeed));
		}
	}

	/// <summary>충돌이 계속되는 동안(OnCollisionStay2D) 옆면으로 상자를 밀고 있으면 밀기를 요청한다.</summary>
	public void HandleCollisionStay(Collision2D other, float moveX, float moveSpeed, float gravityDirection, LayerMask pushableLayers)
	{
		int layerMask = 1 << other.gameObject.layer;
		if ((layerMask & pushableLayers) == 0)
		{
			return;
		}

		if (Mathf.Abs(moveX) <= 0.01f || !HasSideContact(other))
		{
			return;
		}

		float moveDirection = Mathf.Sign(moveX);
		if (IsStandingOnPushable(other.collider, gravityDirection) || !IsMovingTowardPushable(other.collider, moveDirection))
		{
			return;
		}

		PushableStepCorrection pushable = other.gameObject.GetComponentInParent<PushableStepCorrection>();
		if (pushable != null)
		{
			pushable.RequestPushFromPlayer(moveDirection, Mathf.Abs(moveX * moveSpeed));
		}
	}

	/// <summary>이 상자 위에(중력 방향 기준) 서 있는지. 발이 윗면 근처이고 가로로 충분히 겹칠 때만 true.</summary>
	public bool IsStandingOnPushable(Collider2D pushableCollider, float gravityDirection)
	{
		if (pushableCollider == null || _collider == null)
		{
			return false;
		}

		Bounds playerBounds = _collider.bounds;
		Bounds pushableBounds = pushableCollider.bounds;

		float playerGravitySide = gravityDirection >= 0f ? playerBounds.min.y : playerBounds.max.y;
		float pushableStandingSurface = gravityDirection >= 0f ? pushableBounds.max.y : pushableBounds.min.y;
		bool isNearStandingSurface = gravityDirection >= 0f
			? playerGravitySide >= pushableStandingSurface - StandingSurfaceTolerance
			: playerGravitySide <= pushableStandingSurface + StandingSurfaceTolerance;

		if (!isNearStandingSurface)
		{
			return false;
		}

		float horizontalOverlap = Mathf.Min(playerBounds.max.x, pushableBounds.max.x) - Mathf.Max(playerBounds.min.x, pushableBounds.min.x);
		return horizontalOverlap > StandingHorizontalOverlap;
	}

	/// <summary>
	/// 이동 방향 바로 앞에 있는 밀 수 있는 물체를 _frontPushables에 모으고 개수를 돌려준다.
	/// 밀기 요청과 밀기 애니메이션 판정이 같은 검사를 쓰도록 한 곳에 모았다.
	/// </summary>
	private int CollectFront(float moveDirection, float gravityDirection, LayerMask pushableLayers)
	{
		if (_collider == null || Mathf.Approximately(moveDirection, 0f))
		{
			return 0;
		}

		Bounds bounds = _collider.bounds;
		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		Vector2 center = new Vector2(frontX + moveDirection * FrontCheckOffset, bounds.center.y);
		Vector2 size = new Vector2(FrontCheckWidth, bounds.size.y * FrontCheckHeightScale);

		int hitCount = Physics2D.OverlapBox(center, size, 0f, PlayerPhysics.CreateFilter(pushableLayers), _overlapBuffer);
		int found = 0;
		for (int i = 0; i < hitCount && found < _frontPushables.Length; i++)
		{
			Collider2D hit = _overlapBuffer[i];
			if (hit == null || hit.isTrigger || hit == _collider || hit.transform.IsChildOf(_transform))
			{
				continue;
			}

			if (IsStandingOnPushable(hit, gravityDirection))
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
		if (pushableCollider == null || _collider == null || Mathf.Abs(moveDirection) < 0.01f)
		{
			return false;
		}

		float playerCenterX = _collider.bounds.center.x;
		float pushableCenterX = pushableCollider.bounds.center.x;
		const float centerTolerance = 0.01f;

		return moveDirection > 0f
			? playerCenterX < pushableCenterX - centerTolerance
			: playerCenterX > pushableCenterX + centerTolerance;
	}
}
