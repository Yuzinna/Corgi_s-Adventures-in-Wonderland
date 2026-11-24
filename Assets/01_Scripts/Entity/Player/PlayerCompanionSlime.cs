using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 코기 어깨 위에 붙어 다니는 슬라임 동료. 코기(PlayerOrigin)의 자식 오브젝트 SlimeCompanion에 붙인다.
/// - 허브에서 슬라임을 만나 FlagIds.CompanionSlimeJoined 플래그가 켜진 뒤에만 보인다. 튜토리얼에서는 보이지 않는다.
/// - 구멍(심상의 틈) 앞에서 SlimeRiftLink가 SendTo로 구멍에 보내고, 틈이 다시 열리면 ReturnToShoulder로 부른다.
/// - 회색 세계에서도 파란색을 유지하도록 WorldColorStateManager에 색 유지 영역을 등록한다.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-50)] // WorldColorStateManager.LateUpdate보다 먼저 위치를 갱신해 색 유지 영역이 한 프레임 늦지 않게 한다.
public class PlayerCompanionSlime : MonoBehaviour
{
	[Header("연결")]
	[Tooltip("따라다닐 코기입니다. 비어 있으면 부모에서 찾습니다.")]
	[SerializeField] private PlayerLogic player;
	[SerializeField] private SpriteRenderer spriteRenderer;

	[Header("어깨 위치")]
	[Tooltip("코기 기준 어깨 위치입니다(코기 로컬 좌표). x는 코기가 보는 방향 쪽이 +이고, 방향이 바뀌면 반대쪽으로 넘어갑니다. 에디터에서 보면서 조정하세요.")]
	[SerializeField] private Vector2 shoulderOffset = new Vector2(-0.2f, 0.6f);
	[Tooltip("어깨 위치를 따라가는 부드러움입니다. 작을수록 딱 붙어 다닙니다.")]
	[SerializeField] private float followSmoothTime = 0.08f;

	[Header("구멍으로 보내기")]
	[Tooltip("구멍까지 날아가는 속도(유닛/초)입니다.")]
	[SerializeField] private float travelSpeed = 18f;
	[SerializeField] private float minTravelDuration = 0.15f;
	[SerializeField] private float maxTravelDuration = 0.6f;
	[Tooltip("날아가는 동안 위로 그리는 호의 높이입니다.")]
	[SerializeField] private float arcHeight = 0.8f;

	[Header("애니메이션")]
	[SerializeField] private Sprite[] idleFrames;
	[SerializeField] private float frameRate = 6f;
	[Tooltip("구멍으로 날아가거나 돌아오는 동안 쓰는 프레임입니다. 비어 있으면 idle 프레임을 그대로 씁니다.")]
	[SerializeField] private Sprite[] flyFrames;
	[SerializeField] private float flyFrameRate = 12f;

	[Header("색 유지")]
	[Tooltip("회색 세계에서 슬라임 주변을 원래 색으로 두는 반경(월드 유닛)입니다. 0이면 사용하지 않습니다.")]
	[SerializeField] private float colorSpotRadius = 0.5f;
	[Tooltip("색 유지 영역 경계가 부드럽게 섞이는 폭(월드 유닛)입니다.")]
	[SerializeField] private float colorSpotSoftness = 0.25f;

	private PlayerDeath _playerDeath;
	private Vector3 _followVelocity;
	private Coroutine _travelRoutine;
	private bool _isAway;
	private bool _isFlying;
	private bool _wasJoined;
	private float _frameTimer;
	private int _frameIndex;

	/// <summary>
	/// 색 유지 반경에 곱하는 배율(0~1). 색 번짐 게이지가 줄면 PlayerColorBloom이 이 값을 낮춰 남은 양을 슬라임 빛의 크기로 보여 준다.
	/// </summary>
	public float GlowScale { get; set; } = 1f;

	/// <summary>허브에서 슬라임을 만나 합류했는지 여부.</summary>
	public bool IsJoined => GameFlags.Has(FlagIds.CompanionSlimeJoined);

	/// <summary>지금 구멍에 보낼 수 있는 상태인지 여부(합류했고 코기가 살아 있음).</summary>
	public bool IsAvailable => IsJoined && (_playerDeath == null || !_playerDeath.IsDead);

	/// <summary>어깨 위의 월드 좌표. 슬라임을 만나는 장면(SlimeMeeting)이 이 자리로 날아와 합류한다.</summary>
	public Vector3 ShoulderPosition => ShoulderWorldPosition();

	/// <summary>어깨를 떠나 구멍으로 가는 중이거나 구멍에 있는 상태.</summary>
	public bool IsAway => _isAway;

	private void Awake()
	{
		if (player == null)
		{
			player = GetComponentInParent<PlayerLogic>();
		}

		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		if (player != null)
		{
			_playerDeath = player.GetComponent<PlayerDeath>();
		}
	}

	private void OnEnable()
	{
		_isAway = false;
		_isFlying = false;
		_wasJoined = IsJoined;
		_followVelocity = Vector3.zero;
		SnapToShoulder();
		ApplyVisibility(_wasJoined);
	}

	private void OnDisable()
	{
		if (WorldColorStateManager.Instance != null)
		{
			WorldColorStateManager.Instance.ClearColorSpot(transform);
		}
	}

	private void LateUpdate()
	{
		// 플래그는 이벤트 대신 매 프레임 읽는다. GameSession이 리셋되면 이벤트 구독이 끊기기 때문이다.
		bool joined = IsJoined;
		if (joined != _wasJoined)
		{
			_wasJoined = joined;
			if (joined)
			{
				SnapToShoulder();
			}
		}

		bool visible = joined && (!_isAway || _isFlying);
		ApplyVisibility(visible);

		if (visible && !_isFlying)
		{
			FollowShoulder();
			AnimateIdle();
		}
	}

	/// <summary>슬라임을 월드 좌표(구멍 위치)로 날려 보낸다. 도착하면 구멍 스프라이트와 합쳐지도록 숨는다.</summary>
	public void SendTo(Vector3 worldPosition)
	{
		if (!IsAvailable)
		{
			return;
		}

		StartTravel(() => worldPosition, false);
	}

	/// <summary>구멍에서 어깨로 돌아온다. 이미 어깨에 있으면 아무것도 하지 않는다.</summary>
	public void ReturnToShoulder()
	{
		if (!_isAway || !IsJoined)
		{
			return;
		}

		StartTravel(ShoulderWorldPosition, true);
	}

	private void StartTravel(Func<Vector3> getTarget, bool returning)
	{
		if (_travelRoutine != null)
		{
			StopCoroutine(_travelRoutine);
		}

		_travelRoutine = StartCoroutine(TravelRoutine(getTarget, returning));
	}

	private IEnumerator TravelRoutine(Func<Vector3> getTarget, bool returning)
	{
		_isAway = true;
		_isFlying = true;

		Vector3 start = transform.position;
		float distance = Vector3.Distance(start, getTarget());
		float duration = Mathf.Clamp(distance / Mathf.Max(0.01f, travelSpeed), minTravelDuration, maxTravelDuration);

		// 날아가는 방향을 보도록 좌우를 맞추고, 비행 프레임으로 바꾼다.
		if (spriteRenderer != null)
		{
			spriteRenderer.flipX = getTarget().x < start.x;
		}

		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * t * (3f - 2f * t);

			Vector3 position = Vector3.Lerp(start, getTarget(), eased);
			position.y += Mathf.Sin(eased * Mathf.PI) * arcHeight;
			transform.position = position;
			AnimateFly(elapsed);
			yield return null;
		}

		transform.position = getTarget();
		_isFlying = false;
		if (returning)
		{
			_isAway = false;
			_followVelocity = Vector3.zero;
		}

		_travelRoutine = null;
	}

	private Vector3 ShoulderWorldPosition()
	{
		if (player == null)
		{
			return transform.position;
		}

		// TransformPoint가 코기 루트의 스케일(0.8, 중력 반전 시 y 음수)을 반영해서 중력이 뒤집혀도 어깨 위에 남는다.
		Vector2 local = new Vector2(shoulderOffset.x * player.FacingDir, shoulderOffset.y);
		return player.transform.TransformPoint(local);
	}

	private void SnapToShoulder()
	{
		transform.position = ShoulderWorldPosition();
		_followVelocity = Vector3.zero;
	}

	private void FollowShoulder()
	{
		transform.position = Vector3.SmoothDamp(transform.position, ShoulderWorldPosition(), ref _followVelocity, followSmoothTime);

		if (spriteRenderer != null && player != null)
		{
			spriteRenderer.flipX = player.FacingDir < 0;
		}
	}

	private void AnimateIdle()
	{
		if (spriteRenderer == null || idleFrames == null || idleFrames.Length == 0)
		{
			return;
		}

		if (idleFrames.Length > 1 && frameRate > 0f)
		{
			_frameTimer += Time.deltaTime;
			float interval = 1f / frameRate;
			while (_frameTimer >= interval)
			{
				_frameTimer -= interval;
				_frameIndex = (_frameIndex + 1) % idleFrames.Length;
			}
		}

		spriteRenderer.sprite = idleFrames[Mathf.Clamp(_frameIndex, 0, idleFrames.Length - 1)];
	}

	private void AnimateFly(float elapsed)
	{
		Sprite[] frames = (flyFrames != null && flyFrames.Length > 0) ? flyFrames : idleFrames;
		if (spriteRenderer == null || frames == null || frames.Length == 0)
		{
			return;
		}

		int index = flyFrameRate > 0f ? (int)(elapsed * flyFrameRate) % frames.Length : 0;
		spriteRenderer.sprite = frames[index];
	}

	private void ApplyVisibility(bool visible)
	{
		if (spriteRenderer != null && spriteRenderer.enabled != visible)
		{
			spriteRenderer.enabled = visible;
		}

		WorldColorStateManager colorManager = WorldColorStateManager.Instance;
		if (colorManager == null)
		{
			return;
		}

		float radius = colorSpotRadius * Mathf.Clamp01(GlowScale);
		if (visible && radius > 0f)
		{
			colorManager.SetColorSpot(transform, radius, colorSpotSoftness);
		}
		else
		{
			colorManager.ClearColorSpot(transform);
		}
	}
}
