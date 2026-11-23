using UnityEngine;

/// <summary>
/// 하단 대화창(DialogueBox)에 띄울 문구를 들고 있는 컴포넌트. 상호작용할 수 있는 오브젝트(프리팹)에 붙인다.
/// 이 컴포넌트는 IInteractable이 아니다. 같은 오브젝트의 상호작용 스크립트(스위치, 문, ExamineObject 등)가
/// 필요할 때 이 컴포넌트의 문구를 가져다 대화창을 띄운다(GetComponent&lt;IInteractable&gt;가 모호해지지 않게).
/// - lines: 조사 문구. ExamineObject가 E를 받았을 때 보인다.
/// - blockedLines: 상호작용이 막혔을 때(IInteractionGate.CanInteract가 false) 보이는 문구. 비어 있으면 대상의 기본 문구.
/// </summary>
[DisallowMultipleComponent]
public class InteractionDialogue : MonoBehaviour
{
	[Tooltip("조사 문구. E를 누를 때마다 다음 줄로 넘어간다. (ExamineObject에서 쓴다)")]
	[TextArea(1, 3)]
	[SerializeField] private string[] lines = { "여기엔 아무것도 없다." };

	[Tooltip("이 오브젝트와의 상호작용이 막혔을 때 보일 문구(예: 아직 열리지 않는다). 비워 두면 대상의 기본 문구가 나온다.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] blockedLines;

	public string[] Lines => lines;
	public string[] BlockedLines => blockedLines;

	/// <summary>조사 문구를 대화창에 띄운다.</summary>
	public void ShowLines(PlayerLogic player)
	{
		DialogueBox.Show(lines, null, player);
	}

	/// <summary>
	/// owner에 InteractionDialogue가 있고 막힘 문구가 적혀 있으면 그것을, 아니면 fallback 한 줄을 대화창에 띄운다.
	/// </summary>
	public static void ShowBlocked(Component owner, string fallback, PlayerLogic player)
	{
		InteractionDialogue dialogue = owner != null ? owner.GetComponent<InteractionDialogue>() : null;
		if (dialogue != null && HasText(dialogue.blockedLines))
		{
			DialogueBox.Show(dialogue.blockedLines, null, player);
			return;
		}

		if (!string.IsNullOrWhiteSpace(fallback))
		{
			DialogueBox.Show(new[] { fallback }, null, player);
		}
	}

	private static bool HasText(string[] texts)
	{
		if (texts == null)
		{
			return false;
		}

		for (int i = 0; i < texts.Length; i++)
		{
			if (!string.IsNullOrWhiteSpace(texts[i]))
			{
				return true;
			}
		}

		return false;
	}
}
