using System;
using System.Collections.Generic;

/// <summary>플래그를 켜는 쪽인지 읽는 쪽인지. 읽는 쪽에는 requires와 forbids가 모두 들어간다.</summary>
public enum FlagUsageKind
{
	Sets,
	Reads,
}

/// <summary>플래그 하나가 어디서 쓰였다는 기록 한 줄. 출처(Source)는 사람이 읽는 문자열이다(씬/오브젝트 경로 등).</summary>
public readonly struct FlagUsage
{
	public readonly string FlagId;
	public readonly FlagUsageKind Kind;
	public readonly string Source;

	public FlagUsage(string flagId, FlagUsageKind kind, string source)
	{
		FlagId = flagId;
		Kind = kind;
		Source = source;
	}
}

/// <summary>플래그 하나의 사용 현황: 켜는 곳 목록과 읽는 곳 목록.</summary>
public sealed class FlagUsageRow
{
	public readonly string FlagId;
	public readonly List<string> SetBy = new List<string>();
	public readonly List<string> ReadBy = new List<string>();

	public FlagUsageRow(string flagId)
	{
		FlagId = flagId;
	}
}

public enum FlagIssueSeverity
{
	/// <summary>알아 두면 좋은 것(켜기만 하고 읽는 곳이 없음, 선언만 있음).</summary>
	Info,

	/// <summary>고쳐야 할 가능성이 높은 것(오타 후보, 켜는 곳이 없는 조건).</summary>
	Warning,
}

public readonly struct FlagIssue
{
	public readonly FlagIssueSeverity Severity;
	public readonly string FlagId;
	public readonly string Message;

	public FlagIssue(FlagIssueSeverity severity, string flagId, string message)
	{
		Severity = severity;
		FlagId = flagId;
		Message = message;
	}
}

/// <summary>
/// 플래그 사용 기록(<see cref="FlagUsage"/>)을 모아 "켜는 곳이 없는 조건", "오타 후보" 같은 문제를 찾는다.
/// 기록을 모으는 일(씬과 프리팹 훑기)은 에디터의 FlagReport가 하고, 여기는 엔진과 무관한 판단만 한다.
/// </summary>
public static class FlagUsageAnalyzer
{
	// 오타 후보를 알려 줄 때 "이 정도로 비슷하면 같은 것으로 본다"는 글자 수 차이.
	private const int MaxTypoDistance = 2;

	// 너무 짧은 ID는 우연히 비슷해지므로 오타 후보를 찾지 않는다.
	private const int MinLengthForSuggestion = 8;

	/// <summary>
	/// 퍼즐 방 해결 플래그(puzzle_{씬 이름}_solved)처럼 방마다 코드가 만드는 ID인지.
	/// 이런 ID는 FlagIds에 상수로 없어도 정상이다.
	/// </summary>
	public static bool IsDynamicId(string id)
	{
		return !string.IsNullOrEmpty(id)
			&& id.Length > "puzzle__solved".Length
			&& id.StartsWith("puzzle_", StringComparison.Ordinal)
			&& id.EndsWith("_solved", StringComparison.Ordinal);
	}

	/// <summary>ID 규칙 {분류}_{대상}_{상태}를 지키는지: 밑줄로 나눈 조각이 3개 이상이고 비어 있지 않으며 공백이 없다.</summary>
	public static bool IsWellFormed(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return false;
		}

		string[] parts = id.Split('_');
		if (parts.Length < 3)
		{
			return false;
		}

		for (int i = 0; i < parts.Length; i++)
		{
			if (parts[i].Length == 0)
			{
				return false;
			}
		}

		return id.IndexOf(' ') < 0;
	}

	/// <summary>
	/// 기록을 플래그별로 묶는다. 빈 ID와 PersistentId 키("{씬}:{guid}")는 건너뛰고, 같은 출처가 두 번 나오면 한 번만 센다.
	/// 결과는 ID 순서(Ordinal)로 정렬한다.
	/// </summary>
	public static List<FlagUsageRow> Group(IEnumerable<FlagUsage> usages)
	{
		Dictionary<string, FlagUsageRow> rows = new Dictionary<string, FlagUsageRow>(StringComparer.Ordinal);
		if (usages != null)
		{
			foreach (FlagUsage usage in usages)
			{
				string id = usage.FlagId;
				if (string.IsNullOrWhiteSpace(id) || id.IndexOf(':') >= 0)
				{
					continue;
				}

				id = id.Trim();
				if (!rows.TryGetValue(id, out FlagUsageRow row))
				{
					row = new FlagUsageRow(id);
					rows.Add(id, row);
				}

				List<string> list = usage.Kind == FlagUsageKind.Sets ? row.SetBy : row.ReadBy;
				string source = usage.Source ?? string.Empty;
				if (!list.Contains(source))
				{
					list.Add(source);
				}
			}
		}

		List<FlagUsageRow> result = new List<FlagUsageRow>(rows.Values);
		result.Sort((a, b) => string.CompareOrdinal(a.FlagId, b.FlagId));
		return result;
	}

	/// <summary>
	/// 문제 목록을 만든다. knownIds는 FlagIds와 AbilityIds에 선언된 값이다.
	///  - 경고: 읽는 곳은 있는데 켜는 곳이 없음 / 선언된 목록에 없는 값(오타 후보, 비슷한 값을 알려 줌) / ID 규칙 위반
	///  - 정보: 켜기만 하고 읽는 곳이 없음 / 선언은 됐는데 어디에서도 쓰이지 않음
	/// 결과는 경고가 먼저, 그다음 ID 순서다.
	/// </summary>
	public static List<FlagIssue> Analyze(IEnumerable<FlagUsage> usages, IEnumerable<string> knownIds)
	{
		HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
		if (knownIds != null)
		{
			foreach (string id in knownIds)
			{
				if (!string.IsNullOrWhiteSpace(id))
				{
					known.Add(id);
				}
			}
		}

		List<FlagUsageRow> rows = Group(usages);
		HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
		List<FlagIssue> issues = new List<FlagIssue>();

		foreach (FlagUsageRow row in rows)
		{
			used.Add(row.FlagId);

			if (!known.Contains(row.FlagId) && !IsDynamicId(row.FlagId))
			{
				string closest = FindClosest(row.FlagId, known);
				string hint = closest != null ? $" 혹시 '{closest}'?" : string.Empty;
				issues.Add(new FlagIssue(FlagIssueSeverity.Warning, row.FlagId,
					$"FlagIds/AbilityIds에 없는 값이다(오타면 고치고, 새 플래그면 FlagIds에 추가한다).{hint} 쓰는 곳: {Describe(row)}"));
			}

			if (!IsWellFormed(row.FlagId))
			{
				issues.Add(new FlagIssue(FlagIssueSeverity.Warning, row.FlagId,
					$"ID 규칙 {{분류}}_{{대상}}_{{상태}}를 따르지 않는다. 쓰는 곳: {Describe(row)}"));
			}

			if (row.ReadBy.Count > 0 && row.SetBy.Count == 0)
			{
				issues.Add(new FlagIssue(FlagIssueSeverity.Warning, row.FlagId,
					$"읽는 곳은 있는데 켜는 곳이 없다(이 조건은 영원히 만족되지 않을 수 있다). 읽는 곳: {string.Join(", ", row.ReadBy)}"));
			}
			else if (row.SetBy.Count > 0 && row.ReadBy.Count == 0)
			{
				issues.Add(new FlagIssue(FlagIssueSeverity.Info, row.FlagId,
					$"켜기만 하고 읽는 곳이 없다(기록용이면 정상). 켜는 곳: {string.Join(", ", row.SetBy)}"));
			}
		}

		foreach (string id in known)
		{
			if (!used.Contains(id))
			{
				issues.Add(new FlagIssue(FlagIssueSeverity.Info, id, "선언만 있고 어디에서도 쓰이지 않는다."));
			}
		}

		issues.Sort((a, b) =>
		{
			int bySeverity = b.Severity.CompareTo(a.Severity);
			return bySeverity != 0 ? bySeverity : string.CompareOrdinal(a.FlagId, b.FlagId);
		});
		return issues;
	}

	private static string Describe(FlagUsageRow row)
	{
		List<string> all = new List<string>(row.SetBy.Count + row.ReadBy.Count);
		all.AddRange(row.SetBy);
		all.AddRange(row.ReadBy);
		return string.Join(", ", all);
	}

	private static string FindClosest(string id, HashSet<string> known)
	{
		if (id.Length < MinLengthForSuggestion)
		{
			return null;
		}

		string best = null;
		int bestDistance = MaxTypoDistance + 1;
		foreach (string candidate in known)
		{
			// 상한을 bestDistance + 1로 준다. 그래야 "정확히 bestDistance"(동점)와 "그 이상"(상한 값)이 구분된다.
			int distance = EditDistance(id, candidate, bestDistance + 1);
			if (distance < bestDistance || (distance == bestDistance && best != null && string.CompareOrdinal(candidate, best) < 0))
			{
				best = candidate;
				bestDistance = distance;
			}
		}

		return bestDistance <= MaxTypoDistance ? best : null;
	}

	/// <summary>두 문자열의 편집 거리. limit 이상이 확실해지면 일찍 limit를 돌려준다.</summary>
	private static int EditDistance(string a, string b, int limit)
	{
		if (Math.Abs(a.Length - b.Length) >= limit)
		{
			return limit;
		}

		int[] previous = new int[b.Length + 1];
		int[] current = new int[b.Length + 1];
		for (int j = 0; j <= b.Length; j++)
		{
			previous[j] = j;
		}

		for (int i = 1; i <= a.Length; i++)
		{
			current[0] = i;
			int rowMin = current[0];
			for (int j = 1; j <= b.Length; j++)
			{
				int cost = a[i - 1] == b[j - 1] ? 0 : 1;
				current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
				rowMin = Math.Min(rowMin, current[j]);
			}

			if (rowMin >= limit)
			{
				return limit;
			}

			int[] swap = previous;
			previous = current;
			current = swap;
		}

		return Math.Min(previous[b.Length], limit);
	}
}
