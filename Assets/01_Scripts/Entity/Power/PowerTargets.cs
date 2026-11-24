using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전원 신호를 보내는 쪽(PowerSwitch, ColorCrystal)이 공통으로 쓰는 "IPowerable 대상 목록" 처리.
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

	/// <summary>IPowerable이 아닌 대상을 경고하고 목록에서 비운다. OnValidate에서 부른다.</summary>
	public static void Validate(List<MonoBehaviour> targets, Object owner)
	{
		if (targets == null)
		{
			return;
		}

		for (int i = 0; i < targets.Count; i++)
		{
			if (targets[i] != null && !(targets[i] is IPowerable))
			{
				Debug.LogWarning($"[{owner.GetType().Name}] '{targets[i].name}'의 {targets[i].GetType().Name}은 IPowerable이 아니라 연결할 수 없습니다.", owner);
				targets[i] = null;
			}
		}
	}
}
