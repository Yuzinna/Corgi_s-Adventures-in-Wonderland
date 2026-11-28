using System.Collections.Generic;
using NUnit.Framework;

public class KeyDoorProgressTests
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
	public void FlagIds_FollowTheCategoryTargetStateRule()
	{
		Assert.AreEqual("item_meadow_gate_key3_collected", FlagIds.KeyDoorKeyCollected("meadow_gate", 3));
		Assert.AreEqual("door_meadow_gate_open", FlagIds.KeyDoorOpen("meadow_gate"));
		Assert.IsTrue(FlagUsageAnalyzer.IsWellFormed(FlagIds.KeyDoorKeyCollected("a", 1)));
		Assert.IsTrue(FlagUsageAnalyzer.IsWellFormed(FlagIds.KeyDoorOpen("a")));
	}

	[TestCase("meadow_gate", true)]
	[TestCase("cave2", true)]
	[TestCase("a", true)]
	[TestCase("", false)]
	[TestCase(null, false)]
	[TestCase("Meadow_Gate", false)]
	[TestCase("meadow gate", false)]
	[TestCase("_meadow", false)]
	[TestCase("meadow_", false)]
	[TestCase("meadow__gate", false)]
	[TestCase("초원", false)]
	public void IsValidDoorId(string id, bool expected)
	{
		Assert.AreEqual(expected, KeyDoorProgress.IsValidDoorId(id));
	}

	[Test]
	public void CountCollected_CountsOnlyNumbersInRange()
	{
		var flags = new HashSet<string>
		{
			FlagIds.KeyDoorKeyCollected("gate", 1),
			FlagIds.KeyDoorKeyCollected("gate", 3),
			FlagIds.KeyDoorKeyCollected("gate", 9), // 범위 밖
			FlagIds.KeyDoorKeyCollected("other", 2), // 다른 문
		};

		Assert.AreEqual(2, KeyDoorProgress.CountCollected("gate", 4, flags.Contains));
		CollectionAssert.AreEqual(new[] { 2, 4 }, KeyDoorProgress.MissingNumbers("gate", 4, flags.Contains));
	}

	[Test]
	public void Collect_SetsKeyFlag_AndOpensOnTheLastKey()
	{
		Assert.IsTrue(KeyDoorProgress.Collect("gate", 2, 3, out int collected, out bool opened));
		Assert.AreEqual(1, collected);
		Assert.IsFalse(opened);
		Assert.IsTrue(GameFlags.Has("item_gate_key2_collected"));
		Assert.IsFalse(GameFlags.Has("door_gate_open"));

		Assert.IsTrue(KeyDoorProgress.Collect("gate", 1, 3, out collected, out opened));
		Assert.AreEqual(2, collected);
		Assert.IsFalse(opened);

		Assert.IsTrue(KeyDoorProgress.Collect("gate", 3, 3, out collected, out opened));
		Assert.AreEqual(3, collected);
		Assert.IsTrue(opened);
		Assert.IsTrue(GameFlags.Has("door_gate_open"));
	}

	[Test]
	public void Collect_SameKeyTwice_DoesNothing()
	{
		KeyDoorProgress.Collect("gate", 1, 1, out _, out bool firstOpened);
		Assert.IsTrue(firstOpened);

		Assert.IsFalse(KeyDoorProgress.Collect("gate", 1, 1, out int collected, out bool opened));
		Assert.AreEqual(1, collected);
		Assert.IsFalse(opened, "이미 열린 문은 다시 열리지 않는다");
	}
}
