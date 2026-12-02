using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 화면 위 HUD(HUDCanvas, Init 프리팹 안). 옛 맵(map숫자-숫자)은 왼쪽 위에 "현재 스테이지"와 남은 열쇠 수를 보여 준다.
/// 탐험형 방(RoomInfo가 있는 씬)은 왼쪽 위에 아무것도 띄우지 않고(방 이름도 없다, progress.md 3-94장), 퍼즐 방의 남은 열쇠 수만 보인다.
/// 글자 오브젝트는 지우지 않고 숨긴다(HudOverlay와 DialogueBox가 이 HUD의 글꼴을 빌려 쓴다).
/// </summary>
[DisallowMultipleComponent]
public class GameplayHUD : MonoBehaviour
{
	[SerializeField] private TMP_Text stageText;
	[SerializeField] private TMP_Text keyText;

	private Canvas _canvas;
	private GraphicRaycaster _raycaster;
	private ClearDoor _clearDoor;
	private Coroutine _bindDoorRoutine;

	private void Awake()
	{
		_canvas = GetComponent<Canvas>();
		_raycaster = GetComponent<GraphicRaycaster>();

		if (stageText == null)
		{
			stageText = FindText("StageText");
		}

		if (keyText == null)
		{
			keyText = FindText("KeyText");
		}
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
		ApplyScene(SceneManager.GetActiveScene().name);
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		UnbindClearDoor();
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		ApplyScene(scene.name);
	}

	private void ApplyScene(string sceneName)
	{
		UnbindClearDoor();

		// 탐험형 방(RoomInfo가 있는 씬)이 우선이고, 없으면 기존 map숫자-숫자 규칙을 쓴다.
		RoomInfo room = RoomInfo.Current;
		bool isExplorationRoom = room != null;
		string stageLabel = "";
		bool isPlayableMap = isExplorationRoom || TryGetStageLabel(sceneName, out stageLabel);
		SetHudVisible(isPlayableMap);
		if (!isPlayableMap)
		{
			return;
		}

		if (stageText != null)
		{
			if (isExplorationRoom)
			{
				// 탐험형 방은 왼쪽 위에 방 이름을 띄우지 않는다(사용자 결정, progress.md 3-94장).
				stageText.gameObject.SetActive(false);
			}
			else
			{
				stageText.gameObject.SetActive(true);
				stageText.text = $"현재 스테이지 : {stageLabel}";
			}
		}

		// 열쇠가 없는 통로/허브 방에서 "남은 열쇠 : 0"이 뜨지 않게, 탐험형 방은 열쇠가 있을 때만 보인다.
		SetKeyTextVisible(!isExplorationRoom || HasKeyPuzzle());
		SetRemainingKeyText(0);
		_bindDoorRoutine = StartCoroutine(BindClearDoorAfterSceneStart());
	}

	private static bool HasKeyPuzzle()
	{
		return FindFirstObjectByType<ClearDoor>() != null || FindFirstObjectByType<DoorKey>() != null;
	}

	private void SetKeyTextVisible(bool visible)
	{
		if (keyText != null)
		{
			keyText.gameObject.SetActive(visible);
		}
	}

	private IEnumerator BindClearDoorAfterSceneStart()
	{
		// ClearDoor.Start에서 씬의 전체 열쇠 수를 계산한 다음 값을 읽습니다.
		yield return null;

		_clearDoor = FindFirstObjectByType<ClearDoor>();
		if (_clearDoor != null)
		{
			_clearDoor.OnRemainingKeysChanged += SetRemainingKeyText;
			SetRemainingKeyText(_clearDoor.RemainingKeys);
		}
		else
		{
			DoorKey[] keys = FindObjectsByType<DoorKey>(FindObjectsSortMode.None);
			SetRemainingKeyText(keys.Length);
		}

		_bindDoorRoutine = null;
	}

	private void UnbindClearDoor()
	{
		if (_bindDoorRoutine != null)
		{
			StopCoroutine(_bindDoorRoutine);
			_bindDoorRoutine = null;
		}

		if (_clearDoor != null)
		{
			_clearDoor.OnRemainingKeysChanged -= SetRemainingKeyText;
			_clearDoor = null;
		}
	}

	private void SetRemainingKeyText(int remainingKeys)
	{
		if (keyText != null)
		{
			keyText.text = $"남은 열쇠 : {Mathf.Max(0, remainingKeys)}";
		}
	}

	private void SetHudVisible(bool visible)
	{
		if (_canvas != null)
		{
			_canvas.enabled = visible;
		}

		if (_raycaster != null)
		{
			_raycaster.enabled = visible;
		}
	}

	private TMP_Text FindText(string objectName)
	{
		TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
		foreach (TMP_Text text in texts)
		{
			if (text != null && text.gameObject.name == objectName)
			{
				return text;
			}
		}

		return null;
	}

	private static bool TryGetStageLabel(string sceneName, out string stageLabel)
	{
		stageLabel = "";
		Match match = Regex.Match(sceneName ?? "", @"^map(\d+)-(\d+)(?:Middle)?$", RegexOptions.IgnoreCase);
		if (!match.Success)
		{
			return false;
		}

		stageLabel = $"{match.Groups[1].Value}-{match.Groups[2].Value}";
		return true;
	}
}
