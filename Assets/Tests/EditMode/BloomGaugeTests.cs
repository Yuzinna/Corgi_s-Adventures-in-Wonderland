using NUnit.Framework;

public class BloomGaugeTests
{
	// 사용 3초, 충전 6초, 충전 지연 0.5초, 재시작 임계 0.25
	private BloomGauge NewGauge() => new BloomGauge(3f, 6f, 0.5f, 0.25f);

	[Test]
	public void StartsFull_AndInactive()
	{
		BloomGauge gauge = NewGauge();

		Assert.AreEqual(1f, gauge.Value, 0.0001f);
		Assert.IsFalse(gauge.IsActive);
		Assert.IsTrue(gauge.CanStart);
	}

	[Test]
	public void Drains_WhileActive_OverDrainSeconds()
	{
		BloomGauge gauge = NewGauge();
		Assert.IsTrue(gauge.TryBegin());

		gauge.Tick(1.5f);

		Assert.IsTrue(gauge.IsActive);
		Assert.AreEqual(0.5f, gauge.Value, 0.0001f);
	}

	[Test]
	public void Depletes_Once_AndTurnsOffByItself()
	{
		BloomGauge gauge = NewGauge();
		int depleted = 0;
		gauge.OnDepleted += () => depleted++;
		gauge.TryBegin();

		gauge.Tick(3.5f);
		gauge.Tick(0.5f);

		Assert.IsFalse(gauge.IsActive);
		Assert.AreEqual(0f, gauge.Value, 0.0001f);
		Assert.AreEqual(1, depleted);
	}

	[Test]
	public void End_TurnsOffEarly_WithoutDepletedEvent_AndKeepsRemaining()
	{
		BloomGauge gauge = NewGauge();
		int depleted = 0;
		gauge.OnDepleted += () => depleted++;
		gauge.TryBegin();

		gauge.Tick(1f);
		gauge.End();

		Assert.IsFalse(gauge.IsActive);
		Assert.AreEqual(0, depleted);
		Assert.AreEqual(2f / 3f, gauge.Value, 0.0001f);
	}

	[Test]
	public void End_WhenInactive_DoesNothing()
	{
		BloomGauge gauge = NewGauge();

		gauge.End();
		gauge.Tick(0.1f);

		Assert.IsFalse(gauge.IsActive);
		Assert.AreEqual(1f, gauge.Value, 0.0001f);
	}

	[Test]
	public void DoesNotRecharge_WhileActive()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();

		gauge.Tick(1f);
		float afterOneSecond = gauge.Value;
		gauge.Tick(0.5f);

		Assert.Less(gauge.Value, afterOneSecond);
	}

	[Test]
	public void Recharge_WaitsForDelay_ThenFillsOverRechargeSeconds()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(3f);          // 비움(0), 꺼짐, 지연 0.5초 시작
		Assert.AreEqual(0f, gauge.Value, 0.0001f);

		gauge.Tick(0.4f);        // 지연(0.5초) 안: 아직 차지 않는다
		Assert.AreEqual(0f, gauge.Value, 0.0001f);

		gauge.Tick(0.2f);        // 지연이 남은 0.1초 → 이번 틱은 지연만 소비
		Assert.AreEqual(0f, gauge.Value, 0.0001f);

		gauge.Tick(3f);          // 6초에 가득이므로 3초면 절반
		Assert.AreEqual(0.5f, gauge.Value, 0.0001f);
	}

	[Test]
	public void CannotRestart_BelowThreshold_UntilRecharged()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(3f);          // 0
		gauge.Tick(0.6f);        // 지연 지남

		Assert.IsFalse(gauge.TryBegin());

		gauge.Tick(1.5f);        // 1.5/6 = 0.25 → 임계
		Assert.IsTrue(gauge.CanStart);
		Assert.IsTrue(gauge.TryBegin());
	}

	[Test]
	public void CanRestartImmediately_AfterEndingEarly_WhenAboveThreshold()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(1f);
		gauge.End();

		Assert.IsTrue(gauge.TryBegin());
	}

	[Test]
	public void TryBegin_WhileActive_ReturnsFalse()
	{
		BloomGauge gauge = NewGauge();

		Assert.IsTrue(gauge.TryBegin());
		Assert.IsFalse(gauge.TryBegin());
	}

	[Test]
	public void Value_NeverExceedsOne()
	{
		BloomGauge gauge = NewGauge();

		gauge.Tick(100f);

		Assert.AreEqual(1f, gauge.Value, 0.0001f);
	}

	[Test]
	public void Reset_RefillsAndTurnsOff()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(2f);

		gauge.Reset();

		Assert.AreEqual(1f, gauge.Value, 0.0001f);
		Assert.IsFalse(gauge.IsActive);
	}

	[Test]
	public void SetTiming_KeepsValueAndState_AndAppliesFromNextTick()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(1.5f);        // 3초 기준으로 0.5 남음

		gauge.SetTiming(1f, 2f, 0f, 0.6f);

		Assert.IsTrue(gauge.IsActive);
		Assert.AreEqual(0.5f, gauge.Value, 0.0001f);

		gauge.Tick(0.25f);       // 1초 기준으로 0.25 더 줄어듦
		Assert.AreEqual(0.25f, gauge.Value, 0.0001f);

		gauge.End();
		Assert.IsFalse(gauge.CanStart);   // 새 임계 0.6

		gauge.Tick(0.8f);        // 지연 0, 2초 기준으로 0.4 참 → 0.65
		Assert.AreEqual(0.65f, gauge.Value, 0.0001f);
		Assert.IsTrue(gauge.CanStart);
	}
}
