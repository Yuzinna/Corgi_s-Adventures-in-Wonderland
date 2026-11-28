/// <summary>
/// 카메라를 가져가는 연출(구멍 20초 만료 장면, 클리어 도어가 열리는 장면)이 동시에 둘 이상 돌지 않게 하는 소유권 잠금.
/// 연출을 시작하는 쪽이 TryAcquire로 잠금을 얻고, 끝나면 Release한다. 같은 소유자는 다시 얻을 수 있다.
/// SwitchLogic와 ClearDoor가 함께 쓰므로 어느 한쪽의 파일에 두지 않는다.
/// </summary>
public static class CameraFocusSequenceLock
{
	private static object _owner;

	public static bool TryAcquire(object owner)
	{
		if (owner == null)
		{
			return false;
		}

		// 풀지 못한 채 파괴된 소유자(방을 떠나며 지워진 연출 등)의 잠금은 없는 것으로 본다.
		if (_owner is UnityEngine.Object unityOwner && unityOwner == null)
		{
			_owner = null;
		}

		if (_owner == null || _owner == owner)
		{
			_owner = owner;
			return true;
		}

		return false;
	}

	public static void Release(object owner)
	{
		if (_owner == owner)
		{
			_owner = null;
		}
	}
}
