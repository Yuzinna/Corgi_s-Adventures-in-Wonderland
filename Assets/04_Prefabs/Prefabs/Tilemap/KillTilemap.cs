using UnityEngine;

public class KillTilemap : MonoBehaviour
{
	[Header("사망 효과음 (선택)")]
	[Tooltip("가시에 찔리거나 용암에 빠질 때 날 소리를 넣어주세요")]
	public AudioClip killSfx;

	// 1. 트리거 모드일 때 (Is Trigger가 켜져 있어서 뚫고 들어갈 때 - 예: 용암)
	private void OnTriggerEnter2D(Collider2D collision)
	{
		CheckAndKillPlayer(collision.gameObject);
	}

	// 2. 물리 충돌 모드일 때 (Is Trigger가 꺼져 있어서 쿵 부딪힐 때 - 예: 단단한 가시)
	private void OnCollisionEnter2D(Collision2D collision)
	{
		CheckAndKillPlayer(collision.gameObject);
	}

	// 🔥 공통 사망 처리 로직
	private void CheckAndKillPlayer(GameObject target)
	{
		if (target.CompareTag("Player"))
		{
			Debug.Log($"💀 코기가 [{gameObject.name}] 함정에 닿아서 죽었습니다!");

			// 사운드, 사망 처리, PlayerDeath가 없을 때의 씬 재시작은 PlayerKill이 맡는다.
			PlayerKill.TryKill(target, killSfx);
		}
	}
}