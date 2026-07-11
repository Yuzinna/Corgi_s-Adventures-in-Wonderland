using UnityEngine;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Collider2D))]
public class EndingFinalKeyColorRestore : MonoBehaviour
{
	[Header("엔딩 전체 채색")]
	[Tooltip("엔딩 마지막 열쇠를 먹었을 때 전체 월드가 원래 색으로 돌아오는 데 걸리는 시간입니다.")]
	[SerializeField] private float restoreDuration = 3f;

	private bool _hasTriggered;

	private void Reset()
	{
		Collider2D keyCollider = GetComponent<Collider2D>();
		keyCollider.isTrigger = true;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (_hasTriggered || !other.CompareTag("Player"))
		{
			return;
		}

		_hasTriggered = true;

		if (WorldColorStateManager.Instance != null)
		{
			WorldColorStateManager.Instance.SetGlobalColorRestored(true, restoreDuration);
		}
	}
}
