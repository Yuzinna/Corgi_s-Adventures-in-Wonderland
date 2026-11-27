using UnityEngine;

/// <summary>
/// 엘리베이터 호출 발판. 엘리베이터(<see cref="Elevator"/>)의 자식으로 두고, 층마다 하나씩 통로 옆 바닥에 놓는다.
/// 코기가 밟고 있는 동안 엘리베이터가 반대쪽 끝에 서 있으면 이 층(<see cref="End"/>)으로 불러온다(전원이 있을 때만).
/// 밟는 것만으로 부르므로 E 입력이 없다. 그림은 바닥에 박힌 판이고 밟으면 1px 내려간다. 충돌은 없다(트리거).
/// y는 엘리베이터가 층 높이에 자동으로 맞추므로 x만 옮긴다.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class ElevatorCallPlate : MonoBehaviour
{
	[Tooltip("이 발판이 있는 층. 아래층이면 Bottom, 위층이면 Top.")]
	[SerializeField] private ElevatorEnd end;

	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteUp;
	[SerializeField] private Sprite spriteDown;

	[Tooltip("밟는 순간 나는 소리.")]
	[SerializeField] private AudioClip pressSfx;

	[Range(0f, 1f)]
	[SerializeField] private float sfxVolume = 0.7f;

	private readonly Collider2D[] _buffer = new Collider2D[8];
	private Elevator _elevator;
	private BoxCollider2D _box;
	private bool _pressed;

	public ElevatorEnd End => end;

	/// <summary>코기가 밟고 있다(시험과 디버깅용).</summary>
	public bool IsPressed => _pressed;

	private void Reset()
	{
		BoxCollider2D box = GetComponent<BoxCollider2D>();
		box.isTrigger = true;
		box.size = new Vector2(0.9f, 0.4f);
		box.offset = new Vector2(0f, 0.2f);
	}

	private void Awake()
	{
		_elevator = GetComponentInParent<Elevator>();
		_box = GetComponent<BoxCollider2D>();
		ApplyVisual();
	}

	private void FixedUpdate()
	{
		bool pressed = IsPlayerOnPlate();
		if (pressed != _pressed)
		{
			_pressed = pressed;
			ApplyVisual();
			if (pressed && pressSfx != null && SfxManager.Instance != null)
			{
				SfxManager.Instance.PlaySfx(pressSfx, sfxVolume);
			}
		}

		// 밟고 있는 동안 계속 부른다: 엘리베이터가 움직이는 중이었다면 도착한 뒤에 온다.
		if (_pressed && _elevator != null)
		{
			_elevator.Call(end);
		}
	}

	private bool IsPlayerOnPlate()
	{
		if (_box == null || !_box.enabled)
		{
			return false;
		}

		Bounds bounds = _box.bounds;
		ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
		int count = Physics2D.OverlapBox(bounds.center, bounds.size, 0f, filter, _buffer);
		for (int i = 0; i < count; i++)
		{
			Rigidbody2D body = _buffer[i].attachedRigidbody;
			if (body != null && body.GetComponent<PlayerLogic>() != null)
			{
				return true;
			}
		}

		return false;
	}

	private void ApplyVisual()
	{
		if (spriteRenderer == null)
		{
			return;
		}

		Sprite sprite = _pressed ? spriteDown : spriteUp;
		if (sprite != null)
		{
			spriteRenderer.sprite = sprite;
		}
	}
}
