using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 능력. 보유 여부는 <see cref="GameSession.Abilities"/>(저장됨)에 있고, 이 컴포넌트는 "지금 쓸 수 있는가"와 사용을 맡는다.
/// PlayerInput이 플레이어에 붙여 주므로 프리팹을 고칠 필요가 없다. 능력이 없으면 아무 일도 하지 않는다(기존 맵은 그대로).
///
/// 거꾸로 발바닥(<see cref="AbilityIds.GravityFlip"/>): 중력 방향을 뒤집는다. 따로 누르는 키가 없고, 반전 표시(<see cref="GravityFlipPad"/>)
/// 안에 서서 E를 누르면 표시의 상호작용 영역(<see cref="GravityFlipPadSwitch"/>)이 <see cref="TryUseGravityFlip"/>을 부른다(표시는 부딪히지 않는 구역이다).
/// 평소에는 바닥 표시, 뒤집혀 천장에 서 있을 때는 천장 표시에서만 듣는다. 쓸 수 있는 표시는 깜빡인다.
/// 표시가 없는 방(허브, 퍼즐 방, RoomInfo가 없는 기존 맵)에서는 쓸 수 없으므로 방 단위 허용 설정은 없다.
/// GravityManager의 수동 스위치와 같은 경로를 쓰므로 스위치가 방향을 잠그고 있으면 거부된다. 뒤집은 뒤 착지해야 다시 쓸 수 있고,
/// 이동이 잠긴 동안(대화, 이벤트 연출 등)에도 쓸 수 없다.
/// 능력 봉인 구역(<see cref="AbilityBlockZone"/>) 안에서는 쓸 수 없다. 능력으로 뒤집힌 채 봉인 구역에 들어가면 중력을 원래대로 돌린다(갇힘 방지).
///
/// 색 번짐(<see cref="AbilityIds.ColorBloom"/>, F 임시): 슬라임 동료가 합류하면 쓸 수 있다. 사용 자체는 <see cref="PlayerColorBloom"/>이 맡고,
/// 이 컴포넌트는 "쓸 수 있는가"(<see cref="CanUse"/>)와 능력 줄 표시만 맡는다.
/// </summary>
[DisallowMultipleComponent]
public class PlayerAbilities : MonoBehaviour
{
	private const float LandingGrace = 0.12f;

	/// <summary>능력을 새로 얻었을 때(이미 가진 능력은 알리지 않는다).</summary>
	public static event Action<string> OnAbilityGranted;

	private readonly HashSet<AbilityBlockZone> _zones = new HashSet<AbilityBlockZone>();
	private PlayerLogic _player;
	private Collider2D _body;
	private GravityFlipPad _readyPad;
	private PlayerDeath _death;
	private PlayerColorBloom _bloom;
	private GravityManager _subscribedTo;
	private bool _flipSpent;          // 뒤집은 뒤 아직 착지하지 않았다
	private float _flipTime = -10f;
	private bool _invertedByAbility;  // 지금의 뒤집힌 중력이 능력 때문이다
	private bool _applyingFlip;
	private string _lastLine;
	private bool _lastUsable;

	public static bool Has(string abilityId)
	{
		if (string.IsNullOrEmpty(abilityId))
		{
			return false;
		}

		// 색 번짐은 획득 오브젝트 없이 슬라임 동료가 합류하면 쓸 수 있다.
		if (abilityId == AbilityIds.ColorBloom && GameFlags.Has(FlagIds.CompanionSlimeJoined))
		{
			return true;
		}

		return GameSession.Abilities.Contains(abilityId);
	}

	/// <summary>능력을 준다. 같은 ID의 플래그도 함께 켠다(플래그 조건으로 문을 열 수 있게). 처음 얻을 때만 true.</summary>
	public static bool Grant(string abilityId)
	{
		if (string.IsNullOrEmpty(abilityId))
		{
			return false;
		}

		bool added = GameSession.Abilities.Add(abilityId);
		GameFlags.Set(abilityId);
		if (added)
		{
			OnAbilityGranted?.Invoke(abilityId);
		}

		return added;
	}

	/// <summary>능력을 거둔다(디버그와 테스트용). 같은 ID의 플래그도 끈다.</summary>
	public static void Revoke(string abilityId)
	{
		if (string.IsNullOrEmpty(abilityId))
		{
			return;
		}

		GameSession.Abilities.Remove(abilityId);
		GameFlags.Clear(abilityId);
	}

	public static string DisplayName(string abilityId)
	{
		return AbilityCatalog.DisplayName(abilityId);
	}

	/// <summary>봉인 구역 안에 있는지.</summary>
	public bool IsBlocked
	{
		get
		{
			_zones.RemoveWhere(zone => zone == null || !zone.isActiveAndEnabled);
			return _zones.Count > 0;
		}
	}

	public bool CanUse(string abilityId)
	{
		if (!Has(abilityId) || IsBlocked)
		{
			return false;
		}

		if (_death != null && _death.IsDead)
		{
			return false;
		}

		if (abilityId == AbilityIds.GravityFlip)
		{
			// 이동이 잠긴 동안(대화, 이벤트 연출, 운행 중인 엘리베이터 등)에는 뒤집어서 그 자리를 벗어날 수 없다.
			if (_player != null && _player.IsMovementLocked)
			{
				return false;
			}

			GravityManager gravity = GravityManager.Instance;
			return gravity != null && !gravity.IsDirectionLocked && !_flipSpent && PadUnderPlayer() != null;
		}

		if (abilityId == AbilityIds.ColorBloom)
		{
			// 방이 허용하지 않으면(RoomInfo가 없는 기존 Last/ 맵 포함) 쓸 수 없다.
			return RoomInfo.CurrentAllowsColorBloom;
		}

		return true;
	}

	/// <summary>코기가 지금 서 있는 반전 표시(중력 방향에 맞는 쪽). 바닥에 서 있지 않거나 표시 위가 아니면 null.</summary>
	public GravityFlipPad PadUnderPlayer()
	{
		if (_body == null || _player == null || !_player.IsGrounded)
		{
			return null;
		}

		GravityManager gravity = GravityManager.Instance;
		bool inverted = gravity != null && gravity.CurrentDirection == eGravityDirection.Inverse;
		return GravityFlipPad.FindUnder(_body.bounds, inverted);
	}

	private void Awake()
	{
		_player = GetComponent<PlayerLogic>();
		_body = GetComponent<Collider2D>();   // PlayerLogic과 같은 몸 콜라이더
		_death = GetComponent<PlayerDeath>();
	}

	private void OnEnable()
	{
		Subscribe();
	}

	private void OnDisable()
	{
		Unsubscribe();
		ShowReadyPad(null);
		_zones.Clear();
		_lastLine = null;
		HudOverlay.SetAbilityLine(string.Empty, false);
	}

	private void Update()
	{
		if (_flipSpent && _player != null && _player.IsGrounded && Time.time - _flipTime > LandingGrace)
		{
			_flipSpent = false;
		}

		ShowReadyPad(Has(AbilityIds.GravityFlip) && CanUse(AbilityIds.GravityFlip) ? PadUnderPlayer() : null);
		RefreshLine();
	}

	// 지금 능력을 쓸 수 있는 표시만 깜빡이게 한다.
	private void ShowReadyPad(GravityFlipPad pad)
	{
		if (pad == _readyPad)
		{
			return;
		}

		if (_readyPad != null)
		{
			_readyPad.SetReady(false);
		}

		_readyPad = pad;
		if (pad != null)
		{
			pad.SetReady(true);
		}
	}

	/// <summary>거꾸로 발바닥을 쓴다(반전 표시의 E가 부른다). 지금 쓸 수 없으면(표시 위가 아니다 등) false.</summary>
	public bool TryUseGravityFlip()
	{
		if (!CanUse(AbilityIds.GravityFlip))
		{
			return false;
		}

		GravityManager gravity = GravityManager.Instance;
		eGravityDirection next = gravity.CurrentDirection == eGravityDirection.Normal
			? eGravityDirection.Inverse
			: eGravityDirection.Normal;

		_applyingFlip = true;
		bool changed = gravity.TryChangeDirectionManual(next);
		_applyingFlip = false;
		if (!changed)
		{
			return false;
		}

		_flipSpent = true;
		_flipTime = Time.time;
		_invertedByAbility = next == eGravityDirection.Inverse;
		GameSounds.Play(s => s.gravityFlip);
		return true;
	}

	/// <summary>AbilityBlockZone이 호출한다.</summary>
	public void EnterBlockZone(AbilityBlockZone zone)
	{
		_zones.Add(zone);

		// 능력으로 뒤집힌 채 봉인 구역에 들어오면 능력으로 돌아올 수 없으므로 원래대로 돌려 준다.
		GravityManager gravity = GravityManager.Instance;
		if (_invertedByAbility && gravity != null && gravity.CurrentDirection == eGravityDirection.Inverse && !gravity.IsDirectionLocked)
		{
			_applyingFlip = true;
			gravity.TryChangeDirectionManual(eGravityDirection.Normal);
			_applyingFlip = false;
			_invertedByAbility = false;
		}
	}

	public void ExitBlockZone(AbilityBlockZone zone)
	{
		_zones.Remove(zone);
	}

	private void Subscribe()
	{
		GravityManager gravity = GravityManager.Instance;
		if (gravity != null && _subscribedTo != gravity)
		{
			Unsubscribe();
			gravity.OnGravityDirectionChanged += HandleDirectionChanged;
			_subscribedTo = gravity;
		}
	}

	private void Unsubscribe()
	{
		if (_subscribedTo != null)
		{
			_subscribedTo.OnGravityDirectionChanged -= HandleDirectionChanged;
		}

		_subscribedTo = null;
	}

	private void HandleDirectionChanged(eGravityDirection direction)
	{
		// 스위치 등 능력 밖의 원인으로 바뀌면 "능력으로 뒤집힘" 표시를 지운다.
		if (!_applyingFlip)
		{
			_invertedByAbility = false;
		}
	}

	private void RefreshLine()
	{
		// GravityManager는 씬 사이에 살아 있으므로 늦게 생겨도 구독한다.
		if (_subscribedTo == null)
		{
			Subscribe();
		}

		// 능력 줄은 키로 쓰는 능력만 보인다. 거꾸로 발바닥은 반전 표시 위에서 E로 쓰므로 줄에 넣지 않는다(표시가 깜빡여 알려 준다).
		string line = string.Empty;
		bool usable = false;

		if (Has(AbilityIds.ColorBloom))
		{
			if (_bloom == null)
			{
				_bloom = GetComponent<PlayerColorBloom>();
			}

			line += (line.Length > 0 ? "    " : string.Empty) + "[" + InputBindings.KeyLabel("ColorBloom") + "] " + DisplayName(AbilityIds.ColorBloom) + BloomGaugeText();
			usable |= CanUse(AbilityIds.ColorBloom) && (_bloom == null || _bloom.IsActive || _bloom.HasCharge);
		}

		if (line == _lastLine && usable == _lastUsable)
		{
			return;
		}

		_lastLine = line;
		_lastUsable = usable;
		HudOverlay.SetAbilityLine(line, usable);
	}

	/// <summary>
	/// 능력 줄에 붙이는 색 번짐의 남은 횟수와 게이지(임시 표시. 글꼴에 없는 문자를 피해 ASCII만 쓴다).
	/// 예) " 2/3 [||||....]". 횟수가 무제한인 방은 횟수를 쓰지 않는다. 게이지는 켜져 있으면 남은 시간, 꺼져 있으면 켤 수 있을 때 가득, 다 썼으면 빈 칸.
	/// </summary>
	private string BloomGaugeText()
	{
		if (_bloom == null)
		{
			return string.Empty;
		}

		string count = _bloom.IsUnlimited ? string.Empty : " " + _bloom.ChargesRemaining + "/" + _bloom.ChargesMax;
		const int cells = 8;
		int filled = Mathf.Clamp(Mathf.RoundToInt(_bloom.Gauge01 * cells), 0, cells);
		return count + " [" + new string('|', filled) + new string('.', cells - filled) + "]";
	}
}
