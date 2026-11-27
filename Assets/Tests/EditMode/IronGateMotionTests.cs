using System.Collections.Generic;
using NUnit.Framework;

public class IronGateMotionTests
{
	private const float Dt = 0.02f;

	// 높이 3칸, 여는 속도 2.5, 닫는 가속도 30, 닫는 최고 속도 12
	private static IronGateMotion NewGate(bool startOpen = false)
	{
		return new IronGateMotion(3f, 2.5f, 30f, 12f, startOpen);
	}

	/// <summary>끝에 닿을 때까지(또는 최대 시간까지) 진행한다. 진행한 시간(초)을 돌려준다.</summary>
	private static float RunUntilSettled(IronGateMotion gate, bool blocked = false, float maxSeconds = 10f)
	{
		float elapsed = 0f;
		while ((gate.Phase == IronGatePhase.Opening || gate.Phase == IronGatePhase.Closing) && elapsed < maxSeconds)
		{
			gate.Step(Dt, blocked);
			elapsed += Dt;
		}

		return elapsed;
	}

	private static void Run(IronGateMotion gate, float seconds, bool blocked = false)
	{
		for (float t = 0f; t < seconds - 0.0001f; t += Dt)
		{
			gate.Step(Dt, blocked);
		}
	}

	[Test]
	public void StartsAtTheChosenState()
	{
		IronGateMotion closed = NewGate();
		IronGateMotion open = NewGate(startOpen: true);

		Assert.AreEqual(IronGatePhase.Closed, closed.Phase);
		Assert.AreEqual(0f, closed.Lift, 0.0001f);
		Assert.IsFalse(closed.TargetOpen);
		Assert.AreEqual(IronGatePhase.Open, open.Phase);
		Assert.AreEqual(3f, open.Lift, 0.0001f);
		Assert.AreEqual(1f, open.Open01, 0.0001f);
	}

	[Test]
	public void WithoutATarget_NothingMoves()
	{
		IronGateMotion gate = NewGate();

		Run(gate, 2f);

		Assert.AreEqual(IronGatePhase.Closed, gate.Phase);
		Assert.AreEqual(0f, gate.Lift, 0.0001f);
	}

	[Test]
	public void Opening_RisesAtAConstantSpeed_AndArrivesExactlyAtTheTop()
	{
		IronGateMotion gate = NewGate();
		gate.SetTarget(true);

		Run(gate, 0.4f);
		Assert.AreEqual(1f, gate.Lift, 0.001f);
		Assert.AreEqual(IronGatePhase.Opening, gate.Phase);

		float rest = RunUntilSettled(gate);
		Assert.AreEqual(IronGatePhase.Open, gate.Phase);
		Assert.AreEqual(3f, gate.Lift, 0.0001f);
		Assert.AreEqual(0.8f, rest, Dt + 0.0001f);   // 3칸 / 2.5 = 1.2초, 0.4초는 이미 지났다
	}

	[Test]
	public void Closing_FallsFasterAndFaster_AndSlamsShut()
	{
		IronGateMotion gate = NewGate(startOpen: true);
		gate.SetTarget(false);

		float firstStep = -gate.Step(Dt, false);
		float secondStep = -gate.Step(Dt, false);
		Assert.Greater(secondStep, firstStep);

		float elapsed = 2 * Dt + RunUntilSettled(gate);
		Assert.AreEqual(IronGatePhase.Closed, gate.Phase);
		Assert.AreEqual(0f, gate.Lift, 0.0001f);
		// 가속도 30으로 3칸: 약 0.45초(최고 속도 12에 닿기 직전). 여는 것(1.2초)보다 훨씬 빠르다.
		Assert.That(elapsed, Is.InRange(0.4f, 0.52f));
	}

	[Test]
	public void Closing_SpeedNeverExceedsTheMaximum()
	{
		IronGateMotion gate = new IronGateMotion(20f, 2.5f, 30f, 12f, startOpen: true);
		gate.SetTarget(false);

		float maxSpeed = 0f;
		while (gate.Phase == IronGatePhase.Closing)
		{
			gate.Step(Dt, false);
			maxSpeed = System.Math.Max(maxSpeed, gate.Speed);
		}

		Assert.AreEqual(12f, maxSpeed, 0.0001f);
	}

	[Test]
	public void BlockedWhileClosing_HoldsInPlace_ThenAcceleratesAgainFromRest()
	{
		IronGateMotion gate = NewGate(startOpen: true);
		gate.SetTarget(false);
		Run(gate, 0.2f);
		float heldAt = gate.Lift;
		Assert.Greater(gate.Speed, 1f);

		Run(gate, 1f, blocked: true);

		Assert.AreEqual(heldAt, gate.Lift, 0.0001f);
		Assert.IsTrue(gate.IsHeld);
		Assert.AreEqual(0f, gate.Speed, 0.0001f);
		Assert.AreEqual(IronGatePhase.Closing, gate.Phase);

		float step = -gate.Step(Dt, false);
		Assert.IsFalse(gate.IsHeld);
		Assert.AreEqual(30f * Dt * Dt, step, 0.0001f);   // 멈췄다가 0에서 다시 가속
		RunUntilSettled(gate);
		Assert.AreEqual(IronGatePhase.Closed, gate.Phase);
	}

	[Test]
	public void BlockedIsIgnoredWhileOpening()
	{
		IronGateMotion gate = NewGate();
		gate.SetTarget(true);

		RunUntilSettled(gate, blocked: true);

		Assert.AreEqual(IronGatePhase.Open, gate.Phase);
		Assert.IsFalse(gate.IsHeld);
	}

	[Test]
	public void ReversingMidway_TurnsBackFromThatSpot()
	{
		IronGateMotion gate = NewGate();
		var started = new List<bool>();
		gate.Started += started.Add;

		gate.SetTarget(true);
		Run(gate, 0.4f);
		float turnedAt = gate.Lift;
		gate.SetTarget(false);

		Assert.AreEqual(IronGatePhase.Closing, gate.Phase);
		Assert.AreEqual(turnedAt, gate.Lift, 0.0001f);
		Assert.AreEqual(0f, gate.Speed, 0.0001f);
		gate.Step(Dt, false);
		Assert.Less(gate.Lift, turnedAt);

		gate.SetTarget(true);
		Assert.AreEqual(IronGatePhase.Opening, gate.Phase);
		RunUntilSettled(gate);
		Assert.AreEqual(IronGatePhase.Open, gate.Phase);
		CollectionAssert.AreEqual(new[] { true, false, true }, started);
	}

	[Test]
	public void Events_FireOncePerMove()
	{
		IronGateMotion gate = NewGate();
		var started = new List<bool>();
		var arrived = new List<bool>();
		gate.Started += started.Add;
		gate.Arrived += arrived.Add;

		gate.SetTarget(true);
		gate.SetTarget(true);           // 같은 목표는 무시
		RunUntilSettled(gate);
		Run(gate, 0.5f);                // 열린 채로 더 진행해도 이벤트 없음
		gate.SetTarget(false);
		RunUntilSettled(gate);
		Run(gate, 0.5f);

		CollectionAssert.AreEqual(new[] { true, false }, started);
		CollectionAssert.AreEqual(new[] { true, false }, arrived);
	}

	[Test]
	public void SnapTo_ChangesStateWithoutEvents()
	{
		IronGateMotion gate = NewGate();
		int events = 0;
		gate.Started += _ => events++;
		gate.Arrived += _ => events++;

		gate.SnapTo(true);
		Assert.AreEqual(IronGatePhase.Open, gate.Phase);
		Assert.AreEqual(3f, gate.Lift, 0.0001f);
		Assert.IsTrue(gate.TargetOpen);

		gate.SetTarget(true);           // 이미 열려 있다
		Run(gate, 0.5f);
		Assert.AreEqual(0, events);

		gate.SnapTo(false);
		Assert.AreEqual(IronGatePhase.Closed, gate.Phase);
		Assert.AreEqual(0f, gate.Lift, 0.0001f);
		Assert.AreEqual(0, events);
	}

	[Test]
	public void LargeSteps_NeverOvershoot()
	{
		IronGateMotion gate = NewGate();
		gate.SetTarget(true);
		gate.Step(10f, false);
		Assert.AreEqual(3f, gate.Lift, 0.0001f);
		Assert.AreEqual(IronGatePhase.Open, gate.Phase);

		gate.SetTarget(false);
		gate.Step(10f, false);
		Assert.AreEqual(0f, gate.Lift, 0.0001f);
		Assert.AreEqual(IronGatePhase.Closed, gate.Phase);
	}

	[Test]
	public void ZeroDeltaTime_DoesNothing()
	{
		IronGateMotion gate = NewGate();
		gate.SetTarget(true);

		Assert.AreEqual(0f, gate.Step(0f, false));
		Assert.AreEqual(0f, gate.Step(-1f, false));
		Assert.AreEqual(0f, gate.Lift, 0.0001f);
		Assert.AreEqual(IronGatePhase.Opening, gate.Phase);
	}

	[Test]
	public void StepDeltas_AddUpToTheMovement()
	{
		IronGateMotion gate = NewGate();
		float sum = 0f;
		gate.SetTarget(true);
		for (int i = 0; i < 30; i++)
		{
			sum += gate.Step(Dt, false);
		}

		gate.SetTarget(false);
		for (int i = 0; i < 10; i++)
		{
			sum += gate.Step(Dt, false);
		}

		Assert.AreEqual(gate.Lift, sum, 0.0001f);
	}

	[Test]
	public void TinyOrNegativeSettings_AreClamped()
	{
		IronGateMotion gate = new IronGateMotion(0f, 0f, -1f, 0f);
		gate.SetTarget(true);
		gate.Step(10f, false);

		Assert.Greater(gate.Height, 0f);
		Assert.AreEqual(gate.Height, gate.Lift, 0.0001f);
		Assert.AreEqual(IronGatePhase.Open, gate.Phase);
	}
}
