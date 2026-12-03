using System.Collections;
using UnityEngine;

/// <summary>
/// 이 방의 다른 이벤트(<see cref="StoryEvent"/>)와 대화창이 모두 끝날 때까지 기다린다.
/// 방이 시작될 때 함께 시작하는 이벤트(허브 첫 입장 연출 HubIntro 등) 뒤에 이어서 나오게 할 때 이벤트의 첫 단계로 둔다.
/// 같은 순간에 시작한 이벤트를 놓치지 않게 settleSeconds만큼 먼저 기다린 뒤 살핀다.
/// 두 이벤트가 서로 이 단계로 상대를 기다리면 maxWaitSeconds까지 멈추므로, 순서가 정해진 쪽에만 둔다.
/// </summary>
[AddComponentMenu("Corgi/Story/Wait For Other Events Step")]
public class WaitForOtherEventsStep : StoryStep
{
	[Tooltip("다른 이벤트가 먼저 시작할 틈(초). 방이 시작될 때 같이 시작하는 이벤트를 놓치지 않게 한다.")]
	[SerializeField, Min(0f)] private float settleSeconds = 0.2f;

	[Tooltip("이보다 오래 기다리지 않는다(초). 0이면 끝날 때까지 기다린다.")]
	[SerializeField, Min(0f)] private float maxWaitSeconds = 20f;

	public override IEnumerator Run(StoryContext context)
	{
		float settled = 0f;
		while (settled < settleSeconds)
		{
			settled += Time.unscaledDeltaTime;
			yield return null;
		}

		StoryEvent self = context.Event;
		float waited = 0f;
		while (IsBusy(self) && (maxWaitSeconds <= 0f || waited < maxWaitSeconds))
		{
			waited += Time.unscaledDeltaTime;
			yield return null;
		}
	}

	private static bool IsBusy(StoryEvent self)
	{
		if (DialogueBox.IsOpen)
		{
			return true;
		}

		StoryEvent[] events = FindObjectsByType<StoryEvent>(FindObjectsSortMode.None);
		for (int i = 0; i < events.Length; i++)
		{
			if (events[i] != self && events[i].IsRunning)
			{
				return true;
			}
		}

		return false;
	}
}
