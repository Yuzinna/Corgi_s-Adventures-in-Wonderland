using UnityEngine;

/// <summary>
/// 빛 대포의 빛줄기(LightBeam 프리팹)를 살짝 일렁이게 하고, 빛줄기와 그 둘레를 원래 색으로 보이게 한다(progress.md 3-81장).
/// - 일렁임: 타일로 늘어나는 빛줄기 그림을 물결 그림 몇 장으로 차례로 바꿔 그린다. 물결은 대포에서 앞으로 흘러가고,
///   모든 빛줄기가 같은 시계(Time.time)를 써서 거울에서 꺾인 토막과 박자가 맞는다.
/// - 원래 색: 같은 오브젝트의 <see cref="ColorGlow"/>를 빛줄기 시작점에서 끝(닿은 곳)까지의 선(캡슐)으로 맞춘다.
///   불꽃 둘레처럼 보이는 색일 뿐이라 색 사물을 깨우지 않고 퍼즐 판정에도 들어가지 않는다. 탐험형 방에서만 그린다(<see cref="ColorGlow"/>).
/// 빔의 길이와 꺾임은 <see cref="Laser"/>가 정한다(이 컴포넌트는 그 결과인 그림 길이만 읽는다). 거울에서 꺾인 토막은 같은 프리팹의 복제라 같은 연출을 가진다.
/// 옛 레이저(laser.prefab, Last/ 맵)에는 붙이지 않는다. 그림은 Tools/sprite_gen/make_light_beam.py의 light_beam_wave_*, 붙이는 곳은 LightBeamSetup.AddBeamShimmer.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class LightBeamShimmer : MonoBehaviour
{
	[Tooltip("차례로 바꿔 그릴 물결 그림(타일로 늘어나는 빛줄기 그림, 피벗 왼쪽 가운데). 비우면 그림은 그대로 둔다.")]
	[SerializeField] private Sprite[] frames = new Sprite[0];

	[Tooltip("그림 한 장의 시간(초).")]
	[SerializeField, Min(0.02f)] private float frameSeconds = 0.09f;

	[Tooltip("빛줄기 둘레를 원래 색으로 보이게 할 색 둘레(같은 오브젝트). 비우면 색은 바꾸지 않는다.")]
	[SerializeField] private ColorGlow glow;

	private SpriteRenderer _renderer;
	private int _frame = -1;

	private void Awake()
	{
		_renderer = GetComponent<SpriteRenderer>();
		if (glow == null)
		{
			glow = GetComponent<ColorGlow>();
		}
	}

	private void LateUpdate()
	{
		bool visible = _renderer.enabled && _renderer.size.x > 0.01f;
		if (visible && frames.Length > 0)
		{
			int frame = Mathf.FloorToInt(Time.time / frameSeconds) % frames.Length;
			if (frame != _frame && frames[frame] != null)
			{
				// 타일 그리기의 길이는 Laser가 정한 값을 그대로 둔다(그림을 바꿔도 크기가 바뀌지 않게 다시 넣는다).
				Vector2 size = _renderer.size;
				_renderer.sprite = frames[frame];
				_renderer.size = size;
				_frame = frame;
			}
		}

		if (glow == null)
		{
			return;
		}

		if (glow.enabled != visible)
		{
			glow.enabled = visible;
		}

		if (visible)
		{
			glow.SetLineEnd(transform.TransformPoint(new Vector3(_renderer.size.x, 0f, 0f)));
		}
	}
}
