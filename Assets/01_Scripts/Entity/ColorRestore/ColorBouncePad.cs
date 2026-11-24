using UnityEngine;

/// <summary>
/// 꽃 점프대: 위에서 밟으면 위로 튕겨 올린다. 코기와 상자가 튕긴다.
/// 같은 오브젝트에 <see cref="ColorRestoredObject"/>(ColorOnly)를 함께 두면 "색이 닿았을 때만 피어나는 점프대"가 된다
/// (회색일 때는 콜라이더가 꺼져 밟을 수 없고 윤곽뿐이다). 이 컴포넌트는 튕기는 것만 맡는다.
///
/// 방향은 오브젝트의 위쪽(transform.up)이다. 90도 돌려 벽 쪽 점프대로 쓸 수도 있다.
/// 튕김은 상대의 속도 중 이 방향 성분을 정해진 속도로 바꾼다(옆 속도는 그대로).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ColorBouncePad : MonoBehaviour
{
	[Header("튕김")]
	[Tooltip("튕겨 올리는 속도(월드 유닛/초). 값이 클수록 높이 올라간다. 코기의 일반 점프는 대략 이 정도의 첫 속도다.")]
	[SerializeField, Min(1f)] private float bounceSpeed = 14f;

	[Tooltip("연속 튕김을 막는 간격(초).")]
	[SerializeField, Min(0f)] private float cooldown = 0.15f;

	[Tooltip("윗면에서 이만큼(월드 유닛) 안쪽까지 겹쳐 닿아도 위에서 밟은 것으로 본다.")]
	[SerializeField, Min(0f)] private float topTolerance = 0.3f;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteIdle;
	[Tooltip("튕기는 순간 잠깐 보이는 눌린 그림(선택).")]
	[SerializeField] private Sprite spriteSquash;
	[SerializeField, Min(0.02f)] private float squashSeconds = 0.14f;

	[Header("소리")]
	[SerializeField] private AudioClip bounceSfx;

	private Collider2D _collider;
	private float _lastBounceTime = -10f;
	private float _squashEnd;

	private void Awake()
	{
		_collider = GetComponent<Collider2D>();
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}
	}

	private void Update()
	{
		if (spriteRenderer != null && spriteSquash != null && _squashEnd > 0f && Time.time >= _squashEnd)
		{
			_squashEnd = 0f;
			if (spriteIdle != null)
			{
				spriteRenderer.sprite = spriteIdle;
			}
		}
	}

	private void OnCollisionEnter2D(Collision2D collision)
	{
		TryBounce(collision);
	}

	private void OnCollisionStay2D(Collision2D collision)
	{
		// 이미 올라서 있는 상태에서 점프대가 깨어난 경우에도 튕긴다.
		TryBounce(collision);
	}

	private void TryBounce(Collision2D collision)
	{
		if (Time.time - _lastBounceTime < cooldown)
		{
			return;
		}

		Rigidbody2D body = collision.rigidbody;
		if (body == null || body.bodyType != RigidbodyType2D.Dynamic)
		{
			return;
		}

		Collider2D other = collision.collider;
		if (other.GetComponentInParent<PlayerLogic>() == null && other.GetComponentInParent<GravityObjectLogic>() == null)
		{
			return;
		}

		Vector2 direction = transform.up;
		if (!IsOnTop(other.bounds, direction))
		{
			return;
		}

		Vector2 velocity = body.linearVelocity;
		float along = Vector2.Dot(velocity, direction);
		velocity += direction * (bounceSpeed - along);
		body.linearVelocity = velocity;

		_lastBounceTime = Time.time;
		PlayFeedback();
	}

	/// <summary>상대의 아래쪽 끝이 점프대 윗면(방향 기준)보다 위에 있는지.</summary>
	private bool IsOnTop(Bounds otherBounds, Vector2 direction)
	{
		Bounds pad = _collider.bounds;
		float padSurface = Vector2.Dot(pad.center, direction) + Extent(pad, direction);
		float otherBottom = Vector2.Dot(otherBounds.center, direction) - Extent(otherBounds, direction);
		return otherBottom >= padSurface - topTolerance;
	}

	private static float Extent(Bounds bounds, Vector2 direction)
	{
		return Mathf.Abs(direction.x) * bounds.extents.x + Mathf.Abs(direction.y) * bounds.extents.y;
	}

	private void PlayFeedback()
	{
		if (spriteRenderer != null && spriteSquash != null)
		{
			spriteRenderer.sprite = spriteSquash;
			_squashEnd = Time.time + squashSeconds;
		}

		if (bounceSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(bounceSfx);
		}
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = new Color(1f, 0.6f, 0.9f, 0.9f);
		Vector3 start = transform.position;
		Gizmos.DrawLine(start, start + transform.up * 1.5f);
	}
}
