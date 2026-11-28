using NUnit.Framework;

public class BloomBlinkTests
{
	[Test]
	public void NotDim_OutsideWarning_OrWhenDisabled()
	{
		Assert.IsFalse(BloomBlink.IsDim(2f, 1f, 0.2f, 0.2f));      // 아직 경고 전
		Assert.IsFalse(BloomBlink.IsDim(1f, 1f, 0.2f, 0.2f));      // 경계
		Assert.IsFalse(BloomBlink.IsDim(0f, 1f, 0.2f, 0.2f));      // 다 씀
		Assert.IsFalse(BloomBlink.IsDim(0.5f, 0f, 0.2f, 0.2f));    // 깜빡임 끔
	}

	[Test]
	public void DimsFirst_WhenWarningStarts()
	{
		Assert.IsTrue(BloomBlink.IsDim(0.999f, 1f, 0.2f, 0.05f));
	}

	[Test]
	public void ConstantInterval_Alternates()
	{
		// 박자 0.2초: 0~0.2 어두움, 0.2~0.4 밝음, 0.4~0.6 어두움, 0.6~0.8 밝음
		Assert.IsTrue(BloomBlink.IsDim(0.9f, 1f, 0.2f, 0.2f));
		Assert.IsFalse(BloomBlink.IsDim(0.7f, 1f, 0.2f, 0.2f));
		Assert.IsTrue(BloomBlink.IsDim(0.5f, 1f, 0.2f, 0.2f));
		Assert.IsFalse(BloomBlink.IsDim(0.3f, 1f, 0.2f, 0.2f));
	}

	[Test]
	public void SpeedsUp_TowardsTheEnd()
	{
		int firstHalf = CountChanges(1f, 0.5f);
		int secondHalf = CountChanges(0.5f, 0f);

		Assert.Greater(secondHalf, firstHalf);
		Assert.Greater(firstHalf, 0);
	}

	[Test]
	public void ShortWarning_StillDimsFirst_AndUsesTheWholeWindow()
	{
		// 경고 0.5초, 박자 0.1초: 시작 어두움, 0.15초 지점은 밝음
		Assert.IsTrue(BloomBlink.IsDim(0.45f, 0.5f, 0.1f, 0.1f));
		Assert.IsFalse(BloomBlink.IsDim(0.35f, 0.5f, 0.1f, 0.1f));
	}

	// 남은 시간 from → to 구간에서 어두움/밝음이 바뀐 횟수(박자 0.18 → 0.06, 경고 1초).
	private static int CountChanges(float from, float to)
	{
		int changes = 0;
		bool previous = BloomBlink.IsDim(from - 0.0005f, 1f, 0.18f, 0.06f);
		for (float remaining = from - 0.001f; remaining > to + 0.0005f; remaining -= 0.001f)
		{
			bool dim = BloomBlink.IsDim(remaining, 1f, 0.18f, 0.06f);
			if (dim != previous)
			{
				changes++;
			}

			previous = dim;
		}

		return changes;
	}
}
