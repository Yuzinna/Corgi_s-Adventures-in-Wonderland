using UnityEngine;

[DisallowMultipleComponent]
public class PlayerInnerWorldColor : MonoBehaviour
{
	[Header("내면세계 색상 - 기본")]
	[Tooltip("RoomInfo가 없는 기존 맵(Last/)에서 플레이어가 기본 상태에서 얼마나 무채색으로 보일지 정합니다. 0은 원색, 1은 완전 무채색입니다.")]
	[SerializeField, Range(0f, 1f)] private float defaultGreyscaleBlend = 0.8f;

	[Tooltip("탐험형 방(RoomInfo 있음)에서 코기 그림 자체에 거는 회색화입니다. 0이면 월드와 똑같이 화면 후처리로만 회색이 되므로, " +
		"씬뷰(후처리 없음)와 되찾은 지역(영구 컬러)에서 코기만 회색으로 남지 않습니다.")]
	[SerializeField, Range(0f, 1f)] private float explorationRoomGreyscaleBlend = 0f;

	[Tooltip("색상 복원/회색화에 사용할 SpriteRenderer입니다. 비어 있으면 현재 오브젝트에서 찾습니다.")]
	[SerializeField] private SpriteRenderer targetRenderer;

	private static readonly int GreyscaleBlendId = Shader.PropertyToID("_GreyscaleBlend");
	private Material _runtimeMaterial;
	private float _lastAppliedValue = -1f;

	private void Awake()
	{
		if (targetRenderer == null)
		{
			targetRenderer = GetComponent<SpriteRenderer>();
		}

		// 공유 머티리얼을 건드리지 않도록 플레이어 전용 인스턴스를 만들어 색상 값을 따로 조절한다.
		if (targetRenderer != null && targetRenderer.sharedMaterial != null)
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

	private void ApplyCurrentState(bool force)
	{
		bool restored = WorldColorStateManager.Instance != null && WorldColorStateManager.Instance.IsPlayerColorRestored(transform.position);
		float baseBlend = RoomInfo.HasActiveRoom ? explorationRoomGreyscaleBlend : defaultGreyscaleBlend;
		SetGreyscaleBlend(restored ? 0f : baseBlend, force);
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
