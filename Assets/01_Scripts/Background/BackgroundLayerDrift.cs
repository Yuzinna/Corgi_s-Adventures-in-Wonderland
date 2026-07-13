using UnityEngine;

public class BackgroundLayerDrift : MonoBehaviour
{
	[Header("Horizontal Drift")]
	[Tooltip("원래 위치를 기준으로 좌우로 움직이는 거리입니다.")]
	[SerializeField] private float horizontalAmplitude = 0.5f;
	[Tooltip("좌우 움직임 속도입니다.")]
	[SerializeField] private float horizontalSpeed = 0.08f;

	[Header("Vertical Bob")]
	[Tooltip("원래 위치를 기준으로 위아래로 일렁이는 거리입니다.")]
	[SerializeField] private float verticalAmplitude = 0.05f;
	[Tooltip("위아래 일렁임 속도입니다.")]
	[SerializeField] private float verticalSpeed = 0.12f;

	[Header("Timing")]
	[Tooltip("레이어마다 움직임 타이밍을 어긋나게 하는 값입니다.")]
	[SerializeField] private float phaseOffset = 0f;
	[Tooltip("일시정지 중에도 배경을 계속 움직일지 여부입니다.")]
	[SerializeField] private bool useUnscaledTime = false;

	private Vector3 _startLocalPosition;

	private void Awake()
	{
		_startLocalPosition = transform.localPosition;
	}

	private void OnEnable()
	{
		_startLocalPosition = transform.localPosition;
	}

	private void LateUpdate()
	{
		float time = useUnscaledTime ? Time.unscaledTime : Time.time;
		float x = Mathf.Sin((time + phaseOffset) * horizontalSpeed) * horizontalAmplitude;
		float y = Mathf.Sin((time + phaseOffset) * verticalSpeed) * verticalAmplitude;

		transform.localPosition = _startLocalPosition + new Vector3(x, y, 0f);
	}
}
