using System.Collections;
using UnityEngine;

/// <summary>화면 위쪽에 잠깐 뜨는 문구(HudOverlay.Toast)를 띄운다. 기본은 띄우고 바로 다음 단계로 간다.</summary>
[AddComponentMenu("Corgi/Story/Toast Step")]
public class ToastStep : StoryStep
{
	[TextArea(1, 3)]
	[SerializeField] private string message;

	[SerializeField] private float seconds = 2.5f;

	[Tooltip("켜면 문구가 사라질 때까지 다음 단계를 기다린다.")]
	[SerializeField] private bool waitUntilGone;

	public override IEnumerator Run(StoryContext context)
	{
		if (!string.IsNullOrWhiteSpace(message))
		{
			HudOverlay.Toast(message, seconds);
		}

		if (waitUntilGone && seconds > 0f)
		{
			yield return new WaitForSeconds(seconds);
		}
	}
}
