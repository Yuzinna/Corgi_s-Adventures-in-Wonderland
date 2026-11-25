using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 인스펙터에서 연결한 메서드를 부른다. 전용 단계를 만들 만큼은 아닌 일(기존 컴포넌트의 메서드 호출, 소리 재생,
/// 애니메이터 트리거 등)에 쓰는 탈출구다. 같은 일이 자주 필요해지면 StoryStep을 상속한 전용 단계로 만든다.
/// </summary>
[AddComponentMenu("Corgi/Story/Unity Event Step")]
public class UnityEventStep : StoryStep
{
	[SerializeField] private UnityEvent onRun;

	[Tooltip("부른 뒤 다음 단계로 가기 전에 기다리는 시간(초).")]
	[SerializeField] private float waitAfter;

	public override IEnumerator Run(StoryContext context)
	{
		onRun?.Invoke();

		if (waitAfter > 0f)
		{
			yield return new WaitForSeconds(waitAfter);
		}
	}
}
