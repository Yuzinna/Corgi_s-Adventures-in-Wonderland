using System.Collections;
using UnityEngine;

/// <summary>
/// 카메라를 시작 지점으로 바로 옮긴 뒤 코기까지 천천히 이동하고 평소 카메라로 돌아온다(<see cref="CameraFocusShot.BeginPan"/>).
/// 허브에 처음 들어올 때 위에서 내려오는 장면처럼, 방을 훑어 보여 줄 때 쓴다. 끝날 때까지 다음 단계를 기다린다.
/// 시작 지점: from을 정하면 그 위치, 비워 두면 방 카메라 경계의 맨 위(코기와 같은 x). 카메라는 방 경계 안에 머문다.
/// 다른 카메라 연출이 돌고 있거나 카메라가 없으면 아무 일도 하지 않는다.
/// </summary>
[AddComponentMenu("Corgi/Story/Camera Pan Step")]
public class CameraPanStep : StoryStep
{
	[Tooltip("카메라가 시작할 위치. 비워 두면 방 카메라 경계의 맨 위(코기와 같은 x)에서 시작한다.")]
	[SerializeField] private Transform from;

	[Tooltip("시작 지점에서 코기까지 이동하는 시간(초).")]
	[SerializeField, Min(0.1f)] private float seconds = 6f;

	[Tooltip("코기에 도착한 뒤 평소 카메라로 돌아가는 블렌드 시간(초).")]
	[SerializeField, Min(0f)] private float returnSeconds = 0.6f;

	public override IEnumerator Run(StoryContext context)
	{
		if (context.Player == null)
		{
			yield break;
		}

		Transform target = context.Player.transform;
		Vector3 start;
		if (from != null)
		{
			start = from.position;
		}
		else if (CameraFocusShot.TryGetRoomBounds(out Bounds room))
		{
			start = new Vector3(target.position.x, room.max.y, 0f);
		}
		else
		{
			yield break;
		}

		CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
		settings.ReturnSeconds = returnSeconds;
		CameraFocusShot shot = CameraFocusShot.BeginPan(this, start, target, seconds, context.Player, settings);
		while (shot != null)
		{
			yield return null;
		}
	}
}
