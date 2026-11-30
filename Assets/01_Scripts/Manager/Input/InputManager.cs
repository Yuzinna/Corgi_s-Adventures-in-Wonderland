// Assets/GameMain/Scripts/Input/InputManager.cs
using UnityEngine;
using UnityEngine.InputSystem;



/// 이 프로젝트 전용 입력 매니저.
/// - 새 Input System의 InputActionAsset을 사용.
/// - Move / Jump / Interact 같은 "이 게임만의 개념"을 여기서 정의.

public class InputManager : MonoBehaviour
{
	public static InputManager Instance { get; private set; }

	//inputActionAsset
	public Platformer Actions { get; set ; }

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		if (transform.parent == null)
		{
			DontDestroyOnLoad(gameObject);
		}

		Actions = new Platformer();

		// 키 설정에서 바꾼 키를 설정 파일에서 불러온다(InputBindings, 메인 메뉴의 설정 창).
		InputBindings.Load(Actions.asset);

		InitInputCallbacks();
	}
	private void InitInputCallbacks()
	{
		
		Actions.Enable(); // 모든 ActionMap을 고,
		Actions.UI.Disable(); // UI ActionMap은 명시적으로 끕니다.
	}

	private void OnEnable()
	{
		// InputManager 컴포넌트가 활성화될 때 Action 객체 전체를 활성화
		Actions?.Enable();
	}

	private void OnDisable()
	{
		// InputManager 컴포넌트가 비활성화될 때 Action 객체 전체를 비활성화 (메모리 정리 목적)
		Actions?.Disable();
	}

}
