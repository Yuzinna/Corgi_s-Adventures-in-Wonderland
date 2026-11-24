using System;
using System.Collections.Generic;
using NUnit.Framework;

public class TargetStackTests
{
	private sealed class Target
	{
		public readonly string Name;
		public Target(string name) { Name = name; }
	}

	[Test]
	public void StartsEmpty()
	{
		TargetStack<Target> stack = new TargetStack<Target>();

		Assert.IsNull(stack.Top);
		Assert.AreEqual(0, stack.Count);
	}

	[Test]
	public void LatestPushedIsOnTop()
	{
		TargetStack<Target> stack = new TargetStack<Target>();
		Target ending = new Target("ending");
		Target dialogue = new Target("dialogue");

		Assert.IsTrue(stack.Push(ending));
		Assert.IsTrue(stack.Push(dialogue));

		Assert.AreSame(dialogue, stack.Top);
		Assert.AreEqual(2, stack.Count);
	}

	[Test]
	public void RemovingTop_ExposesThePreviousTarget()
	{
		TargetStack<Target> stack = new TargetStack<Target>();
		Target ending = new Target("ending");
		Target dialogue = new Target("dialogue");
		stack.Push(ending);
		stack.Push(dialogue);

		// 대화창이 닫혀도 엔딩 연출은 다시 입력을 받는다.
		Assert.IsTrue(stack.Remove(dialogue));

		Assert.AreSame(ending, stack.Top);
	}

	[Test]
	public void RemovingNonTop_KeepsTheTopAndDropsTheOther()
	{
		TargetStack<Target> stack = new TargetStack<Target>();
		Target first = new Target("first");
		Target second = new Target("second");
		stack.Push(first);
		stack.Push(second);

		Assert.IsTrue(stack.Remove(first));

		Assert.AreSame(second, stack.Top);
		Assert.AreEqual(1, stack.Count);
		Assert.IsFalse(stack.Contains(first));
	}

	[Test]
	public void PushingAnExistingTarget_MovesItToTopWithoutDuplicating()
	{
		TargetStack<Target> stack = new TargetStack<Target>();
		Target a = new Target("a");
		Target b = new Target("b");
		stack.Push(a);
		stack.Push(b);

		Assert.IsFalse(stack.Push(a));

		Assert.AreSame(a, stack.Top);
		Assert.AreEqual(2, stack.Count);

		stack.Remove(a);
		Assert.AreSame(b, stack.Top);
		Assert.AreEqual(1, stack.Count);
	}

	[Test]
	public void RemovingATargetThatWasNotPushed_DoesNothing()
	{
		TargetStack<Target> stack = new TargetStack<Target>();
		Target held = new Target("held");
		stack.Push(held);

		Assert.IsFalse(stack.Remove(new Target("stranger")));

		Assert.AreSame(held, stack.Top);
		Assert.AreEqual(1, stack.Count);
	}

	[Test]
	public void EmptiedStack_HasNoTop_AndCanBeReused()
	{
		TargetStack<Target> stack = new TargetStack<Target>();
		Target a = new Target("a");
		stack.Push(a);
		stack.Remove(a);

		Assert.IsNull(stack.Top);

		Assert.IsTrue(stack.Push(a));
		Assert.AreSame(a, stack.Top);
	}

	[Test]
	public void NullTarget_IsRejected_WhenPushing_AndIgnored_WhenRemoving()
	{
		TargetStack<Target> stack = new TargetStack<Target>();

		Assert.Throws<ArgumentNullException>(() => stack.Push(null));
		Assert.IsFalse(stack.Remove(null));
		Assert.IsFalse(stack.Contains(null));
		Assert.IsNull(stack.Top);
	}

	[Test]
	public void TargetThatIsGone_IsSkipped_AndTheOneBelowTakesOver()
	{
		HashSet<Target> alive = new HashSet<Target>();
		TargetStack<Target> stack = new TargetStack<Target>(t => alive.Contains(t));
		Target below = new Target("below");
		Target top = new Target("top");
		alive.Add(below);
		alive.Add(top);
		stack.Push(below);
		stack.Push(top);

		// 맨 위 대상이 빼지지 못한 채 사라졌다.
		alive.Remove(top);

		Assert.AreSame(below, stack.Top);
		Assert.AreEqual(1, stack.Count);
	}

	[Test]
	public void WhenEveryTargetIsGone_ThereIsNoTop()
	{
		HashSet<Target> alive = new HashSet<Target>();
		TargetStack<Target> stack = new TargetStack<Target>(t => alive.Contains(t));
		Target only = new Target("only");
		alive.Add(only);
		stack.Push(only);

		alive.Remove(only);

		Assert.IsNull(stack.Top);
		Assert.AreEqual(0, stack.Count);
	}
}
