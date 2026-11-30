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
		GameTime.ResetToNormal();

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

		// 문으로 나가는 방의 장치(레버, 엘리베이터, 래치 수정) 상태를 기억한다. 다시 들어오면 그대로 놓인다.
		RoomDeviceMemory.CaptureAll();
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

		GameTime.ResetToNormal();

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

	/// <summary>탐험형 게임의 메인 메뉴(World/MainMenu/Menu_Title, progress.md 3-85장). 게임을 켜면 처음 나오는 씬(빌드 0번)이다.</summary>
	public const string TitleSceneName = "Menu_Title";

	/// <summary>기존 스테이지 선택 게임의 메인 메뉴. 기존 맵(Last/의 map*)에서 메뉴로 갈 때만 쓴다.</summary>
	public const string LegacyMainMenuSceneName = "MainMenu";

	/// <summary>메인 메뉴로 간다. 탐험형 방에서는 새 메뉴(Menu_Title), 기존 맵(map*)에서는 예전 메뉴.</summary>
	public void LoadMainMenu()
	{
		LoadScene(MainMenuSceneFor(SceneManager.GetActiveScene().name));
	}

	/// <summary>지금 씬에서 돌아갈 메인 메뉴 씬 이름. 새 메뉴가 빌드 설정에 없으면 예전 메뉴.</summary>
	public static string MainMenuSceneFor(string currentSceneName)
	{
		bool legacy = GameProgressSave.IsPlayableMapScene(currentSceneName) || !Application.CanStreamedLevelBeLoaded(TitleSceneName);
		return legacy ? LegacyMainMenuSceneName : TitleSceneName;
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
