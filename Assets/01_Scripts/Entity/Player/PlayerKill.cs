using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 위험물이 플레이어를 죽일 때 쓰는 공통 진입점. 예전에는 전기벽, 불꽃, 쿵쿵이, 바위, 킬 타일맵, 전기 방벽, 톱날이
/// 같은 "효과음 → PlayerDeath.Die() → 없으면 씬 다시 열기" 블록을 각자 들고 있었고 서로 조금씩 달랐다.
/// 죽음 정책(이미 죽었으면 아무 일도 안 함, 효과음은 한 번만, PlayerDeath가 없으면 씬을 다시 연다)을 여기서만 정한다.
/// </summary>
public static class PlayerKill
{
	/// <summary>
	/// target(또는 그 부모)의 PlayerDeath로 죽인다. 이미 죽은 상태면 효과음 없이 false를 돌려준다.
	/// PlayerDeath가 없는 오브젝트(테스트용 플레이어 등)면 활성 씬을 다시 열고 true를 돌려준다.
	/// </summary>
	/// <param name="target">닿은 플레이어(의 일부) 오브젝트. 태그 검사는 부르는 쪽이 한다.</param>
	/// <param name="sfx">죽는 순간 한 번 재생할 효과음(선택).</param>
	public static bool TryKill(GameObject target, AudioClip sfx = null)
	{
		if (target == null)
		{
			return false;
		}

		PlayerDeath death = target.GetComponent<PlayerDeath>();
		if (death == null)
		{
			death = target.GetComponentInParent<PlayerDeath>();
		}

		if (death == null)
		{
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
			return true;
		}

		if (death.IsDead)
		{
			return false;
		}

		if (sfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(sfx);
		}

		death.Die();
		return true;
	}
}
