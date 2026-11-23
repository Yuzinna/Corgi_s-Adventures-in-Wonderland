using UnityEngine;

/// <summary>
/// 방의 입구. 다른 방에서 넘어오거나, 이 방에서 죽었을 때 플레이어가 나타나는 자리.
/// 위치는 이 오브젝트의 transform이다. PlayerSpawner가 입구 ID로 찾는다.
/// </summary>
public class RoomEntrance : MonoBehaviour
{
	[Tooltip("방 안에서 유일한 ID. RoomExit.targetEntranceId가 이 값을 가리킨다.")]
	[SerializeField] private string entranceId;

	[Tooltip("등장 직후 플레이어에게 줄 속도. 가장자리로 들어올 때 걷던 방향을 이어 주는 용도.")]
	[SerializeField] private Vector2 spawnVelocity;

	public string EntranceId => entranceId;
	public Vector2 SpawnVelocity => spawnVelocity;

	/// <summary>
	/// 입구 ID 규칙: 출발한 씬 이름 앞에 "from_"을 붙인다. 예) Meadow_P02에서 오면 "from_Meadow_P02".
	/// RoomExit.targetEntranceId를 비워 두면 이 규칙으로 도착 입구를 찾으므로, 출구에는 대상 씬만 적으면 된다.
	/// </summary>
	public static string IdFromScene(string sourceSceneName)
	{
		return "from_" + sourceSceneName;
	}

	/// <summary>활성 씬에서 ID가 같은 입구를 찾는다. 없으면 null.</summary>
	public static RoomEntrance Find(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}

		RoomEntrance[] entrances = FindObjectsByType<RoomEntrance>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		for (int i = 0; i < entrances.Length; i++)
		{
			if (entrances[i].entranceId == id)
			{
				return entrances[i];
			}
		}

		return null;
	}

	/// <summary>
	/// 지금 방에서 플레이어가 나타날 입구를 정한다. 없으면 null(호출한 쪽이 PlayerStart 등으로 대체).
	/// 1) 방 이동으로 예약된 입구(PendingEntranceId)  2) 이 방에 마지막으로 들어온 입구(죽어서 부활할 때)
	/// consume이 true면 예약을 "마지막 입구"로 옮기고 비운다. 부활 위치를 미리 보기만 할 때는 false.
	/// </summary>
	public static RoomEntrance ResolveSpawnEntrance(bool consume)
	{
		string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

		if (!string.IsNullOrEmpty(GameSession.PendingEntranceId))
		{
			string pendingId = GameSession.PendingEntranceId;
			RoomEntrance pending = Find(pendingId);

			if (consume)
			{
				GameSession.PendingEntranceId = null;
				if (pending != null)
				{
					GameSession.LastEntranceId = pendingId;
					GameSession.LastEntranceScene = sceneName;
					GameSession.VisitedRooms.Add(sceneName);
				}
				else
				{
					Debug.LogWarning($"[RoomEntrance] Entrance '{pendingId}' not found in scene '{sceneName}'. Falling back to PlayerStart.");
				}
			}

			if (pending != null)
			{
				return pending;
			}
		}

		if (!string.IsNullOrEmpty(GameSession.LastEntranceId) && GameSession.LastEntranceScene == sceneName)
		{
			return Find(GameSession.LastEntranceId);
		}

		return null;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.9f);
		Gizmos.DrawWireSphere(transform.position, 0.3f);
		Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 1f);
	}
}
