using System.Collections;
using UnityEngine;

/// <summary>
/// 진행 플래그를 켠다(GameFlags). 이미 켜져 있으면 아무 일도 없다(여러 번 실행해도 안전하다).
/// ID는 FlagIds의 상수 값을 쓴다. 목록에 없는 값을 쓰면 인스펙터에 경고가 뜬다.
/// </summary>
[AddComponentMenu("Corgi/Story/Set Flag Step")]
public class SetFlagStep : StoryStep
{
	[FlagId(FlagRole.Sets)] [SerializeField] private string flagId;

	public override IEnumerator Run(StoryContext context)
	{
		if (!string.IsNullOrEmpty(flagId))
		{
			GameFlags.Set(flagId);
		}

		yield break;
	}
}
