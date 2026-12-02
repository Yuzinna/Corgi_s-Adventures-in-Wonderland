using UnityEditor;

/// <summary>
/// 메뉴 Tools/Corgi/Play Test/Start With All Abilities: World 씬을 바로 플레이할 때 모든 능력(AbilityIds 전부, 색 번짐은 슬라임 합류)을
/// 가진 채 시작할지 켜고 끈다(체크 표시). 값은 이 컴퓨터의 EditorPrefs에 남는다. 실제 적용은 PlayTestStartState(플레이 시작 직전)가 한다.
/// 플레이 중에 바꾸면 지금 플레이에도 바로 적용한다(World 씬이 아니어도).
/// 메뉴 Tools/Corgi/Play Test/Ability Tuning: 능력 수치 에셋(AbilityTuning)을 선택해 인스펙터에 띄운다(없으면 만든다).
/// 메뉴 Tools/Corgi/Play Test/Game Sounds: 어디서나 같은 효과음 모음(GameSounds)을 같은 방식으로 띄운다.
/// </summary>
public static class PlayTestStartMenu
{
	private const string AllAbilitiesMenu = "Tools/Corgi/Play Test/Start With All Abilities";
	private const string TuningMenu = "Tools/Corgi/Play Test/Ability Tuning";
	private const string SoundsMenu = "Tools/Corgi/Play Test/Game Sounds";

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

	/// <summary>어디서나 같은 효과음 모음(GameSounds, progress.md 3-97장)을 선택해 인스펙터에 띄운다(없으면 빈 에셋을 만든다).</summary>
	[MenuItem(SoundsMenu, false, 402)]
	private static void SelectGameSounds()
	{
		GameSounds sounds = AssetDatabase.LoadAssetAtPath<GameSounds>(GameSounds.AssetPath);
		if (sounds == null)
		{
			if (!AssetDatabase.IsValidFolder("Assets/Resources"))
			{
				AssetDatabase.CreateFolder("Assets", "Resources");
			}

			sounds = UnityEngine.ScriptableObject.CreateInstance<GameSounds>();
			FillDefaultSounds(sounds);
			AssetDatabase.CreateAsset(sounds, GameSounds.AssetPath);
			AssetDatabase.SaveAssets();
			UnityEngine.Debug.Log("[GameSounds] 기본 소리로 " + GameSounds.AssetPath + "을 만들었습니다.");
		}

		Selection.activeObject = sounds;
		EditorGUIUtility.PingObject(sounds);
	}

	/// <summary>처음 고른 기본 소리(progress.md 3-97장, 시험 방 Test_Sounds의 1순위). 파일 이름(확장자 없이)으로 찾는다.</summary>
	public static void FillDefaultSounds(GameSounds sounds)
	{
		Set(sounds.gravityFlip, "LoftSwoosh");
		Set(sounds.bloomOn, "Magic1");
		Set(sounds.bloomOff, "Fx");
		Set(sounds.bloomDenied, "Cancel");
		Set(sounds.abilityGet, "Success3");
		Set(sounds.save, "Success1");
		Set(sounds.villagerRescued, "Success2");
		Set(sounds.doorEnter, "문1", startAt: 0.65f); // 앞 0.7초쯤이 무음이다.
		Set(sounds.doorLocked, "KoalaLocked");
		Set(sounds.dialogueNext, "Menu1");
		Set(sounds.dialogueType, "Voice4", 0.6f);
		sounds.typeEveryCharacters = 2;
		FillDeviceAndRiftSounds(sounds);
	}

	/// <summary>2단계 뒷부분의 기본 소리(색 장치, 틈과 허브, progress.md 3-97장).</summary>
	public static void FillDeviceAndRiftSounds(GameSounds sounds)
	{
		Set(sounds.crystalOn, "LoftGlassyTap");
		Set(sounds.crystalOff, "LoftSpoon");
		Set(sounds.poweredGateOpen, "Scrape-wav");
		Set(sounds.poweredGateClose, "LoftThump");
		Set(sounds.moverStart, "기계음5", startAt: 0.5f); // 앞 0.5초쯤이 무음이다.
		Set(sounds.moverStop, "LoftBump");
		Set(sounds.colorObjectWake, "LoftBubble");
		Set(sounds.colorObjectSleep, "LoftTape");
		sounds.colorObjectInterval = 0.15f;
		Set(sounds.riftSeal, "Explosion");
		Set(sounds.colorWave, "Magic3");
		Set(sounds.colorReveal, "Secret1");
		Set(sounds.areaRestored, "Retro Success Melody 04 - electric piano 2");
	}

	private static void Set(GameSounds.Sound sound, string clipName, float volume = 1f, float startAt = 0f)
	{
		sound.clip = null;
		foreach (string guid in AssetDatabase.FindAssets(clipName + " t:AudioClip"))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			if (System.IO.Path.GetFileNameWithoutExtension(path) == clipName)
			{
				sound.clip = AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>(path);
				break;
			}
		}

		if (sound.clip == null)
		{
			UnityEngine.Debug.LogWarning("[GameSounds] 소리 파일을 찾지 못했습니다: " + clipName);
		}

		sound.volume = volume;
		sound.startAt = startAt;
	}
}
