using UnityEditor;

/// <summary>
/// 메뉴 Tools/Corgi/Play Test/Start With All Abilities: World 씬을 바로 플레이할 때 모든 능력(AbilityIds 전부, 색 번짐은 슬라임 합류)을
/// 가진 채 시작할지 켜고 끈다(체크 표시). 값은 이 컴퓨터의 EditorPrefs에 남는다. 실제 적용은 PlayTestStartState(플레이 시작 직전)가 한다.
/// 플레이 중에 바꾸면 지금 플레이에도 바로 적용한다(World 씬이 아니어도).
/// 메뉴 Tools/Corgi/Play Test/Ability Tuning: 능력 수치 에셋(AbilityTuning)을 선택해 인스펙터에 띄운다(없으면 만든다).
/// </summary>
public static class PlayTestStartMenu
{
	private const string AllAbilitiesMenu = "Tools/Corgi/Play Test/Start With All Abilities";
	private const string TuningMenu = "Tools/Corgi/Play Test/Ability Tuning";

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

	[MenuItem(TuningMenu, false, 401)]
	private static void SelectAbilityTuning()
	{
		AbilityTuning tuning = AssetDatabase.LoadAssetAtPath<AbilityTuning>(AbilityTuning.AssetPath);
		if (tuning == null)
		{
			if (!AssetDatabase.IsValidFolder("Assets/Resources"))
			{
				AssetDatabase.CreateFolder("Assets", "Resources");
			}

			tuning = UnityEngine.ScriptableObject.CreateInstance<AbilityTuning>();
			AssetDatabase.CreateAsset(tuning, AbilityTuning.AssetPath);
			AssetDatabase.SaveAssets();
			UnityEngine.Debug.Log("[AbilityTuning] 코드 기본값으로 " + AbilityTuning.AssetPath + "을 만들었습니다.");
		}

		Selection.activeObject = tuning;
		EditorGUIUtility.PingObject(tuning);
	}
}
