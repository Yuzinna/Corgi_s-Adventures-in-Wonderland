using System.Collections;
using UnityEngine;

/// <summary>
/// 조건부 문의 겉모습. 같은 오브젝트의 RoomExit(Required Flag Id)가 닫혀 있으면 "닫힌 문" 그림을, 열리면 "열린 문" 그림을 보인다.
/// - 닫힌 문에 E를 누르면 문이 살짝 흔들리고(RoomExit.Blocked) RoomExit의 Locked Message가 화면에 뜬다.
/// - 플래그가 켜지는 순간(챕터 클리어, 능력 획득 등) 문이 열린 그림으로 바뀌며 한 번 반짝인다.
/// 플래그는 매 프레임 확인하므로 저장을 불러오거나 방을 다시 열어도 알맞은 모양으로 시작한다.
/// 프리팹은 메뉴 Corgi/Setup Open Door가 만드는 GatedDoor를 쓴다.
///
/// 열리는 모습 보여 주기(선택, <see cref="revealShownFlagId"/>, progress.md 3-93장): 문이 열린 뒤 이 방에 처음 들어오면(또는 방 안에서 열리면)
/// 닫힌 그림으로 둔 채 레버처럼 카메라가 문으로 다가가(<see cref="CameraFocusShot"/>) 문이 덜컹 흔들린 뒤 열리는 모습을 보여 주고 돌아온다.
/// 끝까지 보면 그 플래그를 켜서 다시는 하지 않는다(도중에 방을 떠나면 다음에 다시). 비워 두면 예전처럼 처음부터 열린 그림이다.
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

	[Header("열리는 모습 보여 주기(선택)")]
	[Tooltip("채우면, 문이 열린 뒤 이 방에 처음 들어올 때 카메라가 문으로 가서 열리는 모습을 보여 주고 이 플래그를 켠다(그 전까지 닫힌 그림). 비우면 처음부터 열린 그림이다.")]
	[FlagId(FlagRole.Sets)]
	[SerializeField] private string revealShownFlagId;

	[Tooltip("문이 열리는 순간 화면 위에 뜨는 알림(선택).")]
	[SerializeField] private string revealToast;

	[Tooltip("문이 열리는 순간 낼 소리(선택).")]
	[SerializeField] private AudioClip revealSfx;

	[Tooltip("방에 들어와 연출을 시작하기까지 기다리는 시간(초). 화면이 밝아지는 동안.")]
	[SerializeField, Min(0f)] private float revealDelay = 0.7f;

	[Tooltip("카메라가 도착한 뒤 문을 보여 주는 시간(초). 덜컹 흔들림과 열림이 이 안에 들어간다.")]
	[SerializeField, Min(0.5f)] private float revealHold = 1.8f;

	/// <summary>열리기 전에 닫힌 문이 덜컹거리는 시간(초)과 세기(칸).</summary>
	private const float RumbleSeconds = 0.55f;
	private const float RumbleAmount = 0.06f;

	/// <summary>다른 카메라 연출이 끝나기를 기다리는 가장 긴 시간(초). 넘으면 카메라 없이 그 자리에서 연다.</summary>
	private const float CameraRetrySeconds = 3f;

	private RoomExit _exit;
	private bool _open;
	private bool _applied;
	private Coroutine _shake;
	private Coroutine _pulse;
	private bool _holdClosed;
	private bool _revealing;
	private PlayerLogic _lockedPlayer;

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
		_holdClosed = NeedsReveal;

		// 이 문 안의 입구로 들어오는 중이면(문 너머에서 돌아왔다) 이미 지나온 문이니 보여 주지 않고 열린 채로 둔다.
		// (입구를 열린 그림 묶음 안에 둔 문은 닫힌 그림이면 입구가 꺼져 코기가 엉뚱한 곳에 나타나기도 한다.)
		if (_holdClosed && ArrivesThroughThisDoor())
		{
			GameFlags.Set(revealShownFlagId);
			_holdClosed = false;
		}

		Apply(VisualOpen, false);
	}

	private void Start()
	{
		if (_holdClosed)
		{
			StartCoroutine(Reveal());
		}
	}

	private void OnDisable()
	{
		_exit.Blocked -= OnBlocked;
		_shake = null;
		_pulse = null;
		_revealing = false;
		ReleasePlayer();

		// 코루틴이 연출 도중에 멈추므로 위치와 크기를 원래대로 돌려 둔다.
		if (lockedVisual != null) lockedVisual.transform.localPosition = _lockedBasePosition;
		if (openVisual != null) openVisual.transform.localScale = _openBaseScale;
	}

	private void Update()
	{
		// 방 안에 있는 동안 문이 열렸으면(플래그가 막 켜졌다) 그 자리에서 보여 주기를 시작한다.
		if (!_holdClosed && !_revealing && NeedsReveal)
		{
			_holdClosed = true;
			StartCoroutine(Reveal());
		}

		bool open = VisualOpen;
		if (open != _open)
		{
			Apply(open, true);
		}
	}

	/// <summary>문이 열렸는데(조건 플래그) 아직 열리는 모습을 보여 주지 않았다.</summary>
	private bool NeedsReveal => !string.IsNullOrEmpty(revealShownFlagId) && _exit.IsUnlocked && !GameFlags.Has(revealShownFlagId);

	/// <summary>열린 그림을 보일지. 보여 주기를 기다리는 동안은 닫힌 그림이다(문 자체는 조건대로 열려 있다).</summary>
	private bool VisualOpen => _exit.IsUnlocked && !_holdClosed;

	// ------------------------------------------------------------------ 열리는 모습 보여 주기

	private IEnumerator Reveal()
	{
		_revealing = true;

		// 코기가 나타나고 화면이 밝아질 때까지 기다린다.
		PlayerLogic player = FindFirstObjectByType<PlayerLogic>();
		float waited = 0f;
		while (player == null && waited < 5f)
		{
			waited += Time.unscaledDeltaTime;
			yield return null;
			player = FindFirstObjectByType<PlayerLogic>();
		}

		// 방을 불러온 프레임은 길어서(불러오기 시간) 그 다음 프레임부터 센다.
		yield return null;
		float end = Time.unscaledTime + revealDelay;
		while (Time.unscaledTime < end)
		{
			yield return null;
		}

		// 열쇠를 얻고 문이 있는 방을 잠깐 보러 온 것이면 하지 않는다(실제로 들어올 때 다시 한다).
		if (KeyDoorVision.SuppressRoomEvents)
		{
			_revealing = false;
			yield break;
		}

		if (player != null)
		{
			player.LockMovement(this);
			_lockedPlayer = player;
		}

		CameraFocusShot shot = null;
		if (CameraFocusShot.TryGetRendererBounds(new[] { transform }, out Bounds bounds))
		{
			CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
			settings.MoveSeconds = 1f;
			settings.HoldSeconds = revealHold;
			settings.ReturnSeconds = 0.8f;

			// 앞 연출(방에 들어올 때의 이벤트 등)의 카메라가 아직 돌고 있으면 잠깐 기다렸다가 다시 시도한다.
			float retried = 0f;
			while (true)
			{
				shot = CameraFocusShot.BeginShot(this, bounds, player, () => StartCoroutine(OpenWithRumble()), settings);
				if (shot != null || retried >= CameraRetrySeconds)
				{
					break;
				}

				retried += Time.unscaledDeltaTime;
				yield return null;
			}
		}

		if (shot == null)
		{
			// 카메라가 없거나 끝내 비지 않으면 그 자리에서 연다.
			yield return OpenWithRumble();
		}
		else
		{
			while (shot != null)
			{
				yield return null;
			}
		}

		GameFlags.Set(revealShownFlagId);
		_holdClosed = false;
		_revealing = false;
		ReleasePlayer();
	}

	// 카메라가 도착하면: 닫힌 문이 덜컹거리다가 열린 그림으로 바뀌며 반짝인다(Update가 Apply로 바꾼다).
	private IEnumerator OpenWithRumble()
	{
		if (lockedVisual != null && lockedVisual.activeInHierarchy)
		{
			Transform target = lockedVisual.transform;
			float elapsed = 0f;
			while (elapsed < RumbleSeconds)
			{
				elapsed += Time.unscaledDeltaTime;
				float jitter = Mathf.Sin(elapsed * 90f) * RumbleAmount * (0.6f + 0.4f * Mathf.Clamp01(elapsed / RumbleSeconds));
				target.localPosition = _lockedBasePosition + Vector3.right * jitter;
				yield return null;
			}

			target.localPosition = _lockedBasePosition;
		}

		_holdClosed = false;
		if (revealSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(revealSfx);
		}

		if (!string.IsNullOrEmpty(revealToast))
		{
			HudOverlay.Toast(revealToast, 3f);
		}
	}

	// 코기가 나타날 입구(방 이동으로 예약된 것, 없으면 이 방에 마지막으로 들어온 것)가 이 문 안의 입구인가.
	private bool ArrivesThroughThisDoor()
	{
		string id = GameSession.PendingEntranceId;
		if (string.IsNullOrEmpty(id)
			&& !GameSession.TryGetLastEntrance(gameObject.scene.name, out id))
		{
			return false;
		}

		foreach (RoomEntrance entrance in GetComponentsInChildren<RoomEntrance>(true))
		{
			if (entrance.EntranceId == id)
			{
				return true;
			}
		}

		return false;
	}

	private void ReleasePlayer()
	{
		if (_lockedPlayer != null)
		{
			_lockedPlayer.UnlockMovement(this);
		}

		_lockedPlayer = null;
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
