using System.Collections;
using UnityEngine;

/// <summary>
/// 잃어버린 주민을 찾았을 때 화면 위에 "(찾은 수/전체)"를 붙인 문구를 띄운다. 주민을 모두 찾았으면 다 찾았다는 문구를 하나 더 띄운다.
/// 찾은 수는 LostVillagers가 플래그로 센다. 그래서 이 단계는 주민 플래그를 켜는 SetFlagStep 뒤에 둔다.
/// </summary>
[AddComponentMenu("Corgi/Story/Villager Count Toast Step")]
public class VillagerCountToastStep : StoryStep
{
	[Tooltip("뒤에 (찾은 수/전체)가 붙는다. 예: 고무 오리가 마을로 돌아갔다 (3/10)")]
	[SerializeField] private string message = "주민이 마을로 돌아갔다";

	[Tooltip("모든 주민을 찾았을 때 이어서 띄울 문구. 비우면 띄우지 않는다.")]
	[SerializeField] private string allFoundMessage = "잃어버린 주민을 모두 찾았다!";

	[SerializeField] private float seconds = 3f;

	public override IEnumerator Run(StoryContext context)
	{
		int found = LostVillagers.CountRescued();
		int total = LostVillagers.Total;
		HudOverlay.Toast($"{message} ({found}/{total})", seconds);
		GameSounds.Play(s => s.villagerRescued);

		if (found >= total && !string.IsNullOrWhiteSpace(allFoundMessage))
		{
			yield return new WaitForSeconds(seconds);
			HudOverlay.Toast(allFoundMessage, seconds);
		}
	}
}
