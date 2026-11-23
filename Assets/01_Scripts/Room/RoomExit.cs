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
public class RoomExit : MonoBehaviour, IInteractable
{
	[Header("Destination")]
	[Tooltip("이동할 방의 씬 이름. 빌드 설정에 등록돼 있어야 한다.")]
	[SerializeField] private string targetScene;

	[Tooltip("도착할 방에 있는 RoomEntrance의 ID. 비워 두면 \"from_{이 방의 씬 이름}\" 입구로 간다. 같은 방으로 가는 출구가 둘 이상일 때만 직접 적는다.")]
	[SerializeField] private string targetEntranceId;

	[SerializeField] private RoomExitType type = RoomExitType.EdgeTrigger;

	[Tooltip("가장자리 출구는 짧게(0.2~0.3), 문은 조금 길게.")]
	[SerializeField] private float fadeDuration = 0.25f;

	[Header("Condition")]
	[Tooltip("비어 있지 않으면 이 플래그가 켜져 있어야 통과할 수 있다. (예: 능력 보유, 문 열림)")]
	[SerializeField] private string requiredFlagId;

	[Tooltip("닫혀 있을 때 화면에 보일 문구(예: 아직 열리지 않는다). 비워 두면 아무 문구도 보이지 않는다.")]
	[SerializeField] private string lockedMessage;

	private const string DefaultLockedMessage = "굳게 닫혀 있다.";

	public string TargetScene => targetScene;
	public string TargetEntranceId => targetEntranceId;
	public string RequiredFlagId => requiredFlagId;

	/// <summary>조건(플래그)이 없거나 이미 만족했다. false면 닫혀 있다.</summary>
	public bool IsUnlocked => string.IsNullOrEmpty(requiredFlagId) || GameFlags.Has(requiredFlagId);

	/// <summary>닫힌 출구에 들어가려 했을 때. 문 그림이 흔들리는 등의 연출에 쓴다.</summary>
	public event System.Action Blocked;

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

		TryEnter(player);
	}

	/// <summary>player가 있으면(E로 문을 연 경우) 닫힌 문 안내를 하단 대화창으로, 없으면(가장자리 통로) 위쪽 토스트로 보인다.</summary>
	private void TryEnter(PlayerLogic player = null)
	{
		if (!IsUnlocked)
		{
			Blocked?.Invoke();
			if (player != null)
			{
				string message = string.IsNullOrWhiteSpace(lockedMessage) ? DefaultLockedMessage : lockedMessage;
				DialogueBox.Show(new[] { message }, null, player);
			}
			else if (!string.IsNullOrEmpty(lockedMessage))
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
