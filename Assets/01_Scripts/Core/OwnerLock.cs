using System;
using System.Collections.Generic;

/// <summary>
/// 여러 호출자가 각자 걸고 각자 푸는 잠금. 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// bool 하나로 잠그면 겹치는 호출자끼리 서로의 잠금을 풀어 버린다(대화창이 닫히면서 연출 중의 잠금까지 풀리는 식).
/// 이 잠금은 "누가 걸었는지"를 기억하고, 하나라도 걸려 있으면 잠겨 있다고 본다.
/// - 같은 호출자가 여러 번 걸어도 한 번으로 친다. 한 번만 풀면 그 호출자의 잠금은 없어진다.
/// - 걸지 않은 호출자가 풀려고 해도 아무 일도 일어나지 않는다(다른 호출자의 잠금은 그대로).
/// - 호출자가 사라졌는데(파괴 등) 풀지 못한 경우를 위해 isAlive를 받는다. false를 돌려주는 호출자의 잠금은 없는 것으로 본다.
/// </summary>
public sealed class OwnerLock
{
	private readonly HashSet<object> _owners = new HashSet<object>();
	private readonly List<object> _scratch = new List<object>();
	private readonly Func<object, bool> _isAlive;

	/// <param name="isAlive">호출자가 아직 살아 있는지. null이면 모든 호출자가 살아 있다고 본다.</param>
	public OwnerLock(Func<object, bool> isAlive = null)
	{
		_isAlive = isAlive;
	}

	/// <summary>걸려 있는 호출자 수(사라진 호출자는 세지 않는다).</summary>
	public int Count
	{
		get
		{
			RemoveDeadOwners();
			return _owners.Count;
		}
	}

	/// <summary>하나라도 걸려 있으면 true.</summary>
	public bool IsLocked
	{
		get
		{
			// 거의 항상 비어 있어서(대화 중에만 걸린다) 매 프레임 읽어도 비용이 없다.
			if (_owners.Count == 0)
			{
				return false;
			}

			RemoveDeadOwners();
			return _owners.Count > 0;
		}
	}

	/// <summary>owner 몫의 잠금을 건다. 이미 걸려 있었으면 false.</summary>
	public bool Acquire(object owner)
	{
		if (owner == null)
		{
			throw new ArgumentNullException(nameof(owner));
		}

		return _owners.Add(owner);
	}

	/// <summary>owner 몫의 잠금을 푼다. 걸려 있지 않았으면 false이고 아무것도 바뀌지 않는다.</summary>
	public bool Release(object owner)
	{
		return owner != null && _owners.Remove(owner);
	}

	/// <summary>owner가 걸어 둔 잠금이 있는지.</summary>
	public bool IsHeldBy(object owner)
	{
		return owner != null && _owners.Contains(owner);
	}

	/// <summary>모든 호출자의 잠금을 한꺼번에 푼다(화면 전환처럼 전부 정리해야 할 때).</summary>
	public void Clear()
	{
		_owners.Clear();
	}

	private void RemoveDeadOwners()
	{
		if (_isAlive == null || _owners.Count == 0)
		{
			return;
		}

		_scratch.Clear();
		foreach (object owner in _owners)
		{
			if (!_isAlive(owner))
			{
				_scratch.Add(owner);
			}
		}

		for (int i = 0; i < _scratch.Count; i++)
		{
			_owners.Remove(_scratch[i]);
		}

		_scratch.Clear();
	}
}
