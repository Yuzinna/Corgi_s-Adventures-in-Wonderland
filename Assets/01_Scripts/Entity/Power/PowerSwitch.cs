using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전원 스위치(레버). E로 켜고 끈다. 연결된 IPowerable(전기벽 등)에 신호를 보낸다.
/// 상호작용 레이어(Interactable)에 두고 트리거 콜라이더를 붙인다. 방 상태는 입장할 때마다 초기화되므로 저장하지 않는다.
/// 불꽃(SurfaceCrawler)이 닿아도 눌린다(IFireActivatable).
///
/// 한 번만 켜지는 레버(<see cref="oneWay"/>, 엘리베이터 레버 같은 지름길 장치): 켠 뒤로는 끌 수 없고 E 대상에서도 빠진다.
/// <see cref="onFlagId"/>를 채우면 켜는 순간 그 플래그를 켜서(영구) 방에 다시 들어와도 켜진 채로 시작한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PowerSwitch : MonoBehaviour, IInteractable, IFireActivatable
{
	[Header("연결")]
	[Tooltip("신호를 받을 장치. IPowerable을 구현한 컴포넌트(예: ElectricBarrier)를 끌어다 놓는다.")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Tooltip("시작할 때 스위치가 켜져 있는지. 켜짐 = 대상에 전원 공급(전기벽이 작동). 끄면 전기벽이 꺼진다.")]
	[SerializeField] private bool startOn = true;

	[Tooltip("켜면 신호를 뒤집는다: 스위치 켜짐 = 대상 꺼짐. 평소에는 끈다.")]
	[SerializeField] private bool invertSignal;

	[Header("한 번만 켜지는 레버")]
	[Tooltip("켜면 한 번 켠 뒤로는 끌 수 없다(엘리베이터 레버 같은 지름길 장치). 켜진 뒤에는 E로 고를 수 없다.")]
	[SerializeField] private bool oneWay;

	[Tooltip("한 번만 켜지는 레버일 때만 쓴다. 켜는 순간 이 플래그를 켜고(영구), 방에 들어올 때 이 플래그가 켜져 있으면 처음부터 켜진 채로 시작한다. 비워 두면 방에 들어올 때마다 처음 상태다.")]
	[FlagId(FlagRole.Sets)]
	[SerializeField] private string onFlagId;

	[Header("표시")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteOn;
	[SerializeField] private Sprite spriteOff;

	[Header("소리")]
	[SerializeField] private AudioClip toggleSfx;

	[Tooltip("연타로 신호가 겹치지 않게 하는 최소 간격(초).")]
	[SerializeField] private float cooldown = 0.15f;

	private bool _isOn;
	private float _nextAllowedTime;

	public bool IsOn => _isOn;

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
		_isOn = startOn || (UsesFlag && GameFlags.Has(onFlagId));
		ApplyVisual();
		ApplyInteractable();
	}

	/// <summary>한 번만 켜지는 레버이고 이미 켜져 있다(더는 바꿀 수 없다).</summary>
	public bool IsLatched => oneWay && _isOn;

	private bool UsesFlag => oneWay && !string.IsNullOrEmpty(onFlagId);

	private void Start()
	{
		// 대상의 Awake가 모두 끝난 뒤 시작 신호를 보낸다.
		SendSignal();
	}

	public void Interact(PlayerLogic player)
	{
		if (Time.unscaledTime < _nextAllowedTime || IsLatched)
		{
			return;
		}

		_nextAllowedTime = Time.unscaledTime + cooldown;
		SetOn(!_isOn, true);
	}

	/// <summary>불꽃이 닿으면 눌린다(켜져 있으면 끄고, 꺼져 있으면 켠다). 한 번만 켜지는 레버가 이미 켜져 있으면 무시한다.</summary>
	public bool CanBeActivatedByFire => !IsLatched;

	public void ActivateByFire()
	{
		Interact(null);
	}

	public void SetOn(bool on, bool playSfx = false)
	{
		if (_isOn == on || IsLatched)
		{
			return;
		}

		_isOn = on;
		ApplyVisual();
		SendSignal();

		if (_isOn && UsesFlag)
		{
			GameFlags.Set(onFlagId);
		}

		ApplyInteractable();

		if (playSfx && toggleSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(toggleSfx);
		}
	}

	/// <summary>한 번만 켜지는 레버가 켜지면 트리거를 꺼서 E(가장 가까운 대상)와 불꽃의 대상에서 뺀다.</summary>
	private void ApplyInteractable()
	{
		if (!IsLatched)
		{
			return;
		}

		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.enabled = false;
		}
	}

	private void SendSignal()
	{
		PowerTargets.Send(targets, _isOn != invertSignal);
	}

	private void ApplyVisual()
	{
		if (spriteRenderer == null)
		{
			return;
		}

		Sprite sprite = _isOn ? spriteOn : spriteOff;
		if (sprite != null)
		{
			spriteRenderer.sprite = sprite;
		}
	}

	private void OnValidate()
	{
		PowerTargets.Validate(targets, this);

		if (!Application.isPlaying)
		{
			_isOn = startOn;
			ApplyVisual();
		}
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.9f);
		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] != null)
			{
				Gizmos.DrawLine(transform.position, targets[i].transform.position);
			}
		}
	}
}
