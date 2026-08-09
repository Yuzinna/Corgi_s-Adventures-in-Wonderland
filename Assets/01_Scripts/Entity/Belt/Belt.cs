using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class Belt : MonoBehaviour
{
	[Header("컨베이어 벨트 SFX")]
	[Tooltip("플레이어 또는 큐브가 벨트 위에 있을 때 반복 재생할 효과음입니다.")]
	[SerializeField] private AudioClip beltLoopClip;

	[Tooltip("벨트 루프 효과음 볼륨입니다. 최종 볼륨은 SfxManager의 전체 SFX 볼륨도 함께 반영됩니다.")]
	[SerializeField, Range(0f, 1f)] private float loopVolume = 0.45f;

	[Tooltip("소리가 켜지고 꺼질 때 부드럽게 전환되는 시간입니다.")]
	[SerializeField] private float fadeDuration = 0.12f;

	[Tooltip("이 값보다 수직에 가까운 접촉일 때만 벨트 위/아래에 올라탄 것으로 판단합니다.")]
	[SerializeField, Range(0f, 1f)] private float minVerticalContactNormal = 0.45f;

	[Tooltip("마지막 접촉 이후 이 시간 동안 접촉이 갱신되지 않으면 벨트에서 내려간 것으로 판단합니다.")]
	[SerializeField] private float contactGraceTime = 0.08f;

	[Header("Belt Seam Assist")]
	[Tooltip("서로 맞닿은 벨트의 내부 콜라이더 모서리에 코기나 큐브가 걸릴 때만, 진행 방향으로 아주 짧게 보정합니다.")]
	[SerializeField] private bool enableSeamAssist = true;

	[Tooltip("벨트 끝부분에서 이 거리 안에 있을 때만 인접 벨트를 검사합니다.")]
	[SerializeField, Min(0.01f)] private float seamDetectionDistance = 0.08f;

	[Tooltip("인접 벨트가 확인됐을 때 경계를 넘기기 위해 이동시키는 거리입니다.")]
	[SerializeField, Min(0.01f)] private float seamCrossingDistance = 0.06f;

	[Tooltip("같은 높이의 다른 Belt 프리팹만 같은 벨트 줄로 판단하는 허용 오차입니다.")]
	[SerializeField, Min(0.001f)] private float seamHeightTolerance = 0.03f;

	private readonly Dictionary<Collider2D, float> _activeRiders = new Dictionary<Collider2D, float>();
	private AudioSource _loopSource;
	private BoxCollider2D _bodyCollider;
	private SurfaceEffector2D[] _surfaceEffectors;

	private void Awake()
	{
		_bodyCollider = GetComponent<BoxCollider2D>();
		_surfaceEffectors = GetComponentsInChildren<SurfaceEffector2D>();

		_loopSource = GetComponent<AudioSource>();
		if (_loopSource == null)
		{
			_loopSource = gameObject.AddComponent<AudioSource>();
		}

		_loopSource.playOnAwake = false;
		_loopSource.loop = true;
		_loopSource.spatialBlend = 0f;
		_loopSource.volume = 0f;
	}

	private void OnCollisionEnter2D(Collision2D collision)
	{
		RegisterRiderIfValid(collision);
	}

	private void OnCollisionStay2D(Collision2D collision)
	{
		RegisterRiderIfValid(collision);
		TryAssistRiderAcrossSeam(collision);
	}

	private void LateUpdate()
	{
		RemoveStaleRiders();
		UpdateLoopSound();
	}

	private void RegisterRiderIfValid(Collision2D collision)
	{
		if (!IsValidRider(collision) || !HasVerticalContact(collision))
		{
			return;
		}

		Collider2D riderCollider = collision.collider;
		if (riderCollider != null)
		{
			_activeRiders[riderCollider] = Time.time;
		}
	}

	private void TryAssistRiderAcrossSeam(Collision2D collision)
	{
		if (!enableSeamAssist || _bodyCollider == null || !IsValidRider(collision))
		{
			return;
		}

		Rigidbody2D rider = collision.rigidbody;
		Collider2D riderCollider = collision.collider;
		if (rider == null || riderCollider == null)
		{
			return;
		}

		float moveDirection = GetRiderMoveDirection(rider, riderCollider);
		if (Mathf.Abs(moveDirection) < 0.01f)
		{
			return;
		}

		// A rider that is already moving across the joint does not need correction.
		// Only intervene when the collider seam has effectively stopped it.
		if (rider.linearVelocity.x * Mathf.Sign(moveDirection) > 0.05f)
		{
			return;
		}

		Bounds beltBounds = _bodyCollider.bounds;
		Bounds riderBounds = riderCollider.bounds;
		float seamX = moveDirection > 0f ? beltBounds.max.x : beltBounds.min.x;
		float riderFrontX = moveDirection > 0f ? riderBounds.max.x : riderBounds.min.x;

		if (Mathf.Abs(riderFrontX - seamX) > seamDetectionDistance || !HasAlignedNeighbour(seamX, moveDirection, beltBounds))
		{
			return;
		}

		rider.position += Vector2.right * Mathf.Sign(moveDirection) * seamCrossingDistance;
	}

	private float GetRiderMoveDirection(Rigidbody2D rider, Collider2D riderCollider)
	{
		PlayerLogic player = riderCollider.GetComponentInParent<PlayerLogic>();
		if (player != null && Mathf.Abs(player._moveX) > 0.01f)
		{
			return Mathf.Sign(player._moveX);
		}

		if (Mathf.Abs(rider.linearVelocity.x) > 0.01f)
		{
			return Mathf.Sign(rider.linearVelocity.x);
		}

		return GetSurfaceSpeedForGravity(rider.gravityScale);
	}

	private float GetSurfaceSpeedForGravity(float riderGravityScale)
	{
		if (_surfaceEffectors == null)
		{
			return 0f;
		}

		float requiredSurfaceY = riderGravityScale >= 0f ? 1f : -1f;
		for (int i = 0; i < _surfaceEffectors.Length; i++)
		{
			SurfaceEffector2D effector = _surfaceEffectors[i];
			BoxCollider2D surfaceCollider = effector != null ? effector.GetComponent<BoxCollider2D>() : null;
			if (surfaceCollider != null && Mathf.Sign(surfaceCollider.offset.y) == requiredSurfaceY)
			{
				return effector.speed;
			}
		}

		return 0f;
	}

	private bool HasAlignedNeighbour(float seamX, float moveDirection, Bounds beltBounds)
	{
		float probeWidth = Mathf.Max(0.02f, seamDetectionDistance * 0.5f);
		Vector2 probeCenter = new Vector2(seamX + Mathf.Sign(moveDirection) * probeWidth, beltBounds.center.y);
		Vector2 probeSize = new Vector2(probeWidth * 2f, Mathf.Max(0.01f, beltBounds.size.y * 0.9f));
		Collider2D[] hits = Physics2D.OverlapBoxAll(probeCenter, probeSize, 0f, 1 << gameObject.layer);

		for (int i = 0; i < hits.Length; i++)
		{
			Belt neighbour = hits[i] != null ? hits[i].GetComponentInParent<Belt>() : null;
			if (neighbour == null || neighbour == this || neighbour._bodyCollider == null)
			{
				continue;
			}

			Bounds neighbourBounds = neighbour._bodyCollider.bounds;
			if (Mathf.Abs(neighbourBounds.max.y - beltBounds.max.y) <= seamHeightTolerance &&
				Mathf.Abs(neighbourBounds.min.y - beltBounds.min.y) <= seamHeightTolerance)
			{
				return true;
			}
		}

		return false;
	}

	private bool IsValidRider(Collision2D collision)
	{
		if (collision == null || collision.collider == null)
		{
			return false;
		}

		GameObject other = collision.collider.gameObject;
		if (other.CompareTag("Player") || other.GetComponentInParent<PlayerLogic>() != null)
		{
			return true;
		}

		return other.GetComponentInParent<GravityObjectLogic>() != null
			|| other.GetComponentInParent<PushableStepCorrection>() != null;
	}

	private bool HasVerticalContact(Collision2D collision)
	{
		for (int i = 0; i < collision.contactCount; i++)
		{
			ContactPoint2D contact = collision.GetContact(i);
			if (Mathf.Abs(contact.normal.y) >= minVerticalContactNormal)
			{
				return true;
			}
		}

		return false;
	}

	private void RemoveStaleRiders()
	{
		if (_activeRiders.Count == 0)
		{
			return;
		}

		List<Collider2D> staleRiders = null;
		foreach (KeyValuePair<Collider2D, float> pair in _activeRiders)
		{
			if (pair.Key == null || !pair.Key.enabled || Time.time - pair.Value > contactGraceTime)
			{
				staleRiders ??= new List<Collider2D>();
				staleRiders.Add(pair.Key);
			}
		}

		if (staleRiders == null)
		{
			return;
		}

		for (int i = 0; i < staleRiders.Count; i++)
		{
			_activeRiders.Remove(staleRiders[i]);
		}
	}

	private void UpdateLoopSound()
	{
		if (_loopSource == null || beltLoopClip == null)
		{
			return;
		}

		float masterVolume = SfxManager.Instance != null ? SfxManager.Instance.MasterVolume : 1f;
		float targetVolume = _activeRiders.Count > 0 ? loopVolume * masterVolume : 0f;
		float fadeSpeed = fadeDuration <= 0f ? float.MaxValue : Time.deltaTime / fadeDuration;

		if (_activeRiders.Count > 0 && !_loopSource.isPlaying)
		{
			_loopSource.clip = beltLoopClip;
			_loopSource.Play();
		}

		_loopSource.volume = Mathf.MoveTowards(_loopSource.volume, targetVolume, fadeSpeed);

		if (_activeRiders.Count == 0 && _loopSource.isPlaying && _loopSource.volume <= 0.001f)
		{
			_loopSource.Stop();
		}
	}
}
