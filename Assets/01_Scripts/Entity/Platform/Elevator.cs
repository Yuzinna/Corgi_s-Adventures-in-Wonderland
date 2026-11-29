using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 레버로 작동시키는 엘리베이터(다크소울 3의 승강기). 움직임 계산은 <see cref="ElevatorRide"/>(Corgi.Core, 테스트 있음)가 한다.
///
/// - 전원(IPowerable)이 들어오기 전에는 올라서도 움직이지 않는다(등이 꺼져 있고, 올라서면 안내 문구가 한 번 뜬다).
///   보통 한 번만 켜지는 레버(PowerSwitch의 One Way, 프리팹 Puzzle/Elevator/ElevatorLever)의 Targets에 이 엘리베이터를 넣는다.
///   레버가 다른 방에 있으면 레버의 On Flag Id와 같은 플래그를 <see cref="poweredByFlag"/>에 넣는다.
/// - 전원이 들어온 뒤에는 코기가 바닥판에 완전히 올라서서 멈춘 채 <see cref="departDelay"/>초 머무르면 반대쪽 끝으로 간다
///   (아래에 있으면 위로, 위에 있으면 아래로). 걸어서 지나가기만 하면 출발하지 않는다.
///   도착한 뒤에는 한 번 내렸다가 다시 올라서야 되돌아간다(바닥판 위에서 걷기만 해서는 되돌아가지 않는다).
/// - 층마다 있는 호출 발판(<see cref="ElevatorCallPlate"/>, 자식)을 밟으면 반대쪽 끝에 있던 엘리베이터가 그 층으로 온다.
/// - 위에 올라선 코기와 상자는 함께 실려 간다(<see cref="PlatformRiders"/>).
/// - 올라가거나 내려가는 동안에는 탄 코기가 내릴 수 없다: 바닥판 양쪽 끝에 보이지 않는 벽(<see cref="guardHeight"/>)이 서서
///   바닥판 위에서 좌우로 걷거나 뛸 수는 있지만 밖으로는 나가지 못한다. 벽은 바닥판과 함께 움직이고 코기가 타고 있을 때만 켜진다. 도착하면 사라진다.
/// - 내려가는 바닥판 밑에 타지 않은 코기가 있으면 깔려 죽는다(<see cref="PlayerKill"/>).
/// - 길이 막히면(내려가는 자리에 상자가 있다, 탄 것이 천장이나 구멍 가장자리에 걸린다) 그 자리에서 기다렸다가 비키면 다시 간다(끼임 방지).
///   기다리는 동안에는 벽을 치워서, 막은 것을 치우러 내릴 수 있다(갇히지 않게). 다시 출발할 때 아직 타고 있으면 다시 세운다.
/// - 레버의 카메라 연출(<see cref="CameraFocusShot"/>)은 바닥판 쪽을 보여 준다(<see cref="ICameraFocusTarget"/>).
/// - 방에 처음 들어오면 처음 끝(<see cref="startAtTop"/>)에서 시작하고, 문으로 나갔다 오면 나갈 때 있던 끝에서 시작한다(<see cref="RoomDeviceMemory"/>).
///   죽거나 R을 누르면 들어올 때의 끝으로 돌아간다. 다른 방의 레버로 켜는 전원은 레버의 플래그(<see cref="poweredByFlag"/>)로 남긴다.
///
/// 놓는 법: 루트를 통로 가운데, 아래층 바닥 윗면에 놓는다(바닥판 3칸이라 x는 칸 중심 x.5). 바닥판은 1칸 두께이고 윗면이 바닥과 같은 높이라서
/// 아래층 바닥에 폭 3칸, 깊이 1칸의 홈을, 위층 바닥에 폭 3칸의 구멍을 낸다. <see cref="travelHeight"/> = 위층 바닥 윗면 − 아래층 바닥 윗면(정수).
/// <see cref="pulleyHeight"/>는 도르래가 천장에 닿도록 맞춘다. 호출 발판은 x만 옮긴다(y는 층 높이에 자동으로 맞춘다).
/// </summary>
public class Elevator : MonoBehaviour, IPowerable, ICameraFocusTarget, IRememberedDevice
{
	[Header("이동")]
	[Tooltip("아래 끝에서 위 끝까지의 높이(칸). 위층 바닥 윗면 − 아래층 바닥 윗면.")]
	[Min(1f)]
	[SerializeField] private float travelHeight = 6f;

	[Tooltip("켜면 방에 들어올 때 위 끝에서 시작한다.")]
	[SerializeField] private bool startAtTop;

	[Tooltip("최고 속도(칸/초).")]
	[Min(0.5f)]
	[SerializeField] private float maxSpeed = 3f;

	[Tooltip("가속도와 감속도(칸/초²). 클수록 출발과 정지가 급하다.")]
	[Min(0.5f)]
	[SerializeField] private float acceleration = 8f;

	[Tooltip("코기가 올라서서 멈춰 선 뒤 출발할 때까지(초). 이 동안 내리거나 걸으면 취소된다. 바닥판을 걸어서 지나가기만 하면 출발하지 않는다.")]
	[Min(0f)]
	[SerializeField] private float departDelay = 0.4f;

	[Header("전원")]
	[Tooltip("시작할 때부터 전원이 들어와 있는지. 레버로 켜려면 끈다(레버가 시작 신호를 보낸다).")]
	[SerializeField] private bool startPowered;

	[Tooltip("이 플래그가 켜져 있으면 전원 신호와 상관없이 움직인다. 레버가 다른 방에 있을 때 레버의 On Flag Id와 같은 값을 넣는다.")]
	[FlagId(FlagRole.Requires)]
	[SerializeField] private string poweredByFlag;

	[Header("싣기")]
	[Tooltip("위에 올라선 것을 찾는 레이어(코기와 상자). 길이 막혔는지 볼 때도 쓴다.")]
	[SerializeField] private LayerMask riderMask = ~0;

	[Tooltip("움직이는 동안 바닥판 양쪽 끝에 서는 보이지 않는 벽의 높이(칸). 탄 코기가 좌우로는 걸어도 밖으로 나가지 못하게 한다. 점프해도 넘지 못할 만큼 둔다.")]
	[Min(1f)]
	[SerializeField] private float guardHeight = 4f;

	[Header("부품 (프리팹에 연결돼 있다)")]
	[Tooltip("움직이는 바닥판. Kinematic Rigidbody2D. 피벗이 바닥판 윗면 가운데다.")]
	[SerializeField] private Rigidbody2D car;
	[SerializeField] private BoxCollider2D carCollider;
	[SerializeField] private SpriteRenderer carRenderer;
	[SerializeField] private Sprite carSpriteOff;
	[SerializeField] private Sprite carSpriteOn;

	[Tooltip("바닥판의 등(전원이 들어오면 켜진다). 비워도 된다.")]
	[SerializeField] private Light2D lampLight;

	[Tooltip("천장의 도르래. 위 끝에서 이만큼 위에 놓인다.")]
	[SerializeField] private SpriteRenderer pulley;
	[SerializeField] private Sprite[] pulleyFrames;

	[Tooltip("위 끝(위층 바닥 윗면)에서 도르래 바퀴까지의 높이(칸). 도르래 들보가 천장에 닿게 맞춘다.")]
	[Min(1f)]
	[SerializeField] private float pulleyHeight = 3.5f;

	[Tooltip("바닥판과 도르래를 잇는 쇠사슬(Tiled 그림, 피벗이 아래 가운데). 길이는 자동으로 맞춘다.")]
	[SerializeField] private SpriteRenderer[] chains;

	[Tooltip("쇠사슬이 바닥판 가운데에서 떨어진 거리(칸).")]
	[SerializeField] private float chainOffset = 1.25f;

	[Header("소리")]
	[SerializeField] private AudioClip departSfx;
	[SerializeField] private AudioClip arriveSfx;
	[SerializeField] private AudioClip lockedSfx;

	[Tooltip("내려가는 바닥판에 코기가 깔릴 때 재생할 소리(선택).")]
	[SerializeField] private AudioClip crushSfx;

	[Tooltip("움직이는 동안 반복하는 소리. 비워 두면 조용히 움직인다.")]
	[SerializeField] private AudioClip moveLoopSfx;
	[SerializeField] private AudioSource loopSource;

	[Range(0f, 1f)]
	[SerializeField] private float sfxVolume = 0.8f;

	[Header("안내")]
	[Tooltip("전원이 들어오기 전에 올라서면 화면 위에 잠깐 뜨는 문구. 비워 두면 띄우지 않는다.")]
	[SerializeField] private string lockedMessage = "움직이지 않는다. 어딘가에 레버가 있을 것 같다.";

	/// <summary>올라섰다고 볼 가로 여유(칸). 코기의 몸이 바닥판 양끝에서 이만큼까지 삐져나와도 올라선 것이다.</summary>
	private const float StandMarginX = 0.05f;

	/// <summary>막힘을 볼 때 몸 폭을 양옆으로 줄이는 양(칸). 벽에 닿기만 한 것을 막힘으로 보지 않는다.</summary>
	private const float BlockInset = 0.04f;

	/// <summary>안내 문구를 다시 띄우기까지 최소 간격(초).</summary>
	private const float NoticeCooldown = 3f;

	/// <summary>출발 대기 중 바닥판이 덜컹거리는 세기(1/16칸).</summary>
	private const float RumbleAmount = 1f / 16f;

	private const float PulleyFrameSeconds = 0.08f;

	/// <summary>쇠사슬 위쪽 끝이 도르래 바퀴 중심보다 아래로 내려오는 양(칸). 바퀴 뒤에 숨는다.</summary>
	private const float ChainTopBelowPulley = 2f / 16f;

	private readonly Collider2D[] _buffer = new Collider2D[16];
	private readonly List<Rigidbody2D> _riders = new List<Rigidbody2D>();
	private readonly List<Collider2D> _riderColliders = new List<Collider2D>();
	private readonly List<ElevatorCallPlate> _plates = new List<ElevatorCallPlate>();

	private ElevatorRide _ride;
	private Vector2 _base;
	private bool _signal;
	private bool _shownPowered;
	private bool _appliedVisual;
	private bool _playerStanding;
	private float _nextNoticeTime;
	private bool _noticeArmed = true;
	private Vector3 _carVisualBase;
	private float _pulleyTimer;
	private int _pulleyFrame;
	private BoxCollider2D[] _guards;
	private bool _riderAboard;
	private bool _remembered;

	/// <summary>전원이 들어와 있다(신호 또는 플래그).</summary>
	public bool IsPowered => _signal || (!string.IsNullOrEmpty(poweredByFlag) && GameFlags.Has(poweredByFlag));

	public ElevatorPhase Phase => _ride != null ? _ride.Phase : ElevatorPhase.Idle;

	/// <summary>지금 위치(아래 끝 0 ~ 위 끝 travelHeight).</summary>
	public float Position => _ride != null ? _ride.Position : StartPosition;

	public ElevatorEnd RestingEnd => _ride != null ? _ride.RestingEnd : (startAtTop ? ElevatorEnd.Top : ElevatorEnd.Bottom);

	/// <summary>길이 막혀 기다리는 중(시험과 디버깅용).</summary>
	public bool IsHeld => _ride != null && _ride.IsHeld;

	/// <summary>코기가 바닥판에 완전히 올라서 있다(시험과 디버깅용).</summary>
	public bool IsPlayerStanding => _playerStanding;

	/// <summary>움직이는 동안 바닥판 양쪽의 보이지 않는 벽이 서 있다(시험과 디버깅용).</summary>
	public bool IsGuardingRider => _riderAboard;

	public float TravelHeight => travelHeight;

	public Rigidbody2D Car => car;

	/// <summary>레버의 카메라 연출이 보여 줄 범위: 바닥판(전원이 들어오면 등이 켜지는 곳)과 그 위 코기 키 정도.</summary>
	public Bounds CameraFocusBounds
	{
		get
		{
			Vector3 center = car != null ? car.transform.position : transform.position;
			return new Bounds(center + new Vector3(0f, 0.5f, 0f), new Vector3(3f, 2f, 0f));
		}
	}

	private float StartPosition => startAtTop ? travelHeight : 0f;

	private ElevatorEnd StartEnd => startAtTop ? ElevatorEnd.Top : ElevatorEnd.Bottom;

	/// <summary>멈춰 있으면 서 있는 끝, 움직이는 중이면 가는 끝.</summary>
	private ElevatorEnd CurrentEnd => _ride.Phase == ElevatorPhase.Moving ? _ride.Target : _ride.RestingEnd;

	/// <inheritdoc/>
	public bool IsChangedFromStart => _ride != null ? CurrentEnd != StartEnd : _remembered;

	/// <summary>그 끝의 바닥 윗면 높이(월드 y).</summary>
	public float EndWorldY(ElevatorEnd end)
	{
		return transform.position.y + (end == ElevatorEnd.Top ? travelHeight : 0f);
	}

	// ------------------------------------------------------------------ 생명 주기

	private void Awake()
	{
		_base = transform.position;
		_signal = startPowered;
		CreateRide(_remembered ? ElevatorRide.Other(StartEnd) : StartEnd);

		GetComponentsInChildren(true, _plates);

		if (car != null)
		{
			car.bodyType = RigidbodyType2D.Kinematic;
			car.interpolation = RigidbodyInterpolation2D.Interpolate;
			PlaceCar();
		}

		if (carRenderer != null)
		{
			_carVisualBase = carRenderer.transform.localPosition;
		}

		if (loopSource != null)
		{
			loopSource.playOnAwake = false;
			loopSource.loop = true;
			loopSource.spatialBlend = 0f;
		}

		BuildGuards();
		ApplyPoweredVisual(true);
		UpdateChains();
	}

	private void OnDestroy()
	{
		ReleaseRide();
	}

	/// <inheritdoc/>
	public void RestoreRemembered(bool changed)
	{
		_remembered = changed;
		if (_ride == null)
		{
			return; // 아직 Awake 전이다. Awake가 반영한다.
		}

		ElevatorEnd end = changed ? ElevatorRide.Other(StartEnd) : StartEnd;
		if (_ride.Phase == ElevatorPhase.Idle && _ride.RestingEnd == end)
		{
			return;
		}

		// Start 전(첫 물리 프레임 전)이라 움직이지 않고 그 끝에 바로 놓는다.
		ReleaseRide();
		CreateRide(end);
		PlaceCar();
		UpdateChains();
	}

	private void CreateRide(ElevatorEnd end)
	{
		_ride = new ElevatorRide(travelHeight, maxSpeed, acceleration, departDelay, end);
		_ride.Departed += HandleDeparted;
		_ride.Arrived += HandleArrived;
	}

	private void ReleaseRide()
	{
		if (_ride != null)
		{
			_ride.Departed -= HandleDeparted;
			_ride.Arrived -= HandleArrived;
		}
	}

	private void PlaceCar()
	{
		if (car == null)
		{
			return;
		}

		car.transform.position = new Vector3(_base.x, _base.y + _ride.Position, car.transform.position.z);
		car.position = car.transform.position;
	}

	private void OnDisable()
	{
		// 운행 도중에 꺼져도 벽이 남지 않게 한다.
		_riderAboard = false;
		SetGuards(false);

		if (loopSource != null && loopSource.isPlaying)
		{
			loopSource.Stop();
		}
	}

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		_signal = powered;
	}

	/// <summary>호출 발판이 부른다. 반대쪽 끝에 서 있고 전원이 있으면 그 끝으로 온다.</summary>
	public bool Call(ElevatorEnd end)
	{
		if (_ride == null)
		{
			return false;
		}

		_ride.Powered = IsPowered;
		return _ride.Call(end);
	}

	// ------------------------------------------------------------------ 물리

	private void FixedUpdate()
	{
		if (_ride == null || car == null || carCollider == null)
		{
			return;
		}

		float dt = Time.fixedDeltaTime;
		PlatformRiders.Find(carCollider, riderMask, _buffer, _riders, _riderColliders);
		PlayerLogic player = FindPlayerFullyOn();
		_playerStanding = player != null;
		bool still = player != null && Mathf.Abs(player.MoveX) < 0.01f;
		_ride.Powered = IsPowered;

		bool blocked = false;
		if (_ride.Phase == ElevatorPhase.Moving)
		{
			float reach = maxSpeed * dt + 0.02f;
			if (_ride.Direction < 0)
			{
				CrushPlayerBelow(reach);
			}

			blocked = IsPathBlocked(_ride.Direction, reach);
		}

		float delta = _ride.Step(dt, _playerStanding, blocked, still);
		if (delta != 0f)
		{
			PlatformRiders.Carry(_riders, new Vector2(0f, delta));
			car.MovePosition(new Vector2(_base.x, _base.y + _ride.Position));
		}

		UpdateRiderGuard();
		UpdateLockedNotice(still);
	}

	/// <summary>
	/// 올라가거나 내려가는 동안 코기가 타고 있으면 바닥판 양쪽 끝의 벽을 세운다(좌우로는 걸어도 밖으로 못 나간다).
	/// 출발하는 순간(또는 움직이는 바닥판에 떨어져 올라탄 순간) 세우고, 도착하거나 길이 막혀 기다리는 동안에는 치운다.
	/// 한 번 세운 벽은 코기가 뛰어 바닥판에서 잠깐 떨어져도 도착할 때까지 둔다.
	/// </summary>
	private void UpdateRiderGuard()
	{
		bool travelling = _ride.Phase == ElevatorPhase.Moving && !_ride.IsHeld;
		if (!travelling)
		{
			_riderAboard = false;
			SetGuards(false);
			return;
		}

		if (!_riderAboard && FindRidingPlayer() != null)
		{
			_riderAboard = true;
		}

		SetGuards(_riderAboard);
	}

	/// <summary>
	/// 바닥판 양쪽 끝에 보이지 않는 벽 두 개를 바닥판의 자식으로 만든다(바닥판과 함께 움직인다). 처음에는 꺼져 있다.
	/// 안쪽 면이 "올라섰다"고 보는 가로 여유(StandMarginX)만큼 바깥에 있어, 켜지는 순간 코기와 겹치지 않는다.
	/// 바닥판 Rigidbody에 붙으므로 길 막힘 검사에서는 바닥판의 일부로 보고 건너뛴다.
	/// </summary>
	private void BuildGuards()
	{
		if (car == null || carCollider == null)
		{
			return;
		}

		const float thickness = 0.1f;
		Vector2 offset = carCollider.offset;
		Vector2 size = carCollider.size;
		float top = offset.y + size.y * 0.5f;
		float halfWidth = size.x * 0.5f + StandMarginX + thickness * 0.5f;

		_guards = new BoxCollider2D[2];
		for (int i = 0; i < 2; i++)
		{
			GameObject guard = new GameObject(i == 0 ? "RideGuardLeft" : "RideGuardRight");
			guard.layer = carCollider.gameObject.layer;
			guard.transform.SetParent(carCollider.transform, false);
			guard.transform.localPosition = new Vector3(offset.x + (i == 0 ? -halfWidth : halfWidth), top + guardHeight * 0.5f, 0f);

			BoxCollider2D box = guard.AddComponent<BoxCollider2D>();
			box.size = new Vector2(thickness, guardHeight);
			box.enabled = false;
			_guards[i] = box;
		}
	}

	private void SetGuards(bool on)
	{
		if (_guards == null)
		{
			return;
		}

		for (int i = 0; i < _guards.Length; i++)
		{
			if (_guards[i] != null && _guards[i].enabled != on)
			{
				_guards[i].enabled = on;
			}
		}
	}

	/// <summary>바닥판에 실려 가는 코기(한쪽 발만 걸쳐도). 없으면 null.</summary>
	private PlayerLogic FindRidingPlayer()
	{
		for (int i = 0; i < _riders.Count; i++)
		{
			Rigidbody2D body = _riders[i];
			PlayerLogic player = body != null ? body.GetComponent<PlayerLogic>() : null;
			if (player != null)
			{
				return player;
			}
		}

		return null;
	}

	/// <summary>바닥판 위에 몸 전체로 올라서 있는 코기(평소 중력). 한쪽 발만 걸쳤거나 없으면 null.</summary>
	private PlayerLogic FindPlayerFullyOn()
	{
		GravityManager gravity = GravityManager.Instance;
		if (gravity != null && gravity.CurrentDirection == eGravityDirection.Inverse)
		{
			return null;
		}

		Bounds deck = carCollider.bounds;
		for (int i = 0; i < _riderColliders.Count; i++)
		{
			Collider2D col = _riderColliders[i];
			Rigidbody2D body = col.attachedRigidbody;
			PlayerLogic player = body != null ? body.GetComponent<PlayerLogic>() : null;
			if (player == null)
			{
				continue;
			}

			Bounds b = col.bounds;
			if (b.min.x >= deck.min.x - StandMarginX && b.max.x <= deck.max.x + StandMarginX)
			{
				return player;
			}
		}

		return null;
	}

	/// <summary>
	/// 내려가는 바닥판 바로 밑(이번 스텝에 닿을 거리)에 타지 않은 코기가 있으면 깔려 죽는다. 죽은 뒤에는 길이 막힌 것으로 보고 그 자리에 선다
	/// (방이 다시 시작될 때까지). 상자는 죽이지 않고 IsPathBlocked가 기다리게 한다.
	/// </summary>
	private void CrushPlayerBelow(float distance)
	{
		Bounds deck = carCollider.bounds;
		Vector2 center = new Vector2(deck.center.x, deck.min.y - distance * 0.5f);
		Vector2 size = new Vector2(deck.size.x - BlockInset * 2f, distance);
		ContactFilter2D filter = new ContactFilter2D { useLayerMask = true, layerMask = riderMask, useTriggers = false };
		int count = Physics2D.OverlapBox(center, size, 0f, filter, _buffer);
		for (int i = 0; i < count; i++)
		{
			Rigidbody2D body = _buffer[i].attachedRigidbody;
			if (body == null || body == car || _riders.Contains(body))
			{
				continue;
			}

			PlayerLogic player = body.GetComponent<PlayerLogic>();
			if (player != null)
			{
				PlayerKill.TryKill(player.gameObject, crushSfx);
				return;
			}
		}
	}

	/// <summary>
	/// 이번에 갈 길이 막혔는지. ① 내려갈 때 바닥판 바로 아래에 타지 않은 코기나 상자가 있다(아래층 홈에 들어가 있는 경우)
	/// ② 탄 것(코기, 상자)의 가는 쪽(위로 갈 때는 머리 위, 내려갈 때는 발밑)에 부딪칠 것이 있다(천장, 위층 구멍 가장자리).
	/// 위로 갈 때 바닥판 바로 위는 탑승 띠라서 거기 있는 것은 이미 탄 것으로 함께 실려 간다.
	/// </summary>
	private bool IsPathBlocked(int direction, float distance)
	{
		if (direction == 0)
		{
			return false;
		}

		if (direction < 0)
		{
			Bounds deck = carCollider.bounds;
			Vector2 center = new Vector2(deck.center.x, deck.min.y - distance * 0.5f);
			Vector2 size = new Vector2(deck.size.x - BlockInset * 2f, distance);
			ContactFilter2D filter = new ContactFilter2D { useLayerMask = true, layerMask = riderMask, useTriggers = false };
			int count = Physics2D.OverlapBox(center, size, 0f, filter, _buffer);
			for (int i = 0; i < count; i++)
			{
				Rigidbody2D body = _buffer[i].attachedRigidbody;
				if (body != null && body != car && body.bodyType == RigidbodyType2D.Dynamic && !_riders.Contains(body))
				{
					return true;
				}
			}
		}

		// RiderBumps가 _buffer를 다시 쓰므로 탄 콜라이더는 따로 모아 둔 _riderColliders로 돈다.
		for (int i = 0; i < _riderColliders.Count; i++)
		{
			if (RiderBumps(_riderColliders[i], direction, distance))
			{
				return true;
			}
		}

		return false;
	}

	private bool RiderBumps(Collider2D rider, int direction, float distance)
	{
		if (rider == null)
		{
			return false;
		}

		Bounds b = rider.bounds;
		float y = direction > 0 ? b.max.y + distance * 0.5f : b.min.y - distance * 0.5f;
		Vector2 size = new Vector2(Mathf.Max(0.02f, b.size.x - BlockInset * 2f), distance);
		ContactFilter2D filter = new ContactFilter2D
		{
			useLayerMask = true,
			layerMask = Physics2D.GetLayerCollisionMask(rider.gameObject.layer),
			useTriggers = false,
		};

		int count = Physics2D.OverlapBox(new Vector2(b.center.x, y), size, 0f, filter, _buffer);
		for (int i = 0; i < count; i++)
		{
			Collider2D other = _buffer[i];
			if (other == null || other == carCollider || other.usedByEffector)
			{
				continue;
			}

			Rigidbody2D body = other.attachedRigidbody;
			if (body != null && (body == car || _riders.Contains(body)))
			{
				continue;
			}

			return true;
		}

		return false;
	}

	// ------------------------------------------------------------------ 그림, 소리, 안내

	private void Update()
	{
		if (_ride == null)
		{
			return;
		}

		ApplyPoweredVisual(false);
		ApplyRumble();
		AnimatePulley(Time.deltaTime);
		UpdateLoop();
	}

	private void LateUpdate()
	{
		UpdateChains();
	}

	private void HandleDeparted()
	{
		PlaySfx(departSfx);
		if (carRenderer != null)
		{
			carRenderer.transform.localPosition = _carVisualBase;
		}
	}

	private void HandleArrived(ElevatorEnd end)
	{
		PlaySfx(arriveSfx);
	}

	/// <summary>
	/// 전원이 없을 때 코기가 올라서서 멈추면 안내 문구를 한 번 띄운다(걸어서 지나가기만 하면 띄우지 않는다).
	/// 내렸다가 다시 올라서면(최소 3초 간격) 다시 띄운다.
	/// </summary>
	private void UpdateLockedNotice(bool still)
	{
		if (!_playerStanding)
		{
			_noticeArmed = true;
			return;
		}

		if (!still || IsPowered || !_noticeArmed || Time.time < _nextNoticeTime)
		{
			return;
		}

		_noticeArmed = false;
		_nextNoticeTime = Time.time + NoticeCooldown;
		PlaySfx(lockedSfx);
		if (!string.IsNullOrEmpty(lockedMessage))
		{
			HudOverlay.Toast(lockedMessage);
		}
	}

	private void ApplyPoweredVisual(bool force)
	{
		bool powered = IsPowered;
		if (!force && _appliedVisual && powered == _shownPowered)
		{
			return;
		}

		_appliedVisual = true;
		_shownPowered = powered;
		if (carRenderer != null)
		{
			Sprite sprite = powered ? carSpriteOn : carSpriteOff;
			if (sprite != null)
			{
				carRenderer.sprite = sprite;
			}
		}

		if (lampLight != null)
		{
			lampLight.enabled = powered;
		}
	}

	/// <summary>출발 대기 중 바닥판 그림만 1/16칸씩 덜컹거린다(콜라이더는 움직이지 않는다).</summary>
	private void ApplyRumble()
	{
		if (carRenderer == null)
		{
			return;
		}

		if (_ride.Phase != ElevatorPhase.Boarding)
		{
			if (carRenderer.transform.localPosition != _carVisualBase)
			{
				carRenderer.transform.localPosition = _carVisualBase;
			}

			return;
		}

		float x = Mathf.Sin(Time.time * 63f) >= 0f ? RumbleAmount : 0f;
		carRenderer.transform.localPosition = _carVisualBase + new Vector3(x, 0f, 0f);
	}

	private void AnimatePulley(float dt)
	{
		if (pulley == null || pulleyFrames == null || pulleyFrames.Length < 2 || _ride.Phase != ElevatorPhase.Moving || _ride.IsHeld)
		{
			return;
		}

		_pulleyTimer += dt;
		if (_pulleyTimer < PulleyFrameSeconds)
		{
			return;
		}

		_pulleyTimer = 0f;
		_pulleyFrame = (_pulleyFrame + 1) % pulleyFrames.Length;
		if (pulleyFrames[_pulleyFrame] != null)
		{
			pulley.sprite = pulleyFrames[_pulleyFrame];
		}
	}

	private void UpdateLoop()
	{
		if (loopSource == null)
		{
			return;
		}

		bool moving = moveLoopSfx != null && _ride.Phase == ElevatorPhase.Moving && !_ride.IsHeld;
		if (moving)
		{
			float master = SfxManager.Instance != null ? SfxManager.Instance.MasterVolume : 1f;
			loopSource.volume = sfxVolume * master;
			if (!loopSource.isPlaying)
			{
				loopSource.clip = moveLoopSfx;
				loopSource.Play();
			}
		}
		else if (loopSource.isPlaying)
		{
			loopSource.Stop();
		}
	}

	private void PlaySfx(AudioClip clip)
	{
		if (clip != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, sfxVolume);
		}
	}

	// ------------------------------------------------------------------ 배치(쇠사슬, 도르래, 호출 발판)

	/// <summary>쇠사슬을 바닥판 윗면에서 도르래까지 늘인다. 바닥판은 보간된 transform 위치를 따라간다.</summary>
	private void UpdateChains()
	{
		if (chains == null || car == null)
		{
			return;
		}

		Vector3 carPosition = car.transform.position;
		float top = (pulley != null ? pulley.transform.position.y : carPosition.y + pulleyHeight) - ChainTopBelowPulley;
		float length = Mathf.Max(0f, top - carPosition.y);
		for (int i = 0; i < chains.Length; i++)
		{
			SpriteRenderer chain = chains[i];
			if (chain == null)
			{
				continue;
			}

			float side = i == 0 ? -1f : 1f;
			Vector3 position = new Vector3(carPosition.x + side * chainOffset, carPosition.y, chain.transform.position.z);
			if (chain.transform.position != position)
			{
				chain.transform.position = position;
			}

			Vector2 size = new Vector2(chain.size.x, length);
			if (chain.drawMode == SpriteDrawMode.Tiled && chain.size != size)
			{
				chain.size = size;
			}

			bool visible = length > 0.01f;
			if (chain.enabled != visible)
			{
				chain.enabled = visible;
			}
		}
	}

	private void OnValidate()
	{
		travelHeight = Mathf.Max(1f, travelHeight);
		pulleyHeight = Mathf.Max(1f, pulleyHeight);
#if UNITY_EDITOR
		// 타일 그림의 크기를 OnValidate 중에 바꾸면 Unity가 경고하므로 한 박자 늦춘다(CrumblingFloor와 같은 방식).
		UnityEditor.EditorApplication.delayCall += () =>
		{
			if (this == null || Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this))
			{
				return;
			}

			ApplyEditorLayout();
		};
#endif
	}

	/// <summary>에디터에서 값을 바꿨을 때 바닥판을 처음 끝에, 도르래를 위 끝 위에 놓고 쇠사슬과 호출 발판의 높이를 맞춘다.</summary>
	private void ApplyEditorLayout()
	{
		if (car != null)
		{
			SetLocalIfChanged(car.transform, new Vector3(0f, StartPosition, 0f));
		}

		if (pulley != null)
		{
			SetLocalIfChanged(pulley.transform, new Vector3(0f, travelHeight + pulleyHeight, 0f));
		}

		foreach (ElevatorCallPlate plate in GetComponentsInChildren<ElevatorCallPlate>(true))
		{
			Vector3 local = plate.transform.localPosition;
			float y = plate.End == ElevatorEnd.Top ? travelHeight : 0f;
			SetLocalIfChanged(plate.transform, new Vector3(local.x, y, local.z));
		}

		UpdateChains();
	}

	private static void SetLocalIfChanged(Transform target, Vector3 local)
	{
		if ((target.localPosition - local).sqrMagnitude > 0.000001f)
		{
			target.localPosition = local;
		}
	}

	private void OnDrawGizmosSelected()
	{
		Vector3 bottom = Application.isPlaying ? (Vector3)_base : transform.position;
		Vector3 top = bottom + Vector3.up * travelHeight;
		Gizmos.color = new Color(1f, 0.75f, 0.3f, 0.9f);
		Gizmos.DrawLine(bottom, top);
		Vector3 deck = new Vector3(3f, 1f, 0f);
		Gizmos.DrawWireCube(bottom + Vector3.down * 0.5f, deck);
		Gizmos.DrawWireCube(top + Vector3.down * 0.5f, deck);
	}
}
