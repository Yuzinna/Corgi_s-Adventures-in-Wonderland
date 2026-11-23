/// <summary>
/// 능력 ID 모음. 능력을 얻으면 <see cref="GameSession.Abilities"/>에 이 ID가 들어가고, 같은 ID의 플래그도 함께 켜진다
/// (그래서 RoomExit.requiredFlagId 같은 플래그 조건에 능력 ID를 그대로 쓸 수 있다). 문자열 리터럴을 직접 쓰지 말고 여기 상수를 쓴다.
/// </summary>
public static class AbilityIds
{
	/// <summary>거꾸로 발바닥: 버튼으로 중력을 뒤집는다. 뒤집은 뒤 착지해야 다시 쓸 수 있다.</summary>
	public const string GravityFlip = "ability_gravity_flip";
}
