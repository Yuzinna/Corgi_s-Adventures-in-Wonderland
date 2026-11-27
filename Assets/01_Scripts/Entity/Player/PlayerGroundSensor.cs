using UnityEngine;

/// <summary>바닥 판정에 쓰는 설정 값. PlayerLogic의 인스펙터 필드를 호출할 때마다 모아 넘긴다(값 복사 없이 플레이 중 수정이 반영된다).</summary>
public readonly struct GroundProbeSettings
{
	public readonly Vector3 Offset;
	public readonly float Distance;
	public readonly float MinimumNormal;
	public readonly LayerMask StandableLayers;

	public GroundProbeSettings(Vector3 offset, float distance, float minimumNormal, LayerMask standableLayers)
	{
		Offset = offset;
		Distance = distance;
		MinimumNormal = minimumNormal;
		StandableLayers = standableLayers;
	}
}

/// <summary>낮은 턱 보정에 쓰는 설정 값.</summary>
public readonly struct StepCorrectionSettings
{
	public readonly bool Enabled;

	/// <summary>저절로 올라설 수 있는 가장 높은 턱(지금 발바닥 기준, 칸).</summary>
	public readonly float MaxHeight;

	/// <summary>올라설 수 있는 면(턱 윗면)의 레이어. 바닥 판정과 같은 값을 쓴다.</summary>
	public readonly LayerMask StandableLayers;

	public StepCorrectionSettings(bool enabled, float maxHeight, LayerMask standableLayers)
	{
		Enabled = enabled;
		MaxHeight = maxHeight;
		StandableLayers = standableLayers;
	}
}

/// <summary>
/// 플레이어의 "발밑" 감지: 바닥에 서 있는지 판정하고, 낮은 턱에 걸리면 턱 위로 들어 올려 준다.
/// 타일맵 지형과 따로 놓인 스프라이트 바닥(플랫폼, 균열 바닥, 상자 등)은 윗면 높이가 조금만 달라도 그 사이에 턱이 생겨
/// 각진 몸 콜라이더가 걸린다. TryStepUp이 그 턱을 재서 넘겨 준다(계산은 상자와 같이 쓰는 StepUpSolver).
/// 상태는 재사용 버퍼뿐이다. 중력 방향과 이동량은 PlayerLogic가 호출할 때 넘겨 준다.
/// </summary>
public sealed class PlayerGroundSensor
{
	private const int BufferSize = 32;

	private readonly Transform _transform;
	private readonly Collider2D _collider;
	private readonly Rigidbody2D _body;
	private readonly RaycastHit2D[] _castBuffer = new RaycastHit2D[BufferSize];

	public PlayerGroundSensor(Transform playerTransform, Collider2D playerCollider, Rigidbody2D playerBody)
	{
		_transform = playerTransform;
		_collider = playerCollider;
		_body = playerBody;
	}

	/// <summary>발밑에 중력 반대 방향을 향한 면(서 있을 수 있는 바닥)이 있는지.</summary>
	public bool IsGrounded(in GroundProbeSettings settings, float gravityDirection)
	{
		Vector2 rayStart = _transform.TransformPoint(settings.Offset);

		float boxWidth = _collider.bounds.size.x * 0.8f;
		Vector2 size = new Vector2(boxWidth, 0.1f);

		int hitCount = Physics2D.BoxCast(rayStart, size, 0f, Vector2.down * gravityDirection, PlayerPhysics.CreateFilter(settings.StandableLayers), _castBuffer, settings.Distance);
		Vector2 groundNormal = Vector2.up * gravityDirection;

		for (int i = 0; i < hitCount; i++)
		{
			RaycastHit2D hit = _castBuffer[i];
			if (hit.collider == null || hit.collider == _collider || hit.collider.isTrigger || hit.collider.transform.IsChildOf(_transform))
			{
				continue;
			}

			if (Vector2.Dot(hit.normal, groundNormal) >= settings.MinimumNormal)
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// 이번 물리 스텝에 가로로 travel(부호 있는 거리)만큼 움직일 때 앞에 낮은 턱이 있으면 몸을 턱 위로 들어 올린다. 들어 올렸으면 true.
	/// 호출하는 쪽(PlayerLogic)이 바닥에 서 있을 때만 부른다. 중력이 뒤집혀 있으면(gravityDirection -1) 천장 쪽이 "아래"다.
	/// 방법은 StepUpSolver에 있다. 예전 방식(발바닥 0.03 위에서 앞으로 레이를 쏘고 0.1씩 들어 올림)은 높이 0.015~0.045의 턱을
	/// 보지 못했고 0.25보다 높은 턱은 오르는 도중에 끊겼다(progress.md 3-38장).
	/// </summary>
	public bool TryStepUp(in StepCorrectionSettings settings, float travel, float gravityDirection)
	{
		if (!settings.Enabled || _collider == null || _body == null)
		{
			return false;
		}

		Vector2 up = new Vector2(0f, gravityDirection < 0f ? -1f : 1f);
		if (!StepUpSolver.TryFindLift(_collider, settings.MaxHeight, settings.StandableLayers, travel, up, null, out float lift))
		{
			return false;
		}

		StepUpSolver.Lift(_body, up, lift);
		return true;
	}
}
