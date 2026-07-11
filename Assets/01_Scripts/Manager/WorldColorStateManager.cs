using UnityEngine;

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

	[Header("클리어 도어 색상 복원")]
	[SerializeField] private Transform restoreCenter;
	[SerializeField] private float restoreRadius = 0f;
	[SerializeField] private float restoreSoftness = 0.1f;

	private static readonly int GreyscaleBlendId = Shader.PropertyToID("_GreyscaleBlend");
	private static readonly int RestoreCenterId = Shader.PropertyToID("_RestoreCenter");
	private static readonly int RestoreRadiusId = Shader.PropertyToID("_RestoreRadius");
	private static readonly int RestoreSoftnessId = Shader.PropertyToID("_RestoreSoftness");
	private static readonly int GlobalColorRestoreId = Shader.PropertyToID("_GlobalColorRestore");

	private bool _globalColorRestored;
	private float _currentGlobalColorRestore;
	private float _activeWorldColorRestoreTransitionDuration;

	public float DefaultWorldGreyscaleBlend => defaultWorldGreyscaleBlend;
	public bool IsFloatingColorRestored => GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
	public bool IsWorldFullyColorRestored => _globalColorRestored || IsFloatingColorRestored;

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;
		_activeWorldColorRestoreTransitionDuration = worldColorRestoreTransitionDuration;
		_currentGlobalColorRestore = IsWorldFullyColorRestored ? 1f : 0f;
		ApplyMaterialState();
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
	}
}
