#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;

/// <summary>
/// 에디터에서 쓰는 "선언된 플래그 ID" 목록이다. FlagIds와 AbilityIds에 const로 적힌 값을 리플렉션으로 모은다.
/// 새 플래그를 FlagIds에 const로 추가하면 인스펙터 드롭다운과 플래그 보고서에 자동으로 따라온다.
/// </summary>
public static class FlagIdCatalog
{
	public readonly struct Entry
	{
		/// <summary>선언한 클래스 이름(FlagIds 또는 AbilityIds). 드롭다운의 하위 메뉴 이름이다.</summary>
		public readonly string Group;

		/// <summary>const 이름(예: AreaMeadowRestored).</summary>
		public readonly string Name;

		/// <summary>실제 플래그 ID 값(예: area_meadow_restored).</summary>
		public readonly string Value;

		public Entry(string group, string name, string value)
		{
			Group = group;
			Name = name;
			Value = value;
		}
	}

	private static List<Entry> _entries;
	private static HashSet<string> _values;
	private static Dictionary<string, string> _groupByValue;

	/// <summary>선언 순서대로의 목록.</summary>
	public static IReadOnlyList<Entry> Entries
	{
		get
		{
			Ensure();
			return _entries;
		}
	}

	/// <summary>선언된 값만 모은 목록(FlagUsageAnalyzer에 넘기는 knownIds).</summary>
	public static List<string> Values()
	{
		Ensure();
		List<string> result = new List<string>(_entries.Count);
		for (int i = 0; i < _entries.Count; i++)
		{
			result.Add(_entries[i].Value);
		}

		return result;
	}

	/// <summary>선언된 값이거나 퍼즐 방 해결 플래그(puzzle_*_solved) 같은 동적 ID면 true. 빈 값은 false.</summary>
	public static bool IsKnown(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}

		Ensure();
		return _values.Contains(value) || FlagUsageAnalyzer.IsDynamicId(value);
	}

	/// <summary>값을 선언한 클래스 이름(FlagIds, AbilityIds). 선언이 없으면 null.</summary>
	public static string GroupOf(string value)
	{
		Ensure();
		return value != null && _groupByValue.TryGetValue(value, out string group) ? group : null;
	}

	/// <summary>const 이름으로 값을 찾는다(코드에서 FlagIds.X로 쓴 것을 값으로 바꿀 때). 없으면 null.</summary>
	public static string ValueOf(string group, string name)
	{
		Ensure();
		for (int i = 0; i < _entries.Count; i++)
		{
			if (_entries[i].Group == group && _entries[i].Name == name)
			{
				return _entries[i].Value;
			}
		}

		return null;
	}

	private static void Ensure()
	{
		if (_entries != null)
		{
			return;
		}

		_entries = new List<Entry>();
		_values = new HashSet<string>(StringComparer.Ordinal);
		_groupByValue = new Dictionary<string, string>(StringComparer.Ordinal);

		Collect(typeof(FlagIds));
		Collect(typeof(AbilityIds));
	}

	private static void Collect(Type type)
	{
		FieldInfo[] fields = type.GetFields(BindingFlags.Public | BindingFlags.Static);
		for (int i = 0; i < fields.Length; i++)
		{
			FieldInfo field = fields[i];
			if (!field.IsLiteral || field.IsInitOnly || field.FieldType != typeof(string))
			{
				continue;
			}

			string value = field.GetRawConstantValue() as string;
			if (string.IsNullOrEmpty(value))
			{
				continue;
			}

			_entries.Add(new Entry(type.Name, field.Name, value));
			if (_values.Add(value))
			{
				_groupByValue[value] = type.Name;
			}
		}
	}
}
#endif
