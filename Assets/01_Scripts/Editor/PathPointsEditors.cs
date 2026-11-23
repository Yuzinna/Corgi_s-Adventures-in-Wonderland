using UnityEditor;
using UnityEngine;

/// <summary>
/// 경로형 장애물(RailSaw의 경로, ElectricBarrierPath)의 꼭짓점을 씬 뷰에서 끌어 옮기는 핸들.
/// 점은 0.5칸 단위로 붙는다. 인스펙터는 기본 그대로다(점 추가와 삭제는 Points 목록에서 한다).
/// </summary>
internal static class PathPointsHandles
{
	private const float Snap = 0.5f;

	public static void Draw(Component owner, SerializedObject so, int minPoints)
	{
		SerializedProperty points = so.FindProperty("points");
		if (points == null || points.arraySize < minPoints)
		{
			return;
		}

		so.Update();
		Transform t = owner.transform;
		Color previous = Handles.color;
		Handles.color = new Color(1f, 0.9f, 0.3f, 1f);

		for (int i = 0; i < points.arraySize; i++)
		{
			SerializedProperty element = points.GetArrayElementAtIndex(i);
			Vector3 world = t.TransformPoint(element.vector2Value);
			float size = HandleUtility.GetHandleSize(world) * 0.12f;

			EditorGUI.BeginChangeCheck();
			Vector3 moved = Handles.FreeMoveHandle(world, size, Vector3.zero, Handles.DotHandleCap);
			Handles.Label(world + Vector3.up * size * 2.5f, i.ToString());
			if (EditorGUI.EndChangeCheck())
			{
				Vector3 local = t.InverseTransformPoint(moved);
				element.vector2Value = new Vector2(
					Mathf.Round(local.x / Snap) * Snap,
					Mathf.Round(local.y / Snap) * Snap);
				so.ApplyModifiedProperties();
			}
		}

		Handles.color = previous;
	}
}

[CustomEditor(typeof(RailSaw))]
[CanEditMultipleObjects]
internal class RailSawPathEditor : Editor
{
	private void OnSceneGUI()
	{
		// 점이 2개 이상일 때만 경로로 쓰이므로 그때만 핸들을 보인다.
		PathPointsHandles.Draw((Component)target, serializedObject, 2);
	}
}

[CustomEditor(typeof(ElectricBarrierPath))]
[CanEditMultipleObjects]
internal class ElectricBarrierPathEditor : Editor
{
	private void OnSceneGUI()
	{
		PathPointsHandles.Draw((Component)target, serializedObject, 1);
	}
}
