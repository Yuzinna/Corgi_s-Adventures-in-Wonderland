using UnityEngine;

/// <summary>E 상호작용 스캔에 쓰는 설정 값. PlayerLogic의 인스펙터 필드를 호출할 때마다 모아 넘긴다(값 복사 없이 플레이 중 수정이 반영된다).</summary>
public readonly struct InteractionScanSettings
{
	public readonly float Radius;
	public readonly LayerMask Layers;

	public InteractionScanSettings(float radius, LayerMask layers)
	{
		Radius = radius;
		Layers = layers;
	}
}

/// <summary>
/// 플레이어의 "E 키 상호작용": 누구에게 말을 걸지 고르고 실행한다. PlayerLogic에서 상호작용 책임만 떼어 냈다.
/// - 강제 대상(대화창, 엔딩 연출처럼 E를 가로채는 쪽)이 있으면 스캔 없이 그 대상에게만 보낸다. 여러 대상이 겹치면 가장 나중에 올린 대상이
///   받고, 그 대상이 빠지면 이전 대상이 다시 받는다(TargetStack).
/// - 없으면 반경 안의 IInteractable 중 가장 가까운 하나를 골라 실행한다.
/// - 대상이 스스로 "지금은 안 된다"고 하는 경우(IInteractionGate)에는 Interact 대신 대상 고유의 반응과 막힘 대화창을 보인다.
/// 일시정지 검사와 이동 잠금은 PlayerLogic의 몫이라 여기서 다루지 않는다. 상태는 강제 대상 목록과 재사용 버퍼뿐이다.
/// </summary>
public sealed class PlayerInteractor
{
	private const int BufferSize = 32;

	private readonly PlayerLogic _player;
	private readonly Transform _transform;
	private readonly Collider2D[] _overlapBuffer = new Collider2D[BufferSize];
	private readonly TargetStack<IInteractable> _forcedTargets = new TargetStack<IInteractable>(IsAlive);

	public PlayerInteractor(PlayerLogic player)
	{
		_player = player;
		_transform = player.transform;
	}

	/// <summary>
	/// E를 이 대상에게만 보내게 한다(대화창이 열려 있는 동안 다음 줄로 넘기는 용도). 이미 다른 강제 대상이 있으면 이 대상이 먼저 받고,
	/// RemoveForcedTarget으로 빠지면 이전 대상이 다시 받는다.
	/// </summary>
	public void AddForcedTarget(IInteractable target)
	{
		_forcedTargets.Push(target);
	}

	/// <summary>올려 둔 강제 대상을 뺀다. 올린 적 없으면 아무 일도 없고, 다른 강제 대상은 그대로 남는다.</summary>
	public void RemoveForcedTarget(IInteractable target)
	{
		_forcedTargets.Remove(target);
	}

	/// <summary>E를 눌렀을 때 한 번 호출한다.</summary>
	public void Interact(in InteractionScanSettings settings)
	{
		IInteractable forced = _forcedTargets.Top;
		if (forced != null)
		{
			forced.Interact(_player);
			return;
		}

		IInteractable closest = FindClosest(settings);
		if (closest == null)
		{
			return;
		}

		// 스스로 상호작용 가능 여부를 관리하는 대상(IInteractionGate)이 막혀 있으면 Interact 대신
		// 대상 고유의 반응 + 하단 대화창(InteractionDialogue 또는 기본 문구)을 보인다.
		if (closest is IInteractionGate gate && !gate.CanInteract(_player))
		{
			gate.OnInteractBlocked(_player);
			InteractionDialogue.ShowBlocked(closest as Component, gate.BlockedFallbackLine, _player);
			return;
		}

		closest.Interact(_player);
	}

	/// <summary>빼지 못한 채 파괴된 강제 대상은 없는 것으로 본다(파괴된 대상에게 E를 보내지 않는다).</summary>
	private static bool IsAlive(IInteractable target)
	{
		return !(target is UnityEngine.Object unityObject) || unityObject != null;
	}

	/// <summary>플레이어 중심에서 반경 안의 상호작용 물체 중 가장 가까운 하나. 없으면 null.</summary>
	private IInteractable FindClosest(in InteractionScanSettings settings)
	{
		int hitCount = Physics2D.OverlapCircle(_transform.position, settings.Radius, PlayerPhysics.CreateFilter(settings.Layers), _overlapBuffer);

		IInteractable closest = null;
		float minDistance = float.MaxValue;
		for (int i = 0; i < hitCount; i++)
		{
			Collider2D hit = _overlapBuffer[i];
			if (hit == null)
			{
				continue;
			}

			IInteractable interactable = hit.GetComponent<IInteractable>();
			if (interactable == null)
			{
				continue;
			}

			float distance = Vector2.Distance(_transform.position, hit.transform.position);
			if (distance < minDistance)
			{
				minDistance = distance;
				closest = interactable;
			}
		}

		return closest;
	}
}
