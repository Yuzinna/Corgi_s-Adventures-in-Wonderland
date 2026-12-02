using System.Collections;
using UnityEngine;

/// <summary>
/// <see cref="FlagColorGlow"/>의 원이 0에서 커지며 나타나게 하고(다 커지면 그 플래그가 켜진다) 끝날 때까지 기다린다.
/// 지역을 되찾고 허브에 오면 그 지역 문 둘레에 색이 돌아오는 연출에 쓴다(progress.md 3-84장).
/// 카메라 보기를 켜면 카메라가 먼저 그 자리(focus, 비우면 원의 중심)로 옮겨 가고, 도착한 순간 둘레로 별이 흩어지며 원이 커지기 시작한다.
/// 다 커진 뒤 holdAfter만큼 보여 주고 돌아온다(CameraFocusShot. 화면 크기는 그대로라 다가가지 않는다).
/// 이미 보이는 원이면 아무 일도 하지 않는다.
/// </summary>
[AddComponentMenu("Corgi/Story/Color Glow Reveal Step")]
public class ColorGlowRevealStep : StoryStep
{
	private const float CameraRetrySeconds = 3f;

	[Tooltip("나타날 색 둘레.")]
	[SerializeField] private FlagColorGlow target;

	[Tooltip("0에서 다 커질 때까지의 시간(초). 처음엔 빠르고 끝에서 느려진다.")]
	[SerializeField, Min(0.1f)] private float seconds = 2.5f;

	[Tooltip("켜면 카메라가 그 자리로 옮겨 가 보여 주고 돌아온다. 끄면 카메라는 코기를 그대로 따라간다.")]
	[SerializeField] private bool focusCamera = true;

	[Tooltip("카메라가 비출 대상(문 등, 도착하면 그 둘레로 별이 흩어진다). 비우면 원의 중심.")]
	[SerializeField] private Transform focus;

	[Tooltip("다 커진 뒤 보여 주는 시간(초).")]
	[SerializeField, Min(0f)] private float holdAfter = 0.8f;

	public override IEnumerator Run(StoryContext context)
	{
		if (target == null || target.IsShown)
		{
			yield break;
		}

		CameraFocusShot shot = null;
		bool arrived = true;
		if (focusCamera)
		{
			CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
			settings.MoveSeconds = 0.8f;
			settings.HoldSeconds = seconds + holdAfter;
			settings.ReturnSeconds = 0.8f;
			settings.MinOrthographicSize = Camera.main != null ? Camera.main.orthographicSize : settings.MinOrthographicSize;

			// 앞 이벤트의 카메라가 아직 돌아오는 중이면(두 지역의 연출이 이어서 나올 때) 잠깐 기다렸다가 다시 시도한다.
			arrived = false;
			float waited = 0f;
			while (true)
			{
				shot = CameraFocusShot.BeginShot(this, FocusBounds(), context.Player, () => arrived = true, settings);
				if (shot != null || waited >= CameraRetrySeconds)
				{
					break;
				}

				waited += Time.deltaTime;
				yield return null;
			}

			if (shot == null)
			{
				arrived = true; // 다른 연출이 끝나지 않거나 카메라가 없으면 카메라 없이 한다.
			}
		}

		while (!arrived)
		{
			yield return null;
		}

		GameSounds.Play(s => s.colorReveal); // 원이 커지기 시작할 때(progress.md 3-97장)
		yield return target.Reveal(seconds);

		if (shot != null)
		{
			while (shot != null)
			{
				yield return null;
			}
		}
		else if (holdAfter > 0f)
		{
			yield return new WaitForSeconds(holdAfter);
		}
	}

	private Bounds FocusBounds()
	{
		if (focus != null && CameraFocusShot.TryGetRendererBounds(new[] { focus }, out Bounds bounds))
		{
			return bounds;
		}

		return new Bounds(target.Glow != null ? target.Glow.Center : target.transform.position, Vector3.one);
	}
}
