using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StageRestartManager : MonoBehaviour
{
	public static StageRestartManager Instance { get; private set; }

	[Header("Timing")]
	[SerializeField] private float vanishDuration = 0.18f;
	[SerializeField] private float cameraMoveDuration = 0.35f;
	[SerializeField] private Vector3 cameraTargetOffset = Vector3.up;
	[SerializeField] private bool disableConfinerDuringRestartCameraMove = true;

	[Header("All In 1 Sprite Shader")]
	[SerializeField] private Material vanishMaterialTemplate;
	[SerializeField] private Color vanishFlashColor = new Color(0.55f, 0.95f, 1f, 1f);
	[SerializeField] private float vanishFlashGlow = 4f;

	[Header("SFX")]
	[SerializeField] private AudioClip restartSfx;
	[SerializeField, Range(0f, 1f)] private float restartSfxVolume = 0.8f;

	private Coroutine restartRoutine;
	private CinemachineCamera frozenDeathCamera;
	private Transform frozenDeathCameraPreviousFollow;
	private Transform frozenDeathCameraPreviousLookAt;

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
			if (transform.parent == null)
			{
				DontDestroyOnLoad(gameObject);
			}
		}
		else if (Instance != this)
		{
			Destroy(this);
		}
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	public void RestartCurrentStage()
	{
		if (restartRoutine != null)
		{
			return;
		}

		restartRoutine = StartCoroutine(RestartCurrentStageRoutine());
	}

	public void RestartCurrentStageAfterDeath()
	{
		if (restartRoutine != null)
		{
			return;
		}

		restartRoutine = StartCoroutine(RestartCurrentStageAfterDeathRoutine());
	}

	public void FreezeCameraForDeath()
	{
		CinemachineCamera virtualCam = GameObject.FindAnyObjectByType<CinemachineCamera>();
		if (virtualCam == null || frozenDeathCamera == virtualCam)
		{
			return;
		}

		frozenDeathCamera = virtualCam;
		frozenDeathCameraPreviousFollow = virtualCam.Follow;
		frozenDeathCameraPreviousLookAt = virtualCam.LookAt;

		virtualCam.Follow = null;
		virtualCam.LookAt = null;
		virtualCam.transform.position = GetCurrentCameraPosition(virtualCam);
	}

	private IEnumerator RestartCurrentStageRoutine()
	{
		Time.timeScale = 0f;
		PlayRestartSfx();

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		string currentSceneName = SceneManager.GetActiveScene().name;
		GameObject player = GameObject.FindWithTag("Player");
		GameObject startObj = GameObject.FindWithTag("PlayerStart");

		if (player != null)
		{
			DisablePlayerControl(player);
			yield return VanishPlayer(player);
		}

		if (startObj != null)
		{
			yield return MoveCameraToPlayerStart(startObj.transform.position + cameraTargetOffset);
		}

		Time.timeScale = 1f;
		restartRoutine = null;
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.SkipNextSceneFadeIn();
		}
		SceneManager.LoadScene(currentSceneName);
	}

	private IEnumerator RestartCurrentStageAfterDeathRoutine()
	{
		Time.timeScale = 0f;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		string currentSceneName = SceneManager.GetActiveScene().name;
		GameObject startObj = GameObject.FindWithTag("PlayerStart");

		if (startObj != null)
		{
			yield return MoveCameraToPlayerStart(startObj.transform.position + cameraTargetOffset);
		}
		else
		{
			ClearFrozenDeathCamera();
		}

		Time.timeScale = 1f;
		restartRoutine = null;
		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.SkipNextSceneFadeIn();
		}
		SceneManager.LoadScene(currentSceneName);
	}

	private void PlayRestartSfx()
	{
		if (restartSfx == null || SfxManager.Instance == null)
		{
			return;
		}

		SfxManager.Instance.PlaySfx(restartSfx, restartSfxVolume);
	}

	private void DisablePlayerControl(GameObject player)
	{
		PlayerInput input = player.GetComponent<PlayerInput>();
		if (input != null)
		{
			input.enabled = false;
		}

		PlayerLogic logic = player.GetComponent<PlayerLogic>();
		if (logic != null)
		{
			logic.enabled = false;
		}

		Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
		if (rb != null)
		{
			rb.linearVelocity = Vector2.zero;
			rb.angularVelocity = 0f;
			rb.simulated = false;
		}
	}

	private IEnumerator VanishPlayer(GameObject player)
	{
		SpriteRenderer[] renderers = player.GetComponentsInChildren<SpriteRenderer>(true);
		if (renderers.Length == 0)
		{
			yield break;
		}

		Material[] effectMaterials = new Material[renderers.Length];
		Color[] fallbackColors = new Color[renderers.Length];

		for (int i = 0; i < renderers.Length; i++)
		{
			fallbackColors[i] = renderers[i].color;
			effectMaterials[i] = TryAssignAllIn1EffectMaterial(renderers[i]);
		}

		float elapsedTime = 0f;
		float duration = Mathf.Max(0.01f, vanishDuration);

		while (elapsedTime < duration)
		{
			elapsedTime += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsedTime / duration);
			float easedT = Mathf.SmoothStep(0f, 1f, t);

			for (int i = 0; i < renderers.Length; i++)
			{
				if (renderers[i] == null)
				{
					continue;
				}

				if (effectMaterials[i] != null)
				{
					AnimateAllIn1Vanish(effectMaterials[i], easedT);
				}
				else
				{
					Color color = fallbackColors[i];
					color.a = Mathf.Lerp(fallbackColors[i].a, 0f, easedT);
					renderers[i].color = color;
				}
			}

			yield return null;
		}

		foreach (SpriteRenderer spriteRenderer in renderers)
		{
			if (spriteRenderer != null)
			{
				spriteRenderer.enabled = false;
			}
		}
	}

	private Material TryAssignAllIn1EffectMaterial(SpriteRenderer spriteRenderer)
	{
		if (spriteRenderer == null || vanishMaterialTemplate == null)
		{
			return null;
		}

		Material material = new Material(vanishMaterialTemplate);
		if (spriteRenderer.sharedMaterial != null)
		{
			material.renderQueue = spriteRenderer.sharedMaterial.renderQueue;
		}

		material.EnableKeyword("FADE_ON");
		material.EnableKeyword("HITEFFECT_ON");

		SetFloatIfPresent(material, "_Alpha", 1f);
		SetFloatIfPresent(material, "_FadeAmount", -0.1f);
		SetFloatIfPresent(material, "_FadeBurnWidth", 0.08f);
		SetFloatIfPresent(material, "_FadeBurnTransition", 0.12f);
		SetFloatIfPresent(material, "_FadeBurnGlow", 1.5f);
		SetColorIfPresent(material, "_HitEffectColor", vanishFlashColor);
		SetFloatIfPresent(material, "_HitEffectGlow", vanishFlashGlow);
		SetFloatIfPresent(material, "_HitEffectBlend", 0.75f);

		spriteRenderer.material = material;
		return material;
	}

	private void AnimateAllIn1Vanish(Material material, float t)
	{
		SetFloatIfPresent(material, "_FadeAmount", Mathf.Lerp(-0.1f, 1f, t));
		SetFloatIfPresent(material, "_Alpha", Mathf.Lerp(1f, 0f, t));
		SetFloatIfPresent(material, "_HitEffectBlend", Mathf.Lerp(0.75f, 0f, t));
		SetFloatIfPresent(material, "_FadeBurnGlow", Mathf.Lerp(1.5f, 3.5f, t));
	}

	private void SetFloatIfPresent(Material material, string propertyName, float value)
	{
		if (material.HasProperty(propertyName))
		{
			material.SetFloat(propertyName, value);
		}
	}

	private void SetColorIfPresent(Material material, string propertyName, Color value)
	{
		if (material.HasProperty(propertyName))
		{
			material.SetColor(propertyName, value);
		}
	}

	private IEnumerator MoveCameraToPlayerStart(Vector3 targetPosition)
	{
		CinemachineCamera virtualCam = GameObject.FindAnyObjectByType<CinemachineCamera>();
		if (virtualCam == null || cameraMoveDuration <= 0f)
		{
			yield break;
		}

		Transform previousFollow = virtualCam.Follow;
		Transform previousLookAt = virtualCam.LookAt;
		CinemachineConfiner2D confiner = virtualCam.GetComponent<CinemachineConfiner2D>();
		bool previousConfinerEnabled = confiner != null && confiner.enabled;

		if (frozenDeathCamera == virtualCam)
		{
			previousFollow = frozenDeathCameraPreviousFollow;
			previousLookAt = frozenDeathCameraPreviousLookAt;
		}

		virtualCam.Follow = null;
		virtualCam.LookAt = null;
		if (disableConfinerDuringRestartCameraMove && confiner != null)
		{
			confiner.enabled = false;
		}

		Vector3 startPosition = GetCurrentCameraPosition(virtualCam);
		targetPosition.z = startPosition.z;
		virtualCam.transform.position = startPosition;

		float elapsedTime = 0f;
		while (elapsedTime < cameraMoveDuration)
		{
			elapsedTime += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsedTime / cameraMoveDuration);
			float easedT = Mathf.SmoothStep(0f, 1f, t);
			virtualCam.transform.position = Vector3.Lerp(startPosition, targetPosition, easedT);
			yield return null;
		}

		virtualCam.transform.position = targetPosition;
		virtualCam.Follow = previousFollow;
		virtualCam.LookAt = previousLookAt;
		if (confiner != null)
		{
			confiner.enabled = previousConfinerEnabled;
		}

		if (frozenDeathCamera == virtualCam)
		{
			ClearFrozenDeathCamera();
		}
	}

	private void ClearFrozenDeathCamera()
	{
		frozenDeathCamera = null;
		frozenDeathCameraPreviousFollow = null;
		frozenDeathCameraPreviousLookAt = null;
	}

	private Vector3 GetCurrentCameraPosition(CinemachineCamera virtualCam)
	{
		if (Camera.main != null)
		{
			return Camera.main.transform.position;
		}

		return virtualCam.transform.position;
	}
}
