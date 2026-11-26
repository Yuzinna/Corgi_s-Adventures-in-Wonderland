using NUnit.Framework;

public class BloomExpansionTests
{
	[Test]
	public void Ease_HitsEndpoints()
	{
		Assert.AreEqual(0f, BloomExpansion.Ease(0f, 2.5f), 0.0001f);
		Assert.AreEqual(1f, BloomExpansion.Ease(1f, 2.5f), 0.0001f);
	}

	[Test]
	public void Ease_PowerOne_IsLinear()
	{
		for (int i = 0; i <= 10; i++)
		{
			float t = i / 10f;
			Assert.AreEqual(t, BloomExpansion.Ease(t, 1f), 0.0001f);
		}
	}

	[Test]
	public void Ease_IsAheadOfLinear_AndSlowsDownTowardsTheEnd()
	{
		// 감속 곡선: 중간에는 직선보다 앞서 있고, 처음 절반이 나중 절반보다 훨씬 많이 퍼진다.
		float half = BloomExpansion.Ease(0.5f, 2.5f);

		Assert.Greater(half, 0.5f);
		Assert.Greater(half - BloomExpansion.Ease(0f, 2.5f), BloomExpansion.Ease(1f, 2.5f) - half);
	}

	[Test]
	public void Ease_NeverFallsBehindLinear()
	{
		// 어느 시점에서도 직선보다 늦지 않아야 반경 기준으로 깨어나는 사물이 예전보다 늦게 깨어나지 않는다.
		for (int i = 0; i <= 100; i++)
		{
			float t = i / 100f;
			Assert.GreaterOrEqual(BloomExpansion.Ease(t, 2.5f), t - 0.0001f);
		}
	}

	[Test]
	public void Ease_IsMonotonic()
	{
		float previous = -1f;
		for (int i = 0; i <= 100; i++)
		{
			float value = BloomExpansion.Ease(i / 100f, 3f);
			Assert.GreaterOrEqual(value, previous);
			previous = value;
		}
	}

	[Test]
	public void Ease_ClampsOutOfRangeProgress()
	{
		Assert.AreEqual(0f, BloomExpansion.Ease(-1f, 2.5f), 0.0001f);
		Assert.AreEqual(1f, BloomExpansion.Ease(5f, 2.5f), 0.0001f);
	}

	[Test]
	public void Ease_PowerBelowOne_IsTreatedAsLinear()
	{
		// 1 미만은 가속 곡선이라 파동이 처음에 느려지므로 직선으로 본다.
		Assert.AreEqual(0.5f, BloomExpansion.Ease(0.5f, 0.2f), 0.0001f);
		Assert.AreEqual(0.5f, BloomExpansion.Ease(0.5f, -3f), 0.0001f);
	}

	[Test]
	public void Progress_IsInverseOfEase()
	{
		foreach (float power in new[] { 1f, 2f, 2.5f, 4f })
		{
			for (int i = 0; i <= 20; i++)
			{
				float t = i / 20f;
				float radius = BloomExpansion.Ease(t, power);
				Assert.AreEqual(t, BloomExpansion.Progress(radius, power), 0.001f, "power " + power + ", t " + t);
			}
		}
	}

	[Test]
	public void Advance_ReachesFullRadius_ExactlyWithinExpandSeconds()
	{
		float radius = 0f;
		int frames = 0;
		while (radius < 1f && frames < 1000)
		{
			radius = BloomExpansion.Advance(radius, 0.01f, 0.4f, 2.5f);
			frames++;
		}

		Assert.AreEqual(1f, radius);
		Assert.That(frames, Is.InRange(40, 41), "0.4초 / 0.01초 = 40프레임에 끝나야 한다");
	}

	[Test]
	public void Advance_ContinuesFromCurrentRadius_WithoutJumping()
	{
		// 줄어드는 도중(반경 40%)에 다시 켜져도 그 반경에서 이어서 퍼지고, 줄거나 튀지 않는다.
		float start = 0.4f;
		float next = BloomExpansion.Advance(start, 0.016f, 0.4f, 2.5f);

		Assert.Greater(next, start);
		Assert.Less(next - start, 0.2f);
	}

	[Test]
	public void Advance_DoesNotMoveWhenNoTimePasses()
	{
		Assert.AreEqual(0.3f, BloomExpansion.Advance(0.3f, 0f, 0.4f, 2.5f), 0.0001f);
		Assert.AreEqual(0.3f, BloomExpansion.Advance(0.3f, -1f, 0.4f, 2.5f), 0.0001f);
	}

	[Test]
	public void Advance_FromFullRadius_StaysFull()
	{
		Assert.AreEqual(1f, BloomExpansion.Advance(1f, 0.016f, 0.4f, 2.5f));
	}

	[Test]
	public void Advance_StartsFasterThanLinear()
	{
		// 첫 프레임에 직선(0.016 / 0.4 = 4%)보다 훨씬 많이 퍼진다.
		float firstFrame = BloomExpansion.Advance(0f, 0.016f, 0.4f, 2.5f);

		Assert.Greater(firstFrame, 0.016f / 0.4f * 2f);
	}

	// ---- 줄어드는 곡선 ----

	[Test]
	public void Collapse_HitsEndpoints()
	{
		Assert.AreEqual(1f, BloomExpansion.Collapse(0f, 2f), 0.0001f);
		Assert.AreEqual(0f, BloomExpansion.Collapse(1f, 2f), 0.0001f);
	}

	[Test]
	public void Collapse_IsTheTimeReversalOfEase()
	{
		// 퍼질 때를 거꾸로 재생한 것과 같다: 숨 쉬듯 대칭이 된다.
		foreach (float power in new[] { 1f, 2f, 2.5f })
		{
			for (int i = 0; i <= 20; i++)
			{
				float t = i / 20f;
				Assert.AreEqual(BloomExpansion.Ease(1f - t, power), BloomExpansion.Collapse(t, power), 0.0001f);
			}
		}
	}

	[Test]
	public void Collapse_PowerOne_IsLinear()
	{
		for (int i = 0; i <= 10; i++)
		{
			float t = i / 10f;
			Assert.AreEqual(1f - t, BloomExpansion.Collapse(t, 1f), 0.0001f);
		}
	}

	[Test]
	public void Collapse_NeverFallsBelowLinear()
	{
		// 어느 시점에서도 직선보다 같거나 크게 남아 있어야 반경 기준으로 꺼지는 사물이 예전보다 일찍 꺼지지 않는다.
		for (int i = 0; i <= 100; i++)
		{
			float t = i / 100f;
			Assert.GreaterOrEqual(BloomExpansion.Collapse(t, 2f), 1f - t - 0.0001f);
		}
	}

	[Test]
	public void Collapse_StartsSlow_AndRushesInAtTheEnd()
	{
		// 처음 절반 동안 줄어든 양이 나중 절반 동안 줄어든 양보다 훨씬 적다.
		float half = BloomExpansion.Collapse(0.5f, 2f);

		Assert.Greater(half, 0.5f);
		Assert.Less(1f - half, half - BloomExpansion.Collapse(1f, 2f));
	}

	[Test]
	public void CollapseProgress_IsInverseOfCollapse()
	{
		foreach (float power in new[] { 1f, 2f, 3.5f })
		{
			for (int i = 0; i <= 20; i++)
			{
				float t = i / 20f;
				float radius = BloomExpansion.Collapse(t, power);
				Assert.AreEqual(t, BloomExpansion.CollapseProgress(radius, power), 0.001f, "power " + power + ", t " + t);
			}
		}
	}

	[Test]
	public void AdvanceCollapse_ReachesZero_ExactlyWithinCollapseSeconds()
	{
		float radius = 1f;
		int frames = 0;
		while (radius > 0f && frames < 1000)
		{
			radius = BloomExpansion.AdvanceCollapse(radius, 0.01f, 0.25f, 2f);
			frames++;
		}

		Assert.AreEqual(0f, radius);
		Assert.That(frames, Is.InRange(25, 26), "0.25초 / 0.01초 = 25프레임에 끝나야 한다");
	}

	[Test]
	public void AdvanceCollapse_PowerOne_MatchesTheOldLinearShrink()
	{
		// power 1이면 예전의 일정한 속도(한 프레임에 dt / collapseSeconds)와 같다.
		float radius = 0.8f;
		float next = BloomExpansion.AdvanceCollapse(radius, 0.01f, 0.25f, 1f);

		Assert.AreEqual(radius - 0.01f / 0.25f, next, 0.0001f);
	}

	[Test]
	public void AdvanceCollapse_NeverGrows_AndStaysAtZero()
	{
		float radius = 0.7f;
		for (int i = 0; i < 100; i++)
		{
			float next = BloomExpansion.AdvanceCollapse(radius, 0.016f, 0.25f, 2f);
			Assert.LessOrEqual(next, radius);
			radius = next;
		}

		Assert.AreEqual(0f, radius);
		Assert.AreEqual(0f, BloomExpansion.AdvanceCollapse(0f, 0.016f, 0.25f, 2f));
	}

	[Test]
	public void AdvanceCollapse_FromFullRadius_BeginsGently()
	{
		// 꺼도 반경이 한 프레임 만에 뚝 줄지 않고 부드럽게 시작한다.
		float next = BloomExpansion.AdvanceCollapse(1f, 0.016f, 0.25f, 2f);

		Assert.Less(next, 1f);
		Assert.Greater(next, 0.99f);
	}

	[Test]
	public void AdvanceCollapse_DoesNotMoveWhenNoTimePasses()
	{
		Assert.AreEqual(0.6f, BloomExpansion.AdvanceCollapse(0.6f, 0f, 0.25f, 2f), 0.0001f);
		Assert.AreEqual(0.6f, BloomExpansion.AdvanceCollapse(0.6f, -1f, 0.25f, 2f), 0.0001f);
	}

	[Test]
	public void Collapse_LastsLongerThanLinear_ForEveryDistance()
	{
		// 반경이 d(비율)보다 작아지는 시간은 늘 직선(1 - d)보다 같거나 늦다: 바닥 발판 같은 사물이 일찍 꺼지지 않는다.
		for (int i = 1; i < 20; i++)
		{
			float d = i / 20f;
			float linearTime = 1f - d;
			float easedTime = BloomExpansion.CollapseProgress(d, 2f);
			Assert.GreaterOrEqual(easedTime, linearTime - 0.0001f, "d " + d);
		}
	}

	// ---- 중심이 슬라임 쪽으로 모이는 비율 ----

	[Test]
	public void GatherWeight_IsZeroWhenFull_AndOneWhenEmpty()
	{
		Assert.AreEqual(0f, BloomExpansion.GatherWeight(1f), 0.0001f);
		Assert.AreEqual(1f, BloomExpansion.GatherWeight(0f), 0.0001f);
	}

	[Test]
	public void GatherWeight_OnlyGrowsAsTheRadiusShrinks()
	{
		float previous = -1f;
		for (int i = 20; i >= 0; i--)
		{
			float weight = BloomExpansion.GatherWeight(i / 20f);
			Assert.GreaterOrEqual(weight, previous);
			previous = weight;
		}
	}

	[Test]
	public void GatherWeight_BarelyMovesTheCenterWhileTheRadiusIsStillLarge()
	{
		// 반경이 70% 이상 남아 있는 동안은 중심이 거의 움직이지 않는다(큰 사물의 판정을 흔들지 않는다).
		Assert.Less(BloomExpansion.GatherWeight(0.7f), 0.1f);
		Assert.Less(BloomExpansion.GatherWeight(0.9f), 0.011f);
	}

	[Test]
	public void GatherWeight_ClampsOutOfRangeFractions()
	{
		Assert.AreEqual(0f, BloomExpansion.GatherWeight(3f), 0.0001f);
		Assert.AreEqual(1f, BloomExpansion.GatherWeight(-2f), 0.0001f);
	}
}
