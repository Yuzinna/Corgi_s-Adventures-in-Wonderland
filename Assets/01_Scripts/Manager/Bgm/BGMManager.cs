using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BgmManager : MonoBehaviour
{
	public static BgmManager Instance { get; private set; }

	[Header("BGM Clips")]
	[SerializeField] private AudioClip menuBgm;
	[SerializeField] private AudioClip chapter1Bgm;
	[SerializeField] private AudioClip chapter2Bgm;
	[SerializeField] private AudioClip chapter3Bgm;
	[SerializeField] private AudioClip endingInnerWorldBgm;
	[SerializeField] private AudioClip endingRealityBgm;

	[Tooltip("허브(RoomInfo.area = Hub) 전용 곡. 비우면 메뉴 곡(progress.md 3-97장).")]
	[SerializeField] private AudioClip hubBgm;

	[Header("Volumes")]
	public float _volume = 0.5f;
	[Range(0f, 1f)][SerializeField] private float menuVolume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch1Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch2Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch3Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float endingInnerWorldVolume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float endingRealityVolume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float hubVolume = 0.8f;

	[Header("Scene Rule")]
	[Tooltip("이 접두사로 시작하는 씬은 전부 게임맵으로 취급")]
	[SerializeField] private string mapScenePrefix = "map";

	// 💡 [추가] 유저님이 만드신 로딩 씬의 이름을 여기에 적어줍니다.
	[Tooltip("브금 변경을 무시할 로딩 씬의 정확한 이름")]
	[SerializeField] private string loadingSceneName = "LoadingScene";

	[Tooltip("첫 번째 엔딩씬, 즉 심상세계 엔딩 씬 이름")]
	[SerializeField] private string endingInnerWorldSceneName = "Ending1";

	[Tooltip("두 번째 엔딩씬, 즉 현실세계 엔딩 씬 이름")]
	[SerializeField] private string endingRealitySceneName = "EndingReality";

	[SerializeField] private AudioSource bgmSource;
	private AudioSource _fadeSource;
	private AudioLowPassFilter _lowPassFilter;
	private Coroutine _fadeRoutine;

	private void Awake()
	{
		if (Instance != null) { Destroy(gameObject); return; }
		Instance = this;
		if (transform.parent == null)
		{
			DontDestroyOnLoad(gameObject);
		}

		// 배경음 음량은 설정 파일(메인 메뉴 설정 창, 일시정지 메뉴)에서 가져온다. 기본값은 이 프리팹의 값과 같은 0.5다.
		_volume = GameSettings.Current.bgmVolume;

		if (bgmSource == null) bgmSource = GetComponent<AudioSource>();
		bgmSource.loop = true;
		bgmSource.playOnAwake = false;
		_fadeSource = CreateFadeSource();
		_lowPassFilter = GetComponent<AudioLowPassFilter>();
		if (_lowPassFilter != null)
		{
			_lowPassFilter.enabled = false;
		}
	}

	private void OnEnable()
	{
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
	}

	private void Start()
	{
		ApplyBgmMoodEffect();
		ApplyBgmForScene(SceneManager.GetActiveScene().name);
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		// ====================================================================
		// 💡 [핵심 수정] 현재 로드된 씬이 '로딩 씬'이라면 아무것도 하지 않고 함수를 종료합니다.
		// 이렇게 하면 로딩 창이 떠도 이전 맵에서 나오던 브금이 끊기지 않고 그대로 유지됩니다.
		// ====================================================================
		if (scene.name == loadingSceneName) return;

		ApplyBgmForScene(scene.name);
	}

	private void ApplyBgmForScene(string sceneName)
	{
		AudioClip targetClip;
		float targetVol;

		GetBgmAndVolumeForScene(sceneName, out targetClip, out targetVol);
		PlayIfDifferent(targetClip, targetVol);
	}

	private void GetBgmAndVolumeForScene(string sceneName, out AudioClip clip, out float volume)
	{
		clip = menuBgm;
		volume = menuVolume;

		if (sceneName == endingInnerWorldSceneName)
		{
			clip = endingInnerWorldBgm;
			volume = endingInnerWorldVolume;
			return;
		}

		if (sceneName == endingRealitySceneName)
		{
			clip = endingRealityBgm;
			volume = endingRealityVolume;
			return;
		}

		// 탐험형 방: 씬 이름 대신 방의 RoomInfo.area로 고른다. RoomInfo가 없는 기존 맵은 아래 이름 규칙을 그대로 쓴다.
		if (TryGetAreaBgm(sceneName, out clip, out volume))
		{
			return;
		}

		clip = menuBgm;
		volume = menuVolume;

		if (sceneName.StartsWith(mapScenePrefix))
		{
			string remaining = sceneName.Substring(mapScenePrefix.Length);

			if (remaining.StartsWith("1"))
			{
				clip = chapter1Bgm;
				volume = ch1Volume;
			}
			else if (remaining.StartsWith("2"))
			{
				clip = chapter2Bgm;
				volume = ch2Volume;
			}
			else if (remaining.StartsWith("3"))
			{
				clip = chapter3Bgm;
				volume = ch3Volume;
			}
		}
	}

	/// <summary>
	/// 활성 씬에 RoomInfo가 있고 그 지역의 BGM이 정해져 있으면 true.
	/// 초원/동굴/분홍 산맥은 챕터 1/2/3 BGM, 허브는 허브 BGM(비우면 메뉴 BGM)을 쓴다. 최종 지역, 지역 없음은 전용 BGM이 생길 때까지 false(메뉴 BGM).
	/// 다른 씬(추가 로드, 다음 씬 미리보기)은 RoomInfo로 알 수 없으므로 활성 씬일 때만 본다.
	/// </summary>
	private bool TryGetAreaBgm(string sceneName, out AudioClip clip, out float volume)
	{
		clip = null;
		volume = 0f;

		if (sceneName != SceneManager.GetActiveScene().name)
		{
			return false;
		}

		RoomInfo room = RoomInfo.Current;
		if (room == null)
		{
			return false;
		}

		switch (room.Area)
		{
			case RoomArea.Meadow:
				clip = chapter1Bgm;
				volume = ch1Volume;
				return clip != null;
			case RoomArea.Cave:
				clip = chapter2Bgm;
				volume = ch2Volume;
				return clip != null;
			case RoomArea.PinkMountain:
				clip = chapter3Bgm;
				volume = ch3Volume;
				return clip != null;
			case RoomArea.Hub:
				clip = hubBgm;
				volume = hubVolume;
				return clip != null;
			default:
				return false;
		}
	}

	private void PlayIfDifferent(AudioClip clip, float volume)
	{
		if (clip == null || bgmSource == null) return;

		// 크로스페이드 도중에는 bgmSource가 페이드 아웃 중인 옛 곡일 수 있다. 같은 곡이어도 CrossFadeTo가 판단하게 한다.
		if (_fadeRoutine == null && bgmSource.clip == clip && bgmSource.isPlaying)
		{
			bgmSource.volume = volume * _volume;
			return;
		}

		if (bgmSource.isPlaying)
		{
			CrossFadeTo(clip, volume, 1.5f);
			return;
		}

		bgmSource.clip = clip;
		bgmSource.volume = volume * _volume;
		bgmSource.Play();
	}

	public void PlayTemporaryBgm(AudioClip clip, float volume = 0.8f, float fadeDuration = 0f)
	{
		if (clip == null || bgmSource == null)
		{
			return;
		}

		if (_fadeRoutine == null && bgmSource.clip == clip && bgmSource.isPlaying)
		{
			bgmSource.volume = volume * _volume;
			return;
		}

		if (fadeDuration > 0f && bgmSource.isPlaying)
		{
			CrossFadeTo(clip, volume, fadeDuration);
			return;
		}

		CancelCrossFade();
		if (bgmSource.clip == clip && bgmSource.isPlaying)
		{
			bgmSource.volume = volume * _volume;
			return;
		}

		bgmSource.clip = clip;
		bgmSource.loop = true;
		bgmSource.volume = volume * _volume;
		bgmSource.Play();
	}

	public void CrossFadeToSceneBgm(string sceneName, float fadeDuration = 1.5f)
	{
		AudioClip targetClip;
		float targetVol;
		GetBgmAndVolumeForScene(sceneName, out targetClip, out targetVol);
		CrossFadeTo(targetClip, targetVol, fadeDuration);
	}

	private void CrossFadeTo(AudioClip clip, float volume, float fadeDuration)
	{
		if (clip == null || bgmSource == null)
		{
			return;
		}

		if (_fadeSource == null)
		{
			_fadeSource = CreateFadeSource();
		}

		fadeDuration = Mathf.Max(0f, fadeDuration);
		bool fading = _fadeRoutine != null;

		if (!fading && bgmSource.clip == clip && bgmSource.isPlaying)
		{
			bgmSource.volume = volume * _volume;
			return;
		}

		if (fading && _fadeSource.clip == clip && _fadeSource.isPlaying)
		{
			// 이미 이 곡으로 넘어가는 중이다. 다시 시작하면 곡이 처음부터 재생된다.
			return;
		}

		StopFadeRoutine();

		if (fading && bgmSource.clip == clip && bgmSource.isPlaying)
		{
			// 다른 곡으로 넘어가는 도중에 원래 곡으로 되돌아왔다.
			// bgmSource는 페이드 아웃 중인 원래 곡이므로 다시 틀지 않고 지금 음량에서 되살리고, 넘어오던 곡을 내린다.
			_fadeRoutine = StartCoroutine(CrossFadeRoutine(_fadeSource, bgmSource, null, volume, fadeDuration));
			return;
		}

		_fadeRoutine = StartCoroutine(CrossFadeRoutine(bgmSource, _fadeSource, clip, volume, fadeDuration));
	}

	/// <summary>
	/// from을 내리고 to를 올린다. startClip이 있으면 to에 그 곡을 처음부터 튼다(없으면 to는 이미 재생 중이고 지금 음량에서 올라간다).
	/// 끝나면 to가 bgmSource가 된다.
	/// </summary>
	private IEnumerator CrossFadeRoutine(AudioSource from, AudioSource to, AudioClip startClip, float toVolume, float fadeDuration)
	{
		if (startClip != null)
		{
			to.clip = startClip;
			to.loop = true;
			to.volume = 0f;
			to.Play();
		}

		float fromStartVolume = from.isPlaying ? from.volume : 0f;
		float toStartVolume = to.volume;
		float targetVolume = toVolume * _volume;

		float timer = 0f;
		while (timer < fadeDuration)
		{
			timer += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(timer / fadeDuration);
			from.volume = Mathf.Lerp(fromStartVolume, 0f, t);
			to.volume = Mathf.Lerp(toStartVolume, targetVolume, t);
			yield return null;
		}

		from.Stop();
		from.clip = null;
		to.volume = targetVolume;
		if (to != bgmSource)
		{
			SwapBgmSources();
		}

		_fadeRoutine = null;
	}

	private AudioSource CreateFadeSource()
	{
		AudioSource source = gameObject.AddComponent<AudioSource>();
		source.loop = true;
		source.playOnAwake = false;
		source.spatialBlend = 0f;
		// 크로스페이드 중 새로 생성되는 소스도 기본 BGM 소스와 같은
		// Audio Mixer 그룹을 사용해야 전환 도중 음량이 달라지지 않습니다.
		source.outputAudioMixerGroup = bgmSource != null ? bgmSource.outputAudioMixerGroup : null;
		return source;
	}

	private void ApplyBgmMoodEffect()
	{
		if (bgmSource != null)
		{
			bgmSource.pitch = 1f;
		}
		if (_fadeSource != null)
		{
			_fadeSource.pitch = 1f;
		}

		if (_lowPassFilter != null)
		{
			_lowPassFilter.cutoffFrequency = 22000f;
			_lowPassFilter.enabled = false;
		}
	}

	private void SwapBgmSources()
	{
		AudioSource oldMain = bgmSource;
		bgmSource = _fadeSource;
		_fadeSource = oldMain;
	}

	private void StopFadeRoutine()
	{
		if (_fadeRoutine != null)
		{
			StopCoroutine(_fadeRoutine);
			_fadeRoutine = null;
		}
	}

	/// <summary>진행 중인 크로스페이드를 멈추고, 넘어오던 곡(_fadeSource)도 끈다. bgmSource는 그대로 둔다.</summary>
	private void CancelCrossFade()
	{
		StopFadeRoutine();
		if (_fadeSource != null)
		{
			_fadeSource.Stop();
			_fadeSource.clip = null;
		}
	}

	public void SetMasterVolume(float sliderValue)
	{
		_volume = sliderValue;

		if (bgmSource != null && bgmSource.clip != null)
		{
			AudioClip currentClip;
			float baseVol;
			GetBgmAndVolumeForScene(SceneManager.GetActiveScene().name, out currentClip, out baseVol);
			bgmSource.volume = baseVol * _volume;
		}
	}

	/// <summary>
	/// 지금 곡을 seconds 동안 줄여 끈다(엔딩에서 화면이 검어질 때, ScreenFadeOutStep). 다음 곡은 PlayTemporaryBgm이나 씬을 불러올 때 평소처럼 정해진다.
	/// </summary>
	public void FadeOutBgm(float seconds)
	{
		if (bgmSource == null)
		{
			return;
		}

		CancelCrossFade();
		_fadeRoutine = StartCoroutine(FadeOutRoutine(Mathf.Max(0.01f, seconds)));
	}

	private IEnumerator FadeOutRoutine(float seconds)
	{
		float startVolume = bgmSource.volume;
		float timer = 0f;
		while (timer < seconds)
		{
			timer += Time.unscaledDeltaTime;
			bgmSource.volume = Mathf.Lerp(startVolume, 0f, Mathf.Clamp01(timer / seconds));
			yield return null;
		}

		bgmSource.Stop();
		bgmSource.clip = null;
		_fadeRoutine = null;
	}

	public void StopBgm()
	{
		if (bgmSource == null)
		{
			return;
		}

		StopFadeRoutine();
		if (_fadeSource != null)
		{
			_fadeSource.Stop();
			_fadeSource.clip = null;
		}

		bgmSource.Stop();
		bgmSource.clip = null;
	}
}
