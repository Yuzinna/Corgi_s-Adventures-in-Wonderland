using System;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// JSON 세이브 파일 입출력. 경로는 persistentDataPath/save_{slot}.json(에디터는 그 아래 Editor 폴더, <see cref="RootDirectory"/>).
/// 저장은 임시 파일에 먼저 쓴 뒤 교체하므로, 쓰는 도중 게임이 꺼져도 기존 세이브가 깨지지 않는다.
/// 교체 직전 파일은 .bak으로 남기고, 메인 파일을 읽지 못하면 .bak을 대신 읽는다.
/// </summary>
public static class SaveSystem
{
	public const int DefaultSlot = 1;

	private const string TempExtension = ".tmp";
	private const string BackupExtension = ".bak";

	private static string _rootDirectoryOverride;

	/// <summary>
	/// 저장 폴더(세이브와 설정 파일). 빌드한 게임은 persistentDataPath, 에디터는 그 아래 Editor 폴더다:
	/// 같은 PC에서 빌드한 게임이 에디터에서 하던 진행을 이어받지 않게 한다(progress.md 3-99장).
	/// 테스트에서 임시 폴더로 바꿀 수 있고, null을 대입하면 기본값으로 돌아간다.
	/// </summary>
	public static string RootDirectory
	{
		get => _rootDirectoryOverride ?? DefaultRootDirectory;
		set => _rootDirectoryOverride = value;
	}

	private static string DefaultRootDirectory
	{
		get
		{
#if UNITY_EDITOR
			string editorRoot = Path.Combine(Application.persistentDataPath, EditorFolderName);
			MoveSharedSavesToEditorFolder(editorRoot);
			return editorRoot;
#else
			return Application.persistentDataPath;
#endif
		}
	}

#if UNITY_EDITOR
	/// <summary>에디터의 저장 폴더 이름(persistentDataPath 아래).</summary>
	public const string EditorFolderName = "Editor";

	private static bool s_editorFolderChecked;

	/// <summary>
	/// 에디터 폴더를 두기 전(2026-12-03)에는 에디터와 빌드한 게임이 같은 폴더를 썼다. 에디터 폴더가 처음 생길 때
	/// 그 세이브(save_*.json, .bak)를 옮기고(빌드한 게임은 새 게임으로 시작한다) 설정 파일은 복사한다(양쪽이 같은 설정으로 시작).
	/// </summary>
	private static void MoveSharedSavesToEditorFolder(string editorRoot)
	{
		if (s_editorFolderChecked)
		{
			return;
		}

		s_editorFolderChecked = true;
		try
		{
			if (Directory.Exists(editorRoot))
			{
				return;
			}

			Directory.CreateDirectory(editorRoot);
			string shared = Application.persistentDataPath;
			int moved = 0;
			foreach (string file in Directory.GetFiles(shared, "save_*.json*"))
			{
				File.Move(file, Path.Combine(editorRoot, Path.GetFileName(file)));
				moved++;
			}

			string settings = Path.Combine(shared, GameSettings.FileName);
			if (File.Exists(settings))
			{
				File.Copy(settings, Path.Combine(editorRoot, GameSettings.FileName));
			}

			Debug.Log($"[SaveSystem] 에디터 세이브를 {editorRoot}로 옮겼습니다(세이브 파일 {moved}개, 설정은 복사). 빌드한 게임은 {shared}를 씁니다.");
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[SaveSystem] 에디터 저장 폴더를 준비하지 못했습니다: {e.Message}");
		}
	}
#endif

	public static string GetPath(int slot = DefaultSlot)
	{
		return Path.Combine(RootDirectory, $"save_{slot}.json");
	}

	/// <summary>읽을 수 있는 세이브(메인 또는 .bak)가 있는지가 아니라, 파일이 존재하는지만 본다.</summary>
	public static bool Exists(int slot = DefaultSlot)
	{
		string path = GetPath(slot);
		return File.Exists(path) || File.Exists(path + BackupExtension);
	}

	public static bool Save(SaveData data, int slot = DefaultSlot)
	{
		if (data == null)
		{
			Debug.LogError("[SaveSystem] Save failed: data is null.");
			return false;
		}

		string path = GetPath(slot);
		string tempPath = path + TempExtension;

		try
		{
			Directory.CreateDirectory(RootDirectory);

			data.version = SaveData.CurrentVersion;
			string json = JsonUtility.ToJson(data, true);
			File.WriteAllText(tempPath, json, new UTF8Encoding(false));

			if (File.Exists(path))
			{
				File.Replace(tempPath, path, path + BackupExtension);
			}
			else
			{
				File.Move(tempPath, path);
			}

			return true;
		}
		catch (Exception e)
		{
			Debug.LogError($"[SaveSystem] Save failed ({path}): {e.Message}");
			TryDelete(tempPath);
			return false;
		}
	}

	/// <summary>
	/// 세이브를 읽는다. 파일이 없거나 깨졌으면 false.
	/// 이 빌드보다 새 버전의 파일은 읽지 않는다(옛 코드가 새 데이터를 망가뜨리는 것을 막는다).
	/// </summary>
	public static bool TryLoad(out SaveData data, int slot = DefaultSlot)
	{
		string path = GetPath(slot);

		if (TryReadFile(path, out data, out bool tooNew))
		{
			return true;
		}

		if (tooNew)
		{
			return false;
		}

		return TryReadFile(path + BackupExtension, out data, out _);
	}

	public static void Delete(int slot = DefaultSlot)
	{
		string path = GetPath(slot);
		TryDelete(path);
		TryDelete(path + BackupExtension);
		TryDelete(path + TempExtension);
	}

	private static bool TryReadFile(string path, out SaveData data, out bool tooNew)
	{
		data = null;
		tooNew = false;

		if (!File.Exists(path))
		{
			return false;
		}

		try
		{
			string json = File.ReadAllText(path, Encoding.UTF8);
			SaveData parsed = JsonUtility.FromJson<SaveData>(json);
			if (parsed == null)
			{
				Debug.LogWarning($"[SaveSystem] Empty save file: {path}");
				return false;
			}

			if (parsed.version > SaveData.CurrentVersion)
			{
				Debug.LogWarning($"[SaveSystem] Save version {parsed.version} is newer than supported {SaveData.CurrentVersion}: {path}");
				tooNew = true;
				return false;
			}

			Normalize(parsed);
			data = parsed;
			return true;
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[SaveSystem] Could not read save ({path}): {e.Message}");
			return false;
		}
	}

	/// <summary>손으로 고친 파일 등에서 목록이 빠져 있어도 null 참조가 나지 않게 한다.</summary>
	private static void Normalize(SaveData data)
	{
		if (data.flags == null) data.flags = new System.Collections.Generic.List<string>();
		if (data.counters == null) data.counters = new System.Collections.Generic.List<IntFlag>();
		if (data.abilities == null) data.abilities = new System.Collections.Generic.List<string>();
		if (data.inventory == null) data.inventory = new System.Collections.Generic.List<ItemStack>();
		if (data.visitedRooms == null) data.visitedRooms = new System.Collections.Generic.List<string>();
	}

	private static void TryDelete(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[SaveSystem] Could not delete {path}: {e.Message}");
		}
	}
}
