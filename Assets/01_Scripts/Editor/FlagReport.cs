#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 플래그 보고서: "어떤 플래그를 누가 켜고 누가 읽는지"를 한 번에 보고, 오타와 고아 조건을 찾는다.
/// 메뉴 Tools/Corgi/Flags/Report (표를 specs 폴더에 쓰고 콘솔에 요약), Validate All Rooms 끝에서도 요약만 돈다.
///
/// 모으는 곳
///  1) World 씬과 04_Prefabs 프리팹의 [FlagId] 필드(리플렉션으로 중첩 클래스와 배열까지)
///  2) PuzzleRoomLink가 있는 방의 puzzle_{씬 이름}_solved 켜기(씬 이름으로 만들어지는 값이라 따로 더한다)
///  3) 코드의 GameFlags.Set/Has(FlagIds.X), Flags.Set/Has(AbilityIds.X), PlayerAbilities.Grant(AbilityIds.X)
///     (정규식으로 센 값이라 변수로 넘기는 호출은 빠진다. Test, Editor 폴더의 코드는 세지 않는다)
/// 판단은 엔진과 무관한 <see cref="FlagUsageAnalyzer"/>가 한다.
/// </summary>
public static class FlagReport
{
	private const string WorldScenesFolder = "Assets/00_Scenes/World";
	private const string TestScenesFolderName = "_Test";
	private const string PrefabsFolder = "Assets/04_Prefabs";
	private const string ScriptsFolder = "Assets/01_Scripts";
	private const string ReportPath = "specs/002-exploration-structure/flag-report.md";
	private const int MaxFieldDepth = 4;
	private const int MaxSourcesInTable = 6;

	private static readonly Regex CodeFlagCall = new Regex(
		@"(?:GameFlags|Flags)\.(?<call>Set|Has)\(\s*(?<group>FlagIds|AbilityIds)\.(?<name>\w+)\s*\)", RegexOptions.Compiled);

	private static readonly Regex CodeGrantCall = new Regex(
		@"PlayerAbilities\.Grant\(\s*AbilityIds\.(?<name>\w+)\s*\)", RegexOptions.Compiled);

	// 능력은 GameFlags가 아니라 PlayerAbilities.Has(AbilityIds.X)로 읽는 코드가 대부분이다(같은 ID의 플래그가 함께 켜지므로 읽는 쪽으로 센다).
	private static readonly Regex CodeAbilityHas = new Regex(
		@"\bHas\(\s*AbilityIds\.(?<name>\w+)\s*\)", RegexOptions.Compiled);

	public sealed class Result
	{
		public readonly List<FlagUsage> Usages = new List<FlagUsage>();
		public List<FlagIssue> Issues = new List<FlagIssue>();
		public int SceneCount;
		public int PrefabCount;
		public int ScriptCount;
	}

	[MenuItem("Tools/Corgi/Flags/Report")]
	public static void RunReport()
	{
		CheckAndLog(true);
	}

	[MenuItem("Tools/Corgi/Flags/Report", true)]
	private static bool ValidateRunReport()
	{
		return !EditorApplication.isPlayingOrWillChangePlaymode;
	}

	/// <summary>보고서를 만들고 경고를 콘솔에 남긴다. writeMarkdown이 true면 표 파일도 쓴다. 플레이 중에는 아무것도 하지 않고 null.</summary>
	public static Result CheckAndLog(bool writeMarkdown)
	{
		Result result = Collect();
		if (result == null)
		{
			return null;
		}

		int warnings = 0;
		int infos = 0;
		for (int i = 0; i < result.Issues.Count; i++)
		{
			FlagIssue issue = result.Issues[i];
			if (issue.Severity == FlagIssueSeverity.Warning)
			{
				warnings++;
				Debug.LogWarning($"[FlagReport] {issue.FlagId}: {issue.Message}");
			}
			else
			{
				infos++;
			}
		}

		string summary = $"씬 {result.SceneCount}개, 프리팹 {result.PrefabCount}개, 스크립트 {result.ScriptCount}개를 훑었다. 경고 {warnings}개, 정보 {infos}개.";
		if (writeMarkdown)
		{
			WriteMarkdown(result);
			Debug.Log($"[FlagReport] {summary} 표를 {ReportPath}에 썼다. (정보 항목은 표 파일에서 본다. 다른 씬을 열 때 \"More than one global light\" 경고가 뜨는 것은 정상이다.)");
		}
		else
		{
			Debug.Log($"[FlagReport] {summary} 전체 표는 메뉴 Tools/Corgi/Flags/Report로 만든다.");
		}

		return result;
	}

	/// <summary>플래그 사용 기록을 모아 분석한다. 플레이 중에는 null.</summary>
	public static Result Collect()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			Debug.LogWarning("[FlagReport] 플레이 중에는 실행할 수 없습니다. 플레이를 끄고 다시 실행하세요.");
			return null;
		}

		Result result = new Result();
		try
		{
			ScanScenes(result);
			ScanPrefabs(result);
			ScanCode(result);
		}
		finally
		{
			EditorUtility.ClearProgressBar();
		}

		result.Issues = FlagUsageAnalyzer.Analyze(result.Usages, FlagIdCatalog.Values());
		return result;
	}

	// ------------------------------------------------------------------
	// 씬과 프리팹
	// ------------------------------------------------------------------
	private static void ScanScenes(Result result)
	{
		string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { WorldScenesFolder });
		List<string> paths = new List<string>(guids.Length);
		for (int i = 0; i < guids.Length; i++)
		{
			// 시험 씬은 시험용으로 만든 플래그(test_*)를 쓰므로 보고서에서 뺀다(켜는 곳 없는 조건 같은 경고가 늘 뜨게 된다).
			string path = AssetDatabase.GUIDToAssetPath(guids[i]);
			if (!path.Contains("/" + TestScenesFolderName + "/"))
			{
				paths.Add(path);
			}
		}

		paths.Sort(StringComparer.Ordinal);
		for (int i = 0; i < paths.Count; i++)
		{
			EditorUtility.DisplayProgressBar("플래그 보고서: 씬", paths[i], (float)i / Mathf.Max(1, paths.Count));

			// 이미 열려 있으면 열려 있는 것을(저장 안 한 변경 포함), 아니면 잠깐 추가로 열어서 보고 닫는다(저장하지 않는다).
			Scene scene = SceneManager.GetSceneByPath(paths[i]);
			bool openedByUs = false;
			if (!scene.isLoaded)
			{
				scene = EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Additive);
				openedByUs = true;
			}

			try
			{
				ScanLoadedScene(scene, result);
			}
			finally
			{
				if (openedByUs && scene.isLoaded)
				{
					EditorSceneManager.CloseScene(scene, true);
				}
			}
		}

		result.SceneCount = paths.Count;
	}

	private static void ScanLoadedScene(Scene scene, Result result)
	{
		GameObject[] roots = scene.GetRootGameObjects();
		for (int r = 0; r < roots.Length; r++)
		{
			MonoBehaviour[] components = roots[r].GetComponentsInChildren<MonoBehaviour>(true);
			for (int c = 0; c < components.Length; c++)
			{
				MonoBehaviour component = components[c];
				if (component == null)
				{
					continue; // 스크립트가 없는 깨진 컴포넌트
				}

				// 플래그 필드가 없는 컴포넌트(대부분)는 경로 문자열도 만들지 않고 건너뛴다.
				if (!(component is PuzzleRoomLink) && GetPlan(component.GetType()).Length == 0)
				{
					continue;
				}

				string where = $"{scene.name}/{HierarchyPath(component.transform)}";
				VisitObject(component, where, component.GetType().Name, 0, result.Usages);

				// 퍼즐 방 해결 플래그는 씬 이름으로 만들어지므로 PuzzleRoomLink가 있는 방마다 켜는 쪽으로 더한다.
				if (component is PuzzleRoomLink link)
				{
					result.Usages.Add(new FlagUsage(link.SolvedFlagId, FlagUsageKind.Sets, $"{where} (PuzzleRoomLink)"));
				}
			}
		}
	}

	private static void ScanPrefabs(Result result)
	{
		string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabsFolder });
		for (int i = 0; i < guids.Length; i++)
		{
			string path = AssetDatabase.GUIDToAssetPath(guids[i]);
			if (i % 20 == 0)
			{
				EditorUtility.DisplayProgressBar("플래그 보고서: 프리팹", path, (float)i / guids.Length);
			}

			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			if (prefab == null)
			{
				continue;
			}

			MonoBehaviour[] components = prefab.GetComponentsInChildren<MonoBehaviour>(true);
			for (int c = 0; c < components.Length; c++)
			{
				MonoBehaviour component = components[c];
				if (component == null || GetPlan(component.GetType()).Length == 0)
				{
					continue;
				}

				string where = $"{Path.GetFileNameWithoutExtension(path)}.prefab/{HierarchyPath(component.transform)}";
				VisitObject(component, where, component.GetType().Name, 0, result.Usages);
			}
		}

		result.PrefabCount = guids.Length;
	}

	// ------------------------------------------------------------------
	// [FlagId] 필드 찾기(리플렉션). 타입마다 계획을 한 번만 만들어 둔다.
	// ------------------------------------------------------------------
	private sealed class FieldPlan
	{
		public FieldInfo Field;

		/// <summary>[FlagId]가 붙은 필드면 그 역할. 아니면 null(중첩 클래스를 따라 들어가는 필드).</summary>
		public FlagRole? Role;
	}

	private static readonly Dictionary<Type, FieldPlan[]> PlanCache = new Dictionary<Type, FieldPlan[]>();

	private static void VisitObject(object target, string where, string path, int depth, List<FlagUsage> usages)
	{
		if (target == null || depth > MaxFieldDepth)
		{
			return;
		}

		FieldPlan[] plan = GetPlan(target.GetType());
		for (int i = 0; i < plan.Length; i++)
		{
			FieldPlan item = plan[i];
			object value = item.Field.GetValue(target);
			if (value == null)
			{
				continue;
			}

			string fieldPath = $"{path}.{item.Field.Name}";
			if (item.Role.HasValue)
			{
				AddValues(value, item.Role.Value, where, fieldPath, usages);
			}
			else if (value is IList list)
			{
				for (int e = 0; e < list.Count; e++)
				{
					VisitObject(list[e], where, $"{fieldPath}[{e}]", depth + 1, usages);
				}
			}
			else
			{
				VisitObject(value, where, fieldPath, depth + 1, usages);
			}
		}
	}

	private static void AddValues(object value, FlagRole role, string where, string fieldPath, List<FlagUsage> usages)
	{
		FlagUsageKind kind = role == FlagRole.Sets ? FlagUsageKind.Sets : FlagUsageKind.Reads;
		string source = $"{where} ({fieldPath})";

		if (value is string single)
		{
			if (!string.IsNullOrWhiteSpace(single))
			{
				usages.Add(new FlagUsage(single, kind, source));
			}

			return;
		}

		if (value is IEnumerable many)
		{
			foreach (object item in many)
			{
				if (item is string text && !string.IsNullOrWhiteSpace(text))
				{
					usages.Add(new FlagUsage(text, kind, source));
				}
			}
		}
	}

	private static FieldPlan[] GetPlan(Type type)
	{
		if (PlanCache.TryGetValue(type, out FieldPlan[] cached))
		{
			return cached;
		}

		List<FieldPlan> plan = new List<FieldPlan>();
		if (IsProjectType(type))
		{
			const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
			for (Type t = type; t != null && IsProjectType(t); t = t.BaseType)
			{
				FieldInfo[] fields = t.GetFields(flags);
				for (int i = 0; i < fields.Length; i++)
				{
					FieldInfo field = fields[i];
					if (!IsSerializedField(field))
					{
						continue;
					}

					FlagIdAttribute attribute = field.GetCustomAttribute<FlagIdAttribute>();
					if (attribute != null)
					{
						if (IsStringLike(field.FieldType))
						{
							plan.Add(new FieldPlan { Field = field, Role = attribute.Role });
						}
					}
					else if (IsNestedContainer(field.FieldType))
					{
						plan.Add(new FieldPlan { Field = field, Role = null });
					}
				}
			}
		}

		FieldPlan[] result = plan.ToArray();
		PlanCache[type] = result;
		return result;
	}

	// 프로젝트 코드(Assembly-CSharp, Corgi.Core)의 타입만 본다. Unity와 패키지 타입을 훑으면 느리고 쓸모가 없다.
	private static bool IsProjectType(Type type)
	{
		string assembly = type.Assembly.GetName().Name;
		return assembly == "Assembly-CSharp" || assembly == "Corgi.Core";
	}

	private static bool IsSerializedField(FieldInfo field)
	{
		if (field.IsStatic || field.IsLiteral || field.IsNotSerialized)
		{
			return false;
		}

		return field.IsPublic || field.GetCustomAttribute<SerializeField>() != null;
	}

	private static bool IsStringLike(Type type)
	{
		if (type == typeof(string) || type == typeof(string[]))
		{
			return true;
		}

		return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) && type.GetGenericArguments()[0] == typeof(string);
	}

	// [Serializable]인 프로젝트 클래스, 또는 그것의 배열/List. NpcDialogue의 stages 같은 것.
	private static bool IsNestedContainer(Type type)
	{
		Type element = type;
		if (type.IsArray)
		{
			element = type.GetElementType();
		}
		else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
		{
			element = type.GetGenericArguments()[0];
		}

		return element != null
			&& !typeof(UnityEngine.Object).IsAssignableFrom(element)
			&& element.IsDefined(typeof(SerializableAttribute), false)
			&& IsProjectType(element);
	}

	// ------------------------------------------------------------------
	// 코드
	// ------------------------------------------------------------------
	private static void ScanCode(Result result)
	{
		string[] files = Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories);
		int scanned = 0;
		for (int i = 0; i < files.Length; i++)
		{
			string normalized = files[i].Replace('\\', '/');
			if (normalized.Contains("/Test/") || normalized.Contains("/Editor/"))
			{
				continue;
			}

			scanned++;
			string[] lines = File.ReadAllLines(files[i]);
			for (int line = 0; line < lines.Length; line++)
			{
				string text = lines[line];
				if (text.TrimStart().StartsWith("//", StringComparison.Ordinal))
				{
					continue;
				}

				string source = $"{Path.GetFileName(files[i])}:{line + 1} (코드)";

				foreach (Match match in CodeFlagCall.Matches(text))
				{
					string id = FlagIdCatalog.ValueOf(match.Groups["group"].Value, match.Groups["name"].Value);
					if (id != null)
					{
						FlagUsageKind kind = match.Groups["call"].Value == "Set" ? FlagUsageKind.Sets : FlagUsageKind.Reads;
						result.Usages.Add(new FlagUsage(id, kind, source));
					}
				}

				foreach (Match match in CodeGrantCall.Matches(text))
				{
					// PlayerAbilities.Grant는 능력 ID와 같은 플래그도 함께 켠다.
					string id = FlagIdCatalog.ValueOf("AbilityIds", match.Groups["name"].Value);
					if (id != null)
					{
						result.Usages.Add(new FlagUsage(id, FlagUsageKind.Sets, source));
					}
				}

				foreach (Match match in CodeAbilityHas.Matches(text))
				{
					string id = FlagIdCatalog.ValueOf("AbilityIds", match.Groups["name"].Value);
					if (id != null)
					{
						result.Usages.Add(new FlagUsage(id, FlagUsageKind.Reads, source));
					}
				}
			}
		}

		AddImplicitSetters(result);
		result.ScriptCount = scanned;
	}

	// 코드에 Set/Grant 호출이 없지만 규칙상 켜지는 것들. 새로 생기면 여기에 한 줄 더한다.
	private static void AddImplicitSetters(Result result)
	{
		// 색 번짐은 획득 오브젝트가 없다. 슬라임 동료가 합류하면(PlayerAbilities.Has) 자동으로 쓸 수 있다.
		result.Usages.Add(new FlagUsage(AbilityIds.ColorBloom, FlagUsageKind.Sets, "PlayerAbilities.cs (슬라임 합류 시 자동 획득)"));
	}

	// ------------------------------------------------------------------
	// 표 파일
	// ------------------------------------------------------------------
	private static void WriteMarkdown(Result result)
	{
		List<FlagUsageRow> rows = FlagUsageAnalyzer.Group(result.Usages);
		var sb = new StringBuilder();

		sb.AppendLine("# 플래그 보고서");
		sb.AppendLine();
		sb.AppendLine($"자동 생성 파일이다(메뉴 `Tools/Corgi/Flags/Report`). 직접 고치지 않는다. 마지막 생성: {DateTime.Now:yyyy-MM-dd HH:mm}");
		sb.AppendLine();
		sb.AppendLine($"훑은 범위: World 씬 {result.SceneCount}개(`_Test` 시험 씬 제외), 프리팹 {result.PrefabCount}개, 스크립트 {result.ScriptCount}개.");
		sb.AppendLine("씬과 프리팹은 `[FlagId]`가 붙은 필드만 센다. 코드는 `GameFlags.Set/Has(FlagIds.X)` 형태만 정규식으로 세므로 변수로 넘기는 호출은 빠질 수 있다.");
		sb.AppendLine();

		int warnings = 0;
		foreach (FlagIssue issue in result.Issues)
		{
			if (issue.Severity == FlagIssueSeverity.Warning)
			{
				warnings++;
			}
		}

		sb.AppendLine($"## 문제 (경고 {warnings}, 정보 {result.Issues.Count - warnings})");
		sb.AppendLine();
		if (result.Issues.Count == 0)
		{
			sb.AppendLine("없음.");
		}

		foreach (FlagIssue issue in result.Issues)
		{
			string tag = issue.Severity == FlagIssueSeverity.Warning ? "경고" : "정보";
			sb.AppendLine($"- **{tag}** `{issue.FlagId}`: {EscapeCell(issue.Message)}");
		}

		sb.AppendLine();
		sb.AppendLine("## 플래그 표");
		sb.AppendLine();
		sb.AppendLine("| 플래그 | 선언 | 켜는 곳 | 읽는 곳 |");
		sb.AppendLine("|---|---|---|---|");
		foreach (FlagUsageRow row in rows)
		{
			string declared = FlagIdCatalog.GroupOf(row.FlagId)
				?? (FlagUsageAnalyzer.IsDynamicId(row.FlagId) ? "동적" : "없음");
			sb.AppendLine($"| `{row.FlagId}` | {declared} | {DescribeSources(row.SetBy)} | {DescribeSources(row.ReadBy)} |");
		}

		string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath));
		Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
		File.WriteAllText(fullPath, sb.ToString(), new UTF8Encoding(false));
	}

	private static string DescribeSources(List<string> sources)
	{
		if (sources.Count == 0)
		{
			return "—";
		}

		var sb = new StringBuilder();
		int shown = Math.Min(sources.Count, MaxSourcesInTable);
		for (int i = 0; i < shown; i++)
		{
			if (i > 0)
			{
				sb.Append("<br>");
			}

			sb.Append(EscapeCell(sources[i]));
		}

		if (sources.Count > shown)
		{
			sb.Append($"<br>…외 {sources.Count - shown}곳");
		}

		return sb.ToString();
	}

	private static string EscapeCell(string text)
	{
		return text.Replace("|", "\\|").Replace("\n", " ");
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
#endif
