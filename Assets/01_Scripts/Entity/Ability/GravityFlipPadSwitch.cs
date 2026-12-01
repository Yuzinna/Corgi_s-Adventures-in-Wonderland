using UnityEngine;

/// <summary>
/// 반전 표시(<see cref="GravityFlipPad"/>)의 E 상호작용 영역. 표시가 실행 중에 자식으로 만든다(Interactable 레이어의 트리거,
/// 표시 칸과 바닥 표시는 위쪽, 천장 표시는 아래쪽을 덮는다). 표시 자체는 Ground 레이어(콜라이더는 실행 중에 꺼진다)라 E 탐색에 잡히지 않아서 따로 둔다.
///
/// - 거꾸로 발바닥을 얻었고 이 표시 안에 서 있으면 E로 중력을 뒤집는다(<see cref="PlayerAbilities.TryUseGravityFlip"/>).
/// - 능력이 없으면 막혀서 표시를 조사하는 한 줄이 대화창에 뜬다(능력을 얻으면 쓸 수 있다는 암시).
/// - 능력이 있는데 표시 안이 아니면(옆에 서서 눌렀다) 화면 위에 짧게 알린다. 표시 안인데 지금 쓸 수 없으면(봉인 구역, 연출 중 등) 아무 일도 없다.
/// </summary>
[DisallowMultipleComponent]
public sealed class GravityFlipPadSwitch : MonoBehaviour, IInteractable, IInteractionGate
{
	private const float ToastInterval = 1.5f;
	private const string FloorLine = "위쪽 화살표가 새겨진 표시다. 지금은 아무 일도 일어나지 않는다.";
	private const string CeilingLine = "아래쪽 화살표가 새겨진 표시다. 지금은 아무 일도 일어나지 않는다.";

	private GravityFlipPad _pad;
	private float _lastToast = -10f;

	public GravityFlipPad Pad => _pad;

	public void Bind(GravityFlipPad pad)
	{
		_pad = pad;
	}

	public bool CanInteract(PlayerLogic player)
	{
		PlayerAbilities abilities = AbilitiesOf(player);
		return abilities != null && _pad != null && abilities.PadUnderPlayer() == _pad && abilities.CanUse(AbilityIds.GravityFlip);
	}

	public void Interact(PlayerLogic player)
	{
		PlayerAbilities abilities = AbilitiesOf(player);
		if (abilities != null && abilities.PadUnderPlayer() == _pad)
		{
			abilities.TryUseGravityFlip();
		}
	}

	public void OnInteractBlocked(PlayerLogic player)
	{
		if (!PlayerAbilities.Has(AbilityIds.GravityFlip) || player == null || player.IsMovementLocked)
		{
			return;
		}

		PlayerAbilities abilities = AbilitiesOf(player);
		bool standingHere = abilities != null && abilities.PadUnderPlayer() == _pad;
		if (!standingHere && Time.unscaledTime - _lastToast >= ToastInterval)
		{
			_lastToast = Time.unscaledTime;
			HudOverlay.Toast("화살표 표시 안에 서서 {Interact}를 누른다", 1.5f);
		}
	}

	/// <summary>능력이 없을 때만 대화창에 조사 문구를 띄운다(능력이 있으면 OnInteractBlocked가 짧게 알린다).</summary>
	public string BlockedFallbackLine
	{
		get
		{
			if (PlayerAbilities.Has(AbilityIds.GravityFlip))
			{
				return null;
			}

			return _pad != null && _pad.Side == GravityFlipPadSide.Ceiling ? CeilingLine : FloorLine;
		}
	}

	private static PlayerAbilities AbilitiesOf(PlayerLogic player)
	{
		return player != null ? player.GetComponent<PlayerAbilities>() : null;
	}
}
