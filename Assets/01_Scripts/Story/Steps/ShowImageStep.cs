using System.Collections;
using UnityEngine;

/// <summary>
/// 화면 위에 그림 한 장(게임 로고 등)을 서서히 띄웠다가 사라지게 한다(<see cref="ScreenImageOverlay"/>).
/// 기본은 띄우기만 하고 바로 다음 단계로 간다(뒤의 카메라 이동과 함께 보이게). 끝날 때까지 기다리려면 waitUntilDone을 켠다.
/// 도트가 번지지 않게 그림의 임포트 설정은 Point, 무압축으로 둔다.
/// </summary>
[AddComponentMenu("Corgi/Story/Show Image Step")]
public class ShowImageStep : StoryStep
{
	[Tooltip("띄울 그림.")]
	[SerializeField] private Sprite image;

	[SerializeField, Min(0f)] private float fadeInSeconds = 0.8f;
	[SerializeField, Min(0f)] private float holdSeconds = 3f;
	[SerializeField, Min(0f)] private float fadeOutSeconds = 0.8f;

	[Tooltip("화면 높이에 대한 그림 높이의 목표 비율. 도트가 번지지 않게 가장 가까운 정수 배율로 키운다.")]
	[SerializeField, Range(0.05f, 1f)] private float screenHeight = 0.32f;

	[Tooltip("그림 가운데가 올 화면 위치(0~1). (0.5, 0.6)이면 가운데보다 조금 위.")]
	[SerializeField] private Vector2 screenAnchor = new Vector2(0.5f, 0.6f);

	[Tooltip("켜면 그림이 다 사라질 때까지 다음 단계를 기다린다.")]
	[SerializeField] private bool waitUntilDone;

	public override IEnumerator Run(StoryContext context)
	{
		ScreenImageOverlay overlay = ScreenImageOverlay.Show(image, fadeInSeconds, holdSeconds, fadeOutSeconds, screenHeight, screenAnchor);
		if (!waitUntilDone || overlay == null)
		{
			yield break;
		}

		while (overlay != null && !overlay.IsDone)
		{
			yield return null;
		}
	}
}
