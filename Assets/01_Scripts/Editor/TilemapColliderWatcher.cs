using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 에디터에서 타일을 칠하거나 지울 때 타일 충돌(합친 CompositeCollider2D)이 타일과 어긋난 채 저장되지 않게 한다.
///
/// 문제: 벽 타일맵은 RootGrid 프리팹의 인스턴스라서, 합친 충돌을 다시 만들어도(GenerateGeometry) 프리팹 인스턴스의 바뀐 값으로
/// 기록하지 않으면 씬에 저장되지 않는다. 타일은 Undo 기록 덕분에 저장되고 충돌만 옛 모양으로 남아, 타일을 지운 자리에
/// 보이지 않는 벽이 생겼다(플레이 모드도 저장된 모양을 읽는다). Room Builder 칠하기, Unity 타일 팔레트, Undo/Redo 모두 해당한다.
///
/// 하는 일: 타일이 바뀌면(Tilemap.tilemapTileChanged) 또는 Undo/Redo 뒤에 그 타일맵의 충돌을 다시 만들고
/// (TilemapColliderRebuild.Rebuild, 떼었다 붙이기 포함), PrefabUtility.RecordPrefabInstancePropertyModifications로 기록한다. 한 프레임에 모아 한 번만 한다.
/// 타일 충돌을 껐다 켜서(enabled) 갱신하지 않는다. 지운 타일의 충돌이 영영 남는다(progress.md 3-51장).
/// 이미 틀어진 방은 메뉴 Tools/Corgi/Rebuild Tile Colliders(열린 씬) 또는 ... (All World Rooms)로 고친다.
/// 플레이 중에는 아무것도 하지 않는다(플레이에서는 TilemapColliderRebuild가 방을 불러올 때 맞춘다).
/// </summary>
[InitializeOnLoad]
public static class TilemapColliderWatcher
{
	private const string Tag = "[TilemapColliders] ";
	private const string WorldFolder = "Assets/00_Scenes/World";

	private static readonly HashSet<Tilemap> s_pending = new HashSet<Tilemap>();

	// 타일맵별로 마지막으로 충돌을 맞췄을 때의 타일 지문. Undo/Redo 뒤에 타일이 바뀐 타일맵만 다시 만들기 위해 쓴다.
	private static readonly Dictionary<int, int> s_signatures = new Dictionary<int, int>();

	private static bool s_scheduled;
	private static bool s_rebuilding;

	static TilemapColliderWatcher()
	{
		Tilemap.tilemapTileChanged -= OnTilesChanged;
		Tilemap.tilemapTileChanged += OnTilesChanged;
		Undo.undoRedoPerformed -= OnUndoRedo;
		Undo.undoRedoPerformed += OnUndoRedo;
	}

	// ------------------------------------------------------------------ 자동

	private static void OnTilesChanged(Tilemap map, Tilemap.SyncTile[] tiles)
	{
		if (s_rebuilding || map == null || EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(map))
		{
			return;
		}

		if (map.GetComponent<TilemapCollider2D>() == null)
		{
			return;
		}

		s_pending.Add(map);
		Schedule();
	}

	private static void OnUndoRedo()
	{
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			return;
		}

		foreach (TilemapCollider2D tilemapCollider in CollidersInOpenScenes())
		{
			Tilemap map = tilemapCollider.GetComponent<Tilemap>();
			if (map == null)
			{
				continue;
			}

			// 처음 보는 타일맵이거나 타일이 바뀐 타일맵만 다시 만든다(관계없는 Undo마다 큰 방을 다시 만들지 않도록).
			if (!s_signatures.TryGetValue(map.GetInstanceID(), out int signature) || signature != TileSignature(map))
			{
				s_pending.Add(map);
			}
		}

		Schedule();
	}

	private static void Schedule()
	{
		if (s_scheduled || s_pending.Count == 0)
		{
			return;
		}

		s_scheduled = true;
		EditorApplication.delayCall += Flush;
	}

	private static void Flush()
	{
		s_scheduled = false;
		if (EditorApplication.isPlayingOrWillChangePlaymode)
		{
			s_pending.Clear();
			return;
		}

		Tilemap[] maps = new Tilemap[s_pending.Count];
		s_pending.CopyTo(maps);
		s_pending.Clear();
		foreach (Tilemap map in maps)
		{
			RebuildAndRecord(map);
		}
	}

	/// <summary>
	/// 타일맵 하나의 충돌을 지금 타일에 맞게 다시 만들고 씬에 기록한다. 합친 충돌 모양이 바뀌었으면 true.
	/// 모양이 그대로여도 프리팹 인스턴스 기록은 한다(메모리에는 맞는데 씬에 기록되지 않은 경우를 고치기 위해).
	/// 기록이 바뀌었거나 모양이 바뀌었으면 씬을 수정됨(*)으로 만든다.
	/// </summary>
	public static bool RebuildAndRecord(Tilemap map)
	{
		if (map == null || EditorUtility.IsPersistent(map))
		{
			return false;
		}

		TilemapCollider2D tilemapCollider = map.GetComponent<TilemapCollider2D>();
		if (tilemapCollider == null)
		{
			return false;
		}

		// 떼었다 붙여서 다시 만든다(reattach). 이미 틀어진 충돌(예전 Room Builder가 타일 충돌을 껐다 켜서 지운 타일이 남은 것)도 바로잡는다.
		bool geometryChanged;
		s_rebuilding = true;
		try
		{
			geometryChanged = TilemapColliderRebuild.Rebuild(tilemapCollider, true);
		}
		finally
		{
			s_rebuilding = false;
		}

		s_pending.Remove(map);   // 방금 맞췄으니 다음 프레임에 같은 타일맵을 또 만들지 않는다(Room Builder가 칠한 직후 부를 때).
		s_signatures[map.GetInstanceID()] = TileSignature(map);

		CompositeCollider2D composite = TilemapColliderRebuild.CompositeOf(tilemapCollider);
		if (composite == null)
		{
			return false;
		}

		bool recordChanged = false;
		if (PrefabUtility.IsPartOfPrefabInstance(composite))
		{
			int recordedBefore = ModificationsHash(composite);
			PrefabUtility.RecordPrefabInstancePropertyModifications(composite);
			recordChanged = ModificationsHash(composite) != recordedBefore;
		}

		if (geometryChanged || recordChanged)
		{
			EditorUtility.SetDirty(composite);
			Scene scene = map.gameObject.scene;
			if (scene.IsValid())
			{
				EditorSceneManager.MarkSceneDirty(scene);
			}
		}

		return geometryChanged;
	}

	// 이 오브젝트가 속한 프리팹 인스턴스에 기록된 수정 목록(씬에 저장되는 값)의 지문.
	// 기록 전후로만 비교하므로 목록 전체를 본다(그 사이에 바뀌는 것은 이 컴포넌트의 값뿐이다).
	private static int ModificationsHash(Object instanceObject)
	{
		PropertyModification[] modifications = PrefabUtility.GetPropertyModifications(instanceObject);
		unchecked
		{
			int hash = 17;
			if (modifications == null)
			{
				return hash;
			}

			foreach (PropertyModification modification in modifications)
			{
				if (modification == null)
				{
					continue;
				}

				hash = hash * 31 + (modification.target != null ? modification.target.GetInstanceID() : 0);
				hash = hash * 31 + (modification.propertyPath?.GetHashCode() ?? 0);
				hash = hash * 31 + (modification.value?.GetHashCode() ?? 0);
			}

			return hash;
		}
	}

	// 타일맵의 칸과 타일 에셋으로 만든 지문. 같은 자리에 같은 타일이면 충돌도 같다.
	private static int TileSignature(Tilemap map)
	{
		BoundsInt bounds = map.cellBounds;
		TileBase[] tiles = map.GetTilesBlock(bounds);
		unchecked
		{
			int hash = bounds.GetHashCode();
			for (int i = 0; i < tiles.Length; i++)
			{
				hash = hash * 31 + (tiles[i] != null ? tiles[i].GetInstanceID() : 0);
			}

			return hash;
		}
	}

	private static IEnumerable<TilemapCollider2D> CollidersInOpenScenes()
	{
		for (int i = 0; i < SceneManager.sceneCount; i++)
		{
			Scene scene = SceneManager.GetSceneAt(i);
			if (!scene.isLoaded)
			{
				continue;
			}

			foreach (TilemapCollider2D tilemapCollider in CollidersIn(scene))
			{
				yield return tilemapCollider;
			}
		}
	}

	private static IEnumerable<TilemapCollider2D> CollidersIn(Scene scene)
	{
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			foreach (TilemapCollider2D tilemapCollider in root.GetComponentsInChildren<TilemapCollider2D>(true))
			{
				yield return tilemapCollider;
			}
		}
	}

	private static int RebuildScene(Scene scene)
	{
		int changed = 0;
		foreach (TilemapCollider2D tilemapCollider in new List<TilemapCollider2D>(CollidersIn(scene)))
		{
			if (RebuildAndRecord(tilemapCollider.GetComponent<Tilemap>()))
			{
				changed++;
			}
		}

		return changed;
	}

	// ------------------------------------------------------------------ 메뉴

	[MenuItem("Tools/Corgi/Rebuild Tile Colliders")]
	public static void RebuildOpenScenes()
	{
		if (EditorApplication.isPlaying)
		{
			Debug.LogWarning(Tag + "플레이 중에는 실행하지 않습니다.");
			return;
		}

		int changed = 0;
		for (int i = 0; i < SceneManager.sceneCount; i++)
		{
			Scene scene = SceneManager.GetSceneAt(i);
			if (scene.isLoaded)
			{
				changed += RebuildScene(scene);
			}
		}

		Debug.Log(Tag + (changed > 0
			? $"타일맵 {changed}개의 충돌이 타일과 달라서 다시 만들었습니다. 씬을 저장하세요."
			: "열린 씬의 타일맵 충돌이 타일과 맞습니다. 씬에 기록된 값만 고쳐졌다면 씬이 수정됨(*)으로 바뀌니 저장하세요."));
	}

	[MenuItem("Tools/Corgi/Rebuild Tile Colliders (All World Rooms)")]
	public static void RebuildAllWorldRooms()
	{
		if (EditorApplication.isPlaying)
		{
			Debug.LogWarning(Tag + "플레이 중에는 실행하지 않습니다.");
			return;
		}

		int scenes = 0;
		List<string> fixedRooms = new List<string>();
		foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { WorldFolder }))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			Scene scene = SceneManager.GetSceneByPath(path);
			bool wasOpen = scene.IsValid() && scene.isLoaded;
			if (!wasOpen)
			{
				scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
			}

			scenes++;

			// 새로 연 씬은 메모리가 곧 저장된 내용이므로, 충돌 모양이 실제로 바뀐 방만 저장한다
			// (값의 표기만 달라진 방까지 다시 저장해 관계없는 값이 다시 써지는 일을 막는다).
			int changed = RebuildScene(scene);
			if (changed > 0)
			{
				// 이미 열려 있던 씬은 사용자가 고치던 중일 수 있으니 저장하지 않고 수정됨(*)으로만 둔다.
				if (wasOpen)
				{
					fixedRooms.Add(scene.name + " (열려 있어서 저장하지 않음, 직접 저장)");
				}
				else
				{
					EditorSceneManager.SaveScene(scene);
					fixedRooms.Add(scene.name);
				}
			}

			if (!wasOpen)
			{
				EditorSceneManager.CloseScene(scene, true);
			}
		}

		Debug.Log(Tag + $"World 씬 {scenes}개를 검사했습니다. " + (fixedRooms.Count > 0
			? "충돌을 다시 만든 방: " + string.Join(", ", fixedRooms)
			: "모든 방의 타일맵 충돌이 타일과 맞습니다."));
	}
}
