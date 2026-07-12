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

	[Header("Volumes")]
	public float _volume = 0.5f;
	[Range(0f, 1f)][SerializeField] private float menuVolume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch1Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch2Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch3Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float endingInnerWorldVolume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float endingRealityVolume = 0.8f;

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

	[Header("회색 / 채색 상태 BGM 효과")]
	[Tooltip("켜두면 내면세계가 회색 상태일 때 BGM의 피치와 고역을 낮춰 다운된 느낌으로 만듭니다.")]
	[SerializeField] private bool enableInnerWorldMoodEffect = true;

	[Tooltip("회색 상태에서의 BGM 피치입니다. 1보다 낮을수록 살짝 느리고 처진 느낌이 납니다.")]
	[SerializeField, Range(0.8f, 1f)] private float greyscalePitch = 0.94f;

	[Tooltip("채색 상태에서의 BGM 피치입니다. 보통 1로 둡니다.")]
	[SerializeField, Range(0.8f, 1.2f)] private float fullColorPitch = 1f;

	[Tooltip("회색 상태에서 남길 고역의 범위입니다. 낮을수록 먹먹하게 들립니다.")]
	[SerializeField, Range(500f, 22000f)] private float greyscaleLowPassCutoff = 1800f;

	[Tooltip("채색 상태에서의 고역 범위입니다. 보통 22000에 가깝게 둡니다.")]
	[SerializeField, Range(500f, 22000f)] private float fullColorLowPassCutoff = 22000f;

	[Tooltip("회색/채색 상태가 바뀔 때 BGM 효과가 전환되는 시간입니다.")]
	[SerializeField] private float moodEffectTransitionDuration = 1.2f;

	[SerializeField] private AudioSource bgmSource;
	private AudioSource _fadeSource;
	private AudioLowPassFilter _lowPassFilter;
	private Coroutine _fadeRoutine;
	private float _currentMoodColorAmount = 1f;
	private Transform _playerTransform;

	private void Awake()
	{
		if (Instance != null) { Destroy(gameObject); return; }
		Instance = this;
		if (transform.parent == null)
		{
			DontDestroyOnLoad(gameObject);
		}

		if (bgmSource == null) bgmSource = GetComponent<AudioSource>();
		bgmSource.loop = true;
		bgmSource.playOnAwake = false;
		_fadeSource = CreateFadeSource();
		_lowPassFilter = GetComponent<AudioLowPassFilter>();
		if (_lowPassFilter == null)
		{
			_lowPassFilter = gameObject.AddComponent<AudioLowPassFilter>();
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
		_currentMoodColorAmount = GetTargetMoodColorAmount();
		ApplyBgmMoodEffect();
		ApplyBgmForScene(SceneManager.GetActiveScene().name);
	}

	private void LateUpdate()
	{
		UpdateBgmMoodEffect();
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

	private void PlayIfDifferent(AudioClip clip, float volume)
	{
		if (clip == null || bgmSource == null) return;

		if (bgmSource.clip == clip && bgmSource.isPlaying)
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

		if (bgmSource.clip == clip && bgmSource.isPlaying)
		{
			bgmSource.volume = volume * _volume;
			return;
		}

		if (fadeDuration > 0f && bgmSource.isPlaying)
		{
			CrossFadeTo(clip, volume, fadeDuration);
			return;
		}

		StopFadeRoutine();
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

		if (bgmSource.clip == clip && bgmSource.isPlaying)
		{
			bgmSource.volume = volume * _volume;
			return;
		}

		StopFadeRoutine();
		_fadeRoutine = StartCoroutine(CrossFadeRoutine(clip, volume, Mathf.Max(0f, fadeDuration)));
	}

	private IEnumerator CrossFadeRoutine(AudioClip nextClip, float nextVolume, float fadeDuration)
	{
		if (_fadeSource == null)
		{
			_fadeSource = CreateFadeSource();
		}

		AudioSource oldSource = bgmSource;
		AudioSource newSource = _fadeSource;

		newSource.clip = nextClip;
		newSource.loop = true;
		newSource.volume = 0f;
		newSource.Play();

		float oldStartVolume = oldSource.isPlaying ? oldSource.volume : 0f;
		float targetVolume = nextVolume * _volume;

		if (fadeDuration <= 0f)
		{
			oldSource.Stop();
			oldSource.clip = null;
			newSource.volume = targetVolume;
			SwapBgmSources();
			_fadeRoutine = null;
			yield break;
		}

		float timer = 0f;
		while (timer < fadeDuration)
		{
			timer += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(timer / fadeDuration);
			oldSource.volume = Mathf.Lerp(oldStartVolume, 0f, t);
			newSource.volume = Mathf.Lerp(0f, targetVolume, t);
			yield return null;
		}

		oldSource.Stop();
		oldSource.clip = null;
		newSource.volume = targetVolume;
		SwapBgmSources();
		_fadeRoutine = null;
	}

	private AudioSource CreateFadeSource()
	{
		AudioSource source = gameObject.AddComponent<AudioSource>();
		source.loop = true;
		source.playOnAwake = false;
		source.spatialBlend = 0f;
		return source;
	}

	private void UpdateBgmMoodEffect()
	{
		if (!enableInnerWorldMoodEffect)
		{
			_currentMoodColorAmount = 1f;
			ApplyBgmMoodEffect();
			return;
		}

		float target = GetTargetMoodColorAmount();
		float duration = Mathf.Max(0f, moodEffectTransitionDuration);
		if (duration <= 0f)
		{
			_currentMoodColorAmount = target;
		}
		else
		{
			_currentMoodColorAmount = Mathf.MoveTowards(
				_currentMoodColorAmount,
				target,
				Time.unscaledDeltaTime / duration
			);
		}

		ApplyBgmMoodEffect();
	}

	private float GetTargetMoodColorAmount()
	{
		if (WorldColorStateManager.Instance == null)
		{
			return 1f;
		}

		if (WorldColorStateManager.Instance.IsWorldFullyColorRestored)
		{
			return 1f;
		}

		Transform playerTransform = GetPlayerTransform();
		if (playerTransform != null && WorldColorStateManager.Instance.IsPlayerColorRestored(playerTransform.position))
		{
			return 1f;
		}

		return 0f;
	}

	private Transform GetPlayerTransform()
	{
		if (_playerTransform != null && _playerTransform.gameObject.activeInHierarchy)
		{
			return _playerTransform;
		}

		GameObject player = GameObject.FindGameObjectWithTag("Player");
		_playerTransform = player != null ? player.transform : null;
		return _playerTransform;
	}

	private void ApplyBgmMoodEffect()
	{
		float pitch = Mathf.Lerp(greyscalePitch, fullColorPitch, _currentMoodColorAmount);
		if (bgmSource != null)
		{
			bgmSource.pitch = pitch;
		}
		if (_fadeSource != null)
		{
			_fadeSource.pitch = pitch;
		}

		if (_lowPassFilter != null)
		{
			_lowPassFilter.cutoffFrequency = Mathf.Lerp(greyscaleLowPassCutoff, fullColorLowPassCutoff, _currentMoodColorAmount);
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
