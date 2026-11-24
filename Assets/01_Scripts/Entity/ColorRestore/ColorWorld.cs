using UnityEngine;

/// <summary>
/// 색에 반응하는 사물이 공통으로 쓰는 조회. 월드 좌표 한 점에 색이 돌아왔는지(코기의 색 번짐 또는 구멍으로 돌아온 전체 색)를 본다.
/// 새 "색에 반응하는 사물"은 전역 값(<see cref="WorldColorStateManager.ColorRestoreAmount"/>) 대신 이 조회를 쓴다.
/// </summary>
public static class ColorWorld
{
	/// <summary>월드 좌표 한 점의 색 복원 정도(0 회색 ~ 1 원색). 색 매니저가 없으면 0.</summary>
	public static float AmountAt(Vector3 worldPosition)
	{
		WorldColorStateManager manager = WorldColorStateManager.Instance;
		return manager != null ? manager.GetRestoreAmountAt(worldPosition) : 0f;
	}
}
