using UnityEngine;

/// <summary>
/// 탐험형 세이브 포인트. 입구(RoomEntrance)의 한 종류다: 같은 오브젝트가 입구 ID를 가지므로
/// "이어하기", "세이브 포인트 부활", "방 이동"이 모두 (씬, 입구 ID) 한 쌍으로 처리된다.
/// E를 누르면 GameSession을 통해 디스크에 저장한다. 기존 SavePointLogic(Middle 씬 방식)은 레거시로 두고 건드리지 않는다.
/// 입구 ID는 RoomEntrance 컴포넌트의 Entrance Id를 쓴다. 방 안에서 유일해야 한다.
/// </summary>
[RequireComponent(typeof(RoomEntrance))]
[RequireComponent(typeof(Collider2D))]
public class RoomSavePoint : MonoBehaviour, IInteractable
{
	private RoomEntrance _entrance;
	private Collider2D _trigger;

	private void Awake()
	{
		_entrance = GetComponent<RoomEntrance>();
		_trigger = GetComponent<Collider2D>();
		if (_trigger != null)
		{
			_trigger.isTrigger = true;
		}
	}

	public void Interact(PlayerLogic player)
	{
		if (player == null || _entrance == null || string.IsNullOrEmpty(_entrance.EntranceId))
		{
			return;
		}

		string sceneName = gameObject.scene.name;

		// 이 방의 장치 상태도 함께 저장한다(이어하기로 이 방에서 시작하면 그대로 놓인다).
		RoomDeviceMemory.Capture(gameObject.scene);
		RoomInfo room = RoomInfo.Current;
		string roomName = room != null ? room.DisplayName : null;
		if (GameSession.SaveAtSavePoint(sceneName, _entrance.EntranceId, roomName: roomName))
		{
			// 저장하는 방이 곧 이 세이브 포인트에서 시작하는 방이다. 사망 부활과 이어하기가 같은 값을 쓴다.
			GameSession.IsExploration = true;
			Debug.Log($"[RoomSavePoint] Saved at {sceneName}/{_entrance.EntranceId}");
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.9f);
		Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.45f);
	}
}
