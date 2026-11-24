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
	private static readonly int BloomCenterId = Shader.PropertyToID("_BloomCenter");
	private static readonly int BloomRadiusId = Shader.PropertyToID("_BloomRadius");
	private static readonly int BloomSoftnessId = Shader.PropertyToID("_BloomSoftness");
	private static readonly int BloomRingId = Shader.PropertyToID("_BloomRing");

	// 회색 세계에서도 원래 색을 유지하는 작은 원형 영역(어깨 위 슬라임 동료). 한 번에 하나만 둔다.
	private Transform _spotTarget;
	private float _spotRadius;
	private float _spotSoftness = 0.0001f;

	// 색 번짐: 코기가 퍼뜨리는 색의 원(월드 좌표). 이 안의 사물이 깨어난다. 반경이 0이면 꺼진 상태다.
	private Vector3 _bloomCenter;
	private float _bloomRadius;
	private float _bloomSoftness = 0.0001f;
	private float _bloomRing;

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

	/// <summary>
	/// 색 번짐 원을 정한다(월드 좌표, 반경과 가장자리 부드러움은 월드 유닛). 번짐을 쓰는 쪽이 켜져 있는 동안 매 프레임 부른다.
	/// ringStrength(0~1)는 파동 가장자리의 밝은 띠 세기로, 퍼져 나가는 순간에만 크게 준다.
	/// 씬이 로드되면 초기화된다.
	/// </summary>
	public void SetBloom(Vector3 worldCenter, float radius, float softness, float ringStrength = 0f)
	{
		_bloomCenter = worldCenter;
		_bloomRadius = Mathf.Max(0f, radius);
		_bloomSoftness = Mathf.Max(0.0001f, softness);
		_bloomRing = Mathf.Clamp01(ringStrength);
	}

	public void ClearBloom()
	{
		_bloomRadius = 0f;
		_bloomRing = 0f;
	}

	/// <summary>색 번짐 원이 켜져 있는지(반경이 있는지).</summary>
	public bool IsBloomActive => _bloomRadius > 0.001f;

	/// <summary>
	/// 월드 좌표 한 점에서 색이 돌아온 정도(0 회색 ~ 1 원색). 화면 전체 복원(구멍, 엔딩)과 번짐 원 중 큰 쪽이다.
	/// 번짐 원은 화면 셰이더의 마스크와 같은 식(반경 안 1, 가장자리에서 부드럽게 0)이라 화면에 보이는 색과 사물이 깨어나는 것이 일치한다.
	/// 슬라임 동료의 작은 원과 클리어 도어의 원은 시각 효과라서 여기에 포함하지 않는다.
	/// </summary>
	public float GetRestoreAmountAt(Vector3 worldPosition)
	{
		return Mathf.Max(_currentGlobalColorRestore, GetBloomAmountAt(worldPosition));
	}

	/// <summary>번짐 원만 본 값(0~1). 번짐이 꺼져 있으면 0.</summary>
	public float GetBloomAmountAt(Vector3 worldPosition)
	{
		if (!IsBloomActive)
		{
			return 0f;
		}

		float distance = Vector2.Distance(worldPosition, _bloomCenter);
		float t = Mathf.Clamp01((distance - _bloomRadius) / _bloomSoftness);
		float smooth = t * t * (3f - 2f * t);
		return 1f - smooth;
	}

	public bool IsPlayerColorRestored(Vector3 worldPosition)
	{
		if (IsWorldFullyColorRestored)
		{
			return true;
		}

		if (GetBloomAmountAt(worldPosition) > 0.5f)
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

		defaultWorldGreyscaleBlend = (isFullColorScene
			? worldGreyscaleBlendInFullColorScene
			: worldGreyscaleBlendInInnerWorld) * AreaGreyscaleFactor();

		_globalColorRestored = isFullColorScene;
		_currentGlobalColorRestore = IsWorldFullyColorRestored ? 1f : 0f;
		_activeWorldColorRestoreTransitionDuration = worldColorRestoreTransitionDuration;

		restoreCenter = null;
		restoreRadius = 0f;
		restoreSoftness = 0.1f;

		_spotTarget = null;
		_spotRadius = 0f;

		ClearBloom();
	}

	/// <summary>
	/// 지역을 되찾은 뒤 영구적으로 컬러가 되도록 방의 기본 회색화에 곱하는 값(RoomInfo.GreyscaleFactorFor).
	/// RoomInfo가 없는 방(기존 Last/ 맵)은 1이라 기존과 같다. 퍼즐 판정(GetRestoreAmountAt)에는 영향이 없는 보이는 색일 뿐이다.
	/// </summary>
	private static float AreaGreyscaleFactor()
	{
		RoomInfo info = RoomInfo.Current;
		return info == null ? 1f : RoomInfo.GreyscaleFactorFor(info.Area);
	}

	/// <summary>
	/// 플래그가 바뀐 뒤(지역을 되찾은 직후 등) 현재 방의 기본 회색화를 다시 계산한다.
	/// 화면 전체가 이미 색으로 덮인 순간(파동이 끝난 때)에 부르면 튀어 보이지 않는다.
	/// </summary>
	public void RefreshAreaColor()
	{
		bool isFullColorScene = IsFullColorScene(SceneManager.GetActiveScene().name);
		defaultWorldGreyscaleBlend = (isFullColorScene
			? worldGreyscaleBlendInFullColorScene
			: worldGreyscaleBlendInInnerWorld) * AreaGreyscaleFactor();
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
		ApplyBloomState(mainCamera);
	}

	private void ApplyBloomState(Camera mainCamera)
	{
		Vector3 center = Vector3.zero;
		float viewportRadius = 0f;
		float viewportSoftness = 0.0001f;
		float ring = 0f;

		if (mainCamera != null && IsBloomActive)
		{
			center = mainCamera.WorldToViewportPoint(_bloomCenter);
			Vector3 radiusPoint = mainCamera.WorldToViewportPoint(_bloomCenter + Vector3.up * _bloomRadius);
			Vector3 softnessPoint = mainCamera.WorldToViewportPoint(_bloomCenter + Vector3.up * _bloomSoftness);
			viewportRadius = Mathf.Abs(radiusPoint.y - center.y);
			viewportSoftness = Mathf.Max(0.0001f, Mathf.Abs(softnessPoint.y - center.y));
			ring = _bloomRing;
		}

		if (worldColorMaterial.HasProperty(BloomCenterId))
		{
			worldColorMaterial.SetVector(BloomCenterId, center);
		}
		if (worldColorMaterial.HasProperty(BloomRadiusId))
		{
			worldColorMaterial.SetFloat(BloomRadiusId, viewportRadius);
		}
		if (worldColorMaterial.HasProperty(BloomSoftnessId))
		{
			worldColorMaterial.SetFloat(BloomSoftnessId, viewportSoftness);
		}
		if (worldColorMaterial.HasProperty(BloomRingId))
		{
			worldColorMaterial.SetFloat(BloomRingId, ring);
		}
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
