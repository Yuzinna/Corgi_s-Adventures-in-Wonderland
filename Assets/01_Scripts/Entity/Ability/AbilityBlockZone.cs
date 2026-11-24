using UnityEngine;

/// <summary>
/// 능력 봉인 구역. 트리거 콜라이더 안에 있는 동안 플레이어는 능력(중력 반전, 색 번짐)을 쓸 수 없다.
/// 능력 없이 풀도록 설계된 기존 퍼즐 방을 보호하는 데 쓴다(스위치로만 중력을 바꾼다는 전제를 지킨다).
/// 방 전체를 덮으려면 방 크기의 박스 콜라이더 하나를 두면 된다. 색 번짐이 켜져 있다가 봉인 구역에 들어가면 곧바로 꺼진다.
/// 구멍(Floating Switch)에 슬라임을 보내는 기존 동작은 능력이 아니므로 봉인 대상이 아니다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class AbilityBlockZone : MonoBehaviour
{
	private void Reset()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		PlayerAbilities abilities = Find(other);
		if (abilities != null)
		{
			abilities.EnterBlockZone(this);
		}
	}

	private void OnTriggerExit2D(Collider2D other)
	{
		PlayerAbilities abilities = Find(other);
		if (abilities != null)
		{
			abilities.ExitBlockZone(this);
		}
	}

	private static PlayerAbilities Find(Collider2D other)
	{
		if (!other.CompareTag("Player"))
		{
			return null;
		}

		return other.GetComponentInParent<PlayerAbilities>();
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.9f, 0.3f, 0.9f, 0.9f);
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
		}
	}
}
