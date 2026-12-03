using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 봉화. 불꽃(<see cref="SurfaceCrawler"/>)이나 빛줄기(<see cref="Laser"/>)가 닿으면 타오르고 <see cref="litFlagId"/>를 켠다(영구, 다시 와도 타오르고 있다).
/// 플래그도 봉화 문도 없는 봉화는 방 기억(<see cref="IRememberedDevice"/>)으로 남는다: 문으로 나갔다 와도 타오르고, 죽거나 R을 누르면 들어올 때의 상태로 돌아간다.
/// 코기는 E로 켤 수 없다: 살펴보면 안내 문구만 나온다(<see cref="IInteractionGate"/>). 그래서 봉화를 켜려면 불꽃이나 빛을 봉화까지 이어야 한다.
/// 봉화 문(<see cref="keyDoor"/>, 정의의 Style = Beacon)의 열쇠를 맡으면 타오를 때 그 열쇠를 얻고 문에 불꽃 표시가 생기는 것을 보여 준다(<see cref="KeyDoorVision"/>).
/// 분홍 산맥의 두 봉화(윗길은 빛, 아랫길은 불꽃)가 정상의 봉화 문(→ 시험장)을 연다(progress.md 3-79장).
///
/// 매달린 봉화(<see cref="chain"/>)는 <see cref="IPowerable"/>로 사슬을 내린다: 전원이 들어온 동안 <see cref="lowerDistance"/>만큼 내려오고, 끊기면 올라간다.
/// 발판 스위치에 연결하면 "상자를 올려 봉화를 불꽃 길까지 내린다" 같은 장치가 된다. 이미 타오른 봉화도 똑같이 오르내린다.
/// 방에 들어온 직후(<see cref="RoomStartGrace"/>, 0.3초)에 정해진 높이로는 움직이지 않고 바로 놓인다.
/// 켜질 때 같은 방의 장치(Targets)에도 전원을 넣을 수 있다(선택).
///
/// 타오르는 동안 같은 오브젝트의 <see cref="ColorGlow"/>를 켜 둘레가 원래 색으로 보인다(보이는 색만).
/// 콜라이더는 Interactable 레이어의 트리거다(불꽃이 지나가고, 빛줄기가 멈추고, 코기가 살펴본다).
/// 그림은 Tools/sprite_gen/make_light_beam.py, 프리팹은 메뉴 Corgi/Setup Light Beam Devices(Beacon, Beacon_Hanging).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Beacon : MonoBehaviour, IInteractable, IInteractionGate, IFireActivatable, ILaserTarget, IPowerable, IRememberedDevice
{
	[Header("켜짐")]
	[Tooltip("타오르면 켜는 플래그(영구). 켜져 있으면 처음부터 타오른다. 다른 방에서 이 봉화가 켜졌는지 알아야 할 때 넣는다. 비워 두면 방 기억으로 남는다(문으로 나갔다 와도 타오르고, 죽거나 R을 누르면 들어올 때의 상태).")]
	[FlagId(FlagRole.Sets)]
	[SerializeField] private string litFlagId;

	[Tooltip("불꽃이 닿으면 타오른다.")]
	[SerializeField] private bool litByFire = true;

	[Tooltip("빛줄기가 닿으면 타오른다.")]
	[SerializeField] private bool litByLight = true;

	[Tooltip("타오를 때 화면에 잠깐 띄울 알림(선택).")]
	[SerializeField] private string litToast;

	[Tooltip("타오를 때 전원을 넣을 같은 방의 장치(선택, IPowerable).")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Header("봉화 문(열쇠 대신)")]
	[Tooltip("이 봉화가 열쇠를 맡을 봉화 문의 정의(Style = Beacon). 넣으면 타오를 때 그 번호의 열쇠를 얻은 것이 되고, 문에 불꽃 표시가 생기는 것을 보여 준다(KeyDoorVision). 타오른 기록도 그 열쇠 플래그라 Lit Flag Id와 Lit Toast는 비워 둔다.")]
	[SerializeField] private KeyDoorDefinition keyDoor;

	[Tooltip("이 봉화가 맡을 번호(1~문의 열쇠 수). 같은 문의 봉화끼리 겹치지 않게 한다(방 검사가 알려 준다).")]
	[SerializeField, Min(1)] private int keyNumber = 1;

	[Tooltip("타오르면 문을 보여 준다(다른 방이면 그 방에 잠깐 다녀온다). 끄면 알림만 뜬다.")]
	[SerializeField] private bool showDoor = true;

	[Tooltip("문을 보고 돌아왔을 때 코기가 설 자리. 비우면 봉화가 타오른 순간 코기가 있던 자리(뒤집혀 있었으면 다시 뒤집힌다). 돌아오면 방은 다시 불러온 상태(상자는 처음 자리)다.")]
	[SerializeField] private Transform returnPoint;

	[Header("살펴보기")]
	[Tooltip("꺼져 있을 때 E로 살펴보면 나오는 문구.")]
	[SerializeField, TextArea] private string unlitLine = "불씨가 닿아야 타오를 것 같다.";

	[Tooltip("타오르고 있을 때 E로 살펴보면 나오는 문구.")]
	[SerializeField, TextArea] private string litLine = "봉화가 타오르고 있다.";

	[Header("매달린 봉화")]
	[Tooltip("전원이 들어오면 내려오는 거리(칸). 0이면 움직이지 않는다.")]
	[SerializeField, Min(0f)] private float lowerDistance;

	[Tooltip("오르내리는 속도(칸/초).")]
	[SerializeField, Min(0.1f)] private float lowerSpeed = 2.5f;

	[Tooltip("봉화를 매단 사슬(Tiled 그림, 자식). 비워 두면 서 있는 봉화다.")]
	[SerializeField] private SpriteRenderer chain;

	[Tooltip("처음 자리에서 사슬이 봉화 위로 뻗는 길이(칸). 내려오면 그만큼 길어진다.")]
	[SerializeField, Min(0f)] private float chainLength = 3f;

	[Tooltip("봉화 그림 가운데에서 사슬이 붙는 곳까지의 높이(칸).")]
	[SerializeField] private float chainAnchorOffset = 0.4f;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteUnlit;
	[SerializeField] private Sprite[] spriteLit = new Sprite[0];
	[SerializeField, Min(0.02f)] private float litFrameSeconds = 0.14f;
	[SerializeField] private Light2D glowLight;
	[SerializeField] private float glowIntensity = 1f;

	[Header("소리")]
	[SerializeField] private AudioClip igniteSfx;

	private bool _lit;
	private bool _powered;
	private Vector3 _home;
	private Rigidbody2D _body;
	private ColorGlow _colorGlow;
	private float _frameTime;
	private int _frame;
	private bool _awoken;
	private bool _remembered;

	/// <summary>타오르고 있는지.</summary>
	public bool IsLit => _lit;

	/// <summary>플래그나 봉화 문 열쇠가 타오른 기록을 맡는다(방 기억은 쓰지 않는다).</summary>
	private bool UsesPersistentRecord => keyDoor != null || !string.IsNullOrEmpty(litFlagId);

	/// <inheritdoc/>
	public bool IsChangedFromStart => _awoken ? _lit && !UsesPersistentRecord : _remembered;

	/// <summary>이 봉화가 열쇠를 맡은 봉화 문의 정의(없으면 null). 방 검사가 번호를 센다.</summary>
	public KeyDoorDefinition Door => keyDoor;

	/// <summary>봉화 문에서 맡은 번호.</summary>
	public int KeyNumber => keyNumber;

	private void Reset()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}
	}

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		_home = transform.position;
		_body = GetComponent<Rigidbody2D>();
		_colorGlow = GetComponent<ColorGlow>();
		_lit = IsRecordedLit() || (_remembered && !UsesPersistentRecord);
		_awoken = true;
		ApplyVisual();
		ApplyChain();
	}

	/// <inheritdoc/>
	public void RestoreRemembered(bool changed)
	{
		_remembered = changed;
		if (!_awoken || !changed || _lit || UsesPersistentRecord)
		{
			return;
		}

		// Start 전이라 Start가 타오르는 봉화의 신호를 대상에 보낸다.
		_lit = true;
		ApplyVisual();
	}

	private void Start()
	{
		// 이미 타오른 봉화는 대상의 Awake가 끝난 뒤 켜진 신호를 보낸다.
		if (_lit)
		{
			PowerTargets.Send(targets, true);
		}
	}

	// ---- 켜기

	/// <summary>불이나 빛이 닿았다. 이미 타오르면 아무 일도 없다.</summary>
	public void Ignite()
	{
		if (_lit)
		{
			return;
		}

		_lit = true;
		if (!string.IsNullOrEmpty(litFlagId))
		{
			GameFlags.Set(litFlagId);
		}

		ApplyVisual();
		PowerTargets.Send(targets, true);
		if (igniteSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(igniteSfx);
		}

		if (keyDoor != null)
		{
			CollectDoorKey();
		}
		else if (!string.IsNullOrEmpty(litToast))
		{
			HudOverlay.Toast(litToast);
		}
	}

	/// <summary>처음부터 타오르고 있어야 하는지: 봉화 문의 열쇠를 이미 얻었거나 Lit Flag Id가 켜져 있다.</summary>
	private bool IsRecordedLit()
	{
		if (keyDoor != null && keyDoor.HasValidId && keyDoor.IsKeyCollected(keyNumber))
		{
			return true;
		}

		return !string.IsNullOrEmpty(litFlagId) && GameFlags.Has(litFlagId);
	}

	/// <summary>
	/// 봉화 문의 열쇠를 얻는다(플래그). 열쇠를 주웠을 때처럼 코기를 잠깐 멈추고 문에 불꽃 표시가 생기는 것을 보여 준다(다른 방이면 다녀온다).
	/// 코기는 봉화에 닿지 않아도 된다(불꽃이나 빛이 켰다): 그 순간 코기가 있던 자리(또는 Return Point)로 돌아온다.
	/// </summary>
	private void CollectDoorKey()
	{
		if (!keyDoor.HasValidId || keyDoor.IsKeyCollected(keyNumber))
		{
			return;
		}

		PlayerLogic player = FindFirstObjectByType<PlayerLogic>();
		Vector3 back = returnPoint != null ? returnPoint.position : player != null ? player.transform.position : transform.position;
		if (!KeyDoorVision.Begin(keyDoor, keyNumber, player, back, showDoor && player != null) && !keyDoor.IsKeyCollected(keyNumber))
		{
			// 다른 열쇠 연출이 도는 중이면 기록만 한다(문은 다음에 보면 채워져 있다).
			KeyDoorProgress.Collect(keyDoor.Id, keyNumber, keyDoor.KeyCount, out _, out _);
		}
	}

	/// <inheritdoc/>
	public bool CanBeActivatedByFire => litByFire && !_lit;

	/// <inheritdoc/>
	public void ActivateByFire()
	{
		if (litByFire)
		{
			Ignite();
		}
	}

	/// <inheritdoc/>
	public void SetLaserPower(bool powerOn)
	{
		if (powerOn && litByLight)
		{
			Ignite();
		}
	}

	// ---- 살펴보기(코기는 켤 수 없다)

	/// <inheritdoc/>
	public void Interact(PlayerLogic player)
	{
		// CanInteract가 언제나 false라 불리지 않는다. 막힌 문구는 PlayerInteractor가 띄운다.
	}

	/// <inheritdoc/>
	public bool CanInteract(PlayerLogic player)
	{
		return false;
	}

	/// <inheritdoc/>
	public void OnInteractBlocked(PlayerLogic player)
	{
	}

	/// <inheritdoc/>
	public string BlockedFallbackLine => _lit ? litLine : unlitLine;

	// ---- 매달린 봉화 내리기

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		_powered = powered;
	}

	private void FixedUpdate()
	{
		if (lowerDistance <= 0f)
		{
			return;
		}

		Vector3 goal = _home + Vector3.down * (_powered ? lowerDistance : 0f);
		Vector3 current = _body != null ? (Vector3)_body.position : transform.position;
		if ((current - goal).sqrMagnitude < 0.000001f)
		{
			return;
		}

		// 방에 들어온 직후(RoomStartGrace)에 정해진 높이로는 사슬을 풀지 않고 바로 놓는다(빛 받이가 내리는 봉화도 처음부터 내려와 있다, progress.md 3-105장).
		Vector3 next = RoomStartGrace.IsActive ? goal : Vector3.MoveTowards(current, goal, lowerSpeed * Time.fixedDeltaTime);
		if (_body != null && RoomStartGrace.IsActive)
		{
			_body.position = next;
			transform.position = next;
		}
		else if (_body != null)
		{
			_body.MovePosition(next);
		}
		else
		{
			transform.position = next;
		}
	}

	private void LateUpdate()
	{
		if (lowerDistance > 0f)
		{
			ApplyChain();
		}

		if (!_lit || spriteRenderer == null || spriteLit.Length < 2)
		{
			return;
		}

		_frameTime += Time.deltaTime;
		if (_frameTime < litFrameSeconds)
		{
			return;
		}

		_frameTime = 0f;
		_frame = (_frame + 1) % spriteLit.Length;
		if (spriteLit[_frame] != null)
		{
			spriteRenderer.sprite = spriteLit[_frame];
		}
	}

	/// <summary>사슬을 처음 자리의 고리(home + 앵커 + chainLength)에서 지금 봉화까지 늘인다.</summary>
	private void ApplyChain()
	{
		if (chain == null)
		{
			return;
		}

		Vector3 home = Application.isPlaying ? _home : transform.position;
		float drop = home.y - transform.position.y;
		float length = Mathf.Max(0f, chainLength + drop);
		chain.drawMode = SpriteDrawMode.Tiled;
		chain.size = new Vector2(chain.size.x, length);
		chain.transform.localPosition = new Vector3(0f, chainAnchorOffset + length * 0.5f, 0f);
		chain.enabled = length > 0.01f;
	}

	private void ApplyVisual()
	{
		if (spriteRenderer != null)
		{
			Sprite sprite = _lit && spriteLit.Length > 0 ? spriteLit[Mathf.Clamp(_frame, 0, spriteLit.Length - 1)] : spriteUnlit;
			if (sprite != null)
			{
				spriteRenderer.sprite = sprite;
			}
		}

		if (glowLight != null)
		{
			glowLight.enabled = _lit;
			glowLight.intensity = glowIntensity;
		}

		// 타오르는 봉화 둘레는 원래 색으로 보인다(보이는 색만, progress.md 3-78장).
		if (_colorGlow != null)
		{
			_colorGlow.enabled = _lit;
		}
	}

	/// <summary>에디터에서 사슬 길이를 지금 값에 맞춘다(배치 도구가 부른다. OnValidate에서는 그림 크기를 바꾸지 않는다).</summary>
	public void ApplyLayout()
	{
		ApplyChain();
	}

	private void OnValidate()
	{
		PowerTargets.Validate(targets, this);
	}

	private void OnDrawGizmos()
	{
		if (lowerDistance > 0f)
		{
			Vector3 home = Application.isPlaying ? _home : transform.position;
			Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.9f);
			Gizmos.DrawLine(home, home + Vector3.down * lowerDistance);
			Gizmos.DrawWireCube(home + Vector3.down * lowerDistance, new Vector3(0.8f, 0.8f, 0f));
		}
	}
}
