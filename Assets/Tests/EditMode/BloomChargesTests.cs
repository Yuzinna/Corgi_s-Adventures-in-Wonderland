using NUnit.Framework;

public class BloomChargesTests
{
	[Test]
	public void StartsFull()
	{
		BloomCharges charges = new BloomCharges(3);

		Assert.AreEqual(3, charges.Max);
		Assert.AreEqual(3, charges.Remaining);
		Assert.IsTrue(charges.HasCharge);
		Assert.IsFalse(charges.IsUnlimited);
	}

	[Test]
	public void TryUse_CountsDown_ThenRefuses()
	{
		BloomCharges charges = new BloomCharges(2);

		Assert.IsTrue(charges.TryUse());
		Assert.IsTrue(charges.TryUse());
		Assert.IsFalse(charges.HasCharge);
		Assert.IsFalse(charges.TryUse());
		Assert.AreEqual(0, charges.Remaining);
	}

	[Test]
	public void Zero_IsUnlimited()
	{
		BloomCharges charges = new BloomCharges(BloomCharges.Unlimited);

		for (int i = 0; i < 100; i++)
		{
			Assert.IsTrue(charges.TryUse());
		}

		Assert.IsTrue(charges.IsUnlimited);
		Assert.IsTrue(charges.HasCharge);
	}

	[Test]
	public void NegativeMax_IsTreatedAsUnlimited()
	{
		BloomCharges charges = new BloomCharges(-5);

		Assert.IsTrue(charges.IsUnlimited);
		Assert.IsTrue(charges.TryUse());
	}

	[Test]
	public void NewCheckpoint_Refills()
	{
		BloomCharges charges = new BloomCharges(3);
		charges.TryUse();
		charges.TryUse();

		Assert.IsTrue(charges.TouchCheckpoint("save_a", true));
		Assert.AreEqual(3, charges.Remaining);
	}

	[Test]
	public void SameCheckpoint_RefillsOnlyOnce()
	{
		BloomCharges charges = new BloomCharges(3);
		charges.TryUse();
		charges.TouchCheckpoint("save_a", true);
		charges.TryUse();
		charges.TryUse();

		Assert.IsFalse(charges.TouchCheckpoint("save_a", true));
		Assert.AreEqual(1, charges.Remaining);
	}

	[Test]
	public void CheckpointTouchedWhileFull_DoesNotRefillLater()
	{
		BloomCharges charges = new BloomCharges(3);

		Assert.IsFalse(charges.TouchCheckpoint("save_a", true));   // 가득이라 늘지 않음, 닿음은 기록
		charges.TryUse();

		Assert.IsFalse(charges.TouchCheckpoint("save_a", true));
		Assert.AreEqual(2, charges.Remaining);
	}

	[Test]
	public void RespawnCheckpoint_IsRecordedWithoutRefill()
	{
		// 체크포인트에서 부활하면 가득 찬 채로 시작하고, 그 자리는 "닿음"으로만 기록돼 나중에 돌아와도 차지 않는다.
		BloomCharges charges = new BloomCharges(3);
		Assert.IsFalse(charges.TouchCheckpoint("save_b", false));
		charges.TryUse();

		Assert.IsFalse(charges.TouchCheckpoint("save_b", true));
		Assert.AreEqual(2, charges.Remaining);

		Assert.IsTrue(charges.TouchCheckpoint("save_c", true));
		Assert.AreEqual(3, charges.Remaining);
	}

	[Test]
	public void Checkpoint_DoesNothing_WhenUnlimitedOrEmptyId()
	{
		BloomCharges unlimited = new BloomCharges(BloomCharges.Unlimited);
		Assert.IsFalse(unlimited.TouchCheckpoint("save_a", true));

		BloomCharges limited = new BloomCharges(2);
		limited.TryUse();
		Assert.IsFalse(limited.TouchCheckpoint(null, true));
		Assert.IsFalse(limited.TouchCheckpoint(string.Empty, true));
		Assert.AreEqual(1, limited.Remaining);
	}

	[Test]
	public void Refill_FillsEveryTime_EvenAfterSavingWhileFull()
	{
		// 세이브 포인트 저장(progress.md 3-102장): 가득 찬 채로 먼저 저장해 뒀어도, 같은 곳에서 다시 저장해도 찬다.
		BloomCharges charges = new BloomCharges(3);
		Assert.IsFalse(charges.Refill());   // 가득이라 늘지 않음
		charges.TryUse();
		charges.TryUse();

		Assert.IsTrue(charges.Refill());
		Assert.AreEqual(3, charges.Remaining);

		charges.TryUse();
		Assert.IsTrue(charges.Refill());
		Assert.AreEqual(3, charges.Remaining);
	}

	[Test]
	public void Refill_DoesNothing_WhenUnlimited()
	{
		Assert.IsFalse(new BloomCharges(BloomCharges.Unlimited).Refill());
	}

	[Test]
	public void Resolve_UsesDefault_ForNegative_AndKeepsRoomValueOtherwise()
	{
		Assert.AreEqual(3, BloomCharges.Resolve(BloomCharges.UseDefault, 3));
		Assert.AreEqual(5, BloomCharges.Resolve(5, 3));
		Assert.AreEqual(BloomCharges.Unlimited, BloomCharges.Resolve(0, 3));
		Assert.AreEqual(BloomCharges.Unlimited, BloomCharges.Resolve(-1, -2));
	}
}
