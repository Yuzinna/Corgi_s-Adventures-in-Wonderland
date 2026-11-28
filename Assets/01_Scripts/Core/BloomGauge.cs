using System;

/// <summary>
/// 색 번짐 능력의 게이지(0~1). 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// 토글형이다. 한 번 누르면 켜지고(<see cref="TryBegin"/>), 켜져 있는 동안 <see cref="drainSeconds"/>에 걸쳐 게이지가 비워진다.
/// 게이지가 바닥나면 저절로 꺼지고(<see cref="OnDepleted"/>), 다시 눌러서(<see cref="End"/>) 일찍 끌 수도 있다.
///
/// - 꺼진 뒤 <see cref="rechargeDelay"/>가 지나면 <see cref="rechargeSeconds"/>에 걸쳐 찬다(켜져 있는 동안에는 차지 않는다).
/// - 다시 켜려면 게이지가 <see cref="restartThreshold"/> 이상이어야 한다(바닥에서 깜빡거리며 연타하는 것을 막는다).
/// </summary>
public sealed class BloomGauge
{
	private float _drainSeconds;
	private float _rechargeSeconds;
	private float _rechargeDelay;
	private float _restartThreshold;
	private float _delayRemaining;

	public BloomGauge(float drainSeconds = 3.5f, float rechargeSeconds = 6f, float rechargeDelay = 0.35f, float restartThreshold = 0.25f)
	{
		SetTiming(drainSeconds, rechargeSeconds, rechargeDelay, restartThreshold);
		Value = 1f;
	}

	/// <summary>
	/// 시간 값을 바꾼다. 남은 양, 켜짐 상태, 진행 중인 충전 지연은 그대로 두고 다음 Tick부터 새 값으로 줄고 찬다.
	/// 플레이 중에 수치를 조정할 때(AbilityTuning) 쓴다.
	/// </summary>
	public void SetTiming(float drainSeconds, float rechargeSeconds, float rechargeDelay, float restartThreshold)
	{
		_drainSeconds = Math.Max(0.01f, drainSeconds);
		_rechargeSeconds = Math.Max(0.01f, rechargeSeconds);
		_rechargeDelay = Math.Max(0f, rechargeDelay);
		_restartThreshold = Math.Min(1f, Math.Max(0f, restartThreshold));
	}

	/// <summary>남은 양(0 비어 있음 ~ 1 가득).</summary>
	public float Value { get; private set; }

	/// <summary>지금 번짐이 켜져 있는지.</summary>
	public bool IsActive { get; private set; }

	/// <summary>켤 수 있는지(꺼져 있고 임계 이상).</summary>
	public bool CanStart => !IsActive && Value >= _restartThreshold;

	/// <summary>게이지가 바닥나서 꺼졌을 때 한 번 호출된다(직접 꺼서 꺼진 경우는 호출되지 않는다).</summary>
	public event Action OnDepleted;

	/// <summary>켤 수 있으면 켜고 true. 이미 켜져 있거나 게이지가 모자라면 false.</summary>
	public bool TryBegin()
	{
		if (!CanStart)
		{
			return false;
		}

		IsActive = true;
		return true;
	}

	/// <summary>직접 끄거나 다른 이유로 강제로 끌 때(봉인 구역, 사망 등). 꺼져 있으면 아무 일도 없다.</summary>
	public void End()
	{
		if (!IsActive)
		{
			return;
		}

		IsActive = false;
		_delayRemaining = _rechargeDelay;
	}

	/// <summary>매 프레임 부른다. 켜져 있으면 줄고, 꺼져 있으면 지연 뒤에 찬다.</summary>
	public void Tick(float deltaTime)
	{
		if (deltaTime <= 0f)
		{
			return;
		}

		if (IsActive)
		{
			Value -= deltaTime / _drainSeconds;
			if (Value <= 0f)
			{
				Value = 0f;
				End();
				OnDepleted?.Invoke();
			}

			return;
		}

		if (_delayRemaining > 0f)
		{
			_delayRemaining -= deltaTime;
			return;
		}

		Value = Math.Min(1f, Value + deltaTime / _rechargeSeconds);
	}

	/// <summary>가득 채우고 끈다(방 이동, 부활 등).</summary>
	public void Reset()
	{
		Value = 1f;
		IsActive = false;
		_delayRemaining = 0f;
	}
}
