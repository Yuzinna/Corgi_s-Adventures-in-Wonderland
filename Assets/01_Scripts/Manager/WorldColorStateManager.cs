using System.Collections.Generic;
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

	[Tooltip("탐험형 방(RoomInfo가 있는 방)의 기본 회색화 수치입니다. 1에 가까울수록 거의 무채색입니다. RoomInfo가 없는 기존 맵(Last/)은 위의 내면세계 값을 그대로 씁니다.")]
	[SerializeField, Range(0f, 1f)] private float worldGreyscaleBlendInExplorationRoom = 0.9f;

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
	private static readonly int BloomRingWidthId = Shader.PropertyToID("_BloomRingWidth");
	private static readonly int BloomStrengthId = Shader.PropertyToID("_BloomStrength");
	private static readonly int ColorGlowLinesId = Shader.PropertyToID("_ColorGlowLines");
	private static readonly int ColorGlowShapesId = Shader.PropertyToID("_ColorGlowShapes");
	private static readonly int ColorGlowCountId = Shader.PropertyToID("_ColorGlowCount");

	/// <summary>한 화면에 그리는 색 둘레(<see cref="ColorGlow"/>, 불꽃 둘레와 빛줄기)의 최대 수. 셰이더의 MAX_COLOR_GLOWS와 같아야 한다.</summary>
	public const int MaxColorGlows = 16;

	// 색 둘레 원을 셰이더 전역 값으로 넘길 배열(머티리얼 속성이 아니라 머티리얼 파일에 저장되지 않는다). 길이는 언제나 MaxColorGlows.
	// 선: xy = 시작, zw = 끝(뷰포트, 원이면 같은 점). 모양: x = 반경, y = 가장자리(뷰포트 높이 기준).
	private readonly Vector4[] _glowLines = new Vector4[MaxColorGlows];
	private readonly Vector4[] _glowShapes = new Vector4[MaxColorGlows];

	// 회색 세계에서도 원래 색을 유지하는 작은 원형 영역(어깨 위 슬라임 동료). 한 번에 하나만 둔다.
	private Transform _spotTarget;
	private float _spotRadius;
	private float _spotSoftness = 0.0001f;

	// 색 번짐: 코기가 퍼뜨리는 색의 원(월드 좌표). 이 안의 사물이 깨어난다. 반경이 0이면 꺼진 상태다.
	private Vector3 _bloomCenter;
	private float _bloomRadius;
	private float _bloomSoftness = 0.0001f;
	private float _bloomRing;
	private float _bloomRingWidth = DefaultBloomRingWidth;
	private float _bloomStrength = 1f;

	/// <summary>번짐 파동 띠의 기본 폭(월드 유닛). 타일 1칸 = 1.</summary>
	public const float DefaultBloomRingWidth = 0.45f;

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
			Shader.SetGlobalFloat(ColorGlowCountId, 0f);   // 플레이를 끈 뒤 게임 화면에 불꽃 둘레가 남지 않게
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
	/// ringWidth는 띠의 폭(월드 유닛)이고 가장자리 부드러움(softness)과는 따로 정한다. 띠의 색은 머티리얼의 _BloomRingColor.
	/// visualStrength(0~1)는 화면에 그리는 색(과 띠)의 세기로, 꺼지기 직전의 깜빡임에 쓴다. **그리기만 바꾸고 판정(GetBloomAmountAt)은 그대로다.**
	/// 씬이 로드되면 초기화된다.
	/// </summary>
	public void SetBloom(Vector3 worldCenter, float radius, float softness, float ringStrength = 0f, float ringWidth = DefaultBloomRingWidth, float visualStrength = 1f)
	{
		_bloomCenter = worldCenter;
		_bloomRadius = Mathf.Max(0f, radius);
		_bloomSoftness = Mathf.Max(0.0001f, softness);
		_bloomRing = Mathf.Clamp01(ringStrength);
		_bloomRingWidth = Mathf.Max(0.01f, ringWidth);
		_bloomStrength = Mathf.Clamp01(visualStrength);
	}

	public void ClearBloom()
	{
		_bloomRadius = 0f;
		_bloomRing = 0f;
		_bloomStrength = 1f;
	}

	/// <summary>색 번짐 원이 켜져 있는지(반경이 있는지).</summary>
	public bool IsBloomActive => _bloomRadius > 0.001f;

	/// <summary>
	/// 월드 좌표 한 점에서 색이 돌아온 정도(0 회색 ~ 1 원색). 화면 전체 복원(구멍, 엔딩)과 번짐 원 중 큰 쪽이다.
	/// 번짐 원은 화면 셰이더의 마스크와 같은 식(반경 안 1, 가장자리에서 부드럽게 0)이라 화면에 보이는 색과 사물이 깨어나는 것이 일치한다.
	/// 슬라임 동료의 작은 원, 불꽃 둘레(<see cref="ColorGlow"/>), 클리어 도어의 원은 시각 효과라서 여기에 포함하지 않는다.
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

		defaultWorldGreyscaleBlend = ComputeDefaultGreyscaleBlend(isFullColorScene);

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
	private static float AreaGreyscaleFactor(RoomInfo info)
	{
		return info == null ? 1f : RoomInfo.GreyscaleFactorFor(info.Area);
	}

	/// <summary>
	/// 플래그가 바뀐 뒤(지역을 되찾은 직후 등) 현재 방의 기본 회색화를 다시 계산한다.
	/// 화면 전체가 이미 색으로 덮인 순간(파동이 끝난 때)에 부르면 튀어 보이지 않는다.
	/// </summary>
	public void RefreshAreaColor()
	{
		bool isFullColorScene = IsFullColorScene(SceneManager.GetActiveScene().name);
		defaultWorldGreyscaleBlend = ComputeDefaultGreyscaleBlend(isFullColorScene);
	}

	/// <summary>
	/// 방의 기본 회색화 정도. 씬 종류(완전 컬러 씬인지, 탐험형 방인지)에 지역 복원 여부(AreaGreyscaleFactor)를 곱한다.
	/// 탐험형 방(RoomInfo 있음)은 worldGreyscaleBlendInExplorationRoom, RoomInfo가 없는 기존 맵은 worldGreyscaleBlendInInnerWorld를 쓴다.
	/// </summary>
	private float ComputeDefaultGreyscaleBlend(bool isFullColorScene)
	{
		RoomInfo info = RoomInfo.Current;

		float sceneBlend;
		if (isFullColorScene)
		{
			sceneBlend = worldGreyscaleBlendInFullColorScene;
		}
		else if (info != null)
		{
			sceneBlend = worldGreyscaleBlendInExplorationRoom;
		}
		else
		{
			sceneBlend = worldGreyscaleBlendInInnerWorld;
		}

		return sceneBlend * AreaGreyscaleFactor(info);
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

		SetMaterialFloat(GreyscaleBlendId, defaultWorldGreyscaleBlend);
		SetMaterialFloat(GlobalColorRestoreId, _currentGlobalColorRestore);

		Camera mainCamera = Camera.main;

		ViewportCircle restoreCircle = ViewportCircle.None;
		if (mainCamera != null && restoreCenter != null)
		{
			restoreCircle = ViewportCircle.FromWorld(mainCamera, restoreCenter.position, restoreRadius, restoreSoftness);
		}

		ApplyCircle(RestoreCenterId, RestoreRadiusId, RestoreSoftnessId, restoreCircle);

		ApplyColorSpotState(mainCamera);
		ApplyBloomState(mainCamera);
		ApplyColorGlowState(mainCamera);
	}

	/// <summary>
	/// 켜진 색 둘레(<see cref="ColorGlow"/>)를 화면 셰이더의 전역 배열로 넘긴다. 탐험형 방(RoomInfo 있음)에서만, 화면에 닿는 것만 앞에서부터 MaxColorGlows개.
	/// </summary>
	private void ApplyColorGlowState(Camera mainCamera)
	{
		int count = 0;
		if (mainCamera != null && RoomInfo.Current != null)
		{
			float aspect = mainCamera.aspect;
			List<ColorGlow> glows = ColorGlow.Active;
			for (int i = 0; i < glows.Count && count < MaxColorGlows; i++)
			{
				ColorGlow glow = glows[i];
				float radius = glow != null ? glow.CurrentRadius : 0f;
				if (radius <= 0.001f)
				{
					continue;
				}

				ViewportCircle circle = ViewportCircle.FromWorld(mainCamera, glow.Center, radius, glow.Softness);
				Vector3 end = mainCamera.WorldToViewportPoint(glow.End);
				float reach = circle.Radius + circle.Softness;
				float minX = Mathf.Min(circle.Center.x, end.x);
				float maxX = Mathf.Max(circle.Center.x, end.x);
				float minY = Mathf.Min(circle.Center.y, end.y);
				float maxY = Mathf.Max(circle.Center.y, end.y);
				bool offScreen = maxX * aspect < -reach || (minX - 1f) * aspect > reach || maxY < -reach || minY - 1f > reach;
				if (offScreen)
				{
					continue;
				}

				_glowLines[count] = new Vector4(circle.Center.x, circle.Center.y, end.x, end.y);
				_glowShapes[count] = new Vector4(circle.Radius, circle.Softness, 0f, 0f);
				count++;
			}
		}

		for (int i = count; i < MaxColorGlows; i++)
		{
			_glowLines[i] = Vector4.zero;
			_glowShapes[i] = Vector4.zero;
		}

		Shader.SetGlobalVectorArray(ColorGlowLinesId, _glowLines);
		Shader.SetGlobalVectorArray(ColorGlowShapesId, _glowShapes);
		Shader.SetGlobalFloat(ColorGlowCountId, count);
	}

	private void ApplyBloomState(Camera mainCamera)
	{
		ViewportCircle circle = ViewportCircle.None;
		float ring = 0f;
		float ringWidth = 0.0001f;
		float strength = 1f;

		if (mainCamera != null && IsBloomActive)
		{
			circle = ViewportCircle.FromWorld(mainCamera, _bloomCenter, _bloomRadius, _bloomSoftness);
			ring = _bloomRing;
			ringWidth = ViewportCircle.LengthFromWorld(mainCamera, _bloomCenter, _bloomRingWidth);
			strength = _bloomStrength;
		}

		ApplyCircle(BloomCenterId, BloomRadiusId, BloomSoftnessId, circle);
		SetMaterialFloat(BloomRingId, ring);
		SetMaterialFloat(BloomRingWidthId, ringWidth);
		SetMaterialFloat(BloomStrengthId, strength);
	}

	private void ApplyColorSpotState(Camera mainCamera)
	{
		ViewportCircle circle = ViewportCircle.None;

		if (mainCamera != null && _spotTarget != null && _spotRadius > 0f)
		{
			circle = ViewportCircle.FromWorld(mainCamera, _spotTarget.position, _spotRadius, _spotSoftness);
		}

		ApplyCircle(SpotCenterId, SpotRadiusId, SpotSoftnessId, circle);
	}

	/// <summary>셰이더의 원 하나(중심, 반경, 가장자리 부드러움)를 머티리얼에 쓴다. 머티리얼에 없는 속성은 건너뛴다.</summary>
	private void ApplyCircle(int centerId, int radiusId, int softnessId, ViewportCircle circle)
	{
		if (worldColorMaterial.HasProperty(centerId))
		{
			worldColorMaterial.SetVector(centerId, circle.Center);
		}

		SetMaterialFloat(radiusId, circle.Radius);
		SetMaterialFloat(softnessId, circle.Softness);
	}

	private void SetMaterialFloat(int propertyId, float value)
	{
		if (worldColorMaterial.HasProperty(propertyId))
		{
			worldColorMaterial.SetFloat(propertyId, value);
		}
	}

	/// <summary>
	/// 월드의 원(중심, 반경, 가장자리 부드러움: 월드 유닛)을 화면 셰이더가 쓰는 뷰포트 좌표의 원으로 바꾼 값.
	/// 반경과 부드러움은 위쪽으로 잰 뷰포트 높이다(카메라 크기에 따라 같은 월드 반경이 다른 비율이 된다).
	/// </summary>
	private readonly struct ViewportCircle
	{
		public readonly Vector3 Center;
		public readonly float Radius;
		public readonly float Softness;

		private ViewportCircle(Vector3 center, float radius, float softness)
		{
			Center = center;
			Radius = radius;
			Softness = softness;
		}

		/// <summary>원이 없을 때의 값(반경 0).</summary>
		public static ViewportCircle None => new ViewportCircle(Vector3.zero, 0f, 0.0001f);

		public static ViewportCircle FromWorld(Camera camera, Vector3 worldCenter, float worldRadius, float worldSoftness)
		{
			Vector3 center = camera.WorldToViewportPoint(worldCenter);
			Vector3 radiusPoint = camera.WorldToViewportPoint(worldCenter + Vector3.up * worldRadius);
			Vector3 softnessPoint = camera.WorldToViewportPoint(worldCenter + Vector3.up * worldSoftness);
			return new ViewportCircle(
				center,
				Mathf.Abs(radiusPoint.y - center.y),
				Mathf.Max(0.0001f, Mathf.Abs(softnessPoint.y - center.y)));
		}

		/// <summary>월드 길이(위쪽으로 잰)를 뷰포트 높이 비율로 바꾼다. 원의 반경, 부드러움과 같은 단위다.</summary>
		public static float LengthFromWorld(Camera camera, Vector3 worldCenter, float worldLength)
		{
			Vector3 center = camera.WorldToViewportPoint(worldCenter);
			Vector3 lengthPoint = camera.WorldToViewportPoint(worldCenter + Vector3.up * worldLength);
			return Mathf.Max(0.0001f, Mathf.Abs(lengthPoint.y - center.y));
		}
	}
}
