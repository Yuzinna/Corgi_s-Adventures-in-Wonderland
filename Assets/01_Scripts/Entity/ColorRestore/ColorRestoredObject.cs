using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 색이 돌아오면 깨어나는 사물(<see cref="ColorMode.ColorOnly"/>). 세계가 회색일 때는 흐릿하거나 보이지 않고 충돌하지 않으며(지나갈 수 있다),
/// 코기의 색 번짐이 닿거나 구멍으로 색이 돌아오면 또렷해지고 단단해진다(밟을 수 있다). 색이 사라지면 다시 흐려진다.
/// <see cref="ColorMode.GrayOnly"/>는 반대로 회색 세계에서만 단단하고, 색이 닿으면 흐려지며 지나갈 수 있게 된다(회색 벽).
/// 얼마나 흐려지는지는 <c>dormantAlpha</c>다. 발판(ColorPlatform)과 회색 벽(GrayWall) 프리팹은 0이라 완전히 사라진다.
///
/// 색 복원을 "코기가 강해진다"가 아니라 "세계의 도움이 되는 것들이 깨어난다"로 쓰기 위한 컴포넌트다.
/// 위험물(전기벽, 쿵쿵이, 불꽃)에는 쓰지 않는다. 위험물은 색과 무관하게 항상 작동한다.
/// 단 단단한 동안은 상자처럼 전기벽과 가시덩굴의 빔을 막는다(<see cref="ElectricBarrier"/>). 회색 벽이 사라지면 빔이 다시 뻗는다.
///
/// 상태는 이 사물이 있는 위치의 색 복원 정도(WorldColorStateManager.GetRestoreAmountAt)가 기준이다.
/// 번짐은 반경이 퍼져 나가므로 파동이 닿은 뒤에야 깨어난다. 그 정도(0~1)를 "깨어남"이라 하고,
/// ColorOnly는 색 복원 정도 그대로, GrayOnly는 1에서 뺀 값이다.
/// 깨어남이 임계값을 넘으면 단단해지고, 빠질 때도 임계값을 지나야 사라진다(점프 타이밍 여유).
/// 단단해지는 순간 코기나 상자가 겹쳐 있으면 겹침이 풀릴 때까지 단단해지지 않는다(끼임 방지).
/// </summary>
public class ColorRestoredObject : MonoBehaviour
{
	public enum ColorMode
	{
		/// <summary>색이 닿았을 때만 단단하다(기본). 회색일 땐 윤곽뿐.</summary>
		ColorOnly,

		/// <summary>회색일 때만 단단하다. 색이 닿으면 흐려지고 지나갈 수 있다.</summary>
		GrayOnly,
	}

	[Header("모드")]
	[Tooltip("ColorOnly: 색이 닿아야 단단해진다(발판, 다리). GrayOnly: 색이 닿으면 사라진다(회색 벽).")]
	[SerializeField] private ColorMode mode = ColorMode.ColorOnly;

	[Header("충돌")]
	[Tooltip("색이 돌아왔을 때만 켜질 콜라이더. 비워 두면 이 오브젝트와 자식의 트리거가 아닌 콜라이더를 모두 쓴다.")]
	[SerializeField] private List<Collider2D> colliders = new List<Collider2D>();

	[Header("표시")]
	[Tooltip("색에 따라 흐려질 스프라이트. 비워 두면 이 오브젝트와 자식의 SpriteRenderer를 모두 쓴다.")]
	[SerializeField] private List<SpriteRenderer> renderers = new List<SpriteRenderer>();

	[Tooltip("흐려졌을 때의 투명도(ColorOnly는 회색일 때, GrayOnly는 색이 닿았을 때). 0이면 완전히 사라지고 1이면 평소와 같다. 발판과 회색 벽 프리팹은 0, 꽃 점프대는 윤곽만 보이게 0.3이다.")]
	[SerializeField, Range(0f, 1f)] private float dormantAlpha = 0.3f;

	[Tooltip("회색 세계에서 원래 색에 곱할 색. 약간 어둡게 하고 싶을 때 쓴다.")]
	[SerializeField] private Color dormantTint = Color.white;

	[Header("전환")]
	[Tooltip("깨어남(0~1)이 이 값을 넘으면 단단해진다. 0.5면 전환의 절반이 지난 뒤에 단단해지고, 빠질 때도 절반이 지나면 사라진다.")]
	[SerializeField, Range(0.05f, 1f)] private float solidThreshold = 0.5f;

	private readonly List<Color> _baseColors = new List<Color>();
	private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
	private bool _solid;
	private bool _initialized;

	/// <summary>지금 밟을 수 있는 상태인지.</summary>
	public bool IsSolid => _solid;

	private void Awake()
	{
		Initialize();
	}

	private void Initialize()
	{
		if (_initialized)
		{
			return;
		}

		_initialized = true;

		if (colliders.Count == 0)
		{
			foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
			{
				if (!col.isTrigger)
				{
					colliders.Add(col);
				}
			}
		}

		if (renderers.Count == 0)
		{
			renderers.AddRange(GetComponentsInChildren<SpriteRenderer>(true));
		}

		_baseColors.Clear();
		for (int i = 0; i < renderers.Count; i++)
		{
			_baseColors.Add(renderers[i] != null ? renderers[i].color : Color.white);
		}

		// 처음엔 둘 다 단단하지 않은 상태로 시작하고, 첫 Update가 현재 색에 맞는 상태로 만든다(겹침 검사 포함).
		SetColliders(false);
		_solid = false;
		ApplyVisual(mode == ColorMode.GrayOnly ? 1f : 0f);

		// 단, 회색에서 단단한 것(회색 벽)은 지금 색이 없으면 바로 단단해진다. 첫 Update보다 먼저 도는 물리(빛줄기, 전기벽)가
		// 방을 불러온 순간 벽을 지나가 한 번 닿으면 계속 켜지는 빛 받이를 켜 버리지 않게 한다(progress.md 3-77장).
		if (mode == ColorMode.GrayOnly && Application.isPlaying
			&& 1f - ColorWorld.AmountAt(transform.position) > solidThreshold && TryBecomeSolid())
		{
			_solid = true;
		}
	}

	private void OnEnable()
	{
		Initialize();
	}

	private void Update()
	{
		float colorAmount = ColorWorld.AmountAt(transform.position);
		float amount = mode == ColorMode.GrayOnly ? 1f - colorAmount : colorAmount;

		ApplyVisual(amount);

		bool shouldBeSolid = amount > solidThreshold;
		if (shouldBeSolid == _solid)
		{
			return;
		}

		if (shouldBeSolid)
		{
			// 코기나 상자가 겹쳐 있으면 끼이지 않도록 다음 프레임에 다시 시도한다.
			if (TryBecomeSolid())
			{
				_solid = true;
				PlayChangeSound(true);
			}
		}
		else
		{
			SetColliders(false);
			_solid = false;
			PlayChangeSound(false);
		}
	}

	/// <summary>
	/// 색이 닿아 깨어날 때(색 발판이 나타남, 회색 벽이 사라짐)와 색이 떠나 돌아갈 때 소리(progress.md 3-97장).
	/// 번짐 하나에 여러 사물이 한꺼번에 바뀌므로 GameSounds가 짧은 간격 안의 같은 소리를 한 번만 낸다. 방에 들어온 직후(영구 컬러 지역 등)에는 내지 않는다.
	/// </summary>
	private void PlayChangeSound(bool becameSolid)
	{
		if (Time.timeSinceLevelLoad < 0.3f)
		{
			return;
		}

		bool colorArrived = (mode == ColorMode.ColorOnly) == becameSolid;
		GameSounds.PlayLimited(s => colorArrived ? s.colorObjectWake : s.colorObjectSleep);
	}

	private bool TryBecomeSolid()
	{
		SetColliders(true);

		ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
		for (int i = 0; i < colliders.Count; i++)
		{
			Collider2D col = colliders[i];
			if (col == null)
			{
				continue;
			}

			int count = col.Overlap(filter, _overlapBuffer);
			for (int j = 0; j < count; j++)
			{
				Collider2D other = _overlapBuffer[j];
				if (other == null || other.transform.IsChildOf(transform))
				{
					continue;
				}

				Rigidbody2D body = other.attachedRigidbody;
				if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
				{
					SetColliders(false);
					return false;
				}
			}
		}

		return true;
	}

	private void SetColliders(bool enabled)
	{
		for (int i = 0; i < colliders.Count; i++)
		{
			if (colliders[i] != null)
			{
				colliders[i].enabled = enabled;
			}
		}
	}

	private void ApplyVisual(float amount)
	{
		Color tint = dormantTint;
		tint.a = dormantAlpha;

		for (int i = 0; i < renderers.Count; i++)
		{
			if (renderers[i] == null)
			{
				continue;
			}

			Color baseColor = _baseColors[i];
			Color dormant = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a * tint.a);
			renderers[i].color = Color.Lerp(dormant, baseColor, amount);
		}
	}

	private void OnDisable()
	{
		// 비활성화되면 원래 색으로 돌려 둔다(콜라이더는 다시 켜질 때 Update가 정한다).
		for (int i = 0; i < renderers.Count && i < _baseColors.Count; i++)
		{
			if (renderers[i] != null)
			{
				renderers[i].color = _baseColors[i];
			}
		}
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
		foreach (Collider2D col in colliders.Count > 0 ? colliders : new List<Collider2D>(GetComponentsInChildren<Collider2D>()))
		{
			if (col != null)
			{
				Bounds bounds = col.bounds;
				Gizmos.DrawWireCube(bounds.center, bounds.size);
			}
		}
	}
}
