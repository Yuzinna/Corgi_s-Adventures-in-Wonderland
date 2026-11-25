using System.Collections;
using UnityEngine;

/// <summary>정해진 시간(초)만큼 기다린다. 일시정지와 대화창으로 시간이 멈추면 같이 멈춘다.</summary>
[AddComponentMenu("Corgi/Story/Wait Step")]
public class WaitStep : StoryStep
{
	[SerializeField] private float seconds = 0.5f;

	public override IEnumerator Run(StoryContext context)
	{
		if (seconds > 0f)
		{
			yield return new WaitForSeconds(seconds);
		}
	}
}
