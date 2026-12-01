using UnityEngine;

/// <summary>
/// 닿기만 하면 켜지는 체크포인트. 플레이어가 닿으면 이 방의 "마지막으로 들어온 입구"를 같은 오브젝트의 RoomEntrance로 바꾼다.
/// 그 뒤 이 방에서 죽으면(기본 부활 방식 Entrance) 방 처음이 아니라 이 자리에서 다시 시작한다. 디스크에 저장하지는 않는다.
/// 이 방에서 처음 닿은 체크포인트면 색 번짐 횟수도 다시 채운다(<see cref="PlayerColorBloom.TouchCheckpoint"/>).
///
/// **같은 오브젝트에 세이브 포인트(<see cref="RoomSavePoint"/>)가 있으면 아무 일도 하지 않는다**(progress.md 3-89장):
/// 파란 세이브 포인트는 E로 저장할 때만 반응해야 하므로, 부활 위치와 색 번짐 채우기도 RoomSavePoint가 E 입력 때 한다.
/// 예전 방들의 세이브 포인트에 붙어 있는 이 컴포넌트는 그래서 지금은 아무 역할이 없다(지워도 된다). Room Builder도 더는 붙이지 않는다.
/// Trigger Collider2D와 RoomEntrance(입구 ID)가 필요하다.
/// </summary>
[RequireComponent(typeof(RoomEntrance))]
[RequireComponent(typeof(Collider2D))]
public class RoomCheckpoint : MonoBehaviour
{
	private RoomEntrance _entrance;

	private void Awake()
	{
		// 세이브 포인트에 붙어 있으면 세이브 포인트가 E 입력 때 대신한다(닿을 때는 아무 일도 없게).
		if (GetComponent<RoomSavePoint>() != null)
		{
			enabled = false;
			_entrance = null;
			return;
		}

		_entrance = GetComponent<RoomEntrance>();
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (!other.CompareTag("Player") || _entrance == null || string.IsNullOrEmpty(_entrance.EntranceId))
		{
			return;
		}

		string sceneName = gameObject.scene.name;
		bool alreadyLast = GameSession.IsLastEntrance(sceneName, _entrance.EntranceId);

		// 이미 마지막 입구인 체크포인트(부활한 자리)는 가득 찬 채로 시작했으니 채우지 않고 닿음만 기록한다.
		PlayerColorBloom bloom = other.GetComponentInParent<PlayerColorBloom>();
		bool refilled = bloom != null && bloom.TouchCheckpoint(_entrance.EntranceId, !alreadyLast);

		if (alreadyLast)
		{
			return;
		}

		GameSession.SetLastEntrance(sceneName, _entrance.EntranceId);
		HudOverlay.Toast(refilled
			? "체크포인트 (" + PlayerAbilities.DisplayName(AbilityIds.ColorBloom) + " " + bloom.ChargesMax + "회 다시 참)"
			: "체크포인트", 1.2f);
	}
}
