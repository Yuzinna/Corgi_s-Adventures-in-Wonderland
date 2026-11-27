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

/// <summary>낮은 턱 보정에 쓰는 설정 값.</summary>
public readonly struct StepCorrectionSettings
{
	public readonly bool Enabled;

	/// <summary>저절로 올라설 수 있는 가장 높은 턱(지금 발바닥 기준, 칸).</summary>
	public readonly float MaxHeight;

	/// <summary>올라설 수 있는 면(턱 윗면)의 레이어. 바닥 판정과 같은 값을 쓴다.</summary>
	public readonly LayerMask StandableLayers;

	public StepCorrectionSettings(bool enabled, float maxHeight, LayerMask standableLayers)
	{
		Enabled = enabled;
		MaxHeight = maxHeight;
		StandableLayers = standableLayers;
	}
}

/// <summary>
/// 플레이어의 "발밑" 감지: 바닥에 서 있는지 판정하고, 낮은 턱에 걸리면 턱 위로 들어 올려 준다.
/// 타일맵 지형과 따로 놓인 스프라이트 바닥(플랫폼, 균열 바닥, 상자 등)은 윗면 높이가 조금만 달라도 그 사이에 턱이 생겨
/// 각진 몸 콜라이더가 걸린다. TryStepUp이 그 턱을 재서 넘겨 준다.
/// 상태는 재사용 버퍼뿐이다. 중력 방향과 이동량은 PlayerLogic가 호출할 때 넘겨 준다.
/// </summary>
public sealed class PlayerGroundSensor
{
	private const int BufferSize = 32;

	// 몸 상자로 박스캐스트를 할 때 사방으로 이만큼 줄인다. 맞닿아 있는 바닥이나 벽을 출발점에서 겹친 것으로 잡지 않게 한다.
	private const float CastShrink = 0.005f;

	// 턱을 찾을 때 위에서 아래로 훑어 내리는 얇은 상자의 두께.
	private const float ProbeThickness = 0.02f;

	// 서 있는 콜라이더는 바닥에서 두 접촉 여유의 합보다 조금 덜(실측 0.015) 떠 있다. 턱 윗면이 발바닥보다
	// "접촉 여유 x 이 비율" 이상 낮으면 턱으로 보지 않는다. 평지를 턱으로 잘못 보지 않을 만큼 넉넉하고,
	// 실제로 걸리기 시작하는 높이(실측 0.015 턱 = 발바닥과 같은 높이)보다는 낮다.
	private const float MinRiseByContactOffset = -0.5f;

	private readonly Transform _transform;
	private readonly Collider2D _collider;
	private readonly Rigidbody2D _body;
	private readonly RaycastHit2D[] _castBuffer = new RaycastHit2D[BufferSize];

	public PlayerGroundSensor(Transform playerTransform, Collider2D playerCollider, Rigidbody2D playerBody)
	{
		_transform = playerTransform;
		_collider = playerCollider;
		_body = playerBody;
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
	/// 이번 물리 스텝에 가로로 travel(부호 있는 거리)만큼 움직일 때 앞에 낮은 턱이 있으면 몸을 턱 위로 들어 올린다. 들어 올렸으면 true.
	/// 호출하는 쪽(PlayerLogic)이 바닥에 서 있을 때만 부른다. 중력이 뒤집혀 있으면(gravityDirection -1) 천장 쪽이 "아래"다.
	///
	/// 1) 몸 앞쪽에서 이번 스텝에 지나갈 띠를 최대 턱 높이 위에서 아래로 훑어 가장 높은 디딤면(턱 윗면)을 찾는다.
	///    발바닥보다 접촉 여유(contact offset)의 절반 이상 낮은 면은 찾지 않는다(평지, 같은 높이의 이음새, 내리막은 물리가 그대로 지나간다).
	/// 2) 턱이 최대 높이보다 높으면 벽으로 보고 그대로 둔다.
	/// 3) "턱 높이 + 두 콜라이더의 접촉 여유 + 이번 스텝에 중력으로 떨어질 거리"만큼 한 번에 들어 올린다.
	///    여러 프레임에 나눠 올리면 도중에 공중 판정이 되어 보정이 끊긴다.
	/// 4) 머리 위에 그만큼 자리가 있고, 들어 올린 자리에서 이번 스텝만큼 앞으로 갈 수 있을 때만 적용한다.
	///
	/// 한쪽 방향 발판(PlatformEffector2D)은 옆면이 막지 않으므로 턱으로도, 막는 것으로도 보지 않는다.
	/// 예전 방식(발바닥 0.03 위에서 앞으로 레이를 쏘고 0.1씩 들어 올림)은 높이 0.015~0.045의 턱을 보지 못했고
	/// 0.25보다 높은 턱은 오르는 도중에 끊겼다(progress.md 3-38장).
	/// </summary>
	public bool TryStepUp(in StepCorrectionSettings settings, float travel, float gravityDirection)
	{
		if (!settings.Enabled || _collider == null || _body == null || settings.MaxHeight <= 0f)
		{
			return false;
		}

		float distance = Mathf.Abs(travel);
		if (distance < 0.0001f)
		{
			return false;
		}

		Vector2 forward = new Vector2(Mathf.Sign(travel), 0f);
		Vector2 up = new Vector2(0f, gravityDirection < 0f ? -1f : 1f);

		Bounds bounds = _collider.bounds;
		Vector2 center = bounds.center;
		Vector2 extents = bounds.extents;
		Vector2 castSize = new Vector2(
			Mathf.Max(0.01f, bounds.size.x - 2f * CastShrink),
			Mathf.Max(0.01f, bounds.size.y - 2f * CastShrink));

		float contactOffset = Physics2D.defaultContactOffset;
		float minRise = MinRiseByContactOffset * contactOffset;
		float clearance = 2f * contactOffset + FallDuringOneStep();
		int blockingLayers = Physics2D.GetLayerCollisionMask(_collider.gameObject.layer);

		// 1) 앞쪽 띠에서 턱 윗면 찾기. 띠의 폭은 이번 이동량에 접촉 여유를 더해, 턱에 붙어 서 있을 때(사이가 접촉 여유만큼 떠 있음)도 닿게 한다.
		float probeWidth = distance + 2f * contactOffset;
		float probeTop = settings.MaxHeight + clearance;
		float frontX = center.x + forward.x * extents.x;
		float feetY = center.y - up.y * extents.y;
		Vector2 probeCenter = new Vector2(frontX + forward.x * probeWidth * 0.5f, feetY + up.y * (probeTop - ProbeThickness * 0.5f));
		Vector2 probeSize = new Vector2(probeWidth, ProbeThickness);
		float probeTravel = probeTop - ProbeThickness - minRise;

		// 띠가 처음부터 무언가에 겹쳐 있으면(거리 0) 최대 높이보다 높은 것(벽)이 띠를 채우고 있다는 뜻이다.
		float hitDistance = CastDistance(probeCenter, probeSize, -up, probeTravel, settings.StandableLayers);
		if (float.IsPositiveInfinity(hitDistance) || hitDistance <= 0f)
		{
			return false;
		}

		// 턱 윗면이 지금 발바닥보다 얼마나 높은지.
		float rise = probeTop - ProbeThickness - hitDistance;
		if (rise <= minRise || rise > settings.MaxHeight)
		{
			return false;
		}

		float lift = rise + clearance;

		// 2) 머리 위: 들어 올릴 자리가 있는지(낮은 통로에서도 필요한 만큼만 본다).
		float headroomCheck = lift + CastShrink;
		if (CastDistance(center, castSize, up, headroomCheck, blockingLayers) < headroomCheck)
		{
			return false;
		}

		// 3) 들어 올린 자리에서 이번 스텝만큼 앞으로 갈 수 있는지(턱 바로 뒤의 벽, 낮은 천장).
		float forwardCheck = distance + CastShrink;
		if (CastDistance(center + up * lift, castSize, forward, forwardCheck, blockingLayers) < forwardCheck)
		{
			return false;
		}

		_body.position += up * lift;

		// 떨어지던 중이었다면 이번 스텝에 더 많이 떨어져 턱 모서리에 다시 걸릴 수 있으므로 중력 방향 속도를 없앤다.
		Vector2 velocity = _body.linearVelocity;
		float along = Vector2.Dot(velocity, up);
		if (along < 0f)
		{
			_body.linearVelocity = velocity - up * along;
		}

		return true;
	}

	/// <summary>정지 상태에서 물리 한 스텝 동안 중력으로 떨어지는 거리(반암시적 오일러: v = g·dt, x = v·dt).</summary>
	private float FallDuringOneStep()
	{
		float gravity = Mathf.Abs(Physics2D.gravity.y * _body.gravityScale);
		float dt = Time.fixedDeltaTime;
		return gravity * dt * dt;
	}

	/// <summary>상자를 direction으로 distance만큼 밀었을 때 처음 닿는 거리. 닿는 것이 없으면 양의 무한대.</summary>
	private float CastDistance(Vector2 center, Vector2 size, Vector2 direction, float distance, int layerMask)
	{
		int hitCount = Physics2D.BoxCast(center, size, 0f, direction, PlayerPhysics.CreateFilter(layerMask), _castBuffer, distance);
		float nearest = float.PositiveInfinity;
		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _castBuffer[i];
			if (ShouldIgnoreForStep(hit.collider))
			{
				continue;
			}

			if (hit.distance < nearest)
			{
				nearest = hit.distance;
			}
		}

		return nearest;
	}

	/// <summary>턱 보정에서 보지 않는 충돌체: 자기 자신과 자식, 트리거, 물리적으로 부딪히지 않는 것, 한쪽 방향 발판.</summary>
	private bool ShouldIgnoreForStep(Collider2D other)
	{
		if (other == null || other == _collider || other.isTrigger || other.transform.IsChildOf(_transform))
		{
			return true;
		}

		if ((Physics2D.GetLayerCollisionMask(_collider.gameObject.layer) & (1 << other.gameObject.layer)) == 0)
		{
			return true;
		}

		if (Physics2D.GetIgnoreCollision(_collider, other))
		{
			return true;
		}

		return IsOneWayPlatform(other);
	}

	private static bool IsOneWayPlatform(Collider2D other)
	{
		if (!other.usedByEffector)
		{
			return false;
		}

		PlatformEffector2D effector = other.GetComponent<PlatformEffector2D>();
		return effector != null && effector.useOneWay;
	}
}
