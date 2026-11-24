using UnityEngine;

/// <summary>
/// 게임 시간(Time.timeScale)의 유일한 소유자. 프로젝트 어디서도 Time.timeScale을 직접 쓰지 않고 이 클래스를 거친다.
///
/// 시간을 멈추는 이유가 여러 개다(일시정지 메뉴, 하단 대화창, 재시작 연출). timeScale을 직접 쓰면 서로 덮어써서,
/// 예를 들어 일시정지 중에 대화창이 닫히면 시간이 다시 흐르거나 재시작 연출 중에 대화창이 닫히면 연출이 풀렸다.
/// 여기서는 멈추는 쪽(owner)을 각자 기억하고, 하나라도 멈춰 있으면 시간이 멈춰 있다(없으면 1배속).
/// - Freeze(this) / Unfreeze(this): 자기 몫의 정지를 건다/푼다. 같은 owner가 여러 번 걸어도 한 번으로 친다.
/// - ResetToNormal(): 화면 전환이나 메뉴로 나가면서 모든 정지를 풀고 1배속으로 되돌린다.
/// 일시정지 메뉴는 GameManager가 owner이고(GameManager.IsPaused), 대화창은 DialogueBox, 재시작 연출은 StageRestartManager가 owner다.
/// </summary>
public static class GameTime
{
	private static readonly OwnerLock Freezes = new OwnerLock(IsOwnerAlive);

	/// <summary>누구든 시간을 멈추고 있으면 true.</summary>
	public static bool IsFrozen => Freezes.IsLocked;

	/// <summary>이 owner가 시간을 멈추고 있는지.</summary>
	public static bool IsFrozenBy(object owner) => Freezes.IsHeldBy(owner);

	/// <summary>owner 몫의 정지를 건다.</summary>
	public static void Freeze(object owner)
	{
		Freezes.Acquire(owner);
		Apply();
	}

	/// <summary>owner 몫의 정지를 푼다. 다른 owner가 멈추고 있으면 시간은 계속 멈춰 있다. owner가 걸지 않았다면 아무 일도 없다.</summary>
	public static void Unfreeze(object owner)
	{
		Freezes.Release(owner);
		Apply();
	}

	/// <summary>모든 정지를 풀고 1배속으로 되돌린다. 씬을 떠나거나 메인 메뉴로 나가기 전에 부른다.</summary>
	public static void ResetToNormal()
	{
		Freezes.Clear();
		Apply();
	}

	private static void Apply()
	{
		Time.timeScale = Freezes.IsLocked ? 0f : 1f;
	}

	/// <summary>풀지 못한 채 파괴된 owner의 정지는 없는 것으로 본다.</summary>
	private static bool IsOwnerAlive(object owner)
	{
		return !(owner is Object unityObject) || unityObject != null;
	}

	// 도메인 리로드를 끈 에디터에서 이전 플레이의 owner가 남지 않게 한다.
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Freezes.Clear();
	}
}
