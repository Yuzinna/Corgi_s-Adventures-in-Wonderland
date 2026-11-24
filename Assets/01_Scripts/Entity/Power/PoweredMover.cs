using UnityEngine;

/// <summary>
/// 전원 이동 발판: 전원이 있는 동안 두 지점 사이를 왕복하고, 전원이 끊기면 그 자리에서 멈춘다(<see cref="invertSignal"/>로 반대로).
/// 색 수정(<see cref="ColorCrystal"/>, 특히 Hold)에 연결하면 "번짐이 닿아 있는 동안만 움직이는 발판"이 된다.
///
/// 코기는 매 물리 프레임 X속도를 직접 정하므로 발판이 움직여도 저절로 실려 가지 않는다.
/// 그래서 발판이 움직인 만큼 위에 올라선 코기와 상자를 함께 옮긴다(<see cref="carryRiders"/>).
/// 기존 MovingBlock은 건드리지 않았다(Last/ 맵이 쓴다).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PoweredMover : MonoBehaviour, IPowerable
{
	[Header("이동")]
	[Tooltip("시작 위치에서 반대쪽 끝까지의 이동량(월드 좌표계의 방향과 거리).")]
	[SerializeField] private Vector2 travel = new Vector2(4f, 0f);

	[Tooltip("이동 속도(월드 유닛/초).")]
	[SerializeField, Min(0.1f)] private float speed = 2f;

	[Tooltip("양 끝에서 멈추는 시간(초).")]
	[SerializeField, Min(0f)] private float endPause = 0.4f;

	[Header("전원")]
	[Tooltip("시작할 때 전원이 들어와 있는지. 연결된 수정이나 스위치가 시작 신호를 곧바로 보내므로 보통 끈다.")]
	[SerializeField] private bool startPowered;

	[Tooltip("켜면 반대로 동작한다: 전원이 끊기면 움직이고 들어오면 멈춘다.")]
	[SerializeField] private bool invertSignal;

	[Header("싣기")]
	[Tooltip("발판 위에 올라선 코기와 상자를 함께 옮긴다.")]
	[SerializeField] private bool carryRiders = true;

	[Tooltip("싣는 대상을 찾는 레이어. 코기와 상자가 있는 레이어를 고른다.")]
	[SerializeField] private LayerMask riderMask = ~0;

	private Rigidbody2D _rb;
	private Collider2D _collider;
	private Vector2 _origin;
	private float _t;            // 0 시작 지점 ~ 1 반대쪽 끝
	private int _direction = 1;
	private float _pauseRemaining;
	private bool _powered;
	private readonly Collider2D[] _riderBuffer = new Collider2D[8];

	public bool IsPowered => _powered;

	private void Awake()
	{
		_rb = GetComponent<Rigidbody2D>();
		_rb.bodyType = RigidbodyType2D.Kinematic;
		_rb.interpolation = RigidbodyInterpolation2D.Interpolate;
		_collider = GetComponent<Collider2D>();
		_origin = _rb.position;
		_powered = startPowered;
	}

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		_powered = powered;
	}

	private void FixedUpdate()
	{
		bool moving = _powered != invertSignal;
		if (!moving)
		{
			return;
		}

		float length = travel.magnitude;
		if (length < 0.001f)
		{
			return;
		}

		if (_pauseRemaining > 0f)
		{
			_pauseRemaining -= Time.fixedDeltaTime;
			return;
		}

		float nextT = _t + _direction * speed * Time.fixedDeltaTime / length;
		if (nextT >= 1f || nextT <= 0f)
		{
			nextT = Mathf.Clamp01(nextT);
			_direction = -_direction;
			_pauseRemaining = endPause;
		}

		Vector2 previous = _rb.position;
		Vector2 target = _origin + travel * nextT;
		Vector2 delta = target - previous;

		if (carryRiders && delta.sqrMagnitude > 0f)
		{
			CarryRiders(delta);
		}

		_rb.MovePosition(target);
		_t = nextT;
	}

	private void CarryRiders(Vector2 delta)
	{
		if (_collider == null)
		{
			return;
		}

		// 발판 윗면 바로 위의 얇은 띠에 닿아 있는 동적 물체를 찾는다.
		Bounds bounds = _collider.bounds;
		Vector2 center = new Vector2(bounds.center.x, bounds.max.y + 0.06f);
		Vector2 size = new Vector2(bounds.size.x * 0.96f, 0.14f);
		ContactFilter2D filter = new ContactFilter2D { useLayerMask = true, layerMask = riderMask, useTriggers = false };
		int count = Physics2D.OverlapBox(center, size, 0f, filter, _riderBuffer);

		for (int i = 0; i < count; i++)
		{
			Collider2D other = _riderBuffer[i];
			if (other == null || other.transform == transform)
			{
				continue;
			}

			Rigidbody2D rider = other.attachedRigidbody;
			if (rider != null && rider != _rb && rider.bodyType == RigidbodyType2D.Dynamic)
			{
				rider.position += delta;
			}
		}
	}

	private void OnDrawGizmosSelected()
	{
		Vector3 start = Application.isPlaying ? (Vector3)_origin : transform.position;
		Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
		Gizmos.DrawLine(start, start + (Vector3)travel);
		Gizmos.DrawWireSphere(start + (Vector3)travel, 0.15f);
	}
}
