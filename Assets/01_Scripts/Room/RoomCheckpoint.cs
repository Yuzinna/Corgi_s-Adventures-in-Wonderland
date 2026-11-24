using UnityEngine;

/// <summary>
/// 긴 방 안의 자동 체크포인트. 플레이어가 닿으면 이 방의 "마지막으로 들어온 입구"를 같은 오브젝트의 RoomEntrance로 바꾼다.
/// 그 뒤 이 방에서 죽으면(기본 부활 방식 Entrance) 방 처음이 아니라 이 자리에서 다시 시작한다.
/// 디스크에 저장하지는 않는다(저장은 RoomSavePoint의 E 입력). 세이브 포인트 오브젝트에 함께 붙여 쓴다.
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
		if (GameSession.LastEntranceId == _entrance.EntranceId && GameSession.LastEntranceScene == sceneName)
		{
			return;
		}

		GameSession.LastEntranceId = _entrance.EntranceId;
		GameSession.LastEntranceScene = sceneName;
		HudOverlay.Toast("체크포인트", 1.2f);
	}
}
