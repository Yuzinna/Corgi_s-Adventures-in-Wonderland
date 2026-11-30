using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// 쿵쿵이. 중력 방향으로 detectRange 안에 코기가 보이면 내리찍고(단단한 것에 막힘) 천천히 제자리로 돌아간다.
/// 코기와 쿵쿵이 사이에 단단한 것(지형, 상자, 회색 벽, 색 발판 등)이 있으면 그 너머의 코기는 보지 않는다.
/// 찍을 때 상자가 코기보다 먼저 닿으면(상자가 더 높으면) 상자 위에서 멈추고 코기는 살아남는다.
/// 탐험형 방(RoomInfo 있음)에서는 requireBlocker(기본 켬)로 "상자 같은 걸림물 없이는 밑을 못 지나가는" 장애물이 된다:
/// 쿵쿵이 폭 전체로 감지하고, 높아도 maxReachTime 안에 닿도록 빨리 찍고(달려서 못 빠져나감), 빈 바닥을 찍고
/// 올라가는 중에도 다시 찍는다(꾀어서 지나가기 금지). 걸림물이 막아 코기가 살아남으면 코기가 밑을 벗어날 때까지 다시 찍지 않는다.
/// RoomInfo 없는 Last/ 맵은 예전처럼 가운데 줄로만 감지하고 돌아가는 동안은 찍지 않는다.
/// 전원을 받는 장치(IPowerable)라 레버나 발판 스위치(PressurePlate)로 끌 수 있다. 꺼지면 어두워지고 새로 찍지 않는다
/// (찍는 중이었으면 끝까지 찍고 돌아간다). 기본은 켜짐이라 연결하지 않은 쿵쿵이는 예전과 같다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class GravityCrusher : MonoBehaviour, IPowerable
{
	[Header("쿵쿵이 세팅")]
	public float smashSpeed = 20f;
	public float returnSpeed = 3f;
	public float detectRange = 6f;
	public LayerMask detectLayer;

	[Header("사운드 & 파티클")]
	public AudioClip smashSfx;
	public AudioClip killSfx;
	public ParticleSystem smashDustParticle;

	// 💡 [추가] 표정 이미지를 담을 변수
	[Header("표정 이미지")]
	public Sprite normalFace; // 대기 상태 (평소 얼굴)
	public Sprite angryFace;  // 낙하 및 복귀 상태 (화난 얼굴)

	// 💡 [추가] 이미지를 바꿔치기할 SpriteRenderer 컴포넌트
	private SpriteRenderer _spriteRenderer;

	private Rigidbody2D _rb;
	private BoxCollider2D _col;
	private Vector3 _startPos;
	private bool _isSmashing = false;
	private bool _isReturning = false;

	[Header("전원")]
	[Tooltip("시작할 때 켜져 있는지. 꺼져 있으면 코기가 밑에 와도 찍지 않는다. 레버나 발판 스위치가 연결돼 있으면 그쪽의 시작 신호가 덮어쓴다.")]
	[SerializeField] private bool startPowered = true;

	[Tooltip("전원이 꺼졌을 때 그림 색에 곱할 값.")]
	[SerializeField] private Color offTint = new Color(0.55f, 0.55f, 0.6f, 1f);

	private bool _powered = true;

	[Header("상자 필수 (탐험형 방)")]
	[Tooltip("켜면 탐험형 방(RoomInfo 있음)에서 상자 같은 걸림물 없이는 밑을 못 지나간다. 쿵쿵이 폭 전체로 감지하고, 높아도 Max Reach Time 안에 닿게 빨리 찍고, 빈 바닥을 찍고 올라가는 중에도 다시 찍는다. 걸림물이 막아 코기가 살아남으면 코기가 밑을 벗어날 때까지 다시 찍지 않는다. RoomInfo 없는 Last/ 맵에서는 이 값과 상관없이 예전 동작.")]
	[SerializeField] private bool requireBlocker = true;

	[Tooltip("상자 필수일 때, 코기를 감지한 뒤 코기에게 닿기까지 걸리는 최대 시간(초). 이보다 오래 걸릴 높이면 그만큼 빨리 찍는다. 코기가 쿵쿵이 밑을 달려서 빠져나가는 데 약 0.37초가 걸린다.")]
	[SerializeField, Min(0.05f)] private float maxReachTime = 0.2f;

	/// <summary>찍는 판정(BoxCast)의 폭 비율. 감지 폭도 이것과 같다.</summary>
	private const float CrushWidthRatio = 0.85f;

	/// <summary>상자 필수일 때 폭 전체를 훑는 감지 광선 수. 간격(약 0.38칸)이 코기 폭(약 0.42칸)보다 좁아야 틈으로 빠지지 않는다.</summary>
	private const int SightRayCount = 5;

	/// <summary>이번에 찍는 속도(초당 칸). 상자 필수일 때는 높이에 따라 smashSpeed보다 빠를 수 있다.</summary>
	private float _currentSmashSpeed;

	/// <summary>걸림물이 막아 코기가 살아남았다. 코기가 쿵쿵이 밑을 벗어날 때까지 다시 찍지 않는다.</summary>
	private bool _shieldedByBlocker;

	/// <summary>감지 광선의 시작점을 쿵쿵이 면에서 이만큼 띄운다(벽에 붙거나 묻혀 있어도 자기 자리의 타일에 막히지 않게).</summary>
	private const float SightStartOffset = 0.02f;

	/// <summary>찍을 때 코기가 막는 것(상자 등)과 이 거리 안에서 같이 닿으면 막는 것이 먼저 닿은 것으로 본다.</summary>
	private const float CrushTolerance = 0.01f;

	private readonly List<RaycastHit2D> _sightHits = new List<RaycastHit2D>();
	private ContactFilter2D _sightFilter;

	private CinemachineImpulseSource _impulseSource;

	/// <summary>전원이 켜져 있는지(꺼지면 새로 찍지 않는다).</summary>
	public bool IsPowered => _powered;

	public void SetPowered(bool powered)
	{
		_powered = powered;
		ApplyTint();
	}

	private void ApplyTint()
	{
		if (_spriteRenderer != null)
		{
			_spriteRenderer.color = _powered ? Color.white : offTint;
		}
	}

	private void Awake()
	{
		_rb = GetComponent<Rigidbody2D>();
		_col = GetComponent<BoxCollider2D>();
		_impulseSource = GetComponent<CinemachineImpulseSource>();

		// 💡 시작할 때 SpriteRenderer를 가져오고, 평소 얼굴로 세팅합니다.
		_spriteRenderer = GetComponent<SpriteRenderer>();
		if (_spriteRenderer != null && normalFace != null)
		{
			_spriteRenderer.sprite = normalFace;
		}

		_rb.bodyType = RigidbodyType2D.Kinematic;
		_startPos = transform.position;

		_powered = startPowered;
		ApplyTint();

		// 트리거(감지 영역, 덩굴 빔 등)는 시야를 막지 않는다. Ignore Raycast 레이어도 뺀다.
		_sightFilter = new ContactFilter2D();
		_sightFilter.useTriggers = false;
		_sightFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);
	}

	/// <summary>쿵쿵이 자신(자식 포함)의 충돌체인지.</summary>
	private bool IsOwnCollider(Collider2D col)
	{
		return col.attachedRigidbody == _rb || col.transform.IsChildOf(transform);
	}

	/// <summary>코기 몸에 붙은 다른 충돌체(어깨 위 슬라임 등). 시야와 찍기를 막지 않는다.</summary>
	private static bool IsPlayerPart(Collider2D col)
	{
		return col.attachedRigidbody != null && col.attachedRigidbody.CompareTag("Player");
	}

	/// <summary>이 방에서 상자 필수 규칙을 쓰는지(탐험형 방이고 requireBlocker가 켜짐).</summary>
	private bool UsesBlockerRule => requireBlocker && RoomInfo.Current != null;

	/// <summary>
	/// 코기가 보이는지와 그 거리. wholeWidth면 찍는 폭 전체(광선 여러 줄), 아니면 가운데 한 줄을 본다.
	/// requireSight가 켜져 있으면 광선마다 단단한 것보다 먼저 닿는 코기만 본다(벽 너머는 안 봄).
	/// </summary>
	private bool FindPlayer(Vector2 direction, bool wholeWidth, bool requireSight, out float distance)
	{
		distance = float.PositiveInfinity;
		Bounds bounds = _col.bounds;
		Vector2 origin = (Vector2)bounds.center + direction * (bounds.extents.y + SightStartOffset);

		if (!wholeWidth)
		{
			return PlayerOnRay(origin, direction, requireSight, ref distance);
		}

		float halfWidth = bounds.size.x * CrushWidthRatio * 0.5f;
		Vector2 side = new Vector2(-direction.y, direction.x);
		bool found = false;
		for (int i = 0; i < SightRayCount; i++)
		{
			float offset = Mathf.Lerp(-halfWidth, halfWidth, i / (float)(SightRayCount - 1));
			found |= PlayerOnRay(origin + side * offset, direction, requireSight, ref distance);
		}
		return found;
	}

	/// <summary>
	/// 광선 한 줄 위에서 코기가 보이는지. requireSight면 사이에 지형, 상자, 벽이 있을 때 보지 않는다
	/// (찍어도 그것에 막혀 코기에 닿지 않는다). 보이면 distance를 더 가까운 값으로 줄인다.
	/// </summary>
	private bool PlayerOnRay(Vector2 origin, Vector2 direction, bool requireSight, ref float distance)
	{
		Debug.DrawRay(origin, direction * detectRange, Color.red);

		int count = Physics2D.Raycast(origin, direction, _sightFilter, _sightHits, detectRange);
		float playerDistance = float.PositiveInfinity;
		float blockerDistance = float.PositiveInfinity;

		for (int i = 0; i < count; i++)
		{
			RaycastHit2D hit = _sightHits[i];
			Collider2D col = hit.collider;
			if (col == null || IsOwnCollider(col)) continue;

			if (col.CompareTag("Player"))
			{
				if ((detectLayer.value & (1 << col.gameObject.layer)) != 0)
				{
					playerDistance = Mathf.Min(playerDistance, hit.distance);
				}
				continue;
			}

			if (IsPlayerPart(col)) continue;

			blockerDistance = Mathf.Min(blockerDistance, hit.distance);
		}

		if (float.IsPositiveInfinity(playerDistance)) return false;
		if (requireSight && playerDistance >= blockerDistance) return false;

		distance = Mathf.Min(distance, playerDistance);
		return true;
	}

	/// <summary>찍기 시작(대기 중이거나, 상자 필수일 때는 올라가는 중에도 그 자리에서).</summary>
	private void StartSmash(float playerDistance, bool blockerRule)
	{
		_isSmashing = true;
		_isReturning = false;
		_currentSmashSpeed = blockerRule ? Mathf.Max(smashSpeed, playerDistance / maxReachTime) : smashSpeed;

		// 💡 [핵심] 플레이어를 감지하고 떨어지기 시작할 때 '화난 얼굴'로 변경!
		if (_spriteRenderer != null && angryFace != null)
		{
			_spriteRenderer.sprite = angryFace;
		}
	}

	/// <summary>내리찍는 방향. 중력이 정상이면 아래, 반전이면 위. GravityManager가 없는 씬에서는 정상 중력으로 본다.</summary>
	private static Vector2 SmashDirection
	{
		get
		{
			bool inverse = GravityManager.Instance != null && GravityManager.Instance.CurrentDirection == eGravityDirection.Inverse;
			return inverse ? Vector2.up : Vector2.down;
		}
	}

	private void Update()
	{
		if (_isSmashing)
		{
			return;
		}

		Vector2 smashDirection = SmashDirection;
		bool blockerRule = UsesBlockerRule;
		float playerDistance;

		// 걸림물 덕에 살아남은 코기가 쿵쿵이 밑을 벗어나면 다시 찍을 수 있다.
		if (_shieldedByBlocker && (!blockerRule || !FindPlayer(smashDirection, true, false, out playerDistance)))
		{
			_shieldedByBlocker = false;
		}

		// 대기 중에는 언제나, 상자 필수일 때는 올라가는 중에도 감지한다(빈 바닥을 찍게 꾀어 놓고 지나가지 못하게).
		bool canDetect = _powered && !_shieldedByBlocker && (!_isReturning || blockerRule);
		if (canDetect && FindPlayer(smashDirection, blockerRule, true, out playerDistance))
		{
			StartSmash(playerDistance, blockerRule);
			return;
		}

		if (_isReturning)
		{
			transform.position = Vector3.MoveTowards(transform.position, _startPos, returnSpeed * Time.deltaTime);

			if (Vector3.Distance(transform.position, _startPos) < 0.01f)
			{
				transform.position = _startPos;
				_isReturning = false;

				// 💡 [핵심] 제자리로 복귀를 완전히 마쳤을 때 다시 '평소 얼굴'로 변경!
				if (_spriteRenderer != null && normalFace != null)
				{
					_spriteRenderer.sprite = normalFace;
				}
			}
		}
	}

	private void FixedUpdate()
	{
		if (_isSmashing)
		{
			Vector2 smashDirection = SmashDirection;
			float moveDistance = Mathf.Max(smashSpeed, _currentSmashSpeed) * Time.fixedDeltaTime;

			Vector2 boxSize = new Vector2(_col.bounds.size.x * CrushWidthRatio, 0.05f);
			Vector2 origin = (Vector2)_col.bounds.center + (smashDirection * (_col.bounds.size.y * 0.5f));

			RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, boxSize, 0f, smashDirection, moveDistance);

			bool hitWall = false;
			float allowedDistance = moveDistance;

			// 먼저 이번 걸음에 막히는 거리(지형, 상자 등 단단한 것 중 가장 가까운 것)를 구한다.
			foreach (RaycastHit2D hit in hits)
			{
				Collider2D col = hit.collider;
				if (IsOwnCollider(col)) continue;
				if (col.CompareTag("Player") || IsPlayerPart(col) || col.isTrigger) continue;

				hitWall = true;
				if (hit.distance < allowedDistance) allowedDistance = hit.distance;
			}

			// 막는 것보다 먼저 닿는 코기만 찍힌다. 같은 걸음에 상자와 코기가 함께 걸려도
			// 상자가 더 높으면(먼저 닿으면) 상자 위에서 멈추고 코기는 산다.
			bool killed = false;
			foreach (RaycastHit2D hit in hits)
			{
				if (!hit.collider.CompareTag("Player")) continue;
				if (hitWall && hit.distance >= allowedDistance - CrushTolerance) continue;

				KillPlayer(hit.collider.gameObject);
				killed = true;
			}

			_rb.position = _rb.position + (smashDirection * allowedDistance);

			if (hitWall)
			{
				_isSmashing = false;
				_isReturning = true;

				// 코기가 밑에 있는데 걸림물(상자 등)이 막아 살아남았으면, 코기가 벗어날 때까지 다시 찍지 않는다.
				// 빈 바닥을 찍었으면(코기가 밑에 없음) 올라가는 중에도 다시 찍는다.
				float ignored;
				_shieldedByBlocker = UsesBlockerRule && !killed && FindPlayer(smashDirection, true, false, out ignored);

				if (smashSfx != null && SfxManager.Instance != null) SfxManager.Instance.PlaySfx(smashSfx, 1f);

				if (smashDustParticle != null)
				{
					float rotZ = SmashDirection == Vector2.up ? 180f : 0f;
					smashDustParticle.transform.rotation = Quaternion.Euler(0, 0, rotZ);
					smashDustParticle.Play();
				}

				if (_impulseSource != null)
				{
					_impulseSource.GenerateImpulse();
				}
			}
		}
	}

	private void KillPlayer(GameObject playerObj)
	{
		PlayerKill.TryKill(playerObj, killSfx);
	}
}