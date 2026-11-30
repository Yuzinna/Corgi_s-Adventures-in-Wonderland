using UnityEngine;

/// <summary>
/// 소리 설정을 바꾸고 바로 들리게 한다(progress.md 3-85장). 값은 <see cref="GameSettings"/>에 두고, 파일에 쓰는 것은 부르는 쪽이
/// 창을 닫을 때 <see cref="GameSettings.Save"/>로 한다(슬라이더를 끄는 동안 매 프레임 쓰지 않게).
/// 배경음과 효과음 매니저는 Awake에서 같은 값을 읽으므로, 게임을 다시 켜도 그대로다.
/// </summary>
public static class GameAudioSettings
{
	// 첫 씬이 열리기 전에 전체 음량을 맞춘다(배경음이 Start에서 처음 나올 때부터 맞는 크기로).
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void ApplyOnStartup()
	{
		AudioListener.volume = GameSettings.Current.masterVolume;
	}

	public static float MasterVolume => GameSettings.Current.masterVolume;
	public static float BgmVolume => GameSettings.Current.bgmVolume;
	public static float SfxVolume => GameSettings.Current.sfxVolume;

	public static void SetMasterVolume(float volume)
	{
		GameSettings.Current.masterVolume = Mathf.Clamp01(volume);
		AudioListener.volume = GameSettings.Current.masterVolume;
	}

	public static void SetBgmVolume(float volume)
	{
		GameSettings.Current.bgmVolume = Mathf.Clamp01(volume);
		if (BgmManager.Instance != null)
		{
			BgmManager.Instance.SetMasterVolume(GameSettings.Current.bgmVolume);
		}
	}

	public static void SetSfxVolume(float volume)
	{
		GameSettings.Current.sfxVolume = Mathf.Clamp01(volume);
		if (SfxManager.Instance != null)
		{
			SfxManager.Instance.SetMasterVolume(GameSettings.Current.sfxVolume);
		}
	}
}
