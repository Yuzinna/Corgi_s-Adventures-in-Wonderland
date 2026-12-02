using System.Collections;
using UnityEngine;

/// <summary>
/// 색의 파동: center를 중심으로 원래 색의 원이 seconds 동안 radius까지 퍼진다(<see cref="WorldColorStateManager.SetDoorRestoreZone"/>, 틈을 막을 때의 파동과 같다).
/// 다 퍼지면 flagId를 켜고 방의 기본 회색화를 다시 계산한 뒤(RefreshAreaColor) 원을 지운다. 그래서 그 플래그로 방이 영구 컬러가 되는 경우
/// (허브는 hub_color_restored, RoomInfo.GreyscaleFactorFor) 화면이 이미 색으로 덮인 순간에 바뀌어 튀지 않는다. radius는 화면보다 충분히 크게 둔다.
/// 세 지역을 모두 되찾았을 때 허브 전체에 색이 돌아오는 연출에 쓴다(progress.md 3-84장).
/// </summary>
[AddComponentMenu("Corgi/Story/Color Wave Step")]
public class ColorWaveStep : StoryStep
{
	[Tooltip("파동의 중심. 비우면 코기.")]
	[SerializeField] private Transform center;

	[Tooltip("다 퍼질 때까지의 시간(초). 처음엔 빠르고 끝에서 느려진다.")]
	[SerializeField, Min(0.1f)] private float seconds = 4f;

	[Tooltip("다 퍼졌을 때의 반경(칸). 화면보다 충분히 크게(방 전체를 덮게).")]
	[SerializeField, Min(1f)] private float radius = 60f;

	[Tooltip("파동 가장자리의 부드러운 폭(칸).")]
	[SerializeField, Min(0.1f)] private float softness = 4f;

	[Tooltip("다 퍼진 순간 켤 플래그. 비우면 켜지 않는다.")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string flagId;

	public override IEnumerator Run(StoryContext context)
	{
		WorldColorStateManager colors = WorldColorStateManager.Instance;
		Transform waveCenter = center != null ? center : context.Player != null ? context.Player.transform : transform;
		GameSounds.Play(s => s.colorWave); // 틈을 막을 때의 파동과 같은 소리(progress.md 3-97장)

		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.deltaTime;
			float p = Mathf.Clamp01(elapsed / seconds);
			float eased = 1f - (1f - p) * (1f - p);
			if (colors != null)
			{
				colors.SetDoorRestoreZone(waveCenter, eased * radius, softness);
			}

			yield return null;
		}

		if (!string.IsNullOrEmpty(flagId))
		{
			GameFlags.Set(flagId);
		}

		if (colors != null)
		{
			colors.RefreshAreaColor();
			colors.SetDoorRestoreZone(null, 0f, 0.1f);
		}
	}
}
