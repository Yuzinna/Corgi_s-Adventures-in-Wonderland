using NUnit.Framework;

public class ElevatorRideTests
{
	private const float Dt = 0.02f;

	// 6칸, 최고 속도 3, 가속도 8, 출발 대기 0.4초
	private static ElevatorRide NewRide(ElevatorEnd start = ElevatorEnd.Bottom, bool powered = true)
	{
		return new ElevatorRide(6f, 3f, 8f, 0.4f, start) { Powered = powered };
	}

	/// <summary>조건이 바뀔 때까지(또는 최대 시간까지) 같은 입력으로 진행한다. 진행한 시간(초)을 돌려준다.</summary>
	private static float Run(ElevatorRide ride, float maxSeconds, bool riderOn, bool blocked = false)
	{
		float elapsed = 0f;
		while (elapsed < maxSeconds)
		{
			ride.Step(Dt, riderOn, blocked);
			elapsed += Dt;
		}

		return elapsed;
	}

	private static float RunUntilIdle(ElevatorRide ride, bool riderOn, float maxSeconds = 20f)
	{
		float elapsed = 0f;
		while (ride.Phase != ElevatorPhase.Idle && elapsed < maxSeconds)
		{
			ride.Step(Dt, riderOn, false);
			elapsed += Dt;
		}

		return elapsed;
	}

	[Test]
	public void StartsIdle_AtTheChosenEnd()
	{
		ElevatorRide bottom = NewRide();
		ElevatorRide top = NewRide(ElevatorEnd.Top);

		Assert.AreEqual(ElevatorPhase.Idle, bottom.Phase);
		Assert.AreEqual(0f, bottom.Position, 0.0001f);
		Assert.AreEqual(ElevatorEnd.Bottom, bottom.RestingEnd);
		Assert.AreEqual(6f, top.Position, 0.0001f);
		Assert.AreEqual(ElevatorEnd.Top, top.RestingEnd);
	}

	[Test]
	public void Unpowered_RiderOn_NeverMoves()
	{
		ElevatorRide ride = NewRide(powered: false);

		Run(ride, 3f, riderOn: true);

		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);
		Assert.AreEqual(0f, ride.Position, 0.0001f);
	}

	[Test]
	public void Powered_RiderOn_DepartsOnlyAfterTheDelay()
	{
		ElevatorRide ride = NewRide();
		int departed = 0;
		ride.Departed += () => departed++;

		Run(ride, 0.3f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Boarding, ride.Phase);
		Assert.AreEqual(0, departed);

		Run(ride, 0.12f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Moving, ride.Phase);
		Assert.AreEqual(ElevatorEnd.Top, ride.Target);
		Assert.AreEqual(1, departed);
	}

	[Test]
	public void SteppingOffDuringBoarding_Cancels()
	{
		ElevatorRide ride = NewRide();

		Run(ride, 0.3f, riderOn: true);
		ride.Step(Dt, false, false);
		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);

		// 다시 올라서면 대기 시간을 처음부터 다시 센다.
		Run(ride, 0.3f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Boarding, ride.Phase);
	}

	[Test]
	public void WalkingAcrossWithoutStopping_NeverDeparts()
	{
		ElevatorRide ride = NewRide();

		// 바닥판 위에 1초 동안 있지만 계속 걷는다.
		for (int i = 0; i < 50; i++)
		{
			ride.Step(Dt, true, false, riderStill: false);
		}

		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);
		Assert.AreEqual(0f, ride.Position, 0.0001f);
	}

	[Test]
	public void WalkingDuringBoarding_RestartsTheDelay()
	{
		ElevatorRide ride = NewRide();

		Run(ride, 0.3f, riderOn: true);
		ride.Step(Dt, true, false, riderStill: false);
		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);

		Run(ride, 0.3f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Boarding, ride.Phase, "멈춘 뒤 다시 0.4초를 센다");
		Run(ride, 0.12f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Moving, ride.Phase);
	}

	[Test]
	public void AfterArriving_WalkingAroundOnTheCar_DoesNotSendItBack()
	{
		ElevatorRide ride = NewRide();
		Run(ride, 0.42f, riderOn: true);
		RunUntilIdle(ride, riderOn: true);

		// 도착한 뒤 내리지 않고 바닥판 위에서 걷다가 멈춘다.
		for (int i = 0; i < 20; i++)
		{
			ride.Step(Dt, true, false, riderStill: false);
		}

		Run(ride, 2f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);
		Assert.AreEqual(6f, ride.Position, 0.0001f);
		Assert.IsTrue(ride.RiderMustStepOff);
	}

	[Test]
	public void PowerCutDuringBoarding_Cancels()
	{
		ElevatorRide ride = NewRide();

		Run(ride, 0.2f, riderOn: true);
		ride.Powered = false;
		ride.Step(Dt, true, false);

		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);
		Run(ride, 1f, riderOn: true);
		Assert.AreEqual(0f, ride.Position, 0.0001f);
	}

	[Test]
	public void Ride_ArrivesExactlyAtTheTop_WithoutOvershoot()
	{
		ElevatorRide ride = NewRide();
		ElevatorEnd? arrived = null;
		ride.Arrived += end => arrived = end;
		Run(ride, 0.42f, riderOn: true);

		float max = 0f;
		float elapsed = 0f;
		while (ride.Phase == ElevatorPhase.Moving && elapsed < 10f)
		{
			ride.Step(Dt, true, false);
			max = System.Math.Max(max, ride.Position);
			elapsed += Dt;
		}

		Assert.AreEqual(ElevatorEnd.Top, arrived);
		Assert.AreEqual(6f, ride.Position, 0.0001f);
		Assert.LessOrEqual(max, 6f + 0.0001f);
		// 6칸을 최고 속도 3으로 가면 2초. 가속과 감속에 앞뒤로 약 0.375초씩 더 걸린다.
		Assert.That(elapsed, Is.InRange(2.2f, 2.7f));
	}

	[Test]
	public void Speed_RampsUp_AndNeverExceedsTheMaximum()
	{
		ElevatorRide ride = NewRide();
		Run(ride, 0.42f, riderOn: true);

		ride.Step(Dt, true, false);
		Assert.Less(ride.Speed, 0.5f);

		float max = 0f;
		while (ride.Phase == ElevatorPhase.Moving)
		{
			ride.Step(Dt, true, false);
			max = System.Math.Max(max, ride.Speed);
		}

		Assert.AreEqual(3f, max, 0.0001f);
	}

	[Test]
	public void AfterArriving_ARiderStillOnBoard_MustStepOffBeforeItLeavesAgain()
	{
		ElevatorRide ride = NewRide();
		Run(ride, 0.42f, riderOn: true);
		RunUntilIdle(ride, riderOn: true);
		Assert.AreEqual(ElevatorEnd.Top, ride.RestingEnd);
		Assert.IsTrue(ride.RiderMustStepOff);

		Run(ride, 2f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);
		Assert.AreEqual(6f, ride.Position, 0.0001f);

		// 내렸다가 다시 올라서면 아래로 간다.
		ride.Step(Dt, false, false);
		Assert.IsFalse(ride.RiderMustStepOff);
		Run(ride, 0.42f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Moving, ride.Phase);
		Assert.AreEqual(ElevatorEnd.Bottom, ride.Target);
		RunUntilIdle(ride, riderOn: true);
		Assert.AreEqual(0f, ride.Position, 0.0001f);
	}

	[Test]
	public void Call_FromTheOtherEnd_BringsItThere()
	{
		ElevatorRide ride = NewRide(ElevatorEnd.Top);

		Assert.IsTrue(ride.Call(ElevatorEnd.Bottom));
		Assert.AreEqual(ElevatorPhase.Moving, ride.Phase);
		RunUntilIdle(ride, riderOn: false);

		Assert.AreEqual(ElevatorEnd.Bottom, ride.RestingEnd);
		Assert.AreEqual(0f, ride.Position, 0.0001f);
		Assert.IsFalse(ride.RiderMustStepOff);
	}

	[Test]
	public void Call_IsIgnored_WhenAlreadyThere_Unpowered_OrBusy()
	{
		ElevatorRide ride = NewRide();
		Assert.IsFalse(ride.Call(ElevatorEnd.Bottom), "이미 그 끝에 있다");

		ride.Powered = false;
		Assert.IsFalse(ride.Call(ElevatorEnd.Top), "전원 없음");

		ride.Powered = true;
		Run(ride, 0.2f, riderOn: true);
		Assert.IsFalse(ride.Call(ElevatorEnd.Top), "출발 대기 중");

		Run(ride, 0.3f, riderOn: true);
		Assert.AreEqual(ElevatorPhase.Moving, ride.Phase);
		Assert.IsFalse(ride.Call(ElevatorEnd.Bottom), "움직이는 중");
	}

	[Test]
	public void Blocked_HoldsInPlace_ThenResumesFromRest()
	{
		ElevatorRide ride = NewRide();
		Run(ride, 0.42f, riderOn: true);
		Run(ride, 0.5f, riderOn: true);
		float held = ride.Position;
		Assert.Greater(held, 0f);

		Run(ride, 1f, riderOn: true, blocked: true);
		Assert.AreEqual(held, ride.Position, 0.0001f);
		Assert.IsTrue(ride.IsHeld);
		Assert.AreEqual(0f, ride.Speed, 0.0001f);
		Assert.AreEqual(ElevatorPhase.Moving, ride.Phase);

		ride.Step(Dt, true, false);
		Assert.IsFalse(ride.IsHeld);
		Assert.Greater(ride.Position, held);
		Assert.Less(ride.Speed, 0.5f, "멈췄다가 다시 가속한다");
		RunUntilIdle(ride, riderOn: true);
		Assert.AreEqual(6f, ride.Position, 0.0001f);
	}

	[Test]
	public void PowerCutWhileMoving_StillReachesTheEnd()
	{
		ElevatorRide ride = NewRide();
		Run(ride, 0.42f, riderOn: true);
		Run(ride, 0.5f, riderOn: true);

		ride.Powered = false;
		RunUntilIdle(ride, riderOn: true);

		Assert.AreEqual(6f, ride.Position, 0.0001f);
		Assert.AreEqual(ElevatorEnd.Top, ride.RestingEnd);
	}

	[Test]
	public void RiderFallingOffMidRide_TheCarStillArrives_AndDoesNotWaitForAStepOff()
	{
		ElevatorRide ride = NewRide();
		Run(ride, 0.42f, riderOn: true);
		Run(ride, 0.5f, riderOn: true);

		RunUntilIdle(ride, riderOn: false);

		Assert.AreEqual(ElevatorEnd.Top, ride.RestingEnd);
		Assert.IsFalse(ride.RiderMustStepOff);
	}

	[Test]
	public void StepWithZeroOrNegativeTime_DoesNothing()
	{
		ElevatorRide ride = NewRide();

		Assert.AreEqual(0f, ride.Step(0f, true, false), 0.0001f);
		Assert.AreEqual(0f, ride.Step(-1f, true, false), 0.0001f);
		Assert.AreEqual(ElevatorPhase.Idle, ride.Phase);
	}

	[Test]
	public void StepReturnsTheDistanceMoved()
	{
		ElevatorRide ride = NewRide(ElevatorEnd.Top);
		Assert.IsTrue(ride.Call(ElevatorEnd.Bottom));

		float sum = 0f;
		while (ride.Phase == ElevatorPhase.Moving)
		{
			float delta = ride.Step(Dt, false, false);
			Assert.LessOrEqual(delta, 0f);
			sum += delta;
		}

		Assert.AreEqual(-6f, sum, 0.0001f);
	}
}
