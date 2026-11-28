using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class LostVillagersTests
{
	[Test]
	public void Total_IsTen()
	{
		Assert.AreEqual(10, LostVillagers.Total);
	}

	[Test]
	public void RescuedFlags_AreUniqueAndFollowTheNpcRescuedFormat()
	{
		HashSet<string> seen = new HashSet<string>();
		foreach (string id in LostVillagers.RescuedFlags)
		{
			StringAssert.IsMatch("^npc_[a-z]+_rescued$", id);
			Assert.IsTrue(seen.Add(id), "중복: " + id);
		}
	}

	[Test]
	public void RescuedFlags_AreAllDeclaredInFlagIds()
	{
		HashSet<string> declared = new HashSet<string>();
		foreach (FieldInfo field in typeof(FlagIds).GetFields(BindingFlags.Public | BindingFlags.Static))
		{
			if (field.IsLiteral && field.FieldType == typeof(string))
			{
				declared.Add((string)field.GetRawConstantValue());
			}
		}

		foreach (string id in LostVillagers.RescuedFlags)
		{
			Assert.IsTrue(declared.Contains(id), "FlagIds에 없음: " + id);
		}
	}

	[Test]
	public void CountRescued_CountsOnlyTheVillagerFlagsThatAreSet()
	{
		FlagStore store = new FlagStore();
		Assert.AreEqual(0, LostVillagers.CountRescued(store.Has));

		store.Set(FlagIds.VillagerDuckRescued);
		store.Set(FlagIds.VillagerYarnRescued);
		store.Set(FlagIds.AreaMeadowRestored); // 주민이 아닌 플래그는 세지 않는다
		Assert.AreEqual(2, LostVillagers.CountRescued(store.Has));
	}

	[Test]
	public void CountRescued_AllSet_EqualsTotal()
	{
		Assert.AreEqual(LostVillagers.Total, LostVillagers.CountRescued(_ => true));
	}

	[Test]
	public void CountRescued_NullLookup_Throws()
	{
		Assert.Throws<ArgumentNullException>(() => LostVillagers.CountRescued(null));
	}
}
