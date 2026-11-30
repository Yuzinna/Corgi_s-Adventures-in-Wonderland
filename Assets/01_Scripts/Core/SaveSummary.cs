using System;
using System.Collections.Generic;

/// <summary>
/// 메인 메뉴의 이어하기 칸과 배경(되찾은 지역에 색이 돌아온 모습)에 쓰는 세이브 요약(progress.md 3-85장).
/// 세이브를 읽기만 하고 메모리 상태(GameSession)는 바꾸지 않는다.
/// </summary>
public sealed class SaveSummary
{
	public string SceneName { get; private set; }

	/// <summary>세이브 포인트가 있는 방의 보이는 이름. 옛 세이브(버전 1)는 비어 있다.</summary>
	public string RoomName { get; private set; }

	public float PlayTime { get; private set; }

	public bool SlimeJoined { get; private set; }
	public bool MeadowRestored { get; private set; }
	public bool CaveRestored { get; private set; }
	public bool PinkMountainRestored { get; private set; }

	/// <summary>세 지역을 되찾고 허브 전체에 색이 돌아왔는지(3-84장).</summary>
	public bool HubColorRestored { get; private set; }

	/// <summary>마을 사람들과 마지막 인사를 마쳤는지(3-84장).</summary>
	public bool FarewellDone { get; private set; }

	public int VillagersRescued { get; private set; }

	public int RestoredAreaCount => (MeadowRestored ? 1 : 0) + (CaveRestored ? 1 : 0) + (PinkMountainRestored ? 1 : 0);

	public static SaveSummary From(SaveData data)
	{
		if (data == null)
		{
			throw new ArgumentNullException(nameof(data));
		}

		HashSet<string> flags = new HashSet<string>(data.flags ?? new List<string>(), StringComparer.Ordinal);
		return new SaveSummary
		{
			SceneName = data.sceneName,
			RoomName = data.roomName,
			PlayTime = data.playTime,
			SlimeJoined = flags.Contains(FlagIds.CompanionSlimeJoined),
			MeadowRestored = flags.Contains(FlagIds.AreaMeadowRestored),
			CaveRestored = flags.Contains(FlagIds.AreaCaveRestored),
			PinkMountainRestored = flags.Contains(FlagIds.AreaPinkMountainRestored),
			HubColorRestored = flags.Contains(FlagIds.HubColorRestored),
			FarewellDone = flags.Contains(FlagIds.HubFarewellDone),
			VillagersRescued = LostVillagers.CountRescued(flags.Contains),
		};
	}

	/// <summary>플레이 시간을 "1시간 5분", "12분", "1분 미만"처럼 쓴다.</summary>
	public static string FormatPlayTime(float seconds)
	{
		if (float.IsNaN(seconds) || seconds < 60f)
		{
			return "1분 미만";
		}

		long totalMinutes = (long)(seconds / 60f);
		long hours = totalMinutes / 60;
		long minutes = totalMinutes % 60;
		return hours > 0 ? $"{hours}시간 {minutes}분" : $"{minutes}분";
	}
}
