using System.IO;
using NUnit.Framework;

public class SaveSystemTests
{
	private string _tempDir;

	[SetUp]
	public void SetUp()
	{
		_tempDir = Path.Combine(Path.GetTempPath(), "corgi_save_test_" + System.Guid.NewGuid().ToString("N"));
		SaveSystem.RootDirectory = _tempDir;
	}

	[TearDown]
	public void TearDown()
	{
		SaveSystem.RootDirectory = null;
		if (Directory.Exists(_tempDir))
		{
			Directory.Delete(_tempDir, true);
		}
	}

	private static SaveData MakeData(string sceneName, params string[] flags)
	{
		SaveData data = new SaveData { sceneName = sceneName, savePointId = "sp1", playTime = 12.5f };
		data.flags.AddRange(flags);
		data.counters.Add(new IntFlag { id = "quest_slime_pieces", value = 2 });
		data.abilities.Add("ability_gravity_flip");
		data.inventory.Add(new ItemStack { id = "key_rusty", count = 1 });
		data.visitedRooms.Add("Meadow_P01");
		return data;
	}

	[Test]
	public void Save_ThenLoad_RoundTripsEveryField()
	{
		Assert.IsTrue(SaveSystem.Save(MakeData("Meadow_P03", "a", "b")));

		Assert.IsTrue(SaveSystem.TryLoad(out SaveData loaded));

		Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
		Assert.AreEqual("Meadow_P03", loaded.sceneName);
		Assert.AreEqual("sp1", loaded.savePointId);
		Assert.AreEqual(12.5f, loaded.playTime);
		CollectionAssert.AreEqual(new[] { "a", "b" }, loaded.flags);
		Assert.AreEqual(1, loaded.counters.Count);
		Assert.AreEqual("quest_slime_pieces", loaded.counters[0].id);
		Assert.AreEqual(2, loaded.counters[0].value);
		CollectionAssert.AreEqual(new[] { "ability_gravity_flip" }, loaded.abilities);
		Assert.AreEqual("key_rusty", loaded.inventory[0].id);
		Assert.AreEqual(1, loaded.inventory[0].count);
		CollectionAssert.AreEqual(new[] { "Meadow_P01" }, loaded.visitedRooms);
	}

	[Test]
	public void Exists_AndLoad_ReturnFalse_WhenNoSaveYet()
	{
		Assert.IsFalse(SaveSystem.Exists());
		Assert.IsFalse(SaveSystem.TryLoad(out SaveData loaded));
		Assert.IsNull(loaded);
	}

	[Test]
	public void Save_Twice_KeepsPreviousSaveAsBackup_AndLeavesNoTempFile()
	{
		SaveSystem.Save(MakeData("first"));
		SaveSystem.Save(MakeData("second"));

		string path = SaveSystem.GetPath();
		Assert.IsTrue(File.Exists(path + ".bak"));
		Assert.IsFalse(File.Exists(path + ".tmp"));

		SaveSystem.TryLoad(out SaveData loaded);
		Assert.AreEqual("second", loaded.sceneName);
	}

	[Test]
	public void CorruptMainFile_FallsBackToBackup()
	{
		SaveSystem.Save(MakeData("first"));
		SaveSystem.Save(MakeData("second"));
		File.WriteAllText(SaveSystem.GetPath(), "{ this is not json");

		Assert.IsTrue(SaveSystem.TryLoad(out SaveData loaded));
		Assert.AreEqual("first", loaded.sceneName);
	}

	[Test]
	public void NewerVersionFile_IsRejected_AndNotReplacedByBackup()
	{
		SaveSystem.Save(MakeData("older"));
		SaveSystem.Save(MakeData("current"));
		File.WriteAllText(SaveSystem.GetPath(), "{\"version\":" + (SaveData.CurrentVersion + 1) + ",\"sceneName\":\"future\"}");

		Assert.IsFalse(SaveSystem.TryLoad(out SaveData loaded));
		Assert.IsNull(loaded);
	}

	[Test]
	public void MissingLists_AreRestoredAsEmpty()
	{
		Directory.CreateDirectory(_tempDir);
		File.WriteAllText(SaveSystem.GetPath(), "{\"version\":1,\"sceneName\":\"x\"}");

		Assert.IsTrue(SaveSystem.TryLoad(out SaveData loaded));

		Assert.AreEqual("x", loaded.sceneName);
		Assert.IsNotNull(loaded.flags);
		Assert.IsNotNull(loaded.counters);
		Assert.IsNotNull(loaded.abilities);
		Assert.IsNotNull(loaded.inventory);
		Assert.IsNotNull(loaded.visitedRooms);
	}

	[Test]
	public void Delete_RemovesMainBackupAndTemp()
	{
		SaveSystem.Save(MakeData("first"));
		SaveSystem.Save(MakeData("second"));

		SaveSystem.Delete();

		Assert.IsFalse(SaveSystem.Exists());
		Assert.IsFalse(SaveSystem.TryLoad(out _));
	}

	[Test]
	public void Slots_AreIndependent()
	{
		SaveSystem.Save(MakeData("slot1"), 1);
		SaveSystem.Save(MakeData("slot2"), 2);

		SaveSystem.TryLoad(out SaveData one, 1);
		SaveSystem.TryLoad(out SaveData two, 2);

		Assert.AreEqual("slot1", one.sceneName);
		Assert.AreEqual("slot2", two.sceneName);
	}
}
