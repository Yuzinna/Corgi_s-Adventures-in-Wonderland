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

	// 연출 전의 원래 위치와 크기. 흔들림이나 반짝임이 도중에 다시 시작되어도 기준이 어긋나지 않게 처음에 한 번만 저장한다.
	private Vector3 _lockedBasePosition;
	private Vector3 _openBaseScale = Vector3.one;

	private void Awake()
	{
		_exit = GetComponent<RoomExit>();
		if (lockedVisual != null) _lockedBasePosition = lockedVisual.transform.localPosition;
		if (openVisual != null) _openBaseScale = openVisual.transform.localScale;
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

		// 코루틴이 연출 도중에 멈추므로 위치와 크기를 원래대로 돌려 둔다.
		if (lockedVisual != null) lockedVisual.transform.localPosition = _lockedBasePosition;
		if (openVisual != null) openVisual.transform.localScale = _openBaseScale;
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
			_pulse = StartCoroutine(Pulse(openVisual.transform, _openBaseScale));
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

		_shake = StartCoroutine(Shake(lockedVisual.transform, _lockedBasePosition));
	}

	private IEnumerator Shake(Transform target, Vector3 origin)
	{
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

	private IEnumerator Pulse(Transform target, Vector3 baseScale)
	{
		float duration = 0.3f;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float scale = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * 0.08f;
			target.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
			yield return null;
		}

		target.localScale = baseScale;
		_pulse = null;
	}
}
