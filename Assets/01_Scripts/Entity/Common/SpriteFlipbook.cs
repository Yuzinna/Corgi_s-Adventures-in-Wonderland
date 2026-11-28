using UnityEngine;

/// <summary>
/// 그림 몇 장을 차례로 바꿔 보이는 아주 작은 애니메이션(NPC의 숨쉬기, 깜빡임 등). Animator 없이 쓴다.
/// 같은 그림을 여러 번 넣으면 그만큼 오래 보인다(예: 기본, 기본, 기본, 깜빡임).
/// 시간은 Time.time이라 일시정지와 대화창이 열린 동안에는 멈춘다.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
	[Tooltip("차례로 보일 그림.")]
	[SerializeField] private Sprite[] frames;

	[Tooltip("1초에 넘기는 그림 수.")]
	[SerializeField, Min(0.1f)] private float framesPerSecond = 4f;

	[Tooltip("켜면 시작 프레임을 무작위로 골라, 같은 NPC 여럿이 똑같이 움직이지 않게 한다.")]
	[SerializeField] private bool randomStart = true;

	private SpriteRenderer _renderer;
	private float _startOffset;
	private int _shown = -1;

	private void Awake()
	{
		_renderer = GetComponent<SpriteRenderer>();
		_startOffset = randomStart && frames != null && frames.Length > 0 ? Random.Range(0, frames.Length) : 0f;
	}

	private void Update()
	{
		if (frames == null || frames.Length == 0 || _renderer == null)
		{
			return;
		}

		int index = (int)(Time.time * framesPerSecond + _startOffset) % frames.Length;
		if (index != _shown && frames[index] != null)
		{
			_renderer.sprite = frames[index];
			_shown = index;
		}
	}
}
