#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StageValidator
{
	private const string WorldScenesFolder = "Assets/00_Scenes/World";
	private const string PlayerStartTag = "PlayerStart";

	// ------------------------------------------------------------------
	// 기존 스테이지(Last/ 맵) 검사. 탐험형 방에는 ClearDoor/SwitchLogic이 없을 수 있으므로 방은 아래 "방 검사"를 쓴다.
	// ------------------------------------------------------------------
	[MenuItem("Tools/Corgi/Validate Current Stage")]
	public static void ValidateCurrentStage()
	{
		int warnings = 0;

		if (UnityEngine.Object.FindFirstObjectByType<PlayerLogic>() == null)
		{
			Debug.LogWarning("[StageValidator] 현재 씬에 PlayerLogic이 없습니다.");
			warnings++;
		}

		if (UnityEngine.Object.FindFirstObjectByType<ClearDoor>() == null)
		{
			Debug.LogWarning("[StageValidator] 현재 씬에 ClearDoor가 없습니다.");
			warnings++;
		}

		if (UnityEngine.Object.FindFirstObjectByType<SwitchLogic>() == null)
		{
			Debug.LogWarning("[StageValidator] 현재 씬에 SwitchLogic이 없습니다.");
			warnings++;
		}

		if (warnings == 0)
		{
			Debug.Log("[StageValidator] 기본 체크 통과: 주요 오브젝트가 존재합니다.");
		}
		else
		{
			Debug.LogWarning($"[StageValidator] 기본 체크 완료: {warnings}개 경고가 있습니다.");
		}
	}

	// ------------------------------------------------------------------
	// 탐험형 방 검사: 문(RoomExit)이 가리키는 씬과 입구가 실제로 있는지, 방의 입구 ID가 올바른지.
	// ------------------------------------------------------------------
	public enum RoomIssueSeverity
	{
		Warning,
		Error,
	}

	public readonly struct RoomIssue
	{
		public readonly RoomIssueSeverity Severity;
		public readonly string ScenePath;
		public readonly string Message;

		public RoomIssue(RoomIssueSeverity severity, string scenePath, string message)
		{
			Severity = severity;
			ScenePath = scenePath;
			Message = message;
		}
	}

	[MenuItem("Tools/Corgi/Validate Current Room")]
	public static void ValidateCurrentRoom()
	{
		List<RoomIssue> issues = CollectRoomIssues(false, out int sceneCount);
		if (issues != null)
		{
			ReportRoomIssues("현재 방", issues, sceneCount);
		}
	}

	[MenuItem("Tools/Corgi/Validate All Rooms")]
	public static void ValidateAllRooms()
	{
		List<RoomIssue> issues = CollectRoomIssues(true, out int sceneCount);
		if (issues != null)
		{
			ReportRoomIssues("World 씬 전체", issues, sceneCount);

			// 플래그 오타와 켜는 곳 없는 조건도 한 번에 본다(경고만 남기고 표 파일은 쓰지 않는다. 표는 Tools/Corgi/Flags/Report).
			FlagReport.CheckAndLog(false);
		}
	}

	/// <summary>
	/// 방을 검사해 문제 목록을 돌려준다. allWorldScenes가 true면 Assets/00_Scenes/World 아래 모든 씬, false면 열려 있는 활성 씬 하나.
	/// 검사 대상이 아닌 씬(문이 가리키는 씬)은 확인하려고 잠깐 추가로 열었다가 닫는다(저장하지 않는다). 플레이 중에는 null.
	/// </summary>
	public static List<RoomIssue> CollectRoomIssues(bool allWorldScenes, out int sceneCount)
	{
		sceneCount = 0;
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			Debug.LogWarning("[StageValidator] 플레이 중에는 방 검사를 할 수 없습니다. 플레이를 끄고 다시 실행하세요.");
			return null;
		}

		var issues = new List<RoomIssue>();
		var catalog = new RoomCatalog();

		try
		{
			if (allWorldScenes)
			{
				string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { WorldScenesFolder });
				var paths = new List<string>(guids.Length);
				for (int i = 0; i < guids.Length; i++)
				{
					paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
				}

				paths.Sort(StringComparer.Ordinal);
				for (int i = 0; i < paths.Count; i++)
				{
					EditorUtility.DisplayProgressBar("방 검사", paths[i], (float)i / paths.Count);
					ValidateRoom(catalog.GetScanByPath(paths[i]), catalog, issues);
				}

				sceneCount = paths.Count;
			}
			else
			{
				Scene active = SceneManager.GetActiveScene();
				ValidateRoom(catalog.ScanLoaded(active), catalog, issues);
				sceneCount = 1;
			}
		}
		finally
		{
			EditorUtility.ClearProgressBar();
			catalog.CloseOpenedScenes();
		}

		return issues;
	}

	private static void ReportRoomIssues(string label, List<RoomIssue> issues, int sceneCount)
	{
		int errors = 0;
		int warnings = 0;

		for (int i = 0; i < issues.Count; i++)
		{
			RoomIssue issue = issues[i];
			UnityEngine.Object context = string.IsNullOrEmpty(issue.ScenePath)
				? null
				: AssetDatabase.LoadAssetAtPath<SceneAsset>(issue.ScenePath);
			string text = $"[StageValidator] {SceneLabel(issue.ScenePath)}: {issue.Message}";

			if (issue.Severity == RoomIssueSeverity.Error)
			{
				errors++;
				Debug.LogError(text, context);
			}
			else
			{
				warnings++;
				Debug.LogWarning(text, context);
			}
		}

		// 값을 읽으려고 다른 씬을 추가로 열었다 닫는다. 그때 URP가 "More than one global light" 경고를 내는 것은 정상이다.
		const string openNote = " (다른 씬을 확인하려고 추가로 열 때 \"More than one global light\" 경고가 뜨는 것은 정상입니다.)";
		if (errors == 0 && warnings == 0)
		{
			Debug.Log($"[StageValidator] {label} 검사 통과: 씬 {sceneCount}개에서 문제를 찾지 못했습니다.{openNote}");
		}
		else
		{
			Debug.Log($"[StageValidator] {label} 검사 완료: 씬 {sceneCount}개, 오류 {errors}개, 경고 {warnings}개.{openNote}");
		}
	}

	private static string SceneLabel(string scenePath)
	{
		return string.IsNullOrEmpty(scenePath) ? "(저장 안 된 씬)" : System.IO.Path.GetFileNameWithoutExtension(scenePath);
	}

	// 씬 하나를 검사한다. 이 씬의 출구가 가리키는 씬은 catalog에서 가져온다.
	private static void ValidateRoom(RoomScan scan, RoomCatalog catalog, List<RoomIssue> issues)
	{
		void Add(RoomIssueSeverity severity, string message)
		{
			issues.Add(new RoomIssue(severity, scan.Path, message));
		}

		// --- 씬 자체 ---
		if (scan.IsWorldScene)
		{
			if (!catalog.IsInBuild(scan.Name))
			{
				Add(RoomIssueSeverity.Warning, "World 씬인데 빌드 설정에 등록돼 있지 않거나 꺼져 있습니다. 다른 방의 문이 이 방으로 올 수 없습니다.");
			}

			if (!scan.HasRoomInfo)
			{
				Add(RoomIssueSeverity.Warning, "RoomInfo가 없습니다. 기존 맵처럼 동작해서 능력과 색 번짐이 금지되고 방 이름, BGM이 폴백을 씁니다.");
			}
		}

		if (!string.IsNullOrEmpty(scan.Name) && catalog.AssetPathsByName.TryGetValue(scan.Name, out List<string> sameName) && sameName.Count > 1)
		{
			Add(RoomIssueSeverity.Error, $"같은 이름의 씬이 {sameName.Count}개 있습니다({string.Join(", ", sameName)}). 씬 이름은 프로젝트 전체에서 중복되면 안 됩니다(LoadRoom이 이름으로 찾습니다).");
		}

		// --- 입구 ---
		var seenIds = new HashSet<string>();
		var reportedDuplicates = new HashSet<string>();
		for (int i = 0; i < scan.Entrances.Count; i++)
		{
			EntranceData entrance = scan.Entrances[i];
			if (string.IsNullOrEmpty(entrance.Id))
			{
				// 도착 지점으로 쓰지 않는 문(출구 전용)에도 입구가 딸려 올 수 있어서 오류까지는 아니다. 어디서도 이 입구를 찾지는 못한다.
				Add(RoomIssueSeverity.Warning, $"RoomEntrance '{entrance.Hierarchy}'의 Entrance Id가 비어 있습니다. 이 입구로는 올 수 없습니다(도착 지점으로 쓰지 않는다면 무시해도 됩니다).");
			}
			else if (!seenIds.Add(entrance.Id) && reportedDuplicates.Add(entrance.Id))
			{
				Add(RoomIssueSeverity.Error, $"입구 ID '{entrance.Id}'가 이 방에 둘 이상 있습니다. 한 방 안에서 유일해야 합니다(항상 먼저 찾은 쪽으로 갑니다).");
			}
		}

		if (scan.Entrances.Count == 0 && !scan.HasPlayerStart)
		{
			Add(RoomIssueSeverity.Error, $"플레이어가 나타날 자리가 없습니다. RoomEntrance도 '{PlayerStartTag}' 태그 오브젝트도 없습니다.");
		}

		// --- 출구 ---
		for (int i = 0; i < scan.Exits.Count; i++)
		{
			ValidateExit(scan, scan.Exits[i], catalog, Add);
		}
	}

	private static void ValidateExit(RoomScan scan, ExitData exit, RoomCatalog catalog, Action<RoomIssueSeverity, string> add)
	{
		string who = $"{exit.Kind} '{exit.Hierarchy}'";

		if (string.IsNullOrWhiteSpace(exit.TargetScene))
		{
			add(RoomIssueSeverity.Error, $"{who}: Target Scene이 비어 있습니다.");
			return;
		}

		if (!exit.IsTrigger)
		{
			add(RoomIssueSeverity.Warning, $"{who}: 콜라이더가 트리거가 아닙니다. 가장자리 통로는 닿아도 이동하지 않고, 문은 코기를 막을 수 있습니다.");
		}

		if (exit.Type == RoomExitType.Door && !exit.OnInteractableLayer)
		{
			add(RoomIssueSeverity.Warning, $"{who}: 문(Door)인데 레이어가 '{InteractableDefaults.LayerName}'가 아니라서 E를 눌러도 상호작용 대상으로 잡히지 않을 수 있습니다.");
		}

		if (!catalog.TryGetBuildPath(exit.TargetScene, out string targetPath))
		{
			if (catalog.AssetPathsByName.ContainsKey(exit.TargetScene))
			{
				add(RoomIssueSeverity.Error, $"{who}: 대상 씬 '{exit.TargetScene}'이 있지만 빌드 설정에 등록돼 있지 않거나 꺼져 있습니다. 이동하면 \"not in the build settings\" 오류가 납니다.");
			}
			else
			{
				add(RoomIssueSeverity.Error, $"{who}: '{exit.TargetScene}' 씬이 프로젝트에 없습니다(이름 오타나 아직 안 만든 방).");
			}

			return;
		}

		string expectedId = string.IsNullOrEmpty(exit.TargetEntranceId)
			? RoomEntrance.IdFromScene(scan.Name)
			: exit.TargetEntranceId;
		string idSource = string.IsNullOrEmpty(exit.TargetEntranceId) ? "(비워 둬서 from_{이 방 이름} 규칙)" : "(직접 적은 값)";

		RoomScan target = catalog.GetScanByPath(targetPath);
		int found = 0;
		bool foundActive = false;
		for (int i = 0; i < target.Entrances.Count; i++)
		{
			if (target.Entrances[i].Id != expectedId)
			{
				continue;
			}

			found++;
			foundActive |= target.Entrances[i].ActiveInHierarchy;
		}

		if (found == 0)
		{
			add(RoomIssueSeverity.Error, $"{who}: 대상 씬 '{exit.TargetScene}'에 입구 '{expectedId}' {idSource}가 없습니다. 도착하면 입구를 못 찾고 PlayerStart로 대체됩니다. 그 씬의 입구: {DescribeEntrances(target)}");
		}
		else if (!foundActive)
		{
			add(RoomIssueSeverity.Error, $"{who}: 대상 씬 '{exit.TargetScene}'의 입구 '{expectedId}'가 꺼진 오브젝트 아래에 있습니다. 꺼진 입구는 찾지 못해 PlayerStart로 대체됩니다.");
		}
	}

	private static string DescribeEntrances(RoomScan scan)
	{
		if (scan.Entrances.Count == 0)
		{
			return "(없음)";
		}

		var sb = new StringBuilder();
		for (int i = 0; i < scan.Entrances.Count; i++)
		{
			if (i > 0)
			{
				sb.Append(", ");
			}

			sb.Append(string.IsNullOrEmpty(scan.Entrances[i].Id) ? "(빈 ID)" : scan.Entrances[i].Id);
		}

		return sb.ToString();
	}

	// ------------------------------------------------------------------
	// 씬에서 검사에 필요한 값만 뽑아 둔 것(컴포넌트 참조를 들고 있지 않아서 씬을 닫아도 안전하다).
	// ------------------------------------------------------------------
	private struct EntranceData
	{
		public string Id;
		public bool ActiveInHierarchy;
		public string Hierarchy;
	}

	private struct ExitData
	{
		/// <summary>"RoomExit"(문, 가장자리 통로) 또는 "PuzzleRoomLink"(퍼즐 방의 보상 문). 메시지에 쓴다.</summary>
		public string Kind;
		public string Hierarchy;
		public string TargetScene;
		public string TargetEntranceId;
		public RoomExitType Type;
		public bool IsTrigger;
		public bool OnInteractableLayer;
	}

	private sealed class RoomScan
	{
		public string Name;
		public string Path;
		public bool HasRoomInfo;
		public bool HasPlayerStart;
		public readonly List<EntranceData> Entrances = new List<EntranceData>();
		public readonly List<ExitData> Exits = new List<ExitData>();

		public bool IsWorldScene => !string.IsNullOrEmpty(Path) && Path.StartsWith(WorldScenesFolder + "/", StringComparison.Ordinal);
	}

	private sealed class RoomCatalog
	{
		/// <summary>씬 이름 → 빌드 설정에 켜져 있는 씬의 경로.</summary>
		private readonly Dictionary<string, string> _buildPaths = new Dictionary<string, string>();

		/// <summary>씬 이름 → 프로젝트 안의 모든 씬 에셋 경로(이름이 겹치는지 보려고).</summary>
		public readonly Dictionary<string, List<string>> AssetPathsByName = new Dictionary<string, List<string>>();

		private readonly Dictionary<string, RoomScan> _scansByPath = new Dictionary<string, RoomScan>();
		private readonly List<Scene> _openedByUs = new List<Scene>();
		private readonly int _layerInteractable = LayerMask.NameToLayer(InteractableDefaults.LayerName);
		private readonly bool _hasPlayerStartTag = Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, PlayerStartTag) >= 0;

		public RoomCatalog()
		{
			EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
			for (int i = 0; i < scenes.Length; i++)
			{
				if (!scenes[i].enabled)
				{
					continue;
				}

				string name = System.IO.Path.GetFileNameWithoutExtension(scenes[i].path);
				if (!_buildPaths.ContainsKey(name))
				{
					_buildPaths.Add(name, scenes[i].path);
				}
			}

			string[] guids = AssetDatabase.FindAssets("t:Scene");
			for (int i = 0; i < guids.Length; i++)
			{
				string path = AssetDatabase.GUIDToAssetPath(guids[i]);
				if (!path.StartsWith("Assets/", StringComparison.Ordinal))
				{
					continue;
				}

				string name = System.IO.Path.GetFileNameWithoutExtension(path);
				if (!AssetPathsByName.TryGetValue(name, out List<string> list))
				{
					list = new List<string>();
					AssetPathsByName.Add(name, list);
				}

				list.Add(path);
			}
		}

		public bool IsInBuild(string sceneName)
		{
			return _buildPaths.ContainsKey(sceneName);
		}

		public bool TryGetBuildPath(string sceneName, out string path)
		{
			return _buildPaths.TryGetValue(sceneName, out path);
		}

		/// <summary>씬 파일을 검사한다. 이미 열려 있으면 열려 있는 것을(저장 안 한 변경 포함), 아니면 잠깐 추가로 열어서 본다.</summary>
		public RoomScan GetScanByPath(string path)
		{
			if (_scansByPath.TryGetValue(path, out RoomScan cached))
			{
				return cached;
			}

			Scene scene = SceneManager.GetSceneByPath(path);
			if (scene.isLoaded)
			{
				return ScanLoaded(scene);
			}

			// 값만 뽑고 바로 닫는다(여러 씬이 한꺼번에 열려 있으면 전역 조명 경고가 나고 메모리도 든다).
			scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
			_openedByUs.Add(scene);
			RoomScan scan = ScanLoaded(scene);
			EditorSceneManager.CloseScene(scene, true);
			_openedByUs.Remove(scene);
			return scan;
		}

		public RoomScan ScanLoaded(Scene scene)
		{
			if (!string.IsNullOrEmpty(scene.path) && _scansByPath.TryGetValue(scene.path, out RoomScan cached))
			{
				return cached;
			}

			var scan = new RoomScan { Name = scene.name, Path = scene.path };

			GameObject[] roots = scene.GetRootGameObjects();
			for (int r = 0; r < roots.Length; r++)
			{
				GameObject root = roots[r];

				if (root.GetComponentInChildren<RoomInfo>(true) != null)
				{
					scan.HasRoomInfo = true;
				}

				foreach (RoomEntrance entrance in root.GetComponentsInChildren<RoomEntrance>(true))
				{
					scan.Entrances.Add(new EntranceData
					{
						Id = entrance.EntranceId,
						ActiveInHierarchy = entrance.gameObject.activeInHierarchy,
						Hierarchy = HierarchyPath(entrance.transform),
					});
				}

				foreach (RoomExit exit in root.GetComponentsInChildren<RoomExit>(true))
				{
					scan.Exits.Add(ReadExit(exit));
				}

				foreach (PuzzleRoomLink link in root.GetComponentsInChildren<PuzzleRoomLink>(true))
				{
					scan.Exits.Add(ReadPuzzleLink(link));
				}

				if (_hasPlayerStartTag && !scan.HasPlayerStart)
				{
					foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
					{
						if (t.CompareTag(PlayerStartTag))
						{
							scan.HasPlayerStart = true;
							break;
						}
					}
				}
			}

			if (!string.IsNullOrEmpty(scan.Path))
			{
				_scansByPath[scan.Path] = scan;
			}

			return scan;
		}

		private ExitData ReadExit(RoomExit exit)
		{
			RoomExitType type = RoomExitType.EdgeTrigger;
			var serialized = new SerializedObject(exit);
			SerializedProperty typeProperty = serialized.FindProperty("type");
			if (typeProperty != null)
			{
				type = (RoomExitType)typeProperty.intValue;
			}

			Collider2D col = exit.GetComponent<Collider2D>();
			return new ExitData
			{
				Kind = "RoomExit",
				Hierarchy = HierarchyPath(exit.transform),
				TargetScene = exit.TargetScene,
				TargetEntranceId = exit.TargetEntranceId,
				Type = type,
				IsTrigger = col != null && col.isTrigger,
				OnInteractableLayer = _layerInteractable >= 0 && exit.gameObject.layer == _layerInteractable,
			};
		}

		/// <summary>퍼즐 방의 보상 문은 열린 문에 닿으면 지정한 방으로 돌아가므로 출구로 검사한다.</summary>
		private ExitData ReadPuzzleLink(PuzzleRoomLink link)
		{
			var serialized = new SerializedObject(link);
			SerializedProperty entrance = serialized.FindProperty("returnEntranceId");
			Collider2D col = link.GetComponent<Collider2D>();
			return new ExitData
			{
				Kind = "PuzzleRoomLink",
				Hierarchy = HierarchyPath(link.transform),
				TargetScene = link.ReturnScene,
				TargetEntranceId = entrance != null ? entrance.stringValue : string.Empty,
				Type = RoomExitType.EdgeTrigger, // 닿으면 이동한다(E 상호작용이 아니라서 레이어 검사 대상이 아니다)
				IsTrigger = col != null && col.isTrigger,
				OnInteractableLayer = true,
			};
		}

		/// <summary>검사하려고 우리가 연 씬을 닫는다(저장하지 않는다).</summary>
		public void CloseOpenedScenes()
		{
			for (int i = 0; i < _openedByUs.Count; i++)
			{
				if (_openedByUs[i].isLoaded)
				{
					EditorSceneManager.CloseScene(_openedByUs[i], true);
				}
			}

			_openedByUs.Clear();
		}

		private static string HierarchyPath(Transform t)
		{
			string path = t.name;
			while (t.parent != null)
			{
				t = t.parent;
				path = t.name + "/" + path;
			}

			return path;
		}
	}
}
#endif
