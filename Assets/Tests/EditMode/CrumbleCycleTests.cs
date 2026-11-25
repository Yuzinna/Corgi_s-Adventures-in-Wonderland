using NUnit.Framework;

public class CrumbleCycleTests
{
	// 균열 진행 1초, 복구 3초
	private CrumbleCycle NewCycle(float respawnSeconds = 3f) => new CrumbleCycle(1f, respawnSeconds);

	[Test]
	public void StartsIntact_WithZeroProgress()
	{
		CrumbleCycle cycle = NewCycle();

		Assert.AreEqual(CrumblePhase.Intact, cycle.Phase);
		Assert.AreEqual(0f, cycle.Progress, 0.0001f);
		Assert.IsFalse(cycle.RespawnReady);
	}

	[Test]
	public void Tick_WhileIntact_DoesNothing()
	{
		CrumbleCycle cycle = NewCycle();

		cycle.Tick(5f);

		Assert.AreEqual(CrumblePhase.Intact, cycle.Phase);
		Assert.AreEqual(0f, cycle.Progress, 0.0001f);
	}

	[Test]
	public void Trigger_StartsCracking_AndProgressGrows()
	{
		CrumbleCycle cycle = NewCycle();

		Assert.IsTrue(cycle.Trigger());
		cycle.Tick(0.25f);

		Assert.AreEqual(CrumblePhase.Cracking, cycle.Phase);
		Assert.AreEqual(0.25f, cycle.Progress, 0.0001f);
	}

	[Test]
	public void Trigger_WhileAlreadyCracking_DoesNotRestartTheTimer()
	{
		CrumbleCycle cycle = NewCycle();
		cycle.Trigger();
		cycle.Tick(0.6f);

		Assert.IsFalse(cycle.Trigger());
		cycle.Tick(0.5f);

		Assert.AreEqual(CrumblePhase.Collapsed, cycle.Phase);
	}

	[Test]
	public void Collapses_AfterTheDelay_AndRaisesTheEventOnce()
	{
		CrumbleCycle cycle = NewCycle();
		int collapsed = 0;
		cycle.OnCollapsed += () => collapsed++;
		cycle.Trigger();

		cycle.Tick(0.99f);
		Assert.AreEqual(CrumblePhase.Cracking, cycle.Phase);
		cycle.Tick(0.02f);
		cycle.Tick(1f);

		Assert.AreEqual(CrumblePhase.Collapsed, cycle.Phase);
		Assert.AreEqual(1f, cycle.Progress, 0.0001f);
		Assert.AreEqual(1, collapsed);
	}

	[Test]
	public void Trigger_AfterCollapse_IsIgnored()
	{
		CrumbleCycle cycle = NewCycle();
		cycle.Trigger();
		cycle.Tick(1.5f);

		Assert.IsFalse(cycle.Trigger());
		Assert.AreEqual(CrumblePhase.Collapsed, cycle.Phase);
	}

	[Test]
	public void Cancel_WhileCracking_ReturnsToIntact_AndCanBeTriggeredAgain()
	{
		CrumbleCycle cycle = NewCycle();
		cycle.Trigger();
		cycle.Tick(0.5f);

		Assert.IsTrue(cycle.Cancel());
		Assert.AreEqual(CrumblePhase.Intact, cycle.Phase);
		Assert.AreEqual(0f, cycle.Progress, 0.0001f);

		cycle.Trigger();
		cycle.Tick(0.5f);
		Assert.AreEqual(CrumblePhase.Cracking, cycle.Phase, "취소한 뒤에는 진행이 처음부터 다시 시작한다");
	}

	[Test]
	public void Cancel_WhenNotCracking_DoesNothing()
	{
		CrumbleCycle cycle = NewCycle();
		Assert.IsFalse(cycle.Cancel());

		cycle.Trigger();
		cycle.Tick(1.5f);
		Assert.IsFalse(cycle.Cancel());
		Assert.AreEqual(CrumblePhase.Collapsed, cycle.Phase);
	}

	[Test]
	public void RespawnReady_OnlyAfterTheRespawnTime_AndRespawnRestoresIt()
	{
		CrumbleCycle cycle = NewCycle(3f);
		cycle.Trigger();
		cycle.Tick(1f);

		cycle.Tick(2.9f);
		Assert.IsFalse(cycle.RespawnReady);
		Assert.IsFalse(cycle.Respawn());

		cycle.Tick(0.2f);
		Assert.IsTrue(cycle.RespawnReady);
		Assert.IsTrue(cycle.Respawn());
		Assert.AreEqual(CrumblePhase.Intact, cycle.Phase);
		Assert.AreEqual(0f, cycle.Progress, 0.0001f);
	}

	[Test]
	public void RespawnReady_StaysTrue_UntilRespawnIsCalled()
	{
		// 코기가 틈에 서 있으면 부르는 쪽이 Respawn을 미룬다. 그동안 준비 상태가 풀리면 안 된다.
		CrumbleCycle cycle = NewCycle(1f);
		cycle.Trigger();
		cycle.Tick(1f);
		cycle.Tick(2f);

		Assert.IsTrue(cycle.RespawnReady);
		cycle.Tick(5f);
		Assert.IsTrue(cycle.RespawnReady);
	}

	[Test]
	public void ZeroRespawnSeconds_NeverRespawns()
	{
		CrumbleCycle cycle = NewCycle(0f);
		cycle.Trigger();
		cycle.Tick(1f);

		cycle.Tick(1000f);

		Assert.IsFalse(cycle.RespawnReady);
		Assert.IsFalse(cycle.Respawn());
		Assert.AreEqual(CrumblePhase.Collapsed, cycle.Phase);
	}

	[Test]
	public void Reset_ReturnsToIntact_FromAnyPhase()
	{
		CrumbleCycle cycle = NewCycle();
		cycle.Trigger();
		cycle.Tick(1f);

		cycle.Reset();

		Assert.AreEqual(CrumblePhase.Intact, cycle.Phase);
		Assert.AreEqual(0f, cycle.CollapsedElapsed, 0.0001f);
		Assert.IsTrue(cycle.Trigger());
	}

	[Test]
	public void Tick_IgnoresZeroAndNegativeDelta()
	{
		CrumbleCycle cycle = NewCycle();
		cycle.Trigger();

		cycle.Tick(0f);
		cycle.Tick(-1f);

		Assert.AreEqual(0f, cycle.Progress, 0.0001f);
	}

	[Test]
	public void Stage_FollowsProgress_AcrossTheStageCount()
	{
		CrumbleCycle cycle = NewCycle();
		Assert.AreEqual(0, cycle.Stage(3));

		cycle.Trigger();
		cycle.Tick(0.1f);
		Assert.AreEqual(0, cycle.Stage(3));
		cycle.Tick(0.3f);   // 0.4
		Assert.AreEqual(1, cycle.Stage(3));
		cycle.Tick(0.4f);   // 0.8
		Assert.AreEqual(2, cycle.Stage(3));

		cycle.Tick(1f);     // 무너짐
		Assert.AreEqual(2, cycle.Stage(3), "무너졌으면 마지막 단계");
		Assert.AreEqual(0, cycle.Stage(1), "단계가 하나면 항상 0");
	}

	[Test]
	public void NonPositiveDelay_StillCollapses_OnTheNextTick()
	{
		CrumbleCycle cycle = new CrumbleCycle(0f, 0f);
		cycle.Trigger();

		cycle.Tick(0.02f);

		Assert.AreEqual(CrumblePhase.Collapsed, cycle.Phase);
	}
}
