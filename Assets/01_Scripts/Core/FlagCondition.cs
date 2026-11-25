using System;

/// <summary>
/// "이 플래그들이 켜져 있어야 하고, 저 플래그들은 꺼져 있어야 한다"를 판단하는 규칙이다.
/// NpcDialogue의 대사 묶음 조건과 같은 규칙을 엔진과 무관하게 떼어 낸 것이라 테스트할 수 있다.
/// </summary>
public static class FlagCondition
{
	/// <summary>
	/// requires가 전부 켜져 있고 forbids가 하나도 켜져 있지 않으면 true.
	/// 배열이 null이거나 비어 있으면 그 조건은 없는 것이고, 빈 문자열 항목은 무시한다.
	/// </summary>
	public static bool Matches(string[] requires, string[] forbids, Func<string, bool> has)
	{
		if (has == null)
		{
			throw new ArgumentNullException(nameof(has));
		}

		if (requires != null)
		{
			for (int i = 0; i < requires.Length; i++)
			{
				string id = requires[i];
				if (!string.IsNullOrEmpty(id) && !has(id))
				{
					return false;
				}
			}
		}

		if (forbids != null)
		{
			for (int i = 0; i < forbids.Length; i++)
			{
				string id = forbids[i];
				if (!string.IsNullOrEmpty(id) && has(id))
				{
					return false;
				}
			}
		}

		return true;
	}
}
