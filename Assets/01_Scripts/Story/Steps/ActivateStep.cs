using System.Collections;
using UnityEngine;

/// <summary>오브젝트를 켜거나 끈다(문이 열린 그림으로 바꾸기, 장애물 치우기, NPC 등장시키기 등).</summary>
[AddComponentMenu("Corgi/Story/Activate Step")]
public class ActivateStep : StoryStep
{
	[SerializeField] private GameObject target;

	[Tooltip("켜면 오브젝트를 켜고, 끄면 오브젝트를 끈다.")]
	[SerializeField] private bool active = true;

	public override IEnumerator Run(StoryContext context)
	{
		if (target != null)
		{
			target.SetActive(active);
		}

		yield break;
	}
}
