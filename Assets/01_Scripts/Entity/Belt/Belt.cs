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

	private readonly Dictionary<Collider2D, float> _activeRiders = new Dictionary<Collider2D, float>();
	private AudioSource _loopSource;

	private void Awake()
	{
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

		float masterVolume = SfxManager.Instance != null ? SfxManager.Instance._volume : 1f;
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
