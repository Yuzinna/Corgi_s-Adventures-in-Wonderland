using System;

/// <summary>쇠창살 문이 지금 무엇을 하고 있는지.</summary>
public enum IronGatePhase
{
	/// <summary>창살이 바닥까지 내려와 막혀 있다.</summary>
	Closed,

	/// <summary>창살이 위로 올라가는 중.</summary>
	Opening,

	/// <summary>창살이 위 덮개 속으로 다 올라가 길이 열려 있다.</summary>
	Open,

	/// <summary>창살이 떨어지는 중. 아래에 코기나 상자가 있으면 그 자리에서 기다린다.</summary>
	Closing,
}

/// <summary>
/// 레버로 여닫는 쇠창살 문(IronGate)의 움직임. 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// - 위치는 창살 아래 끝이 올라간 높이 <see cref="Lift"/>(0 닫힘 ~ <see cref="Height"/> 열림, 유닛)다.
/// - 열 때는 일정한 속도로 끌어 올리고(쇠사슬로 감아올리는 느낌), 닫을 때는 떨어지듯 가속해서 쾅 닫힌다(최고 속도까지).
/// - 닫히는 동안 길이 막히면(<c>blocked</c>) 그 자리에서 멈췄다가 풀리면 다시 0에서부터 가속한다(끼임 방지). 열 때는 막힘을 보지 않는다.
/// - 움직이는 도중에 목표가 바뀌면 그 자리에서 곧바로 반대로 간다.
/// </summary>
public sealed class IronGateMotion
{
	private const float Epsilon = 0.00001f;

	private readonly float _height;
	private readonly float _openSpeed;
	private readonly float _closeAcceleration;
	private readonly float _closeMaxSpeed;

	/// <param name="height">창살의 높이 = 다 열렸을 때 올라가는 거리(유닛).</param>
	/// <param name="openSpeed">여는 속도(유닛/초, 일정).</param>
	/// <param name="closeAcceleration">닫힐 때의 가속도(유닛/초²).</param>
	/// <param name="closeMaxSpeed">닫힐 때의 최고 속도(유닛/초).</param>
	/// <param name="startOpen">처음에 열려 있는지.</param>
	public IronGateMotion(float height, float openSpeed = 2.5f, float closeAcceleration = 30f, float closeMaxSpeed = 12f, bool startOpen = false)
	{
		_height = Math.Max(0.01f, height);
		_openSpeed = Math.Max(0.01f, openSpeed);
		_closeAcceleration = Math.Max(0.01f, closeAcceleration);
		_closeMaxSpeed = Math.Max(0.01f, closeMaxSpeed);
		SnapTo(startOpen);
	}

	public float Height => _height;

	/// <summary>창살 아래 끝이 올라간 높이(0 닫힘 ~ Height 열림).</summary>
	public float Lift { get; private set; }

	/// <summary>0(닫힘) ~ 1(열림).</summary>
	public float Open01 => Lift / _height;

	public IronGatePhase Phase { get; private set; }

	/// <summary>열려는 중이거나 열려 있다.</summary>
	public bool TargetOpen { get; private set; }

	/// <summary>지금 속도(유닛/초, 0 이상).</summary>
	public float Speed { get; private set; }

	/// <summary>마지막 Step에서 닫히는 길이 막혀 기다렸다.</summary>
	public bool IsHeld { get; private set; }

	/// <summary>움직이기 시작하는 순간 한 번(true 열기 시작, false 닫기 시작).</summary>
	public event Action<bool> Started;

	/// <summary>끝에 닿는 순간 한 번(true 다 열림, false 쾅 닫힘).</summary>
	public event Action<bool> Arrived;

	/// <summary>애니메이션 없이 그 상태로 놓는다(방에 들어올 때). 이벤트는 없다.</summary>
	public void SnapTo(bool open)
	{
		TargetOpen = open;
		Lift = open ? _height : 0f;
		Phase = open ? IronGatePhase.Open : IronGatePhase.Closed;
		Speed = 0f;
		IsHeld = false;
	}

	/// <summary>열지 닫을지 정한다. 이미 그쪽으로 가고 있거나 그 상태면 아무 일도 없다.</summary>
	public void SetTarget(bool open)
	{
		if (open == TargetOpen)
		{
			return;
		}

		TargetOpen = open;
		Speed = 0f;
		IsHeld = false;
		Phase = open ? IronGatePhase.Opening : IronGatePhase.Closing;
		Started?.Invoke(open);
	}

	/// <summary>한 물리 프레임을 진행하고 이번에 움직인 거리(올라가면 +, 내려가면 -)를 돌려준다.</summary>
	/// <param name="deltaTime">게임 시간(초). 0 이하면 아무 일도 없다.</param>
	/// <param name="closingBlocked">창살 아래 끝 바로 밑에 코기나 상자가 있다(닫히는 동안에만 본다).</param>
	public float Step(float deltaTime, bool closingBlocked)
	{
		IsHeld = false;
		if (deltaTime <= 0f)
		{
			return 0f;
		}

		float before = Lift;
		if (Phase == IronGatePhase.Opening)
		{
			Speed = _openSpeed;
			float remaining = _height - Lift;
			float step = _openSpeed * deltaTime;
			if (step + Epsilon >= remaining)
			{
				Lift = _height;
				Speed = 0f;
				Phase = IronGatePhase.Open;
				Arrived?.Invoke(true);
			}
			else
			{
				Lift += step;
			}
		}
		else if (Phase == IronGatePhase.Closing)
		{
			if (closingBlocked)
			{
				Speed = 0f;
				IsHeld = true;
				return 0f;
			}

			Speed = Math.Min(_closeMaxSpeed, Speed + _closeAcceleration * deltaTime);
			float step = Speed * deltaTime;
			if (step + Epsilon >= Lift)
			{
				Lift = 0f;
				Speed = 0f;
				Phase = IronGatePhase.Closed;
				Arrived?.Invoke(false);
			}
			else
			{
				Lift -= step;
			}
		}

		return Lift - before;
	}
}
