using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 레버로 여닫는 쇠창살 문. 움직임 계산은 <see cref="IronGateMotion"/>(Corgi.Core, 테스트 있음)이 한다.
///
/// - 전원(IPowerable)이 들어오면 창살이 위 덮개(천장) 속으로 천천히 올라가 길이 열리고, 끊기면 떨어지듯 쾅 닫힌다.
///   보통 레버(프리팹 Puzzle/IronGate/IronGateLever, 당길 때마다 열고 닫음)의 Targets에 이 문을 넣는다.
///   색 수정(ColorCrystal) 같은 다른 신호도 된다. 열린 채로 두려면 레버의 One Way를 켜고, 영구로 남기려면 On Flag Id를 채운 뒤
///   같은 플래그를 <see cref="openedByFlag"/>에 넣는다(레버가 다른 방에 있는 지름길 문도 이것으로 만든다).
/// - 창살은 Ground 레이어의 콜라이더라서 코기와 상자를 막고 **레이저도 막는다**(Laser는 Ground에 부딪히면 멈춘다).
///   콜라이더는 보이는 창살과 같이 줄어들어서, 창살 끝이 레이저보다 높이 올라가야 레이저가 지나간다.
/// - 닫히는 동안 창살 아래에 코기나 상자가 있으면 그 자리에서 멈췄다가 비키면 다시 떨어진다(끼임 방지).
/// - 방에 들어올 때는 움직이지 않고 그 상태(전원 또는 플래그)로 놓인다. 들어온 직후(<see cref="RoomStartGrace"/>, 0.3초)에 온 신호도 같다
///   (빛줄기가 거울을 지나 받이에 닿기까지 몇 프레임 걸린다).
///
/// 놓는 법: 루트를 통로 칸 가운데(x.5), 바닥 윗면에 놓고 <see cref="height"/>를 바닥에서 천장까지의 높이(정수 칸)로 맞춘다.
/// 위 덮개는 천장 첫 줄에 반 칸 겹쳐 그려진다(충돌 없음). 창살 폭은 3/4칸이다.
/// </summary>
public class IronGate : MonoBehaviour, IPowerable
{
	[Header("크기와 움직임")]
	[Tooltip("문 높이(칸) = 바닥 윗면에서 천장까지. 닫히면 창살이 이만큼 막고, 열리면 이만큼 올라가 덮개 속으로 들어간다.")]
	[Min(1f)]
	[SerializeField] private float height = 3f;

	[Tooltip("여는 속도(칸/초, 일정). 3칸 문은 1.2초.")]
	[Min(0.1f)]
	[SerializeField] private float openSpeed = 2.5f;

	[Tooltip("닫힐 때의 가속도(칸/초²). 클수록 쾅 떨어진다. 30이면 3칸 문이 약 0.45초에 닫힌다.")]
	[Min(1f)]
	[SerializeField] private float closeAcceleration = 30f;

	[Tooltip("닫힐 때의 최고 속도(칸/초).")]
	[Min(0.5f)]
	[SerializeField] private float closeMaxSpeed = 12f;

	[Header("전원")]
	[Tooltip("시작할 때부터 열려 있는지(전원이 들어온 것처럼). 레버로 열려면 끈다(레버가 시작 신호를 보낸다).")]
	[SerializeField] private bool startPowered;

	[Tooltip("이 플래그가 켜져 있으면 신호와 상관없이 열린다. 한 번만 당기는 레버(One Way)의 On Flag Id와 같은 값을 넣으면 방에 다시 들어와도 열려 있다.")]
	[FlagId(FlagRole.Requires)]
	[SerializeField] private string openedByFlag;

	[Header("끼임 방지")]
	[Tooltip("닫히는 동안 창살 아래에 이 레이어의 움직이는 물체(코기, 상자)가 있으면 멈춰 기다린다.")]
	[SerializeField] private LayerMask crushCheckMask = ~0;

	[Header("부품 (프리팹에 연결돼 있다)")]
	[Tooltip("창살의 콜라이더(Ground 레이어). 보이는 창살과 같이 줄어든다.")]
	[SerializeField] private BoxCollider2D barsCollider;

	[Tooltip("창살 몸통(Tiled 그림, 피벗 아래 가운데). 창끝 위에서 문 꼭대기까지 늘어난다.")]
	[SerializeField] private SpriteRenderer barsBody;

	[Tooltip("창살 아래 끝의 창끝(피벗 아래 가운데).")]
	[SerializeField] private SpriteRenderer barsTips;

	[Tooltip("천장의 덮개(피벗 아래 가운데). 문 꼭대기에 놓인다.")]
	[SerializeField] private SpriteRenderer housing;

	[Header("연출")]
	[SerializeField] private AudioClip openSfx;
	[SerializeField] private AudioClip openedSfx;
	[SerializeField] private AudioClip slamSfx;

	[Range(0f, 1f)]
	[SerializeField] private float sfxVolume = 0.8f;

	[Tooltip("쾅 닫힐 때 바닥에서 피어오르는 먼지. 비워도 된다.")]
	[SerializeField] private ParticleSystem dust;

	[Tooltip("쾅 닫힐 때 카메라를 살짝 흔든다. 비워 두면 흔들지 않는다.")]
	[SerializeField] private CinemachineImpulseSource impulse;

	[SerializeField] private float impulseForce = 0.15f;

	/// <summary>창살이 그려지는 단위(1px). 도트가 번지지 않게 위치를 이 단위로 맞춘다.</summary>
	private const float Pixel = 1f / 16f;

	/// <summary>막힘을 볼 때 창살 폭을 양옆으로 줄이는 양(칸). 옆에 붙어 선 것을 막힘으로 보지 않는다.</summary>
	private const float BlockInset = 0.04f;

	private readonly Collider2D[] _buffer = new Collider2D[8];

	private IronGateMotion _motion;
	private bool _signal;
	private bool _placed;
	private float _shownLift = -1f;

	/// <summary>열려야 한다(신호 또는 플래그).</summary>
	public bool IsPowered => _signal || (!string.IsNullOrEmpty(openedByFlag) && GameFlags.Has(openedByFlag));

	public IronGatePhase Phase => _motion != null ? _motion.Phase : (startPowered ? IronGatePhase.Open : IronGatePhase.Closed);

	/// <summary>창살 아래 끝이 바닥에서 올라간 높이(0 닫힘 ~ Height 열림).</summary>
	public float Lift => _motion != null ? _motion.Lift : (startPowered ? height : 0f);

	public float Height => height;

	/// <summary>닫히다가 아래에 무언가 있어 기다리는 중(시험과 디버깅용).</summary>
	public bool IsHeld => _motion != null && _motion.IsHeld;

	public BoxCollider2D BarsCollider => barsCollider;

	// ------------------------------------------------------------------ 생명 주기

	private void Awake()
	{
		_signal = startPowered;
		_motion = new IronGateMotion(height, openSpeed, closeAcceleration, closeMaxSpeed, IsPowered);
		_motion.Started += HandleStarted;
		_motion.Arrived += HandleArrived;
		ApplyLayout(_motion.Lift);
	}

	private void OnDestroy()
	{
		if (_motion != null)
		{
			_motion.Started -= HandleStarted;
			_motion.Arrived -= HandleArrived;
		}
	}

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		_signal = powered;
	}

	private void FixedUpdate()
	{
		if (_motion == null)
		{
			return;
		}

		// 첫 물리 프레임에는 움직이지 않고 그 상태로 놓는다. 레버의 시작 신호(Start)와 플래그가 이때는 모두 들어와 있다.
		if (!_placed)
		{
			_placed = true;
			_motion.SnapTo(IsPowered);
			ApplyLayout(_motion.Lift);
			return;
		}

		// 방에 들어온 직후(RoomStartGrace)에 바뀐 신호도 움직이지 않고 그 상태로 놓는다. 빛줄기는 거울마다 한 프레임 늦게 받이에 닿아
		// 첫 프레임 뒤에 신호가 온다(progress.md 3-105장). 닫는 쪽은 창살이 내려올 자리가 비어 있을 때만(아니면 아래처럼 기다리며 닫힌다).
		bool open = IsPowered;
		if (RoomStartGrace.IsActive && open != _motion.TargetOpen && (open || !IsClosedSpaceOccupied()))
		{
			_motion.SnapTo(open);
			ApplyLayout(_motion.Lift);
			return;
		}

		_motion.SetTarget(open);
		bool blocked = _motion.Phase == IronGatePhase.Closing && IsClosingBlocked();
		if (_motion.Step(Time.fixedDeltaTime, blocked) != 0f)
		{
			ApplyLayout(_motion.Lift);
		}
	}

	/// <summary>창살 아래 끝 바로 밑(이번 프레임에 떨어질 수 있는 거리)에 코기나 상자(움직이는 물체)가 있는지.</summary>
	private bool IsClosingBlocked()
	{
		if (barsCollider == null)
		{
			return false;
		}

		float band = closeMaxSpeed * Time.fixedDeltaTime + 0.02f;
		Vector2 bottom = transform.TransformPoint(new Vector3(barsCollider.offset.x, _motion.Lift, 0f));
		return HasMoverIn(bottom + Vector2.down * (band * 0.5f), band);
	}

	/// <summary>창살이 다 내려왔을 때 차지할 자리(바닥에서 꼭대기까지)에 코기나 상자가 있는지. 닫힌 채로 바로 놓아도 되는지 볼 때 쓴다.</summary>
	private bool IsClosedSpaceOccupied()
	{
		if (barsCollider == null)
		{
			return false;
		}

		float worldHeight = height * Mathf.Abs(transform.lossyScale.y);
		Vector2 center = transform.TransformPoint(new Vector3(barsCollider.offset.x, height * 0.5f, 0f));
		return HasMoverIn(center, worldHeight);
	}

	/// <summary>창살 폭(양옆을 조금 줄임), 높이 boxHeight인 영역에 움직이는 물체(Dynamic 리지드바디)가 있는지.</summary>
	private bool HasMoverIn(Vector2 center, float boxHeight)
	{
		Vector3 scale = transform.lossyScale;
		float width = Mathf.Max(0.02f, barsCollider.size.x * Mathf.Abs(scale.x) - BlockInset * 2f);
		ContactFilter2D filter = new ContactFilter2D { useLayerMask = true, layerMask = crushCheckMask, useTriggers = false };
		int count = Physics2D.OverlapBox(center, new Vector2(width, boxHeight), 0f, filter, _buffer);
		for (int i = 0; i < count; i++)
		{
			Collider2D other = _buffer[i];
			if (other == null || other == barsCollider || other.transform.IsChildOf(transform))
			{
				continue;
			}

			Rigidbody2D body = other.attachedRigidbody;
			if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
			{
				return true;
			}
		}

		return false;
	}

	// ------------------------------------------------------------------ 소리와 연출

	private void HandleStarted(bool opening)
	{
		if (opening)
		{
			PlaySfx(openSfx);
		}
	}

	private void HandleArrived(bool open)
	{
		if (open)
		{
			PlaySfx(openedSfx);
			return;
		}

		PlaySfx(slamSfx);
		if (dust != null)
		{
			dust.Play();
		}

		if (impulse != null && impulseForce > 0f)
		{
			impulse.GenerateImpulse(impulseForce);
		}
	}

	private void PlaySfx(AudioClip clip)
	{
		if (clip != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, sfxVolume);
		}
	}

	// ------------------------------------------------------------------ 배치

	/// <summary>
	/// 창살을 그 높이로 놓는다: 창끝은 아래 끝에, 몸통은 창끝 위에서 문 꼭대기까지, 콜라이더는 아래 끝에서 꼭대기까지.
	/// 몸통은 아래에서부터 타일이 이어지므로 창살 무늬가 창끝과 함께 올라간다. 꼭대기 위로 나온 부분은 그리지 않는다(덮개 뒤).
	/// </summary>
	private void ApplyLayout(float lift)
	{
		float snapped = Mathf.Clamp(Mathf.Round(lift / Pixel) * Pixel, 0f, height);
		if (Mathf.Approximately(snapped, _shownLift))
		{
			return;
		}

		_shownLift = snapped;
		float barsLength = height - snapped;

		if (barsCollider != null)
		{
			bool solid = barsLength > 0.01f;
			if (solid)
			{
				barsCollider.size = new Vector2(barsCollider.size.x, barsLength);
				barsCollider.offset = new Vector2(barsCollider.offset.x, snapped + barsLength * 0.5f);
			}

			if (barsCollider.enabled != solid)
			{
				barsCollider.enabled = solid;
			}
		}

		float tipsHeight = 0f;
		if (barsTips != null)
		{
			tipsHeight = barsTips.sprite != null ? barsTips.sprite.bounds.size.y : 0f;
			SetLocalIfChanged(barsTips.transform, new Vector3(0f, snapped, 0f));
		}

		if (barsBody != null)
		{
			float bodyLength = Mathf.Max(0f, barsLength - tipsHeight);
			SetLocalIfChanged(barsBody.transform, new Vector3(0f, snapped + tipsHeight, 0f));
			bool visible = bodyLength > 0.001f;
			if (visible && barsBody.drawMode == SpriteDrawMode.Tiled)
			{
				Vector2 size = new Vector2(barsBody.size.x, bodyLength);
				if (barsBody.size != size)
				{
					barsBody.size = size;
				}
			}

			if (barsBody.enabled != visible)
			{
				barsBody.enabled = visible;
			}
		}

		if (housing != null)
		{
			SetLocalIfChanged(housing.transform, new Vector3(0f, height, 0f));
		}
	}

	private static void SetLocalIfChanged(Transform target, Vector3 local)
	{
		if ((target.localPosition - local).sqrMagnitude > 0.000001f)
		{
			target.localPosition = local;
		}
	}

	private void OnValidate()
	{
		height = Mathf.Max(1f, height);
#if UNITY_EDITOR
		// 타일 그림의 크기를 OnValidate 중에 바꾸면 Unity가 경고하므로 한 박자 늦춘다(Elevator와 같은 방식).
		UnityEditor.EditorApplication.delayCall += () =>
		{
			if (this == null || Application.isPlaying || UnityEditor.EditorUtility.IsPersistent(this))
			{
				return;
			}

			_shownLift = -1f;
			ApplyLayout(startPowered ? height : 0f);
		};
#endif
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = new Color(0.55f, 0.75f, 0.85f, 0.9f);
		Vector3 bottom = transform.position;
		Gizmos.DrawWireCube(bottom + Vector3.up * (height * 0.5f), new Vector3(1f, height, 0f));
	}
}
