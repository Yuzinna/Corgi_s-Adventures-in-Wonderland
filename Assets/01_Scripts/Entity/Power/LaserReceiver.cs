using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 빛 받이. 빛줄기(<see cref="Laser"/>)가 닿아 있는 동안 연결된 <see cref="IPowerable"/>(Targets)에 전원을 넣는다.
/// 빛 대포(<see cref="LaserEmitter"/>)에서 받이까지 빔이 이어져야 문, 쇠창살, 엘리베이터, 이동 발판이 움직인다.
/// 빔은 상자, 쇠창살, 회색 벽, 나타난 색 발판에 막히고 거울에서 꺾인다.
///
/// - Hold(기본): 빔이 닿는 동안만 켜진다. 떨어지면 <see cref="releaseDelay"/> 뒤 꺼진다.
/// - <see cref="latch"/>: 한 번 닿으면 계속 켜져 있다. 탐험형 방에서는 문으로 나갔다 와도 켜진 채다(방 기억, <see cref="IRememberedDevice"/>).
///   엘리베이터처럼 한 번 연결해 두고 쓰는 장치에 쓴다.
/// - <see cref="invertSignal"/>: 빔이 닿으면 대상을 끈다(전기벽, 톱날, 쿵쿵이를 멈춘다).
///
/// 루트는 1칸 단단한 블록(Ground)이라 벽, 바닥, 천장에 붙여 놓는다. 빔은 어느 면에 닿아도 된다.
/// 카메라 연출(<see cref="focus"/>, progress.md 3-94장): 레버처럼 켜지거나 꺼지면 카메라가 대상으로 가서 그 모습을 보여 준다(기본은 이 방에서 처음 한 번).
/// 처음부터 빛이 닿아 있던 받이, 불꽃이 거울이나 레버를 쳐서 오가는 박자 받이는 보여 주지 않는다. 자세한 규칙은 <see cref="DeviceFocus"/>.
/// 방에 들어온 직후(<see cref="RoomStartGrace"/>)에 빛이 닿으면 소리도 내지 않고, 연결된 쇠창살과 문은 움직이지 않고 그 상태로 놓인다.
/// 그림은 Tools/sprite_gen/make_light_beam.py, 프리팹은 메뉴 Corgi/Setup Light Beam Devices.
/// </summary>
public class LaserReceiver : MonoBehaviour, ILaserTarget, IRememberedDevice
{
	[Header("연결")]
	[Tooltip("신호를 받을 장치. IPowerable을 구현한 컴포넌트(PoweredGate, IronGate, Elevator, PoweredMover, ElectricBarrier 등)를 끌어다 놓는다.")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Tooltip("켜면 신호를 뒤집는다: 빔이 닿으면 대상의 전원을 끈다(전기벽, 톱날을 멈출 때).")]
	[SerializeField] private bool invertSignal;

	[Tooltip("켜면 한 번 빔이 닿은 뒤로 계속 켜져 있다(문으로 나갔다 와도). 끄면 닿는 동안만.")]
	[SerializeField] private bool latch;

	[Tooltip("빔이 떨어진 뒤 꺼질 때까지의 시간(초). 상자를 밀며 빔이 흔들릴 때 신호가 깜빡이지 않게 한다.")]
	[SerializeField, Min(0f)] private float releaseDelay = 0.15f;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteOff;
	[SerializeField] private Sprite spriteOn;

	[Header("소리")]
	[SerializeField] private AudioClip onSfx;
	[SerializeField] private AudioClip offSfx;

	[Header("이벤트")]
	[Tooltip("켜지거나 꺼질 때 호출된다(연출 연결용). 인자는 켜짐 여부.")]
	[SerializeField] private UnityEvent<bool> onStateChanged = new UnityEvent<bool>();

	[Header("카메라 연출")]
	[Tooltip("켜지거나 꺼지면 카메라가 연결된 대상으로 가서 그 모습을 보여 주고 돌아온다(레버와 같은 연출).")]
	[SerializeField] private DeviceFocus focus = new DeviceFocus();

	private int _beams;
	private bool _lit;
	private float _lastBeamTime = float.NegativeInfinity;
	private bool _awoken;
	private bool _remembered;

	/// <summary>지금 켜져 있는지.</summary>
	public bool IsLit => _lit;

	/// <inheritdoc/>
	public bool IsChangedFromStart => _awoken ? latch && _lit : _remembered;

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		_awoken = true;
		if (_remembered && latch)
		{
			_lit = true;
		}

		ApplyVisual();
	}

	/// <inheritdoc/>
	public void RestoreRemembered(bool changed)
	{
		_remembered = changed;
		if (_awoken && changed && latch)
		{
			_lit = true;
			ApplyVisual();
		}
	}

	private void Start()
	{
		// 대상의 Awake가 모두 끝난 뒤 시작 신호를 보낸다.
		SendSignal();
		focus.OnRoomStart();
	}

	/// <inheritdoc/>
	public void SetLaserPower(bool powerOn)
	{
		_beams = Mathf.Max(0, _beams + (powerOn ? 1 : -1));
		if (powerOn)
		{
			_lastBeamTime = Time.time;
			SetLit(true);
		}
	}

	private void Update()
	{
		if (!_lit || latch)
		{
			return;
		}

		if (_beams > 0)
		{
			_lastBeamTime = Time.time;
			return;
		}

		if (Time.time - _lastBeamTime >= releaseDelay)
		{
			SetLit(false);
		}
	}

	private void SetLit(bool lit)
	{
		if (_lit == lit)
		{
			return;
		}

		_lit = lit;
		ApplyVisual();

		// 방에 들어온 직후(RoomStartGrace)에 빛이 닿은 것은 처음부터 켜져 있던 것으로 보고 소리를 내지 않는다(빛줄기는 거울마다 한 프레임 늦게 닿는다).
		if (!RoomStartGrace.IsActive)
		{
			PlaySfx(lit ? onSfx : offSfx);
		}
		onStateChanged.Invoke(lit);

		// 카메라가 대상으로 가는 중이면 도착할 때 지금 상태를 보낸다. 연출을 시작하지 않았으면 바로 보낸다.
		if (!focus.IsFocusing && !focus.TryBegin(this, targets, SendSignal))
		{
			SendSignal();
		}
	}

	private void SendSignal()
	{
		PowerTargets.Send(targets, _lit != invertSignal);
	}

	private void ApplyVisual()
	{
		if (spriteRenderer == null)
		{
			return;
		}

		Sprite sprite = _lit ? spriteOn : spriteOff;
		if (sprite != null && spriteRenderer.sprite != sprite)
		{
			spriteRenderer.sprite = sprite;
		}
	}

	private static void PlaySfx(AudioClip clip)
	{
		if (clip != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip);
		}
	}

	private void OnValidate()
	{
		PowerTargets.Validate(targets, this);
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.9f);
		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] != null)
			{
				Gizmos.DrawLine(transform.position, targets[i].transform.position);
			}
		}
	}
}
