using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// 타일맵 충돌을 지금 칠해진 타일에 맞게 다시 만든다(TilemapCollider2D → 합친 CompositeCollider2D).
///
/// 왜 필요한가: 벽 타일맵(RootGrid/WallTilemap)은 TilemapCollider2D를 CompositeCollider2D로 합치고, 합친 모양은 씬 파일에 저장되어
/// 방을 불러올 때 그대로 쓰인다. 그런데 에디터에서 타일을 지운 뒤 합친 모양이 프리팹 인스턴스의 바뀐 값으로 기록되지 않으면
/// 타일만 저장되고 충돌은 지우기 전 모양으로 남아, 타일이 없는 자리에 보이지 않는 벽이 생긴다(progress.md 3-45장).
///
/// - 플레이: RoomInfo가 있는 방(탐험형)을 불러올 때마다 다시 만든다. 저장된 모양이 틀려도 게임에는 영향이 없다.
///   RoomInfo가 없는 기존 Last/ 맵은 그대로 둔다.
/// - 에디터: TilemapColliderWatcher(Editor)가 타일이 바뀌거나 Undo/Redo가 일어나면 다시 만들고 씬에 기록한다.
/// </summary>
public static class TilemapColliderRebuild
{
	private static readonly List<Vector2> s_points = new List<Vector2>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Install()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (HasRoomInfo(scene))
		{
			RebuildScene(scene);
		}
	}

	/// <summary>씬의 켜진 타일맵 충돌을 모두 다시 만든다. 합친 모양이 바뀐 타일맵 수를 돌려준다.</summary>
	public static int RebuildScene(Scene scene)
	{
		int changed = 0;
		if (!scene.IsValid() || !scene.isLoaded)
		{
			return changed;
		}

		foreach (GameObject root in scene.GetRootGameObjects())
		{
			foreach (TilemapCollider2D tilemapCollider in root.GetComponentsInChildren<TilemapCollider2D>())
			{
				if (Rebuild(tilemapCollider))
				{
					changed++;
				}
			}
		}

		return changed;
	}

	/// <summary>
	/// 타일맵 충돌 하나를 지금 타일에 맞춘다. 타일 변경을 바로 처리하고, 합친 충돌을 쓰면 합친 모양도 다시 만든다.
	/// 합친 모양이 바뀌었으면 true(합친 충돌을 쓰지 않거나 꺼져 있으면 false).
	/// </summary>
	public static bool Rebuild(TilemapCollider2D tilemapCollider)
	{
		if (tilemapCollider == null || !tilemapCollider.isActiveAndEnabled)
		{
			return false;
		}

		tilemapCollider.ProcessTilemapChanges();
		CompositeCollider2D composite = CompositeOf(tilemapCollider);
		if (composite == null)
		{
			return false;
		}

		int before = GeometryHash(composite);
		composite.GenerateGeometry();
		return GeometryHash(composite) != before;
	}

	/// <summary>이 타일맵 충돌이 합쳐지는 CompositeCollider2D. 합치지 않거나 꺼져 있으면 null.</summary>
	public static CompositeCollider2D CompositeOf(TilemapCollider2D tilemapCollider)
	{
		if (tilemapCollider == null || tilemapCollider.compositeOperation == Collider2D.CompositeOperation.None)
		{
			return null;
		}

		CompositeCollider2D composite = tilemapCollider.composite;
		return composite != null && composite.isActiveAndEnabled ? composite : null;
	}

	/// <summary>합친 충돌 모양의 지문(경로 수, 점 수, 점 좌표를 1/1000칸 단위로). 모양이 바뀌었는지 비교하는 데 쓴다.</summary>
	public static int GeometryHash(CompositeCollider2D composite)
	{
		unchecked
		{
			int hash = 17;
			int paths = composite.pathCount;
			hash = hash * 31 + paths;
			for (int i = 0; i < paths; i++)
			{
				composite.GetPath(i, s_points);
				hash = hash * 31 + s_points.Count;
				for (int j = 0; j < s_points.Count; j++)
				{
					hash = hash * 31 + Mathf.RoundToInt(s_points[j].x * 1000f);
					hash = hash * 31 + Mathf.RoundToInt(s_points[j].y * 1000f);
				}
			}

			return hash;
		}
	}

	private static bool HasRoomInfo(Scene scene)
	{
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			if (root.GetComponentInChildren<RoomInfo>(true) != null)
			{
				return true;
			}
		}

		return false;
	}
}
