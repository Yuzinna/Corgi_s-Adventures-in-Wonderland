using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이 중의 메모리 상태. 디스크에는 세이브 포인트에서만 쓴다.
/// 게임을 끄면 마지막 세이브 시점으로 돌아간다(동굴이야기 방식).
/// 플레이어 오브젝트가 씬마다 새로 만들어지므로, 능력과 인벤토리는 플레이어가 아니라 여기에 둔다.
/// </summary>
public static class GameSession
{
	public static readonly FlagStore Flags = new FlagStore();

	/// <summary>획득한 능력 ID. (M4에서 PlayerAbilities가 사용)</summary>
	public static readonly HashSet<string> Abilities = new HashSet<string>(StringComparer.Ordinal);

	/// <summary>아이템 ID와 개수. (M5에서 사용)</summary>
	public static readonly Dictionary<string, int> Inventory = new Dictionary<string, int>(StringComparer.Ordinal);

	/// <summary>방문한 방(씬 이름). 지도 UI용.</summary>
	public static readonly HashSet<string> VisitedRooms = new HashSet<string>(StringComparer.Ordinal);

	public static float PlayTime;

	/// <summary>마지막으로 저장하거나 불러온 세이브 포인트의 방과 ID.</summary>
	public static string SceneName;
	public static string SavePointId;

	/// <summary>다음 방에서 플레이어가 나타날 입구 ID. (M2에서 RoomExit이 설정, PlayerSpawner가 소비)</summary>
	public static string PendingEntranceId;

	/// <summary>
	/// 현재 방에 마지막으로 들어온 입구. 죽으면 여기서 부활한다. (PlayerSpawner가 기록)
	/// 씬 이름과 함께 저장해서, 다른 방으로 바뀐 뒤에는 쓰지 않는다.
	/// </summary>
	public static string LastEntranceId;
	public static string LastEntranceScene;

	/// <summary>sceneName 방의 "마지막으로 들어온 입구"를 기록한다. 죽으면 여기서 부활한다.</summary>
	public static void SetLastEntrance(string sceneName, string entranceId)
	{
		LastEntranceScene = sceneName;
		LastEntranceId = entranceId;
	}

	/// <summary>(sceneName, entranceId)가 이미 마지막 입구로 기록돼 있는지.</summary>
	public static bool IsLastEntrance(string sceneName, string entranceId)
	{
		return LastEntranceId == entranceId && LastEntranceScene == sceneName;
	}

	/// <summary>sceneName 방에 기록된 마지막 입구가 있으면 true. 다른 방의 기록이거나 비어 있으면 false(부활에 쓰지 않는다).</summary>
	public static bool TryGetLastEntrance(string sceneName, out string entranceId)
	{
		entranceId = LastEntranceId;
		return !string.IsNullOrEmpty(LastEntranceId) && LastEntranceScene == sceneName;
	}

	/// <summary>방문한 방으로 기록한다(지도 UI용). 빈 이름은 무시한다.</summary>
	public static void MarkVisited(string sceneName)
	{
		if (!string.IsNullOrEmpty(sceneName))
		{
			VisitedRooms.Add(sceneName);
		}
	}

	/// <summary>true면 탐험형 경로, false면 기존 스테이지 선택 경로. 레거시를 M7까지 살려 두기 위한 분기 플래그.</summary>
	public static bool IsExploration;

	// 에디터의 "Enter Play Mode Options"에서 도메인 리로드를 꺼도 플레이를 시작할 때마다 깨끗한 상태로 시작한다.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetOnPlayStart()
	{
		Reset();
	}

	/// <summary>새 게임 상태로 되돌린다. FlagStore 인스턴스와 구독자는 유지된다.</summary>
	public static void Reset()
	{
		Flags.ClearAll();
		Abilities.Clear();
		Inventory.Clear();
		VisitedRooms.Clear();
		PlayTime = 0f;
		SceneName = null;
		SavePointId = null;
		PendingEntranceId = null;
		LastEntranceId = null;
		LastEntranceScene = null;
		IsExploration = false;
	}

	/// <param name="roomName">방의 보이는 이름(메인 메뉴의 이어하기 칸). 비워도 된다.</param>
	public static SaveData CreateSaveData(string sceneName, string savePointId, string roomName = null)
	{
		SaveData data = new SaveData
		{
			sceneName = sceneName,
			savePointId = savePointId,
			roomName = roomName,
			playTime = PlayTime,
			flags = Flags.ExportFlags(),
			counters = Flags.ExportCounters(),
		};

		data.abilities.AddRange(Abilities);
		data.abilities.Sort(StringComparer.Ordinal);

		foreach (KeyValuePair<string, int> pair in Inventory)
		{
			if (pair.Value > 0)
			{
				data.inventory.Add(new ItemStack { id = pair.Key, count = pair.Value });
			}
		}

		data.inventory.Sort((a, b) => string.CompareOrdinal(a.id, b.id));

		data.visitedRooms.AddRange(VisitedRooms);
		data.visitedRooms.Sort(StringComparer.Ordinal);

		return data;
	}

	/// <summary>저장 데이터로 메모리 상태를 통째로 교체한다. 씬을 불러오기 전에 호출해야 한다.</summary>
	public static void Apply(SaveData data)
	{
		if (data == null)
		{
			return;
		}

		Flags.Import(data.flags, data.counters);

		Abilities.Clear();
		if (data.abilities != null)
		{
			foreach (string id in data.abilities)
			{
				if (!string.IsNullOrEmpty(id))
				{
					Abilities.Add(id);
				}
			}
		}

		Inventory.Clear();
		if (data.inventory != null)
		{
			foreach (ItemStack stack in data.inventory)
			{
				if (stack != null && !string.IsNullOrEmpty(stack.id) && stack.count > 0)
				{
					Inventory[stack.id] = stack.count;
				}
			}
		}

		VisitedRooms.Clear();
		if (data.visitedRooms != null)
		{
			foreach (string room in data.visitedRooms)
			{
				if (!string.IsNullOrEmpty(room))
				{
					VisitedRooms.Add(room);
				}
			}
		}

		PlayTime = data.playTime;
		SceneName = data.sceneName;
		SavePointId = data.savePointId;
		PendingEntranceId = null;
		LastEntranceId = null;
		LastEntranceScene = null;

		// 디스크 세이브는 탐험형 세이브 포인트에서만 쓰이므로, 불러온 세션은 탐험형 경로다.
		// (이 값이 꺼져 있으면 이어한 뒤 첫 사망에서 세이브 포인트 부활이 조용히 빠진다.)
		IsExploration = true;
	}

	/// <summary>세이브 포인트에서 현재 상태를 디스크에 쓴다.</summary>
	public static bool SaveAtSavePoint(string sceneName, string savePointId, int slot = SaveSystem.DefaultSlot, string roomName = null)
	{
		SceneName = sceneName;
		SavePointId = savePointId;

		MarkVisited(sceneName);

		bool saved = SaveSystem.Save(CreateSaveData(sceneName, savePointId, roomName), slot);
		if (saved)
		{
			Debug.Log($"[GameSession] Saved at {sceneName}/{savePointId} (slot {slot}).");
		}

		return saved;
	}

	/// <summary>디스크의 세이브를 메모리로 불러온다. 파일이 없거나 깨졌으면 false이고 메모리는 그대로다.</summary>
	public static bool LoadFromDisk(int slot = SaveSystem.DefaultSlot)
	{
		if (!SaveSystem.TryLoad(out SaveData data, slot))
		{
			return false;
		}

		Apply(data);
		return true;
	}
}
