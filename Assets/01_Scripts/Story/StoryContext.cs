/// <summary>
/// StoryEvent가 단계(<see cref="StoryStep"/>)를 실행할 때 넘겨 주는 정보.
/// </summary>
public sealed class StoryContext
{
	/// <summary>지금 실행 중인 이벤트.</summary>
	public StoryEvent Event { get; }

	/// <summary>
	/// 이 이벤트를 일으킨 플레이어. 방에 플레이어가 없으면 null이다(대화창은 플레이어가 없으면 화면 위 알림으로 대신 보인다).
	/// </summary>
	public PlayerLogic Player { get; }

	public StoryContext(StoryEvent storyEvent, PlayerLogic player)
	{
		Event = storyEvent;
		Player = player;
	}
}
