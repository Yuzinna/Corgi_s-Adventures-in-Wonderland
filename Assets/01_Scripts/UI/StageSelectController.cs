using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using UnityEngine.EventSystems;

public class StageSelectController : MonoBehaviour
{
	[Header("슬라이드 UI 요소")]
	[SerializeField] private RectTransform chapterContainer; // 3개 챕터 통째로 묶은 부모
	[SerializeField] private Button leftArrowButton;
	[SerializeField] private Button rightArrowButton;
	[SerializeField] private Button backButton;            // 모드 선택 패널로 돌아가는 버튼
	[SerializeField] private Button backToMainMenuButton;  // 메인 메뉴 패널로 바로 돌아가는 버튼
	[SerializeField] private MainMenuController mainMenuController; // 패널을 다시 켜주기 위한 참조


	[Header("타이틀 설정")]
	[SerializeField] private TextMeshProUGUI titleText;
	[SerializeField] private Image chapterTextImage;
	[SerializeField] private bool autoFindChapterTextImage = true;
	[SerializeField] private Sprite[] chapterTextSprites = new Sprite[3];

	[Header("슬라이드 옵션")]
	[SerializeField] private float slideDuration = 0.3f;
	private readonly float chapterWidth = 1920f;

	private int currentChapter = 0; // 0: 평원, 1: 동굴, 2: 화산
	private Coroutine slideCoroutine;

	private void OnEnable()
	{
		if (!GameProgressSave.TryConsumeStageSelectReturnChapterIndex(out currentChapter))
		{
			currentChapter = 0;
		}

		currentChapter = Mathf.Clamp(currentChapter, 0, 2);
		if (chapterContainer != null) chapterContainer.anchoredPosition = new Vector2(-currentChapter * chapterWidth, chapterContainer.anchoredPosition.y);
		UpdateArrowButtons();
		UpdateTitleColor();
		UpdateChapterTextImage();
	}

	private void Start()
	{
		FindChapterTextImageIfNeeded();
		FindBackButtonsIfNeeded();
		SetupButton(leftArrowButton, ClickLeftArrow);
		SetupButton(rightArrowButton, ClickRightArrow);
		SetupButton(backButton, ClickBackToModeSelect);
		SetupButton(backToMainMenuButton, ClickBackToMainMenu);
		SetupStageButtonDescriptions();
		UpdateChapterTextImage();
	}

	private void SetupButton(Button button, UnityEngine.Events.UnityAction action)
	{
		if (button == null) return;

		button.onClick.RemoveAllListeners();
		button.onClick.AddListener(action);
	}

	private void ClickRightArrow()
	{
		if (currentChapter >= 2) return;
		currentChapter++;
		StartSlide();
		UpdateTitleColor();
		UpdateChapterTextImage();
	}

	private void ClickLeftArrow()
	{
		if (currentChapter <= 0) return;
		currentChapter--;
		StartSlide();
		UpdateTitleColor();
		UpdateChapterTextImage();
	}

	private void ClickBackToModeSelect()
	{
		if (mainMenuController != null)
		{
			mainMenuController.OpenGameModeSelectPanel();
		}
	}

	private void ClickBackToMainMenu()
	{
		if (mainMenuController != null)
		{
			mainMenuController.OpenMainMenuPanel();
		}
	}

	private void StartSlide()
	{
		if (slideCoroutine != null) StopCoroutine(slideCoroutine);
		float targetX = -currentChapter * chapterWidth;
		slideCoroutine = StartCoroutine(SlideToPosition(targetX));
		UpdateArrowButtons();
	}
	//두 번째 배경(동굴)일 때만 텍스트 색상을 바꾸는 핵심 함수
	private void UpdateTitleColor()
	{
		if (titleText == null) return;

		// currentChapter == 1 이 바로 '동굴 배경'일 때입니다.
		if (currentChapter == 1)
		{
			titleText.color = Color.white; // 동굴에서는 하얀색으로 세팅
		}
		else
		{
			titleText.color = Color.black; // 평원(0)과 화산(2)에서는 원래대로 검은색
		}
	}

	private void FindChapterTextImageIfNeeded()
	{
		if (!autoFindChapterTextImage || chapterTextImage != null) return;

		Image[] images = GetComponentsInChildren<Image>(true);
		foreach (Image image in images)
		{
			string objectName = image.gameObject.name;
			if (objectName == "ChaptherText" || objectName == "ChapterText")
			{
				chapterTextImage = image;
				return;
			}
		}
	}

	private void FindBackButtonsIfNeeded()
	{
		Transform stageSelectPanel = FindTransformByName("StageSelectPanel");

		if (backToMainMenuButton == null)
		{
			backToMainMenuButton = FindButtonUnderNamedObject(stageSelectPanel, "BacktoMenu");
		}

		if (backButton == null)
		{
			backButton = FindButtonUnderNamedObject(stageSelectPanel, "BackButton");
		}
	}

	private Transform FindTransformByName(string objectName)
	{
		Transform[] transforms = GetComponentsInChildren<Transform>(true);
		foreach (Transform target in transforms)
		{
			if (target.name == objectName)
			{
				return target;
			}
		}

		return null;
	}

	private Button FindButtonUnderNamedObject(Transform root, string objectName)
	{
		if (root == null) return null;

		Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
		foreach (Transform target in transforms)
		{
			if (target.name != objectName) continue;

			Button button = target.GetComponent<Button>();
			if (button != null)
			{
				return button;
			}

			return target.GetComponentInChildren<Button>(true);
		}

		return null;
	}

	private void UpdateChapterTextImage()
	{
		FindChapterTextImageIfNeeded();

		if (chapterTextImage == null || chapterTextSprites == null) return;
		if (currentChapter < 0 || currentChapter >= chapterTextSprites.Length) return;

		Sprite targetSprite = chapterTextSprites[currentChapter];
		if (targetSprite != null)
		{
			chapterTextImage.sprite = targetSprite;
		}
	}

	private IEnumerator SlideToPosition(float targetX)
	{
		Vector2 startPos = chapterContainer.anchoredPosition;
		Vector2 targetPos = new Vector2(targetX, startPos.y);
		float elapsedTime = 0f;

		while (elapsedTime < slideDuration)
		{
			elapsedTime += Time.deltaTime;
			chapterContainer.anchoredPosition = Vector2.Lerp(startPos, targetPos, elapsedTime / slideDuration);
			yield return null;
		}
		chapterContainer.anchoredPosition = targetPos;
	}

	private void UpdateArrowButtons()
	{
		if (leftArrowButton != null) leftArrowButton.interactable = (currentChapter > 0);
		if (rightArrowButton != null) rightArrowButton.interactable = (currentChapter < 2);
	}

	// 개별 스테이지 버튼들이 클릭되었을 때 호출할 범용 함수
	public void ClickStageButton(string stageIdentifier)
	{
		GameTime.ResetToNormal();
		string sceneName = "map" + stageIdentifier;
		GameProgressSave.BeginStageSelectSession(sceneName);
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(sceneName);
		}
	}

	private void SetupStageButtonDescriptions()
	{
		Button[] buttons = GetComponentsInChildren<Button>(true);
		foreach (Button button in buttons)
		{
			Transform description = FindDescriptionImage(button.transform);
			if (description == null)
			{
				continue;
			}

			description.gameObject.SetActive(true);
			CanvasGroup canvasGroup = description.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = description.gameObject.AddComponent<CanvasGroup>();
			}

			StageSelectButtonDescriptionHover hover = button.GetComponent<StageSelectButtonDescriptionHover>();
			if (hover == null)
			{
				hover = button.gameObject.AddComponent<StageSelectButtonDescriptionHover>();
			}

			hover.SetDescription(canvasGroup);
		}
	}

	private Transform FindDescriptionImage(Transform parent)
	{
		if (parent == null) return null;

		Transform[] children = parent.GetComponentsInChildren<Transform>(true);
		foreach (Transform child in children)
		{
			if (child == parent)
			{
				continue;
			}

			if (!string.Equals(child.name, "image", System.StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			if (child.GetComponentInChildren<TMP_Text>(true) != null)
			{
				return child;
			}
		}

		return null;
	}
}

public class StageSelectButtonDescriptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
	[SerializeField] private CanvasGroup descriptionCanvasGroup;
	[SerializeField, Min(0f)] private float fadeDuration = 0.12f;

	private Coroutine _fadeRoutine;

	public void SetDescription(CanvasGroup target)
	{
		descriptionCanvasGroup = target;
		SetVisibleImmediate(false);
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		FadeTo(1f);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		FadeTo(0f);
	}

	private void OnDisable()
	{
		SetVisibleImmediate(false);
	}

	private void FadeTo(float targetAlpha)
	{
		if (descriptionCanvasGroup == null)
		{
			return;
		}

		if (_fadeRoutine != null)
		{
			StopCoroutine(_fadeRoutine);
		}

		descriptionCanvasGroup.gameObject.SetActive(true);
		descriptionCanvasGroup.interactable = false;
		descriptionCanvasGroup.blocksRaycasts = false;

		_fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha));
	}

	private IEnumerator FadeRoutine(float targetAlpha)
	{
		float startAlpha = descriptionCanvasGroup.alpha;
		float safeDuration = Mathf.Max(0.001f, fadeDuration);
		float elapsed = 0f;

		while (elapsed < safeDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / safeDuration);
			descriptionCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
			yield return null;
		}

		descriptionCanvasGroup.alpha = targetAlpha;
		_fadeRoutine = null;
	}

	private void SetVisibleImmediate(bool visible)
	{
		if (_fadeRoutine != null)
		{
			StopCoroutine(_fadeRoutine);
			_fadeRoutine = null;
		}

		if (descriptionCanvasGroup == null)
		{
			return;
		}

		descriptionCanvasGroup.gameObject.SetActive(true);
		descriptionCanvasGroup.alpha = visible ? 1f : 0f;
		descriptionCanvasGroup.interactable = false;
		descriptionCanvasGroup.blocksRaycasts = false;
	}
}
