using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 게임 설정 한 벌(소리, 키). 진행(세이브 슬롯)과 따로 저장해서 새 게임을 해도 그대로다.
/// 필드를 더하면 기본값을 꼭 넣는다(옛 파일에 없는 필드는 기본값으로 읽힌다).
/// </summary>
[Serializable]
public class GameSettingsData
{
	public const int CurrentVersion = 1;

	public int version = CurrentVersion;

	/// <summary>전체 음량(AudioListener.volume). 0~1.</summary>
	public float masterVolume = 1f;

	/// <summary>배경음(BgmManager의 전체 음량). 0~1. 기본값은 Init 프리팹의 BGMManager와 같다.</summary>
	public float bgmVolume = 0.5f;

	/// <summary>효과음(SfxManager의 전체 음량). 0~1. 기본값은 Init 프리팹의 SFXManager와 같다.</summary>
	public float sfxVolume = 0.5f;

	/// <summary>바꾼 키. InputActionAsset.SaveBindingOverridesAsJson()의 결과이고 비어 있으면 기본 키다.</summary>
	public string bindingOverrides = string.Empty;

	/// <summary>손으로 고친 파일 등에서 범위를 벗어난 값을 바로잡는다.</summary>
	public void Clamp()
	{
		masterVolume = Clamp01OrDefault(masterVolume, 1f);
		bgmVolume = Clamp01OrDefault(bgmVolume, 0.5f);
		sfxVolume = Clamp01OrDefault(sfxVolume, 0.5f);
		if (bindingOverrides == null)
		{
			bindingOverrides = string.Empty;
		}
	}

	private static float Clamp01OrDefault(float value, float fallback)
	{
		return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);
	}
}

/// <summary>
/// 게임 설정 파일(persistentDataPath/settings.json, 세이브와 같은 폴더) 입출력. 메인 메뉴의 설정 창과 일시정지 메뉴가 쓴다(progress.md 3-85장).
/// PlayerPrefs는 쓰지 않는다(CLAUDE.md 5장). 저장은 SaveSystem처럼 임시 파일에 먼저 쓴 뒤 바꿔 넣는다.
/// 파일이 없거나 깨졌으면 기본값으로 시작한다(설정을 잃어도 진행에는 영향이 없다).
/// </summary>
public static class GameSettings
{
	public const string FileName = "settings.json";

	private const string TempExtension = ".tmp";

	private static GameSettingsData _current;

	/// <summary>지금 설정. 처음 읽을 때 파일에서 불러온다. 값을 바꾼 뒤 <see cref="Save"/>로 쓴다.</summary>
	public static GameSettingsData Current
	{
		get
		{
			if (_current == null)
			{
				_current = LoadFromDisk();
			}

			return _current;
		}
	}

	public static string GetPath()
	{
		return Path.Combine(SaveSystem.RootDirectory, FileName);
	}

	// 에디터에서 도메인 리로드를 꺼도 플레이를 시작할 때마다 파일에서 다시 읽는다.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetOnPlayStart()
	{
		_current = null;
	}

	/// <summary>메모리의 설정을 버리고 다음 접근 때 파일에서 다시 읽게 한다(테스트, 저장 폴더를 바꾼 뒤).</summary>
	public static void Reload()
	{
		_current = null;
	}

	public static bool Save()
	{
		GameSettingsData data = Current;
		data.version = GameSettingsData.CurrentVersion;
		data.Clamp();

		string path = GetPath();
		string tempPath = path + TempExtension;

		try
		{
			Directory.CreateDirectory(SaveSystem.RootDirectory);
			File.WriteAllText(tempPath, JsonUtility.ToJson(data, true), new UTF8Encoding(false));

			if (File.Exists(path))
			{
				File.Replace(tempPath, path, null);
			}
			else
			{
				File.Move(tempPath, path);
			}

			return true;
		}
		catch (Exception e)
		{
			Debug.LogError($"[GameSettings] Save failed ({path}): {e.Message}");
			try
			{
				if (File.Exists(tempPath))
				{
					File.Delete(tempPath);
				}
			}
			catch (Exception)
			{
				// 임시 파일을 못 지워도 다음 저장이 덮어쓴다.
			}

			return false;
		}
	}

	private static GameSettingsData LoadFromDisk()
	{
		string path = GetPath();
		if (!File.Exists(path))
		{
			return new GameSettingsData();
		}

		try
		{
			GameSettingsData data = JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(path, Encoding.UTF8));
			if (data == null)
			{
				return new GameSettingsData();
			}

			data.Clamp();
			return data;
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[GameSettings] Could not read settings ({path}), using defaults: {e.Message}");
			return new GameSettingsData();
		}
	}
}
