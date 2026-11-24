using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum eGravityDirection
{
	Normal,
	Inverse,
}

[Serializable]
public class SceneGravityInitialState
{
	[Tooltip("초기 중력 상태를 적용할 씬 이름입니다. 확장자 없이 정확히 입력합니다. 예: map1-5Middle")]
	public string sceneName;

	[Tooltip("해당 씬이 시작할 때 적용할 중력 방향입니다.")]
	public eGravityDirection direction = eGravityDirection.Normal;

	[Tooltip("해당 씬이 시작할 때 Floating(저중력/부유) 상태를 켤지 정합니다.")]
	public bool floatingEnabled;
}

public class GravityManager : MonoBehaviour
{
	public static GravityManager Instance { get; private set; }

	[Header("씬 시작 중력 상태")]
	[Tooltip("아래 목록에 등록되지 않은 씬에서 사용할 기본 중력 방향입니다.")]
	[SerializeField] private eGravityDirection defaultDirection = eGravityDirection.Normal;
	[Tooltip("아래 목록에 등록되지 않은 씬에서 Floating(저중력/부유) 상태를 켤지 정합니다.")]
	[SerializeField] private bool defaultFloatingEnabled;
	[Tooltip("Middle 씬처럼 시작부터 퍼즐 상태가 달라야 하는 씬만 추가합니다. 씬 이름이 일치하면 기본값보다 이 설정이 우선합니다.")]
	[SerializeField] private SceneGravityInitialState[] sceneInitialStates = Array.Empty<SceneGravityInitialState>();

	public eGravityDirection CurrentDirection { get; private set; } = eGravityDirection.Normal;
	public bool IsFloatingEnabled { get; private set; } = false;
	public float normalGravityScale { get; set; } = 3.0f;

	public event Action<eGravityDirection> OnGravityDirectionChanged;
	public event Action<bool> OnFloatingStateChanged;

	private int _directionLockCount = 0;
	public bool IsDirectionLocked => _directionLockCount > 0;

	private int _floatingLockCount = 0;
	public bool IsFloatingLocked => _floatingLockCount > 0;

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

		// 💡 [수정됨] OnEnable이 아니라, 진짜 싱글톤 본체만 여기서 딱 한 번 구독하게 만듭니다. (중복 구독 버그 방지)
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
		}
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		ResetGravityState(scene.name);
	}

	private void ResetGravityState(string sceneName)
	{
		// 이벤트 구독자는 지우지 않는다. 구독자가 자기 OnDestroy/OnDisable에서 직접 해제한다
		// (SwitchLogic, SinglePlatformLogic, PlayerAbilities). 해제를 빠뜨린 구독자는 에디터에서 경고로 알려 준다.
		WarnAboutLeakedSubscribers();

		ResolveInitialState(sceneName, out eGravityDirection initialDirection, out bool initialFloating);
		CurrentDirection = initialDirection;
		IsFloatingEnabled = initialFloating;

		_directionLockCount = 0;
		_floatingLockCount = 0;

		ApplyToAllGravityObjects();

		// 새 스위치들은 Start()에서 이 상태를 읽기 때문에 별도의 이벤트 호출은 필요 없습니다.
		Debug.Log($"🔄 [{sceneName}] 중력 초기화 완료: 방향={CurrentDirection}, Floating={IsFloatingEnabled}");
	}

	/// <summary>
	/// 이미 파괴된 오브젝트가 이벤트에 남아 있으면 경고한다(해제를 빠뜨린 구독자). 에디터에서만 돈다.
	/// 씬 로드 때 모든 구독자를 지우던 안전장치를 없앤 대신, 새는 구독을 눈에 띄게 한다.
	/// </summary>
	[System.Diagnostics.Conditional("UNITY_EDITOR")]
	private void WarnAboutLeakedSubscribers()
	{
		WarnAboutLeakedSubscribers(OnGravityDirectionChanged, nameof(OnGravityDirectionChanged));
		WarnAboutLeakedSubscribers(OnFloatingStateChanged, nameof(OnFloatingStateChanged));
	}

	private static void WarnAboutLeakedSubscribers(Delegate handlers, string eventName)
	{
		if (handlers == null)
		{
			return;
		}

		foreach (Delegate handler in handlers.GetInvocationList())
		{
			if (handler.Target is UnityEngine.Object target && target == null)
			{
				Debug.LogWarning($"[GravityManager] {eventName}: 이미 파괴된 오브젝트의 구독이 남아 있다 ({handler.Method.DeclaringType?.Name}.{handler.Method.Name}). OnDestroy/OnDisable에서 해제해야 한다.");
			}
		}
	}

	private void ResolveInitialState(string sceneName, out eGravityDirection direction, out bool floatingEnabled)
	{
		direction = defaultDirection;
		floatingEnabled = defaultFloatingEnabled;

		if (sceneInitialStates == null)
		{
			return;
		}

		foreach (SceneGravityInitialState state in sceneInitialStates)
		{
			if (state == null || string.IsNullOrWhiteSpace(state.sceneName))
			{
				continue;
			}

			if (!string.Equals(state.sceneName.Trim(), sceneName, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			direction = state.direction;
			floatingEnabled = state.floatingEnabled;
			return;
		}
	}

	// ==========================================
	// 🔫 1. 레이저 전용 함수
	// ==========================================
	public void SetDirectionAndLock(eGravityDirection newDir, bool isLocking)
	{
		if (isLocking)
		{
			_directionLockCount++;
			CurrentDirection = newDir;
			ApplyToAllGravityObjects();
			OnGravityDirectionChanged?.Invoke(CurrentDirection);
		}
		else
		{
			_directionLockCount--;
			if (_directionLockCount <= 0)
			{
				_directionLockCount = 0;
				CurrentDirection = eGravityDirection.Normal;
				ApplyToAllGravityObjects();
				OnGravityDirectionChanged?.Invoke(CurrentDirection);
			}
		}
	}

	public void SetFloatingAndLock(bool isFloating, bool isLocking)
	{
		if (isLocking)
		{
			_floatingLockCount++;
			IsFloatingEnabled = isFloating;
			ApplyToAllGravityObjects();
			OnFloatingStateChanged?.Invoke(IsFloatingEnabled);
		}
		else
		{
			_floatingLockCount--;
			if (_floatingLockCount <= 0)
			{
				_floatingLockCount = 0;
				IsFloatingEnabled = false;
				ApplyToAllGravityObjects();
				OnFloatingStateChanged?.Invoke(IsFloatingEnabled);
			}
		}
	}

	// ==========================================
	// 🔘 2. 수동 스위치 전용 함수 
	// ==========================================
	public bool TryChangeDirectionManual(eGravityDirection newDir)
	{
		if (IsDirectionLocked) return false;

		CurrentDirection = newDir;
		ApplyToAllGravityObjects();
		OnGravityDirectionChanged?.Invoke(CurrentDirection);
		return true;
	}

	public bool TryChangeFloatingManual(bool isFloating)
	{
		if (IsFloatingLocked) return false;

		IsFloatingEnabled = isFloating;
		ApplyToAllGravityObjects();
		OnFloatingStateChanged?.Invoke(IsFloatingEnabled);
		return true;
	}

	// ==========================================
	// 일괄 적용
	// ==========================================
	private void ApplyToAllGravityObjects()
	{
		var objects = FindObjectsByType<GravityObjectLogic>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (var obj in objects)
		{
			// 🚨 [수정됨] 큐브의 바뀐 함수 이름(ApplyGravityState)으로 호출합니다.
			obj.ApplyGravityState(CurrentDirection, IsFloatingEnabled);
		}

		var players = FindObjectsByType<PlayerLogic>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (var player in players)
		{
			// 플레이어는 중력 방향만 필요하다. 부유 상태는 PlayerLogic이 점프력을 계산할 때 직접 읽는다.
			player.ApplyGravityDirection(CurrentDirection);
		}
	}
}
