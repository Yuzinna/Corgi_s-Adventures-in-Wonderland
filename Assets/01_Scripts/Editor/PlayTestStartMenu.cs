using UnityEditor;

/// <summary>
/// 메뉴 Tools/Corgi/Play Test/Start With All Abilities: World 씬을 바로 플레이할 때 모든 능력(AbilityIds 전부, 색 번짐은 슬라임 합류)을
/// 가진 채 시작할지 켜고 끈다(체크 표시). 값은 이 컴퓨터의 EditorPrefs에 남는다. 실제 적용은 PlayTestStartState(플레이 시작 직전)가 한다.
/// 플레이 중에 바꾸면 지금 플레이에도 바로 적용한다(World 씬이 아니어도).
/// </summary>
public static class PlayTestStartMenu
{
	private const string AllAbilitiesMenu = "Tools/Corgi/Play Test/Start With All Abilities";

	[MenuItem(AllAbilitiesMenu, false, 400)]
	private static void ToggleAllAbilities()
	{
		bool on = !EditorPrefs.GetBool(PlayTestStartState.AllAbilitiesKey, false);
		EditorPrefs.SetBool(PlayTestStartState.AllAbilitiesKey, on);
		if (EditorApplication.isPlaying)
		{
			PlayTestStartState.SetAllAbilities(on);
		}
	}

	[MenuItem(AllAbilitiesMenu, true)]
	private static bool ValidateAllAbilities()
	{
		Menu.SetChecked(AllAbilitiesMenu, EditorPrefs.GetBool(PlayTestStartState.AllAbilitiesKey, false));
		return true;
	}
}
