using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 열쇠를 얻었을 때 "어느 문에 열쇠가 맞춰졌는지" 보여 주는 연출. <see cref="KeyDoorKey"/>가 <see cref="Begin"/>으로 시작한다.
///
///  1) 열쇠를 얻은 방: 코기가 멈추고(물리도 멈춤) "열쇠를 얻었다 (2/5)" 알림이 뜬다.
///  2) 문이 같은 방에 있으면 카메라가 문으로 옮겨 가 열쇠 구멍에 불이 들어오는 것을 보여 주고 돌아온다(CameraFocusShot).
///  3) 문이 다른 방이면 그 방을 불러와 문 앞을 비춘다. 코기는 꺼 두어 보이지 않고 아무것도 건드리지 않는다.
///     카메라가 문으로 다가가 열쇠 구멍(과 모두 모았으면 문이 열리는 모습)을 보여 준 뒤, 원래 방을 다시 불러와
///     코기를 열쇠를 얻은 자리(또는 열쇠의 Return Point)에 둔다. 그때 중력이 뒤집혀 있었으면 다시 뒤집는다.
///     원래 방은 다시 불러온 것이라 상자, 스위치는 처음 상태다(죽었을 때의 부활 지점은 그대로라 열쇠 자리에서 부활하지 않는다).
///
/// 이 오브젝트는 씬을 넘어 살아 있다(DontDestroyOnLoad). 연출 도중에 엉뚱한 씬이 불리면(메인 메뉴 등) 그냥 끝낸다.
/// 문이 있는 방을 보여 주는 동안에는 그 방의 자동 이벤트(StoryEvent의 RoomStart, Enter, FlagOn)가 시작하지 않는다(<see cref="SuppressRoomEvents"/>).
/// 열쇠 플래그는 연출을 시작하기 전에 켠다. 새 열쇠의 구멍과 문 열림은 <see cref="IsHeld"/>로 연출 전 모습에 잡아 두었다가 KeyDoor.PlayInsert가 채운다.
/// </summary>
public sealed class KeyDoorVision : MonoBehaviour, IInteractable
{
	private const float IntroSeconds = 1.0f;
	private const float FadeSeconds = 0.45f;
	private const float SettleSeconds = 0.35f;
	private const float ToastSeconds = 3f;

	private enum Phase
	{
		Intro,
		ToDoor,
		AtDoor,
		Returning,
	}

	private static KeyDoorVision s_current;
	private static KeyDoorDefinition s_heldDoor;
	private static int s_heldNumber;
	private static bool s_heldOpens;

	private KeyDoorDefinition _door;
	private int _number;
	private bool _opens;
	private int _collected;
	private PlayerLogic _player;
	private Rigidbody2D _playerBody;
	private string _returnScene;
	private Vector3 _returnPosition;
	private bool _returnInverted;
	private Phase _phase;
	private bool _finished;

	/// <summary>열쇠 연출이 진행 중인지(재시작 키, 다른 열쇠 줍기를 막는다).</summary>
	public static bool IsPlaying => s_current != null;

	/// <summary>문이 있는 방을 보여 주는 중이라 그 방의 자동 이벤트를 시작하지 않아야 하는지.</summary>
	public static bool SuppressRoomEvents => s_current != null && (s_current._phase == Phase.ToDoor || s_current._phase == Phase.AtDoor);

	/// <summary>연출 전 모습으로 잡아 둔 열쇠인지. 문은 이 구멍을 아직 빈 것으로 그린다.</summary>
	public static bool IsHeld(KeyDoorDefinition door, int number)
	{
		return door != null && s_heldDoor == door && s_heldNumber == number;
	}

	/// <summary>이 열쇠로 문이 열리는데 아직 연출 전이라 닫힌 모습으로 잡아 둔 것인지.</summary>
	public static bool IsOpenHeld(KeyDoorDefinition door)
	{
		return door != null && s_heldDoor == door && s_heldOpens;
	}

	/// <summary>잡아 둔 모습을 푼다(KeyDoor.PlayInsert가 끝날 때, 연출을 못 하게 됐을 때).</summary>
	public static void ReleaseHold(KeyDoorDefinition door)
	{
		if (door == null || s_heldDoor != door)
		{
			return;
		}

		s_heldDoor = null;
		s_heldNumber = 0;
		s_heldOpens = false;
		KeyDoor shown = KeyDoor.Find(door);
		if (shown != null)
		{
			shown.Refresh();
		}
	}

	/// <summary>
	/// 열쇠를 얻는다(플래그를 켠다). showDoor면 문을 보여 주는 연출을 시작한다. 이미 얻은 열쇠거나 다른 연출이 돌고 있으면 false.
	/// returnPosition은 다른 방에 다녀온 뒤 코기가 설 자리다.
	/// </summary>
	public static bool Begin(KeyDoorDefinition door, int number, PlayerLogic player, Vector3 returnPosition, bool showDoor)
	{
		if (door == null || !door.HasValidId || s_current != null || door.IsKeyCollected(number))
		{
			return false;
		}

		bool wasOpen = door.IsOpen;
		if (showDoor && player != null)
		{
			// 플래그를 켜기 전에 잡아 둔다. 같은 방의 문이 플래그 변화에 바로 반응해 새 구멍을 채우지 않게.
			s_heldDoor = door;
			s_heldNumber = number;
			s_heldOpens = !wasOpen;
		}

		KeyDoorProgress.Collect(door.Id, number, door.KeyCount, out int collected, out bool opened);
		bool opens = opened || (!wasOpen && door.IsOpen);
		s_heldOpens = s_heldDoor == door && opens;

		string toast = collected >= door.KeyCount
			? $"{door.KeyName}을(를) 모두 모았다! ({collected}/{door.KeyCount})"
			: $"{door.KeyName}을(를) 얻었다. ({collected}/{door.KeyCount})";
		HudOverlay.Toast(toast, ToastSeconds);

		if (s_heldDoor != door)
		{
			return true;
		}

		GameObject go = new GameObject("KeyDoorVision");
		DontDestroyOnLoad(go);
		KeyDoorVision vision = go.AddComponent<KeyDoorVision>();
		s_current = vision;
		vision._door = door;
		vision._number = number;
		vision._opens = opens;
		vision._collected = collected;
		vision._player = player;
		vision._returnPosition = returnPosition;
		vision._returnScene = SceneManager.GetActiveScene().name;
		vision._returnInverted = GravityManager.Instance != null && GravityManager.Instance.CurrentDirection == eGravityDirection.Inverse;
		vision._phase = Phase.Intro;
		vision.StartCoroutine(vision.Intro());
		return true;
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnDestroy()
	{
		if (!_finished)
		{
			Cleanup();
		}

		if (s_current == this)
		{
			s_current = null;
		}
	}

	/// <summary>연출 중에는 E를 이 오브젝트가 받아 아무 일도 하지 않는다.</summary>
	public void Interact(PlayerLogic player)
	{
	}

	// ------------------------------------------------------------------ 열쇠를 얻은 방

	private IEnumerator Intro()
	{
		FreezePlayer(true);
		yield return new WaitForSeconds(IntroSeconds);

		KeyDoor sameRoomDoor = KeyDoor.Find(_door);
		if (sameRoomDoor != null)
		{
			yield return ShowDoor(sameRoomDoor, _player);
			FreezePlayer(false);
			Finish();
			yield break;
		}

		string doorScene = _door.DoorScene;
		if (string.IsNullOrEmpty(doorScene) || doorScene == _returnScene || !Application.CanStreamedLevelBeLoaded(doorScene)
			|| SceneTransitionManager.Instance == null || SceneTransitionManager.Instance.IsSceneTransitioning)
		{
			if (!string.IsNullOrEmpty(doorScene) && doorScene != _returnScene)
			{
				Debug.LogWarning($"[KeyDoorVision] 문 '{_door.name}'이 있는 씬 '{doorScene}'을 불러올 수 없어 문을 보여 주지 않습니다(빌드 설정을 확인).", _door);
			}

			FreezePlayer(false);
			Finish();
			yield break;
		}

		// 다른 방의 문을 보러 간다. 돌아올 때는 같은 방을 다시 불러와 코기를 열쇠 자리로 옮긴다.
		_phase = Phase.ToDoor;
		SceneTransitionManager.Instance.LoadRoom(doorScene, null, FadeSeconds);
	}

	// ------------------------------------------------------------------ 씬 전환

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (mode != LoadSceneMode.Single)
		{
			return;
		}

		if (_phase == Phase.ToDoor && scene.name == _door.DoorScene)
		{
			_phase = Phase.AtDoor;
			StartCoroutine(AtDoor());
			return;
		}

		if (_phase == Phase.Returning && scene.name == _returnScene)
		{
			StartCoroutine(BackInRoom());
			return;
		}

		// 메인 메뉴, 재시작 등 연출과 무관한 씬이 불렸다. 열쇠는 이미 얻었으므로 연출만 접는다.
		Finish();
	}

	private IEnumerator AtDoor()
	{
		// PlayerSpawner가 방금 만든 코기를 문 앞으로 옮겨 꺼 둔다(카메라는 꺼진 코기를 계속 따라간다). 보이지도, 무엇에 닿지도 않는다.
		KeyDoor door = KeyDoor.Find(_door);
		GameObject spawned = PlayerSpawner.Instance != null ? PlayerSpawner.Instance.PlayerInstance : null;
		if (spawned != null && door != null)
		{
			spawned.transform.position = door.transform.position + Vector3.up * 1.5f;
			spawned.SetActive(false);
			SnapCamera();
		}
		else if (spawned != null)
		{
			spawned.SetActive(false);
		}

		if (door == null)
		{
			Debug.LogWarning($"[KeyDoorVision] 씬 '{_door.DoorScene}'에서 문 '{_door.name}'을 찾지 못했습니다. 바로 돌아갑니다(정의의 Door Scene을 확인).", _door);
			ReleaseHold(_door);
		}
		else
		{
			yield return new WaitForSeconds(FadeSeconds + SettleSeconds);
			yield return ShowDoor(door, null);
		}

		_phase = Phase.Returning;
		if (SceneTransitionManager.Instance == null)
		{
			Finish();
			yield break;
		}

		SceneTransitionManager.Instance.LoadRoom(_returnScene, null, FadeSeconds);
	}

	private IEnumerator BackInRoom()
	{
		// PlayerSpawner가 이 방의 마지막 입구(또는 시작 지점)에 만든 코기를 열쇠 자리로 옮긴다. 부활 지점(마지막 입구)은 바꾸지 않는다.
		GameObject spawned = PlayerSpawner.Instance != null ? PlayerSpawner.Instance.PlayerInstance : null;
		if (spawned != null)
		{
			spawned.transform.position = _returnPosition;
			Rigidbody2D body = spawned.GetComponent<Rigidbody2D>();
			if (body != null)
			{
				body.position = _returnPosition;
				body.linearVelocity = Vector2.zero;
			}

			SnapCamera();
		}

		// 씬을 불러올 때 GravityManager가 중력을 평소대로 돌린 뒤에 다시 뒤집는다.
		yield return null;
		if (_returnInverted && GravityManager.Instance != null)
		{
			GravityManager.Instance.TryChangeDirectionManual(eGravityDirection.Inverse);
		}

		Finish();
	}

	// ------------------------------------------------------------------ 문 보여 주기

	private IEnumerator ShowDoor(KeyDoor door, PlayerLogic player)
	{
		float insertSeconds = KeyDoor.InsertSeconds(_opens);
		CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
		settings.HoldSeconds = insertSeconds + 0.4f;

		bool arrived = false;
		bool started = CameraFocusShot.Begin(this, door.CameraFocusBounds, player, () => arrived = true, settings);
		if (started)
		{
			float waited = 0f;
			while (!arrived && waited < settings.MoveSeconds + 2f)
			{
				waited += Time.deltaTime;
				yield return null;
			}
		}

		HudOverlay.Toast(_opens
			? $"{_door.DisplayName}이(가) 열렸다!"
			: $"{_door.DisplayName}의 열쇠 구멍에 불이 들어왔다. ({_collected}/{_door.KeyCount})", ToastSeconds);
		yield return door.PlayInsert(_number, _opens);

		if (started)
		{
			// 카메라가 남은 시간 동안 머물렀다가 돌아온다.
			yield return new WaitForSeconds(Mathf.Max(0f, settings.HoldSeconds - insertSeconds) + settings.ReturnSeconds);
		}
	}

	// ------------------------------------------------------------------ 도우미

	private void FreezePlayer(bool freeze)
	{
		if (_player == null)
		{
			return;
		}

		if (_playerBody == null)
		{
			_playerBody = _player.GetComponent<Rigidbody2D>();
		}

		if (freeze)
		{
			_player.LockMovement(this);
			_player.AddForcedInteractable(this);
			if (_playerBody != null)
			{
				_playerBody.linearVelocity = Vector2.zero;
				_playerBody.simulated = false;
			}
		}
		else
		{
			if (_playerBody != null)
			{
				_playerBody.simulated = true;
			}

			_player.UnlockMovement(this);
			_player.RemoveForcedInteractable(this);
		}
	}

	private static void SnapCamera()
	{
		CinemachineCamera virtualCamera = FindFirstObjectByType<CinemachineCamera>();
		if (virtualCamera != null)
		{
			virtualCamera.CancelDamping(true);
		}
	}

	private void Finish()
	{
		if (_finished)
		{
			return;
		}

		Cleanup();
		_finished = true;
		if (s_current == this)
		{
			s_current = null;
		}

		Destroy(gameObject);
	}

	private void Cleanup()
	{
		ReleaseHold(_door);
		if (_player != null)
		{
			FreezePlayer(false);
		}
	}
}
