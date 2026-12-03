using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 색 번짐(<see cref="AbilityIds.ColorBloom"/>): 한 번 누르면 켜져서 코기 주변 반경에 색이 돌아오고, 그 안의 사물이 깨어난다(토글).
/// 슬라임 동료가 합류하면 쓸 수 있고(<see cref="PlayerAbilities.Has"/>), 켤 때마다 가득 찬 게이지(<see cref="BloomGauge"/>)가 다하면 저절로 꺼진다.
/// 다시 누르면 일찍 끌 수 있다. 꺼지면 반경이 다시 줄어들고 사물이 흐려진다.
///
/// - **방마다 켤 수 있는 횟수가 정해져 있다**(<see cref="BloomCharges"/>, RoomInfo의 Color Bloom Uses, 기본은 AbilityTuning의 Uses Per Room).
///   켤 때마다 1회를 쓰고 충전은 없다. 다 쓰면 R(다시 시작)이나 죽어서 방을 다시 불러와야 차고, 세이브 포인트에서 E로 저장할 때마다 찬다(<see cref="RefillCharges"/>, RoomSavePoint가 부른다).
///   남은 횟수는 HUD 능력 줄에 보이고, 다 쓰면 슬라임 빛이 작아진 채로 남는다.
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
	private BloomCharges _charges;
	private bool _chargesDirty = true;
	private PlayerAbilities _abilities;
	private PlayerCompanionSlime _slime;
	private Collider2D _collider;
	private float _radius;
	private float _ring;
	private float _lastDeniedToast = -10f;
	private bool _wasActive;

	/// <summary>
	/// HUD 게이지 칸(0~1). 켜져 있으면 이번 번짐의 남은 시간, 꺼져 있으면 다음에 켤 수 있으면 1(가득 찬 채로 시작하므로), 이 방의 횟수를 다 썼으면 0.
	/// </summary>
	public float Gauge01
	{
		get
		{
			if (_gauge == null)
			{
				return 1f;
			}

			return _gauge.IsActive ? _gauge.Value : (HasCharge ? 1f : 0f);
		}
	}

	/// <summary>번짐이 켜져 있는지(켰고 게이지가 남아 있다).</summary>
	public bool IsActive => _gauge != null && _gauge.IsActive;

	/// <summary>이 방에서 켤 수 있는 횟수가 남아 있는지(무제한이면 항상 true).</summary>
	public bool HasCharge => Charges.HasCharge;

	/// <summary>이 방의 횟수가 무제한인지(RoomInfo의 Color Bloom Uses가 0).</summary>
	public bool IsUnlimited => Charges.IsUnlimited;

	/// <summary>이 방에서 남은 횟수. 무제한이면 0.</summary>
	public int ChargesRemaining => Charges.Remaining;

	/// <summary>이 방의 횟수. 무제한이면 0.</summary>
	public int ChargesMax => Charges.Max;

	/// <summary>이 방의 횟수. 방에 들어온 뒤(또는 다시 불러온 뒤) 처음 필요할 때 RoomInfo에서 정한다.</summary>
	private BloomCharges Charges
	{
		get
		{
			if (_charges == null || _chargesDirty)
			{
				RoomInfo room = RoomInfo.Current;
				int uses = BloomCharges.Resolve(room != null ? room.ColorBloomUses : BloomCharges.UseDefault, Tuning.usesPerRoom);
				_charges = new BloomCharges(uses);
				_chargesDirty = false;
			}

			return _charges;
		}
	}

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
		_gauge = new BloomGauge(Tuning.drainSeconds);
	}

	private void OnEnable()
	{
		// 방을 새로 불러오면(방 이동, R, 죽음) 그 방의 횟수로 다시 채운다. 플레이어가 씬마다 새로 생겨도, 남아 있어도 같다.
		_chargesDirty = true;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		_chargesDirty = true;
	}

	private void OnDisable()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		_radius = 0f;
		_ring = 0f;
		_gauge?.Reset();
		_wasActive = false; // 꺼진 채 다시 켜지므로 꺼지는 소리를 내지 않는다.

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
		_gauge.SetDrainSeconds(tuning.drainSeconds);
		// 카메라 연출이 코기를 붙잡아 둔 동안(레버, 발판, 받이가 대상을 보여 줄 때)은 게이지가 줄지 않는다(progress.md 3-94장).
		_gauge.Tick(CameraFocusShot.IsHoldingPlayer ? 0f : Time.deltaTime);

		// 켜짐과 꺼짐은 이유(키, 게이지가 다함, 쓸 수 없게 됨)와 상관없이 상태가 바뀐 프레임에 한 번 소리를 낸다(progress.md 3-97장).
		if (_gauge.IsActive != _wasActive)
		{
			_wasActive = _gauge.IsActive;
			GameSounds.Play(s => _wasActive ? s.bloomOn : s.bloomOff);
		}

		UpdateRadius(Time.deltaTime, tuning);
		SetSlimeGlow(Mathf.Lerp(tuning.minGlowScale, 1f, Gauge01));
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
			ToastDenied("이곳에서는 " + PlayerAbilities.DisplayName(AbilityIds.ColorBloom) + "을 쓸 수 없다");
			return;
		}

		if (!CanUse())
		{
			return;
		}

		if (!Charges.HasCharge)
		{
			ToastDenied("이 방에서는 " + PlayerAbilities.DisplayName(AbilityIds.ColorBloom) + "을 다 썼다. " + InputBindings.KeyLabel("Restart") + "로 다시 시작하면 다시 찬다");
			return;
		}

		if (_gauge.TryBegin())
		{
			Charges.TryUse();
		}
	}

	/// <summary>
	/// 세이브 포인트(<see cref="RoomSavePoint"/>)에서 E로 저장했을 때(또는 세이브 포인트가 아닌 RoomCheckpoint에 닿았을 때). 이 방에서 처음이면 횟수를 다시 채운다.
	/// refill이 false면(이미 마지막 입구인 체크포인트, 곧 부활한 자리) 닿음만 기록한다. 실제로 횟수가 늘었으면 true.
	/// </summary>
	public bool TouchCheckpoint(string checkpointId, bool refill)
	{
		return Charges.TouchCheckpoint(checkpointId, refill);
	}

	/// <summary>이 방의 색 번짐 횟수를 가득 채운다. 세이브 포인트에서 E로 저장할 때마다 부른다(RoomSavePoint). 실제로 횟수가 늘었으면 true.</summary>
	public bool RefillCharges()
	{
		return Charges.Refill();
	}

	private void ToastDenied(string message)
	{
		if (Time.unscaledTime - _lastDeniedToast < DeniedToastInterval)
		{
			return;
		}

		_lastDeniedToast = Time.unscaledTime;
		HudOverlay.Toast(message, 1.5f);
		GameSounds.Play(s => s.bloomDenied);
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
