using UnityEngine;

/// <summary>
/// 전원 문: 전원이 들어오면 위로 올라가 길이 열리고, 전원이 끊기면 내려와 막힌다(<see cref="invertSignal"/>로 반대로).
/// 색 수정(<see cref="ColorCrystal"/>)이나 전원 스위치(<see cref="PowerSwitch"/>)에 연결해 쓴다.
/// 수정에 연결할 때는 수정을 Hold로 둔다(빛이 닿아 있는 동안만 열리고 아니면 닫힌다, progress 3-55장). 레버에 연결하면 열린 채로 둘 수 있다.
///
/// 구조: 루트(이 컴포넌트) 아래에 움직이는 몸체 <see cref="body"/>(콜라이더 + 그림)를 둔다. 몸체가 닫힌 위치에서 <see cref="openOffset"/>만큼 움직이면 열린 것이다.
/// 닫히는 동안 코기나 상자가 문 아래에 있으면 끼우지 않도록 비킬 때까지 멈춰 있는다.
/// 방에 들어온 직후(<see cref="RoomStartGrace"/>, 0.3초)에 정해진 상태는 움직이지 않고 바로 그 자리에 놓이고 소리도 없다(빛 받이가 여는 문도 처음부터 열려 있다).
/// </summary>
public class PoweredGate : MonoBehaviour, IPowerable
{
	[Header("구조")]
	[Tooltip("움직이는 몸체(콜라이더와 그림). 비워 두면 첫 번째 자식을 쓴다. Kinematic Rigidbody2D가 있으면 그것으로 움직인다.")]
	[SerializeField] private Transform body;

	[Tooltip("열렸을 때 몸체가 닫힌 위치에서 움직이는 거리(루트 로컬 좌표). 몸체 크기보다 크게 잡으면 완전히 비켜난다.")]
	[SerializeField] private Vector2 openOffset = new Vector2(0f, 3f);

	[Tooltip("열리고 닫히는 속도(월드 유닛/초).")]
	[SerializeField, Min(0.1f)] private float speed = 5f;

	[Header("전원")]
	[Tooltip("시작할 때 전원이 들어와 있는지. 연결된 스위치나 수정이 시작 신호를 곧바로 보내므로 보통 끈다.")]
	[SerializeField] private bool startPowered;

	[Tooltip("켜면 반대로 동작한다: 전원이 들어오면 닫히고 끊기면 열린다.")]
	[SerializeField] private bool invertSignal;

	[Header("끼임 방지")]
	[Tooltip("닫히는 동안 이 레이어의 물체가 문 아래에 있으면 닫기를 멈춘다. 코기와 상자가 있는 레이어를 고른다.")]
	[SerializeField] private LayerMask crushCheckMask = ~0;

	private Rigidbody2D _bodyRb;
	private Collider2D[] _bodyColliders;
	private Vector2 _closedLocal;
	private float _open01;     // 0 닫힘 ~ 1 열림
	private bool _powered;
	private bool _heardOpen;   // 마지막으로 소리를 낸 방향(열림/닫힘)

	private readonly Collider2D[] _overlapBuffer = new Collider2D[8];

	/// <summary>0(닫힘) ~ 1(열림).</summary>
	public float Open01 => _open01;

	public bool IsPowered => _powered;

	private void Awake()
	{
		if (body == null && transform.childCount > 0)
		{
			body = transform.GetChild(0);
		}

		if (body == null)
		{
			enabled = false;
			Debug.LogWarning("[PoweredGate] 움직일 몸체(body)가 없습니다.", this);
			return;
		}

		_bodyRb = body.GetComponent<Rigidbody2D>();
		if (_bodyRb != null)
		{
			_bodyRb.bodyType = RigidbodyType2D.Kinematic;
		}

		_bodyColliders = body.GetComponentsInChildren<Collider2D>();
		_closedLocal = body.localPosition;
		_powered = startPowered;
		_open01 = TargetOpen() ? 1f : 0f;
		_heardOpen = TargetOpen();
		Place(_open01, true);
	}

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		_powered = powered;
	}

	private bool TargetOpen()
	{
		return _powered != invertSignal;
	}

	private void FixedUpdate()
	{
		if (body == null)
		{
			return;
		}

		// 열리기 시작할 때와 닫히기 시작할 때 소리(progress.md 3-97장). 방에 들어온 직후(RoomStartGrace)의 시작 신호에는 내지 않는다.
		bool open = TargetOpen();
		bool startGrace = RoomStartGrace.IsActive;
		if (open != _heardOpen)
		{
			_heardOpen = open;
			if (!startGrace)
			{
				GameSounds.Play(s => open ? s.poweredGateOpen : s.poweredGateClose);
			}
		}

		float target = open ? 1f : 0f;
		if (Mathf.Approximately(_open01, target))
		{
			return;
		}

		// 방에 들어온 직후에 정해진 상태는 움직이지 않고 바로 그 자리에 놓는다(빛 받이가 여는 문은 빛줄기가 닿기까지 몇 프레임 걸린다,
		// progress.md 3-105장). 닫는 쪽은 그 자리가 비어 있을 때만.
		if (startGrace && (target > _open01 || !IsBlockedAt(target)))
		{
			_open01 = target;
			Place(_open01, true);
			return;
		}

		float distance = Mathf.Max(0.01f, openOffset.magnitude);
		float step = speed * Time.fixedDeltaTime / distance;
		float next = Mathf.MoveTowards(_open01, target, step);

		// 닫히는 중이면 문이 내려올 자리에 코기나 상자가 있는지 먼저 본다(끼임 방지).
		if (next < _open01 && IsBlockedAt(next))
		{
			return;
		}

		_open01 = next;
		Place(_open01);
	}

	private void Place(float open01, bool instant = false)
	{
		Vector2 localPosition = _closedLocal + openOffset * open01;
		if (_bodyRb != null && Application.isPlaying && !instant)
		{
			Vector3 world = transform.TransformPoint(localPosition);
			_bodyRb.MovePosition(world);
		}
		else
		{
			body.localPosition = localPosition;
		}
	}

	private bool IsBlockedAt(float open01)
	{
		if (_bodyColliders == null)
		{
			return false;
		}

		// 몸체가 그 자리로 갔을 때 닿을 영역을 현재 콜라이더 크기로 본다.
		Vector3 worldTarget = transform.TransformPoint(_closedLocal + openOffset * open01);
		Vector3 shift = worldTarget - body.position;
		ContactFilter2D filter = new ContactFilter2D { useLayerMask = true, layerMask = crushCheckMask, useTriggers = false };

		for (int i = 0; i < _bodyColliders.Length; i++)
		{
			Collider2D col = _bodyColliders[i];
			if (col == null || !col.enabled || col.isTrigger)
			{
				continue;
			}

			Bounds bounds = col.bounds;
			Vector2 center = (Vector2)bounds.center + (Vector2)shift;
			int count = Physics2D.OverlapBox(center, bounds.size * 0.96f, 0f, filter, _overlapBuffer);
			for (int j = 0; j < count; j++)
			{
				Collider2D other = _overlapBuffer[j];
				if (other == null || other.transform.IsChildOf(transform))
				{
					continue;
				}

				Rigidbody2D rb = other.attachedRigidbody;
				if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
				{
					return true;
				}
			}
		}

		return false;
	}

	private void OnDrawGizmosSelected()
	{
		Transform b = body != null ? body : (transform.childCount > 0 ? transform.GetChild(0) : null);
		if (b == null)
		{
			return;
		}

		Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
		Vector3 closed = Application.isPlaying ? transform.TransformPoint(_closedLocal) : b.position;
		Gizmos.DrawLine(closed, closed + transform.TransformVector(openOffset));
	}
}
