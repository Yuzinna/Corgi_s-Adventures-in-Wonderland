#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 방 만들기 창(<see cref="RoomBuilderWindow"/>)의 "타일 칠하기" 부분.
/// - 타일은 Assets/02_Resources/Tilemap 아래의 룰 타일, 애니메이션 타일을 섬네일로 골라 쓴다(초원, 분홍 산맥, 용암, 동굴 등).
/// - 도구를 켜면 Scene 뷰에서 마우스로 칠한다: 사각형(드래그한 영역을 채움), 사각 지우기, 붓(드래그한 칸마다), 지우개. Alt는 평소처럼 카메라 이동.
/// - 층은 RootGrid 아래의 WallTilemap(충돌), BackgroundTilemap, KillTilemap(닿으면 사망), DecorTilemap(풀, 꽃, 덩굴 같은 장식. 없으면 만든다)이다.
/// - "방 테두리 칠하기"는 Scene 뷰 가운데를 방 안쪽 왼쪽 아래 모서리로 해서 바닥, 벽, 천장을 한 번에 칠하고, 원하면 CameraBoundary도 안쪽 크기에 맞춘다.
/// 모든 변경은 Ctrl+Z로 되돌릴 수 있다. 칠한 뒤 타일 충돌(콜라이더)을 자동으로 갱신한다.
/// </summary>
[Serializable]
public class RoomTilePainter
{
	public enum Tool
	{
		Off,
		Rect,
		EraseRect,
		Brush,
		Eraser,
	}

	public enum Layer
	{
		Wall,
		Background,
		Kill,
		Decor,
	}

	private sealed class Entry
	{
		public TileBase Tile;
		public string Path;
		public string Name;
		public string Group;
		public int GroupOrder;
		public Sprite Sprite;
	}

	private const string TileFolder = "Assets/02_Resources/Tilemap";
	private const int Thumb = 40;
	private const int DecorSortingOrder = 1;   // 벽(0)보다 앞, 플레이어(15)보다 뒤

	private static readonly string[] ToolNames = { "끔", "사각형", "사각 지우기", "붓", "지우개" };
	private static readonly string[] LayerNames =
	{
		"벽 (WallTilemap, 충돌)", "배경 (BackgroundTilemap)", "죽음 (KillTilemap, 닿으면 사망)", "장식 (DecorTilemap, 풀/꽃/덩굴)",
	};
	private static readonly string[] LayerObjects = { "WallTilemap", "BackgroundTilemap", "KillTilemap", "DecorTilemap" };

	[SerializeField] private string tilePath = string.Empty;
	[SerializeField] private Tool tool = Tool.Off;
	[SerializeField] private Layer layer = Layer.Wall;
	[SerializeField] private int roomWidth = 40;
	[SerializeField] private int roomHeight = 14;
	[SerializeField] private int wallThickness = 3;
	[SerializeField] private bool withCeiling = true;
	[SerializeField] private bool withLeftWall = true;
	[SerializeField] private bool withRightWall = true;
	[SerializeField] private bool fitCameraBoundary = true;

	[NonSerialized] private static List<Entry> _catalog;
	[NonSerialized] private bool _dragging;
	[NonSerialized] private Vector3Int _dragStart;
	[NonSerialized] private Vector3Int _dragEnd;
	[NonSerialized] private Vector3Int _lastBrushCell;
	[NonSerialized] private Tilemap _strokeMap;
	[NonSerialized] private TileBase _strokeTile;
	[NonSerialized] private Action<string> _status;
	[NonSerialized] private Action _repaintWindow;

	public bool IsToolActive => tool != Tool.Off;

	public void Init(Action<string> setStatus, Action repaintWindow)
	{
		_status = setStatus;
		_repaintWindow = repaintWindow;
	}

	public void TurnOff()
	{
		tool = Tool.Off;
		_dragging = false;
	}

	// ------------------------------------------------------------ window part

	public void DrawGui(float width)
	{
		EnsureCatalog();
		Entry selected = Selected();

		EditorGUILayout.HelpBox(
			"1) 아래에서 타일을 고르고  2) 층을 고르고  3) 도구를 켠 뒤 Scene 뷰에서 마우스로 칠합니다(Alt+드래그는 카메라 이동). Ctrl+Z로 되돌립니다.",
			MessageType.None);

		using (new EditorGUILayout.HorizontalScope())
		{
			Rect preview = GUILayoutUtility.GetRect(48f, 48f, GUILayout.Width(48f));
			DrawSprite(preview, selected != null ? selected.Sprite : null);
			using (new EditorGUILayout.VerticalScope())
			{
				EditorGUILayout.LabelField(selected != null ? selected.Name : "(타일을 고르세요)", EditorStyles.boldLabel);
				layer = (Layer)EditorGUILayout.Popup((int)layer, LayerNames);
			}
		}

		int newTool = GUILayout.Toolbar((int)tool, ToolNames);
		if (newTool != (int)tool)
		{
			tool = (Tool)newTool;
			_dragging = false;
			SceneView.RepaintAll();
		}

		if (tool != Tool.Off)
		{
			EditorGUILayout.HelpBox(ToolHint(), MessageType.Info);
		}

		DrawThumbnails(width);

		EditorGUILayout.Space(4f);
		EditorGUILayout.LabelField("방 테두리 (바닥, 벽, 천장)", EditorStyles.boldLabel);
		using (new EditorGUILayout.HorizontalScope())
		{
			roomWidth = Mathf.Max(4, EditorGUILayout.IntField(new GUIContent("안쪽 폭", "방 안쪽의 칸 수(가로)"), roomWidth));
			roomHeight = Mathf.Max(4, EditorGUILayout.IntField(new GUIContent("안쪽 높이", "방 안쪽의 칸 수(세로)"), roomHeight));
		}

		wallThickness = Mathf.Clamp(EditorGUILayout.IntField(new GUIContent("두께", "벽, 바닥, 천장의 두께(칸). 동굴 방은 3"), wallThickness), 1, 8);
		using (new EditorGUILayout.HorizontalScope())
		{
			withCeiling = EditorGUILayout.ToggleLeft("천장", withCeiling, GUILayout.Width(60f));
			withLeftWall = EditorGUILayout.ToggleLeft("왼쪽 벽", withLeftWall, GUILayout.Width(80f));
			withRightWall = EditorGUILayout.ToggleLeft("오른쪽 벽", withRightWall, GUILayout.Width(90f));
		}

		fitCameraBoundary = EditorGUILayout.ToggleLeft(
			new GUIContent("CameraBoundary도 안쪽 크기에 맞춘다", "cinemachine/CameraBoundary의 위치와 크기를 방 안쪽에 맞춘다(되돌릴 수 있다)."), fitCameraBoundary);
		if (GUILayout.Button(new GUIContent("방 테두리 칠하기",
			"Scene 뷰 가운데를 방 안쪽 왼쪽 아래 모서리로 삼아, 고른 타일과 층으로 바닥, 벽, 천장을 칠한다."), GUILayout.Height(24f)))
		{
			PaintRoomOutline();
		}
	}

	private string ToolHint()
	{
		switch (tool)
		{
			case Tool.Rect: return "Scene 뷰에서 드래그한 사각형을 고른 타일로 채웁니다.";
			case Tool.EraseRect: return "Scene 뷰에서 드래그한 사각형의 타일을 지웁니다.";
			case Tool.Brush: return "Scene 뷰에서 드래그한 칸마다 고른 타일을 찍습니다.";
			default: return "Scene 뷰에서 드래그한 칸의 타일을 지웁니다.";
		}
	}

	private void DrawThumbnails(float width)
	{
		int perRow = Mathf.Max(1, Mathf.FloorToInt((width - 24f) / (Thumb + 4f)));
		string group = null;
		int column = 0;
		Rect rowRect = default;
		foreach (Entry entry in _catalog)
		{
			if (entry.Group != group)
			{
				group = entry.Group;
				column = 0;
				EditorGUILayout.Space(2f);
				EditorGUILayout.LabelField(group, EditorStyles.miniBoldLabel);
			}

			if (column == 0)
			{
				rowRect = GUILayoutUtility.GetRect(width - 20f, Thumb + 4f);
			}

			Rect cell = new Rect(rowRect.x + column * (Thumb + 4f), rowRect.y, Thumb, Thumb);
			bool isSelected = entry.Path == tilePath;
			EditorGUI.DrawRect(new Rect(cell.x - 2f, cell.y - 2f, cell.width + 4f, cell.height + 4f), isSelected ? new Color(1f, 0.82f, 0.2f) : new Color(0f, 0f, 0f, 0.25f));
			DrawSprite(cell, entry.Sprite);
			GUI.Label(cell, new GUIContent(string.Empty, entry.Name));
			if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && cell.Contains(Event.current.mousePosition))
			{
				tilePath = entry.Path;
				if (tool == Tool.Off)
				{
					tool = Tool.Rect;
				}

				Event.current.Use();
				GUI.changed = true;
				SceneView.RepaintAll();
			}

			column = (column + 1) % perRow;
		}
	}

	private static void DrawSprite(Rect rect, Sprite sprite)
	{
		EditorGUI.DrawRect(rect, new Color(0.2f, 0.22f, 0.26f));
		if (sprite == null || sprite.texture == null)
		{
			return;
		}

		Texture2D tex = sprite.texture;
		Rect r = sprite.rect;
		Rect uv = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
		GUI.DrawTextureWithTexCoords(rect, tex, uv);
	}

	// ------------------------------------------------------------ catalogue

	public static void RefreshCatalog()
	{
		_catalog = null;
	}

	private static void EnsureCatalog()
	{
		if (_catalog != null)
		{
			return;
		}

		_catalog = new List<Entry>();
		foreach (string guid in AssetDatabase.FindAssets("t:TileBase", new[] { TileFolder }))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			string name = System.IO.Path.GetFileNameWithoutExtension(path);
			string folder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path));
			// 동굴, 돌 세트의 번호 붙은 낱장(RetroCave_12 ...)은 룰 타일 하나(..._rules_0)로 충분하다
			if ((folder == "RetroCave" || folder == "RetroRocks") && !name.Contains("rules"))
			{
				continue;
			}

			TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
			if (tile == null)
			{
				continue;
			}

			GroupOf(folder, out string group, out int order);
			_catalog.Add(new Entry { Tile = tile, Path = path, Name = name, Group = group, GroupOrder = order, Sprite = SpriteOf(tile) });
		}

		_catalog = _catalog.OrderBy(e => e.GroupOrder).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static void GroupOf(string folder, out string group, out int order)
	{
		switch (folder)
		{
			case "Meadow": group = "초원"; order = 0; break;
			case "PinkMountain": group = "분홍 산맥"; order = 1; break;
			case "Lava": group = "용암"; order = 2; break;
			case "RetroCave": group = "동굴"; order = 3; break;
			case "RetroRocks": group = "돌"; order = 4; break;
			default: group = "기존 타일 (Retro)"; order = 5; break;
		}
	}

	private static Sprite SpriteOf(TileBase tile)
	{
		if (tile is RuleTile rule)
		{
			if (rule.m_DefaultSprite != null)
			{
				return rule.m_DefaultSprite;
			}

			foreach (RuleTile.TilingRule r in rule.m_TilingRules)
			{
				if (r.m_Sprites != null && r.m_Sprites.Length > 0 && r.m_Sprites[0] != null)
				{
					return r.m_Sprites[0];
				}
			}

			return null;
		}

		if (tile is AnimatedTile animated)
		{
			return animated.m_AnimatedSprites != null && animated.m_AnimatedSprites.Length > 0 ? animated.m_AnimatedSprites[0] : null;
		}

		if (tile is Tile plain)
		{
			return plain.sprite;
		}

		return null;
	}

	private Entry Selected()
	{
		return _catalog.FirstOrDefault(e => e.Path == tilePath);
	}

	// ------------------------------------------------------------ the tilemaps

	private static Grid FindGrid(Scene scene)
	{
		Grid first = null;
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			foreach (Grid grid in root.GetComponentsInChildren<Grid>(true))
			{
				if (grid.name == "RootGrid")
				{
					return grid;
				}

				if (first == null)
				{
					first = grid;
				}
			}
		}

		return first;
	}

	private Tilemap ResolveTilemap(bool create, bool quiet = false)
	{
		Scene scene = SceneManager.GetActiveScene();
		if (!scene.IsValid())
		{
			return null;
		}

		Grid grid = FindGrid(scene);
		if (grid == null)
		{
			if (!quiet)
			{
				Say("RootGrid를 찾지 못했습니다. 위의 '방 필수 오브젝트 채우기'를 먼저 누르세요.");
			}

			return null;
		}

		string objectName = LayerObjects[(int)layer];
		Transform child = grid.transform.Find(objectName);
		if (child != null)
		{
			return child.GetComponent<Tilemap>();
		}

		if (layer != Layer.Decor)
		{
			if (!quiet)
			{
				Say("RootGrid 아래에 " + objectName + "이(가) 없습니다.");
			}

			return null;
		}

		if (!create)
		{
			return ReferenceMap(grid);   // 아직 없으면 미리보기는 벽 타일맵의 칸을 쓴다
		}

		GameObject go = new GameObject("DecorTilemap");
		Undo.RegisterCreatedObjectUndo(go, "Create DecorTilemap");
		go.transform.SetParent(grid.transform, false);
		Tilemap reference = ReferenceMap(grid);
		if (reference != null)
		{
			go.transform.localPosition = reference.transform.localPosition;   // 벽과 같은 칸 위치(튜토리얼 방의 오프셋 포함)
		}

		Tilemap map = go.AddComponent<Tilemap>();
		TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
		renderer.sortingOrder = DecorSortingOrder;
		return map;
	}

	private static Tilemap ReferenceMap(Grid grid)
	{
		Transform wall = grid.transform.Find("WallTilemap");
		if (wall != null)
		{
			return wall.GetComponent<Tilemap>();
		}

		return grid.GetComponentInChildren<Tilemap>(true);
	}

	private void Say(string message)
	{
		_status?.Invoke(message);
	}

	// 칠하거나 지운 뒤 타일 충돌을 바로 맞춘다. 합친 충돌(CompositeCollider2D)은 다시 만든 뒤 프리팹 인스턴스의 값으로 기록해야
	// 씬에 저장된다(예전에는 기록하지 않아서 지운 자리에 보이지 않는 벽이 남았다, progress.md 3-45장). 기록은 TilemapColliderWatcher가 한다.
	private static void RefreshColliders(Tilemap map)
	{
		map.RefreshAllTiles();
		TilemapCollider2D collider = map.GetComponent<TilemapCollider2D>();
		if (collider != null && collider.enabled)
		{
			collider.enabled = false;
			collider.enabled = true;
		}

		TilemapColliderWatcher.RebuildAndRecord(map);
		EditorUtility.SetDirty(map);
		EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
	}

	// ------------------------------------------------------------ scene view

	public void OnSceneGUI(SceneView view)
	{
		if (tool == Tool.Off || EditorApplication.isPlayingOrWillChangePlaymode)
		{
			return;
		}

		Tilemap map = ResolveTilemap(false, true);
		if (map == null)
		{
			return;
		}

		Event e = Event.current;
		int id = GUIUtility.GetControlID(FocusType.Passive);
		if (e.type == EventType.Layout)
		{
			HandleUtility.AddDefaultControl(id);
		}

		Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
		Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, map.transform.position.z));
		if (!plane.Raycast(ray, out float enter))
		{
			return;
		}

		Vector3Int cell = map.WorldToCell(ray.GetPoint(enter));
		cell.z = 0;

		bool erase = tool == Tool.EraseRect || tool == Tool.Eraser;
		bool brush = tool == Tool.Brush || tool == Tool.Eraser;

		switch (e.type)
		{
			case EventType.MouseMove:
				view.Repaint();
				break;
			case EventType.MouseDown:
				if (e.button == 0 && !e.alt)
				{
					if (!erase && Selected() == null)
					{
						Say("먼저 타일을 고르세요.");
						e.Use();
						break;
					}

					_dragging = true;
					_dragStart = cell;
					_dragEnd = cell;
					if (brush)
					{
						_strokeMap = ResolveTilemap(true);
						if (_strokeMap != null)
						{
							Undo.RegisterCompleteObjectUndo(_strokeMap, erase ? "타일 지우기" : "타일 칠하기");
							_lastBrushCell = cell;
							_strokeTile = erase ? null : TileForMap(_strokeMap, Selected());
							_strokeMap.SetTile(cell, _strokeTile);
						}
					}

					e.Use();
				}

				break;
			case EventType.MouseDrag:
				if (_dragging)
				{
					_dragEnd = cell;
					if (brush && _strokeMap != null)
					{
						PaintLine(_strokeMap, _lastBrushCell, cell, _strokeTile);
						_lastBrushCell = cell;
					}

					e.Use();
					view.Repaint();
				}

				break;
			case EventType.MouseUp:
				if (_dragging && e.button == 0)
				{
					_dragging = false;
					if (brush)
					{
						if (_strokeMap != null)
						{
							RefreshColliders(_strokeMap);
						}

						_strokeMap = null;
						_strokeTile = null;
					}
					else
					{
						ApplyRect(_dragStart, _dragEnd, erase);
					}

					e.Use();
					view.Repaint();
					_repaintWindow?.Invoke();
				}

				break;
			case EventType.KeyDown:
				if (e.keyCode == KeyCode.Escape)
				{
					if (_dragging && !brush)
					{
						_dragging = false;   // 드래그 취소
					}
					else
					{
						tool = Tool.Off;
						_repaintWindow?.Invoke();
					}

					e.Use();
					view.Repaint();
				}

				break;
			case EventType.Repaint:
				DrawPreview(map, cell, erase, brush);
				break;
		}
	}

	private void DrawPreview(Tilemap map, Vector3Int hover, bool erase, bool brush)
	{
		Vector3Int a = _dragging && !brush ? _dragStart : hover;
		Vector3Int b = _dragging && !brush ? _dragEnd : hover;
		int minX = Mathf.Min(a.x, b.x);
		int minY = Mathf.Min(a.y, b.y);
		int maxX = Mathf.Max(a.x, b.x);
		int maxY = Mathf.Max(a.y, b.y);
		Vector3 bl = map.CellToWorld(new Vector3Int(minX, minY, 0));
		Vector3 tr = map.CellToWorld(new Vector3Int(maxX + 1, maxY + 1, 0));
		Vector3[] verts =
		{
			new Vector3(bl.x, bl.y, 0f), new Vector3(bl.x, tr.y, 0f), new Vector3(tr.x, tr.y, 0f), new Vector3(tr.x, bl.y, 0f),
		};
		Color fill = erase ? new Color(1f, 0.3f, 0.3f, 0.22f) : new Color(0.3f, 1f, 0.5f, 0.22f);
		Color line = erase ? new Color(1f, 0.4f, 0.4f, 1f) : new Color(0.4f, 1f, 0.6f, 1f);
		Handles.DrawSolidRectangleWithOutline(verts, fill, line);
		if (_dragging && !brush)
		{
			Handles.Label(new Vector3(tr.x, tr.y, 0f), (maxX - minX + 1) + " x " + (maxY - minY + 1));
		}
	}

	// ------------------------------------------------------------ painting

	private void ApplyRect(Vector3Int a, Vector3Int b, bool erase)
	{
		Tilemap map = ResolveTilemap(true);
		if (map == null)
		{
			return;
		}

		FillRect(map, Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), erase ? null : TileForMap(map, Selected()),
			erase ? "타일 지우기" : "타일 칠하기");
		RefreshColliders(map);
	}

	/// <summary>
	/// 이 타일맵에 칠할 실제 타일 에셋. 룰 타일은 "같은 에셋"인 이웃끼리만 이어진다. 그런데 Retro 타일은
	/// ThirdParty(Assets/ThirdParty/Corgi/Retro/Retro/Tilemaps)와 02_Resources/Tilemap에 이름과 규칙이 같은 사본이 따로 있어서,
	/// 다른 쪽 사본으로 칠한 칸은 바로 옆에 붙여도 경계선이 생긴다(Meadow_Start와 시험 씬 일부는 ThirdParty 사본으로 칠해져 있다).
	/// 그래서 타일맵이 이미 같은 이름, 같은 모양의 다른 에셋을 쓰고 있으면 그 에셋으로 칠한다. 두 사본이 섞여 있으면 칸이 더 많은 쪽을 쓴다.
	/// </summary>
	private TileBase TileForMap(Tilemap map, Entry entry)
	{
		if (entry == null || entry.Tile == null || map == null)
		{
			return entry?.Tile;
		}

		int count = map.GetUsedTilesCount();
		if (count == 0)
		{
			return entry.Tile;
		}

		TileBase[] used = new TileBase[count];
		map.GetUsedTilesNonAlloc(used);
		List<TileBase> twins = new List<TileBase>();
		foreach (TileBase existing in used)
		{
			if (existing != null && existing != entry.Tile && existing.GetType() == entry.Tile.GetType() && existing.name == entry.Tile.name
				&& SameLook(existing, entry.Tile))
			{
				twins.Add(existing);
			}
		}

		if (twins.Count == 0)
		{
			return entry.Tile;
		}

		Dictionary<TileBase, int> cells = new Dictionary<TileBase, int> { { entry.Tile, 0 } };
		foreach (TileBase twin in twins)
		{
			cells[twin] = 0;
		}

		foreach (TileBase tile in map.GetTilesBlock(map.cellBounds))
		{
			if (tile != null && cells.TryGetValue(tile, out int n))
			{
				cells[tile] = n + 1;
			}
		}

		TileBase best = entry.Tile;
		foreach (KeyValuePair<TileBase, int> pair in cells)
		{
			if (pair.Value > cells[best])
			{
				best = pair.Key;
			}
		}

		if (best != entry.Tile)
		{
			Say("이 타일맵은 같은 타일의 다른 사본(" + AssetDatabase.GetAssetPath(best) + ")을 쓰고 있어서, 이어지도록 그 사본으로 칠했습니다.");
		}

		return best;
	}

	/// <summary>
	/// 그림과 충돌이 같은 사본인지. 충돌도 본다: 돌(RetroRocks_rules_0)과 RetroGroundDark는 ThirdParty 원본이
	/// 맨 윗면에만 충돌이 있어서(Corgi Engine 데모의 한쪽 방향 발판용) 02_Resources 사본만 고쳤다. 그런 원본을 "같은 타일"로 보고
	/// 대신 칠하면 칠한 칸에 충돌 구멍이 생기므로, 충돌이 다르면 경계선이 생기더라도 고른 타일로 칠한다.
	/// </summary>
	private static bool SameLook(TileBase a, TileBase b)
	{
		if (a is RuleTile ruleA && b is RuleTile ruleB)
		{
			if (ruleA.m_DefaultSprite != ruleB.m_DefaultSprite || ruleA.m_DefaultColliderType != ruleB.m_DefaultColliderType
				|| ruleA.m_TilingRules.Count != ruleB.m_TilingRules.Count)
			{
				return false;
			}

			for (int i = 0; i < ruleA.m_TilingRules.Count; i++)
			{
				RuleTile.TilingRule x = ruleA.m_TilingRules[i];
				RuleTile.TilingRule y = ruleB.m_TilingRules[i];
				if (x.m_Output != y.m_Output || x.m_RuleTransform != y.m_RuleTransform || x.m_ColliderType != y.m_ColliderType
					|| !x.m_Neighbors.SequenceEqual(y.m_Neighbors)
					|| !x.m_NeighborPositions.SequenceEqual(y.m_NeighborPositions) || !x.m_Sprites.SequenceEqual(y.m_Sprites))
				{
					return false;
				}
			}

			return true;
		}

		if (a is Tile tileA && b is Tile tileB && tileA.colliderType != tileB.colliderType)
		{
			return false;
		}

		return SpriteOf(a) == SpriteOf(b);
	}

	private static void FillRect(Tilemap map, int minX, int minY, int maxX, int maxY, TileBase tile, string undoName)
	{
		int w = maxX - minX + 1;
		int h = maxY - minY + 1;
		if (w <= 0 || h <= 0)
		{
			return;
		}

		Undo.RegisterCompleteObjectUndo(map, undoName);
		TileBase[] tiles = new TileBase[w * h];
		if (tile != null)
		{
			for (int i = 0; i < tiles.Length; i++)
			{
				tiles[i] = tile;
			}
		}

		map.SetTilesBlock(new BoundsInt(minX, minY, 0, w, h, 1), tiles);
	}

	private static void PaintLine(Tilemap map, Vector3Int from, Vector3Int to, TileBase tile)
	{
		int x0 = from.x, y0 = from.y, x1 = to.x, y1 = to.y;
		int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
		int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
		int err = dx + dy;
		while (true)
		{
			map.SetTile(new Vector3Int(x0, y0, 0), tile);
			if (x0 == x1 && y0 == y1)
			{
				break;
			}

			int e2 = 2 * err;
			if (e2 >= dy)
			{
				err += dy;
				x0 += sx;
			}

			if (e2 <= dx)
			{
				err += dx;
				y0 += sy;
			}
		}
	}

	/// <summary>Scene 뷰 가운데를 방 안쪽 왼쪽 아래 모서리로 해서 바닥, 벽, 천장을 칠한다.</summary>
	private void PaintRoomOutline()
	{
		Entry entry = Selected();
		if (entry == null)
		{
			Say("먼저 타일을 고르세요.");
			return;
		}

		Tilemap map = ResolveTilemap(true);
		if (map == null)
		{
			return;
		}

		SceneView view = SceneView.lastActiveSceneView;
		Vector3 pivot = view != null ? view.pivot : Vector3.zero;
		Vector3Int origin = map.WorldToCell(new Vector3(pivot.x, pivot.y, map.transform.position.z));
		origin.z = 0;

		int t = wallThickness;
		int x0 = origin.x;
		int y0 = origin.y;
		int x1 = x0 + roomWidth - 1;      // 안쪽 오른쪽 끝
		int y1 = y0 + roomHeight - 1;     // 안쪽 위쪽 끝
		int left = withLeftWall ? x0 - t : x0;
		int right = withRightWall ? x1 + t : x1;
		TileBase tile = TileForMap(map, entry);

		Undo.IncrementCurrentGroup();
		FillRect(map, left, y0 - t, right, y0 - 1, tile, "방 테두리");                      // 바닥
		if (withCeiling)
		{
			FillRect(map, left, y1 + 1, right, y1 + t, tile, "방 테두리");                  // 천장
		}

		if (withLeftWall)
		{
			FillRect(map, x0 - t, y0, x0 - 1, y1, tile, "방 테두리");                       // 왼쪽 벽
		}

		if (withRightWall)
		{
			FillRect(map, x1 + 1, y0, x1 + t, y1, tile, "방 테두리");                       // 오른쪽 벽
		}

		RefreshColliders(map);

		string cameraNote = string.Empty;
		if (fitCameraBoundary)
		{
			cameraNote = FitCameraBoundary(map, x0, y0) ? "\nCameraBoundary를 안쪽 크기에 맞췄습니다." : "\nCameraBoundary를 찾지 못해 맞추지 못했습니다(cinemachine/CameraBoundary).";
		}

		Say("방 테두리를 칠했습니다: 안쪽 " + roomWidth + " x " + roomHeight + ", 바닥 윗면 = 칸 y " + y0 + ". 안쪽 왼쪽 아래 칸 (" + x0 + ", " + y0 + ")." + cameraNote);
		SceneView.RepaintAll();
	}

	private bool FitCameraBoundary(Tilemap map, int x0, int y0)
	{
		Scene scene = SceneManager.GetActiveScene();
		Transform boundary = null;
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			if (root.name == "cinemachine")
			{
				boundary = root.transform.Find("CameraBoundary");
				break;
			}
		}

		BoxCollider2D box = boundary != null ? boundary.GetComponent<BoxCollider2D>() : null;
		if (box == null)
		{
			return false;
		}

		Vector3 bottomLeft = map.CellToWorld(new Vector3Int(x0, y0, 0));
		Undo.RecordObject(boundary, "CameraBoundary");
		Undo.RecordObject(box, "CameraBoundary");
		boundary.position = new Vector3(bottomLeft.x + roomWidth * 0.5f, bottomLeft.y + roomHeight * 0.5f, 0f);
		box.offset = Vector2.zero;
		box.size = new Vector2(roomWidth, roomHeight);
		EditorUtility.SetDirty(box);
		return true;
	}
}
#endif
