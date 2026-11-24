using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 플레이어 피드백(효과음, 착지 연출)이 읽는 설정. 값은 PlayerLogic의 인스펙터 필드가 들고 있고(프리팹에 저장된 값),
/// PlayerFeedback은 이 인터페이스로 매번 현재 값을 읽는다. 그래서 플레이 중에 인스펙터에서 바꾼 값도 그대로 반영된다.
/// </summary>
public interface IPlayerFeedbackSettings
{
	AudioSource SfxSource { get; }
	AudioSource LoopSource { get; }
	AudioClip WalkSound { get; }
	AudioClip NormalJumpSound { get; }
	AudioClip FloatingJumpSound { get; }
	AudioClip HardLandSound { get; }
	float JumpSfxVolume { get; }
	ParticleSystem LandDustParticle { get; }
	float MinFallDistanceForImpulse { get; }
}

/// <summary>
/// 플레이어가 움직일 때의 소리와 착지 연출. PlayerLogic에서 "느낌"을 담당하는 부분만 떼어 냈다.
/// - 걷기 반복음(밟고 있을 때만), 점프음, 하드 랜딩음
/// - 추락 거리를 재서 높이 떨어졌을 때만 먼지 파티클과 카메라 진동
/// 이동, 점프 같은 물리는 PlayerLogic가 정하고, 여기는 그 결과를 소리와 화면 효과로만 바꾼다.
/// </summary>
public sealed class PlayerFeedback
{
	private const float HardLandCooldown = 0.2f;
	private const float DefaultSfxVolume = 0.6f;

	private readonly IPlayerFeedbackSettings _settings;
	private readonly Collider2D _collider;
	private readonly CinemachineImpulseSource _impulseSource;

	private float _hardLandCooldownTimer;
	private float _peakY; // 공중에서 도달한 가장 높은(또는 가장 낮은) Y 지점

	public PlayerFeedback(IPlayerFeedbackSettings settings, Collider2D playerCollider, CinemachineImpulseSource impulseSource)
	{
		_settings = settings;
		_collider = playerCollider;
		_impulseSource = impulseSource;

		if (_settings.SfxSource != null)
		{
			_settings.SfxSource.volume = DefaultSfxVolume;
		}
	}

	/// <summary>추락 거리 계산의 기준 높이를 처음 정한다(생성 직후의 위치).</summary>
	public void ResetFallTracking(float y)
	{
		_peakY = y;
	}

	/// <summary>FixedUpdate마다 부른다. 하드 랜딩 재생 간격 타이머를 줄인다.</summary>
	public void Tick(float fixedDeltaTime)
	{
		if (_hardLandCooldownTimer > 0f)
		{
			_hardLandCooldownTimer -= fixedDeltaTime;
		}
	}

	/// <summary>
	/// 공중에서 가장 높이(또는 낮게) 간 지점을 갱신하고, 착지하는 순간 추락 거리에 따라 연출을 재생한다.
	/// gravityDirection은 1(아래로 떨어짐) 또는 -1(뒤집힌 중력).
	/// </summary>
	public void TrackFall(bool isGrounded, bool wasGrounded, float y, float gravityDirection)
	{
		if (!isGrounded)
		{
			// 중력 방향에 따라 가장 높은(뒤집힌 중력이면 가장 낮은) 지점을 갱신
			_peakY = gravityDirection == 1f ? Mathf.Max(_peakY, y) : Mathf.Min(_peakY, y);
			return;
		}

		// 착지하는 순간
		if (!wasGrounded)
		{
			float fallDistance = Mathf.Abs(y - _peakY);
			if (fallDistance >= _settings.MinFallDistanceForImpulse && _hardLandCooldownTimer <= 0f)
			{
				PlayHardLanding(gravityDirection);
				_hardLandCooldownTimer = HardLandCooldown;
			}
		}

		// 땅에 서 있는 동안은 현재 위치를 피크 지점으로 초기화
		_peakY = y;
	}

	/// <summary>점프음. 부유 상태(구멍으로 색이 돌아온 동안)면 부유 점프음을 쓴다.</summary>
	public void PlayJump(bool isFloating)
	{
		PlaySfx(isFloating ? _settings.FloatingJumpSound : _settings.NormalJumpSound, _settings.JumpSfxVolume);
	}

	/// <summary>걷기 반복음을 켜고 끈다. 바닥에서 움직이는 동안(shouldPlay)만 재생한다.</summary>
	public void UpdateWalkLoop(bool shouldPlay)
	{
		AudioSource loop = _settings.LoopSource;
		if (loop == null)
		{
			return;
		}

		if (shouldPlay)
		{
			if (!loop.isPlaying)
			{
				loop.clip = _settings.WalkSound;
				loop.loop = true;
				loop.Play();
			}
		}
		else if (loop.isPlaying)
		{
			loop.Stop();
		}
	}

	public void StopWalkLoop()
	{
		AudioSource loop = _settings.LoopSource;
		if (loop != null && loop.isPlaying)
		{
			loop.Stop();
		}
	}

	/// <summary>반복음의 볼륨을 SFX 전체 볼륨(SfxManager)에 맞춘다. SfxManager가 없으면 1.</summary>
	public void UpdateLoopVolume()
	{
		AudioSource loop = _settings.LoopSource;
		if (loop == null)
		{
			return;
		}

		loop.volume = SfxManager.Instance != null ? SfxManager.Instance.MasterVolume : 1f;
	}

	private void PlayHardLanding(float gravityDirection)
	{
		ParticleSystem dust = _settings.LandDustParticle;
		if (dust != null)
		{
			dust.transform.position = _collider.bounds.center;
			float rotZ = gravityDirection == -1f ? 180f : 0f;
			dust.transform.rotation = Quaternion.Euler(0, 0, rotZ);
			dust.Play();
		}

		if (_impulseSource != null)
		{
			_impulseSource.GenerateImpulse();
		}

		PlaySfx(_settings.HardLandSound);
	}

	private void PlaySfx(AudioClip clip, float volume = 1f)
	{
		if (clip == null)
		{
			return;
		}

		// SfxManager가 있으면 우선 사용하고, 없으면 플레이어의 AudioSource로 재생한다.
		if (SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, volume);
		}
		else if (_settings.SfxSource != null)
		{
			_settings.SfxSource.PlayOneShot(clip);
		}
	}
}
