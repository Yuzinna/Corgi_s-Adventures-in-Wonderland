using UnityEngine;

/// <summary>플레이어의 물리 쿼리(PlayerLogic와 그 협력 객체들)가 공통으로 쓰는 도우미.</summary>
public static class PlayerPhysics
{
	/// <summary>
	/// 모든 물리 쿼리에 쓰는 필터. NoFilter로 시작해 트리거 포함 여부를 기존 기본 동작(포함)과 같게 유지하고,
	/// 트리거 제외는 각 호출부의 isTrigger 검사가 맡는다.
	/// </summary>
	public static ContactFilter2D CreateFilter(LayerMask mask)
	{
		ContactFilter2D filter = ContactFilter2D.noFilter;
		filter.SetLayerMask(mask);
		return filter;
	}
}
