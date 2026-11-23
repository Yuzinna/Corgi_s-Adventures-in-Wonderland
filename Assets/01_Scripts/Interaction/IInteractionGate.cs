/// <summary>
/// "지금 상호작용할 수 있는가"를 스스로 관리하는 상호작용 대상(IInteractable)이 함께 구현하는 인터페이스.
/// 플레이어가 E를 눌러 가장 가까운 대상을 고른 뒤(PlayerLogic.OnInputInteract) CanInteract가 false면
/// Interact를 부르지 않고, OnInteractBlocked로 대상 고유의 반응(효과음, 문 흔들림 등)을 내고
/// 같은 오브젝트의 InteractionDialogue(없으면 BlockedFallbackLine)로 하단 대화창을 띄운다.
/// 그래서 대상마다 대화창 호출 코드를 따로 들고 있을 필요가 없다.
/// </summary>
public interface IInteractionGate
{
	/// <summary>지금 상호작용할 수 있다. false면 막힌 상태로 처리된다.</summary>
	bool CanInteract(PlayerLogic player);

	/// <summary>막혔을 때 대상 고유의 반응(효과음, 문 흔들림 등). 대화창은 호출하는 쪽이 띄운다.</summary>
	void OnInteractBlocked(PlayerLogic player);

	/// <summary>같은 오브젝트에 InteractionDialogue(막힘 문구)가 없을 때 대신 보일 기본 문구.</summary>
	string BlockedFallbackLine { get; }
}
