using System;

/// <summary>
/// 색 번짐 한 번의 남은 시간(0~1). 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// 토글형이다. 켤 때마다(<see cref="TryBegin"/>) 가득 찬 채로 시작해 drainSeconds에 걸쳐 비워지고,
/// 바닥나면 저절로 꺼진다(<see cref="OnDepleted"/>). 다시 눌러서(<see cref="End"/>) 일찍 끌 수도 있다(남은 시간은 버려진다).
/// 충전은 없다. 몇 번 켤 수 있는지는 <see cref="BloomCharges"/>가 센다(방마다 횟수 제한).
/// </summary>
public sealed class BloomGauge
{
	private float _drainSeconds;

	public BloomGauge(float drainSeconds = 3.5f)
	{
		SetDrainSeconds(drainSeconds);
		Value = 1f;
	}

	/// <summary>
	/// 한 번의 지속 시간을 바꾼다. 남은 양과 켜짐 상태는 그대로 두고 다음 Tick부터 새 값으로 준다.
	/// 플레이 중에 수치를 조정할 때(AbilityTuning) 쓴다.
	/// </summary>
	public void SetDrainSeconds(float drainSeconds)
	{
		_drainSeconds = Math.Max(0.01f, drainSeconds);
	}

	/// <summary>이번에 켠 번짐의 남은 양(0 비어 있음 ~ 1 가득). 꺼진 뒤에는 마지막 값이 남는다.</summary>
	public float Value { get; private set; }

	/// <summary>지금 번짐이 켜져 있는지.</summary>
	public bool IsActive { get; private set; }

	/// <summary>게이지가 바닥나서 꺼졌을 때 한 번 호출된다(직접 꺼서 꺼진 경우는 호출되지 않는다).</summary>
	public event Action OnDepleted;

	/// <summary>꺼져 있으면 가득 채워 켜고 true. 이미 켜져 있으면 false.</summary>
	public bool TryBegin()
	{
		if (IsActive)
		{
			return false;
		}

		Value = 1f;
		IsActive = true;
		return true;
	}

	/// <summary>직접 끄거나 다른 이유로 강제로 끌 때(봉인 구역, 사망 등). 꺼져 있으면 아무 일도 없다.</summary>
	public void End()
	{
		IsActive = false;
	}

	/// <summary>매 프레임 부른다. 켜져 있으면 줄고, 바닥나면 꺼진다.</summary>
	public void Tick(float deltaTime)
	{
		if (!IsActive || deltaTime <= 0f)
		{
			return;
		}

		Value -= deltaTime / _drainSeconds;
		if (Value <= 0f)
		{
			Value = 0f;
			IsActive = false;
			OnDepleted?.Invoke();
		}
	}

	/// <summary>가득 채우고 끈다(방 이동, 부활 등).</summary>
	public void Reset()
	{
		Value = 1f;
		IsActive = false;
	}
}
