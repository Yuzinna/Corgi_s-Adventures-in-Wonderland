using System;

/// <summary>
/// 색 번짐이 꺼지기 직전의 깜빡임 박자. 엔진에 의존하지 않는 순수 계산이라 EditMode 테스트로 검증한다.
///
/// - 남은 시간이 <c>warnSeconds</c> 아래로 내려가면 어두움과 밝음을 번갈아 보인다. 경고 구간에 들어서는 순간 먼저 어두워진다.
/// - 한 박자의 길이는 <c>startInterval</c>에서 <c>endInterval</c>로 직선으로 바뀐다(끝이 가까울수록 빨라진다).
/// - 상태 없이 남은 시간만으로 정하므로, 플레이 중에 게이지 수치를 바꾸거나 경고 구간 안에서 다시 켜도 어긋나지 않는다.
/// </summary>
public static class BloomBlink
{
	private const float MinInterval = 0.02f;

	/// <summary>지금이 어두운 박자인지. 깜빡임이 꺼져 있거나(warnSeconds 0), 남은 시간이 경고 구간 밖이거나 0 이하면 false.</summary>
	public static bool IsDim(float remainingSeconds, float warnSeconds, float startInterval, float endInterval)
	{
		if (warnSeconds <= 0f || remainingSeconds <= 0f || remainingSeconds >= warnSeconds)
		{
			return false;
		}

		float a = Math.Max(MinInterval, startInterval);
		float b = Math.Max(MinInterval, endInterval);
		double beats = Beats(warnSeconds - remainingSeconds, warnSeconds, a, b);
		return ((long)Math.Floor(beats) & 1L) == 0L;
	}

	// 경고 구간에 들어선 뒤 지난 박자 수. 박자 길이가 a + k·t(직선)이므로 1/길이를 0~t로 적분한 값이다.
	private static double Beats(float elapsed, float warnSeconds, float a, float b)
	{
		double k = (b - a) / (double)warnSeconds;
		if (Math.Abs(k) < 1e-6)
		{
			return elapsed / (double)a;
		}

		return Math.Log((a + k * elapsed) / a) / k;
	}
}
