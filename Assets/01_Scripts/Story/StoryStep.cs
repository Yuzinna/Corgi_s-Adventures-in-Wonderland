using System.Collections;
using UnityEngine;

/// <summary>
/// 이벤트(<see cref="StoryEvent"/>)의 한 단계. StoryEvent 오브젝트의 자식에 컴포넌트로 붙이면
/// 하이어라키 위에서 아래 순서대로 하나씩 실행된다. 단계 오브젝트나 컴포넌트를 꺼 두면 그 단계는 건너뛴다.
///
/// 새 단계를 만들 때: 이 클래스를 상속해서 Run을 구현한다. 끝날 때까지 기다려야 하면 yield return으로 기다리고,
/// 바로 끝나면 yield break로 끝낸다.
///  - 이동 잠금은 StoryEvent가 시퀀스 전체에 대해 걸고 풀어 주므로 단계에서 따로 걸지 않는다.
///  - Time.timeScale을 직접 쓰지 않는다(시간을 멈추려면 GameTime.Freeze/Unfreeze를 짝으로 쓴다).
///  - 단계에서 예외가 나면 로그만 남기고 그 단계를 건너뛴 채 다음 단계로 간다(코기가 갇히지 않는다).
/// </summary>
public abstract class StoryStep : MonoBehaviour
{
	/// <summary>이 단계를 실행한다. StoryEvent가 끝까지 구동한다.</summary>
	public abstract IEnumerator Run(StoryContext context);
}
