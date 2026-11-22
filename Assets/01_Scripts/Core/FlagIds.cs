/// <summary>
/// 코드에서 쓰는 진행 플래그 ID 모음. 문자열 리터럴을 직접 쓰지 말고 여기에 상수를 추가해서 쓴다.
/// ID 규칙은 {분류}_{대상}_{상태}다. (<see cref="GameFlags"/> 참고)
/// </summary>
public static class FlagIds
{
	/// <summary>허브에서 슬라임을 만나 어깨 위 동료로 합류했다. 이후 구멍(심상의 틈)에 슬라임을 보낼 수 있다.</summary>
	public const string CompanionSlimeJoined = "companion_slime_joined";
}
