using UnityEngine;

/// <summary>
/// 조사할 수 있는 물건(캐비닛, 책상, 떨어진 물품 등). 가까이서 E를 누르면 게임이 멈추고 하단 대화창에 문구가 뜬다.
/// 같은 오브젝트에 Collider2D가 있고 레이어가 Interactable이어야 플레이어의 E 탐색에 잡힌다(Reset이 맞춰 준다).
/// 프리팹: Assets/04_Prefabs/Prefabs/World/ExamineSpot (메뉴 Corgi/Setup Dialogue Box로 생성).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ExamineObject : MonoBehaviour, IInteractable
{
	[Tooltip("대화창에 한 줄씩 나올 문구. E를 누를 때마다 다음 줄로 넘어간다.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] lines = { "여기엔 아무것도 없다." };

	private void Reset()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}

		int interactableLayer = LayerMask.NameToLayer("Interactable");
		if (interactableLayer >= 0)
		{
			gameObject.layer = interactableLayer;
		}
	}

	public void Interact(PlayerLogic player)
	{
		DialogueBox.Show(lines, null, player);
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
