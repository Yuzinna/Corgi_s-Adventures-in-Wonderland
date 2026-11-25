using System;
using System.Collections.Generic;
using NUnit.Framework;

public class FlagConditionTests
{
	private static Func<string, bool> Has(params string[] on)
	{
		HashSet<string> set = new HashSet<string>(on);
		return set.Contains;
	}

	[Test]
	public void NoConditions_AlwaysMatches()
	{
		Assert.IsTrue(FlagCondition.Matches(null, null, Has()));
		Assert.IsTrue(FlagCondition.Matches(new string[0], new string[0], Has()));
	}

	[Test]
	public void Requires_AllOn_Matches()
	{
		Assert.IsTrue(FlagCondition.Matches(new[] { "a_b_c", "d_e_f" }, null, Has("a_b_c", "d_e_f", "x_y_z")));
	}

	[Test]
	public void Requires_OneMissing_DoesNotMatch()
	{
		Assert.IsFalse(FlagCondition.Matches(new[] { "a_b_c", "d_e_f" }, null, Has("a_b_c")));
	}

	[Test]
	public void Forbids_OneOn_DoesNotMatch()
	{
		Assert.IsFalse(FlagCondition.Matches(null, new[] { "a_b_c", "d_e_f" }, Has("d_e_f")));
	}

	[Test]
	public void Forbids_NoneOn_Matches()
	{
		Assert.IsTrue(FlagCondition.Matches(null, new[] { "a_b_c", "d_e_f" }, Has("x_y_z")));
	}

	[Test]
	public void RequiresAndForbids_BothMustHold()
	{
		string[] requires = { "a_b_c" };
		string[] forbids = { "d_e_f" };

		Assert.IsTrue(FlagCondition.Matches(requires, forbids, Has("a_b_c")));
		Assert.IsFalse(FlagCondition.Matches(requires, forbids, Has("a_b_c", "d_e_f")));
		Assert.IsFalse(FlagCondition.Matches(requires, forbids, Has()));
	}

	[Test]
	public void EmptyAndNullEntries_AreIgnored()
	{
		string[] requires = { "", null, "a_b_c" };
		string[] forbids = { null, "" };

		Assert.IsTrue(FlagCondition.Matches(requires, forbids, Has("a_b_c")));
		Assert.IsFalse(FlagCondition.Matches(requires, forbids, Has()));
	}

	[Test]
	public void NullHasFunction_Throws()
	{
		Assert.Throws<ArgumentNullException>(() => FlagCondition.Matches(null, null, null));
	}

	[Test]
	public void Matches_AgreesWithFlagStore()
	{
		FlagStore store = new FlagStore();
		string[] requires = { "a_b_c" };
		string[] forbids = { "d_e_f" };

		Assert.IsFalse(FlagCondition.Matches(requires, forbids, store.Has));
		store.Set("a_b_c");
		Assert.IsTrue(FlagCondition.Matches(requires, forbids, store.Has));
		store.Set("d_e_f");
		Assert.IsFalse(FlagCondition.Matches(requires, forbids, store.Has));
	}
}
