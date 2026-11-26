using System;

/// <summary>
/// 색 번짐 파동이 퍼지고 줄어드는 곡선. 엔진에 의존하지 않는 순수 계산이라 EditMode 테스트로 검증한다.
///
/// 퍼질 때는 처음에 빠르게 터지고 끝에서 느려지는 감속 곡선(ease-out)이다: 반경 비율 = 1 - (1 - 진행도)^power.
/// power가 1이면 일정한 속도(직선), 클수록 처음이 빠르고 끝이 느리다.
/// 두 방향 모두 0에서 0, 1에서 1이고 단조 증가한다. 그래서 같은 시간에 늘 직선보다 같거나 멀리 퍼지고(power >= 1),
/// 반경을 기준으로 깨어나는 사물은 직선일 때보다 늦지 않게 깨어난다.
///
/// 줄어들 때는 그 시간 반대다(<see cref="Collapse"/>): 처음에는 천천히 줄다가 끝에서 한꺼번에 빨려 들어간다.
/// 반경 비율 = 1 - 진행도^power. 같은 시간에 늘 직선보다 같거나 크게 남아 있으므로(power >= 1),
/// 반경을 기준으로 꺼지는 사물은 직선일 때보다 일찍 꺼지지 않는다.
/// </summary>
public static class BloomExpansion
{
	/// <summary>power의 하한. 1 미만이면 가속 곡선이 되어 파동이 처음에 느려지므로 막는다.</summary>
	public const float MinPower = 1f;

	/// <summary>진행도(0~1, 시간 비율)에서 반경 비율(0~1)을 구한다.</summary>
	public static float Ease(float progress, float power)
	{
		float t = Clamp01(progress);
		float p = Math.Max(MinPower, power);
		return 1f - (float)Math.Pow(1f - t, p);
	}

	/// <summary>
	/// 반경 비율(0~1)에서 진행도(0~1)를 거꾸로 구한다(<see cref="Ease"/>의 역함수).
	/// 줄어드는 도중에 다시 켜졌을 때 현재 반경에서 이어서 퍼지게 하는 데 쓴다.
	/// </summary>
	public static float Progress(float radiusFraction, float power)
	{
		float x = Clamp01(radiusFraction);
		float p = Math.Max(MinPower, power);
		return 1f - (float)Math.Pow(1f - x, 1f / p);
	}

	/// <summary>
	/// 한 프레임 뒤의 반경 비율. 지금 반경 비율에 해당하는 진행도에서 deltaTime만큼 나아간다.
	/// expandSeconds 안에 0에서 1까지 퍼진다(1을 넘지 않는다).
	/// </summary>
	public static float Advance(float radiusFraction, float deltaTime, float expandSeconds, float power)
	{
		float progress = Progress(radiusFraction, power) + Math.Max(0f, deltaTime) / Math.Max(0.01f, expandSeconds);
		return Ease(progress, power);
	}

	/// <summary>줄어드는 진행도(0~1, 시간 비율)에서 반경 비율(1~0)을 구한다. <see cref="Ease"/>의 시간 반대: Collapse(t) = Ease(1 - t).</summary>
	public static float Collapse(float progress, float power)
	{
		float t = Clamp01(progress);
		float p = Math.Max(MinPower, power);
		return 1f - (float)Math.Pow(t, p);
	}

	/// <summary>반경 비율(0~1)에서 줄어드는 진행도(0~1)를 거꾸로 구한다(<see cref="Collapse"/>의 역함수).</summary>
	public static float CollapseProgress(float radiusFraction, float power)
	{
		float x = Clamp01(radiusFraction);
		float p = Math.Max(MinPower, power);
		return (float)Math.Pow(1f - x, 1f / p);
	}

	/// <summary>
	/// 줄어드는 한 프레임 뒤의 반경 비율. 지금 반경 비율에 해당하는 진행도에서 deltaTime만큼 나아간다.
	/// collapseSeconds 안에 1에서 0까지 줄어든다(0 아래로 내려가지 않는다).
	/// </summary>
	public static float AdvanceCollapse(float radiusFraction, float deltaTime, float collapseSeconds, float power)
	{
		float progress = CollapseProgress(radiusFraction, power) + Math.Max(0f, deltaTime) / Math.Max(0.01f, collapseSeconds);
		return Collapse(progress, power);
	}

	/// <summary>
	/// 파동의 중심이 슬라임 쪽으로 모이는 비율(0~1). 반경이 가득 차 있으면 0(코기 중심), 반경이 0이면 1(슬라임 자리).
	/// 반경이 줄수록 급하게 모이도록 제곱한다. 반경 비율만의 함수라서 퍼질 때와 줄어들 때 같은 값이고, 도중에 방향이 바뀌어도 중심이 튀지 않는다.
	/// </summary>
	public static float GatherWeight(float radiusFraction)
	{
		float away = 1f - Clamp01(radiusFraction);
		return away * away;
	}

	private static float Clamp01(float value)
	{
		return value < 0f ? 0f : (value > 1f ? 1f : value);
	}
}
