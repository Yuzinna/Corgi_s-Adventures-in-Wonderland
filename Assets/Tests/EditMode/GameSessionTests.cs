using System.IO;
using NUnit.Framework;

/// <summary>M1 완료 기준을 로직 수준에서 재현한다: 먹은 아이템은 저장 후 다시 불러와도 없고, 저장 전에 끄면 다시 나온다.</summary>
public class GameSessionTests
{
	private const string ItemKey = "Meadow_P01:3f2a9c1e";

	private string _tempDir;

	[SetUp]
	public void SetUp()
	{
		_tempDir = Path.Combine(Path.GetTempPath(), "corgi_session_test_" + System.Guid.NewGuid().ToString("N"));
		SaveSystem.RootDirectory = _tempDir;
		GameSession.Reset();
	}

	[TearDown]
	public void TearDown()
	{
		SaveSystem.RootDirectory = null;
		GameSession.Reset();
		if (Directory.Exists(_tempDir))
		{
			Directory.Delete(_tempDir, true);
		}
	}

	[Test]
	public void ItemEaten_ThenSaved_StaysEaten_AfterRestartAndLoad()
	{
		GameFlags.Set(ItemKey);
		Assert.IsTrue(GameSession.SaveAtSavePoint("Meadow_P01", "sp1"));

		GameSession.Reset(); // 게임을 끄고 다시 켠 상태
		Assert.IsFalse(GameFlags.Has(ItemKey));

		Assert.IsTrue(GameSession.LoadFromDisk());
		Assert.IsTrue(GameFlags.Has(ItemKey));
		Assert.AreEqual("Meadow_P01", GameSession.SceneName);
		Assert.AreEqual("sp1", GameSession.SavePointId);
	}

	[Test]
	public void ItemEaten_ButNotSaved_ComesBack_AfterRestartAndLoad()
	{
		Assert.IsTrue(GameSession.SaveAtSavePoint("Meadow_P01", "sp1"));
		GameFlags.Set(ItemKey); // 저장하지 않고 먹음

		GameSession.Reset();
		Assert.IsTrue(GameSession.LoadFromDisk());

		Assert.IsFalse(GameFlags.Has(ItemKey));
	}

	[Test]
	public void Abilities_Inventory_Counters_VisitedRooms_RoundTrip()
	{
		GameSession.Abilities.Add("ability_gravity_flip");
		GameSession.Inventory["key_rusty"] = 2;
		GameSession.Inventory["zero_item"] = 0;
		GameFlags.SetInt("quest_slime_pieces", 3);
		GameSession.VisitedRooms.Add("Meadow_P01");
		GameSession.PlayTime = 99f;

		GameSession.SaveAtSavePoint("Meadow_P02", "sp2");
		GameSession.Reset();
		GameSession.LoadFromDisk();

		Assert.IsTrue(GameSession.Abilities.Contains("ability_gravity_flip"));
		Assert.AreEqual(2, GameSession.Inventory["key_rusty"]);
		Assert.IsFalse(GameSession.Inventory.ContainsKey("zero_item"));
		Assert.AreEqual(3, GameFlags.GetInt("quest_slime_pieces"));
		Assert.IsTrue(GameSession.VisitedRooms.Contains("Meadow_P01"));
		Assert.IsTrue(GameSession.VisitedRooms.Contains("Meadow_P02")); // 저장한 방은 방문한 방으로 기록
		Assert.AreEqual(99f, GameSession.PlayTime);
	}

	[Test]
	public void LoadFromDisk_WithNoSave_ReturnsFalse_AndKeepsMemory()
	{
		GameFlags.Set("keep_me");

		Assert.IsFalse(GameSession.LoadFromDisk());

		Assert.IsTrue(GameFlags.Has("keep_me"));
	}

	[Test]
	public void Apply_ReplacesMemoryInsteadOfMerging()
	{
		GameFlags.Set("stale_flag");
		GameSession.Abilities.Add("stale_ability");

		SaveData data = new SaveData { sceneName = "Hub_Village" };
		data.flags.Add("fresh_flag");
		GameSession.Apply(data);

		Assert.IsFalse(GameFlags.Has("stale_flag"));
		Assert.IsTrue(GameFlags.Has("fresh_flag"));
		Assert.IsFalse(GameSession.Abilities.Contains("stale_ability"));
		Assert.AreEqual("Hub_Village", GameSession.SceneName);
	}

	[Test]
	public void Reset_KeepsFlagSubscribers_AndClearsPendingState()
	{
		int changes = 0;
		System.Action<string> handler = _ => changes++;
		GameFlags.OnChanged += handler;
		try
		{
			GameSession.PendingEntranceId = "west";
			GameSession.IsExploration = true;

			GameSession.Reset();
			GameFlags.Set("after_reset");

			Assert.AreEqual(1, changes);
			Assert.IsNull(GameSession.PendingEntranceId);
			Assert.IsFalse(GameSession.IsExploration);
		}
		finally
		{
			GameFlags.OnChanged -= handler;
		}
	}

	[Test]
	public void LoadedFlags_DoNotRaiseChangeEvents()
	{
		GameFlags.Set("a");
		GameSession.SaveAtSavePoint("Room", "sp");
		GameSession.Reset();

		int changes = 0;
		System.Action<string> handler = _ => changes++;
		GameFlags.OnChanged += handler;
		try
		{
			GameSession.LoadFromDisk();
			Assert.AreEqual(0, changes);
		}
		finally
		{
			GameFlags.OnChanged -= handler;
		}
	}

	[Test]
	public void LastEntrance_IsOnlyUsedInTheSameRoom()
	{
		GameSession.SetLastEntrance("Meadow_C01", "save_a");

		Assert.IsTrue(GameSession.IsLastEntrance("Meadow_C01", "save_a"));
		Assert.IsFalse(GameSession.IsLastEntrance("Meadow_C01", "save_b"));
		Assert.IsFalse(GameSession.IsLastEntrance("Cave_C01", "save_a"));

		Assert.IsTrue(GameSession.TryGetLastEntrance("Meadow_C01", out string id));
		Assert.AreEqual("save_a", id);
		Assert.IsFalse(GameSession.TryGetLastEntrance("Cave_C01", out _));
	}

	[Test]
	public void TryGetLastEntrance_ReturnsFalse_WhenNothingRecorded()
	{
		Assert.IsFalse(GameSession.TryGetLastEntrance("Meadow_C01", out _));
	}

	[Test]
	public void MarkVisited_IgnoresEmptyNames()
	{
		GameSession.MarkVisited("Meadow_C01");
		GameSession.MarkVisited(null);
		GameSession.MarkVisited("");

		Assert.AreEqual(1, GameSession.VisitedRooms.Count);
		Assert.IsTrue(GameSession.VisitedRooms.Contains("Meadow_C01"));
	}

	[Test]
	public void LoadFromDisk_MarksTheSessionAsExploration_AndClearsEntranceState()
	{
		GameSession.SetLastEntrance("Meadow_C01", "save_a");
		GameSession.PendingEntranceId = "west";
		Assert.IsTrue(GameSession.SaveAtSavePoint("Meadow_C01", "sp1"));

		GameSession.Reset();
		Assert.IsFalse(GameSession.IsExploration);

		Assert.IsTrue(GameSession.LoadFromDisk());

		Assert.IsTrue(GameSession.IsExploration, "이어한 세션은 탐험형 경로여야 첫 사망에서 세이브 포인트 부활이 동작한다");
		Assert.IsNull(GameSession.PendingEntranceId);
		Assert.IsFalse(GameSession.TryGetLastEntrance("Meadow_C01", out _));
	}
}
