using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine.SceneManagement;
#endif

/// <summary>
/// 에디터에서 World 씬을 바로 플레이할 때, 메뉴 Tools/Corgi/Play Test/Start With All Abilities를 켜 두면 모든 능력을 가진 채 시작한다.
/// 허브에서 슬라임을 만나기 전이나 능력을 얻기 전의 방을 손으로 시험할 때 쓴다. 씬에 아무것도 붙이지 않는다.
///
/// - "모든 능력"은 AbilityIds의 상수 전부다. 새 능력을 AbilityIds에 더하면 여기를 고치지 않아도 따라온다.
///   색 번짐은 능력 목록에 넣지 않고 슬라임 합류 플래그로 쓰므로(PlayerAbilities.Has), 그 플래그를 켠다(어깨 슬라임도 보인다).
///   획득 방식이 다른 능력(PlayerAbilities.Grant로 주지 않는 능력)이 생기면 SetAbility에 그 조건을 더한다.
/// - 켠 값은 이 컴퓨터의 EditorPrefs에 남아서, 끌 때까지 모든 플레이에 적용된다(시작할 때 콘솔에 알린다).
/// - 첫 씬이 Assets/00_Scenes/World/ 아래일 때만 적용한다. Last/ 맵, 메인 메뉴, 시놉시스는 그대로다.
///   메인 메뉴의 새 게임은 GameSession.Reset()으로 지우므로 새 게임 흐름도 그대로다.
/// - GameSession은 SubsystemRegistration 단계에서 비워지므로, 그 뒤인 BeforeSceneLoad에서 켠다(씬의 Awake보다 먼저).
/// 빌드에는 들어가지 않는다. 진행 플래그(챕터 클리어, 재료 등)는 켜지 않는다.
/// </summary>
public static class PlayTestStartState
{
	public const string AllAbilitiesKey = "Corgi.PlayTest.StartWithAllAbilities";

#if UNITY_EDITOR
	private const string WorldFolder = "Assets/00_Scenes/World/";

	public static bool StartWithAllAbilities => EditorPrefs.GetBool(AllAbilitiesKey, false);

	/// <summary>AbilityIds의 public const string 전부.</summary>
	public static List<string> AllAbilityIds()
	{
		List<string> ids = new List<string>();
		foreach (FieldInfo field in typeof(AbilityIds).GetFields(BindingFlags.Public | BindingFlags.Static))
		{
			if (field.IsLiteral && field.FieldType == typeof(string))
			{
				string id = (string)field.GetRawConstantValue();
				if (!string.IsNullOrEmpty(id))
				{
					ids.Add(id);
				}
			}
		}

		return ids;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void ApplyOnPlayStart()
	{
		if (!StartWithAllAbilities)
		{
			return;
		}

		string path = SceneManager.GetActiveScene().path;
		if (string.IsNullOrEmpty(path) || !path.StartsWith(WorldFolder, System.StringComparison.Ordinal))
		{
			return;
		}

		List<string> names = new List<string>();
		foreach (string id in AllAbilityIds())
		{
			SetAbility(id, true);
			names.Add(AbilityCatalog.DisplayName(id));
		}

		Debug.Log("[PlayTest] 모든 능력(" + string.Join(", ", names) + ")을 가진 채 시작합니다. 끄려면 메뉴 Tools/Corgi/Play Test.");
	}

	/// <summary>모든 능력을 주거나 거둔다. 플레이 중에 메뉴를 바꿀 때 쓴다.</summary>
	public static void SetAllAbilities(bool on)
	{
		foreach (string id in AllAbilityIds())
		{
			SetAbility(id, on);
		}
	}

	// 능력 하나를 주거나 거둔다. 획득 오브젝트가 아닌 다른 조건으로 쓰는 능력은 여기서 그 조건을 켠다.
	private static void SetAbility(string id, bool on)
	{
		if (id == AbilityIds.ColorBloom)
		{
			// 색 번짐은 슬라임 동료가 합류하면 쓴다(PlayerAbilities.Has). 합류 플래그를 켜야 어깨 슬라임도 나타난다.
			if (on)
			{
				GameFlags.Set(FlagIds.CompanionSlimeJoined);
			}
			else
			{
				GameFlags.Clear(FlagIds.CompanionSlimeJoined);
			}

			return;
		}

		if (on)
		{
			PlayerAbilities.Grant(id);
		}
		else
		{
			PlayerAbilities.Revoke(id);
		}
	}
#endif
}
