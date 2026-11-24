/// <summary>
/// 코드에서 쓰는 진행 플래그 ID 모음. 문자열 리터럴을 직접 쓰지 말고 여기에 상수를 추가해서 쓴다.
/// ID 규칙은 {분류}_{대상}_{상태}다. (<see cref="GameFlags"/> 참고)
/// </summary>
public static class FlagIds
{
	/// <summary>허브에서 슬라임을 만나 어깨 위 동료로 합류했다. 이후 구멍(심상의 틈)에 슬라임을 보낼 수 있다.</summary>
	public const string CompanionSlimeJoined = "companion_slime_joined";

	/// <summary>초원(챕터 1)을 끝냈다. 동굴(챕터 2)로 가는 문을 여는 조건이다. 켜는 쪽(초원 마지막 방)은 FlagPickup 등으로 이 ID를 쓴다.</summary>
	public const string AreaMeadowRestored = "area_meadow_restored";

	/// <summary>동굴(챕터 2)을 끝냈다. 허브의 분홍 산맥(챕터 3) 문을 여는 조건이다.</summary>
	public const string AreaCaveRestored = "area_cave_restored";

	/// <summary>분홍 산맥(챕터 3)을 끝냈다. 초원, 동굴과 함께 허브 꼭대기로 가는 봉인(FlagGate)을 여는 조건이다.</summary>
	public const string AreaPinkMountainRestored = "area_pinkmountain_restored";

	// 허브 주민(NpcDialogue)과의 대화 진행. 형식은 npc_{이름}_{상태}다.
	// greeted = 돌아온 뒤 첫 인사를 들었다, hint_given = 힌트를 들었다. 둘 다 켜지면 반복 대사만 나온다.
	public const string NpcBearGreeted = "npc_bear_greeted";
	public const string NpcBearHintGiven = "npc_bear_hint_given";
	public const string NpcFlashlightGreeted = "npc_flashlight_greeted";
	public const string NpcFlashlightHintGiven = "npc_flashlight_hint_given";
	public const string NpcBlanketGreeted = "npc_blanket_greeted";
	public const string NpcBlanketHintGiven = "npc_blanket_hint_given";

	/// <summary>
	/// 퍼즐 방을 한 번 풀었다(영구). 형식은 puzzle_{씬 이름}_solved다. 풀린 방은 다시 들어와도 보상 문이 처음부터 열려 있다.
	/// 퍼즐 오브젝트(상자, 스위치, 열쇠)는 방에 들어올 때마다 초기화되고 이 플래그만 남는다.
	/// </summary>
	public static string PuzzleSolved(string sceneName)
	{
		return "puzzle_" + sceneName + "_solved";
	}
}
