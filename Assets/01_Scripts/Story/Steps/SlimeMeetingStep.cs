using System.Collections;
using UnityEngine;

/// <summary>
/// 슬라임 공이 먼저 코기에게 통통 튀어 와서 합류하는 장면(<see cref="SlimeMeeting.PlayApproachMeeting"/>)을 끝까지 기다린다.
/// 허브에 슬라임 없이 들어오면(어느 문으로 오든) 초원으로 가기 전에 반드시 합류하게 하는 이벤트(HubRoom/HubEvents/SlimeMeeting_Forced)에 쓴다.
/// 이미 합류했거나 슬라임 공이 없으면 아무 일도 하지 않는다.
/// </summary>
[AddComponentMenu("Corgi/Story/Slime Meeting Step")]
public class SlimeMeetingStep : StoryStep
{
	[Tooltip("허브의 슬라임 공(HubRoom/Village/Slime_Meeting).")]
	[SerializeField] private SlimeMeeting meeting;

	public override IEnumerator Run(StoryContext context)
	{
		if (meeting == null || context.Player == null || GameFlags.Has(FlagIds.CompanionSlimeJoined))
		{
			yield break;
		}

		yield return meeting.PlayApproachMeeting(context.Player);
	}
}
