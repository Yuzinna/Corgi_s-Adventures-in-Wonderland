using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 불꽃. 지형(Ground)과 상자(Pushable)의 겉면을 한 방향으로 따라 돈다. 코기에 닿으면 죽이고,
/// 불로 누를 수 있는 것(<see cref="IFireActivatable"/>: 레버 PowerSwitch, 옛 반중력 스위치, 봉화 Beacon)에 닿을 때마다 한 번씩 누른다(레버는 켜고 끄기를 번갈아).
/// 떠 있는 바위처럼 닫힌 겉면을 돌게 놓는다(바닥에 붙은 겉면은 방 전체를 돈다).
/// 탐험형 방(RoomInfo가 있는 방)에서는 타던 면이 사라져(상자가 밀려나거나 회색 벽이 사라져) <see cref="lostRespawnSeconds"/> 동안 아무 면도 못 찾거나
/// 떨어진 상자에 덮여 단단한 것 속에 묻히면
/// 처음 자리에서 다시 시작한다(허공으로 날아가 방을 떠돌지 않게). RoomInfo가 없는 기존 맵(Last/)은 예전 그대로다.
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

		_activeSwitches.Clear();
	}

	/// <summary>
	/// 불꽃 가운데가 탈 수 있는 면 속에 있는지. 지형은 합친 충돌이 속이 빈 외곽선이라 점 검사가 안 걸려서 그 칸의 타일로 보고,
	/// 상자와 블록(단단한 콜라이더)은 점 검사로 본다.
	/// </summary>
	private bool IsEmbedded()
	{
		Vector3 p = transform.position;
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
