using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 회색 세계에서도 둘레가 원래 색으로 보이는 원(불꽃, 타오르는 봉화). 불은 이 세계에 남은 원래의 색이라 닿는 것에 불을 붙인다는 연출이다(progress.md 3-78장).
/// 화면 셰이더(InnerWorldColorRestore)의 "색 둘레" 하나가 이 오브젝트를 따라간다. 켜져(enabled) 있는 동안만 그린다(봉화는 타오를 때 켠다).
/// 선 모양도 된다: <see cref="SetLineEnd"/>로 끝점을 주면 중심에서 그 점까지 같은 반경의 캡슐로 그린다(빛줄기, <see cref="LightBeamShimmer"/>, progress.md 3-81장).
///
/// **보이는 색일 뿐이다**: 색 사물(<see cref="ColorRestoredObject"/>)을 깨우지 않고 퍼즐 판정(<see cref="WorldColorStateManager.GetRestoreAmountAt"/>)에도 들어가지 않는다
/// (슬라임 동료의 파란 원과 같다). 그래서 불꽃 둘레의 색 발판은 여전히 보이지 않고 회색 벽도 그대로 단단하다.
/// 탐험형 방(RoomInfo가 있는 방)에서만 그린다(Last/ 맵은 예전 모습). 한 화면에 그리는 수는 <see cref="WorldColorStateManager.MaxColorGlows"/>까지이고 화면 밖의 것은 건너뛴다.
/// </summary>
[DisallowMultipleComponent]
public class ColorGlow : MonoBehaviour
{
	private static readonly List<ColorGlow> s_active = new List<ColorGlow>();

	[Tooltip("원래 색으로 보이는 반경(칸). 이 선 안은 완전히 원래 색이고 바깥으로 '가장자리'만큼 회색으로 돌아간다.")]
	[SerializeField, Min(0f)] private float radius = 2f;

	[Tooltip("가장자리 폭(칸). 화면에서는 번짐 테두리처럼 몇 단계로 끊어 그린다(머티리얼의 Bloom Edge Steps).")]
	[SerializeField, Min(0.01f)] private float softness = 0.6f;

	[Tooltip("원의 중심을 이 오브젝트 위치에서 옮기는 값(칸).")]
	[SerializeField] private Vector2 offset;

	[Tooltip("반경이 일렁이는 폭(칸). 0이면 일렁이지 않는다.")]
	[SerializeField, Min(0f)] private float flicker = 0.12f;

	[Tooltip("일렁이는 빠르기.")]
	[SerializeField, Min(0f)] private float flickerSpeed = 3f;

	[Tooltip("켜질 때 0에서 반경까지 커지는 시간(초). 봉화가 타오르는 순간 색이 퍼져 나간다.")]
	[SerializeField, Min(0f)] private float growSeconds = 0.35f;

	private float _seed;
	private float _grow = 1f;
	private float _growDuration;
	private bool _easeOutGrow;
	private bool _hasLine;
	private Vector3 _lineEnd;

	/// <summary>지금 켜져 있는 색 둘레들(화면 셰이더에 넘길 목록). <see cref="WorldColorStateManager"/>가 읽는다.</summary>
	public static List<ColorGlow> Active => s_active;

	/// <summary>원의 중심(월드).</summary>
	public Vector3 Center => transform.position + (Vector3)offset;

	/// <summary>선 모양일 때의 끝점(월드). 원이면 <see cref="Center"/>와 같다.</summary>
	public Vector3 End => _hasLine ? _lineEnd : Center;

	/// <summary>가장자리 폭(칸).</summary>
	public float Softness => softness;

	/// <summary>다 커졌을 때의 반경(칸, 일렁임 제외).</summary>
	public float Radius => radius;

	/// <summary>켜지거나 <see cref="Regrow"/>로 0에서 커지는 중이다.</summary>
	public bool IsGrowing => _grow < 1f;

	/// <summary>이번 프레임의 반경(칸): 켜질 때 커지는 중이면 그만큼, 일렁임을 더한 값.</summary>
	public float CurrentRadius
	{
		get
		{
			float wobble = flicker > 0f ? (Mathf.PerlinNoise(_seed, Time.time * flickerSpeed) - 0.5f) * 2f * flicker : 0f;
			float grow = _easeOutGrow ? 1f - (1f - _grow) * (1f - _grow) : _grow;
			return Mathf.Max(0f, (radius + wobble) * grow);
		}
	}

	/// <summary>
	/// 지금 반경을 0으로 되돌려 seconds 동안 다시 키운다(처음엔 빠르고 끝에서 느려진다). 켜 둔 뒤에 부른다(켜질 때 OnEnable이 성장을 처음으로 되돌린다).
	/// 허브 문 둘레에 색이 돌아오는 연출(<see cref="FlagColorGlow"/>)이 쓴다.
	/// </summary>
	public void Regrow(float seconds)
	{
		_growDuration = Mathf.Max(0.0001f, seconds);
		_easeOutGrow = true;
		_grow = 0f;
	}

	/// <summary>코드에서 붙인 색 둘레의 크기를 정한다(열쇠 문의 불꽃 표시처럼 실행 중에 만드는 것).</summary>
	public void Configure(float newRadius, float newSoftness, float newFlicker)
	{
		radius = Mathf.Max(0f, newRadius);
		softness = Mathf.Max(0.01f, newSoftness);
		flicker = Mathf.Max(0f, newFlicker);
	}

	/// <summary>중심에서 이 점(월드)까지 같은 반경의 선(캡슐)으로 그린다. 빛줄기가 매 프레임 끝점을 준다.</summary>
	public void SetLineEnd(Vector3 worldEnd)
	{
		_lineEnd = worldEnd;
		_hasLine = true;
	}

	/// <summary>선 모양을 그만두고 다시 원으로 그린다.</summary>
	public void ClearLine()
	{
		_hasLine = false;
	}

	private void Awake()
	{
		_seed = Random.value * 100f;
	}

	private void OnEnable()
	{
		_grow = growSeconds > 0f ? 0f : 1f;
		_growDuration = growSeconds;
		_easeOutGrow = false;
		if (!s_active.Contains(this))
		{
			s_active.Add(this);
		}
	}

	private void OnDisable()
	{
		s_active.Remove(this);
	}

	private void Update()
	{
		if (_grow < 1f)
		{
			_grow = Mathf.MoveTowards(_grow, 1f, Time.deltaTime / Mathf.Max(0.0001f, _growDuration));
		}
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
		DrawCircle(Center, radius);
		Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.3f);
		DrawCircle(Center, radius + softness);
	}

	private static void DrawCircle(Vector3 center, float r)
	{
		const int Segments = 32;
		Vector3 previous = center + new Vector3(r, 0f, 0f);
		for (int i = 1; i <= Segments; i++)
		{
			float angle = i * Mathf.PI * 2f / Segments;
			Vector3 next = center + new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f);
			Gizmos.DrawLine(previous, next);
			previous = next;
		}
	}
}
