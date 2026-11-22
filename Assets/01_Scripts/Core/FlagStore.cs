using System;
using System.Collections.Generic;

/// <summary>
/// 진행 플래그(bool)와 정수 카운터를 담는 순수 C# 저장소.
/// UnityEngine에 의존하지 않아서 EditMode 테스트로 검증할 수 있다.
/// 게임 코드는 이 클래스를 직접 쓰지 않고 <see cref="GameFlags"/>를 통해 접근한다.
/// </summary>
public sealed class FlagStore
{
	private readonly HashSet<string> _flags = new HashSet<string>(StringComparer.Ordinal);
	private readonly Dictionary<string, int> _counters = new Dictionary<string, int>(StringComparer.Ordinal);

	/// <summary>플래그나 카운터 값이 실제로 바뀔 때만 호출된다. 인자는 바뀐 ID.</summary>
	public event Action<string> OnChanged;

	public bool Has(string id)
	{
		return !string.IsNullOrEmpty(id) && _flags.Contains(id);
	}

	/// <returns>새로 켜졌으면 true. 이미 켜져 있거나 ID가 비어 있으면 false.</returns>
	public bool Set(string id)
	{
		if (string.IsNullOrEmpty(id) || !_flags.Add(id))
		{
			return false;
		}

		OnChanged?.Invoke(id);
		return true;
	}

	/// <returns>실제로 꺼졌으면 true.</returns>
	public bool Clear(string id)
	{
		if (string.IsNullOrEmpty(id) || !_flags.Remove(id))
		{
			return false;
		}

		OnChanged?.Invoke(id);
		return true;
	}

	/// <summary>없는 카운터는 0이다.</summary>
	public int GetInt(string id)
	{
		return !string.IsNullOrEmpty(id) && _counters.TryGetValue(id, out int value) ? value : 0;
	}

	/// <summary>0을 대입하면 카운터를 제거한다(저장 파일에 0이 쌓이지 않게 한다).</summary>
	public void SetInt(string id, int value)
	{
		if (string.IsNullOrEmpty(id))
		{
			return;
		}

		if (value == 0)
		{
			if (!_counters.Remove(id))
			{
				return;
			}
		}
		else
		{
			if (_counters.TryGetValue(id, out int current) && current == value)
			{
				return;
			}

			_counters[id] = value;
		}

		OnChanged?.Invoke(id);
	}

	/// <summary>모든 플래그와 카운터를 이벤트 없이 지운다. 구독자는 유지된다.</summary>
	public void ClearAll()
	{
		_flags.Clear();
		_counters.Clear();
	}

	/// <summary>저장용 목록. 정렬해서 내보내므로 같은 상태는 항상 같은 JSON이 된다.</summary>
	public List<string> ExportFlags()
	{
		List<string> list = new List<string>(_flags);
		list.Sort(StringComparer.Ordinal);
		return list;
	}

	public List<IntFlag> ExportCounters()
	{
		List<IntFlag> list = new List<IntFlag>(_counters.Count);
		foreach (KeyValuePair<string, int> pair in _counters)
		{
			list.Add(new IntFlag { id = pair.Key, value = pair.Value });
		}

		list.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
		return list;
	}

	/// <summary>
	/// 저장 데이터로 전체를 교체한다. 이벤트는 발생시키지 않는다(로드는 씬 시작 전에 끝낸다).
	/// null 목록, 빈 ID, 0 카운터는 무시한다.
	/// </summary>
	public void Import(IEnumerable<string> flags, IEnumerable<IntFlag> counters)
	{
		ClearAll();

		if (flags != null)
		{
			foreach (string id in flags)
			{
				if (!string.IsNullOrEmpty(id))
				{
					_flags.Add(id);
				}
			}
		}

		if (counters != null)
		{
			foreach (IntFlag counter in counters)
			{
				if (counter != null && !string.IsNullOrEmpty(counter.id) && counter.value != 0)
				{
					_counters[counter.id] = counter.value;
				}
			}
		}
	}
}
