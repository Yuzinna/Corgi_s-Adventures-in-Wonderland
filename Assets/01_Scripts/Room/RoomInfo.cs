using System.Collections.Generic;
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

	[Tooltip("색이 돌아왔을 때(부유 상태) 점프력 x1.3을 줄지. 탐험형 방에서는 끈다: 색의 효과는 주변 사물이 깨어나는 것(ColorRestoredObject)이다. 기존 퍼즐처럼 점프 보너스가 필요한 방만 켠다.")]
	[SerializeField] private bool restoredJumpBonus = false;

	// 거꾸로 발바닥(중력 반전)은 반전 표시(GravityFlipPad) 위에서만 쓰므로 방 단위 허용 설정이 없다(표시를 놓지 않으면 못 쓴다).
	// 예전 씬에 남은 allowGravityFlip 값은 쓰이지 않고, 씬을 다시 저장할 때 사라진다.

	[Tooltip("색 번짐(슬라임 동료가 코기 주변에 색을 퍼뜨리는 능력)을 이 방에서 쓸 수 있는지. RoomInfo가 없는 기존 맵(Last/)에서는 항상 쓸 수 없다(구멍으로 색을 되찾는 기존 방식 그대로).")]
	[SerializeField] private bool allowColorBloom = true;

	[Tooltip("이 방에서 색 번짐을 켤 수 있는 횟수. -1이면 기본값(AbilityTuning의 Uses Per Room, 3회), 0이면 무제한. 일찍 꺼도 1회가 쓰인다. 다 쓰면 R(다시 시작)이나 죽어서 방을 다시 시작해야 다시 차고, 이 방에서 처음 닿은 체크포인트에서도 찬다. 퍼즐을 푸는 데 필요한 횟수에 맞춘다.")]
	[Min(-1)] [SerializeField] private int colorBloomUses = BloomCharges.UseDefault;

	[Tooltip("상자를 색 없이도 언제나 밀 수 있는지(반중력을 받는 상자와 받지 않는 상자 모두). 탐험형 방은 켠다. 기존 퍼즐 맵을 복제한 퍼즐 방(PuzzleRoomLink가 있는 방)은 끈다: 구멍(Floating Switch)이 켜진 동안이나 번짐 안에서만 밀리는 원래 규칙으로 풀리는 퍼즐이다. RoomInfo가 없는 기존 맵(Last/)은 항상 원래 규칙이다.")]
	[SerializeField] private bool cubesAlwaysPushable = true;

	[Tooltip("카메라 경계(CameraBoundary)에서 멀리 벗어나 오래 머물면 입구에서 부활시킨다(능력으로 맵 밖에 나가 갇히는 것을 막는 안전장치). 경계를 쓰지 않는 방이면 아무 일도 하지 않는다.")]
	[SerializeField] private bool guardRoomBounds = true;

	private static readonly List<RoomInfo> Active = new List<RoomInfo>();

	public RoomArea Area => area;
	public RespawnMode RespawnMode => respawnMode;
	public bool RestoredJumpBonus => restoredJumpBonus;
	public bool AllowColorBloom => allowColorBloom;

	/// <summary>횟수 칸의 값 그대로(-1 기본값, 0 무제한). 실제 횟수는 <see cref="BloomCharges.Resolve"/>로 바꾼다.</summary>
	public int ColorBloomUses => colorBloomUses;
	public bool CubesAlwaysPushable => cubesAlwaysPushable;
	public bool GuardRoomBounds => guardRoomBounds;

	private void Awake()
	{
		if (guardRoomBounds && GetComponent<RoomBoundsGuard>() == null)
		{
			gameObject.AddComponent<RoomBoundsGuard>();
		}
	}

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	/// <summary>
	/// 지금 방에서 색 번짐을 쓸 수 있는지. RoomInfo가 없는 방(기존 Last/ 맵)은 false.
	/// 매 프레임 불러도 되도록 탐색하지 않고 켜진 RoomInfo 목록을 쓴다.
	/// </summary>
	public static bool CurrentAllowsColorBloom
	{
		get
		{
			RoomInfo top = Top;
			return top != null && top.allowColorBloom;
		}
	}

	/// <summary>탐험형 방(RoomInfo가 있는 씬)인지. 기존 Last/ 맵은 false. 매 프레임 불러도 된다.</summary>
	public static bool HasActiveRoom => Top != null;

	/// <summary>지금 방에서 상자를 색 없이도 밀 수 있는지. RoomInfo가 없는 방(기존 Last/ 맵)은 false. 매 프레임 불러도 된다.</summary>
	public static bool CurrentCubesAlwaysPushable
	{
		get
		{
			RoomInfo top = Top;
			return top != null && top.cubesAlwaysPushable;
		}
	}

	/// <summary>켜져 있는 RoomInfo 중 가장 나중에 켜진 것. 없으면 null. 탐색하지 않으므로 매 프레임 불러도 된다.</summary>
	private static RoomInfo Top
	{
		get
		{
			Active.RemoveAll(info => info == null);
			return Active.Count > 0 ? Active[Active.Count - 1] : null;
		}
	}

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

	/// <summary>이 지역의 색을 되찾았을 때 켜지는 플래그(FlagIds). 허브, 최종 지역, 지역 없음은 null.</summary>
	public static string RestoredFlagOf(RoomArea area)
	{
		switch (area)
		{
			case RoomArea.Meadow: return FlagIds.AreaMeadowRestored;
			case RoomArea.Cave: return FlagIds.AreaCaveRestored;
			case RoomArea.PinkMountain: return FlagIds.AreaPinkMountainRestored;
			default: return null;
		}
	}

	/// <summary>되찾을 수 있는(색이 빠져나가는 틈이 있는) 지역. 새 지역을 늘릴 때는 여기와 RestoredFlagOf만 고친다.</summary>
	private static readonly RoomArea[] RestorableAreas = { RoomArea.Meadow, RoomArea.Cave, RoomArea.PinkMountain };

	/// <summary>색을 되찾은 지역의 수(0~RestorableAreas 수).</summary>
	public static int RestoredAreaCount()
	{
		int count = 0;
		for (int i = 0; i < RestorableAreas.Length; i++)
		{
			string flag = RestoredFlagOf(RestorableAreas[i]);
			if (!string.IsNullOrEmpty(flag) && GameFlags.Has(flag))
			{
				count++;
			}
		}

		return count;
	}

	/// <summary>
	/// 이 방의 기본 회색화에 곱하는 값(0 원색 ~ 1 그대로). 지역을 되찾았으면 그 지역의 방은 0(영구 컬러),
	/// 허브는 되찾은 지역 수만큼 줄어든다(3개를 되찾으면 0). 그 밖의 방은 1.
	/// </summary>
	public static float GreyscaleFactorFor(RoomArea area)
	{
		if (area == RoomArea.Hub)
		{
			return 1f - RestoredAreaCount() / (float)RestorableAreas.Length;
		}

		string flag = RestoredFlagOf(area);
		return !string.IsNullOrEmpty(flag) && GameFlags.Has(flag) ? 0f : 1f;
	}

	/// <summary>
	/// 활성 씬의 RoomInfo. 없으면 null. 켜진 목록을 먼저 보고, 목록이 비어 있을 때만(씬을 막 열어 아직 OnEnable 전인 시점 등) 씬을 탐색한다.
	/// 그래서 목록이 채워진 뒤에는 매 프레임 불러도 된다.
	/// </summary>
	public static RoomInfo Current
	{
		get
		{
			RoomInfo top = Top;
			return top != null ? top : FindFirstObjectByType<RoomInfo>(FindObjectsInactive.Exclude);
		}
	}

	/// <summary>색 복원 중 점프 보너스를 줄지. RoomInfo가 없는 기존 맵(Last/)은 기존대로 true.</summary>
	public static bool CurrentRestoredJumpBonus
	{
		get
		{
			RoomInfo info = Current;
			return info == null || info.restoredJumpBonus;
		}
	}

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
