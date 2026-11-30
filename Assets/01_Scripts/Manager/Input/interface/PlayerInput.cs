using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour, Platformer.IPlayerActions
{
	private PlayerLogic plLogic;
	private PlayerColorBloom plBloom;
	private bool _isCallbackRegistered = false;

	private void Awake()
	{
		plLogic = GetComponent<PlayerLogic>();
		// 능력 컴포넌트는 프리팹을 고치지 않도록 여기서 붙인다. 능력이 없으면 아무 일도 하지 않는다.
		// 거꾸로 발바닥은 키가 없고 반전 표시 위에서 E로 쓴다(GravityFlipPadSwitch가 이 컴포넌트를 부른다).
		if (GetComponent<PlayerAbilities>() == null)
		{
			gameObject.AddComponent<PlayerAbilities>();
		}

		// 색 번짐도 같은 방식으로 붙인다. 슬라임 동료가 합류하기 전, 또는 방이 허용하지 않으면 아무 일도 하지 않는다.
		plBloom = GetComponent<PlayerColorBloom>();
		if (plBloom == null)
		{
			plBloom = gameObject.AddComponent<PlayerColorBloom>();
		}

		if (plLogic == null)
		{
			Debug.LogError("PlayerInput requires a PlayerLogic on the same GameObject.");
		}
	}

	private void OnEnable()
	{
		// InputManager가 이미 있으면 바로 등록하고, 아직 없으면 생길 때까지 기다린다.
		if (!TryRegisterCallbacks())
		{
			StartCoroutine(WaitForInputManagerAndRegister());
		}
	}

	private void OnDisable()
	{
		if (plLogic != null)
		{
			plLogic.SetPullHeld(false);
		}

		// 이 스크립트가 비활성화되거나 파괴될 때만 콜백 제거
		if (InputManager.Instance != null && _isCallbackRegistered)
		{
			InputManager.Instance.Actions.Player.RemoveCallbacks(this);
			_isCallbackRegistered = false;
		}
	}

	private bool TryRegisterCallbacks()
	{
		if (_isCallbackRegistered) return true;
		if (InputManager.Instance == null || InputManager.Instance.Actions == null) return false;

		InputManager.Instance.Actions.Player.AddCallbacks(this);
		_isCallbackRegistered = true;
		return true;
	}

	// InputManager 초기화를 기다리는 코루틴 (비활성화되면 자동으로 멈춘다)
	private IEnumerator WaitForInputManagerAndRegister()
	{
		while (!TryRegisterCallbacks())
		{
			yield return null;
		}
	}

	private void Update()
	{
		Platformer actions = InputManager.Instance != null ? InputManager.Instance.Actions : null;
		if (plLogic == null || actions == null)
		{
			return;
		}

		// 당기기(기본 Shift, 키 설정에서 바꾼다)는 누르고 있는 동안 켜진다.
		// 이동 잠금이 풀린 순간에도 다시 켜지도록 콜백 대신 매 프레임 넘긴다(SetPullHeld가 잠금을 본다).
		plLogic.SetPullHeld(actions.Player.Pull.IsPressed());
	}

	public void OnMove(InputAction.CallbackContext context)
	{
		// Move는 1D Axis(← -1, 0, 1 →)다.
		if (context.performed)
		{
			ApplyMove(context.ReadValue<float>());
		}
		else if (context.canceled)
		{
			ApplyMove(0f);
		}
	}

	private void ApplyMove(float x)
	{
		if (plLogic != null)
		{
			plLogic.SetMoveInput(x);
		}
	}

	public void OnJump(InputAction.CallbackContext context)
	{
		if (context.started && plLogic != null)
		{
			plLogic.OnInputJump();
		}
	}

	public void OnInteract(InputAction.CallbackContext context)
	{
		if (context.started && plLogic != null)
		{
			plLogic.OnInputInteract();
		}
	}

	public void OnDrop(InputAction.CallbackContext context)
	{
		if (!context.started || plLogic == null)
		{
			return;
		}

		// 중력이 뒤집힌 동안에는 드롭 키 대신 DropInverted(기본 W)를 쓴다.
		if (plLogic.GravityDirection < 0f)
		{
			return;
		}

		plLogic.OnInputDropThrough();
	}

	/// <summary>당기기는 Update가 매 프레임 버튼 상태를 읽는다(누르고 있는 동안).</summary>
	public void OnPull(InputAction.CallbackContext context)
	{
	}

	/// <summary>중력이 뒤집힌 동안에는 화면상 '아래'가 위쪽이라 이 키(기본 W)로 플랫폼을 통과해 내려간다.</summary>
	public void OnDropInverted(InputAction.CallbackContext context)
	{
		if (context.started && plLogic != null && plLogic.GravityDirection < 0f)
		{
			plLogic.OnInputDropThrough();
		}
	}

	/// <summary>색 번짐은 토글이다. 누를 때마다 켜거나 끈다(게이지가 다하면 저절로 꺼진다).</summary>
	public void OnColorBloom(InputAction.CallbackContext context)
	{
		if (context.started && plBloom != null)
		{
			plBloom.OnInputBloomToggle();
		}
	}

	public void OnRestart(InputAction.CallbackContext context)
	{
		// 대화 중, 열쇠 연출(문을 보여 주는 중), 엔딩 장막이 덮인 동안에는 재시작하지 않는다.
		if (context.started && GameManager.Instance != null && !DialogueBox.IsOpen && !KeyDoorVision.IsPlaying && !ScreenCurtain.IsCovering)
		{
			GameManager.Instance.RestartCurrentStage();
		}
	}

	public void OnPause(InputAction.CallbackContext context)
	{
		if (context.started && GameManager.Instance != null)
		{
			GameManager.Instance.TogglePause();
		}
	}
}
