using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

		bool isPlayableMap = TryGetStageLabel(sceneName, out string stageLabel);
		SetHudVisible(isPlayableMap);
		if (!isPlayableMap)
		{
			return;
		}

		if (stageText != null)
		{
			stageText.text = $"현재 스테이지 : {stageLabel}";
		}

		SetRemainingKeyText(0);
		_bindDoorRoutine = StartCoroutine(BindClearDoorAfterSceneStart());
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
