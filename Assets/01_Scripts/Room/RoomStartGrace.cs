using UnityEngine;

/// <summary>
/// 방에 들어온 직후의 짧은 시간(<see cref="Seconds"/>). 이 안에 정해진 장치 상태는 "처음부터 그랬던 것"으로 본다(progress.md 3-105장):
/// 쇠창살(<see cref="IronGate"/>), 문(<see cref="PoweredGate"/>), 매달린 봉화(<see cref="Beacon"/>)는 움직이지 않고 바로 그 자리에 놓이고,
/// 빛 받이(<see cref="LaserReceiver"/>)는 켜지는 소리를 내지 않는다.
///
/// 레버, 봉화, 발판은 Start에서 바로 신호를 보내지만 빛줄기는 거울에서 꺾일 때마다 한 물리 프레임씩 늦게 이어진다.
/// 그래서 빛이 여는 쇠창살은 첫 프레임에 닫힌 채 놓였다가, 방에 들어올 때마다 열리는 모습을 보였다(같은 방의 봉화가 여는 쇠창살은 처음부터 열려 있었다).
/// 기준은 씬을 불러온 뒤의 게임 시간이다(죽거나 R로 방을 다시 불러와도 다시 센다).
/// </summary>
public static class RoomStartGrace
{
	/// <summary>방에 들어온 뒤 이 시간(초, 게임 시간) 안의 변화는 시작 상태로 본다. 거울을 여러 번 지나는 빛줄기도 이 안에 받이에 닿는다(물리 프레임 0.02초).</summary>
	public const float Seconds = 0.3f;

	/// <summary>지금 방에 들어온 직후인지.</summary>
	public static bool IsActive => Time.timeSinceLevelLoad <= Seconds;
}
