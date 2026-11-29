using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전원 스위치(레버). E로 켜고 끈다. 연결된 IPowerable(전기벽 등)에 신호를 보낸다.
/// 상호작용 레이어(Interactable)에 두고 트리거 콜라이더를 붙인다.
/// 탐험형 방에서는 문으로 나갔다 와도 당긴 상태를 기억한다(<see cref="RoomDeviceMemory"/>, 설정 없음). 죽거나 R을 누르면 들어올 때의 상태로 돌아간다.
/// 불꽃(SurfaceCrawler)이 닿아도 눌린다(IFireActivatable).
///
/// 한 번만 당기는 레버(<see cref="oneWay"/>, 엘리베이터 레버나 덩굴을 걷는 레버 같은 지름길 장치): 처음 상태(<see cref="startOn"/>)에서 한 번 당기면
/// 되돌릴 수 없고 E 대상에서도 빠진다. 켜진 채 시작하는 레버(덩굴을 끄는 레버)도, 꺼진 채 시작하는 레버(엘리베이터를 켜는 레버)도 같다.
/// <see cref="onFlagId"/>를 채우면 당기는 순간 그 플래그를 켜서(영구, 죽어도 남는다) 방에 다시 들어와도 당겨진 채로 시작한다.
/// 다른 방의 문이나 쇠창살이 이 레버를 따라야 할 때 쓴다(같은 방 안의 상태는 방 기억이 맡는다).
///
/// 카메라 연출(<see cref="focusCamera"/>): 코기가 E로 당기면 카메라가 작동시킨 대상(켜져 있는 것만)으로 옮겨 가 클로즈업하고,
/// 도착한 순간 대상에 신호를 보내 작동하는 모습을 보여 준 뒤 돌아온다(<see cref="CameraFocusShot"/>). 레버 그림과 소리는 바로 바뀐다.
/// 기본은 이 방에서 처음 당길 때만 보여 준다(퍼즐처럼 여러 번 당기는 레버가 번거롭지 않게). 불꽃이 누를 때는 연출 없이 바로 신호를 보낸다.
/// WoodLever, ElevatorLever, IronGateLever는 이 프리팹의 변형이라 모두 같다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PowerSwitch : MonoBehaviour, IInteractable, IFireActivatable, IRememberedDevice
{
	[Header("연결")]
	[Tooltip("신호를 받을 장치. IPowerable을 구현한 컴포넌트(예: ElectricBarrier)를 끌어다 놓는다.")]
	[SerializeField] private List<MonoBehaviour> targets = new List<MonoBehaviour>();

	[Tooltip("시작할 때 스위치가 켜져 있는지. 켜짐 = 대상에 전원 공급(전기벽이 작동). 끄면 전기벽이 꺼진다.")]
	[SerializeField] private bool startOn = true;

	[Tooltip("켜면 신호를 뒤집는다: 스위치 켜짐 = 대상 꺼짐. 평소에는 끈다.")]
	[SerializeField] private bool invertSignal;

	[Header("한 번만 당기는 레버")]
	[Tooltip("켜면 처음 상태(Start On)에서 한 번 당긴 뒤로는 되돌릴 수 없다(엘리베이터를 켜는 레버, 덩굴을 끄는 레버 같은 지름길 장치). 당긴 뒤에는 E로 고를 수 없다.")]
	[SerializeField] private bool oneWay;

	[Tooltip("한 번만 당기는 레버일 때만 쓴다. 당기는 순간 이 플래그를 켜고(영구), 방에 들어올 때 이 플래그가 켜져 있으면 처음부터 당겨진 채로 시작한다. 방을 나갔다 와도 덩굴이 꺼져 있거나 엘리베이터가 켜져 있어야 하면 채운다. 비워 두면 방에 들어올 때마다 처음 상태다.")]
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

	[Header("카메라 연출")]
	[Tooltip("코기가 당기면 카메라가 작동시킨 대상으로 다가가 작동하는 모습을 보여 주고 돌아온다. 대상이 씬에 켜져 있을 때만.")]
	[SerializeField] private bool focusCamera = true;

	[Tooltip("켜면 이 방에서 처음 당길 때만 보여 준다. 끄면 당길 때마다 보여 준다.")]
	[SerializeField] private bool focusOnlyFirstTime = true;

	[Tooltip("대상 앞에서 머무르는 시간(초). 문이 다 열리는 것까지 보이게 하려면 늘린다.")]
	[Min(0.2f)]
	[SerializeField] private float focusHoldSeconds = 1.2f;

	[Tooltip("카메라가 대상에 도착해 작동하는 순간 재생할 소리(선택). 대상의 소리(문이 열리는 소리 등)는 따로 난다.")]
	[SerializeField] private AudioClip activatedSfx;

	private bool _isOn;
	private float _nextAllowedTime;
	private bool _focusedOnce;
	private bool _focusing;
	private bool _awoken;
	private bool _remembered;

	public bool IsOn => _isOn;

	/// <inheritdoc/>
	public bool IsChangedFromStart => _awoken ? _isOn != startOn : _remembered;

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
		// 플래그가 켜져 있거나 방 기억이 있으면 지난 방문에 당긴 채로 나간 레버다.
		_isOn = (UsesFlag && GameFlags.Has(onFlagId)) || _remembered ? !startOn : startOn;
		_awoken = true;
		ApplyVisual();
		ApplyInteractable();
	}

	/// <inheritdoc/>
	public void RestoreRemembered(bool changed)
	{
		_remembered = changed;
		if (!_awoken || !changed || _isOn != startOn)
		{
			return;
		}

		// Start(시작 신호) 전이라 대상에는 Start가 바뀐 상태를 보낸다.
		_isOn = !startOn;
		ApplyVisual();
		ApplyInteractable();
	}

	/// <summary>한 번만 당기는 레버이고 이미 당겼다(처음 상태와 다르다, 더는 바꿀 수 없다).</summary>
	public bool IsLatched => oneWay && _isOn != startOn;

	private bool UsesFlag => oneWay && !string.IsNullOrEmpty(onFlagId);

	private void Start()
	{
		// 대상의 Awake가 모두 끝난 뒤 시작 신호를 보낸다.
		SendSignal();
	}

	public void Interact(PlayerLogic player)
	{
		if (Time.unscaledTime < _nextAllowedTime || IsLatched || _focusing)
		{
			return;
		}

		_nextAllowedTime = Time.unscaledTime + cooldown;

		// 코기가 당겼고 보여 줄 대상이 있으면 카메라가 대상에 도착한 순간 신호를 보낸다. 아니면 바로 보낸다.
		Bounds focusBounds = default;
		bool focus = player != null && focusCamera && (!focusOnlyFirstTime || !_focusedOnce)
			&& CameraFocusShot.TryGetFocusBounds(targets, out focusBounds);
		if (!focus)
		{
			SetOn(!_isOn, true);
			return;
		}

		ApplyState(!_isOn, true, false);
		_focusing = true;
		CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
		settings.HoldSeconds = focusHoldSeconds;
		bool started = CameraFocusShot.Begin(this, focusBounds, player, OnFocusArrived, settings);
		if (started)
		{
			_focusedOnce = true;
		}
		else
		{
			OnFocusArrived();
		}
	}

	// 카메라가 대상에 도착했다(또는 연출을 못 했다). 미뤄 둔 신호를 보낸다.
	private void OnFocusArrived()
	{
		if (this == null)
		{
			return;
		}

		_focusing = false;
		SendSignal();
		if (activatedSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(activatedSfx);
		}
	}

	/// <summary>불꽃이 닿으면 눌린다(켜져 있으면 끄고, 꺼져 있으면 켠다). 한 번만 당기는 레버를 이미 당겼으면 무시한다.</summary>
	public bool CanBeActivatedByFire => !IsLatched;

	public void ActivateByFire()
	{
		Interact(null);
	}

	public void SetOn(bool on, bool playSfx = false)
	{
		ApplyState(on, playSfx, true);
	}

	// 레버 상태를 바꾼다. sendSignal이 false면 대상에 보내는 신호만 미룬다(카메라 연출이 도착한 뒤 보낸다).
	private void ApplyState(bool on, bool playSfx, bool sendSignal)
	{
		if (_isOn == on || IsLatched)
		{
			return;
		}

		_isOn = on;
		ApplyVisual();
		if (sendSignal)
		{
			SendSignal();
		}

		if (IsLatched && UsesFlag)
		{
			GameFlags.Set(onFlagId);
		}

		ApplyInteractable();

		if (playSfx && toggleSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(toggleSfx);
		}
	}

	/// <summary>한 번만 당기는 레버를 당기면 트리거를 꺼서 E(가장 가까운 대상)와 불꽃의 대상에서 뺀다.</summary>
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
