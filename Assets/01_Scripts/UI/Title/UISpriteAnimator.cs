using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 그림(Image)의 스프라이트를 차례로 바꿔 움직이게 한다(메인 메뉴의 코기, 슬라임, 반짝임). 시간이 멈춰도(일시정지) 돈다.
/// </summary>
[RequireComponent(typeof(Image))]
public class UISpriteAnimator : MonoBehaviour
{
	[SerializeField] private Sprite[] frames;
	[SerializeField, Min(0.1f)] private float framesPerSecond = 8f;

	[Tooltip("마지막 장면 뒤에 이 시간(초)만큼 첫 장면에서 쉬었다가 다시 돈다. 0이면 쉬지 않는다.")]
	[SerializeField, Min(0f)] private float restSeconds;

	[Tooltip("켜면 시작 장면을 무작위로 골라 여럿이 똑같이 움직이지 않게 한다.")]
	[SerializeField] private bool randomStart = true;

	private Image _image;
	private float _time;

	public void Configure(Sprite[] sprites, float fps, float rest)
	{
		frames = sprites;
		framesPerSecond = fps;
		restSeconds = rest;
	}

	private void Awake()
	{
		_image = GetComponent<Image>();
	}

	private void OnEnable()
	{
		_time = randomStart && frames != null && frames.Length > 0 ? Random.value * Cycle : 0f;
		Apply();
	}

	private float Cycle => (frames != null ? frames.Length : 0) / framesPerSecond + restSeconds;

	private void Update()
	{
		if (frames == null || frames.Length == 0)
		{
			return;
		}

		_time += Time.unscaledDeltaTime;
		if (_time >= Cycle)
		{
			_time -= Cycle;
		}

		Apply();
	}

	private void Apply()
	{
		if (_image == null || frames == null || frames.Length == 0)
		{
			return;
		}

		int index = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(_time * framesPerSecond));
		if (_time >= frames.Length / framesPerSecond)
		{
			index = 0;
		}

		if (_image.sprite != frames[index])
		{
			_image.sprite = frames[index];
		}
	}
}
