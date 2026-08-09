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

		StartFade(1f, 0f);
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

	private void StartFade(float startAlpha, float endAlpha)
	{
		if (fadeRoutine != null)
		{
			StopCoroutine(fadeRoutine);
		}

		fadeRoutine = StartCoroutine(Fade(startAlpha, endAlpha));
	}

	private IEnumerator Fade(float startAlpha, float endAlpha)
	{
		if (fadeCanvasGroup == null)
		{
			yield break;
		}

		float elapsedTime = 0f;
		fadeCanvasGroup.alpha = startAlpha;
		fadeCanvasGroup.blocksRaycasts = true;

		while (elapsedTime < fadeDuration)
		{
			elapsedTime += Time.unscaledDeltaTime;
			fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsedTime / fadeDuration);
			yield return null;
		}

		fadeCanvasGroup.alpha = endAlpha;
		fadeCanvasGroup.blocksRaycasts = endAlpha != 0f;
		fadeRoutine = null;
	}
}
