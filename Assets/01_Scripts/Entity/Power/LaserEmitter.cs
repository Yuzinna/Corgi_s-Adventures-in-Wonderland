using UnityEngine;

/// <summary>
/// 빛 대포. 전원이 들어온 동안 앞(루트의 오른쪽, 회전으로 방향을 정한다)으로 빛줄기(<see cref="Laser"/>)를 쏜다.
/// <see cref="IPowerable"/>이라 레버(<see cref="PowerSwitch"/>), 발판 스위치(<see cref="PressurePlate"/>), 수정(<see cref="ColorCrystal"/>),
/// 빛 받이(<see cref="LaserReceiver"/>)의 Targets에 넣어 켜고 끈다. 상자를 발판에 올려 쏘게 하려면 발판의 Power While Pressed를 켠다.
/// 아무것도 연결하지 않으면 <see cref="startPowered"/> 상태로 계속 있다.
///
/// 빛줄기는 코기를 다치게 하지 않는다. 단단한 것(지형, 상자, 쇠창살, 회색 벽, 나타난 색 발판)에서 멈추고 거울에서 꺾인다.
/// 루트는 1칸 단단한 블록(Ground)이라 벽이나 천장에 붙여 놓는다(빛줄기는 블록 앞면에서 시작한다).
/// 그림은 Tools/sprite_gen/make_light_beam.py, 프리팹은 메뉴 Corgi/Setup Light Beam Devices.
/// </summary>
public class LaserEmitter : MonoBehaviour, IPowerable
{
	[Header("빛줄기")]
	[Tooltip("쏘는 빛줄기(자식 Laser). 꺼져 있다가 전원이 들어오면 켜진다.")]
	[SerializeField] private Laser beam;

	[Tooltip("연결된 신호가 없을 때의 상태. 레버나 발판에 연결하면 그쪽의 시작 신호가 덮어쓴다.")]
	[SerializeField] private bool startPowered = true;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteOn;
	[SerializeField] private Sprite spriteOff;

	private bool _powered;
	private bool _initialized;

	/// <summary>지금 쏘고 있는지.</summary>
	public bool IsPowered => _powered;

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		if (beam == null)
		{
			beam = GetComponentInChildren<Laser>(true);
		}

		// 신호원(레버, 발판)의 Start가 먼저 SetPowered를 불렀으면 그 값을 따른다.
		if (!_initialized)
		{
			Apply(startPowered, true);
		}
	}

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		Apply(powered, !_initialized);
	}

	private void Apply(bool powered, bool force)
	{
		if (!force && powered == _powered)
		{
			return;
		}

		_initialized = true;
		_powered = powered;
		ApplyVisual();

		if (beam == null)
		{
			return;
		}

		if (powered)
		{
			// 막 끄는 중(TurnOffSequence의 코루틴)이면 그 코루틴이 다시 끄지 않게 한 번 끄고 켠다(끄면 코루틴이 멈춘다).
			beam.gameObject.SetActive(false);
			beam.gameObject.SetActive(true);
		}
		else if (beam.gameObject.activeInHierarchy)
		{
			// 반사된 토막까지 차례로 끈다.
			beam.TurnOffSequence();
		}
		else
		{
			beam.gameObject.SetActive(false);
		}
	}

	private void ApplyVisual()
	{
		if (spriteRenderer == null)
		{
			return;
		}

		Sprite sprite = _powered ? spriteOn : spriteOff;
		if (sprite != null && spriteRenderer.sprite != sprite)
		{
			spriteRenderer.sprite = sprite;
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.9f);
		Gizmos.DrawLine(transform.position, transform.position + transform.right * 3f);
	}
}
