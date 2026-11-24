using UnityEngine;

/// <summary>
/// 상호작용 오브젝트(E로 조사, 대화, 이동)의 에디터 기본값. 컴포넌트를 처음 붙일 때(Reset) 한 번 적용한다.
/// 같은 "트리거 콜라이더 + Interactable 레이어" 블록이 ExamineObject, NpcDialogue, SlimeMeeting, RiftPlug에 복사되어 있던 것을 모았다.
/// </summary>
public static class InteractableDefaults
{
	public const string LayerName = "Interactable";

	/// <summary>component와 같은 오브젝트의 콜라이더를 트리거로 만들고, 레이어를 Interactable로 맞춘다(레이어가 프로젝트에 있을 때만).</summary>
	public static void Apply(Component component)
	{
		if (component == null)
		{
			return;
		}

		Collider2D col = component.GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}

		int layer = LayerMask.NameToLayer(LayerName);
		if (layer >= 0)
		{
			component.gameObject.layer = layer;
		}
	}
}
