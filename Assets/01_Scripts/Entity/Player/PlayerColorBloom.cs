using UnityEngine;

/// <summary>
/// 색 번짐(<see cref="AbilityIds.ColorBloom"/>): 한 번 누르면 켜져서 코기 주변 반경에 색이 돌아오고, 그 안의 사물이 깨어난다(토글).
/// 슬라임 동료가 합류하면 쓸 수 있고(<see cref="PlayerAbilities.Has"/>), 게이지(<see cref="BloomGauge"/>)가 다하면 저절로 꺼진다.
/// 다시 누르면 일찍 끌 수 있다. 꺼지면 반경이 다시 줄어들고 사물이 흐려진다.
///
/// - 반경은 0에서 최대까지 퍼져 나가므로 색이 파동처럼 번지고, 파동이 닿은 뒤에야 사물이 깨어난다(<see cref="WorldColorStateManager.GetRestoreAmountAt"/>).
/// - 남은 양은 슬라임 빛(색 유지 원)의 크기로 보여 준다(<see cref="PlayerCompanionSlime.GlowScale"/>).
///   다 쓰기 직전(남은 시간 warnSeconds 아래)에는 번짐의 색이 깜빡여 곧 꺼진다고 알린다(화면만, 판정은 그대로).
/// - 방(<see cref="RoomInfo.AllowColorBloom"/>)이 허용하지 않거나 능력 봉인 구역(<see cref="AbilityBlockZone"/>) 안이면 쓸 수 없다.
///   RoomInfo가 없는 기존 맵(Last/)에서는 쓸 수 없어서 구멍으로 색을 되찾는 기존 방식이 그대로다.
/// - 위험물은 색과 무관하게 항상 작동한다. 이 컴포넌트는 위험물을 건드리지 않는다.
///
/// PlayerInput이 플레이어에 붙여 주므로 프리팹을 고칠 필요가 없다. 그래서 인스펙터 값이 저장되지 않으므로, 수치(반경, 곡선, 게이지, 연출)는
/// <see cref="AbilityTuning"/> 에셋에 있다(플레이 중에 바꾸면 바로 반영되고 플레이를 꺼도 남는다).
/// </summary>
[DisallowMultipleComponent]
public class PlayerColorBloom : MonoBehaviour
{
	private const float DeniedToastInterval = 1.5f;
	private const float RingFadeSpeed = 6f;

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

	public float MaxRadius => Tuning.maxRadius;

	// 에셋의 값을 매번 읽는다(플레이 중에 인스펙터에서 바꾼 값이 다음 프레임부터 반영된다).
	private static ColorBloomTuning Tuning => AbilityTuning.Current.colorBloom;

	private Vector3 Center => _collider != null ? (Vector3)_collider.bounds.center : transform.position;

	private void Awake()
	{
		_abilities = GetComponent<PlayerAbilities>();
		_collider = GetComponent<Collider2D>();
		ColorBloomTuning tuning = Tuning;
		_gauge = new BloomGauge(tuning.drainSeconds, tuning.rechargeSeconds, tuning.rechargeDelay, tuning.restartThreshold);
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

		ColorBloomTuning tuning = Tuning;
		_gauge.SetTiming(tuning.drainSeconds, tuning.rechargeSeconds, tuning.rechargeDelay, tuning.restartThreshold);
		_gauge.Tick(Time.deltaTime);
		UpdateRadius(Time.deltaTime, tuning);
		SetSlimeGlow(Mathf.Lerp(tuning.minGlowScale, 1f, _gauge.Value));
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

	private void UpdateRadius(float deltaTime, ColorBloomTuning tuning)
	{
		float maxRadius = tuning.maxRadius;
		bool active = _gauge.IsActive;
		if (active && _radius < maxRadius)
		{
			// 퍼질 때: 처음에 빠르게 터지고 끝에서 느려지는 곡선. 지금 반경에서 이어서 퍼지므로 줄어드는 도중에 다시 켜도 튀지 않는다.
			float fraction = BloomExpansion.Advance(_radius / maxRadius, deltaTime, tuning.expandSeconds, tuning.expandEase);
			_radius = maxRadius * fraction;
		}
		else if (!active)
		{
			// 줄어들 때: 퍼질 때의 시간 반대. 처음에는 천천히 줄다가 끝에서 한꺼번에 빨려 들어간다. 지금 반경에서 이어서 줄어든다.
			float fraction = BloomExpansion.AdvanceCollapse(_radius / maxRadius, deltaTime, tuning.collapseSeconds, tuning.collapseEase);
			_radius = maxRadius * fraction;
		}
		else
		{
			// 켜져 있고 이미 다 퍼졌으면(또는 최대 반경을 줄였으면) 그 반경에 맞춘다.
			_radius = Mathf.MoveTowards(_radius, maxRadius, maxRadius / Mathf.Max(0.01f, tuning.collapseSeconds) * deltaTime);
		}

		// 퍼져 나가는 동안은 가장자리 띠가 밝고, 다 퍼진 뒤와 줄어드는 동안에는 은은하게 남는다.
		float targetRing;
		if (active)
		{
			targetRing = _radius < maxRadius - 0.01f ? 1f : tuning.steadyRing;
		}
		else
		{
			targetRing = _radius > 0.01f ? tuning.steadyRing : 0f;
		}

		_ring = Mathf.MoveTowards(_ring, targetRing, RingFadeSpeed * deltaTime);

		WorldColorStateManager colorManager = WorldColorStateManager.Instance;
		if (colorManager == null)
		{
			return;
		}

		if (_radius > 0.001f)
		{
			// 매니저의 원은 "안쪽은 온전한 색, 거기서 부드러움만큼 바깥까지 섞임"이다. _radius를 부드러움의 한가운데(0.5, 사물이 깨어나는 선)에 두려고
			// 안쪽 반경을 부드러움의 절반만큼 줄여 넘긴다. 반경이 아직 작을 때는 0 아래로 내려가지 않게 하고, 그동안은 경계가 부드러움의 절반에 머문다.
			float innerRadius = Mathf.Max(0.002f, _radius - tuning.edgeSoftness * 0.5f);
			colorManager.SetBloom(BloomCenter(_radius / maxRadius, tuning.gatherToSlime), innerRadius, tuning.edgeSoftness, _ring, tuning.ringWidth, BlinkStrength(active, tuning));
		}
		else
		{
			colorManager.ClearBloom();
		}
	}

	/// <summary>
	/// 꺼지기 직전의 깜빡임: 남은 시간이 경고 구간(warnSeconds) 안이면 어두운 박자에 화면의 색을 낮춘다(<see cref="BloomBlink"/>).
	/// 화면에만 영향이 있고 판정(<see cref="WorldColorStateManager.GetBloomAmountAt"/>)은 실제로 꺼질 때까지 그대로다.
	/// </summary>
	private float BlinkStrength(bool active, ColorBloomTuning tuning)
	{
		if (!active)
		{
			return 1f;
		}

		float remainingSeconds = _gauge.Value * tuning.drainSeconds;
		return BloomBlink.IsDim(remainingSeconds, tuning.warnSeconds, tuning.blinkStartInterval, tuning.blinkEndInterval)
			? tuning.blinkDimStrength
			: 1f;
	}

	/// <summary>
	/// 파동의 중심. 반경이 클 때는 코기 중심이고, 반경이 줄수록 슬라임 쪽으로 모인다(퍼지기 시작할 때는 슬라임에서 터져 나온다).
	/// 슬라임이 합류하지 않았거나 어깨를 떠나 있으면(구멍으로 가는 중 등) 코기 중심 그대로다.
	/// </summary>
	private Vector3 BloomCenter(float radiusFraction, float gatherToSlime)
	{
		Vector3 center = Center;
		if (gatherToSlime <= 0f)
		{
			return center;
		}

		if (_slime == null)
		{
			_slime = GetComponentInChildren<PlayerCompanionSlime>(true);
		}

		if (_slime == null || !_slime.IsJoined || _slime.IsAway)
		{
			return center;
		}

		float weight = gatherToSlime * BloomExpansion.GatherWeight(radiusFraction);
		return Vector3.Lerp(center, _slime.transform.position, weight);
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
