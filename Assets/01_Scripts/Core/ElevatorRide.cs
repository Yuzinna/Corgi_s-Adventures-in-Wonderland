using System;

/// <summary>엘리베이터의 두 끝.</summary>
public enum ElevatorEnd
{
	Bottom,
	Top,
}

/// <summary>엘리베이터가 지금 무엇을 하고 있는지.</summary>
public enum ElevatorPhase
{
	/// <summary>한쪽 끝에 서 있다.</summary>
	Idle,

	/// <summary>코기가 올라섰다. 출발 대기 시간이 지나면 떠난다(그 전에 내리면 취소).</summary>
	Boarding,

	/// <summary>반대쪽 끝으로 가는 중. 길이 막히면 그 자리에서 기다린다.</summary>
	Moving,
}

/// <summary>
/// 레버로 작동시키는 엘리베이터(Elevator)의 움직임. 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// - 위치는 아래 끝 0 ~ 위 끝 <see cref="Travel"/>(유닛)이다.
/// - 전원(<see cref="Powered"/>)이 없으면 아무 일도 없다. 전원이 있으면 코기가 올라서서 멈춰 선 채로 <c>departDelay</c>초를 머물 때
///   반대쪽 끝으로 출발한다(아래에 있으면 위로, 위에 있으면 아래로). 걸어서 지나가기만 하면 출발하지 않는다.
/// - 도착했을 때 코기가 타고 있으면 한 번 내렸다가 다시 올라서야 다시 출발한다(도착하자마자 되돌아가지 않게).
///   바닥판 위에서 걷기만 하고 내리지 않았다면 멈춰 서도 출발하지 않는다.
/// - 호출(<see cref="Call"/>): 반대쪽 끝에 서 있을 때 그 끝으로 불러온다(층마다 있는 호출 발판).
/// - 움직이는 동안 전원이 끊겨도 끝까지 간다(통로 한가운데 멈춰 갇히지 않게).
/// - 길이 막히면(<c>blocked</c>) 그 자리에서 기다렸다가 풀리면 다시 가속한다(코기나 상자를 끼우지 않게).
/// - 속도는 가속해서 최고 속도까지 오르고, 끝에 가까워지면 같은 가속도로 줄여 정확히 끝에 선다.
/// </summary>
public sealed class ElevatorRide
{
	/// <summary>끝에 다가가며 줄어드는 속도의 하한(유닛/초). 마지막 몇 프레임이 너무 느리게 기어가지 않게 한다.</summary>
	public const float MinApproachSpeed = 0.4f;

	private const float Epsilon = 0.00001f;

	private readonly float _travel;
	private readonly float _maxSpeed;
	private readonly float _acceleration;
	private readonly float _departDelay;
	private float _boardingElapsed;

	/// <param name="travel">아래 끝에서 위 끝까지의 거리(유닛).</param>
	/// <param name="maxSpeed">최고 속도(유닛/초).</param>
	/// <param name="acceleration">가속도와 감속도(유닛/초²).</param>
	/// <param name="departDelay">올라선 뒤 출발할 때까지(초).</param>
	/// <param name="startEnd">처음에 서 있는 끝.</param>
	public ElevatorRide(float travel, float maxSpeed = 3f, float acceleration = 8f, float departDelay = 0.4f, ElevatorEnd startEnd = ElevatorEnd.Bottom)
	{
		_travel = Math.Max(0.01f, travel);
		_maxSpeed = Math.Max(0.1f, maxSpeed);
		_acceleration = Math.Max(0.1f, acceleration);
		_departDelay = Math.Max(0f, departDelay);
		Phase = ElevatorPhase.Idle;
		RestingEnd = startEnd;
		Target = startEnd;
		Position = EndPosition(startEnd);
	}

	public float Travel => _travel;

	/// <summary>지금 위치(아래 끝 0 ~ 위 끝 Travel).</summary>
	public float Position { get; private set; }

	public ElevatorPhase Phase { get; private set; }

	/// <summary>서 있는 끝. 움직이는 동안에는 떠나온 끝이다.</summary>
	public ElevatorEnd RestingEnd { get; private set; }

	/// <summary>가고 있는(또는 마지막으로 도착한) 끝.</summary>
	public ElevatorEnd Target { get; private set; }

	/// <summary>지금 속도(유닛/초, 0 이상).</summary>
	public float Speed { get; private set; }

	/// <summary>전원. 부르는 쪽이 매 프레임 넣는다.</summary>
	public bool Powered { get; set; }

	/// <summary>도착했을 때 타고 있던 코기가 아직 내리지 않았다. 내리기 전에는 다시 출발하지 않는다.</summary>
	public bool RiderMustStepOff { get; private set; }

	/// <summary>마지막 Step에서 길이 막혀 기다렸다.</summary>
	public bool IsHeld { get; private set; }

	/// <summary>움직이는 방향(위 +1, 아래 -1, 서 있으면 0).</summary>
	public int Direction => Phase == ElevatorPhase.Moving ? (Target == ElevatorEnd.Top ? 1 : -1) : 0;

	/// <summary>출발 대기 진행률(0~1). 대기 중이 아니면 0.</summary>
	public float BoardingProgress
	{
		get
		{
			if (Phase != ElevatorPhase.Boarding)
			{
				return 0f;
			}

			return _departDelay <= 0f ? 1f : Math.Min(1f, _boardingElapsed / _departDelay);
		}
	}

	/// <summary>출발하는 순간 한 번(탑승 출발과 호출 모두).</summary>
	public event Action Departed;

	/// <summary>끝에 도착하는 순간 한 번.</summary>
	public event Action<ElevatorEnd> Arrived;

	public float EndPosition(ElevatorEnd end)
	{
		return end == ElevatorEnd.Top ? _travel : 0f;
	}

	public static ElevatorEnd Other(ElevatorEnd end)
	{
		return end == ElevatorEnd.Top ? ElevatorEnd.Bottom : ElevatorEnd.Top;
	}

	/// <summary>
	/// 그 끝으로 불러온다(호출 발판). 전원이 있고, 반대쪽 끝에 서 있고(출발 대기 중도 아니고), 움직이는 중이 아닐 때만 출발하고 true.
	/// </summary>
	public bool Call(ElevatorEnd end)
	{
		if (!Powered || Phase != ElevatorPhase.Idle || RestingEnd == end)
		{
			return false;
		}

		StartMoving(end);
		return true;
	}

	/// <summary>
	/// 한 물리 프레임을 진행하고 이번에 움직인 거리(위 +, 아래 -)를 돌려준다.
	/// </summary>
	/// <param name="deltaTime">게임 시간(초). 0 이하면 아무 일도 없다.</param>
	/// <param name="riderOn">코기가 위에 올라서 있다(부르는 쪽이 "완전히 올라섬"을 판정한다).</param>
	/// <param name="blocked">움직이는 방향의 길이 막혀 있다(움직이는 동안에만 본다).</param>
	/// <param name="riderStill">올라선 코기가 멈춰 서 있다(걷는 중이 아니다). 출발 대기는 멈춰 선 동안만 센다.</param>
	public float Step(float deltaTime, bool riderOn, bool blocked, bool riderStill = true)
	{
		IsHeld = false;
		if (deltaTime <= 0f)
		{
			return 0f;
		}

		if (Phase == ElevatorPhase.Idle)
		{
			if (!riderOn)
			{
				RiderMustStepOff = false;
				return 0f;
			}

			if (RiderMustStepOff || !Powered || !riderStill)
			{
				return 0f;
			}

			Phase = ElevatorPhase.Boarding;
			_boardingElapsed = 0f;
		}

		if (Phase == ElevatorPhase.Boarding)
		{
			if (!riderOn || !riderStill || !Powered)
			{
				Phase = ElevatorPhase.Idle;
				_boardingElapsed = 0f;
				return 0f;
			}

			_boardingElapsed += deltaTime;
			if (_boardingElapsed + Epsilon >= _departDelay)
			{
				StartMoving(Other(RestingEnd));
			}

			return 0f;
		}

		return Move(deltaTime, riderOn, blocked);
	}

	private float Move(float deltaTime, bool riderOn, bool blocked)
	{
		if (blocked)
		{
			Speed = 0f;
			IsHeld = true;
			return 0f;
		}

		float target = EndPosition(Target);
		float remaining = Math.Abs(target - Position);
		float braking = Math.Max(MinApproachSpeed, (float)Math.Sqrt(2f * _acceleration * remaining));
		Speed = Math.Min(Math.Min(_maxSpeed, Speed + _acceleration * deltaTime), braking);

		float before = Position;
		float step = Speed * deltaTime;
		if (step + Epsilon >= remaining)
		{
			Position = target;
			Speed = 0f;
			Phase = ElevatorPhase.Idle;
			RestingEnd = Target;
			RiderMustStepOff = riderOn;
			Arrived?.Invoke(Target);
		}
		else
		{
			Position += target > Position ? step : -step;
		}

		return Position - before;
	}

	private void StartMoving(ElevatorEnd end)
	{
		Phase = ElevatorPhase.Moving;
		Target = end;
		Speed = 0f;
		_boardingElapsed = 0f;
		RiderMustStepOff = false;
		Departed?.Invoke();
	}
}
