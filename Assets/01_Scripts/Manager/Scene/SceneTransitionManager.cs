using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
	public static SceneTransitionManager Instance { get; private set; }

	[Header("UI Settings")]
	[SerializeField] private GameObject fadeOverlayPrefab;
	[SerializeField] private float fadeDuration = 0.5f;

	private CanvasGroup fadeCanvasGroup;
	private Coroutine transitionRoutine;
	private Coroutine fadeRoutine;
	private bool skipNextSceneFadeIn;
	private bool isSceneTransitioning;
	private string pendingTargetSceneName;
	private float nextFadeInDuration = -1f;

	public bool IsSceneTransitioning => isSceneTransitioning;

	private void Awake()
	{
		if (Instance != null)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		if (transform.parent == null)
		{
			DontDestroyOnLoad(gameObject);
		}
		CreateFadeOverlay();
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (isSceneTransitioning && scene.name != "LoadingScene" && scene.name == pendingTargetSceneName)
		{
			isSceneTransitioning = false;
			pendingTargetSceneName = string.Empty;
		}

		if (skipNextSceneFadeIn)
		{
			skipNextSceneFadeIn = false;
			ClearFadeOverlay();
			return;
		}

		float fadeInDuration = nextFadeInDuration;
		nextFadeInDuration = -1f;
		StartFade(1f, 0f, fadeInDuration);
	}

	/// <summary>
	/// 탐험형 방 이동. 로딩 씬을 거치지 않고 짧게 페이드한 뒤 바로 씬을 불러온다.
	/// 도착 씬의 PlayerSpawner가 entranceId와 일치하는 RoomEntrance에서 플레이어를 만든다.
	/// </summary>
	public void LoadRoom(string targetSceneName, string entranceId, float roomFadeDuration = 0.25f)
	{
		if (string.IsNullOrEmpty(targetSceneName))
		{
			Debug.LogWarning("[SceneTransitionManager] LoadRoom: target scene name is empty.");
			return;
		}

		if (isSceneTransitioning)
		{
			return;
		}

		if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
		{
			Debug.LogError($"[SceneTransitionManager] LoadRoom: scene '{targetSceneName}' is not in the build settings.");
			return;
		}

		isSceneTransitioning = true;
		pendingTargetSceneName = targetSceneName;
		Time.timeScale = 1f;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		GameSession.IsExploration = true;
		GameSession.PendingEntranceId = entranceId;

		if (transitionRoutine != null)
		{
			StopCoroutine(transitionRoutine);
		}

		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
			fadeRoutine = null;
		}

		transitionRoutine = StartCoroutine(LoadRoomRoutine(targetSceneName, roomFadeDuration));
	}

	private IEnumerator LoadRoomRoutine(string targetSceneName, float roomFadeDuration)
	{
		yield return Fade(fadeCanvasGroup != null ? fadeCanvasGroup.alpha : 0f, 1f, roomFadeDuration);
		transitionRoutine = null;
		nextFadeInDuration = roomFadeDuration;
		SceneManager.LoadScene(targetSceneName);
	}

	public void LoadScene(string targetSceneName)
	{
		if (string.IsNullOrEmpty(targetSceneName))
		{
			Debug.LogWarning("[SceneTransitionManager] Target scene name is empty.");
			return;
		}

		if (isSceneTransitioning)
		{
			return;
		}

		isSceneTransitioning = true;
		pendingTargetSceneName = targetSceneName;

		Time.timeScale = 1f;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		if (transitionRoutine != null)
		{
			StopCoroutine(transitionRoutine);
		}

		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
			fadeRoutine = null;
		}

		transitionRoutine = StartCoroutine(LoadSceneRoutine(targetSceneName));
	}

	public void RestartCurrentScene()
	{
		isSceneTransitioning = false;
		pendingTargetSceneName = string.Empty;
		Time.timeScale = 1f;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		if (transitionRoutine != null)
		{
			StopCoroutine(transitionRoutine);
			transitionRoutine = null;
		}

		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
			fadeRoutine = null;
		}

		if (fadeCanvasGroup != null)
		{
			fadeCanvasGroup.alpha = 0f;
			fadeCanvasGroup.blocksRaycasts = false;
		}

		SceneManager.LoadScene(SceneManager.GetActiveScene().path);
	}

	public void LoadMainMenu()
	{
		LoadScene("MainMenu");
	}

	public void FadeOutToLoadingScene(string targetSceneName)
	{
		LoadScene(targetSceneName);
	}

	public void SkipNextSceneFadeIn()
	{
		skipNextSceneFadeIn = true;
	}

	public IEnumerator FadeToBlack()
	{
		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
			fadeRoutine = null;
		}

		yield return Fade(fadeCanvasGroup != null ? fadeCanvasGroup.alpha : 0f, 1f);
	}

	public IEnumerator FadeFromBlack()
	{
		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
			fadeRoutine = null;
		}

		yield return Fade(fadeCanvasGroup != null ? fadeCanvasGroup.alpha : 1f, 0f);
	}

	private IEnumerator LoadSceneRoutine(string targetSceneName)
	{
		yield return FadeToBlack();
		transitionRoutine = null;
		SimpleLoadingManager.LoadScene(targetSceneName);
	}

	private void CreateFadeOverlay()
	{
		if (fadeOverlayPrefab == null)
		{
			Debug.LogWarning("[SceneTransitionManager] Fade overlay prefab is missing.");
			return;
		}

		GameObject fadeObj = Instantiate(fadeOverlayPrefab);
		DontDestroyOnLoad(fadeObj);
		fadeCanvasGroup = fadeObj.GetComponentInChildren<CanvasGroup>();

		if (fadeCanvasGroup == null)
		{
			Debug.LogWarning("[SceneTransitionManager] Fade overlay does not have a CanvasGroup.");
			return;
		}

		fadeCanvasGroup.alpha = 0f;
		fadeCanvasGroup.blocksRaycasts = false;
	}

	private void ClearFadeOverlay()
	{
		if (fadeCanvasGroup != null)
		{
			fadeCanvasGroup.alpha = 0f;
			fadeCanvasGroup.blocksRaycasts = false;
		}
	}

	private void StartFade(float startAlpha, float endAlpha, float duration = -1f)
	{
		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
		}

		fadeRoutine = StartCoroutine(Fade(startAlpha, endAlpha, duration));
	}

	// duration이 0 이하면 인스펙터의 fadeDuration을 쓴다.
	private IEnumerator Fade(float startAlpha, float endAlpha, float duration = -1f)
	{
		if (fadeCanvasGroup == null)
		{
			yield break;
		}

		float length = duration > 0f ? duration : fadeDuration;
		float elapsedTime = 0f;
		fadeCanvasGroup.alpha = startAlpha;
		fadeCanvasGroup.blocksRaycasts = true;

		while (elapsedTime < length)
		{
			elapsedTime += Time.unscaledDeltaTime;
			fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsedTime / length);
			yield return null;
		}

		fadeCanvasGroup.alpha = endAlpha;
		fadeCanvasGroup.blocksRaycasts = endAlpha != 0f;
		fadeRoutine = null;
	}
}
