/// <summary>
/// 능력 ID 모음. 능력을 얻으면 <see cref="GameSession.Abilities"/>에 이 ID가 들어가고, 같은 ID의 플래그도 함께 켜진다
/// (그래서 RoomExit.requiredFlagId 같은 플래그 조건에 능력 ID를 그대로 쓸 수 있다). 문자열 리터럴을 직접 쓰지 말고 여기 상수를 쓴다.
/// </summary>
public static class AbilityIds
{
	/// <summary>거꾸로 발바닥: 버튼으로 중력을 뒤집는다. 뒤집은 뒤 착지해야 다시 쓸 수 있다.</summary>
	public const string GravityFlip = "ability_gravity_flip";

	/// <summary>
	/// 색 번짐: 한 번 누르면 켜져서(토글) 코기 주변 반경에 색이 돌아오고 그 안의 사물이 깨어난다. 게이지가 다하면 저절로 꺼지고, 다시 누르면 일찍 끈다.
	/// 별도 획득 오브젝트 없이 슬라임 동료가 합류하면(<see cref="FlagIds.CompanionSlimeJoined"/>) 쓸 수 있다.
	/// </summary>
	public const string ColorBloom = "ability_color_bloom";
}
