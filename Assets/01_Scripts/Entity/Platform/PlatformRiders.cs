using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 움직이는 발판(PoweredMover, Elevator)이 위에 올라선 코기와 상자를 찾고 함께 옮기는 공통 처리.
/// 코기는 매 물리 프레임 X속도를 직접 정하므로 발판이 움직여도 저절로 실려 가지 않는다. 그래서 발판이 움직인 만큼 위에 올라선 것을 옮긴다.
/// 발판 윗면 바로 위의 얇은 띠(윗면 0.01 아래 ~ 0.13 위, 폭의 96%)에 닿아 있는 동적 물체를 탄 것으로 본다(윗면 기준이라 중력 반전으로 아래면에 붙은 것은 싣지 않는다).
/// </summary>
public static class PlatformRiders
{
	private const float BandHeight = 0.14f;
	private const float BandCenterAboveTop = 0.06f;
	private const float BandWidthRatio = 0.96f;

	/// <summary>
	/// platform 위에 올라선 동적 Rigidbody2D를 riders에 모은다(한 물체에 콜라이더가 여럿이어도 한 번만). riderColliders를 주면 띠에 닿은 콜라이더도 모은다.
	/// </summary>
	public static void Find(Collider2D platform, LayerMask mask, Collider2D[] buffer, List<Rigidbody2D> riders, List<Collider2D> riderColliders = null)
	{
		riders.Clear();
		riderColliders?.Clear();
		if (platform == null || buffer == null)
		{
			return;
		}

		Bounds bounds = platform.bounds;
		Vector2 center = new Vector2(bounds.center.x, bounds.max.y + BandCenterAboveTop);
		Vector2 size = new Vector2(bounds.size.x * BandWidthRatio, BandHeight);
		ContactFilter2D filter = new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = false };
		int count = Physics2D.OverlapBox(center, size, 0f, filter, buffer);

		Rigidbody2D self = platform.attachedRigidbody;
		for (int i = 0; i < count; i++)
		{
			Collider2D other = buffer[i];
			if (other == null || other == platform)
			{
				continue;
			}

			Rigidbody2D rider = other.attachedRigidbody;
			if (rider == null || rider == self || rider.bodyType != RigidbodyType2D.Dynamic)
			{
				continue;
			}

			riderColliders?.Add(other);
			if (!riders.Contains(rider))
			{
				riders.Add(rider);
			}
		}
	}

	/// <summary>
	/// 탄 것을 발판과 함께 옮긴다. 발판을 MovePosition으로 옮기기 직전에 부른다.
	/// 가로와 아래 방향만 위치로 옮긴다. 위로 올라가는 성분은 물리 엔진이 이미 싣는다(올라오는 발판이 위에 선 것을 밀어 발판 속도를 준다).
	/// 위로도 위치를 옮기면 두 번 올라가서 탄 것이 0.2초마다 0.1칸쯤 통통 튄다(엘리베이터에서 확인함).
	/// </summary>
	public static void Carry(List<Rigidbody2D> riders, Vector2 delta)
	{
		Vector2 carried = new Vector2(delta.x, Mathf.Min(0f, delta.y));
		if (carried == Vector2.zero)
		{
			return;
		}

		for (int i = 0; i < riders.Count; i++)
		{
			if (riders[i] != null)
			{
				riders[i].position += carried;
			}
		}
	}
}
