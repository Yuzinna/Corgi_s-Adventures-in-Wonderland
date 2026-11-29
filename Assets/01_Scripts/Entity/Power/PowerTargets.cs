using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전원 신호를 보내는 쪽(PowerSwitch, ColorCrystal, PressurePlate)이 공통으로 쓰는 "IPowerable 대상 목록" 처리.
/// 인스펙터는 인터페이스를 끌어다 놓을 수 없어서 대상 목록이 List&lt;MonoBehaviour&gt;로 직렬화돼 있다.
/// 신호를 보내는 일과 목록 검증을 한곳에 두어, 새 신호원이 생겨도 같은 코드를 복사하지 않게 한다.
/// </summary>
public static class PowerTargets
{
	/// <summary>목록에서 IPowerable인 대상 모두에게 신호를 보낸다. 비어 있거나 IPowerable이 아닌 칸은 건너뛴다.</summary>
	public static void Send(List<MonoBehaviour> targets, bool powered)
	{
		if (targets == null)
		{
			return;
		}

		for (int i = 0; i < targets.Count; i++)
		{
			IPowerable target = targets[i] as IPowerable;
			if (target != null)
			{
				target.SetPowered(powered);
			}
		}
	}

	/// <summary>
	/// IPowerable이 아닌 대상을 고치거나 비운다. OnValidate에서 부른다.
	/// 오브젝트를 칸에 끌어다 놓으면 Unity는 그 오브젝트의 첫 번째 컴포넌트를 넣는다(쇠창살 루트는 CinemachineImpulseSource가 IronGate보다 앞이다).
	/// 그래서 같은 오브젝트에 IPowerable 컴포넌트가 있으면 그것으로 바꿔 넣고, 없을 때만 경고하고 비운다.
	/// </summary>
	public static void Validate(List<MonoBehaviour> targets, Object owner)
	{
		if (targets == null)
		{
			return;
		}

		bool changed = false;
		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] == null || targets[i] is IPowerable)
			{
				continue;
			}

			MonoBehaviour powerable = FindPowerable(targets[i].gameObject);
			if (powerable == null)
			{
				Debug.LogWarning($"[{owner.GetType().Name}] '{targets[i].name}'에는 IPowerable 컴포넌트가 없어 연결할 수 없습니다.", owner);
			}

			targets[i] = powerable;
			changed = true;
		}

#if UNITY_EDITOR
		// OnValidate에서 바꾼 값은 프리팹 인스턴스(레버는 대개 프리팹)의 덮어쓰기에 기록되지 않아 저장하면 옛값이 남는다.
		// 불러오는 중일 수도 있어 OnValidate 안에서 바로 하지 않고 다음 에디터 틱에 기록한다.
		if (changed && owner != null && UnityEditor.PrefabUtility.IsPartOfPrefabInstance(owner))
		{
			UnityEditor.EditorApplication.delayCall += () =>
			{
				if (owner != null)
				{
					UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
				}
			};
		}
#endif
	}

	private static MonoBehaviour FindPowerable(GameObject go)
	{
		MonoBehaviour[] behaviours = go.GetComponents<MonoBehaviour>();
		for (int i = 0; i < behaviours.Length; i++)
		{
			if (behaviours[i] is IPowerable)
			{
				return behaviours[i];
			}
		}

		return null;
	}
}
