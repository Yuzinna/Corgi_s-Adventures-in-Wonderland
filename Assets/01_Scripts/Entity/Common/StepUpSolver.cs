using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 낮은 턱 보정의 공통 계산. 각진 콜라이더가 바닥의 작은 높이차(타일맵 지형과 따로 놓인 스프라이트 바닥의 윗면 차이 등)에
/// 걸리면 그 턱 위로 한 번에 들어 올린다. 플레이어(PlayerGroundSensor)와 밀리는 상자(PushableStepCorrection)가 같이 쓴다.
///
/// 1) 몸 앞쪽에서 이번 물리 스텝에 지나갈 띠를 최대 높이 위에서 아래로 얇은 상자로 훑어 가장 높은 디딤면(턱 윗면)을 찾는다.
///    지금 딛고 선 면보다 접촉 여유(contact offset) 넘게 높은 면만 턱으로 본다(평지, 같은 높이의 이음새, 내리막은 물리가 그대로 지나간다).
///    발밑에 딛고 선 것이 없으면(떠 있으면) 보정하지 않는다.
/// 2) 띠가 처음부터 무언가에 겹쳐 있거나 턱이 최대 높이보다 높으면 벽으로 보고 그대로 둔다.
/// 3) "턱 높이 + 두 콜라이더의 접촉 여유 + 이번 스텝에 중력으로 떨어질 거리"만큼 한 번에 들어 올린다.
///    여러 프레임에 나눠 올리면 도중에 공중 판정이 되어 보정이 끊긴다.
/// 4) 머리 위에 그만큼 자리가 있고, 들어 올린 자리에서 이번 스텝만큼 앞으로 갈 수 있을 때만 적용한다.
///    앞을 막은 것이 같은 방향으로 이번 이동 속도만큼 움직이고 있으면(앞에서 끌고 가는 플레이어 등) 비켜 줄 것으로 본다.
///
/// 한쪽 방향 발판(PlatformEffector2D)은 옆면이 막지 않으므로 턱으로도, 막는 것으로도 보지 않는다.
/// 함께 들어 올릴 몸(상자 위에 쌓인 상자)은 carried로 넘기면 막는 것으로 보지 않는다. 그 몸들의 자리는 호출하는 쪽이 CanShift로 따로 본다.
/// 높이는 모두 중력 방향 기준이다(up이 아래면 천장이 바닥이다).
/// </summary>
public static class StepUpSolver
{
	private const int BufferSize = 32;

	// 몸 상자로 박스캐스트를 할 때 사방으로 이만큼 줄인다. 맞닿아 있는 바닥이나 벽을 출발점에서 겹친 것으로 잡지 않게 한다.
	private const float CastShrink = 0.005f;

	// 턱을 찾을 때 위에서 아래로 훑어 내리는 얇은 상자의 두께.
	private const float ProbeThickness = 0.02f;

	// 턱은 지금 딛고 선 면보다 "접촉 여유 x 이 비율" 넘게 높은 면만 본다. 서 있는 콜라이더는 바닥에서 실측 0.015 떠 있으므로
	// 발바닥보다 0.005 낮은 면까지 턱으로 본다는 뜻이다. 평지와 같은 높이의 이음새를 턱으로 잘못 보지 않을 만큼 넉넉하고,
	// 실제로 걸리기 시작하는 높이(실측 0.015 턱 = 발바닥과 같은 높이)보다는 낮다.
	private const float MinLipAboveSupportByContactOffset = 1f;

	// 앞을 막은 몸이 이번 스텝에 우리가 갈 속도의 이 비율 이상으로 같은 방향으로 움직이고 있으면 막는 것으로 보지 않는다.
	private const float MovingAwaySpeedRatio = 0.9f;

	private static readonly RaycastHit2D[] CastBuffer = new RaycastHit2D[BufferSize];

	/// <summary>
	/// 이번 스텝에 가로로 travel(부호 있는 거리)만큼 갈 때 앞의 낮은 턱에 올라서려면 얼마나 들어 올려야 하는지 찾고,
	/// 이 몸이 그만큼 올라가 앞으로 갈 자리가 있으면 true. 함께 올릴 몸이 없으면 carried는 null.
	/// </summary>
	public static bool TryFindLift(Collider2D collider, float maxHeight, LayerMask standableLayers, float travel, Vector2 up, IList<Rigidbody2D> carried, out float lift)
	{
		return TryMeasureStep(collider, maxHeight, standableLayers, travel, up, out lift)
			&& CanShift(collider, up, lift, travel, carried);
	}

	/// <summary>
	/// 앞의 낮은 턱만 찾는다(1~3단계). 올라설 턱이 있으면 들어 올릴 양을 돌려준다. 자리 검사(4단계)는 CanShift가 한다.
	/// </summary>
	public static bool TryMeasureStep(Collider2D collider, float maxHeight, LayerMask standableLayers, float travel, Vector2 up, out float lift)
	{
		lift = 0f;
		Rigidbody2D body = collider != null ? collider.attachedRigidbody : null;
		if (body == null || maxHeight <= 0f)
		{
			return false;
		}

		float distance = Mathf.Abs(travel);
		if (distance < 0.0001f)
		{
			return false;
		}

		Vector2 forward = new Vector2(Mathf.Sign(travel), 0f);
		Bounds bounds = collider.bounds;
		Vector2 center = bounds.center;
		Vector2 extents = bounds.extents;

		float contactOffset = Physics2D.defaultContactOffset;
		float clearance = 2f * contactOffset + FallDuringOneStep(body);
		float frontX = center.x + forward.x * extents.x;
		float feetY = center.y - up.y * extents.y;

		// 지금 딛고 선 면이 발바닥에서 얼마나 아래에 있는지. 보통은 접촉 여유만큼(실측 0.015) 떠 있지만, 들어 올린 뒤 떨어져
		// 내려앉은 직후에는 접촉 여유 안쪽으로 파고들어 거의 붙어 있다(실측 0.0015). 턱 높이를 발바닥에서 재면 그때 딛고 선
		// 바닥 자체를 턱으로 보고 다시 들어 올려, 두 프레임마다 통통 튀며 나아간다. 그래서 딛고 선 면을 기준으로 잰다.
		float supportReach = 2f * contactOffset + ProbeThickness;
		Vector2 supportCenter = new Vector2(center.x, feetY + up.y * ProbeThickness * 0.5f);
		Vector2 supportSize = new Vector2(Mathf.Max(0.01f, bounds.size.x - 2f * CastShrink), ProbeThickness);
		float supportGap = CastDistance(collider, body, null, supportCenter, supportSize, -up, supportReach, standableLayers, 0f, false);
		if (float.IsPositiveInfinity(supportGap))
		{
			// 발밑에 딛고 선 것이 없다(떠 있는 중). 내려앉은 뒤에 본다.
			return false;
		}

		// 발바닥 기준으로 이보다 낮은 면은 턱으로 보지 않는다(평지, 같은 높이의 이음새, 내리막은 물리가 그대로 지나간다).
		float minRise = MinLipAboveSupportByContactOffset * contactOffset - supportGap;

		// 띠의 폭은 이번 이동량에 접촉 여유를 더해, 턱에 붙어 서 있을 때(사이가 접촉 여유만큼 떠 있음)도 닿게 한다.
		float probeWidth = distance + 2f * contactOffset;
		float probeTop = maxHeight + clearance;
		Vector2 probeCenter = new Vector2(frontX + forward.x * probeWidth * 0.5f, feetY + up.y * (probeTop - ProbeThickness * 0.5f));
		Vector2 probeSize = new Vector2(probeWidth, ProbeThickness);
		float probeTravel = probeTop - ProbeThickness - minRise;

		// 띠가 처음부터 무언가에 겹쳐 있으면(거리 0) 최대 높이보다 높은 것(벽)이 띠를 채우고 있다는 뜻이다.
		float hitDistance = CastDistance(collider, body, null, probeCenter, probeSize, -up, probeTravel, standableLayers, 0f, true);
		if (float.IsPositiveInfinity(hitDistance) || hitDistance <= 0f)
		{
			return false;
		}

		// 턱 윗면이 지금 발바닥보다 얼마나 높은지.
		float rise = probeTop - ProbeThickness - hitDistance;
		if (rise <= minRise || rise > maxHeight)
		{
			return false;
		}

		lift = rise + clearance;
		return true;
	}

	/// <summary>
	/// collider의 몸을 up 방향으로 lift만큼 올릴 자리가 있고, 올린 자리에서 이번 스텝만큼(travel) 앞으로 갈 수 있는지.
	/// 낮은 통로에서도 필요한 만큼만 본다. carried에 든 몸(함께 올릴 몸)은 막는 것으로 보지 않는다.
	/// </summary>
	public static bool CanShift(Collider2D collider, Vector2 up, float lift, float travel, IList<Rigidbody2D> carried)
	{
		Rigidbody2D body = collider != null ? collider.attachedRigidbody : null;
		if (body == null)
		{
			return false;
		}

		Bounds bounds = collider.bounds;
		Vector2 center = bounds.center;
		Vector2 castSize = new Vector2(
			Mathf.Max(0.01f, bounds.size.x - 2f * CastShrink),
			Mathf.Max(0.01f, bounds.size.y - 2f * CastShrink));
		int blockingLayers = Physics2D.GetLayerCollisionMask(collider.gameObject.layer);

		float headroomCheck = lift + CastShrink;
		if (CastDistance(collider, body, carried, center, castSize, up, headroomCheck, blockingLayers, 0f, true) < headroomCheck)
		{
			return false;
		}

		float distance = Mathf.Abs(travel);
		if (distance < 0.0001f)
		{
			return true;
		}

		// 턱 바로 뒤의 벽이나 낮은 천장. 같은 방향으로 비켜 가고 있는 몸은 막는 것으로 보지 않는다.
		Vector2 forward = new Vector2(Mathf.Sign(travel), 0f);
		float forwardCheck = distance + CastShrink;
		float movingAwaySpeed = distance / Mathf.Max(0.0001f, Time.fixedDeltaTime) * MovingAwaySpeedRatio;
		return CastDistance(collider, body, carried, center + up * lift, castSize, forward, forwardCheck, blockingLayers, movingAwaySpeed, true) >= forwardCheck;
	}

	/// <summary>
	/// 몸을 들어 올린다. 떨어지던 중이었다면 이번 스텝에 더 많이 떨어져 턱 모서리에 다시 걸릴 수 있으므로 중력 방향 속도를 없앤다.
	/// </summary>
	public static void Lift(Rigidbody2D body, Vector2 up, float lift)
	{
		body.position += up * lift;

		Vector2 velocity = body.linearVelocity;
		float along = Vector2.Dot(velocity, up);
		if (along < 0f)
		{
			body.linearVelocity = velocity - up * along;
		}
	}

	/// <summary>정지 상태에서 물리 한 스텝 동안 중력으로 떨어지는 거리(반암시적 오일러: v = g·dt, x = v·dt).</summary>
	private static float FallDuringOneStep(Rigidbody2D body)
	{
		float gravity = Mathf.Abs(Physics2D.gravity.y * body.gravityScale);
		float dt = Time.fixedDeltaTime;
		return gravity * dt * dt;
	}

	/// <summary>
	/// 상자를 direction으로 distance만큼 밀었을 때 처음 닿는 거리. 닿는 것이 없으면 양의 무한대.
	/// movingAwaySpeed가 0보다 크면 direction 쪽으로 그 속도 이상 움직이는 몸은 건너뛴다.
	/// ignoreOneWay가 false면 한쪽 방향 발판도 본다(딛고 선 면을 찾을 때. 그 위에 서 있을 수 있다).
	/// </summary>
	private static float CastDistance(Collider2D self, Rigidbody2D selfBody, IList<Rigidbody2D> carried, Vector2 center, Vector2 size, Vector2 direction, float distance, int layerMask, float movingAwaySpeed, bool ignoreOneWay)
	{
		ContactFilter2D filter = ContactFilter2D.noFilter;
		filter.SetLayerMask(layerMask);

		int hitCount = Physics2D.BoxCast(center, size, 0f, direction, filter, CastBuffer, distance);
		float nearest = float.PositiveInfinity;
		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = CastBuffer[i];
			if (ShouldIgnore(hit.collider, self, selfBody, carried, ignoreOneWay))
			{
				continue;
			}

			if (movingAwaySpeed > 0f && IsMovingAway(hit.collider, direction, movingAwaySpeed))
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

	/// <summary>
	/// 턱 보정에서 보지 않는 충돌체: 자기 몸(자식 콜라이더 포함), 트리거, 물리적으로 부딪히지 않는 것,
	/// 함께 들어 올릴 몸, 한쪽 방향 발판.
	/// </summary>
	private static bool ShouldIgnore(Collider2D other, Collider2D self, Rigidbody2D selfBody, IList<Rigidbody2D> carried, bool ignoreOneWay)
	{
		if (other == null || other == self || other.isTrigger)
		{
			return true;
		}

		Rigidbody2D otherBody = other.attachedRigidbody;
		if (otherBody != null && (otherBody == selfBody || (carried != null && carried.Contains(otherBody))))
		{
			return true;
		}

		if (other.transform.IsChildOf(selfBody.transform))
		{
			return true;
		}

		if ((Physics2D.GetLayerCollisionMask(self.gameObject.layer) & (1 << other.gameObject.layer)) == 0)
		{
			return true;
		}

		if (Physics2D.GetIgnoreCollision(self, other))
		{
			return true;
		}

		return ignoreOneWay && IsOneWayPlatform(other);
	}

	private static bool IsMovingAway(Collider2D other, Vector2 direction, float speed)
	{
		Rigidbody2D otherBody = other.attachedRigidbody;
		return otherBody != null
			&& otherBody.bodyType != RigidbodyType2D.Static
			&& Vector2.Dot(otherBody.linearVelocity, direction) >= speed;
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
