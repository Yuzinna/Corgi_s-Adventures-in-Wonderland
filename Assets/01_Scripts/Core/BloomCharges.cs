using System;
using System.Collections.Generic;

/// <summary>
/// 한 방에서 색 번짐을 켤 수 있는 남은 횟수. 엔진에 의존하지 않는 순수 로직이라 EditMode 테스트로 검증한다.
///
/// - 횟수는 방마다 정한다(RoomInfo, 비워 두면 AbilityTuning의 기본값). <see cref="Max"/>가 0이면 무제한이다.
/// - 켤 때마다 1회를 쓴다(<see cref="TryUse"/>). 일찍 꺼도 돌려받지 않는다. 다 쓰면 방을 다시 시작해야(R, 죽음, 다시 들어오기) 찬다:
///   씬을 다시 불러오면 새로 만들어지므로 이 클래스는 "다시 시작"을 따로 알 필요가 없다.
/// - 세이브 포인트에서 E로 저장하면 그때마다 가득 찬다(<see cref="Refill"/>, progress.md 3-102장). 같은 세이브 포인트에서 다시 저장해도, 가득 찬 채로 먼저 저장해 뒀어도 찬다.
/// - 닿으면 켜지는 체크포인트(RoomCheckpoint, 지금 방에는 없음): 이 방에서 처음 닿은 체크포인트마다 한 번 다시 찬다(<see cref="TouchCheckpoint"/>).
///   같은 체크포인트를 다시 밟아서는 차지 않는다.
/// </summary>
public sealed class BloomCharges
{
	/// <summary>RoomInfo의 횟수 칸에서 "기본값을 쓴다"는 값.</summary>
	public const int UseDefault = -1;

	/// <summary>횟수 제한 없음.</summary>
	public const int Unlimited = 0;

	private readonly HashSet<string> _touchedCheckpoints = new HashSet<string>();

	public BloomCharges(int max)
	{
		Max = Math.Max(Unlimited, max);
		Remaining = Max;
	}

	/// <summary>이 방의 횟수. 0이면 무제한.</summary>
	public int Max { get; }

	/// <summary>남은 횟수. 무제한이면 의미 없다(0).</summary>
	public int Remaining { get; private set; }

	public bool IsUnlimited => Max == Unlimited;

	/// <summary>지금 켤 수 있는 횟수가 남아 있는지.</summary>
	public bool HasCharge => IsUnlimited || Remaining > 0;

	/// <summary>1회를 쓴다. 남아 있지 않으면 false(무제한이면 항상 true).</summary>
	public bool TryUse()
	{
		if (IsUnlimited)
		{
			return true;
		}

		if (Remaining <= 0)
		{
			return false;
		}

		Remaining--;
		return true;
	}

	/// <summary>
	/// 가득 채운다. 세이브 포인트에서 E로 저장할 때마다 부른다(RoomSavePoint). 몇 번째 저장이든, 이 방에서 이미 저장한 세이브 포인트여도 찬다.
	/// 실제로 횟수가 늘었을 때만 true(이미 가득이거나 무제한이면 false).
	/// </summary>
	public bool Refill()
	{
		if (IsUnlimited || Remaining >= Max)
		{
			return false;
		}

		Remaining = Max;
		return true;
	}

	/// <summary>
	/// 체크포인트에 닿았을 때 부른다. 이 방에서 처음 닿은 체크포인트이고 refill이 true면 가득 채운다.
	/// 부활한 자리처럼 이미 마지막 입구인 체크포인트는 refill을 false로 넘겨 "닿음"으로만 기록한다(가득 찬 채로 시작했으므로).
	/// 실제로 횟수가 늘었을 때만 true(이미 가득이거나 무제한이면 false).
	/// </summary>
	public bool TouchCheckpoint(string checkpointId, bool refill)
	{
		if (string.IsNullOrEmpty(checkpointId) || !_touchedCheckpoints.Add(checkpointId))
		{
			return false;
		}

		if (!refill || IsUnlimited || Remaining >= Max)
		{
			return false;
		}

		Remaining = Max;
		return true;
	}

	/// <summary>방의 횟수 칸 값을 실제 횟수로 바꾼다. 음수(<see cref="UseDefault"/>)면 기본값, 0이면 무제한.</summary>
	public static int Resolve(int roomUses, int defaultUses)
	{
		return roomUses < 0 ? Math.Max(Unlimited, defaultUses) : roomUses;
	}
}
