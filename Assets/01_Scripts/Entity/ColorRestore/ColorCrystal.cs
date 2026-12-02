using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 색 수정: 코기의 색 번짐이 닿으면 켜지는 스위치. 연결된 <see cref="IPowerable"/>(전기벽, 톱날, 색 문, 이동 발판)에 전원 신호를 보낸다.
/// 번짐이 닿아 있는 동안 서서히 색이 차오르고(스치기만 해서는 켜지지 않는다), 다 차오르면 켜진다.
///
/// - <see cref="CrystalMode.Hold"/>(기본): 번짐이 닿아 있는 동안만 켜진다. 번짐이 끝나면 꺼지므로 게이지 시간 안에 지나가야 하는 구간용.
///   **문(PoweredGate)을 여는 수정은 Hold로 둔다**(빛이 닿아 있는 동안만 열리고 아니면 닫힌다). 그래서 수정은 문에서 번짐 반경(4.9칸) 안에 놓는다.
/// - <see cref="CrystalMode.Latch"/>: 한 번 켜지면 계속 켜져 있다. 승강 발판처럼 켜 두고 타는 장치용.
///   탐험형 방에서는 켜진 채로 문으로 나갔다 와도 켜져 있다(<see cref="RoomDeviceMemory"/>). 죽거나 R을 누르면 들어올 때의 상태로 돌아간다.
/// - 신호는 켜짐 = 전원 공급이다. 전기벽처럼 "켜지면 꺼져야" 하는 대상은 <see cref="invertSignal"/>을 켠다.
///
/// Hold 수정은 기억하지 않는다(방에 들어올 때마다 꺼져 있다). 구멍으로 색이 돌아온 전체 복원에도 반응한다.
/// 위험물 자체는 색과 무관하게 항상 작동한다: 이 수정은 "전원 신호"를 보낼 뿐이고, 위험물이 전원을 받는 장치로 만들어져 있을 때만 영향을 준다.
/// </summary>
public class ColorCrystal : MonoBehaviour, IRememberedDevice
{
	public enum CrystalMode
	{
		/// <summary>한 번 켜지면 유지한다.</summary>
		Latch,

		/// <summary>번짐이 닿아 있는 동안만 켜진다.</summary>
		Hold,
	}

	[Header("연결")]
	[Tooltip("신호를 받을 장치. IPowerable을 구현한 컴포넌트(예: ElectricBarrier, RailSaw, PoweredGate, PoweredMover)를 끌어다 놓는다.")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Tooltip("Hold: 번짐이 닿아 있는 동안만 켜짐(기본, 문은 이것으로). Latch: 한 번 켜지면 방을 나갈 때까지 유지.")]
	[SerializeField] private CrystalMode mode = CrystalMode.Hold;

	[Tooltip("켜면 신호를 뒤집는다: 수정이 켜짐 = 대상 꺼짐. 전기벽이나 톱날을 끄는 수정에 쓴다.")]
	[SerializeField] private bool invertSignal;

	[Header("반응")]
	[Tooltip("이 위치의 색 복원 정도(0~1)가 이 값을 넘으면 색이 차오른다.")]
	[SerializeField, Range(0.05f, 1f)] private float threshold = 0.5f;

	[Tooltip("번짐이 닿아 있어야 하는 시간(초). 스치기만 하면 켜지지 않게 한다.")]
	[SerializeField, Min(0f)] private float chargeSeconds = 0.4f;

	[Tooltip("번짐이 떠난 뒤 차오른 색이 빠지는 시간(초). Hold는 이 시간이 지나야 꺼진다(깜빡임 방지). Latch는 켜지기 전에만 의미가 있다.")]
	[SerializeField, Min(0f)] private float drainSeconds = 0.3f;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteOff;
	[SerializeField] private Sprite spriteOn;

	[Tooltip("색이 차오르는 정도에 따라 밝기가 변하는 빛(선택).")]
	[SerializeField] private Light2D glowLight;

	[Tooltip("완전히 켜졌을 때 빛의 세기.")]
	[SerializeField, Min(0f)] private float glowIntensity = 0.9f;

	[Header("이벤트")]
	[Tooltip("켜지거나 꺼질 때 호출된다(소리, 연출 연결용). 인자는 켜짐 여부.")]
	[SerializeField] private UnityEvent<bool> onStateChanged = new UnityEvent<bool>();

	private float _charge;   // 0~1 색이 차오른 정도
	private bool _lit;
	private bool _awoken;
	private bool _remembered;

	/// <summary>지금 켜져 있는지(색이 다 차올랐는지).</summary>
	public bool IsLit => _lit;

	/// <summary>색이 차오른 정도(0~1). 표시용.</summary>
	public float Charge => _charge;

	/// <inheritdoc/>
	public bool IsChangedFromStart => _awoken ? mode == CrystalMode.Latch && _lit : _remembered;

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		_awoken = true;
		if (_remembered)
		{
			LightUpRemembered();
		}

		ApplyVisual();
	}

	/// <inheritdoc/>
	public void RestoreRemembered(bool changed)
	{
		_remembered = changed;
		if (_awoken && changed)
		{
			LightUpRemembered();
			ApplyVisual();
		}
	}

	// 켜진 채로 나갔던 래치 수정을 켜 둔다. 신호는 Start가 보낸다(Start 전에 불린다).
	private void LightUpRemembered()
	{
		if (mode != CrystalMode.Latch)
		{
			return;
		}

		_lit = true;
		_charge = 1f;
	}

	private void Start()
	{
		// 대상의 Awake가 모두 끝난 뒤 시작 신호를 보낸다.
		SendSignal();
	}

	private void Update()
	{
		bool touched = ColorWorld.AmountAt(transform.position) > threshold;

		if (touched)
		{
			_charge = chargeSeconds <= 0f ? 1f : Mathf.MoveTowards(_charge, 1f, Time.deltaTime / chargeSeconds);
		}
		else if (!(_lit && mode == CrystalMode.Latch))
		{
			_charge = drainSeconds <= 0f ? 0f : Mathf.MoveTowards(_charge, 0f, Time.deltaTime / drainSeconds);
		}

		bool shouldBeLit = _lit;
		if (_charge >= 1f)
		{
			shouldBeLit = true;
		}
		else if (_charge <= 0f && mode == CrystalMode.Hold)
		{
			shouldBeLit = false;
		}

		if (shouldBeLit != _lit)
		{
			_lit = shouldBeLit;
			SendSignal();
			onStateChanged.Invoke(_lit);
			GameSounds.Play(s => _lit ? s.crystalOn : s.crystalOff); // progress.md 3-97장
		}

		ApplyVisual();
	}

	private void SendSignal()
	{
		PowerTargets.Send(targets, _lit != invertSignal);
	}

	private void ApplyVisual()
	{
		if (spriteRenderer != null)
		{
			Sprite sprite = _lit ? spriteOn : spriteOff;
			if (sprite != null && spriteRenderer.sprite != sprite)
			{
				spriteRenderer.sprite = sprite;
			}

			// 차오르는 동안에는 회색에서 원래 색으로 서서히 바뀐다(켜진 그림은 원색 그대로).
			float grey = _lit ? 1f : Mathf.Lerp(0.55f, 1f, _charge);
			spriteRenderer.color = new Color(grey, grey, grey, 1f);
		}

		if (glowLight != null)
		{
			glowLight.intensity = glowIntensity * _charge;
		}
	}

	private void OnValidate()
	{
		PowerTargets.Validate(targets, this);
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.55f, 0.9f, 0.9f);
		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] != null)
			{
				Gizmos.DrawLine(transform.position, targets[i].transform.position);
			}
		}
	}
}
