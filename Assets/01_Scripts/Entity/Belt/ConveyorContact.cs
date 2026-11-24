using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 컨베이어(SurfaceEffector2D) 위에 서 있는 동안의 접촉 상태. 플레이어와 큐브(GravityObjectLogic)가 같은 코드를 복사해 쓰던 것을 모았다.
/// 사용: OnCollisionEnter/Stay2D에서 <see cref="OnContact"/>, OnCollisionExit2D에서 <see cref="OnExit"/>, FixedUpdate에서 <see cref="Tick"/>을 부르고
/// 이동 속도에 <see cref="Speed"/>를 더한다.
/// </summary>
public sealed class ConveyorContact
{
	// 이웃한 벨트 조각들은 충돌 콜백 순서가 제각각이라, 떠나는 조각의 Exit가 다음 조각의 Stay보다 먼저 와서
	// 속도가 잠깐 0이 되는 것을 막기 위해 직전 속도를 아주 잠깐 유지한다.
	private const float GraceTime = 0.05f;

	private readonly HashSet<SurfaceEffector2D> _active = new HashSet<SurfaceEffector2D>();
	private float _graceTimer;

	/// <summary>컨베이어가 밀어 주는 가로 속도. 닿고 있지 않으면 0.</summary>
	public float Speed { get; private set; }

	/// <summary>충돌 대상이 컨베이어면 접촉으로 기록하고 속도를 갱신한다.</summary>
	public void OnContact(Collision2D collision)
	{
		SurfaceEffector2D effector = collision.gameObject.GetComponent<SurfaceEffector2D>();
		if (effector == null)
		{
			return;
		}

		_active.Add(effector);
		Speed = effector.speed;
		_graceTimer = GraceTime;
	}

	/// <summary>컨베이어에서 떨어졌다. 바로 속도를 지우지 않고 유예 시간을 시작한다.</summary>
	public void OnExit(Collision2D collision)
	{
		SurfaceEffector2D effector = collision.gameObject.GetComponent<SurfaceEffector2D>();
		if (effector == null)
		{
			return;
		}

		_active.Remove(effector);
		_graceTimer = GraceTime;
	}

	/// <summary>FixedUpdate마다 부른다. 사라졌거나 꺼진 컨베이어를 정리하고, 접촉이 없고 유예도 끝났으면 속도를 0으로 만든다.</summary>
	public void Tick(float fixedDeltaTime)
	{
		_active.RemoveWhere(IsGone);
		if (_active.Count > 0)
		{
			return;
		}

		if (_graceTimer > 0f)
		{
			_graceTimer -= fixedDeltaTime;
			return;
		}

		Speed = 0f;
	}

	private static bool IsGone(SurfaceEffector2D effector)
	{
		return effector == null || !effector.isActiveAndEnabled;
	}
}
