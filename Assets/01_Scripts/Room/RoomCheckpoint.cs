using UnityEngine;

/// <summary>
/// 긴 방 안의 자동 체크포인트. 플레이어가 닿으면 이 방의 "마지막으로 들어온 입구"를 같은 오브젝트의 RoomEntrance로 바꾼다.
/// 그 뒤 이 방에서 죽으면(기본 부활 방식 Entrance) 방 처음이 아니라 이 자리에서 다시 시작한다.
/// 디스크에 저장하지는 않는다(저장은 RoomSavePoint의 E 입력). 세이브 포인트 오브젝트에 함께 붙여 쓴다.
/// 이 방에서 처음 닿은 체크포인트면 색 번짐 횟수도 다시 채운다(<see cref="PlayerColorBloom.TouchCheckpoint"/>).
/// Trigger Collider2D와 RoomEntrance(입구 ID)가 필요하다.
/// </summary>
[RequireComponent(typeof(RoomEntrance))]
[RequireComponent(typeof(Collider2D))]
public class RoomCheckpoint : MonoBehaviour
{
	private RoomEntrance _entrance;

	private void Awake()
	{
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
