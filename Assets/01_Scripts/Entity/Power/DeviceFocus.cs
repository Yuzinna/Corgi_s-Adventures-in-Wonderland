using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스스로 켜지고 꺼지는 장치(발판 스위치 <see cref="PressurePlate"/>, 빛 받이 <see cref="LaserReceiver"/>)의 카메라 연출(progress.md 3-94장).
/// 레버(<see cref="PowerSwitch"/>)처럼 장치가 바뀌면 카메라가 연결된 대상으로 다가가(<see cref="CameraFocusShot"/>) 도착한 순간 신호를 보내고,
/// 대상이 켜지거나 꺼지는 모습(문이 열리고 전기벽이 꺼지는 것)을 보여 준 뒤 돌아온다. 그동안 코기는 움직일 수 없다(번짐 게이지도 줄지 않는다).
/// 장치의 그림과 소리는 바로 바뀌고 대상에 가는 신호만 미룬다. 연출 중에 장치가 다시 바뀌면 도착할 때의 상태를 보낸다.
///
/// 보여 주지 않고 바로 신호를 보내는 때:
///  - 방에 들어온 직후(<see cref="SettleSeconds"/>): 처음부터 빛이 닿아 있는 받이, 상자가 올려져 있는 발판이 처음 상태를 맞추는 동안.
///  - 불꽃이 방금 무언가를 누른 직후(<see cref="FireWindowSeconds"/>): 불꽃이 레버나 회전 거울을 쳐서 빛이 오가는 박자 장치는 코기가 한 일이 아니다
///    (레버도 불꽃이 누를 때는 보여 주지 않는다).
///  - 이 방에서 이미 한 번 보여 줬을 때(<see cref="focusOnlyFirstTime"/>, 기본), 다른 연출이 돌고 있을 때, 대상이 씬에 켜져 있지 않을 때, 코기가 죽는 중일 때
///    (발판 위에서 죽으면 몸의 충돌체가 꺼져 발판이 떼어진다).
/// "처음 한 번"은 대상을 켜는 변화와 끄는 변화를 따로 센다(<see cref="TryBegin"/>의 turningOff): 발판 스위치는 눌려서 문이 열릴 때 한 번,
/// 떼어져 문이 닫힐 때 한 번 보여 준다(progress.md 3-104장).
/// 장치마다 끄려면 <see cref="focusCamera"/>를 끈다(코기와 상관없이 저절로 오가는 장치).
/// </summary>
[Serializable]
public sealed class DeviceFocus
{
	/// <summary>방에 들어온 뒤 이 시간 안의 변화는 처음 상태로 본다(초, 게임 시간).</summary>
	public const float SettleSeconds = 1f;

	/// <summary>불꽃이 무언가를 누른 뒤 이 시간 안의 변화는 불꽃이 한 일로 본다(초, 게임 시간).</summary>
	public const float FireWindowSeconds = 0.5f;

	private static float s_lastFireTime = float.NegativeInfinity;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		s_lastFireTime = float.NegativeInfinity;
	}

	[Tooltip("장치가 바뀌면 카메라가 연결된 대상으로 다가가 켜지거나 꺼지는 모습을 보여 주고 돌아온다(레버와 같은 연출). 코기와 상관없이 저절로 오가는 장치는 끈다.")]
	[SerializeField] private bool focusCamera = true;

	[Tooltip("켜면 이 방에서 처음 바뀔 때만 보여 준다(발판 스위치는 대상이 켜질 때와 꺼질 때 한 번씩). 끄면 바뀔 때마다 보여 준다.")]
	[SerializeField] private bool focusOnlyFirstTime = true;

	[Tooltip("대상 앞에서 머무르는 시간(초). 문이 다 열리는 것까지 보이게 하려면 늘린다.")]
	[SerializeField, Min(0.2f)] private float holdSeconds = 1.2f;

	[Tooltip("카메라가 대상에 도착해 신호를 보내는 순간 재생할 소리(선택). 대상의 소리(문이 열리는 소리 등)는 따로 난다.")]
	[SerializeField] private AudioClip activatedSfx;

	[NonSerialized] private bool _focusedOnce;
	[NonSerialized] private bool _focusedOffOnce;
	[NonSerialized] private bool _focusing;
	[NonSerialized] private float _readyTime = float.PositiveInfinity;

	/// <summary>카메라가 대상으로 가는 중이라 신호를 미뤄 두고 있다. 이 동안 장치는 신호를 보내지 않는다(도착할 때 지금 상태를 보낸다).</summary>
	public bool IsFocusing => _focusing;

	/// <summary>불꽃(SurfaceCrawler)이 무언가를 누를 때 부른다. 바로 뒤의 장치 변화는 연출 없이 지나간다.</summary>
	public static void NoteFireActivation()
	{
		s_lastFireTime = Time.time;
	}

	/// <summary>장치의 Start에서 부른다. 이때부터 <see cref="SettleSeconds"/> 뒤의 변화만 보여 준다.</summary>
	public void OnRoomStart()
	{
		_readyTime = Time.time + SettleSeconds;
		_focusedOnce = false;
		_focusedOffOnce = false;
		_focusing = false;
	}

	/// <summary>
	/// 장치가 바뀌었을 때 부른다. 연출을 시작했으면 true를 돌려주고 카메라가 도착하면 sendSignal을 부른다(장치가 그 사이 지워졌으면 부르지 않는다).
	/// false면 연출하지 않으므로 부르는 쪽이 바로 신호를 보낸다.
	/// turningOff는 대상을 끄는 변화인지다. "처음 한 번"을 켜는 변화와 따로 센다(발판 스위치). 넘기지 않으면(빛 받이) 모든 변화를 한 번으로 센다.
	/// </summary>
	public bool TryBegin(MonoBehaviour owner, IEnumerable<MonoBehaviour> targets, Action sendSignal, bool turningOff = false)
	{
		bool shownBefore = turningOff ? _focusedOffOnce : _focusedOnce;
		if (owner == null || !focusCamera || _focusing || (focusOnlyFirstTime && shownBefore))
		{
			return false;
		}

		float now = Time.time;
		if (now < _readyTime || now - s_lastFireTime < FireWindowSeconds)
		{
			return false;
		}

		if (!CameraFocusShot.TryGetFocusBounds(targets, out Bounds bounds))
		{
			return false;
		}

		// 죽는 중이면 보여 주지 않는다: 카메라는 죽음 연출에 멈춰 있고 곧 방을 다시 불러온다.
		PlayerLogic player = UnityEngine.Object.FindFirstObjectByType<PlayerLogic>();
		if (player != null && player.TryGetComponent(out PlayerDeath death) && death.IsDead)
		{
			return false;
		}

		CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
		settings.HoldSeconds = holdSeconds;

		_focusing = true;
		bool started = CameraFocusShot.Begin(owner, bounds, player, () => Arrive(owner, sendSignal), settings);
		if (!started)
		{
			_focusing = false;
			return false;
		}

		if (turningOff)
		{
			_focusedOffOnce = true;
		}
		else
		{
			_focusedOnce = true;
		}

		return true;
	}

	// 카메라가 대상에 도착했다(또는 방을 떠나며 연출이 지워졌다). 미뤄 둔 신호를 보낸다.
	private void Arrive(MonoBehaviour owner, Action sendSignal)
	{
		_focusing = false;
		if (owner == null)
		{
			return;
		}

		sendSignal?.Invoke();
		if (activatedSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(activatedSfx);
		}
	}
}
