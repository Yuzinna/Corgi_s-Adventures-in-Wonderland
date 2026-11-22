using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDeath : MonoBehaviour
{
	[Header("데스 연출 설정")]
	public float deathJumpForce = 15f; // 위로 튀어오르는 힘
	public float reloadDelay = 2.0f;   // 떨어지고 나서 재시작될 때까지 기다리는 시간

	[Header("사운드")]
	public AudioClip deathSfx;

	private static readonly int AnimHashAlive = Animator.StringToHash("Alive");

	private Animator _animator;
	private PlayerInput _input;
	private PlayerLogic _logic;
	private Rigidbody2D _rb;

	private bool _isDead = false;
	public bool IsDead => _isDead;

	private void Awake()
	{
		_animator = GetComponent<Animator>();
		_input = GetComponent<PlayerInput>();
		_logic = GetComponent<PlayerLogic>();
		_rb = GetComponent<Rigidbody2D>();
	}

	public void Die()
	{
		if (_isDead)
			return;
		_isDead = true;

		StartCoroutine(DeathRoutine());
	}

	private IEnumerator DeathRoutine()
	{
		Debug.Log("플레이어 사망");

		if (deathSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(deathSfx);
		}

		// 죽는 순간 애니메이터의 Alive 파라미터를 끈다.
		if (_animator != null) _animator.SetBool(AnimHashAlive, false);

		if (StageRestartManager.Instance != null)
		{
			StageRestartManager.Instance.FreezeCameraForDeath();
		}

		// 1. 조작 및 이동 스크립트 끄기 (플레이어가 움직이지 못하게 막음)
		if (_input != null) _input.enabled = false;
		if (_logic != null)
		{
			// 로직을 끄기 전에 이동을 잠가 둔다. 걷는 중에 죽어도 걷기 소리가 재시작 때까지 계속 나지 않게 한다.
			_logic.SetMovementLocked(true);
			_logic.enabled = false;
		}

		// 2. 플레이어의 모든 콜라이더(충돌체) 끄기
		Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
		foreach (var col in colliders)
		{
			col.enabled = false;
		}

		// 3. 물리 엔진 조작: 멈췄다가 튀어 오르기
		if (_rb != null)
		{
			// 기존 관성 지우기
			_rb.linearVelocity = Vector2.zero;

			// 기본은 바닥에서 위로, 반중력일 땐 천장에서 아래로 튀어 오른다.
			Vector2 jumpDirection = Vector2.up;
			if (GravityManager.Instance != null && GravityManager.Instance.CurrentDirection == eGravityDirection.Inverse)
			{
				jumpDirection = Vector2.down;
			}

			_rb.AddForce(jumpDirection * deathJumpForce, ForceMode2D.Impulse);
		}

		// 4. 공중에 떴다가 화면 밖으로 떨어질 때까지 대기
		yield return new WaitForSeconds(reloadDelay);

		// 5. 대기가 끝나면 시작 지점으로 카메라를 이동한 뒤 씬 재시작
		if (StageRestartManager.Instance != null)
		{
			StageRestartManager.Instance.RestartCurrentStageAfterDeath();
		}
		else
		{
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
		}
	}
}
