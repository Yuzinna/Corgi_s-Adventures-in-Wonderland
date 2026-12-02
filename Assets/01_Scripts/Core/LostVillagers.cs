using System;
using System.Collections.Generic;

/// <summary>
/// 잃어버린 주민(수집 요소) 목록과 찾은 수. 맵 곳곳의 방에 있는 원래 허브 마을의 주민을 찾아 말을 걸면
/// 고맙다고 하고 마을로 돌아간다(npc_{이름}_rescued 플래그). 마을에 가면 그 주민이 서 있다.
/// 주민을 더하거나 빼면 FlagIds의 상수와 이 목록을 같이 고친다(메뉴 Corgi/Setup Lost Villagers의 표도).
/// </summary>
public static class LostVillagers
{
	/// <summary>주민마다 "찾았다" 플래그. 순서는 허브에 서는 자리 순서와 같다.</summary>
	public static readonly IReadOnlyList<string> RescuedFlags = new[]
	{
		FlagIds.VillagerGhostRescued,
		FlagIds.VillagerSpacemanRescued,
		FlagIds.VillagerPotatoRescued,
		FlagIds.VillagerDuckRescued,
		FlagIds.VillagerRobotRescued,
		FlagIds.VillagerDiceRescued,
		FlagIds.VillagerSockRescued,
		FlagIds.VillagerDinoRescued,
		FlagIds.VillagerCrayonRescued,
		FlagIds.VillagerYarnRescued,
	};

	/// <summary>잃어버린 주민의 전체 수.</summary>
	public static int Total => RescuedFlags.Count;

	/// <summary>찾은 주민 수. has는 플래그가 켜져 있는지 알려 주는 함수(보통 GameFlags.Has).</summary>
	public static int CountRescued(Func<string, bool> has)
	{
		if (has == null)
		{
			throw new ArgumentNullException(nameof(has));
		}

		int count = 0;
		for (int i = 0; i < RescuedFlags.Count; i++)
		{
			if (has(RescuedFlags[i]))
			{
				count++;
			}
		}

		return count;
	}

	/// <summary>지금 게임에서 찾은 주민 수.</summary>
	public static int CountRescued()
	{
		return CountRescued(GameFlags.Has);
	}
}
