using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 능력을 준다(PlayerAbilities.Grant: 능력 목록과 같은 ID의 플래그가 함께 켜진다). 처음 얻을 때만 안내 문구와 획득 연출이 나온다.
/// 이미 가진 능력이면 아무 일도 없이 지나간다(여러 번 실행해도 안전하다).
/// 효과음, 반짝임, 화면 흔들림은 onGranted에 연결한다.
/// </summary>
[AddComponentMenu("Corgi/Story/Grant Ability Step")]
public class GrantAbilityStep : StoryStep
{
	[Tooltip("줄 능력의 ID(AbilityIds). 기본은 거꾸로 발바닥.")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string abilityId = AbilityIds.GravityFlip;

	[Tooltip("화면에 보일 문구. 비우면 능력 이름과 조작 안내를 자동으로 만든다.")]
	[TextArea(1, 3)]
	[SerializeField] private string message;

	[Tooltip("얻은 직후 다음 단계로 가기 전에 기다리는 시간(초). 효과음과 반짝임이 나올 여유다.")]
	[SerializeField] private float pauseSeconds = 0.6f;

	[Tooltip("처음 얻는 순간 부른다(효과음, 반짝임, 화면 흔들림 등을 연결한다).")]
	[SerializeField] private UnityEvent onGranted;

	public override IEnumerator Run(StoryContext context)
	{
		if (!PlayerAbilities.Grant(abilityId))
		{
			yield break; // 이미 가진 능력이거나 ID가 비었다.
		}

		GameSounds.Play(s => s.abilityGet);
		onGranted?.Invoke();

		string text = !string.IsNullOrEmpty(message)
			? message
			: $"새로운 능력: {AbilityCatalog.DisplayName(abilityId)}\n{InputBindings.FormatKeys(AbilityCatalog.Hint(abilityId))}";
		HudOverlay.Toast(text, 4f);

		if (pauseSeconds > 0f)
		{
			yield return new WaitForSeconds(pauseSeconds);
		}
	}
}
