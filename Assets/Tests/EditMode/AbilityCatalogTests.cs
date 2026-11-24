using NUnit.Framework;

public class AbilityCatalogTests
{
	[Test]
	public void DisplayName_KnownAbilities_ReturnTheirNames()
	{
		Assert.AreEqual("거꾸로 발바닥", AbilityCatalog.DisplayName(AbilityIds.GravityFlip));
		Assert.AreEqual("색 번짐", AbilityCatalog.DisplayName(AbilityIds.ColorBloom));
	}

	[Test]
	public void DisplayName_UnknownAbility_ReturnsTheIdItself()
	{
		Assert.AreEqual("ability_unknown", AbilityCatalog.DisplayName("ability_unknown"));
	}

	[Test]
	public void Hint_IsDifferentPerAbility()
	{
		string flip = AbilityCatalog.Hint(AbilityIds.GravityFlip);
		string bloom = AbilityCatalog.Hint(AbilityIds.ColorBloom);

		Assert.IsNotEmpty(flip);
		Assert.IsNotEmpty(bloom);
		Assert.AreNotEqual(flip, bloom);
	}

	[Test]
	public void Hint_UnknownAbility_ReturnsEmpty()
	{
		Assert.AreEqual(string.Empty, AbilityCatalog.Hint("ability_unknown"));
	}
}
