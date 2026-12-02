using UnityEngine;

/// <summary>
/// 능력 획득 오브젝트. 플레이어가 닿으면 능력을 주고 영구히 사라진다(방에 다시 들어와도, 저장 후 불러와도 나타나지 않는다).
/// 사용법: 프리팹을 놓고 Ability Id를 고른다. PersistentId는 자동으로 붙는다. 씬 이름을 바꾸면 "먹음" 기록이 풀리므로 이름을 정한 뒤에 쓴다.
/// 둥실 떠오르는 움직임은 Visual 자식을 위아래로 흔든다.
/// </summary>
[RequireComponent(typeof(PersistentId))]
public class AbilityPickup : MonoBehaviour
{
	[Tooltip("줄 능력의 ID. 기본값은 거꾸로 발바닥(ability_gravity_flip).")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string abilityId = AbilityIds.GravityFlip;

	[Tooltip("획득 때 화면에 보일 문구. 비워 두면 능력 이름과 조작 안내를 자동으로 만든다.")]
	[TextArea(1, 3)]
	[SerializeField] private string message;

	[Tooltip("둥실 떠오르는 연출을 줄 자식. 비워 두면 연출 없이 가만히 있는다.")]
	[SerializeField] private Transform visual;

	[SerializeField] private float bobHeight = 0.12f;
	[SerializeField] private float bobSpeed = 2f;

	private PersistentId _persistentId;
	private Vector3 _visualOrigin;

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

		PlayerAbilities.Grant(abilityId);
		_persistentId.MarkDone();
		GameSounds.Play(s => s.abilityGet);

		string text = !string.IsNullOrEmpty(message)
			? message
			: $"새로운 능력: {AbilityCatalog.DisplayName(abilityId)}\n{InputBindings.FormatKeys(AbilityCatalog.Hint(abilityId))}";
		HudOverlay.Toast(text, 4f);

		gameObject.SetActive(false);
	}
}
