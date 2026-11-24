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
}
