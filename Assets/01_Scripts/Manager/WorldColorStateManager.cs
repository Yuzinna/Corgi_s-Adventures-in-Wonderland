using UnityEngine;

using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class WorldColorStateManager : MonoBehaviour
{
	public static WorldColorStateManager Instance { get; private set; }

	[Header("월드 색상 - 기본")]
	[Tooltip("기본 상태에서 월드를 얼마나 무채색으로 만들지 정합니다. 0은 원색, 1은 완전 무채색입니다.")]
	[SerializeField, Range(0f, 1f)] private float defaultWorldGreyscaleBlend = 0.2f;

	[Tooltip("월드 색상 복원 효과에 사용할 머티리얼입니다.")]
	[SerializeField] private Material worldColorMaterial;

	[Tooltip("심상의 경계가 막히거나 다시 뚫릴 때 월드 색상이 원색/회색으로 서서히 변하는 시간입니다.")]
	[SerializeField] private float worldColorRestoreTransitionDuration = 1f;

	[Header("씬별 월드 색상")]
	[Tooltip("내면세계 맵에서 사용할 기본 회색화 수치입니다. 씬 이동 시 이 값으로 자동 복구됩니다.")]
	[SerializeField, Range(0f, 1f)] private float worldGreyscaleBlendInInnerWorld = 0.5f;

	[Tooltip("현실세계/메뉴 씬에서 사용할 회색화 수치입니다. 보통 0으로 둡니다.")]
	[SerializeField, Range(0f, 1f)] private float worldGreyscaleBlendInFullColorScene = 0f;

	[Tooltip("회색화가 적용되지 않아야 하는 현실세계/메뉴 씬 이름입니다.")]
	[SerializeField] private string[] fullColorSceneNames = { "MainMenu", "Synopsis", "EndingReality" };

	[Header("클리어 도어 색상 복원")]
	[SerializeField] private Transform restoreCenter;
	[SerializeField] private float restoreRadius = 0f;
	[SerializeField] private float restoreSoftness = 0.1f;

	private static readonly int GreyscaleBlendId = Shader.PropertyToID("_GreyscaleBlend");
	private static readonly int RestoreCenterId = Shader.PropertyToID("_RestoreCenter");
	private static readonly int RestoreRadiusId = Shader.PropertyToID("_RestoreRadius");
	private static readonly int RestoreSoftnessId = Shader.PropertyToID("_RestoreSoftness");
	private static readonly int GlobalColorRestoreId = Shader.PropertyToID("_GlobalColorRestore");
	private static readonly int SpotCenterId = Shader.PropertyToID("_SpotCenter");
	private static readonly int SpotRadiusId = Shader.PropertyToID("_SpotRadius");
	private static readonly int SpotSoftnessId = Shader.PropertyToID("_SpotSoftness");

	// 회색 세계에서도 원래 색을 유지하는 작은 원형 영역(어깨 위 슬라임 동료). 한 번에 하나만 둔다.
	private Transform _spotTarget;
	private float _spotRadius;
	private float _spotSoftness = 0.0001f;

	private bool _globalColorRestored;
	private float _currentGlobalColorRestore;
	private float _activeWorldColorRestoreTransitionDuration;

	public float DefaultWorldGreyscaleBlend => defaultWorldGreyscaleBlend;
	public bool IsFloatingColorRestored => GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
	public bool IsWorldFullyColorRestored => _globalColorRestored || IsFloatingColorRestored;

	/// <summary>화면에 적용 중인 색 복원 정도(0 회색 ~ 1 원색). 전환 시간 동안 서서히 변한다.</summary>
	public float ColorRestoreAmount => _currentGlobalColorRestore;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		_activeWorldColorRestoreTransitionDuration = worldColorRestoreTransitionDuration;
		ApplySceneDefaultColorState(SceneManager.GetActiveScene().name);
		ApplyMaterialState();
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
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private void LateUpdate()
	{
		UpdateColorRestoreTransition();
		ApplyMaterialState();
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		ApplySceneDefaultColorState(scene.name);
		ApplyMaterialState();
	}

	public void SetGlobalColorRestored(bool restored)
	{
		_globalColorRestored = restored;
		_activeWorldColorRestoreTransitionDuration = worldColorRestoreTransitionDuration;
	}

	public void SetGlobalColorRestored(bool restored, float transitionDuration)
	{
		_globalColorRestored = restored;
		_activeWorldColorRestoreTransitionDuration = Mathf.Max(0f, transitionDuration);
	}

	public void SetDoorRestoreZone(Transform center, float radius, float softness)
	{
		restoreCenter = center;
		restoreRadius = Mathf.Max(0f, radius);
		restoreSoftness = Mathf.Max(0.0001f, softness);
		ApplyMaterialState();
	}

	/// <summary>
	/// target 주변 반경(월드 유닛)만 회색화에서 제외한다. 슬라임 동료가 파란색을 유지하는 데 쓴다.
	/// 씬이 로드되면 초기화되므로 쓰는 쪽이 보이는 동안 매 프레임 다시 호출한다.
	/// </summary>
	public void SetColorSpot(Transform target, float radius, float softness)
	{
		_spotTarget = target;
		_spotRadius = Mathf.Max(0f, radius);
		_spotSoftness = Mathf.Max(0.0001f, softness);
	}

	public void ClearColorSpot(Transform target)
	{
		if (_spotTarget != target)
		{
			return;
		}

		_spotTarget = null;
		_spotRadius = 0f;
	}

	public bool IsPlayerColorRestored(Vector3 worldPosition)
	{
		if (IsWorldFullyColorRestored)
		{
			return true;
		}

		if (restoreCenter == null || restoreRadius <= 0f)
		{
			return false;
		}

		return Vector2.Distance(worldPosition, restoreCenter.position) <= restoreRadius;
	}

	private void UpdateColorRestoreTransition()
	{
		float target = IsWorldFullyColorRestored ? 1f : 0f;
		float duration = Mathf.Max(0f, _activeWorldColorRestoreTransitionDuration);

		if (duration <= 0f)
		{
			_currentGlobalColorRestore = target;
			return;
		}

		_currentGlobalColorRestore = Mathf.MoveTowards(
			_currentGlobalColorRestore,
			target,
			Time.deltaTime / duration
		);
	}

	private void ApplySceneDefaultColorState(string sceneName)
	{
		bool isFullColorScene = IsFullColorScene(sceneName);

		defaultWorldGreyscaleBlend = isFullColorScene
			? worldGreyscaleBlendInFullColorScene
			: worldGreyscaleBlendInInnerWorld;

		_globalColorRestored = isFullColorScene;
		_currentGlobalColorRestore = IsWorldFullyColorRestored ? 1f : 0f;
		_activeWorldColorRestoreTransitionDuration = worldColorRestoreTransitionDuration;

		restoreCenter = null;
		restoreRadius = 0f;
		restoreSoftness = 0.1f;

		_spotTarget = null;
		_spotRadius = 0f;
	}

	private bool IsFullColorScene(string sceneName)
	{
		if (string.IsNullOrEmpty(sceneName) || fullColorSceneNames == null)
		{
			return false;
		}

		for (int i = 0; i < fullColorSceneNames.Length; i++)
		{
			if (string.Equals(sceneName, fullColorSceneNames[i], System.StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}

	private void ApplyMaterialState()
	{
		if (worldColorMaterial == null)
		{
			return;
		}

		if (worldColorMaterial.HasProperty(GreyscaleBlendId))
		{
			worldColorMaterial.SetFloat(GreyscaleBlendId, defaultWorldGreyscaleBlend);
		}

		if (worldColorMaterial.HasProperty(GlobalColorRestoreId))
		{
			worldColorMaterial.SetFloat(GlobalColorRestoreId, _currentGlobalColorRestore);
		}

		Vector3 center = Vector3.zero;
		float viewportRadius = 0f;
		float viewportSoftness = 0.0001f;

		Camera mainCamera = Camera.main;
		if (mainCamera != null && restoreCenter != null)
		{
			center = mainCamera.WorldToViewportPoint(restoreCenter.position);
			Vector3 radiusPoint = mainCamera.WorldToViewportPoint(restoreCenter.position + Vector3.up * restoreRadius);
			Vector3 softnessPoint = mainCamera.WorldToViewportPoint(restoreCenter.position + Vector3.up * restoreSoftness);
			viewportRadius = Mathf.Abs(radiusPoint.y - center.y);
			viewportSoftness = Mathf.Max(0.0001f, Mathf.Abs(softnessPoint.y - center.y));
		}

		if (worldColorMaterial.HasProperty(RestoreCenterId))
		{
			worldColorMaterial.SetVector(RestoreCenterId, center);
		}
		if (worldColorMaterial.HasProperty(RestoreRadiusId))
		{
			worldColorMaterial.SetFloat(RestoreRadiusId, viewportRadius);
		}
		if (worldColorMaterial.HasProperty(RestoreSoftnessId))
		{
			worldColorMaterial.SetFloat(RestoreSoftnessId, viewportSoftness);
		}

		ApplyColorSpotState(mainCamera);
	}

	private void ApplyColorSpotState(Camera mainCamera)
	{
		Vector3 spotCenter = Vector3.zero;
		float spotViewportRadius = 0f;
		float spotViewportSoftness = 0.0001f;

		if (mainCamera != null && _spotTarget != null && _spotRadius > 0f)
		{
			Vector3 worldPosition = _spotTarget.position;
			spotCenter = mainCamera.WorldToViewportPoint(worldPosition);
			Vector3 radiusPoint = mainCamera.WorldToViewportPoint(worldPosition + Vector3.up * _spotRadius);
			Vector3 softnessPoint = mainCamera.WorldToViewportPoint(worldPosition + Vector3.up * _spotSoftness);
			spotViewportRadius = Mathf.Abs(radiusPoint.y - spotCenter.y);
			spotViewportSoftness = Mathf.Max(0.0001f, Mathf.Abs(softnessPoint.y - spotCenter.y));
		}

		if (worldColorMaterial.HasProperty(SpotCenterId))
		{
			worldColorMaterial.SetVector(SpotCenterId, spotCenter);
		}
		if (worldColorMaterial.HasProperty(SpotRadiusId))
		{
			worldColorMaterial.SetFloat(SpotRadiusId, spotViewportRadius);
		}
		if (worldColorMaterial.HasProperty(SpotSoftnessId))
		{
			worldColorMaterial.SetFloat(SpotSoftnessId, spotViewportSoftness);
		}
	}
}
