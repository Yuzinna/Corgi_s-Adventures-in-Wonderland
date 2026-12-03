using System;
using System.Collections.Generic;

/// <summary>정수 플래그 한 개(퀘스트 진행도 등). JsonUtility는 Dictionary를 못 쓰므로 목록으로 저장한다.</summary>
[Serializable]
public class IntFlag
{
	public string id;
	public int value;
}

[Serializable]
public class ItemStack
{
	public string id;
	public int count;
}

/// <summary>
/// 디스크에 저장되는 전체 상태(save_{slot}.json). 필드를 추가할 때는 version을 올리고
/// <see cref="SaveSystem"/>에 마이그레이션을 넣는다.
/// </summary>
[Serializable]
public class SaveData
{
	/// <summary>2: roomName을 더했다(1에는 없어 빈 값으로 읽힌다. 메인 메뉴는 이 값과 상관없이 씬 이름으로 지역 이름을 보여 준다).</summary>
	public const int CurrentVersion = 2;

	public int version = CurrentVersion;

	/// <summary>세이브 포인트가 있는 방(씬 이름).</summary>
	public string sceneName;

	/// <summary>부활할 세이브 포인트 ID.</summary>
	public string savePointId;

	/// <summary>세이브 포인트가 있는 방의 이름(RoomInfo.DisplayName). 기록만 하고 화면에는 쓰지 않는다(메인 메뉴의 이어하기 칸은 지역 이름만, progress.md 3-100장). 옛 세이브는 비어 있다.</summary>
	public string roomName;

	public List<string> flags = new List<string>();
	public List<IntFlag> counters = new List<IntFlag>();
	public List<string> abilities = new List<string>();
	public List<ItemStack> inventory = new List<ItemStack>();
	public List<string> visitedRooms = new List<string>();
	public float playTime;
}
