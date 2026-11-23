using System.Collections;
using UnityEngine;

/// <summary>
/// 조건부 문의 겉모습. 같은 오브젝트의 RoomExit(Required Flag Id)가 닫혀 있으면 "닫힌 문" 그림을, 열리면 "열린 문" 그림을 보인다.
/// - 닫힌 문에 E를 누르면 문이 살짝 흔들리고(RoomExit.Blocked) RoomExit의 Locked Message가 화면에 뜬다.
/// - 플래그가 켜지는 순간(챕터 클리어, 능력 획득 등) 문이 열린 그림으로 바뀌며 한 번 반짝인다.
/// 플래그는 매 프레임 확인하므로 저장을 불러오거나 방을 다시 열어도 알맞은 모양으로 시작한다.
/// 프리팹은 메뉴 Corgi/Setup Open Door가 만드는 GatedDoor를 쓴다.
/// </summary>
[RequireComponent(typeof(RoomExit))]
public class DoorGate : MonoBehaviour
{
	[Tooltip("닫혀 있을 때 보일 그림 묶음(닫힌 문).")]
	[SerializeField] private GameObject lockedVisual;

	[Tooltip("열려 있을 때 보일 그림 묶음(열린 문과 빛).")]
	[SerializeField] private GameObject openVisual;

	[SerializeField] private float shakeDuration = 0.25f;
	[SerializeField] private float shakeAmount = 0.08f;

	private RoomExit _exit;
	private bool _open;
	private bool _applied;
	private Coroutine _shake;
	private Coroutine _pulse;

	private void Awake()
	{
		_exit = GetComponent<RoomExit>();
	}

	private void OnEnable()
	{
		_exit.Blocked += OnBlocked;
		Apply(_exit.IsUnlocked, false);
	}

	private void OnDisable()
	{
		_exit.Blocked -= OnBlocked;
		_shake = null;
		_pulse = null;
	}

	private void Update()
	{
		bool unlocked = _exit.IsUnlocked;
		if (unlocked != _open)
		{
			Apply(unlocked, true);
		}
	}

	private void Apply(bool open, bool animate)
	{
		bool opening = open && !_open && _applied;
		_open = open;
		_applied = true;

		if (lockedVisual != null) lockedVisual.SetActive(!open);
		if (openVisual != null) openVisual.SetActive(open);

		if (animate && opening && openVisual != null)
		{
			if (_pulse != null) StopCoroutine(_pulse);
			_pulse = StartCoroutine(Pulse(openVisual.transform));
		}
	}

	private void OnBlocked()
	{
		if (lockedVisual == null || !lockedVisual.activeInHierarchy)
		{
			return;
		}

		if (_shake != null)
		{
			StopCoroutine(_shake);
		}

		_shake = StartCoroutine(Shake(lockedVisual.transform));
	}

	private IEnumerator Shake(Transform target)
	{
		Vector3 origin = target.localPosition;
		float elapsed = 0f;
		while (elapsed < shakeDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			float fade = 1f - Mathf.Clamp01(elapsed / shakeDuration);
			target.localPosition = origin + Vector3.right * (Mathf.Sin(elapsed * 70f) * shakeAmount * fade);
			yield return null;
		}

		target.localPosition = origin;
		_shake = null;
	}

	private IEnumerator Pulse(Transform target)
	{
		float duration = 0.3f;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float scale = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * 0.08f;
			target.localScale = new Vector3(scale, scale, 1f);
			yield return null;
		}

		target.localScale = Vector3.one;
		_pulse = null;
	}
}
