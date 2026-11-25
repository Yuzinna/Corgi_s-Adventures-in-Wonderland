using UnityEngine;

/// <summary>
/// 플레이어가 닿으면 영구히 사라지는 오브젝트. 선택적으로 플래그를 켠다.
/// 한 번 먹으면 저장 후 다시 불러와도, 방에 다시 들어와도 나타나지 않는다.
/// (인벤토리 연동 ItemPickup은 M5에서 별도로 만든다.)
/// 사용법: 오브젝트에 Trigger Collider2D를 두고 이 컴포넌트를 붙인다. PersistentId는 자동으로 함께 붙는다.
/// </summary>
[RequireComponent(typeof(PersistentId))]
public class FlagPickup : MonoBehaviour
{
	[Tooltip("획득 시 켤 플래그 ID. 비워 두면 PersistentId 기록만 남는다. 규칙: {분류}_{대상}_{상태}")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string grantFlag;

	private PersistentId _persistentId;

	private void Awake()
	{
		_persistentId = GetComponent<PersistentId>();
	}

	private void Start()
	{
		// 세이브를 불러온 뒤 이 방이 로드되면 이미 먹은 것은 처음부터 숨긴다.
		if (_persistentId.IsDone)
		{
			gameObject.SetActive(false);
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
		gameObject.SetActive(false);
	}
}
