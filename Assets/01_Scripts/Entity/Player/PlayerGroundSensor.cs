using UnityEngine;

/// <summary>바닥 판정에 쓰는 설정 값. PlayerLogic의 인스펙터 필드를 호출할 때마다 모아 넘긴다(값 복사 없이 플레이 중 수정이 반영된다).</summary>
public readonly struct GroundProbeSettings
{
	public readonly Vector3 Offset;
	public readonly float Distance;
	public readonly float MinimumNormal;
	public readonly LayerMask StandableLayers;

	public GroundProbeSettings(Vector3 offset, float distance, float minimumNormal, LayerMask standableLayers)
	{
		Offset = offset;
		Distance = distance;
		MinimumNormal = minimumNormal;
		StandableLayers = standableLayers;
	}
}

/// <summary>작은 턱 보정에 쓰는 설정 값.</summary>
public readonly struct StepCorrectionSettings
{
	public readonly bool Enabled;
	public readonly float MaxHeight;
	public readonly float CheckDistance;
	public readonly float BottomInset;
	public readonly int SearchSteps;
	public readonly LayerMask StandableLayers;

	public StepCorrectionSettings(bool enabled, float maxHeight, float checkDistance, float bottomInset, int searchSteps, LayerMask standableLayers)
	{
		Enabled = enabled;
		MaxHeight = maxHeight;
		CheckDistance = checkDistance;
		BottomInset = bottomInset;
		SearchSteps = searchSteps;
		StandableLayers = standableLayers;
	}
}

/// <summary>
/// 플레이어의 "발밑" 감지: 바닥에 서 있는지 판정하고, 아주 작은 턱에 걸리면 살짝 들어 올려 준다.
/// PlayerLogic에서 물리 쿼리 두 가지 책임(바닥 판정, 턱 보정)을 떼어 냈다.
/// 상자 위에 서 있는 경우는 턱으로 보지 않아야 해서 상자 판정(PlayerPushSensor)에 의존한다.
/// 상태는 재사용 버퍼뿐이다. 중력 방향과 이동 방향은 PlayerLogic가 호출할 때 넘겨 준다.
/// </summary>
public sealed class PlayerGroundSensor
{
	private const int BufferSize = 32;
	private const float HeadroomNormalThreshold = 0.45f;

	private readonly Transform _transform;
	private readonly Collider2D _collider;
	private readonly Rigidbody2D _body;
	private readonly PlayerPushSensor _pushSensor;
	private readonly Collider2D[] _overlapBuffer = new Collider2D[BufferSize];
	private readonly RaycastHit2D[] _castBuffer = new RaycastHit2D[BufferSize];

	public PlayerGroundSensor(Transform playerTransform, Collider2D playerCollider, Rigidbody2D playerBody, PlayerPushSensor pushSensor)
	{
		_transform = playerTransform;
		_collider = playerCollider;
		_body = playerBody;
		_pushSensor = pushSensor;
	}

	/// <summary>발밑에 중력 반대 방향을 향한 면(서 있을 수 있는 바닥)이 있는지.</summary>
	public bool IsGrounded(in GroundProbeSettings settings, float gravityDirection)
	{
		Vector2 rayStart = _transform.TransformPoint(settings.Offset);

		float boxWidth = _collider.bounds.size.x * 0.8f;
		Vector2 size = new Vector2(boxWidth, 0.1f);

		int hitCount = Physics2D.BoxCast(rayStart, size, 0f, Vector2.down * gravityDirection, PlayerPhysics.CreateFilter(settings.StandableLayers), _castBuffer, settings.Distance);
		Vector2 groundNormal = Vector2.up * gravityDirection;

		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _castBuffer[i];
			if (hit.collider == null || hit.collider == _collider || hit.collider.isTrigger || hit.collider.transform.IsChildOf(_transform))
			{
				continue;
			}

			if (Vector2.Dot(hit.normal, groundNormal) >= settings.MinimumNormal)
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// 이동 방향 앞에 아주 낮은 턱이 있고 머리 위와 앞이 비어 있으면 몸을 턱 높이만큼 들어 올린다.
	/// 호출하는 쪽(PlayerLogic)이 "움직이는 중이고 바닥에 서 있을 때만" 부른다.
	/// </summary>
	public void TryCorrectStep(in StepCorrectionSettings settings, float moveDirection, float gravityDirection)
	{
		if (!settings.Enabled || _collider == null || _body == null)
		{
			return;
		}

		if (Mathf.Approximately(moveDirection, 0f))
		{
			return;
		}

		Bounds bounds = _collider.bounds;
		Vector2 horizontalDirection = Vector2.right * moveDirection;
		Vector2 stepUpDirection = Vector2.up * gravityDirection;

		float frontX = moveDirection > 0f ? bounds.max.x : bounds.min.x;
		float gravitySideY = gravityDirection > 0f ? bounds.min.y : bounds.max.y;
		float bottomInset = Mathf.Max(0.001f, settings.BottomInset);
		float maxStepHeight = Mathf.Max(0.001f, settings.MaxHeight);
		float checkDistance = Mathf.Max(0.001f, settings.CheckDistance);

		Vector2 lowerCheckOrigin = new Vector2(frontX, gravitySideY + bottomInset * gravityDirection);
		Vector2 upperCheckOrigin = new Vector2(frontX, gravitySideY + maxStepHeight * gravityDirection);

		RaycastHit2D lowerHit = FindFirstHit(settings, gravityDirection, lowerCheckOrigin, horizontalDirection, checkDistance);
		if (lowerHit.collider == null)
		{
			return;
		}

		RaycastHit2D upperHit = FindFirstHit(settings, gravityDirection, upperCheckOrigin, horizontalDirection, checkDistance);
		if (upperHit.collider != null)
		{
			return;
		}

		if (HasBlockingHeadroomCast(settings, gravityDirection, stepUpDirection, maxStepHeight))
		{
			return;
		}

		int searchSteps = Mathf.Max(1, settings.SearchSteps);
		for (int i = 1; i <= searchSteps; i++)
		{
			float correctionHeight = maxStepHeight * i / searchSteps;
			Vector2 correction = stepUpDirection * correctionHeight;

			if (CanFitAfterCorrection(settings, gravityDirection, correction))
			{
				_body.position += correction;
				return;
			}
		}
	}

	private static ContactFilter2D CreateCastFilter(in StepCorrectionSettings settings)
	{
		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(settings.StandableLayers);
		filter.useLayerMask = true;
		filter.useTriggers = false;
		return filter;
	}

	private bool CanFitAfterCorrection(in StepCorrectionSettings settings, float gravityDirection, Vector2 correction)
	{
		Bounds bounds = _collider.bounds;
		Vector2 center = (Vector2)bounds.center + correction;
		Vector2 size = new Vector2(
			Mathf.Max(0.01f, bounds.size.x * 0.92f),
			Mathf.Max(0.01f, bounds.size.y * 0.92f)
		);

		int hitCount = Physics2D.OverlapBox(center, size, 0f, PlayerPhysics.CreateFilter(settings.StandableLayers), _overlapBuffer);
		for (int i = 0; i < hitCount; i++)
		{
			if (ShouldIgnoreHit(_overlapBuffer[i], gravityDirection))
			{
				continue;
			}

			return false;
		}

		return true;
	}

	private bool HasBlockingHeadroomCast(in StepCorrectionSettings settings, float gravityDirection, Vector2 direction, float distance)
	{
		int hitCount = _collider.Cast(direction, CreateCastFilter(settings), _castBuffer, distance);
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hitCollider = _castBuffer[i].collider;
			if (ShouldIgnoreHit(hitCollider, gravityDirection))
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

	private static bool IsBlockingHeadroomHit(RaycastHit2D hit, Vector2 stepUpDirection)
	{
		if (hit.collider == null)
		{
			return false;
		}

		Vector2 expectedCeilingNormal = -stepUpDirection.normalized;
		return Vector2.Dot(hit.normal, expectedCeilingNormal) > HeadroomNormalThreshold;
	}

	/// <summary>레이를 쏴서 무시 대상이 아닌 가장 가까운 충돌을 돌려준다. 없으면 collider가 null인 기본값.</summary>
	private RaycastHit2D FindFirstHit(in StepCorrectionSettings settings, float gravityDirection, Vector2 origin, Vector2 direction, float distance)
	{
		int hitCount = Physics2D.Raycast(origin, direction, PlayerPhysics.CreateFilter(settings.StandableLayers), _castBuffer, distance);
		RaycastHit2D closest = default;
		float closestDistance = float.MaxValue;
		for (int i = 0; i < hitCount; i++)
		{
			if (ShouldIgnoreHit(_castBuffer[i].collider, gravityDirection))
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

	private bool ShouldIgnoreHit(Collider2D hit, float gravityDirection)
	{
		if (hit == null || hit == _collider || hit.isTrigger || hit.transform.IsChildOf(_transform))
		{
			return true;
		}

		return IsCurrentStandingPushableSupport(hit, gravityDirection);
	}

	/// <summary>지금 서 있는 상자의 일부(또는 그 상자의 본체)면 턱으로 보지 않는다.</summary>
	private bool IsCurrentStandingPushableSupport(Collider2D hit, float gravityDirection)
	{
		PushableStepCorrection pushable = hit.GetComponentInParent<PushableStepCorrection>();
		if (pushable == null)
		{
			return false;
		}

		Collider2D pushableRootCollider = pushable.GetComponent<Collider2D>();
		if (pushableRootCollider != null && _pushSensor.IsStandingOnPushable(pushableRootCollider, gravityDirection))
		{
			return true;
		}

		return _pushSensor.IsStandingOnPushable(hit, gravityDirection);
	}
}
