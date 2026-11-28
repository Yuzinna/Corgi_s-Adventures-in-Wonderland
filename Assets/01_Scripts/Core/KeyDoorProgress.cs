using System;
using System.Collections.Generic;

/// <summary>
/// 열쇠 문의 진행 계산(엔진과 무관). 열쇠 문 하나에 열쇠가 keyCount개 있고, 열쇠마다 번호(1부터)가 있다.
/// 열쇠를 얻으면 item_{문 ID}_key{번호}_collected가 켜지고, 모두 모으면 door_{문 ID}_open이 켜진다(<see cref="FlagIds"/>).
/// 열쇠는 챕터의 여러 방에 흩어져 있어서 문은 플래그만 보고 몇 개가 모였는지 센다.
/// </summary>
public static class KeyDoorProgress
{
	/// <summary>문 ID 규칙: 영어 소문자, 숫자, 밑줄만. 비어 있거나 밑줄로 시작, 끝나거나 밑줄이 겹치면 안 된다. 예) meadow_gate, cave_vault2</summary>
	public static bool IsValidDoorId(string id)
	{
		if (string.IsNullOrEmpty(id) || id[0] == '_' || id[id.Length - 1] == '_' || id.Contains("__"))
		{
			return false;
		}

		for (int i = 0; i < id.Length; i++)
		{
			char c = id[i];
			bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
			if (!ok)
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>모은 열쇠 수. has는 플래그가 켜져 있는지 알려 주는 함수(보통 GameFlags.Has).</summary>
	public static int CountCollected(string doorId, int keyCount, Func<string, bool> has)
	{
		if (has == null)
		{
			throw new ArgumentNullException(nameof(has));
		}

		int count = 0;
		for (int number = 1; number <= keyCount; number++)
		{
			if (has(FlagIds.KeyDoorKeyCollected(doorId, number)))
			{
				count++;
			}
		}

		return count;
	}

	/// <summary>지금 게임에서 모은 열쇠 수.</summary>
	public static int CountCollected(string doorId, int keyCount)
	{
		return CountCollected(doorId, keyCount, GameFlags.Has);
	}

	/// <summary>아직 못 모은 열쇠 번호(작은 번호부터).</summary>
	public static List<int> MissingNumbers(string doorId, int keyCount, Func<string, bool> has)
	{
		if (has == null)
		{
			throw new ArgumentNullException(nameof(has));
		}

		var missing = new List<int>();
		for (int number = 1; number <= keyCount; number++)
		{
			if (!has(FlagIds.KeyDoorKeyCollected(doorId, number)))
			{
				missing.Add(number);
			}
		}

		return missing;
	}

	/// <summary>
	/// 열쇠를 하나 얻는다: 열쇠 플래그를 켜고, 이것으로 모두 모였으면 문 열림 플래그도 켠다.
	/// 이미 얻은 열쇠면 아무것도 하지 않고 false. opened는 이번에 문이 열렸는지, collected는 얻은 뒤의 개수다.
	/// </summary>
	public static bool Collect(string doorId, int number, int keyCount, out int collected, out bool opened)
	{
		opened = false;
		string flag = FlagIds.KeyDoorKeyCollected(doorId, number);
		if (GameFlags.Has(flag))
		{
			collected = CountCollected(doorId, keyCount);
			return false;
		}

		GameFlags.Set(flag);
		collected = CountCollected(doorId, keyCount);
		string openFlag = FlagIds.KeyDoorOpen(doorId);
		if (collected >= keyCount && !GameFlags.Has(openFlag))
		{
			GameFlags.Set(openFlag);
			opened = true;
		}

		return true;
	}
}
