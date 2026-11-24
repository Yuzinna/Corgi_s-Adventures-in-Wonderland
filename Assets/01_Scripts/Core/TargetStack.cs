using System;
using System.Collections.Generic;

/// <summary>
/// "가장 나중에 올린 것이 먼저" 받는 대상 목록. 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// 슬롯 하나에 대상을 덮어쓰면, 나중 대상이 빠질 때 앞선 대상까지 지워진다(대화창이 닫히면서 엔딩 연출의 입력 가로채기까지 지우는 식).
/// 이 목록은 올린 순서를 기억해서, 맨 위 대상이 빠지면 바로 아래 대상이 다시 맨 위가 된다.
/// - 이미 올라와 있는 대상을 다시 올리면 맨 위로 옮긴다(중복되지 않는다).
/// - 올리지 않은 대상을 빼려 해도 아무 일도 일어나지 않는다(다른 대상은 그대로).
/// - 대상이 사라졌는데(파괴 등) 빼지 못한 경우를 위해 isAlive를 받는다. false를 돌려주는 대상은 없는 것으로 본다.
/// </summary>
public sealed class TargetStack<T> where T : class
{
	private readonly List<T> _items = new List<T>();
	private readonly Func<T, bool> _isAlive;

	/// <param name="isAlive">대상이 아직 살아 있는지. null이면 모든 대상이 살아 있다고 본다.</param>
	public TargetStack(Func<T, bool> isAlive = null)
	{
		_isAlive = isAlive;
	}

	/// <summary>올라와 있는 대상 수(사라진 대상은 세지 않는다).</summary>
	public int Count
	{
		get
		{
			RemoveDead();
			return _items.Count;
		}
	}

	/// <summary>가장 나중에 올린(살아 있는) 대상. 없으면 null.</summary>
	public T Top
	{
		get
		{
			RemoveDead();
			return _items.Count > 0 ? _items[_items.Count - 1] : null;
		}
	}

	/// <summary>대상을 맨 위에 올린다. 이미 있었으면 맨 위로 옮기고 false, 새로 올렸으면 true.</summary>
	public bool Push(T item)
	{
		if (item == null)
		{
			throw new ArgumentNullException(nameof(item));
		}

		int index = _items.IndexOf(item);
		bool added = index < 0;
		if (!added)
		{
			_items.RemoveAt(index);
		}

		_items.Add(item);
		return added;
	}

	/// <summary>대상을 뺀다. 올라와 있지 않았으면 false이고 아무것도 바뀌지 않는다.</summary>
	public bool Remove(T item)
	{
		return item != null && _items.Remove(item);
	}

	public bool Contains(T item)
	{
		return item != null && _items.Contains(item);
	}

	private void RemoveDead()
	{
		if (_isAlive == null)
		{
			return;
		}

		for (int i = _items.Count - 1; i >= 0; i--)
		{
			if (!_isAlive(_items[i]))
			{
				_items.RemoveAt(i);
			}
		}
	}
}
