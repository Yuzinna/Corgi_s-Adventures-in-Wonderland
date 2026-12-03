using System.Collections;
using UnityEngine;

/// <summary>
/// 허브에서 슬라임 공을 만나 동료로 맞이하는 장면. 슬라임 공 오브젝트(트리거 콜라이더, 레이어 Interactable)에 붙인다.
/// 가까이서 E를 누르면
///   1) 만남 대사창(meetLines)
///   2) 대사가 닫히면 슬라임이 코기 어깨로 호를 그리며 날아가 올라탄다(이 동안 코기는 움직일 수 없다)
///   3) 어깨에 닿는 순간 FlagIds.CompanionSlimeJoined를 켠다 → 어깨 위의 PlayerCompanionSlime이 보이고 색 번짐을 쓸 수 있다
///   4) 합류 안내 대사창(joinedLines) 뒤에 이 오브젝트가 사라진다.
/// 슬라임 없이 허브를 지나 초원으로 가지 못하게, 허브에 슬라임 없이 들어오면 이벤트(HubRoom/HubEvents/SlimeMeeting_Forced의
/// SlimeMeetingStep)가 <see cref="PlayApproachMeeting"/>을 부른다: 슬라임이 먼저 코기 앞으로 통통 튀어 와서(approachLines) 같은 합류 장면을 한다.
/// 이미 합류했으면(플래그가 켜져 있으면) 처음부터 보이지 않는다. 플래그는 세이브 포인트에서 저장된다.
/// 문구는 임시다(허브 NPC 구성이 정해지면 인스펙터에서 바꾼다).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SlimeMeeting : MonoBehaviour, IInteractable
{
	[Header("문구")]
	[Tooltip("처음 말을 걸었을 때. E로 한 줄씩 넘긴다.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] meetLines =
	{
		"길가에서 파란 공이 통통 튀고 있다.",
		"…슬라임 공이다. 코기가 쫓아오던 바로 그 공이다.",
		"가까이 다가가자 슬라임이 코기를 빤히 올려다본다.",
		"작은 몸이 포옥, 하고 떨린다. 따라오고 싶은 것 같다.",
	};

	[Tooltip("슬라임이 어깨에 올라탄 뒤. 능력(색 번짐) 안내.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] joinedLines =
	{
		"슬라임이 폴짝 뛰어 코기의 어깨 위에 올라탔다.",
		"이제 슬라임의 힘으로 주변에 색을 번지게 할 수 있다. 쓰는 키는 화면 왼쪽 아래 능력 줄에 표시된다.",
	};

	[Tooltip("슬라임이 먼저 코기 앞으로 다가왔을 때(허브에 슬라임 없이 들어온 이벤트, PlayApproachMeeting). E로 한 줄씩 넘긴다.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] approachLines =
	{
		"파란 공 하나가 통통 튀며 코기에게 다가온다.",
		"…슬라임 공이다. 코기가 쫓아오던 바로 그 공이다.",
		"슬라임이 코기 앞에 멈춰 서서 빤히 올려다본다.",
		"작은 몸이 포옥, 하고 떨린다. 따라오고 싶은 것 같다.",
	};

	[Tooltip("합류했을 때 화면 위에 잠깐 뜨는 알림. 비우면 띄우지 않는다.")]
	[SerializeField] private string joinedToast = "슬라임이 동료가 되었다";

	[Header("그림")]
	[Tooltip("비워 두면 자식에서 찾는다. 위아래로 통통 튀는 것은 이 그림만이고 콜라이더는 움직이지 않는다.")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite[] idleFrames;
	[SerializeField] private float idleFrameRate = 6f;
	[Tooltip("어깨로 날아가는 동안 쓰는 프레임. 비어 있으면 idle 프레임을 쓴다.")]
	[SerializeField] private Sprite[] flyFrames;
	[SerializeField] private float flyFrameRate = 12f;

	[Header("움직임")]
	[Tooltip("가만히 있을 때 통통 튀는 높이와 주기.")]
	[SerializeField] private float bobHeight = 0.12f;
	[SerializeField] private float bobPeriod = 1.1f;
	[Tooltip("어깨로 날아가는 시간(초)과 호의 높이.")]
	[SerializeField] private float hopDuration = 0.8f;
	[SerializeField] private float hopArcHeight = 1.2f;

	[Header("먼저 다가오기 (PlayApproachMeeting)")]
	[Tooltip("코기가 바라보는 쪽으로 몇 칸 앞에 내려앉는가.")]
	[SerializeField] private float approachDistance = 1.3f;
	[Tooltip("슬라임 중심이 바닥 위 몇 칸에 있는가(허브 배치는 0.5). 코기의 발 높이에 더해 내려앉을 높이를 정한다.")]
	[SerializeField] private float approachGroundOffset = 0.5f;
	[Tooltip("한 번 통통 튈 때 가는 거리(칸), 걸리는 시간(초), 높이(칸).")]
	[SerializeField] private float approachHopLength = 1.6f;
	[SerializeField] private float approachHopSeconds = 0.32f;
	[SerializeField] private float approachHopHeight = 0.6f;
	[Tooltip("내려앉은 뒤 대사가 나오기 전까지 기다리는 시간(초).")]
	[SerializeField] private float approachPause = 0.35f;

	private PlayerLogic _player;
	private Vector3 _spriteBasePosition;
	private float _frameTimer;
	private int _frameIndex;
	private bool _busy;
	private bool _joinStarted;
	private PlayerLogic _lockedPlayer;

	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		}

		if (spriteRenderer != null)
		{
			_spriteBasePosition = spriteRenderer.transform.localPosition;
		}
	}

	private void Start()
	{
		// 이미 합류한 뒤(저장을 불러왔거나 방을 다시 열었을 때)에는 슬라임 공이 없다.
		if (GameFlags.Has(FlagIds.CompanionSlimeJoined))
		{
			gameObject.SetActive(false);
		}
	}

	private void Update()
	{
		if (_busy || spriteRenderer == null)
		{
			return;
		}

		AnimateFrames(idleFrames, idleFrameRate);

		float bob = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI / Mathf.Max(0.1f, bobPeriod))) * bobHeight;
		spriteRenderer.transform.localPosition = _spriteBasePosition + Vector3.up * bob;

		// 코기가 가까이 있으면 그쪽을 본다.
		if (_player == null)
		{
			_player = FindFirstObjectByType<PlayerLogic>();
		}

		if (_player != null)
		{
			float dx = _player.transform.position.x - transform.position.x;
			if (Mathf.Abs(dx) > 0.2f)
			{
				spriteRenderer.flipX = dx < 0f;
			}
		}
	}

	public void Interact(PlayerLogic player)
	{
		if (_busy || player == null)
		{
			return;
		}

		_busy = true;
		_joinStarted = false;
		DialogueBox.Show(meetLines, () =>
		{
			_joinStarted = true;
			StartCoroutine(JoinRoutine(player));
		}, player);

		// 대화창이 열리지 못했고(문구가 비었거나 이미 다른 대화 중) 장면도 시작되지 않았으면 다음 E를 받을 수 있게 한다.
		if (!DialogueBox.IsOpen && !_joinStarted)
		{
			_busy = false;
		}
	}

	/// <summary>
	/// 슬라임이 먼저 코기 앞으로 통통 튀어 와서 만남 대사(approachLines) → 어깨로 올라탐(합류) → 합류 대사까지 하고 끝난다.
	/// 허브에 슬라임 없이 들어왔을 때의 이벤트(SlimeMeetingStep)가 부른다. 부르는 쪽(StoryEvent)이 끝까지 구동하므로
	/// 마지막에 이 오브젝트가 꺼져도 끊기지 않는다. 이미 합류했거나 다른 장면 중이면 바로 끝난다.
	/// </summary>
	public IEnumerator PlayApproachMeeting(PlayerLogic player)
	{
		if (player == null || _busy || !isActiveAndEnabled || GameFlags.Has(FlagIds.CompanionSlimeJoined))
		{
			yield break;
		}

		_busy = true;
		_joinStarted = true;
		yield return ApproachRoutine(player);

		bool closed = false;
		DialogueBox.Show(approachLines, () => closed = true, player);
		while (!closed && DialogueBox.IsOpen)
		{
			yield return null;
		}

		yield return JoinRoutine(player);
	}

	private IEnumerator ApproachRoutine(PlayerLogic player)
	{
		if (spriteRenderer != null)
		{
			spriteRenderer.transform.localPosition = _spriteBasePosition;
		}

		float hopLength = Mathf.Max(0.2f, approachHopLength);
		float elapsedTotal = 0f;
		Vector3 end = ApproachSpot(player);

		// 통통 튈 때마다 코기 쪽을 다시 잰다(방에 막 들어온 코기가 아직 내려앉는 중이어도 실제로 선 자리 앞에 내려앉는다).
		for (int guard = 0; guard < 64; guard++)
		{
			Vector3 from = transform.position;
			end = ApproachSpot(player);
			float remaining = Vector2.Distance(from, end);
			if (remaining < 0.02f)
			{
				break;
			}

			int hopsLeft = Mathf.Max(1, Mathf.CeilToInt(remaining / hopLength));
			Vector3 to = Vector3.Lerp(from, end, 1f / hopsLeft);

			// 코기 자리에는 내려앉지 않는다: 코기를 넘어가는 한 번을 길고 높게 뛴다.
			float playerX = player.transform.position.x;
			if (hopsLeft > 1 && Mathf.Abs(to.x - playerX) < approachDistance * 0.7f)
			{
				to = Vector3.Lerp(from, end, Mathf.Min(1f, 2f / hopsLeft));
			}

			float scale = Mathf.Max(1f, Vector2.Distance(from, to) / hopLength);
			float height = approachHopHeight * scale;
			if (Mathf.Sign(from.x - playerX) != Mathf.Sign(to.x - playerX))
			{
				height = Mathf.Max(height, approachHopHeight * 2f);
			}

			float hopSeconds = Mathf.Max(0.05f, approachHopSeconds) * scale;
			float elapsed = 0f;
			while (elapsed < hopSeconds)
			{
				elapsed += Time.deltaTime;
				elapsedTotal += Time.deltaTime;
				float t = Mathf.Clamp01(elapsed / hopSeconds);
				Vector3 position = Vector3.Lerp(from, to, t);
				position.y += Mathf.Sin(t * Mathf.PI) * height;
				transform.position = position;

				if (spriteRenderer != null)
				{
					spriteRenderer.flipX = to.x < from.x;
					AnimateFly(elapsedTotal);
				}

				yield return null;
			}

			transform.position = to;
		}

		transform.position = end;
		if (spriteRenderer != null)
		{
			// 내려앉으면 코기를 본다(flipX = 왼쪽을 봄).
			spriteRenderer.flipX = player.transform.position.x < end.x;
			if (idleFrames != null && idleFrames.Length > 0)
			{
				_frameIndex = 0;
				spriteRenderer.sprite = idleFrames[0];
			}
		}

		yield return new WaitForSeconds(Mathf.Max(0f, approachPause));
	}

	// 코기가 바라보는 쪽 앞, 코기의 발 높이 + approachGroundOffset.
	private Vector3 ApproachSpot(PlayerLogic player)
	{
		Vector3 playerPosition = player.transform.position;
		float side = player.FacingDir < 0 ? -1f : 1f;
		Collider2D body = player.GetComponent<Collider2D>();
		float feetY = body != null ? body.bounds.min.y : playerPosition.y;
		return new Vector3(playerPosition.x + side * approachDistance, feetY + approachGroundOffset, transform.position.z);
	}

	private IEnumerator JoinRoutine(PlayerLogic player)
	{
		// 대화창은 닫히면서 자기 몫의 이동 잠금을 풀기 때문에, 날아가는 동안 이 오브젝트 몫의 잠금을 건다.
		player.LockMovement(this);
		_lockedPlayer = player;

		PlayerCompanionSlime companion = player.GetComponentInChildren<PlayerCompanionSlime>(true);
		Vector3 start = spriteRenderer != null ? spriteRenderer.transform.position : transform.position;

		float elapsed = 0f;
		float duration = Mathf.Max(0.1f, hopDuration);
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * t * (3f - 2f * t);

			// 코기가 가만히 서 있지만, 어깨 위치는 코기 방향(FacingDir)에 따라 달라지므로 매 프레임 다시 읽는다.
			Vector3 target = companion != null ? companion.ShoulderPosition : player.transform.position + Vector3.up * 0.6f;
			Vector3 position = Vector3.Lerp(start, target, eased);
			position.y += Mathf.Sin(eased * Mathf.PI) * hopArcHeight;

			if (spriteRenderer != null)
			{
				spriteRenderer.transform.position = position;
				spriteRenderer.flipX = target.x < start.x;
				AnimateFly(elapsed);
			}

			yield return null;
		}

		// 어깨에 닿았다: 합류. 어깨 위의 슬라임이 그 자리에 나타나므로 이쪽 그림은 바로 숨긴다.
		GameFlags.Set(FlagIds.CompanionSlimeJoined);
		GameSounds.Play(s => s.abilityGet); // 합류와 함께 색 번짐을 얻는다(progress.md 3-97장).
		if (spriteRenderer != null)
		{
			spriteRenderer.enabled = false;
		}

		if (!string.IsNullOrEmpty(joinedToast))
		{
			HudOverlay.Toast(joinedToast, 3f);
		}

		yield return new WaitForSeconds(0.45f);

		// 합류 대사가 닫힐 때까지 기다린다(대화창이 열리지 못했으면 바로 넘어가 코기가 갇히지 않는다).
		// PlayApproachMeeting을 부른 이벤트가 이 대사가 끝난 뒤에 끝나도록 콜백 대신 여기서 기다린다.
		bool closed = false;
		DialogueBox.Show(joinedLines, () => closed = true, player);
		while (!closed && DialogueBox.IsOpen)
		{
			yield return null;
		}

		ReleasePlayer();
		gameObject.SetActive(false);
	}

	private void ReleasePlayer()
	{
		if (_lockedPlayer != null)
		{
			_lockedPlayer.UnlockMovement(this);
		}

		_lockedPlayer = null;
	}

	private void OnDisable()
	{
		// 합류 연출 도중에 방을 떠나거나 오브젝트가 꺼져도 플레이어가 잠긴 채로 남지 않게 한다. 정상 종료 때는 이미 풀려 있어 아무 일도 하지 않는다.
		ReleasePlayer();
		_busy = false;
	}

	private void AnimateFrames(Sprite[] frames, float rate)
	{
		if (spriteRenderer == null || frames == null || frames.Length == 0)
		{
			return;
		}

		if (frames.Length > 1 && rate > 0f)
		{
			_frameTimer += Time.deltaTime;
			float interval = 1f / rate;
			while (_frameTimer >= interval)
			{
				_frameTimer -= interval;
				_frameIndex = (_frameIndex + 1) % frames.Length;
			}
		}

		spriteRenderer.sprite = frames[Mathf.Clamp(_frameIndex, 0, frames.Length - 1)];
	}

	private void AnimateFly(float elapsed)
	{
		Sprite[] frames = (flyFrames != null && flyFrames.Length > 0) ? flyFrames : idleFrames;
		if (spriteRenderer == null || frames == null || frames.Length == 0)
		{
			return;
		}

		int index = flyFrameRate > 0f ? (int)(elapsed * flyFrameRate) % frames.Length : 0;
		spriteRenderer.sprite = frames[index];
	}
}
