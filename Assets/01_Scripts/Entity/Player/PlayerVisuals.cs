using UnityEngine;

/// <summary>
/// 플레이어의 겉모습(애니메이터 값, 스프라이트 방향과 중력에 따른 상하 반전). PlayerLogic에서 그리는 쪽만 떼어 냈다.
/// 어느 쪽을 보는지, 어떤 속도인지 같은 판단은 PlayerLogic가 하고, 여기는 받은 값을 애니메이터와 스프라이트에 반영한다.
/// 애니메이터나 스프라이트가 없으면(null) 아무 일도 하지 않는다.
/// </summary>
public sealed class PlayerVisuals
{
	private static readonly int AnimHashSpeed = Animator.StringToHash("Speed");
	private static readonly int AnimHashIsGrounded = Animator.StringToHash("IsGrounded");
	private static readonly int AnimHashIsPushing = Animator.StringToHash("IsPushing");
	private static readonly int AnimHashYSpeed = Animator.StringToHash("YSpeed");
	private static readonly int AnimHashAlive = Animator.StringToHash("Alive");

	private readonly Animator _animator;
	private readonly SpriteRenderer _spriteRenderer;

	public PlayerVisuals(Animator animator, SpriteRenderer spriteRenderer)
	{
		_animator = animator;
		_spriteRenderer = spriteRenderer;
	}

	/// <summary>살아 있는 상태로 시작한다(죽으면 PlayerDeath가 Alive를 끈다).</summary>
	public void MarkAlive()
	{
		if (_animator != null)
		{
			_animator.SetBool(AnimHashAlive, true);
		}
	}

	/// <summary>바라보는 방향에 맞춰 스프라이트를 좌우로 뒤집는다(왼쪽이면 flipX).</summary>
	public void SetFacing(int facingDir)
	{
		if (_spriteRenderer != null)
		{
			_spriteRenderer.flipX = facingDir == -1;
		}
	}

	/// <summary>중력 방향이 바뀌면 스프라이트의 상하를 뒤집는다(1이면 정상, -1이면 거꾸로). 크기(절댓값)는 유지한다.</summary>
	public void ApplyGravityFlip(float gravityDirection)
	{
		if (_spriteRenderer == null)
		{
			return;
		}

		Vector3 currentScale = _spriteRenderer.transform.localScale;
		_spriteRenderer.transform.localScale = new Vector3(
			Mathf.Abs(currentScale.x),
			gravityDirection * Mathf.Abs(currentScale.y),
			Mathf.Abs(currentScale.z));
	}

	/// <summary>애니메이터 파라미터를 갱신한다. verticalVelocity는 월드 y 속도이고, 중력 방향을 곱해 "위로 올라가면 양수"로 바꾼다.</summary>
	public void UpdateAnimation(float moveX, float moveSpeed, float verticalVelocity, float gravityDirection, bool isGrounded, bool isPushing)
	{
		if (_animator == null)
		{
			return;
		}

		_animator.SetFloat(AnimHashSpeed, Mathf.Abs(moveX * moveSpeed));
		_animator.SetBool(AnimHashIsGrounded, isGrounded);
		_animator.SetBool(AnimHashIsPushing, isPushing);
		_animator.SetFloat(AnimHashYSpeed, verticalVelocity * gravityDirection);
	}
}
