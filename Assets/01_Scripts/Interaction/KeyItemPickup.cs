using UnityEngine;

/// <summary>
/// 키 아이템(재료, 열쇠 조각 등) 획득 오브젝트. <see cref="FlagPickup"/>처럼 닿으면 플래그를 켜고 영구히 사라지지만,
/// 획득했다는 문구를 화면에 띄운다(FlagPickup은 Corgi.Core라 HudOverlay를 부를 수 없어서 따로 둔다).
/// 사용법: 트리거 콜라이더와 함께 붙인다. PersistentId는 자동으로 함께 붙는다.
/// 씬 이름을 바꾸면 "먹음" 기록이 풀리므로 이름을 정한 뒤에 쓴다.
/// 인벤토리(M5)가 생기면 그쪽으로 옮긴다.
/// </summary>
[RequireComponent(typeof(PersistentId))]
public class KeyItemPickup : MonoBehaviour
{
	[Tooltip("획득 시 켤 플래그 ID. FlagIds의 상수 값을 쓴다. 여러 방에 흩어진 것을 모두 모아 문을 여는 열쇠라면 이것 대신 열쇠 문(KeyDoor, KeyDoorKey)을 쓴다.")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string grantFlag;

	[Tooltip("획득 때 화면에 보일 문구. 비워 두면 아이템 이름으로 자동으로 만든다.")]
	[TextArea(1, 3)]
	[SerializeField] private string message;

	[Tooltip("자동 문구에 쓸 아이템 이름.")]
	[SerializeField] private string itemName = "재료";

	[Tooltip("둥실 떠오르는 연출을 줄 자식. 비워 두면 연출 없이 가만히 있는다.")]
	[SerializeField] private Transform visual;

	[SerializeField] private float bobHeight = 0.12f;
	[SerializeField] private float bobSpeed = 2f;

	private PersistentId _persistentId;
	private Vector3 _visualOrigin;

	private void Reset()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}
	}

	private void Awake()
	{
		_persistentId = GetComponent<PersistentId>();
		if (visual != null)
		{
			_visualOrigin = visual.localPosition;
		}
	}

	private void Start()
	{
		// 이미 먹은 것은 처음부터 숨긴다.
		if (_persistentId.IsDone)
		{
			gameObject.SetActive(false);
		}
	}

	private void Update()
	{
		if (visual != null)
		{
			visual.localPosition = _visualOrigin + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
		}
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (!other.CompareTag("Player"))
		{
			return;
		}

		if (!string.IsNullOrEmpty(grantFlag))
		{
			GameFlags.Set(grantFlag);
		}

		_persistentId.MarkDone();

		string text = !string.IsNullOrEmpty(message) ? message : $"{itemName}을(를) 얻었다.";
		HudOverlay.Toast(text, 3f);

		gameObject.SetActive(false);
	}
}
