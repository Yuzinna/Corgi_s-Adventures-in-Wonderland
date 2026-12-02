using UnityEngine;

public enum RoomExitType
{
	/// <summary>플레이어가 닿으면 바로 이동(화면 가장자리 통로).</summary>
	EdgeTrigger,

	/// <summary>플레이어가 가까이서 E를 누르면 이동(문). 오브젝트가 상호작용 레이어에 있어야 한다.</summary>
	Door,
}

/// <summary>
/// 다른 방으로 가는 출구. ClearDoor.nextSceneName의 일방통행을 대신한다.
/// Collider2D(트리거)가 필요하다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class RoomExit : MonoBehaviour, IInteractable, IInteractionGate
{
	[Header("Destination")]
	[Tooltip("이동할 방의 씬 이름. 빌드 설정에 등록돼 있어야 한다.")]
	[SerializeField] private string targetScene;

	[Tooltip("도착할 방에 있는 RoomEntrance의 ID. 짝 문의 입구 ID(\"{방 코드}_{번호}\", 예: C05_2)를 직접 적는다. 비워 두면 \"from_{이 방의 씬 이름}\" 입구로 간다(옛 규칙).")]
	[SerializeField] private string targetEntranceId;

	[SerializeField] private RoomExitType type = RoomExitType.EdgeTrigger;

	[Tooltip("가장자리 출구는 짧게(0.2~0.3), 문은 조금 길게.")]
	[SerializeField] private float fadeDuration = 0.25f;

	[Header("Condition")]
	[Tooltip("비어 있지 않으면 이 플래그가 켜져 있어야 통과할 수 있다. (예: 능력 보유, 문 열림)")]
	[FlagId(FlagRole.Requires)] [SerializeField] private string requiredFlagId;

	[Tooltip("닫혀 있을 때 보일 문구(예: 아직 열리지 않는다). 문(Door)은 같은 오브젝트의 InteractionDialogue.blockedLines가 있으면 그것이 우선이고, 없으면 이 문구, 이것도 비면 기본 문구가 대화창에 뜬다. 가장자리 통로(EdgeTrigger)는 이 문구가 위쪽 토스트로 뜬다.")]
	[SerializeField] private string lockedMessage;

	private const string DefaultLockedMessage = "굳게 닫혀 있다.";

	public string TargetScene => targetScene;
	public string TargetEntranceId => targetEntranceId;
	public string RequiredFlagId => requiredFlagId;

	/// <summary>조건(플래그)이 없거나 이미 만족했다. false면 닫혀 있다.</summary>
	public bool IsUnlocked => string.IsNullOrEmpty(requiredFlagId) || GameFlags.Has(requiredFlagId);

	/// <summary>닫힌 출구에 들어가려 했을 때. 문 그림이 흔들리는 등의 연출에 쓴다.</summary>
	public event System.Action Blocked;

	/// <summary>
	/// 조건을 코드가 정하는 문(열쇠 문, KeyDoor)용. 플레이 중에만 인스펙터의 Required Flag Id와 Locked Message 대신 이 값을 쓴다
	/// (씬과 프리팹에는 저장되지 않는다). lockedMessage가 null이면 그대로 둔다.
	/// </summary>
	public void SetRuntimeCondition(string flagId, string message = null)
	{
		requiredFlagId = flagId;
		if (message != null)
		{
			lockedMessage = message;
		}
	}

	private void Reset()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (type != RoomExitType.EdgeTrigger || !other.CompareTag("Player"))
		{
			return;
		}

		TryEnter();
	}

	public void Interact(PlayerLogic player)
	{
		if (type != RoomExitType.Door)
		{
			return;
		}

		// 닫힌 문이면 PlayerLogic가 IInteractionGate로 먼저 걸러 대화창을 띄우므로 여기까지 오지 않는다.
		TryEnter();
	}

	#region IInteractionGate
	/// <summary>문(Door)만 조건이 있다. 가장자리 통로는 E 상호작용 대상이 아니라서 항상 true(닿았을 때 TryEnter가 토스트로 알린다).</summary>
	public bool CanInteract(PlayerLogic player)
	{
		return type != RoomExitType.Door || IsUnlocked;
	}

	public void OnInteractBlocked(PlayerLogic player)
	{
		Blocked?.Invoke();
		GameSounds.Play(s => s.doorLocked);
	}

	public string BlockedFallbackLine => string.IsNullOrWhiteSpace(lockedMessage) ? DefaultLockedMessage : lockedMessage;
	#endregion

	/// <summary>가장자리 통로가 닫혀 있으면 위쪽 토스트로 알린다. 문(Door)의 닫힘 안내는 IInteractionGate 경로의 대화창이 맡는다.</summary>
	private void TryEnter()
	{
		if (!IsUnlocked)
		{
			Blocked?.Invoke();
			GameSounds.Play(s => s.doorLocked);
			if (!string.IsNullOrEmpty(lockedMessage))
			{
				HudOverlay.Toast(lockedMessage, 2f);
			}

			return;
		}

		if (SceneTransitionManager.Instance == null)
		{
			Debug.LogWarning("[RoomExit] SceneTransitionManager is missing.", this);
			return;
		}

		string entranceId = string.IsNullOrEmpty(targetEntranceId)
			? RoomEntrance.IdFromScene(gameObject.scene.name)
			: targetEntranceId;

		if (type == RoomExitType.Door)
		{
			GameSounds.Play(s => s.doorEnter); // 문으로 나갈 때만. 화면 가장자리 통로는 걸어서 넘어가므로 소리가 없다.
		}

		SceneTransitionManager.Instance.LoadRoom(targetScene, entranceId, fadeDuration);
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
		}
	}
}
