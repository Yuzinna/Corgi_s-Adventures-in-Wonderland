using System.Collections;
using UnityEngine;

/// <summary>
/// 지금 화면이 점점 흐려지며 검게 덮인다(<see cref="ScreenCurtain"/>). 허브 꼭대기 문을 지나 엔딩으로 넘어갈 때처럼 장면을 끝낼 때 쓴다(progress.md 3-84장).
/// 덮인 검은 화면은 씬이 바뀔 때까지 그대로다(보통 뒤에 LoadSceneStep으로 엔딩 컷씬 Menu_Epilogue를 부른다). 덮여 있는 동안은 일시정지와 재시작을 받지 않는다.
/// BGM 줄이기를 켜면 지금 곡도 같은 시간 동안 줄어들어 꺼진다.
/// </summary>
[AddComponentMenu("Corgi/Story/Screen Fade Out Step")]
public class ScreenFadeOutStep : StoryStep
{
	[Tooltip("흐려지며 검어지는 시간(초).")]
	[SerializeField, Min(0.1f)] private float seconds = 3.5f;

	[Tooltip("끝의 흐림 정도(찍은 화면의 밉맵 단계). 0이면 흐리지 않고 어두워지기만 한다. 4~5면 모양만 남을 만큼 흐려진다.")]
	[SerializeField, Range(0f, 7f)] private float blur = 4.5f;

	[Tooltip("켜면 지금 BGM도 같은 시간 동안 줄어들어 꺼진다.")]
	[SerializeField] private bool fadeBgm = true;

	public override IEnumerator Run(StoryContext context)
	{
		if (fadeBgm && BgmManager.Instance != null)
		{
			BgmManager.Instance.FadeOutBgm(seconds);
		}

		yield return ScreenCurtain.Ensure().FadeOut(seconds, blur);
	}
}
