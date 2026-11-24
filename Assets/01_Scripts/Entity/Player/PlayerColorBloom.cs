using UnityEngine;

/// <summary>
/// 색 번짐(<see cref="AbilityIds.ColorBloom"/>): 한 번 누르면 켜져서 코기 주변 반경에 색이 돌아오고, 그 안의 사물이 깨어난다(토글).
/// 슬라임 동료가 합류하면 쓸 수 있고(<see cref="PlayerAbilities.Has"/>), 게이지(<see cref="BloomGauge"/>)가 다하면 저절로 꺼진다.
/// 다시 누르면 일찍 끌 수 있다. 꺼지면 반경이 다시 줄어들고 사물이 흐려진다.
///
/// - 반경은 0에서 최대까지 퍼져 나가므로 색이 파동처럼 번지고, 파동이 닿은 뒤에야 사물이 깨어난다(<see cref="WorldColorStateManager.GetRestoreAmountAt"/>).
/// - 남은 양은 슬라임 빛(색 유지 원)의 크기로 보여 준다(<see cref="PlayerCompanionSlime.GlowScale"/>).
/// - 방(<see cref="RoomInfo.AllowColorBloom"/>)이 허용하지 않거나 능력 봉인 구역(<see cref="AbilityBlockZone"/>) 안이면 쓸 수 없다.
///   RoomInfo가 없는 기존 맵(Last/)에서는 쓸 수 없어서 구멍으로 색을 되찾는 기존 방식이 그대로다.
/// - 위험물은 색과 무관하게 항상 작동한다. 이 컴포넌트는 위험물을 건드리지 않는다.
///
/// PlayerInput이 플레이어에 붙여 주므로 프리팹을 고칠 필요가 없다.
/// </summary>
[DisallowMultipleComponent]
public class PlayerColorBloom : MonoBehaviour
{
	private const float DeniedToastInterval = 1.5f;
	private const float RingFadeSpeed = 6f;

	[Header("반경")]
	[Tooltip("번짐이 퍼지는 최대 반경(월드 유닛, 타일 1칸 = 1).")]
	[SerializeField, Min(0.5f)] private float maxRadius = 4.5f;

	[Tooltip("번짐 가장자리가 부드럽게 섞이는 폭(월드 유닛).")]
	[SerializeField, Min(0.05f)] private float edgeSoftness = 0.8f;

	[Tooltip("누르고 나서 최대 반경까지 퍼지는 시간(초). 길수록 파동이 천천히 나간다.")]
	[SerializeField, Min(0.05f)] private float expandSeconds = 0.35f;

	[Tooltip("끄거나 게이지가 다했을 때 반경이 줄어드는 시간(초).")]
	[SerializeField, Min(0.05f)] private float collapseSeconds = 0.25f;

	[Header("게이지")]
	[Tooltip("켜져 있을 때 가득 찬 게이지가 바닥나는 시간(초). 이 시간이 지나면 저절로 꺼진다.")]
	[SerializeField, Min(0.1f)] private float drainSeconds = 3.5f;

	[Tooltip("꺼져 있을 때 빈 게이지가 가득 차는 시간(초).")]
	[SerializeField, Min(0.1f)] private float rechargeSeconds = 6f;

	[Tooltip("꺼진 뒤 충전이 시작되기까지 기다리는 시간(초). 켰다 껐다 반복해도 이득이 없게 한다.")]
	[SerializeField, Min(0f)] private float rechargeDelay = 0.35f;

	[Tooltip("꺼진 뒤 다시 켜는 데 필요한 최소 게이지(0~1). 바닥에서 깜빡거리는 연타를 막는다.")]
	[SerializeField, Range(0f, 1f)] private float restartThreshold = 0.25f;

	[Header("연출")]
	[Tooltip("번짐이 퍼져 있는 동안 가장자리 띠의 세기(0~1). 퍼져 나가는 순간에는 항상 1이다.")]
	[SerializeField, Range(0f, 1f)] private float steadyRing = 0.3f;

	[Tooltip("게이지가 비었을 때 슬라임 빛 반경의 최소 배율(0~1). 0이면 완전히 사라진다.")]
	[SerializeField, Range(0f, 1f)] private float minGlowScale = 0.4f;

	private BloomGauge _gauge;
	private PlayerAbilities _abilities;
	private PlayerCompanionSlime _slime;
	private Collider2D _collider;
	private float _radius;
	private float _ring;
	private float _lastDeniedToast = -10f;

	/// <summary>남은 양(0~1).</summary>
	public float Gauge01 => _gauge != null ? _gauge.Value : 1f;

	/// <summary>번짐이 켜져 있는지(켰고 게이지가 남아 있다).</summary>
	public bool IsActive => _gauge != null && _gauge.IsActive;

	/// <summary>지금 퍼져 있는 반경(월드 유닛). 꺼진 뒤 줄어드는 동안에도 0보다 크다.</summary>
	public float Radius => _radius;

	public float MaxRadius => maxRadius;

	private Vector3 Center => _collider != null ? (Vector3)_collider.bounds.center : transform.position;

	private void Awake()
	{
		_abilities = GetComponent<PlayerAbilities>();
		_collider = GetComponent<Collider2D>();
		_gauge = new BloomGauge(drainSeconds, rechargeSeconds, rechargeDelay, restartThreshold);
	}

	private void OnDisable()
	{
		_radius = 0f;
		_ring = 0f;
		_gauge?.Reset();

		if (WorldColorStateManager.Instance != null)
		{
			WorldColorStateManager.Instance.ClearBloom();
		}

		SetSlimeGlow(1f);
	}

	private void Update()
	{
		// 쓸 수 없게 되면(봉인 구역, 방이 허용하지 않음, 사망) 켜져 있어도 끈다.
		if (_gauge.IsActive && !CanUse())
		{
			_gauge.End();
		}

		_gauge.Tick(Time.deltaTime);
		UpdateRadius(Time.deltaTime);
		SetSlimeGlow(Mathf.Lerp(minGlowScale, 1f, _gauge.Value));
	}

	/// <summary>번짐 키를 눌렀을 때(Input: started). 꺼져 있으면 켜고, 켜져 있으면 끈다(토글).</summary>
	public void OnInputBloomToggle()
	{
		if (DialogueBox.IsOpen || _abilities == null || !PlayerAbilities.Has(AbilityIds.ColorBloom))
		{
			return;
		}

		if (_gauge.IsActive)
		{
			_gauge.End();
			return;
		}

		// 능력은 있는데 방이 허용하지 않으면 이유를 알려 준다(연타해도 문구가 쌓이지 않게 간격을 둔다).
		if (!RoomInfo.CurrentAllowsColorBloom)
		{
			if (Time.unscaledTime - _lastDeniedToast >= DeniedToastInterval)
			{
				_lastDeniedToast = Time.unscaledTime;
				HudOverlay.Toast("이곳에서는 " + PlayerAbilities.DisplayName(AbilityIds.ColorBloom) + "을 쓸 수 없다", 1.5f);
			}

			return;
		}

		if (CanUse())
		{
			_gauge.TryBegin();
		}
	}

	private bool CanUse()
	{
		return _abilities != null && _abilities.CanUse(AbilityIds.ColorBloom);
	}

	private void UpdateRadius(float deltaTime)
	{
		bool active = _gauge.IsActive;
		float target = active ? maxRadius : 0f;
		float seconds = target > _radius ? expandSeconds : collapseSeconds;
		_radius = Mathf.MoveTowards(_radius, target, maxRadius / Mathf.Max(0.01f, seconds) * deltaTime);

		// 퍼져 나가는 동안은 가장자리 띠가 밝고, 다 퍼진 뒤와 줄어드는 동안에는 은은하게 남는다.
		float targetRing;
		if (active)
		{
			targetRing = _radius < maxRadius - 0.01f ? 1f : steadyRing;
		}
		else
		{
			targetRing = _radius > 0.01f ? steadyRing : 0f;
		}

		_ring = Mathf.MoveTowards(_ring, targetRing, RingFadeSpeed * deltaTime);

		WorldColorStateManager colorManager = WorldColorStateManager.Instance;
		if (colorManager == null)
		{
			return;
		}

		if (_radius > 0.001f)
		{
			colorManager.SetBloom(Center, _radius, edgeSoftness, _ring);
		}
		else
		{
			colorManager.ClearBloom();
		}
	}

	private void SetSlimeGlow(float scale)
	{
		if (_slime == null)
		{
			_slime = GetComponentInChildren<PlayerCompanionSlime>(true);
		}

		if (_slime != null)
		{
			_slime.GlowScale = scale;
		}
	}
}
