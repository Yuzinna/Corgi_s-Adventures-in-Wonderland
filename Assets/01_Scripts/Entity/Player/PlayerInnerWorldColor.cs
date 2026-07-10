using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInnerWorldColor : MonoBehaviour
{
	[Header("내면세계 색상 - 기본")]
	[Tooltip("플레이어가 기본 상태에서 얼마나 무채색으로 보일지 정합니다. 0은 원색, 1은 완전 무채색입니다.")]
	[SerializeField, Range(0f, 1f)] private float defaultGreyscaleBlend = 0.8f;

	[Tooltip("색상 복원/회색화에 사용할 SpriteRenderer입니다. 비어 있으면 현재 오브젝트에서 찾습니다.")]
	[SerializeField] private SpriteRenderer targetRenderer;

	[Tooltip("런타임에 머티리얼 인스턴스를 복제해서 플레이어 개별 색상 값을 조절합니다.")]
	[SerializeField] private bool instantiateMaterialOnAwake = true;

	private static readonly int GreyscaleBlendId = Shader.PropertyToID("_GreyscaleBlend");
	private Material _runtimeMaterial;
	private float _lastAppliedValue = -1f;

	private void Awake()
	{
		if (targetRenderer == null)
		{
			targetRenderer = GetComponent<SpriteRenderer>();
		}

		if (targetRenderer != null && instantiateMaterialOnAwake && targetRenderer.sharedMaterial != null)
		{
			_runtimeMaterial = new Material(targetRenderer.sharedMaterial);
			targetRenderer.material = _runtimeMaterial;
		}
	}

	private void OnEnable()
	{
		ApplyCurrentState(true);
	}

	private void LateUpdate()
	{
		ApplyCurrentState(false);
	}

	private void OnDestroy()
	{
		if (_runtimeMaterial != null)
		{
			Destroy(_runtimeMaterial);
		}
	}

	public void ApplyCurrentState(bool force = false)
	{
		bool restored = WorldColorStateManager.Instance != null && WorldColorStateManager.Instance.IsPlayerColorRestored(transform.position);
		SetGreyscaleBlend(restored ? 0f : defaultGreyscaleBlend, force);
	}

	public void SetColorRestored(bool restored)
	{
		SetGreyscaleBlend(restored ? 0f : defaultGreyscaleBlend, true);
	}

	private void SetGreyscaleBlend(float value, bool force)
	{
		if (targetRenderer == null)
		{
			return;
		}

		value = Mathf.Clamp01(value);
		if (!force && Mathf.Approximately(_lastAppliedValue, value))
		{
			return;
		}

		Material material = targetRenderer.material;
		if (material != null && material.HasProperty(GreyscaleBlendId))
		{
			material.SetFloat(GreyscaleBlendId, value);
			_lastAppliedValue = value;
		}
	}
}
