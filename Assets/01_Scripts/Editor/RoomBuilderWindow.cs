#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 방 만들기 창(메뉴 Tools/Corgi/Room Builder). 버튼을 누르면 활성 씬의 Scene 뷰 가운데에 기본값이 채워진 오브젝트를 만든다.
/// 무엇을 만들 수 있는지와 만드는 법은 <see cref="RoomBuilder"/>에 있다.
/// </summary>
public class RoomBuilderWindow : EditorWindow
{
	private static readonly HashSet<string> DefaultOpen = new HashSet<string>
	{
		RoomBuilder.CategoryRoom, RoomBuilder.CategoryDoor, RoomBuilder.CategoryDialogue,
	};

	private readonly Dictionary<string, bool> _open = new Dictionary<string, bool>();
	private Vector2 _scroll;
	private string _search = string.Empty;
	private bool _parentToSelection;
	private string _status = string.Empty;
	[SerializeField] private RoomTilePainter _tiles = new RoomTilePainter();
	private bool _selectionCheckQueued;
	private double _lastUndoTime = -10.0;
	private double _lastSelectionTime;

	private const string TileSection = "타일 칠하기";

	// 되돌리기(Ctrl+Z)는 예전 선택을 되살리기도 한다. 그 직후의 선택 변화는 사람이 고른 것이 아니라서 칠하기 도구를 끄지 않는다.
	private const double UndoSelectionWindow = 0.25;

	[MenuItem("Tools/Corgi/Room Builder")]
	public static void Open()
	{
		RoomBuilderWindow window = GetWindow<RoomBuilderWindow>("Room Builder");
		window.minSize = new Vector2(300f, 360f);
		window.Show();
	}

	private void OnEnable()
	{
		EditorSceneManagerHooks(true);
		_tiles.Init(message =>
		{
			_status = message;
			Repaint();
		}, Repaint);
		SceneView.duringSceneGui += _tiles.OnSceneGUI;
		EditorApplication.playModeStateChanged += OnPlayModeChanged;
		Selection.selectionChanged += OnSelectionChanged;
		Undo.undoRedoPerformed += OnUndoRedo;
	}

	private void OnDisable()
	{
		EditorSceneManagerHooks(false);
		SceneView.duringSceneGui -= _tiles.OnSceneGUI;
		EditorApplication.playModeStateChanged -= OnPlayModeChanged;
		Selection.selectionChanged -= OnSelectionChanged;
		Undo.undoRedoPerformed -= OnUndoRedo;
	}

	private void OnUndoRedo()
	{
		_lastUndoTime = EditorApplication.timeSinceStartup;
	}

	// Hierarchy 등에서 씬 오브젝트를 고르면 타일 칠하기 도구를 끈다(고른 오브젝트를 바로 끌어 옮길 수 있게).
	// 칠하기 도구가 켜져 있으면 Scene 뷰 클릭은 칠하기로 가므로, 도구가 켜진 동안의 선택 변화는 Hierarchy(또는 코드)에서 온 것이다.
	// 되돌리기와 같은 순간에 일어난 선택 변화인지 알 수 있도록 두 사건의 시각을 적어 두고 한 박자 늦게 판단한다
	// (선택 변화와 되돌리기 알림 중 어느 쪽이 먼저 오는지에 기대지 않는다).
	private void OnSelectionChanged()
	{
		_lastSelectionTime = EditorApplication.timeSinceStartup;
		if (!_tiles.IsToolActive || _selectionCheckQueued)
		{
			return;
		}

		_selectionCheckQueued = true;
		EditorApplication.delayCall += CheckSelectionAfterChange;
	}

	private void CheckSelectionAfterChange()
	{
		if (this == null)
		{
			return;
		}

		_selectionCheckQueued = false;
		bool fromUndo = System.Math.Abs(_lastSelectionTime - _lastUndoTime) < UndoSelectionWindow;
		GameObject selected = Selection.activeGameObject;
		if (fromUndo || !_tiles.IsToolActive || selected == null || EditorUtility.IsPersistent(selected))
		{
			return;   // 되돌리기, 이미 꺼짐, 선택 해제, 프로젝트 창의 에셋(프리팹 원본 등)은 그대로 둔다
		}

		_tiles.TurnOff();
		SceneView.RepaintAll();
		_status = "고른 오브젝트: " + selected.name + " (타일 칠하기 도구를 껐습니다)";
		Repaint();
	}

	private void OnDestroy()
	{
		_tiles.TurnOff();
		SceneView.RepaintAll();
	}

	private void OnPlayModeChanged(PlayModeStateChange change)
	{
		if (change == PlayModeStateChange.ExitingEditMode)
		{
			_tiles.TurnOff();   // 플레이 중에는 칠하지 않는다
		}
	}

	private void EditorSceneManagerHooks(bool subscribe)
	{
		if (subscribe)
		{
			UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
		}
		else
		{
			UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode -= OnActiveSceneChanged;
		}
	}

	private void OnActiveSceneChanged(Scene previous, Scene next)
	{
		Repaint();
	}

	private void OnGUI()
	{
		Scene scene = SceneManager.GetActiveScene();
		string sceneLabel = scene.IsValid() ? scene.name : "(없음)";
		string area = scene.IsValid() ? RoomBuilder.DetectArea(scene).ToString() : "-";

		EditorGUILayout.HelpBox(
			"버튼을 누르면 Scene 뷰 화면 가운데(0.5칸 단위)에 기본값이 채워진 오브젝트가 만들어지고 선택됩니다. Ctrl+Z로 되돌릴 수 있습니다.\n"
			+ "활성 씬: " + sceneLabel + "   지역: " + area,
			MessageType.None);

		using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
		{
			_parentToSelection = EditorGUILayout.ToggleLeft("선택한 오브젝트 아래에 만들기", _parentToSelection);

			GUI.backgroundColor = new Color(0.65f, 0.9f, 0.7f);
			if (GUILayout.Button(new GUIContent("방 필수 오브젝트 채우기",
				"Init, cinemachine, RootGrid, 일시정지 캔버스, RoomInfo, 시작 지점 중 빠진 것만 추가한다. 이미 있는 것은 건드리지 않는다."), GUILayout.Height(28f)))
			{
				string result = RoomBuilder.FillRequiredObjects();
				if (result != null)
				{
					_status = result;
					Debug.Log("[RoomBuilder] 방 필수 오브젝트 확인 결과\n" + result);
				}
			}

			GUI.backgroundColor = Color.white;

			EditorGUILayout.Space(4f);
			_search = EditorGUILayout.TextField("찾기", _search);
			EditorGUILayout.Space(2f);

			_scroll = EditorGUILayout.BeginScrollView(_scroll);
			if (string.IsNullOrWhiteSpace(_search))
			{
				DrawTileSection();
				foreach (string category in RoomBuilder.Categories)
				{
					DrawCategory(category);
				}
			}
			else
			{
				DrawSearchResults(_search.Trim());
			}

			EditorGUILayout.EndScrollView();
		}

		if (!string.IsNullOrEmpty(_status))
		{
			EditorGUILayout.HelpBox(_status, MessageType.Info);
		}
	}

	private void DrawTileSection()
	{
		if (!_open.TryGetValue(TileSection, out bool open))
		{
			open = true;
		}

		open = EditorGUILayout.Foldout(open, TileSection + (_tiles.IsToolActive ? "  (도구 켜짐)" : string.Empty), true, EditorStyles.foldoutHeader);
		_open[TileSection] = open;
		if (open)
		{
			_tiles.DrawGui(position.width);
			EditorGUILayout.Space(4f);
		}
	}

	private void DrawCategory(string category)
	{
		if (!_open.TryGetValue(category, out bool open))
		{
			open = DefaultOpen.Contains(category);
		}

		open = EditorGUILayout.Foldout(open, category, true, EditorStyles.foldoutHeader);
		_open[category] = open;
		if (!open)
		{
			return;
		}

		foreach (RoomBuilder.Item item in RoomBuilder.Items)
		{
			if (item.Category == category)
			{
				DrawButton(item);
			}
		}

		EditorGUILayout.Space(4f);
	}

	private void DrawSearchResults(string query)
	{
		int shown = 0;
		foreach (RoomBuilder.Item item in RoomBuilder.Items)
		{
			if (item.Label.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0
				|| item.Category.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0
				|| item.Tooltip.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0)
			{
				DrawButton(item);
				shown++;
			}
		}

		if (shown == 0)
		{
			EditorGUILayout.LabelField("찾은 항목이 없습니다.");
		}
	}

	private void DrawButton(RoomBuilder.Item item)
	{
		if (GUILayout.Button(new GUIContent(item.Label, item.Tooltip), GUILayout.Height(22f)))
		{
			PlaceItem(item);
		}
	}

	private void PlaceItem(RoomBuilder.Item item)
	{
		RoomBuilder.Place place = RoomBuilder.PlaceAtSceneView(_parentToSelection);
		GameObject created = RoomBuilder.Create(item, place);

		// 만든 오브젝트를 바로 끌어 옮길 수 있게 타일 칠하기 도구를 끈다(켜져 있으면 Scene 뷰의 클릭과 드래그가 칠하기로 간다).
		// 다시 칠하려면 도구 버튼이나 타일 섬네일을 누른다.
		bool stoppedPainting = _tiles.IsToolActive;
		if (stoppedPainting)
		{
			_tiles.TurnOff();
			SceneView.RepaintAll();
		}

		_status = created != null
			? "만들었습니다: " + created.name + (stoppedPainting ? " (타일 칠하기 도구를 껐습니다)" : string.Empty) + "\n" + item.Tooltip
			: "만들지 못했습니다. 콘솔을 확인하세요.";
	}
}
#endif
