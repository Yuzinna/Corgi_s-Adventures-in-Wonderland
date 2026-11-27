using UnityEngine;

/// <summary>
/// 조사할 수 있는 물건(캐비닛, 책상, 떨어진 물품 등). 가까이서 E를 누르면 게임이 멈추고 하단 대화창에 문구가 뜬다.
/// 문구는 같은 오브젝트의 InteractionDialogue(Lines)에 적는다(이 컴포넌트를 붙이면 자동으로 함께 붙는다).
/// 같은 오브젝트에 Collider2D가 있고 레이어가 Interactable이어야 플레이어의 E 탐색에 잡힌다(Reset이 맞춰 준다).
/// 프리팹: Assets/04_Prefabs/Prefabs/World/ExamineSpot (메뉴 Corgi/Setup Dialogue Box로 생성).
/// 조사할 수 있다는 것이 보이도록 시작할 때 InteractSparkle(반짝이는 작은 도트)을 스스로 붙인다(showSparkle).
/// </summary>
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(InteractionDialogue))]
public class ExamineObject : MonoBehaviour, IInteractable
{
	[Tooltip("조사할 수 있다는 표시(반짝이는 작은 도트)를 띄운다. 일부러 숨겨 두고 싶은 오브젝트만 끈다.")]
	[SerializeField] private bool showSparkle = true;

	private InteractionDialogue _dialogue;

	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void Awake()
	{
		if (showSparkle && GetComponent<InteractSparkle>() == null)
		{
			gameObject.AddComponent<InteractSparkle>();
		}
	}

	public void Interact(PlayerLogic player)
	{
		if (_dialogue == null)
		{
			_dialogue = GetComponent<InteractionDialogue>();
		}

		_dialogue.ShowLines(player);
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.9f);
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
		}
	}
}
