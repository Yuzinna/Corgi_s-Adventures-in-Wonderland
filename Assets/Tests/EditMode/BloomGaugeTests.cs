using NUnit.Framework;

public class BloomGaugeTests
{
	// 한 번에 3초
	private BloomGauge NewGauge() => new BloomGauge(3f);

	[Test]
	public void StartsFull_AndInactive()
	{
		BloomGauge gauge = NewGauge();

		Assert.AreEqual(1f, gauge.Value, 0.0001f);
		Assert.IsFalse(gauge.IsActive);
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
	public void End_TurnsOffEarly_WithoutDepletedEvent()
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
	public void DoesNotRecharge_WhileInactive()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(3f);

		gauge.Tick(100f);

		Assert.IsFalse(gauge.IsActive);
		Assert.AreEqual(0f, gauge.Value, 0.0001f);
	}

	[Test]
	public void EveryBegin_StartsFull_EvenAfterEndingEarlyOrDepleting()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(1f);
		gauge.End();

		Assert.IsTrue(gauge.TryBegin());
		Assert.AreEqual(1f, gauge.Value, 0.0001f);

		gauge.Tick(3f);
		Assert.IsFalse(gauge.IsActive);

		Assert.IsTrue(gauge.TryBegin());
		Assert.AreEqual(1f, gauge.Value, 0.0001f);
	}

	[Test]
	public void TryBegin_WhileActive_ReturnsFalse_AndKeepsRemaining()
	{
		BloomGauge gauge = NewGauge();
		Assert.IsTrue(gauge.TryBegin());
		gauge.Tick(1.5f);

		Assert.IsFalse(gauge.TryBegin());
		Assert.AreEqual(0.5f, gauge.Value, 0.0001f);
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
	public void SetDrainSeconds_KeepsValueAndState_AndAppliesFromNextTick()
	{
		BloomGauge gauge = NewGauge();
		gauge.TryBegin();
		gauge.Tick(1.5f);        // 3초 기준으로 0.5 남음

		gauge.SetDrainSeconds(1f);

		Assert.IsTrue(gauge.IsActive);
		Assert.AreEqual(0.5f, gauge.Value, 0.0001f);

		gauge.Tick(0.25f);       // 1초 기준으로 0.25 더 줄어듦
		Assert.AreEqual(0.25f, gauge.Value, 0.0001f);
	}
}
