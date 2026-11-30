using NUnit.Framework;

public class SaveSummaryTests
{
	[Test]
	public void From_ReadsProgressFlags()
	{
		SaveData data = new SaveData { sceneName = "Cave_C03", roomName = "광장", playTime = 4000f };
		data.flags.Add(FlagIds.CompanionSlimeJoined);
		data.flags.Add(FlagIds.AreaMeadowRestored);
		data.flags.Add(FlagIds.AreaPinkMountainRestored);
		data.flags.Add(LostVillagers.RescuedFlags[0]);
		data.flags.Add(LostVillagers.RescuedFlags[2]);

		SaveSummary summary = SaveSummary.From(data);

		Assert.AreEqual("Cave_C03", summary.SceneName);
		Assert.AreEqual("광장", summary.RoomName);
		Assert.AreEqual(4000f, summary.PlayTime);
		Assert.IsTrue(summary.SlimeJoined);
		Assert.IsTrue(summary.MeadowRestored);
		Assert.IsFalse(summary.CaveRestored);
		Assert.IsTrue(summary.PinkMountainRestored);
		Assert.AreEqual(2, summary.RestoredAreaCount);
		Assert.IsFalse(summary.HubColorRestored);
		Assert.IsFalse(summary.FarewellDone);
		Assert.AreEqual(2, summary.VillagersRescued);
	}

	[Test]
	public void From_EmptySave_HasNothing()
	{
		SaveSummary summary = SaveSummary.From(new SaveData { sceneName = "Meadow_Start" });

		Assert.IsNull(summary.RoomName);
		Assert.IsFalse(summary.SlimeJoined);
		Assert.AreEqual(0, summary.RestoredAreaCount);
		Assert.AreEqual(0, summary.VillagersRescued);
	}

	[Test]
	public void From_NullFlagList_DoesNotThrow()
	{
		SaveData data = new SaveData { flags = null };
		Assert.AreEqual(0, SaveSummary.From(data).RestoredAreaCount);
	}

	[TestCase(0f, "1분 미만")]
	[TestCase(59.9f, "1분 미만")]
	[TestCase(60f, "1분")]
	[TestCase(754f, "12분")]
	[TestCase(3600f, "1시간 0분")]
	[TestCase(3900f, "1시간 5분")]
	[TestCase(36000f + 59f * 60f, "10시간 59분")]
	public void FormatPlayTime(float seconds, string expected)
	{
		Assert.AreEqual(expected, SaveSummary.FormatPlayTime(seconds));
	}
}
