using UnityEngine;

/// <summary>
/// PlayerStart 프리팹의 초록 발바닥 상자는 에디터에서 시작 자리를 보려는 표식이다.
/// 탐험형 방(RoomInfo가 있는 방)에서는 플레이 중에 숨긴다. 에디터에서는 그대로 보인다.
/// RoomInfo가 없는 기존 맵(Last/ 등)은 예전 모습 그대로 둔다.
/// </summary>
[DisallowMultipleComponent]
public class PlayerStartMarker : MonoBehaviour
{
	private void Start()
	{
		if (RoomInfo.Current == null)
		{
			return;
		}

		foreach (SpriteRenderer marker in GetComponentsInChildren<SpriteRenderer>(true))
		{
			marker.enabled = false;
		}
	}
}
