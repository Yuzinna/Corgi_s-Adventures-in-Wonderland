using System;

/// <summary>균열 바닥이 지금 어느 단계인지.</summary>
public enum CrumblePhase
{
	/// <summary>멀쩡하다(균열만 보인다). 밟으면 시작된다.</summary>
	Intact,

	/// <summary>밟혀서 흔들리는 중. 아직 딛고 설 수 있다.</summary>
	Cracking,

	/// <summary>무너졌다. 딛고 설 수 없다.</summary>
	Collapsed,
}

/// <summary>
/// 균열 바닥(CrumblingFloor)의 시간 흐름. 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// 멀쩡함(<see cref="CrumblePhase.Intact"/>) → <see cref="Trigger"/> → 균열 진행(<see cref="CrumblePhase.Cracking"/>, <see cref="crumbleDelay"/>초)
/// → 무너짐(<see cref="CrumblePhase.Collapsed"/>, <see cref="OnCollapsed"/>) → (복구 옵션) <see cref="RespawnReady"/>가 되면
/// 부르는 쪽이 겹침을 확인한 뒤 <see cref="Respawn"/>을 부르면 다시 멀쩡해진다.
///
/// - 균열이 진행되는 동안 밟던 것이 내려가도 계속 진행한다. 취소하려면 <see cref="Cancel"/>을 부른다.
/// - 복구는 부르는 쪽이 결정한다. 코기나 상자가 겹쳐 있으면 <see cref="Respawn"/>을 미루면 된다(끼임 방지).
/// </summary>
public sealed class CrumbleCycle
{
	private readonly float _crumbleDelay;
	private readonly float _respawnSeconds;
	private float _crackElapsed;
	private float _collapsedElapsed;

	/// <param name="crumbleDelay">밟은 뒤 무너질 때까지(초). 0 이하면 아주 짧은 값으로 본다.</param>
	/// <param name="respawnSeconds">무너진 뒤 다시 생길 때까지(초). 0 이하면 다시 생기지 않는다(<see cref="Reset"/> 전까지).</param>
	public CrumbleCycle(float crumbleDelay = 0.7f, float respawnSeconds = 0f)
	{
		_crumbleDelay = Math.Max(0.01f, crumbleDelay);
		_respawnSeconds = Math.Max(0f, respawnSeconds);
		Phase = CrumblePhase.Intact;
	}

	public CrumblePhase Phase { get; private set; }

	/// <summary>균열 진행률(0~1). 균열 진행 중에만 0에서 1로 늘고, 멀쩡하면 0, 무너졌으면 1이다.</summary>
	public float Progress
	{
		get
		{
			switch (Phase)
			{
				case CrumblePhase.Cracking: return Math.Min(1f, _crackElapsed / _crumbleDelay);
				case CrumblePhase.Collapsed: return 1f;
				default: return 0f;
			}
		}
	}

	/// <summary>무너진 뒤 지난 시간(초). 무너지지 않았으면 0.</summary>
	public float CollapsedElapsed => Phase == CrumblePhase.Collapsed ? _collapsedElapsed : 0f;

	/// <summary>복구 옵션이 켜져 있고 기다릴 시간이 지났다. 실제 복구는 <see cref="Respawn"/>으로 한다.</summary>
	public bool RespawnReady => Phase == CrumblePhase.Collapsed && _respawnSeconds > 0f && _collapsedElapsed >= _respawnSeconds;

	/// <summary>무너지는 순간 한 번 호출된다.</summary>
	public event Action OnCollapsed;

	/// <summary>
	/// 밟혔다. 멀쩡할 때만 시작하고 true. 이미 균열이 진행 중이거나 무너졌으면 false(진행을 다시 시작하지 않는다).
	/// </summary>
	public bool Trigger()
	{
		if (Phase != CrumblePhase.Intact)
		{
			return false;
		}

		Phase = CrumblePhase.Cracking;
		_crackElapsed = 0f;
		return true;
	}

	/// <summary>균열이 진행 중이면 멀쩡한 상태로 되돌리고 true(밟던 것이 내려가면 취소하는 옵션용). 그 밖에는 false.</summary>
	public bool Cancel()
	{
		if (Phase != CrumblePhase.Cracking)
		{
			return false;
		}

		Phase = CrumblePhase.Intact;
		_crackElapsed = 0f;
		return true;
	}

	/// <summary>매 프레임 부른다(게임 시간). 음수나 0은 무시한다.</summary>
	public void Tick(float deltaTime)
	{
		if (deltaTime <= 0f)
		{
			return;
		}

		switch (Phase)
		{
			case CrumblePhase.Cracking:
				_crackElapsed += deltaTime;
				if (_crackElapsed >= _crumbleDelay)
				{
					Phase = CrumblePhase.Collapsed;
					_collapsedElapsed = 0f;
					OnCollapsed?.Invoke();
				}

				break;

			case CrumblePhase.Collapsed:
				_collapsedElapsed += deltaTime;
				break;
		}
	}

	/// <summary>복구 준비가 됐을 때(<see cref="RespawnReady"/>) 다시 멀쩡하게 만들고 true. 아직이면 false.</summary>
	public bool Respawn()
	{
		if (!RespawnReady)
		{
			return false;
		}

		Reset();
		return true;
	}

	/// <summary>
	/// 지금 균열 단계(0부터 stageCount-1). 균열이 진행되는 동안 그림을 고르는 데 쓴다.
	/// 멀쩡하면 0, 무너졌으면 마지막 단계다.
	/// </summary>
	public int Stage(int stageCount)
	{
		if (stageCount <= 1)
		{
			return 0;
		}

		int stage = (int)(Progress * stageCount);
		return Math.Min(stageCount - 1, Math.Max(0, stage));
	}

	/// <summary>처음 상태로 되돌린다(방을 다시 열 때와 같은 상태).</summary>
	public void Reset()
	{
		Phase = CrumblePhase.Intact;
		_crackElapsed = 0f;
		_collapsedElapsed = 0f;
	}
}
