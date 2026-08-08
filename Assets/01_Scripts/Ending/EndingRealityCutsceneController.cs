using System.Collections;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public class EndingRealityCutsceneController : MonoBehaviour
{
	[Header("코기 배우")]
	[Tooltip("씬에 직접 배치한 컷신용 코기 오브젝트입니다.")]
	[SerializeField] private Transform corgiActor;
	[Tooltip("코기 배우의 SpriteRenderer입니다.")]
	[SerializeField] private SpriteRenderer corgiRenderer;
	[Tooltip("코기 배우의 Animator입니다. 없으면 스프라이트 교체와 이동만 사용합니다.")]
	[SerializeField] private Animator corgiAnimator;

	[Header("코기 스프라이트")]
	[Tooltip("처음 페이드 인 후 보여줄, 누워서 X눈이 된 코기 스프라이트입니다.")]
	[SerializeField] private Sprite lyingXEyeSprite;
	[Tooltip("일어난 뒤 잠시 보여줄, 네발로 서서 X눈이 된 코기 스프라이트입니다.")]
	[SerializeField] private Sprite standingXEyeSprite;
	[Tooltip("두리번 이후 정상 눈으로 돌아왔을 때 사용할 기본 Idle 스프라이트입니다. Animator를 쓰면 비워도 됩니다.")]
	[SerializeField] private Sprite normalIdleSprite;
	[Tooltip("스프라이트가 바뀌어도 코기의 최하단이 처음 바닥선 아래로 내려가지 않게 보정합니다.")]
	[SerializeField] private bool keepSpriteBottomOnGround = true;

	[Header("Animator 상태 이름")]
	[Tooltip("정상 Idle 애니메이션 상태 이름입니다. 비워두면 직접 재생하지 않습니다.")]
	[SerializeField] private string idleStateName = "AnimalCorgiIdle";
	[Tooltip("걷기 애니메이션 상태 이름입니다. 비워두면 직접 재생하지 않습니다.")]
	[SerializeField] private string walkStateName = "AnimalCorgiWalk";

	[Header("이동 목표")]
	[Tooltip("코기가 슬라임공을 발견하고 멈출 지점입니다.")]
	[SerializeField] private Transform corgiStopPoint;
	[Tooltip("슬라임공을 향해 빠르게 달려갈 최종 지점입니다. 비워두면 Slime Toy Ball 위치를 사용합니다.")]
	[SerializeField] private Transform slimeBallTargetPoint;
	[Tooltip("현실의 슬라임공 오브젝트입니다.")]
	[SerializeField] private Transform slimeToyBall;
	[Tooltip("켜두면 이동 목표의 Y좌표는 무시하고 X좌표만 사용합니다. 코기가 바닥선 위를 유지하며 걷게 됩니다.")]
	[SerializeField] private bool useOnlyTargetX = true;

	[Header("카메라")]
	[Tooltip("비워두면 씬에서 첫 번째 CinemachineCamera를 자동으로 찾습니다.")]
	[SerializeField] private CinemachineCamera virtualCamera;
	[Tooltip("컷신 시작 시 Cinemachine 카메라가 코기 배우를 따라가게 합니다.")]
	[SerializeField] private bool followCorgiWithCamera = true;
	[Tooltip("CinemachineCamera가 없을 때 Main Camera를 직접 따라가게 합니다.")]
	[SerializeField] private bool fallbackMoveMainCamera = true;
	[Tooltip("Main Camera 직접 추적 시 코기 위치에 더할 오프셋입니다.")]
	[SerializeField] private Vector3 fallbackCameraOffset = new Vector3(0f, 1.2f, -10f);
	[Tooltip("Main Camera 직접 추적 속도입니다.")]
	[SerializeField] private float fallbackCameraFollowSharpness = 8f;

	[Header("인트로 카메라 하강 연출")]
	[Tooltip("켜두면 엔딩2 시작 시 카메라가 코기 위쪽에서 아래로 내려온 뒤 코기 연출이 시작됩니다.")]
	[SerializeField] private bool playIntroCameraDrop = true;
	[Tooltip("카메라가 최종적으로 도착할 위치입니다. 코기 위치에 이 값을 더합니다.")]
	[SerializeField] private Vector3 introCameraEndOffset = new Vector3(0f, 1.2f, 0f);
	[Tooltip("최종 위치보다 얼마나 위에서 카메라를 시작할지 정합니다.")]
	[SerializeField] private float introCameraStartHeight = 3f;
	[Tooltip("카메라가 위에서 아래로 내려오는 시간입니다.")]
	[SerializeField] private float introCameraDropDuration = 1.8f;
	[Tooltip("카메라가 내려오기 전에 위쪽 화면을 잠깐 보여주는 시간입니다.")]
	[SerializeField] private float introCameraHoldBeforeDrop = 0.25f;

	[Header("타이밍")]
	[SerializeField] private float startDelay = 0.5f;
	[SerializeField] private float lyingTrembleDuration = 1.5f;
	[SerializeField] private float standingXEyeDuration = 0.45f;
	[SerializeField] private float lookAroundDuration = 1f;
	[SerializeField] private float normalIdleHoldDuration = 0.5f;
	[SerializeField] private float foundBallHoldDuration = 1f;
	[SerializeField] private float finalFadeOutDuration = 1.2f;
	[SerializeField] private float creditFadeInDuration = 0.8f;
	[SerializeField] private float creditHoldDuration = 3f;

	[Header("연출 강도")]
	[SerializeField] private float trembleAmplitude = 0.035f;
	[SerializeField] private float trembleFrequency = 28f;
	[SerializeField] private float lookAroundFlipInterval = 0.28f;
	[SerializeField] private float walkSpeed = 1.25f;
	[SerializeField] private float runSpeed = 3.2f;
	[SerializeField] private float runAnimationSpeedMultiplier = 1.7f;

	[Header("엔딩 UI")]
	[Tooltip("엔딩 마지막 페이드 아웃에 사용할 검은 패널 CanvasGroup입니다. 크레딧보다 뒤에 깔리는 검은 Image에 붙이면 좋습니다.")]
	[SerializeField] private CanvasGroup endingBlackCanvasGroup;
	[Tooltip("엔딩 크레딧/문구를 담은 CanvasGroup입니다. 처음 알파는 0으로 맞춥니다.")]
	[SerializeField] private CanvasGroup creditsCanvasGroup;
	[Tooltip("크레딧이 나온 뒤 아무 키나 누르면 타이틀로 돌아가게 합니다.")]
	[SerializeField] private bool returnToTitleAfterCredits = true;
	[Tooltip("크레딧 이후 돌아갈 타이틀 씬 이름입니다.")]
	[SerializeField] private string titleSceneName = "MainMenu";

	private Vector3 _corgiBasePosition;
	private float _originalAnimatorSpeed = 1f;
	private Camera _mainCamera;
	private bool _useFallbackCameraFollow;
	private float _groundBottomY;
	private Transform _introCameraTarget;

	private void Awake()
	{
		if (corgiActor == null && corgiRenderer != null)
		{
			corgiActor = corgiRenderer.transform;
		}
		if (corgiRenderer == null && corgiActor != null)
		{
			corgiRenderer = corgiActor.GetComponentInChildren<SpriteRenderer>();
		}
		if (corgiAnimator == null && corgiActor != null)
		{
			corgiAnimator = corgiActor.GetComponentInChildren<Animator>();
		}
		if (corgiAnimator != null)
		{
			_originalAnimatorSpeed = corgiAnimator.speed;
		}
		if (creditsCanvasGroup != null)
		{
			creditsCanvasGroup.alpha = 0f;
			creditsCanvasGroup.blocksRaycasts = false;
			creditsCanvasGroup.interactable = false;
		}
		if (endingBlackCanvasGroup != null)
		{
			endingBlackCanvasGroup.alpha = 0f;
			endingBlackCanvasGroup.blocksRaycasts = false;
			endingBlackCanvasGroup.interactable = false;
		}
	}

	private void Start()
	{
		SetupCameraReference();
		StartCoroutine(PlayCutsceneRoutine());
	}

	private void LateUpdate()
	{
		if (!_useFallbackCameraFollow || _mainCamera == null || corgiActor == null)
		{
			return;
		}

		Vector3 targetPosition = corgiActor.position + fallbackCameraOffset;
		_mainCamera.transform.position = Vector3.Lerp(
			_mainCamera.transform.position,
			targetPosition,
			1f - Mathf.Exp(-fallbackCameraFollowSharpness * Time.deltaTime)
		);
	}

	private IEnumerator PlayCutsceneRoutine()
	{
		if (corgiActor == null || corgiRenderer == null)
		{
			Debug.LogWarning($"{nameof(EndingRealityCutsceneController)} on {name} needs a Corgi Actor and SpriteRenderer.");
			yield break;
		}

		SetAnimatorEnabled(false);
		SetCorgiSprite(lyingXEyeSprite);
		CaptureGroundBottomY();
		_corgiBasePosition = corgiActor.position;

		yield return PlayIntroCameraDropRoutine();
		SetupCameraFollow();

		if (startDelay > 0f)
		{
			yield return new WaitForSeconds(startDelay);
		}

		yield return TrembleRoutine(lyingTrembleDuration);

		SetCorgiSprite(standingXEyeSprite);
		KeepSpriteBottomOnGround();
		_corgiBasePosition = corgiActor.position;
		yield return new WaitForSeconds(Mathf.Max(0f, standingXEyeDuration));

		yield return LookAroundRoutine(lookAroundDuration);

		SetCorgiSprite(normalIdleSprite);
		PlayAnimatorState(idleStateName, 1f);
		KeepSpriteBottomOnGround();
		_corgiBasePosition = corgiActor.position;
		yield return new WaitForSeconds(Mathf.Max(0f, normalIdleHoldDuration));

		PlayAnimatorState(walkStateName, 1f);
		yield return MoveToPointRoutine(corgiStopPoint, walkSpeed);

		PlayAnimatorState(idleStateName, 1f);
		yield return new WaitForSeconds(Mathf.Max(0f, foundBallHoldDuration));

		Transform runTarget = slimeBallTargetPoint != null ? slimeBallTargetPoint : slimeToyBall;
		PlayAnimatorState(walkStateName, runAnimationSpeedMultiplier);
		Coroutine fadeRoutine = StartCoroutine(FadeOutRoutine(finalFadeOutDuration));
		yield return MoveToPointRoutine(runTarget, runSpeed);
		yield return fadeRoutine;

		PlayAnimatorState(idleStateName, _originalAnimatorSpeed);
		yield return FadeCreditsRoutine();
	}

	private IEnumerator TrembleRoutine(float duration)
	{
		float elapsed = 0f;
		float safeDuration = Mathf.Max(0f, duration);

		while (elapsed < safeDuration)
		{
			elapsed += Time.deltaTime;
			float shake = Mathf.Sin(elapsed * trembleFrequency) * trembleAmplitude;
			corgiActor.position = _corgiBasePosition + Vector3.right * shake;
			yield return null;
		}

		corgiActor.position = _corgiBasePosition;
	}

	private IEnumerator LookAroundRoutine(float duration)
	{
		float elapsed = 0f;
		float nextFlipTime = 0f;
		bool flip = corgiRenderer.flipX;
		float safeDuration = Mathf.Max(0f, duration);
		float interval = Mathf.Max(0.01f, lookAroundFlipInterval);

		while (elapsed < safeDuration)
		{
			elapsed += Time.deltaTime;
			if (elapsed >= nextFlipTime)
			{
				flip = !flip;
				corgiRenderer.flipX = flip;
				nextFlipTime = elapsed + interval;
			}
			yield return null;
		}

		FaceTarget(corgiStopPoint != null ? corgiStopPoint.position : corgiActor.position + Vector3.right);
	}

	private IEnumerator MoveToPointRoutine(Transform target, float speed)
	{
		if (target == null)
		{
			yield break;
		}

		float safeSpeed = Mathf.Max(0.01f, speed);
		Vector3 targetPosition = GetMovementTargetPosition(target);
		FaceTarget(targetPosition);

		while (Vector2.Distance(corgiActor.position, targetPosition) > 0.02f)
		{
			corgiActor.position = Vector3.MoveTowards(corgiActor.position, targetPosition, safeSpeed * Time.deltaTime);
			yield return null;
		}

		corgiActor.position = targetPosition;
	}

	private Vector3 GetMovementTargetPosition(Transform target)
	{
		if (!useOnlyTargetX || corgiActor == null)
		{
			return target.position;
		}

		Vector3 targetPosition = corgiActor.position;
		targetPosition.x = target.position.x;
		return targetPosition;
	}

	private IEnumerator FadeOutRoutine(float duration)
	{
		if (endingBlackCanvasGroup != null)
		{
			float elapsed = 0f;
			float safeDuration = Mathf.Max(0.01f, duration);
			endingBlackCanvasGroup.blocksRaycasts = true;

			while (elapsed < safeDuration)
			{
				elapsed += Time.deltaTime;
				endingBlackCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / safeDuration);
				yield return null;
			}

			endingBlackCanvasGroup.alpha = 1f;
			yield break;
		}

		if (SceneTransitionManager.Instance != null)
		{
			yield return SceneTransitionManager.Instance.FadeToBlack();
			yield break;
		}

		yield return new WaitForSeconds(Mathf.Max(0f, duration));
	}

	private IEnumerator FadeCreditsRoutine()
	{
		if (creditsCanvasGroup == null)
		{
			yield break;
		}

		float elapsed = 0f;
		float fadeDuration = Mathf.Max(0.01f, creditFadeInDuration);
		creditsCanvasGroup.blocksRaycasts = true;

		while (elapsed < fadeDuration)
		{
			elapsed += Time.deltaTime;
			creditsCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
			yield return null;
		}

		creditsCanvasGroup.alpha = 1f;
		yield return new WaitForSeconds(Mathf.Max(0f, creditHoldDuration));

		if (returnToTitleAfterCredits)
		{
			yield return WaitForReturnToTitleInputRoutine();
			ReturnToTitle();
		}
	}

	private IEnumerator WaitForReturnToTitleInputRoutine()
	{
		while (!WasReturnToTitleInputPressed())
		{
			yield return null;
		}
	}

	private bool WasReturnToTitleInputPressed()
	{
		if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
		{
			return true;
		}

		if (Mouse.current != null &&
		    (Mouse.current.leftButton.wasPressedThisFrame ||
		     Mouse.current.rightButton.wasPressedThisFrame ||
		     Mouse.current.middleButton.wasPressedThisFrame))
		{
			return true;
		}

		if (Gamepad.current != null &&
		    (Gamepad.current.buttonSouth.wasPressedThisFrame ||
		     Gamepad.current.buttonEast.wasPressedThisFrame ||
		     Gamepad.current.buttonWest.wasPressedThisFrame ||
		     Gamepad.current.buttonNorth.wasPressedThisFrame ||
		     Gamepad.current.startButton.wasPressedThisFrame))
		{
			return true;
		}

		return false;
	}

	private void ReturnToTitle()
	{
		if (string.IsNullOrWhiteSpace(titleSceneName))
		{
			Debug.LogWarning($"{nameof(EndingRealityCutsceneController)} on {name} has no title scene name.");
			return;
		}

		GameProgressSave.ClearSavedProgress();

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadScene(titleSceneName);
		}
		else
		{
			UnityEngine.SceneManagement.SceneManager.LoadScene(titleSceneName);
		}
	}

	private void SetCorgiSprite(Sprite sprite)
	{
		if (sprite != null)
		{
			corgiRenderer.sprite = sprite;
		}
	}

	private void CaptureGroundBottomY()
	{
		if (!keepSpriteBottomOnGround || corgiRenderer == null)
		{
			return;
		}

		_groundBottomY = corgiRenderer.bounds.min.y;
	}

	private void KeepSpriteBottomOnGround()
	{
		if (!keepSpriteBottomOnGround || corgiRenderer == null || corgiActor == null)
		{
			return;
		}

		float currentBottomY = corgiRenderer.bounds.min.y;
		if (currentBottomY < _groundBottomY)
		{
			Vector3 position = corgiActor.position;
			position.y += _groundBottomY - currentBottomY;
			corgiActor.position = position;
		}
	}

	private void SetAnimatorEnabled(bool enabled)
	{
		if (corgiAnimator != null)
		{
			corgiAnimator.enabled = enabled;
		}
	}

	private void PlayAnimatorState(string stateName, float speedMultiplier)
	{
		if (corgiAnimator == null || string.IsNullOrWhiteSpace(stateName))
		{
			return;
		}

		corgiAnimator.enabled = true;
		corgiAnimator.speed = _originalAnimatorSpeed * Mathf.Max(0.01f, speedMultiplier);
		corgiAnimator.Play(stateName, 0, 0f);
	}

	private void FaceTarget(Vector3 targetPosition)
	{
		if (corgiRenderer == null || corgiActor == null)
		{
			return;
		}

		float direction = targetPosition.x - corgiActor.position.x;
		if (Mathf.Abs(direction) > 0.001f)
		{
			corgiRenderer.flipX = direction < 0f;
		}
	}

	private IEnumerator PlayIntroCameraDropRoutine()
	{
		if (!playIntroCameraDrop || corgiActor == null)
		{
			yield break;
		}

		if (virtualCamera != null)
		{
			_introCameraTarget = new GameObject("EndingIntroCameraTarget").transform;
			_introCameraTarget.SetParent(transform);
			virtualCamera.LookAt = null;

			Vector3 endPosition = corgiActor.position;
			endPosition.z = corgiActor.position.z;
			Vector3 startPosition = endPosition + Vector3.up * introCameraStartHeight;
			_introCameraTarget.position = startPosition;
			virtualCamera.Follow = _introCameraTarget;

			if (introCameraHoldBeforeDrop > 0f)
			{
				yield return new WaitForSeconds(Mathf.Max(0f, introCameraHoldBeforeDrop));
			}

			yield return MoveTransformRoutine(_introCameraTarget, startPosition, endPosition, introCameraDropDuration);

			virtualCamera.Follow = _introCameraTarget;
			yield break;
		}

		if (!fallbackMoveMainCamera)
		{
			yield break;
		}

		_mainCamera = Camera.main;
		if (_mainCamera == null)
		{
			yield break;
		}

		_useFallbackCameraFollow = false;
		Transform mainCameraTransform = _mainCamera.transform;
		Vector3 fallbackEndPosition = corgiActor.position + fallbackCameraOffset;
		Vector3 fallbackStartPosition = fallbackEndPosition + Vector3.up * introCameraStartHeight;
		mainCameraTransform.position = fallbackStartPosition;

		if (introCameraHoldBeforeDrop > 0f)
		{
			yield return new WaitForSeconds(Mathf.Max(0f, introCameraHoldBeforeDrop));
		}

		yield return MoveTransformRoutine(mainCameraTransform, fallbackStartPosition, fallbackEndPosition, introCameraDropDuration);
	}

	private IEnumerator MoveTransformRoutine(Transform target, Vector3 from, Vector3 to, float duration)
	{
		if (target == null)
		{
			yield break;
		}

		if (duration <= 0f)
		{
			target.position = to;
			yield break;
		}

		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * t * (3f - 2f * t);
			target.position = Vector3.Lerp(from, to, eased);
			yield return null;
		}

		target.position = to;
	}

	private void SetupCameraReference()
	{
		if (virtualCamera == null)
		{
			virtualCamera = FindFirstObjectByType<CinemachineCamera>();
		}

		if (virtualCamera == null && fallbackMoveMainCamera)
		{
			_mainCamera = Camera.main;
		}
	}

	private void SetupCameraFollow()
	{
		if (!followCorgiWithCamera || corgiActor == null)
		{
			return;
		}

		SetupCameraReference();

		if (virtualCamera != null)
		{
			virtualCamera.Follow = corgiActor;
			virtualCamera.LookAt = null;
			_useFallbackCameraFollow = false;
			if (_introCameraTarget != null)
			{
				Destroy(_introCameraTarget.gameObject);
				_introCameraTarget = null;
			}
			return;
		}

		if (fallbackMoveMainCamera)
		{
			_mainCamera = Camera.main;
			_useFallbackCameraFollow = _mainCamera != null;
		}
	}
}
