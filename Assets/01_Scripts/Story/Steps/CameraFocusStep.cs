using System.Collections;
using UnityEngine;

/// <summary>
/// 카메라를 대상으로 옮겨 잠깐 보여 주고 돌아온다(<see cref="CameraFocusShot"/>: 레버를 당겼을 때 작동한 장치를 보여 주는 것과 같다. 도착하면 둘레로 별이 흩어진다).
/// 끝날 때까지 다음 단계를 기다린다. 화면 크기 유지를 켜면 다가가지 않고 지금 크기 그대로 옮겨 간다.
/// 다른 카메라 연출이 돌고 있거나 카메라가 없으면 아무 일도 하지 않는다.
/// </summary>
[AddComponentMenu("Corgi/Story/Camera Focus Step")]
public class CameraFocusStep : StoryStep
{
	[Tooltip("보여 줄 대상(그 그림 범위).")]
	[SerializeField] private Transform target;

	[SerializeField, Min(0f)] private float moveSeconds = 1.2f;
	[SerializeField, Min(0f)] private float holdSeconds = 1.6f;
	[SerializeField, Min(0f)] private float returnSeconds = 1f;

	[Tooltip("켜면 다가가지 않고 지금 화면 크기 그대로 옮겨 간다. 끄면 대상 크기에 맞춰 다가간다(최소 화면 높이 절반 3칸).")]
	[SerializeField] private bool keepZoom = true;

	public override IEnumerator Run(StoryContext context)
	{
		if (target == null || !CameraFocusShot.TryGetRendererBounds(new[] { target }, out Bounds bounds))
		{
			yield break;
		}

		CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
		settings.MoveSeconds = moveSeconds;
		settings.HoldSeconds = holdSeconds;
		settings.ReturnSeconds = returnSeconds;
		if (keepZoom && Camera.main != null)
		{
			settings.MinOrthographicSize = Camera.main.orthographicSize;
		}

		CameraFocusShot shot = CameraFocusShot.BeginShot(this, bounds, context.Player, null, settings);
		while (shot != null)
		{
			yield return null;
		}
	}
}
