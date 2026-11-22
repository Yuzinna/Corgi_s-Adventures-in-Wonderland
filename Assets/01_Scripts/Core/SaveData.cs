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
	public const int CurrentVersion = 1;

	public int version = CurrentVersion;

	/// <summary>세이브 포인트가 있는 방(씬 이름).</summary>
	public string sceneName;

	/// <summary>부활할 세이브 포인트 ID.</summary>
	public string savePointId;

	public List<string> flags = new List<string>();
	public List<IntFlag> counters = new List<IntFlag>();
	public List<string> abilities = new List<string>();
	public List<ItemStack> inventory = new List<ItemStack>();
	public List<string> visitedRooms = new List<string>();
	public float playTime;
}
