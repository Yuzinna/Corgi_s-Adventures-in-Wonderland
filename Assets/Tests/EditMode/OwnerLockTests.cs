using System;
using System.Collections.Generic;
using NUnit.Framework;

public class OwnerLockTests
{
	[Test]
	public void StartsUnlocked()
	{
		OwnerLock gate = new OwnerLock();

		Assert.IsFalse(gate.IsLocked);
		Assert.AreEqual(0, gate.Count);
	}

	[Test]
	public void AcquireLocks_ReleaseUnlocks()
	{
		OwnerLock gate = new OwnerLock();
		object dialogue = new object();

		Assert.IsTrue(gate.Acquire(dialogue));
		Assert.IsTrue(gate.IsLocked);
		Assert.IsTrue(gate.IsHeldBy(dialogue));

		Assert.IsTrue(gate.Release(dialogue));
		Assert.IsFalse(gate.IsLocked);
		Assert.IsFalse(gate.IsHeldBy(dialogue));
	}

	[Test]
	public void StaysLocked_UntilEveryOwnerReleases()
	{
		OwnerLock gate = new OwnerLock();
		object scene = new object();
		object dialogue = new object();

		gate.Acquire(scene);
		gate.Acquire(dialogue);
		Assert.AreEqual(2, gate.Count);

		// 대화창이 닫혀도 연출이 건 잠금은 그대로다.
		gate.Release(dialogue);
		Assert.IsTrue(gate.IsLocked);

		gate.Release(scene);
		Assert.IsFalse(gate.IsLocked);
	}

	[Test]
	public void SameOwnerAcquiringTwice_CountsOnce()
	{
		OwnerLock gate = new OwnerLock();
		object owner = new object();

		Assert.IsTrue(gate.Acquire(owner));
		Assert.IsFalse(gate.Acquire(owner));
		Assert.AreEqual(1, gate.Count);

		gate.Release(owner);
		Assert.IsFalse(gate.IsLocked);
	}

	[Test]
	public void ReleasingWithoutHolding_DoesNothing()
	{
		OwnerLock gate = new OwnerLock();
		object holder = new object();
		object stranger = new object();
		gate.Acquire(holder);

		Assert.IsFalse(gate.Release(stranger));

		Assert.IsTrue(gate.IsLocked);
		Assert.IsTrue(gate.IsHeldBy(holder));
	}

	[Test]
	public void CanAcquireAgain_AfterRelease()
	{
		OwnerLock gate = new OwnerLock();
		object owner = new object();

		gate.Acquire(owner);
		gate.Release(owner);

		Assert.IsTrue(gate.Acquire(owner));
		Assert.IsTrue(gate.IsLocked);
	}

	[Test]
	public void NullOwner_IsRejected_WhenAcquiring_AndIgnored_WhenReleasing()
	{
		OwnerLock gate = new OwnerLock();

		Assert.Throws<ArgumentNullException>(() => gate.Acquire(null));
		Assert.IsFalse(gate.Release(null));
		Assert.IsFalse(gate.IsHeldBy(null));
		Assert.IsFalse(gate.IsLocked);
	}

	[Test]
	public void Clear_ReleasesEveryOwner_AndAllowsReacquiring()
	{
		OwnerLock gate = new OwnerLock();
		object a = new object();
		object b = new object();
		gate.Acquire(a);
		gate.Acquire(b);

		gate.Clear();

		Assert.IsFalse(gate.IsLocked);
		Assert.AreEqual(0, gate.Count);
		Assert.IsFalse(gate.IsHeldBy(a));
		Assert.IsTrue(gate.Acquire(a));
	}

	[Test]
	public void OwnerThatIsGone_NoLongerHoldsTheLock()
	{
		HashSet<object> alive = new HashSet<object>();
		OwnerLock gate = new OwnerLock(owner => alive.Contains(owner));
		object scene = new object();
		alive.Add(scene);
		gate.Acquire(scene);
		Assert.IsTrue(gate.IsLocked);

		// 연출이 풀지 못한 채 사라졌다.
		alive.Remove(scene);

		Assert.IsFalse(gate.IsLocked);
		Assert.AreEqual(0, gate.Count);
	}

	[Test]
	public void OwnerThatIsGone_DoesNotReleaseOthers()
	{
		HashSet<object> alive = new HashSet<object>();
		OwnerLock gate = new OwnerLock(owner => alive.Contains(owner));
		object gone = new object();
		object stays = new object();
		alive.Add(gone);
		alive.Add(stays);
		gate.Acquire(gone);
		gate.Acquire(stays);

		alive.Remove(gone);

		Assert.IsTrue(gate.IsLocked);
		Assert.AreEqual(1, gate.Count);
		Assert.IsTrue(gate.IsHeldBy(stays));
	}
}
