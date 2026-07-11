using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class EndingSceneDoor : MonoBehaviour
{
	[Header("씬 이동")]
	[Tooltip("플레이어가 엔딩 문에 들어갔을 때 이동할 현실세계 씬 이름입니다.")]
	[SerializeField] private string targetSceneName = "EndingReality";

	[Header("진입 조건")]
	[Tooltip("켜두면 마지막 열쇠 등으로 월드 전체 채색이 완료된 뒤에만 문이 작동합니다.")]
	[SerializeField] private bool requireWorldColorRestored = true;

	[Tooltip("같은 문이 여러 번 발동되는 것을 방지합니다.")]
	[SerializeField] private bool triggerOnlyOnce = true;

	private bool _hasTriggered;

	private void Reset()
	{
		Collider2D doorCollider = GetComponent<Collider2D>();
		doorCollider.isTrigger = true;
	}

	private void Awake()
	{
		Collider2D doorCollider = GetComponent<Collider2D>();
		doorCollider.isTrigger = true;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (!other.CompareTag("Player"))
		{
			return;
		}

		TryEnterDoor();
	}

	private void TryEnterDoor()
	{
		if (triggerOnlyOnce && _hasTriggered)
		{
			return;
		}

		if (requireWorldColorRestored &&
		    WorldColorStateManager.Instance != null &&
		    !WorldColorStateManager.Instance.IsWorldFullyColorRestored)
		{
			return;
		}

		if (string.IsNullOrWhiteSpace(targetSceneName))
		{
			Debug.LogWarning($"{nameof(EndingSceneDoor)} on {name} has no target scene name.");
			return;
		}

		_hasTriggered = true;

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(targetSceneName);
		}
		else
		{
			SceneManager.LoadScene(targetSceneName);
		}
	}
}
