using UnityEngine;

/// <summary>
/// 메인 메뉴의 고르기 소리와 결정 소리(progress.md 3-85장). <see cref="TitleMenu"/>가 시작할 때 소리를 넣고, 효과음 매니저로 낸다(효과음 음량을 따른다).
/// 메뉴가 열리며 첫 칸을 저절로 고를 때 소리가 나지 않게 잠깐 막을 수 있다.
/// </summary>
public static class TitleSounds
{
	private static AudioClip _move;
	private static AudioClip _confirm;
	private static float _moveVolume = 0.6f;
	private static float _confirmVolume = 0.8f;
	private static float _quietUntil;

	public static void Configure(AudioClip move, float moveVolume, AudioClip confirm, float confirmVolume)
	{
		_move = move;
		_confirm = confirm;
		_moveVolume = moveVolume;
		_confirmVolume = confirmVolume;
	}

	/// <summary>seconds 동안 소리를 내지 않는다(저절로 고를 때).</summary>
	public static void Quiet(float seconds)
	{
		_quietUntil = Time.unscaledTime + seconds;
	}

	public static void PlayMove()
	{
		Play(_move, _moveVolume);
	}

	public static void PlayConfirm()
	{
		Play(_confirm, _confirmVolume);
	}

	private static void Play(AudioClip clip, float volume)
	{
		if (clip == null || Time.unscaledTime < _quietUntil || SfxManager.Instance == null)
		{
			return;
		}

		SfxManager.Instance.PlaySfx(clip, volume);
	}
}
