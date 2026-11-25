using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class FlagUsageAnalyzerTests
{
	private static FlagUsage Set(string id, string source = "setter") => new FlagUsage(id, FlagUsageKind.Sets, source);

	private static FlagUsage Read(string id, string source = "reader") => new FlagUsage(id, FlagUsageKind.Reads, source);

	private static readonly string[] Known = { "area_meadow_restored", "npc_bear_greeted", "door_cave_shortcut_open" };

	private static List<FlagIssue> For(string flagId, List<FlagIssue> issues)
	{
		return issues.Where(i => i.FlagId == flagId).ToList();
	}

	// ---- 형식 판정 ----

	[Test]
	public void IsWellFormed_AcceptsCategoryTargetState()
	{
		Assert.IsTrue(FlagUsageAnalyzer.IsWellFormed("door_cave_shortcut_open"));
		Assert.IsTrue(FlagUsageAnalyzer.IsWellFormed("ability_gravity_flip"));
		Assert.IsTrue(FlagUsageAnalyzer.IsWellFormed("puzzle_Meadow_P01_solved"));
		Assert.IsTrue(FlagUsageAnalyzer.IsWellFormed("puzzle_map2-3_solved"));
	}

	[Test]
	public void IsWellFormed_RejectsMalformed()
	{
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed(null));
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed(""));
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed("solved"));
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed("door_open"));
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed("door__open"));
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed("door_cave_open_"));
		Assert.IsFalse(FlagUsageAnalyzer.IsWellFormed("door cave_open_now"));
	}

	[Test]
	public void IsDynamicId_RecognizesPuzzleSolvedIds()
	{
		Assert.IsTrue(FlagUsageAnalyzer.IsDynamicId(FlagIds.PuzzleSolved("Meadow_P01")));
		Assert.IsFalse(FlagUsageAnalyzer.IsDynamicId("puzzle__solved"));
		Assert.IsFalse(FlagUsageAnalyzer.IsDynamicId("door_cave_gate_open"));
		Assert.IsFalse(FlagUsageAnalyzer.IsDynamicId(null));
	}

	// ---- 묶기 ----

	[Test]
	public void Group_MergesSameFlagAndSplitsSettersFromReaders()
	{
		List<FlagUsageRow> rows = FlagUsageAnalyzer.Group(new[]
		{
			Set("area_meadow_restored", "RiftPlug"),
			Read("area_meadow_restored", "Door A"),
			Read("area_meadow_restored", "Door B"),
		});

		Assert.AreEqual(1, rows.Count);
		CollectionAssert.AreEqual(new[] { "RiftPlug" }, rows[0].SetBy);
		CollectionAssert.AreEqual(new[] { "Door A", "Door B" }, rows[0].ReadBy);
	}

	[Test]
	public void Group_SkipsBlankIdsAndPersistentIdKeys_AndCountsSameSourceOnce()
	{
		List<FlagUsageRow> rows = FlagUsageAnalyzer.Group(new[]
		{
			Read(""),
			Read("   "),
			Read(null),
			Set("Meadow_Ability:0123abcd"),
			Read("npc_bear_greeted", "same"),
			Read("npc_bear_greeted", "same"),
		});

		Assert.AreEqual(1, rows.Count);
		Assert.AreEqual("npc_bear_greeted", rows[0].FlagId);
		Assert.AreEqual(1, rows[0].ReadBy.Count);
	}

	[Test]
	public void Group_SortsById()
	{
		List<FlagUsageRow> rows = FlagUsageAnalyzer.Group(new[] { Set("zz_a_b"), Set("aa_a_b"), Set("mm_a_b") });

		CollectionAssert.AreEqual(new[] { "aa_a_b", "mm_a_b", "zz_a_b" }, rows.Select(r => r.FlagId).ToArray());
	}

	// ---- 분석 ----

	[Test]
	public void KnownFlagWithSetterAndReader_HasNoIssue()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(
			new[] { Set("area_meadow_restored"), Read("area_meadow_restored") }, Known);

		Assert.AreEqual(0, For("area_meadow_restored", issues).Count);
	}

	[Test]
	public void ReaderWithoutSetter_IsWarning()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Read("area_meadow_restored", "Hub seal") }, Known);

		List<FlagIssue> mine = For("area_meadow_restored", issues);
		Assert.AreEqual(1, mine.Count);
		Assert.AreEqual(FlagIssueSeverity.Warning, mine[0].Severity);
		StringAssert.Contains("Hub seal", mine[0].Message);
	}

	[Test]
	public void SetterWithoutReader_IsInfoOnly()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Set("npc_bear_greeted", "Bear") }, Known);

		List<FlagIssue> mine = For("npc_bear_greeted", issues);
		Assert.AreEqual(1, mine.Count);
		Assert.AreEqual(FlagIssueSeverity.Info, mine[0].Severity);
	}

	[Test]
	public void UnknownFlag_IsWarning_WithClosestSuggestion()
	{
		// area_meadow_restored 를 한 글자 틀리게 적었다.
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Read("area_meadow_restord", "Door X") }, Known);

		FlagIssue unknown = For("area_meadow_restord", issues).First(i => i.Message.Contains("FlagIds/AbilityIds에 없는"));
		Assert.AreEqual(FlagIssueSeverity.Warning, unknown.Severity);
		StringAssert.Contains("area_meadow_restored", unknown.Message);
	}

	[Test]
	public void UnknownFlag_Suggestion_IgnoresFarCandidatesThatSortEarlier()
	{
		// 가까운 후보(area_meadow_restored) 뒤에 사전순으로 더 앞서는 먼 후보(ability_color_bloom)가 있어도 가까운 쪽을 추천해야 한다.
		string[] known = { "area_meadow_restored", "ability_color_bloom", "npc_bear_greeted" };

		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Read("area_meadow_restord", "Door X") }, known);

		FlagIssue unknown = For("area_meadow_restord", issues).First(i => i.Message.Contains("FlagIds/AbilityIds에 없는"));
		StringAssert.Contains("'area_meadow_restored'", unknown.Message);
		StringAssert.DoesNotContain("ability_color_bloom", unknown.Message);
	}

	[Test]
	public void UnknownFlag_Suggestion_PrefersClosestAmongSeveralNearCandidates()
	{
		// 입력 area_meadow_restore 에서 area_meadow_restoredx 는 거리 2, area_meadow_restored 는 거리 1이다. 앞에 있는 거리 2가 아니라 거리 1을 고른다.
		string[] known = { "area_meadow_restoredx", "area_meadow_restored" };

		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Read("area_meadow_restore", "Door X") }, known);

		FlagIssue unknown = For("area_meadow_restore", issues).First(i => i.Message.Contains("FlagIds/AbilityIds에 없는"));
		StringAssert.Contains("'area_meadow_restored'", unknown.Message);
	}

	[Test]
	public void UnknownFlag_FarFromEverything_GivesNoSuggestion()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Set("item_totally_different_thing"), Read("item_totally_different_thing") }, Known);

		FlagIssue unknown = For("item_totally_different_thing", issues).Single();
		StringAssert.DoesNotContain("혹시", unknown.Message);
	}

	[Test]
	public void PuzzleSolvedFlag_IsNotReportedAsUnknown()
	{
		string id = FlagIds.PuzzleSolved("Meadow_P01");
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Set(id, "PuzzleRoomLink"), Read(id, "Gate") }, Known);

		Assert.AreEqual(0, For(id, issues).Count);
	}

	[Test]
	public void MalformedFlag_IsWarning()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new[] { Set("solved"), Read("solved") }, new[] { "solved" });

		List<FlagIssue> mine = For("solved", issues);
		Assert.AreEqual(1, mine.Count);
		StringAssert.Contains("ID 규칙", mine[0].Message);
	}

	[Test]
	public void DeclaredButUnusedFlag_IsInfo()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(new FlagUsage[0], Known);

		List<FlagIssue> mine = For("door_cave_shortcut_open", issues);
		Assert.AreEqual(1, mine.Count);
		Assert.AreEqual(FlagIssueSeverity.Info, mine[0].Severity);
		StringAssert.Contains("선언만", mine[0].Message);
	}

	[Test]
	public void Issues_AreSortedWarningsFirstThenById()
	{
		List<FlagIssue> issues = FlagUsageAnalyzer.Analyze(
			new[] { Read("area_meadow_restored"), Set("npc_bear_greeted") }, Known);

		// 경고(area_meadow_restored: 켜는 곳 없음)가 정보(npc_bear_greeted, door_cave_shortcut_open)보다 앞이다.
		Assert.AreEqual(FlagIssueSeverity.Warning, issues[0].Severity);
		Assert.AreEqual("area_meadow_restored", issues[0].FlagId);
		for (int i = 1; i < issues.Count; i++)
		{
			Assert.AreEqual(FlagIssueSeverity.Info, issues[i].Severity);
		}

		CollectionAssert.AreEqual(
			new[] { "door_cave_shortcut_open", "npc_bear_greeted" },
			issues.Skip(1).Select(i => i.FlagId).ToArray());
	}

	[Test]
	public void NullInputs_AreSafe()
	{
		Assert.DoesNotThrow(() => FlagUsageAnalyzer.Analyze(null, null));
		Assert.AreEqual(0, FlagUsageAnalyzer.Group(null).Count);
	}
}
