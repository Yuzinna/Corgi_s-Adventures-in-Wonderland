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

	[Header("Volumes")]
	public float _volume = 0.5f;
	[Range(0f, 1f)][SerializeField] private float menuVolume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch1Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch2Volume = 0.8f;
	[Range(0f, 1f)][SerializeField] private float ch3Volume = 0.8f;

	[Header("Scene Rule")]
	[Tooltip("이 접두사로 시작하는 씬은 전부 게임맵으로 취급")]
	[SerializeField] private string mapScenePrefix = "map";

	// 💡 [추가] 유저님이 만드신 로딩 씬의 이름을 여기에 적어줍니다.
	[Tooltip("브금 변경을 무시할 로딩 씬의 정확한 이름")]
	[SerializeField] private string loadingSceneName = "LoadingScene";

	[SerializeField] private AudioSource bgmSource;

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

		bgmSource.clip = clip;
		bgmSource.volume = volume * _volume;
		bgmSource.Play();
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
}
