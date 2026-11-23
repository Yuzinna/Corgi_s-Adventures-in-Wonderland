using UnityEngine;

/// <summary>죽었을 때 어디서 부활할지.</summary>
public enum RespawnMode
{
	/// <summary>이 방에 마지막으로 들어온 입구. 퍼즐 방의 기본값(재시도가 쉽다).</summary>
	Entrance,

	/// <summary>마지막으로 저장한 세이브 포인트. 긴 낙하, 연속 함정처럼 긴장감을 주고 싶은 구간용.</summary>
	SavePoint,
}

public enum RoomArea
{
	None,
	Hub,
	Meadow,
	Cave,
	PinkMountain,
	Final,
}

/// <summary>
/// 방 하나의 메타 정보. 방마다 씬에 하나 둔다. 없으면 기본값(입구 부활)으로 동작한다.
/// 이후 BGM, HUD 표시, 색 복원, 지도가 씬 이름 파싱 대신 이 값을 읽도록 확장한다.
/// </summary>
public class RoomInfo : MonoBehaviour
{
	[SerializeField] private RoomArea area = RoomArea.None;

	[Tooltip("죽었을 때 부활 위치. 세이브 포인트로 보내도 플래그(진행 상황)는 되돌리지 않는다.")]
	[SerializeField] private RespawnMode respawnMode = RespawnMode.Entrance;

	[Tooltip("HUD와 일시정지 화면에 표시할 방 이름. 비워 두면 지역 이름(예: 초원)을 쓴다.")]
	[SerializeField] private string displayName;

	public RoomArea Area => area;
	public RespawnMode RespawnMode => respawnMode;

	/// <summary>화면에 표시할 이름. 직접 적은 이름이 우선이고, 없으면 지역 이름. 둘 다 없으면 빈 문자열.</summary>
	public string DisplayName => !string.IsNullOrEmpty(displayName) ? displayName : AreaLabel(area);

	public static string AreaLabel(RoomArea area)
	{
		switch (area)
		{
			case RoomArea.Hub: return "원더랜드 마을";
			case RoomArea.Meadow: return "초원";
			case RoomArea.Cave: return "동굴";
			case RoomArea.PinkMountain: return "분홍 산맥";
			case RoomArea.Final: return "최종 지역";
			default: return "";
		}
	}

	/// <summary>활성 씬의 RoomInfo. 없으면 null. 호출이 잦은 곳에서 쓰지 않는다(탐색 비용).</summary>
	public static RoomInfo Current => FindFirstObjectByType<RoomInfo>(FindObjectsInactive.Exclude);

	/// <summary>현재 방의 부활 방식. RoomInfo가 없으면 Entrance.</summary>
	public static RespawnMode CurrentRespawnMode
	{
		get
		{
			RoomInfo info = Current;
			return info != null ? info.respawnMode : RespawnMode.Entrance;
		}
	}
}
