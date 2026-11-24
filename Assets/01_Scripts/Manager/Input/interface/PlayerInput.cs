using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : BaseInput, Platformer.IPlayerActions
{
	private PlayerLogic plLogic;
	private PlayerAbilities plAbilities;
	private PlayerColorBloom plBloom;
	private bool _isCallbackRegistered = false;

	private void Awake()
	{
		plLogic = GetComponent<PlayerLogic>();
		// 능력 컴포넌트는 프리팹을 고치지 않도록 여기서 붙인다. 능력이 없으면 아무 일도 하지 않는다.
		plAbilities = GetComponent<PlayerAbilities>();
		if (plAbilities == null)
		{
			plAbilities = gameObject.AddComponent<PlayerAbilities>();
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
		if (plLogic == null)
		{
			return;
		}

		// TODO: Shift(당기기)와 W(중력 반전 시 드롭)는 아직 키보드를 직접 읽는다.
		// InputAction(Platformer.inputactions)에 액션을 추가하고 Platformer.cs를 재생성한 뒤 교체한다.
		Keyboard keyboard = Keyboard.current;
		bool isShiftHeld = keyboard != null &&
			(keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
		plLogic.SetPullHeld(isShiftHeld);

		if (keyboard == null)
		{
			return;
		}

		// 중력이 뒤집힌 동안에는 화면상 '아래'가 W라서 W로 플랫폼을 통과해 내려간다.
		if (plLogic.GravityDirection < 0f && keyboard.wKey.wasPressedThisFrame)
		{
			plLogic.OnInputDropThrough();
		}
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
		SetMove(new Vector2(x, 0f));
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

		// 중력이 뒤집힌 동안에는 드롭 키 대신 W(Update에서 처리)를 쓴다.
		if (plLogic.GravityDirection < 0f)
		{
			return;
		}

		plLogic.OnInputDropThrough();
	}

	public void OnAbility(InputAction.CallbackContext context)
	{
		if (context.started && plAbilities != null)
		{
			plAbilities.OnInputAbility();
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
		if (context.started && GameManager.Instance != null && !DialogueBox.IsOpen)
		{
			GameManager.Instance.RestartCurrentStage();
		}
	}

	public void OnPause(InputAction.CallbackContext context)
	{
		if (context.started && GameManager.Instance != null && !DialogueBox.IsOpen)
		{
			GameManager.Instance.TogglePause();
		}
	}
}
