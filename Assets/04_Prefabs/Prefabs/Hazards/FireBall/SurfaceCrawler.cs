using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 불꽃. 지형(Ground)과 상자(Pushable)의 겉면을 한 방향으로 따라 돈다. 코기에 닿으면 죽이고,
/// 불로 누를 수 있는 것(<see cref="IFireActivatable"/>: 레버 PowerSwitch, 옛 반중력 스위치, 봉화 Beacon)에 닿을 때마다 한 번씩 누른다(레버는 켜고 끄기를 번갈아).
/// 떠 있는 바위처럼 닫힌 겉면을 돌게 놓는다(바닥에 붙은 겉면은 방 전체를 돈다).
/// 탐험형 방(RoomInfo가 있는 방)에서는(progress.md 3-82장)
/// - 모서리를 부드럽게 돈다: 바깥 모서리는 모서리 꼭짓점을 중심으로 표면 거리만큼의 원호, 안쪽 모서리(벽에 닿는 곳)는 <see cref="innerCornerRadius"/>의 원호.
/// - 움직이는 면(이동 발판, 밀리는 상자)을 타면 그 면과 함께 움직인다(면에 대해 같은 속도로 돈다).
/// - 타던 면이 사라져(상자가 밀려나거나 회색 벽이 사라져) <see cref="lostRespawnSeconds"/> 동안 아무 면도 못 찾거나
///   떨어진 상자에 덮여 단단한 것 속에 묻히면 처음 자리에서 다시 시작한다(허공으로 날아가 방을 떠돌지 않게).
/// RoomInfo가 없는 기존 맵(Last/)은 예전 그대로다(모서리에서 바로 꺾고, 면이 움직여도 따라가지 않는다).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SurfaceCrawler : MonoBehaviour
{
	[Header("이동 설정")]
	[Tooltip("불꽃이 이동할 속도")]
	public float speed = 5f;
	[Tooltip("시계 방향(True) 또는 반시계 방향(False)")]
	public bool moveClockwise = true;

	[Header("레이캐스트 (더듬이) 설정")]
	[Tooltip("바닥/벽/큐브로 인식할 레이어 (Ground, Pushable 등 체크)")]
	public LayerMask surfaceLayer;
	[Tooltip("앞쪽 벽을 감지하는 더듬이 길이")]
	public float forwardRayLength = 0.5f;
	[Tooltip("아래쪽 바닥을 감지하는 더듬이 길이")]
	public float downwardRayLength = 1.0f;
	[Tooltip("표면에서 얼마나 떨어져서 이동할지 (불꽃 크기에 맞춰 조절)")]
	public float distanceToSurface = 0.5f;

	[Header("모서리 (탐험형 방)")]
	[Tooltip("안쪽 모서리(가던 길 앞에 벽이 있는 곳)를 도는 원호의 반경. 0이면 예전처럼 벽에서 바로 꺾는다. 바깥 모서리는 언제나 표면 거리만큼의 원호다.")]
	[Min(0f)] public float innerCornerRadius = 0.5f;

	[Header("시각 연출")]
	[Tooltip("회전시킬 실제 그래픽 오브젝트 (자식 오브젝트여야 함)")]
	public Transform modelTransform;
	public float rotationSpeed = 15f;

	// --- 내부 계산용 변수 ---
	private Transform _rotationRef; // 보이지 않는 영혼(실제 물리적 회전 기준점)
	private Vector2 _moveDirection; // 현재 나아갈 방향
	private Vector2 _rayOrigin;
	private Quaternion _targetRotation;

	// 💡 쿨다운 대신 "현재 불꽃이 밟고 있는 스위치들"을 기억하는 플래그 리스트!
	private List<IFireActivatable> _activeSwitches = new List<IFireActivatable>();

	public AudioClip killSfx;

	[Header("길을 잃었을 때 (탐험형 방)")]
	[Tooltip("탐험형 방에서 이 시간(초) 동안 따라갈 면을 못 찾으면 처음 자리에서 다시 시작한다.")]
	public float lostRespawnSeconds = 0.4f;

	private Vector3 _homePosition;
	private Quaternion _homeRotation;
	private float _lostTime;
	private UnityEngine.Tilemaps.Tilemap[] _surfaceTilemaps;
	private static readonly List<Collider2D> s_pointHits = new List<Collider2D>(4);

	// --- 탐험형 방의 부드러운 이동 (progress.md 3-82장) ---
	private enum CrawlMode
	{
		Searching, // 따라갈 면을 찾는 중(처음, 길을 잃었을 때)
		Surface,   // 면을 따라 곧게
		OuterArc,  // 바깥 모서리: 꼭짓점을 중심으로 표면 거리만큼의 원호
		InnerArc,  // 안쪽 모서리: 바닥과 벽 사이를 깎는 원호
	}

	// 회전이 경로의 접선(초당 약 570도)은 그대로 따라가고, 길을 다시 찾을 때 같은 끊김만 잠깐 부드럽게 한다.
	private const float ModelTurnDegreesPerSecond = 1080f;
	private const float CornerProbeDepth = 0.05f;
	// 모서리를 막 돈 자리는 꼭짓점과 같은 높이라 더듬이가 꼭짓점을 스쳐 빗나갈 수 있다. 이보다 짧게 갈 때는 아는 면 그대로 간다.
	private const float MinProbeTravel = 0.02f;
	private const float MaxCarrierStep = 1f;

	private CrawlMode _mode = CrawlMode.Searching;
	private Vector2 _normal = Vector2.up;  // 따라가는 면의 바깥쪽(Surface)
	private Vector2 _arcCenter;
	private Vector2 _arcRadial;            // 원의 중심에서 불꽃 쪽 단위 벡터
	private Vector2 _arcEndRadial;
	private Vector2 _arcEndNormal;
	private float _arcRadius;
	private float _arcRemaining;           // 남은 각(라디안)
	private float _arcSign;                // +1 반시계, -1 시계
	private Collider2D _carrier;           // 지금 타고 있는 면(움직이면 함께 옮긴다)
	private Vector2 _carrierLastPosition;
	private static readonly RaycastHit2D[] s_rayHits = new RaycastHit2D[8];

	private void Awake()
	{
		//Collider는 트리거로 작동해야 플레이어와 겹쳤을 때 죽일 수 있음
		GetComponent<Collider2D>().isTrigger = true;

		// 회전 기준점(영혼)을 투명하게 만듭니다.
		_rotationRef = new GameObject("CrawlerRotationRef").transform;
		_rotationRef.SetParent(this.transform);
		_rotationRef.localPosition = Vector3.zero;
		_rotationRef.rotation = transform.rotation;

		_targetRotation = _rotationRef.rotation;
		_homePosition = transform.position;
		_homeRotation = _rotationRef.rotation;
	}

	private void FixedUpdate()
	{
		if (RoomInfo.Current != null)
		{
			HandleSmoothCrawl();
			return;
		}

		HandleCrawlPhysics();
		HandleModelRotation();
	}

	/// <summary>
	    /// 더듬이로 벽과 바닥을 감지하고 이동하는 핵심 로직
	    /// </summary>
	private void HandleCrawlPhysics()
	{
		_rayOrigin = transform.position;
		Vector2 forwardDir = moveClockwise ? _rotationRef.right : -_rotationRef.right;
		bool foundSurface = true;

		RaycastHit2D forwardHit = Physics2D.Raycast(_rayOrigin, forwardDir, forwardRayLength, surfaceLayer);
		Debug.DrawRay(_rayOrigin, forwardDir * forwardRayLength, Color.red);

		if (forwardHit)
		{
			// 🚨 수정됨: forwardHit.point (부딪힌 정확한 좌표)를 넘겨줍니다.
			AlignToSurface(forwardHit.normal, forwardHit.point);
		}
		else
		{
			Vector2 downwardDir = -_rotationRef.up;
			RaycastHit2D downwardHit = Physics2D.Raycast(_rayOrigin, downwardDir, downwardRayLength, surfaceLayer);
			Debug.DrawRay(_rayOrigin, downwardDir * downwardRayLength, Color.blue);

			if (downwardHit)
			{
				// 🚨 수정됨: downwardHit.point를 넘겨줍니다.
				AlignToSurface(downwardHit.normal, downwardHit.point);
			}
			else
			{
				bool foundNewGround = false;
				Quaternion originalRot = _rotationRef.rotation;

				for (int i = 0; i < 9; i++)
				{
					float angle = moveClockwise ? -10f : 10f;
					_rotationRef.Rotate(0, 0, angle);

					downwardHit = Physics2D.Raycast(_rayOrigin, -_rotationRef.up, downwardRayLength, surfaceLayer);

					if (downwardHit)
					{
						// 🚨 수정됨: downwardHit.point를 넘겨줍니다.
						AlignToSurface(downwardHit.normal, downwardHit.point);
						foundNewGround = true;
						break;
					}
				}

				if (!foundNewGround)
				{
					_rotationRef.rotation = originalRot;
					foundSurface = false;
				}
			}
		}

		// 탐험형 방: 떨어진 상자가 불꽃을 덮는 식으로 불꽃이 단단한 것 속에 묻히면 길을 잃은 것으로 본다(처음 자리에서 다시 돈다).
		if (foundSurface && RoomInfo.Current != null && IsEmbedded())
		{
			foundSurface = false;
		}

		if (foundSurface)
		{
			_lostTime = 0f;
		}
		else if (RoomInfo.Current != null && _moveDirection != Vector2.zero)
		{
			_lostTime += Time.fixedDeltaTime;
			if (_lostTime >= lostRespawnSeconds)
			{
				RespawnAtHome();
				return;
			}
		}

		transform.Translate(_moveDirection * speed * Time.fixedDeltaTime, Space.World);
	}

	/// <summary>
	    /// 닿은 벽의 각도에 맞춰서 몸을 꺾고 밀착시키는 함수
	    /// </summary>
	// 🚨 수정됨: Vector2 hitPoint 매개변수가 추가되었습니다!
	private void AlignToSurface(Vector2 surfaceNormal, Vector2 hitPoint)
	{
		_moveDirection = moveClockwise ? new Vector2(surfaceNormal.y, -surfaceNormal.x) : new Vector2(-surfaceNormal.y, surfaceNormal.x);

		float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg;
		_targetRotation = Quaternion.Euler(0, 0, angle);
		_rotationRef.rotation = _targetRotation;

		// 🚨 핵심 해결책: 현재 위치가 아니라 '실제로 닿은 표면(hitPoint)'을 기준으로 거리를 띄웁니다!
		transform.position = hitPoint + (surfaceNormal * distanceToSurface);
	}
	/// <summary>
	    /// 닿은 벽의 각도에 맞춰서 몸을 꺾고 밀착시키는 함수
	    /// </summary>
	private void AlignToSurface(Vector2 surfaceNormal)
	{
		// 벽의 수직 방향(Normal)을 기준으로 시계/반시계로 90도 꺾어서 나아갈 방향 설정
		_moveDirection = moveClockwise ? new Vector2(surfaceNormal.y, -surfaceNormal.x) : new Vector2(-surfaceNormal.y, surfaceNormal.x);

		// 회전 기준점 각도 갱신
		float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg;
		_targetRotation = Quaternion.Euler(0, 0, angle);
		_rotationRef.rotation = _targetRotation;

		// 벽 표면에 딱 붙게 위치 보정 (안으로 파고드는 버그 방지)
		transform.position = (Vector2)transform.position + (surfaceNormal * distanceToSurface);
	}

	/// <summary>
	    /// 눈에 보이는 그래픽 모델을 스무스하게 회전시킵니다.
	    /// </summary>
	private void HandleModelRotation()
	{
		if (modelTransform == null) return;
		// 1프레임만에 홱! 꺾이지 않고 부드럽게 돌아가도록 Slerp 사용
		modelTransform.rotation = Quaternion.Slerp(modelTransform.rotation, _targetRotation, Time.fixedDeltaTime * rotationSpeed);
	}

	// ========================================================
	// 탐험형 방: 모서리를 원호로 돌고, 움직이는 면을 함께 탄다 (progress.md 3-82장)
	// ========================================================

	/// <summary>
	/// 한 물리 프레임의 이동. 먼저 타고 있는 면이 움직인 만큼 함께 옮기고(이동 발판에서 모서리를 놓치지 않게),
	/// 그다음 속도 × 시간만큼의 길이를 면 → 모서리 원호 → 다음 면 순서로 나눠 쓴다(한 프레임에 모서리를 지나도 길이가 맞는다).
	/// </summary>
	private void HandleSmoothCrawl()
	{
		float dt = Time.fixedDeltaTime;
		Vector2 position = transform.position;
		position += TakeCarrierStep();

		float remaining = speed * dt;
		bool found = true;
		for (int guard = 0; guard < 8 && remaining > 0.0001f; guard++)
		{
			switch (_mode)
			{
				case CrawlMode.Surface:
					remaining = StepAlongSurface(ref position, remaining);
					break;
				case CrawlMode.OuterArc:
				case CrawlMode.InnerArc:
					remaining = StepAlongArc(ref position, remaining);
					break;
				default:
					if (!TryAcquireSurface(ref position))
					{
						position += _moveDirection * remaining;
						remaining = 0f;
						found = false;
					}

					break;
			}
		}

		if (_mode == CrawlMode.Searching)
		{
			found = false;
		}

		transform.position = position;

		// 떨어진 상자가 불꽃을 덮는 식으로 불꽃이 단단한 것 속에 묻히면 길을 잃은 것으로 본다(처음 자리에서 다시 돈다).
		if (found && IsEmbedded())
		{
			found = false;
		}

		if (found)
		{
			_lostTime = 0f;
		}
		else if (_moveDirection != Vector2.zero)
		{
			_lostTime += dt;
			if (_lostTime >= lostRespawnSeconds)
			{
				RespawnAtHome();
				return;
			}
		}

		Vector2 tangent = CurrentTangent();
		if (tangent != Vector2.zero)
		{
			_moveDirection = tangent;
			_targetRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
			_rotationRef.rotation = _targetRotation;
		}

		if (modelTransform != null)
		{
			modelTransform.rotation = Quaternion.RotateTowards(modelTransform.rotation, _targetRotation, ModelTurnDegreesPerSecond * dt);
		}
	}

	/// <summary>면을 따라 곧게 간다. 앞의 벽(안쪽 모서리)이나 면의 끝(바깥 모서리)에 닿으면 그 원호를 시작하고 남은 길이를 돌려준다.</summary>
	private float StepAlongSurface(ref Vector2 position, float remaining)
	{
		float r = distanceToSurface;
		Vector2 n = _normal;
		Vector2 dir = Tangent(n);

		// 1) 앞의 벽: 바닥이 벽까지 이어져 있으면 벽에서 r + 반경 앞에서부터 원호로 돈다.
		float travel = remaining;
		bool startInner = false;
		bool sharpTurn = false;
		float filletRadius = 0f;
		Vector2 wallNormal = Vector2.zero;
		Collider2D wallCollider = null;
		RaycastHit2D wall;
		if (CastSurface(position, dir, r + innerCornerRadius + remaining + 0.05f, out wall) && Vector2.Dot(wall.normal, dir) < -0.7f)
		{
			float toWall = wall.distance - r; // 벽에서 r 떨어진 곳(안쪽 모서리)까지
			bool perpendicular = Mathf.Abs(Vector2.Dot(wall.normal, n)) < 0.2f;
			RaycastHit2D floorAtCorner;
			bool floorContinues = CastSurface(position + dir * Mathf.Max(0f, toWall - CornerProbeDepth), -n, r + 0.2f, out floorAtCorner)
				&& Vector2.Dot(floorAtCorner.normal, n) > 0.9f;

			if (floorContinues && perpendicular)
			{
				filletRadius = ClearFilletRadius(position + dir * Mathf.Max(0f, toWall), dir, n, wall.normal.normalized,
					Mathf.Clamp(toWall, 0f, innerCornerRadius));
				float toArc = Mathf.Max(0f, toWall - filletRadius);
				if (toArc <= remaining)
				{
					travel = toArc;
					startInner = filletRadius > 0.02f;
					sharpTurn = !startInner;
					wallNormal = wall.normal.normalized;
					wallCollider = wall.collider;
				}
			}
			else if (toWall <= remaining)
			{
				// 비스듬한 벽이거나 바닥이 끊겨 있으면 원호 없이 벽에서 꺾는다(바닥이 먼저 끝나면 아래의 바깥 모서리가 먼저다).
				travel = Mathf.Max(0f, toWall);
				sharpTurn = true;
				wallNormal = wall.normal.normalized;
				wallCollider = wall.collider;
			}
		}

		// 2) 갈 곳 아래에 면이 있는지. 없으면 그 사이에서 면이 끝난 것(바깥 모서리).
		Vector2 destination = position + dir * travel;
		if (travel < MinProbeTravel)
		{
			// 모서리 원호가 끝난 바로 그 자리(꼭짓점 높이)에서 다음 원호가 시작되는 경우(1칸 계단): 아는 면 그대로 이어 간다.
			position = destination;
			remaining -= travel;
			if (startInner)
			{
				BeginInnerArc(position, _normal, wallNormal, filletRadius, wallCollider);
			}
			else if (sharpTurn)
			{
				_normal = wallNormal;
				SetCarrier(wallCollider);
			}

			return remaining;
		}

		RaycastHit2D support;
		if (CastSurface(destination, -n, Mathf.Max(downwardRayLength, r + 0.05f), out support) && Vector2.Dot(support.normal, n) > 0.5f)
		{
			_normal = support.normal.normalized;
			position = support.point + _normal * r;
			SetCarrier(support.collider);
			remaining -= travel;

			if (startInner)
			{
				BeginInnerArc(position, _normal, wallNormal, filletRadius, wallCollider);
			}
			else if (sharpTurn)
			{
				_normal = wallNormal;
				SetCarrier(wallCollider);
			}

			return remaining;
		}

		Vector2 corner;
		Vector2 sideNormal;
		Collider2D sideCollider;
		if (TryFindOuterCorner(position, destination, n, dir, travel, out corner, out sideNormal, out sideCollider))
		{
			float toArc = Mathf.Clamp(Vector2.Dot(corner + n * r - position, dir), 0f, travel);
			position = corner + n * r;
			remaining -= toArc;
			BeginOuterArc(corner, n, sideNormal, sideCollider);
			return remaining;
		}

		// 면도 모서리도 없다: 곧게 가며 다시 찾는다(못 찾으면 lostRespawnSeconds 뒤 처음 자리로).
		position = destination;
		_mode = CrawlMode.Searching;
		_moveDirection = dir;
		_carrier = null;
		return 0f;
	}

	/// <summary>원호를 따라간다. 끝나면 다음 면을 따라가도록 바꾸고 남은 길이를 돌려준다.</summary>
	private float StepAlongArc(ref Vector2 position, float remaining)
	{
		float angle = Mathf.Min(remaining / Mathf.Max(_arcRadius, 0.0001f), _arcRemaining);
		_arcRadial = Rotate(_arcRadial, _arcSign * angle);
		_arcRemaining -= angle;
		remaining -= angle * _arcRadius;

		if (_arcRemaining <= 0.0001f)
		{
			_arcRadial = _arcEndRadial;
			_normal = _arcEndNormal;
			_mode = CrawlMode.Surface;
		}

		position = _arcCenter + _arcRadial * _arcRadius;
		return remaining;
	}

	private void BeginOuterArc(Vector2 corner, Vector2 surfaceNormal, Vector2 sideNormal, Collider2D sideCollider)
	{
		float angle = Vector2.SignedAngle(surfaceNormal, sideNormal) * Mathf.Deg2Rad;
		_mode = CrawlMode.OuterArc;
		_arcCenter = corner;
		_arcRadius = distanceToSurface;
		_arcRadial = surfaceNormal;
		_arcEndRadial = sideNormal;
		_arcEndNormal = sideNormal;
		_arcSign = Mathf.Sign(angle);
		_arcRemaining = Mathf.Abs(angle);
		SetCarrier(sideCollider);
	}

	private void BeginInnerArc(Vector2 start, Vector2 floorNormal, Vector2 wallNormal, float radius, Collider2D wallCollider)
	{
		float angle = Vector2.SignedAngle(-floorNormal, -wallNormal) * Mathf.Deg2Rad;
		_mode = CrawlMode.InnerArc;
		_arcCenter = start + floorNormal * radius;
		_arcRadius = radius;
		_arcRadial = -floorNormal;
		_arcEndRadial = -wallNormal;
		_arcEndNormal = wallNormal;
		_arcSign = Mathf.Sign(angle);
		_arcRemaining = Mathf.Abs(angle);
		SetCarrier(wallCollider);
	}

	/// <summary>
	/// 갈 곳(destination) 아래에 면이 없을 때 지나온 면이 끝난 꼭짓점을 찾는다: 면보다 조금 아래에서 뒤로 쏘아 모서리의 옆면을 맞히고,
	/// 그 옆면과 지나온 면의 선이 만나는 점을 꼭짓점으로 한다.
	/// </summary>
	private bool TryFindOuterCorner(Vector2 position, Vector2 destination, Vector2 n, Vector2 dir, float travel,
		out Vector2 corner, out Vector2 sideNormal, out Collider2D sideCollider)
	{
		float r = distanceToSurface;
		corner = Vector2.zero;
		sideNormal = Vector2.zero;
		sideCollider = null;

		Vector2 origin = destination - n * (r + CornerProbeDepth);
		RaycastHit2D side;
		// 지형은 속 빈 외곽선이라 단단한 것 속에서 쏘면 안쪽에서 면을 맞힌다(불꽃이 바위 속으로 감겨 들어간다). 그런 자리면 모서리로 보지 않는다.
		if (IsSolidAt(origin))
		{
			return false;
		}

		if (!CastSurface(origin, -dir, travel + r + 0.1f, out side) || Vector2.Dot(side.normal, dir) < 0.3f)
		{
			return false;
		}

		sideNormal = side.normal.normalized;
		sideCollider = side.collider;
		Vector2 surfacePoint = position - n * r;
		Vector2 sideAlong = new Vector2(-sideNormal.y, sideNormal.x);
		float denominator = Cross(dir, sideAlong);
		if (Mathf.Abs(denominator) < 0.001f)
		{
			corner = side.point + n * CornerProbeDepth;
		}
		else
		{
			corner = surfacePoint + dir * (Cross(side.point - surfacePoint, sideAlong) / denominator);
		}

		return true;
	}

	/// <summary>
	/// 안쪽 모서리 원호가 다른 지형(낮은 천장 등)에 걸리면 반경을 줄인다(0이면 벽에서 바로 꺾는다).
	/// offsetCorner는 바닥과 벽에서 모두 r 떨어진 점(원호 없이 꺾을 때의 꼭짓점)이다.
	/// </summary>
	private float ClearFilletRadius(Vector2 offsetCorner, Vector2 dir, Vector2 floorNormal, Vector2 wallNormal, float radius)
	{
		for (int attempt = 0; attempt < 3 && radius > 0.02f; attempt++)
		{
			Vector2 center = offsetCorner - dir * radius + floorNormal * radius;
			Vector2 middle = center + (-floorNormal - wallNormal).normalized * radius;
			Vector2 end = center - wallNormal * radius;
			float probe = distanceToSurface * 0.8f;
			if (!OverlapsSurface(middle, probe) && !OverlapsSurface(end, probe))
			{
				return radius;
			}

			radius *= 0.5f;
		}

		return 0f;
	}

	/// <summary>처음이나 길을 잃었을 때: 예전과 같은 더듬이(앞, 아래, 아래를 돌려 가며)로 면을 찾아 붙는다.</summary>
	private bool TryAcquireSurface(ref Vector2 position)
	{
		Vector2 forward = moveClockwise ? (Vector2)_rotationRef.right : -(Vector2)_rotationRef.right;
		RaycastHit2D hit;
		bool found = CastSurface(position, forward, forwardRayLength, out hit)
			|| CastSurface(position, -(Vector2)_rotationRef.up, downwardRayLength, out hit);

		if (!found)
		{
			Vector2 down = -(Vector2)_rotationRef.up;
			float step = (moveClockwise ? -10f : 10f) * Mathf.Deg2Rad;
			for (int i = 0; i < 9 && !found; i++)
			{
				down = Rotate(down, step);
				found = CastSurface(position, down, downwardRayLength, out hit);
			}
		}

		if (!found)
		{
			return false;
		}

		_normal = hit.normal.normalized;
		position = hit.point + _normal * distanceToSurface;
		_mode = CrawlMode.Surface;
		SetCarrier(hit.collider);
		return true;
	}

	/// <summary>지금 가는 방향(원호에서는 원의 접선).</summary>
	private Vector2 CurrentTangent()
	{
		switch (_mode)
		{
			case CrawlMode.Surface:
				return Tangent(_normal);
			case CrawlMode.OuterArc:
				return Tangent(_arcRadial);
			case CrawlMode.InnerArc:
				return Tangent(-_arcRadial);
			default:
				return Vector2.zero;
		}
	}

	private Vector2 Tangent(Vector2 normal)
	{
		return moveClockwise ? new Vector2(normal.y, -normal.x) : new Vector2(-normal.y, normal.x);
	}

	/// <summary>타고 있는 면이 지난 프레임부터 움직인 만큼(원호 중심도 함께). 순간이동처럼 크게 움직였으면 따라가지 않는다.</summary>
	private Vector2 TakeCarrierStep()
	{
		if (_carrier == null || !_carrier.enabled || !_carrier.gameObject.activeInHierarchy)
		{
			_carrier = null;
			return Vector2.zero;
		}

		Vector2 now = CarrierPosition(_carrier);
		Vector2 delta = now - _carrierLastPosition;
		_carrierLastPosition = now;
		if (delta.sqrMagnitude > MaxCarrierStep * MaxCarrierStep)
		{
			return Vector2.zero;
		}

		_arcCenter += delta;
		return delta;
	}

	private void SetCarrier(Collider2D carrier)
	{
		if (carrier == _carrier)
		{
			return;
		}

		_carrier = carrier;
		if (carrier != null)
		{
			_carrierLastPosition = CarrierPosition(carrier);
		}
	}

	// 레이캐스트가 보는 물리 위치와 같게 리지드바디 위치를 쓴다(보간하는 이동 발판은 transform이 물리 위치와 다르다).
	private static Vector2 CarrierPosition(Collider2D carrier)
	{
		Rigidbody2D body = carrier.attachedRigidbody;
		return body != null ? body.position : (Vector2)carrier.transform.position;
	}

	/// <summary>탈 수 있는 면(트리거 제외)에 쏜 가장 가까운 맞음.</summary>
	private bool CastSurface(Vector2 origin, Vector2 direction, float length, out RaycastHit2D closest)
	{
		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(surfaceLayer);
		filter.useTriggers = false;
		int count = Physics2D.Raycast(origin, direction, filter, s_rayHits, length);
		closest = default(RaycastHit2D);
		float best = float.MaxValue;
		for (int i = 0; i < count; i++)
		{
			if (s_rayHits[i].collider != null && s_rayHits[i].distance < best)
			{
				best = s_rayHits[i].distance;
				closest = s_rayHits[i];
			}
		}

		return best < float.MaxValue;
	}

	private bool OverlapsSurface(Vector2 point, float radius)
	{
		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(surfaceLayer);
		filter.useTriggers = false;
		s_pointHits.Clear();
		return Physics2D.OverlapCircle(point, radius, filter, s_pointHits) > 0;
	}

	private static Vector2 Rotate(Vector2 v, float radians)
	{
		float cos = Mathf.Cos(radians);
		float sin = Mathf.Sin(radians);
		return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
	}

	private static float Cross(Vector2 a, Vector2 b)
	{
		return a.x * b.y - a.y * b.x;
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		// 1. 코기(플레이어)에 닿으면 즉사
		if (collision.CompareTag("Player"))
		{
			Debug.Log("🔥 불꽃에 닿아서 코기가 죽었습니다!");
			KillAndRespawnPlayer(collision.gameObject);
			return;
		}

		// 2. 불꽃으로 누를 수 있는 장치(SwitchLogic, PowerSwitch 등)에 처음 진입(Enter)했을 때!
		IFireActivatable activatable = collision.GetComponent<IFireActivatable>();
		if (activatable != null && activatable.CanBeActivatedByFire)
		{
			// 플래그 확인: 아직 밟고 있는 리스트에 없는 스위치라면?
			if (!_activeSwitches.Contains(activatable))
			{
				_activeSwitches.Add(activatable); // 플래그 ON (리스트에 추가)

				DeviceFocus.NoteFireActivation(); // 바로 뒤의 받이, 발판 변화는 불꽃이 한 일이라 카메라로 보여 주지 않는다(progress.md 3-94장).
				activatable.ActivateByFire(); // 스위치 작동!
				Debug.Log($"🔥 불꽃이 스위치({collision.name})를 작동시켰습니다!");
			}
		}
	}

	// ========================================================
	// 🔥 스위치 영역 벗어남 (Exit)
	// ========================================================
	private void OnTriggerExit2D(Collider2D collision)
	{
		// 불꽃이 스위치에서 완전히 빠져나갔을 때!
		IFireActivatable activatable = collision.GetComponent<IFireActivatable>();
		if (activatable != null)
		{
			// 플래그 확인: 밟고 있던 스위치였다면?
			if (_activeSwitches.Contains(activatable))
			{
				_activeSwitches.Remove(activatable); // 플래그 OFF (리스트에서 제거)

				// (참고: 불꽃이 지나가면서 "눌렀다가 떼는(압력 발판)" 방식이 아니라
				// 기획자님의 Interact처럼 "토글(스위치형)" 방식이므로 여기서 Interact를 다시 부르지는 않습니다!)
			}
		}
	}
	/// <summary>따라가던 면을 잃었다. 처음 자리와 방향으로 돌아가 다시 면을 찾는다(탐험형 방만).</summary>
	private void RespawnAtHome()
	{
		_lostTime = 0f;
		_moveDirection = Vector2.zero;
		transform.position = _homePosition;
		_rotationRef.rotation = _homeRotation;
		_targetRotation = _homeRotation;
		if (modelTransform != null)
		{
			modelTransform.rotation = _homeRotation;
		}

		_mode = CrawlMode.Searching;
		_carrier = null;
		_activeSwitches.Clear();
	}

	/// <summary>
	/// 불꽃 가운데가 탈 수 있는 면 속에 있는지. 지형은 합친 충돌이 속이 빈 외곽선이라 점 검사가 안 걸려서 그 칸의 타일로 보고,
	/// 상자와 블록(단단한 콜라이더)은 점 검사로 본다.
	/// </summary>
	private bool IsEmbedded()
	{
		return IsSolidAt(transform.position);
	}

	/// <summary>그 점이 탈 수 있는 면 속(지형 칸, 단단한 콜라이더)인지.</summary>
	private bool IsSolidAt(Vector2 point)
	{
		Vector3 p = point;
		if (_surfaceTilemaps == null)
		{
			List<UnityEngine.Tilemaps.Tilemap> found = new List<UnityEngine.Tilemaps.Tilemap>();
			foreach (UnityEngine.Tilemaps.TilemapCollider2D tc in FindObjectsByType<UnityEngine.Tilemaps.TilemapCollider2D>(FindObjectsSortMode.None))
			{
				UnityEngine.Tilemaps.Tilemap tilemap = tc.GetComponent<UnityEngine.Tilemaps.Tilemap>();
				if (tilemap != null && ((1 << tc.gameObject.layer) & surfaceLayer.value) != 0)
				{
					found.Add(tilemap);
				}
			}

			_surfaceTilemaps = found.ToArray();
		}

		foreach (UnityEngine.Tilemaps.Tilemap tilemap in _surfaceTilemaps)
		{
			if (tilemap != null && tilemap.HasTile(tilemap.WorldToCell(p)))
			{
				return true;
			}
		}

		ContactFilter2D filter = new ContactFilter2D();
		filter.SetLayerMask(surfaceLayer);
		filter.useTriggers = false;
		s_pointHits.Clear();
		return Physics2D.OverlapPoint(p, filter, s_pointHits) > 0;
	}

	private void KillAndRespawnPlayer(GameObject player)
	{
		PlayerKill.TryKill(player, killSfx);
	}
}
