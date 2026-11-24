using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 색 조명: 코기의 색 번짐이 닿으면 불이 켜진다. 회색일 때는 꺼져 있고(어두운 등), 색이 돌아오면 서서히 밝아진다.
/// 분위기를 만들고 "번짐이 닿은 곳"을 눈에 띄게 하는 용도다. 퍼즐 효과는 없다(스위치처럼 쓰려면 <see cref="ColorCrystal"/>).
///
/// 빛(Light2D)의 세기는 씬에 둔 값을 켜졌을 때의 세기로 삼고, 색이 닿은 정도만큼 곱한다.
/// 등의 그림을 바꾸려면(꺼진 등 / 켜진 등) <see cref="spriteOff"/>와 <see cref="spriteOn"/>을 채운다.
/// </summary>
public class ColorLight : MonoBehaviour
{
	[Header("빛")]
	[Tooltip("색이 닿으면 밝아질 빛. 비워 두면 이 오브젝트와 자식의 Light2D를 모두 쓴다. 씬에 둔 세기가 켜졌을 때의 세기다.")]
	[SerializeField] private List<Light2D> lights = new List<Light2D>();

	[Tooltip("이 값(0~1) 이상 색이 닿아 있으면 켜진 등 그림을 쓴다.")]
	[SerializeField, Range(0.05f, 1f)] private float spriteThreshold = 0.5f;

	[Tooltip("빛이 밝아지고 어두워지는 속도(1이 1초에 전부).")]
	[SerializeField, Min(0.1f)] private float fadeSpeed = 4f;

	[Header("그림 (선택)")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[SerializeField] private Sprite spriteOff;
	[SerializeField] private Sprite spriteOn;

	private readonly List<float> _baseIntensity = new List<float>();
	private float _level;

	/// <summary>지금 밝기 정도(0~1).</summary>
	public float Level => _level;

	private void Awake()
	{
		if (lights.Count == 0)
		{
			lights.AddRange(GetComponentsInChildren<Light2D>(true));
		}

		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		for (int i = 0; i < lights.Count; i++)
		{
			_baseIntensity.Add(lights[i] != null ? lights[i].intensity : 0f);
		}

		Apply();
	}

	private void Update()
	{
		float amount = ColorWorld.AmountAt(transform.position);
		_level = Mathf.MoveTowards(_level, amount, fadeSpeed * Time.deltaTime);
		Apply();
	}

	private void Apply()
	{
		for (int i = 0; i < lights.Count && i < _baseIntensity.Count; i++)
		{
			if (lights[i] != null)
			{
				lights[i].intensity = _baseIntensity[i] * _level;
			}
		}

		if (spriteRenderer != null)
		{
			Sprite sprite = _level >= spriteThreshold ? spriteOn : spriteOff;
			if (sprite != null && spriteRenderer.sprite != sprite)
			{
				spriteRenderer.sprite = sprite;
			}
		}
	}

	private void OnDisable()
	{
		// 비활성화되면 씬에 둔 세기로 돌려 둔다.
		for (int i = 0; i < lights.Count && i < _baseIntensity.Count; i++)
		{
			if (lights[i] != null)
			{
				lights[i].intensity = _baseIntensity[i];
			}
		}
	}
}
