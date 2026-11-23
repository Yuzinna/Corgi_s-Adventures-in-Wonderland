using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전원 스위치(레버). E로 켜고 끈다. 연결된 IPowerable(전기벽 등)에 신호를 보낸다.
/// 상호작용 레이어(Interactable)에 두고 트리거 콜라이더를 붙인다. 방 상태는 입장할 때마다 초기화되므로 저장하지 않는다.
/// 불꽃(SurfaceCrawler) 등이 Interact(null)로 눌러도 동작한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PowerSwitch : MonoBehaviour, IInteractable
{
	[Header("연결")]
	[Tooltip("신호를 받을 장치. IPowerable을 구현한 컴포넌트(예: ElectricBarrier)를 끌어다 놓는다.")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Tooltip("시작할 때 스위치가 켜져 있는지. 켜짐 = 대상에 전원 공급(전기벽이 작동). 끄면 전기벽이 꺼진다.")]
	[SerializeField] private bool startOn = true;

	[Tooltip("켜면 신호를 뒤집는다: 스위치 켜짐 = 대상 꺼짐. 평소에는 끈다.")]
	[SerializeField] private bool invertSignal;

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
		_isOn = startOn;
		ApplyVisual();
	}

	private void Start()
	{
		// 대상의 Awake가 모두 끝난 뒤 시작 신호를 보낸다.
		SendSignal();
	}

	public void Interact(PlayerLogic player)
	{
		if (Time.unscaledTime < _nextAllowedTime)
		{
			return;
		}

		_nextAllowedTime = Time.unscaledTime + cooldown;
		SetOn(!_isOn, true);
	}

	public void SetOn(bool on, bool playSfx = false)
	{
		if (_isOn == on)
		{
			return;
		}

		_isOn = on;
		ApplyVisual();
		SendSignal();

		if (playSfx && toggleSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(toggleSfx);
		}
	}

	private void SendSignal()
	{
		bool powered = _isOn != invertSignal;
		for (int i = 0; i < targets.Count; i++)
		{
			IPowerable target = targets[i] as IPowerable;
			if (target != null)
			{
				target.SetPowered(powered);
			}
		}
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
		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] != null && !(targets[i] is IPowerable))
			{
				Debug.LogWarning($"[PowerSwitch] '{targets[i].name}'의 {targets[i].GetType().Name}은 IPowerable이 아니라 연결할 수 없습니다.", this);
				targets[i] = null;
			}
		}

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
