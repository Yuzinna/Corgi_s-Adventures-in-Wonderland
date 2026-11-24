using NUnit.Framework;

public class FlagIdsTests
{
	[Test]
	public void PuzzleSolved_UsesCategoryTargetStateFormat()
	{
		Assert.AreEqual("puzzle_Meadow_P01_solved", FlagIds.PuzzleSolved("Meadow_P01"));
	}

	[Test]
	public void PuzzleSolved_DifferentScenes_GiveDifferentIds()
	{
		Assert.AreNotEqual(FlagIds.PuzzleSolved("Meadow_P01"), FlagIds.PuzzleSolved("Meadow_P02"));
	}

	[Test]
	public void PuzzleSolved_CanBeStoredAndReadAsAFlag()
	{
		FlagStore store = new FlagStore();
		string id = FlagIds.PuzzleSolved("Meadow_P03");

		Assert.IsFalse(store.Has(id));
		store.Set(id);
		Assert.IsTrue(store.Has(id));
		Assert.IsFalse(store.Has(FlagIds.PuzzleSolved("Meadow_P04")));
	}
}
