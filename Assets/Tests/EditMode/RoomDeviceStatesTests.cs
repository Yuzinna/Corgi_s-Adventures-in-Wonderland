using NUnit.Framework;

/// <summary>방 장치 기억: 처음 상태와 다를 때만 남고, 처음 상태로 돌아가면 지워지며, 저장 데이터를 거쳐도 남는다.</summary>
public class RoomDeviceStatesTests
{
	[SetUp]
	public void SetUp()
	{
		GameSession.Reset();
	}

	[TearDown]
	public void TearDown()
	{
		GameSession.Reset();
	}

	[Test]
	public void Key_JoinsSceneObjectPathAndType()
	{
		string key = RoomDeviceStates.Key("Meadow_C03", "Puzzle/WoodLever[1]", "PowerSwitch");

		Assert.AreEqual("room:Meadow_C03/Puzzle/WoodLever[1]#PowerSwitch", key);
		Assert.IsTrue(RoomDeviceStates.IsDeviceKey(key));
		Assert.IsFalse(RoomDeviceStates.IsDeviceKey(FlagIds.DoorMeadowLoop1Open));
	}

	[Test]
	public void Record_Changed_IsRemembered()
	{
		string key = RoomDeviceStates.Key("Meadow_C03", "WoodLever (1)", "PowerSwitch");

		Assert.IsFalse(RoomDeviceStates.IsChanged(key));
		RoomDeviceStates.Record(key, true);

		Assert.IsTrue(RoomDeviceStates.IsChanged(key));
	}

	[Test]
	public void Record_BackToStart_ForgetsIt()
	{
		string key = RoomDeviceStates.Key("Meadow_C03", "WoodLever (1)", "PowerSwitch");
		RoomDeviceStates.Record(key, true);

		RoomDeviceStates.Record(key, false);

		Assert.IsFalse(RoomDeviceStates.IsChanged(key));
		CollectionAssert.DoesNotContain(GameSession.Flags.ExportFlags(), key);
	}

	[Test]
	public void Record_SurvivesSaveDataRoundTrip_AndNewGameClearsIt()
	{
		string key = RoomDeviceStates.Key("Cave_C05", "Puzzle/WellLift", "Elevator");
		RoomDeviceStates.Record(key, true);

		FlagStore loaded = new FlagStore();
		loaded.Import(GameSession.Flags.ExportFlags(), GameSession.Flags.ExportCounters());
		Assert.IsTrue(loaded.Has(key));

		GameSession.Reset();
		Assert.IsFalse(RoomDeviceStates.IsChanged(key));
	}
}
