using System.Collections;
using UnityEngine;

/// <summary>
/// 하단 대화창(DialogueBox)에 대사를 띄우고 닫힐 때까지 기다린다. E로 한 줄씩 넘기고, 닫히면 다음 단계로 간다.
/// 대화창이 열리지 못하면(문구가 비었거나 이미 다른 대화가 열려 있음) 기다리지 않고 넘어간다.
/// </summary>
[AddComponentMenu("Corgi/Story/Dialogue Step")]
public class DialogueStep : StoryStep
{
	[Tooltip("대화창 이름표에 보일 이름. 비우면 이름표 없이 나온다.")]
	[SerializeField] private string speaker;

	[Tooltip("E로 한 줄씩 넘기는 대사.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] lines;

	public override IEnumerator Run(StoryContext context)
	{
		bool closed = false;
		DialogueBox.Show(lines, () => closed = true, context.Player, string.IsNullOrWhiteSpace(speaker) ? null : speaker);

		// 열리지 못한 경우에는 onClose도 오지 않으므로 여기서 끝낸다.
		if (closed || !DialogueBox.IsOpen)
		{
			yield break;
		}

		// 닫는 콜백이 오지 않는 예외 상황(대화창 파괴 등)에도 멈추지 않도록 열림 여부도 같이 본다.
		while (!closed && DialogueBox.IsOpen)
		{
			yield return null;
		}
	}
}
