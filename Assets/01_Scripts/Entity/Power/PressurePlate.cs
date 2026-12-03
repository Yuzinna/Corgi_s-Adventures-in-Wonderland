using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 발판 스위치. 상자(기본은 코기도)가 올라가 있는 동안만 눌려서 연결된 <see cref="IPowerable"/>에 신호를 보내고, 떠나면 되돌린다.
///
/// - 기본은 "눌린 동안 대상의 전원을 끈다": 톱날(<see cref="RailSaw"/>), 전기벽과 가시덩굴(<see cref="ElectricBarrier"/>), 경로형 전기벽,
///   쿵쿵이(<see cref="GravityCrusher"/>)가 멈춘다. 상자를 올려 두고 그 사이에 지나가는 퍼즐용이다.
/// - <see cref="powerWhilePressed"/>를 켜면 반대로 눌린 동안 전원을 넣는다: 문(PoweredGate), 이동 발판, 쇠창살이 열리거나 움직인다.
///   이때 대상의 Start Powered는 꺼 둔다(어차피 시작 신호가 덮어쓴다).
///
/// 바닥에 묻힌 판이라 충돌체가 없다(상자 밀기, 낮은 턱 보정, 쿵쿵이, 전기벽과 부딪히지 않는다). 루트를 바닥 윗면, 두 칸의 경계(정수 x)에 놓는다.
/// 판 위 얇은 영역(<see cref="pressAreaSize"/>)에 "Cube" 태그(상자)나 "Player" 태그(코기)의 단단한 콜라이더가 있으면 눌린다.
/// 천장에 붙이려면 180도 돌린다(뒤집힌 상자와 코기가 누른다). 방 기억은 하지 않는다: 상자가 방에 들어올 때마다 처음 자리로 돌아오므로 발판도 떼어진 채 시작한다.
/// 한 대상에 레버나 수정과 함께 연결하면 나중에 보낸 신호가 이기므로 한 대상에는 한 장치만 연결한다.
/// 카메라 연출(<see cref="focus"/>, progress.md 3-94장): 레버처럼 눌리면 카메라가 대상으로 가서 꺼지거나 열리는 모습을 보여 준다(기본은 이 방에서 처음 한 번).
/// 떼어져 대상이 꺼질 때(<see cref="powerWhilePressed"/>: 문이 닫힌다)도 따로 처음 한 번 보여 준다(3-104장). 기본 발판이 떼어져 위험물이 다시 켜지는 것은 보여 주지 않는다.
/// 판 그림과 소리는 바로 바뀌고 대상의 신호만 카메라가 도착할 때 간다. 자세한 규칙은 <see cref="DeviceFocus"/>.
/// 그림은 Tools/sprite_gen/make_pressure_plate.py, 프리팹은 메뉴 Corgi/Setup Pressure Plate.
/// </summary>
public class PressurePlate : MonoBehaviour
{
	[Header("연결")]
	[Tooltip("신호를 받을 장치. IPowerable을 구현한 컴포넌트(RailSaw, ElectricBarrier, GravityCrusher, PoweredGate, IronGate 등)를 끌어다 놓는다.")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Tooltip("끄면(기본) 눌린 동안 대상의 전원을 끈다: 톱날, 전기벽, 쿵쿵이가 멈춘다. 켜면 눌린 동안 전원을 넣는다: 문, 이동 발판, 쇠창살이 열리거나 움직인다.")]
	[SerializeField] private bool powerWhilePressed;

	[Header("누르는 것")]
	[Tooltip("켜면 코기도 누른다. 끄면 상자만 누른다(코기가 서 있는 것으로는 안 되고 꼭 상자를 올려야 하는 퍼즐).")]
	[SerializeField] private bool playerCanPress = true;

	[Tooltip("상자로 알아보는 태그.")]
	[SerializeField] private string cubeTag = "Cube";

	[Tooltip("판 위에서 눌림을 세는 영역(이 오브젝트 기준, 유닛). 아래 변이 바닥 윗면(루트)이다. 기본은 판 폭 2칸보다 조금 좁고 높이 0.4칸.")]
	[SerializeField] private Vector2 pressAreaSize = new Vector2(1.8f, 0.4f);

	[Tooltip("올라가 있던 것이 떠난 뒤 떼어진 것으로 칠 때까지의 시간(초). 상자가 흔들릴 때 신호가 깜빡이지 않게 한다.")]
	[SerializeField, Min(0f)] private float releaseDelay = 0.1f;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteUp;
	[SerializeField] private Sprite spriteDown;

	[Header("소리")]
	[SerializeField] private AudioClip pressSfx;
	[SerializeField] private AudioClip releaseSfx;

	[Header("이벤트")]
	[Tooltip("눌리거나 떼어질 때 호출된다(소리, 연출 연결용). 인자는 눌림 여부.")]
	[SerializeField] private UnityEvent<bool> onPressedChanged = new UnityEvent<bool>();

	[Header("카메라 연출")]
	[Tooltip("눌리면 카메라가 연결된 대상으로 가서 꺼지거나 열리는 모습을 보여 주고 돌아온다(레버와 같은 연출). Power While Pressed면 떼어져 대상이 꺼질(문이 닫힐) 때도 보여 준다.")]
	[SerializeField] private DeviceFocus focus = new DeviceFocus();

	private readonly Collider2D[] _hits = new Collider2D[16];
	private ContactFilter2D _filter;
	private bool _pressed;
	private float _lastContactTime = float.NegativeInfinity;

	/// <summary>지금 눌려 있는지.</summary>
	public bool IsPressed => _pressed;

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		_filter = new ContactFilter2D();
		_filter.useTriggers = false;
		ApplyVisual();
	}

	private void Start()
	{
		// 대상의 Awake가 모두 끝난 뒤 시작 신호를 보낸다(처음부터 상자가 올라가 있으면 눌린 채 시작).
		_pressed = HasPresser();
		if (_pressed)
		{
			_lastContactTime = Time.time;
		}

		SendSignal();
		ApplyVisual();
		focus.OnRoomStart();
	}

	private void FixedUpdate()
	{
		bool contact = HasPresser();
		if (contact)
		{
			_lastContactTime = Time.time;
		}

		bool pressed = contact || (_pressed && Time.time - _lastContactTime < releaseDelay);
		if (pressed == _pressed)
		{
			return;
		}

		_pressed = pressed;
		ApplyVisual();
		PlaySfx(_pressed ? pressSfx : releaseSfx);
		onPressedChanged.Invoke(_pressed);

		// 카메라가 대상으로 가는 중이면 도착할 때 지금 상태를 보낸다. 연출을 시작하지 않았으면 바로 보낸다.
		if (!focus.IsFocusing && !TryBeginFocus())
		{
			SendSignal();
		}
	}

	// 눌리면 언제나, 떼어지면 대상이 꺼질 때만(Power While Pressed: 문이 닫히고 발판이 멈춘다) 카메라로 보여 준다.
	// 기본 발판이 떼어져 위험물이 다시 켜지는 것은 보여 주지 않는다. 켜는 변화와 끄는 변화는 "처음 한 번"을 따로 센다.
	private bool TryBeginFocus()
	{
		bool powered = _pressed == powerWhilePressed;
		if (!_pressed && powered)
		{
			return false;
		}

		return focus.TryBegin(this, targets, SendSignal, !powered);
	}

	/// <summary>판 위 영역에 상자(또는 코기)의 단단한 콜라이더가 있는지.</summary>
	private bool HasPresser()
	{
		Vector3 scale = transform.lossyScale;
		Vector2 size = new Vector2(pressAreaSize.x * Mathf.Abs(scale.x), pressAreaSize.y * Mathf.Abs(scale.y));
		Vector2 center = transform.TransformPoint(new Vector3(0f, pressAreaSize.y * 0.5f, 0f));
		int count = Physics2D.OverlapBox(center, size, transform.eulerAngles.z, _filter, _hits);
		for (int i = 0; i < count; i++)
		{
			Collider2D hit = _hits[i];
			if (hit == null || hit.isTrigger)
			{
				continue;
			}

			if (hit.CompareTag(cubeTag) || (playerCanPress && hit.CompareTag("Player")))
			{
				return true;
			}
		}

		return false;
	}

	private void SendSignal()
	{
		PowerTargets.Send(targets, _pressed == powerWhilePressed);
	}

	private void ApplyVisual()
	{
		if (spriteRenderer == null)
		{
			return;
		}

		Sprite sprite = _pressed ? spriteDown : spriteUp;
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
		Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.9f);
		Matrix4x4 previous = Gizmos.matrix;
		Gizmos.matrix = transform.localToWorldMatrix;
		Gizmos.DrawWireCube(new Vector3(0f, pressAreaSize.y * 0.5f, 0f), new Vector3(pressAreaSize.x, pressAreaSize.y, 0f));
		Gizmos.matrix = previous;

		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] != null)
			{
				Gizmos.DrawLine(transform.position, targets[i].transform.position);
			}
		}
	}
}
