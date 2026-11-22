using System.Collections.Generic;
using NUnit.Framework;

public class FlagStoreTests
{
	private FlagStore _store;

	[SetUp]
	public void SetUp()
	{
		_store = new FlagStore();
	}

	[Test]
	public void Set_TurnsFlagOn_AndReportsChangeOnlyOnce()
	{
		int changes = 0;
		_store.OnChanged += _ => changes++;

		Assert.IsFalse(_store.Has("door_cave_gate_open"));
		Assert.IsTrue(_store.Set("door_cave_gate_open"));
		Assert.IsFalse(_store.Set("door_cave_gate_open"));

		Assert.IsTrue(_store.Has("door_cave_gate_open"));
		Assert.AreEqual(1, changes);
	}

	[Test]
	public void Clear_TurnsFlagOff_AndReportsChange()
	{
		string changedId = null;
		_store.Set("a");
		_store.OnChanged += id => changedId = id;

		Assert.IsTrue(_store.Clear("a"));
		Assert.IsFalse(_store.Clear("a"));

		Assert.IsFalse(_store.Has("a"));
		Assert.AreEqual("a", changedId);
	}

	[Test]
	public void EmptyOrNullId_IsIgnored()
	{
		Assert.IsFalse(_store.Set(null));
		Assert.IsFalse(_store.Set(string.Empty));
		Assert.IsFalse(_store.Has(null));
		_store.SetInt(null, 5);
		Assert.AreEqual(0, _store.GetInt(null));
		Assert.AreEqual(0, _store.ExportFlags().Count);
		Assert.AreEqual(0, _store.ExportCounters().Count);
	}

	[Test]
	public void Counters_DefaultToZero_AndReportOnlyRealChanges()
	{
		int changes = 0;
		_store.OnChanged += _ => changes++;

		Assert.AreEqual(0, _store.GetInt("quest_slime_pieces"));

		_store.SetInt("quest_slime_pieces", 2);
		_store.SetInt("quest_slime_pieces", 2);
		_store.SetInt("quest_slime_pieces", 3);

		Assert.AreEqual(3, _store.GetInt("quest_slime_pieces"));
		Assert.AreEqual(2, changes);
	}

	[Test]
	public void SetIntToZero_RemovesCounter()
	{
		_store.SetInt("x", 4);
		_store.SetInt("x", 0);

		Assert.AreEqual(0, _store.GetInt("x"));
		Assert.AreEqual(0, _store.ExportCounters().Count);
	}

	[Test]
	public void Export_IsSorted_SoSameStateGivesSameOutput()
	{
		_store.Set("b");
		_store.Set("a");
		_store.Set("c");
		_store.SetInt("n2", 2);
		_store.SetInt("n1", 1);

		CollectionAssert.AreEqual(new[] { "a", "b", "c" }, _store.ExportFlags());

		List<IntFlag> counters = _store.ExportCounters();
		Assert.AreEqual("n1", counters[0].id);
		Assert.AreEqual("n2", counters[1].id);
	}

	[Test]
	public void Import_ReplacesEverything_WithoutEvents_AndSkipsInvalidEntries()
	{
		int changes = 0;
		_store.Set("old");
		_store.SetInt("old_counter", 9);
		_store.OnChanged += _ => changes++;

		_store.Import(
			new[] { "new_a", null, string.Empty, "new_b" },
			new[]
			{
				new IntFlag { id = "kept", value = 3 },
				new IntFlag { id = "zero", value = 0 },
				new IntFlag { id = string.Empty, value = 5 },
				null,
			});

		Assert.IsFalse(_store.Has("old"));
		Assert.AreEqual(0, _store.GetInt("old_counter"));
		Assert.IsTrue(_store.Has("new_a"));
		Assert.IsTrue(_store.Has("new_b"));
		Assert.AreEqual(3, _store.GetInt("kept"));
		Assert.AreEqual(0, _store.GetInt("zero"));
		Assert.AreEqual(2, _store.ExportFlags().Count);
		Assert.AreEqual(1, _store.ExportCounters().Count);
		Assert.AreEqual(0, changes);
	}

	[Test]
	public void Import_WithNullLists_ClearsEverything()
	{
		_store.Set("a");
		_store.SetInt("n", 1);

		_store.Import(null, null);

		Assert.AreEqual(0, _store.ExportFlags().Count);
		Assert.AreEqual(0, _store.ExportCounters().Count);
	}

	[Test]
	public void ClearAll_KeepsSubscribers()
	{
		int changes = 0;
		_store.OnChanged += _ => changes++;
		_store.Set("a");
		_store.ClearAll();

		_store.Set("b");

		Assert.AreEqual(2, changes);
	}
}
