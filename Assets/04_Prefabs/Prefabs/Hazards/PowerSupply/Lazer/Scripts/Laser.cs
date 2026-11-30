using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 레이저(빛줄기) 한 토막. 앞으로 빔을 쏘아 처음 닿는 것에서 멈추고, 거울에서는 꺾인 다음 토막을, 포탈에서는 반대편 포탈에서 이어지는 토막을 만든다.
/// 빔을 받는 대상(<see cref="ILaserTarget"/>: 옛 반중력 스위치, 빛 받이, 봉화)에 닿으면 알린다. 코기는 막지도 다치지도 않는다.
/// 탐험형 방(RoomInfo가 있는 방)에서는 ① 표지판, 레버, 문 같은 상호작용 트리거를 지나간다(거울, 포탈, 스위치, 빔을 받는 대상과 단단한 것에서만 멈춘다)
/// ② 색이 닿지 않은 포탈은 빔을 넘기지 않는다(<see cref="Portal.IsColorReady"/>, 사람이 지나가는 규칙과 같다)
/// ③ 빔을 받는 대상은 자식 콜라이더에 맞아도 찾는다. RoomInfo가 없는 기존 맵(Last/)은 예전 그대로다.
/// ④ 거울(<see cref="LaserMirror"/>: 회전 거울, 거울 상자)에서는 거울 칸의 대각선까지 들어가 직각으로 꺾인다(다음 토막은 그 거울을 무시하고 시작한다).
/// 새 방에서는 빛 대포(<see cref="LaserEmitter"/>)가 켜고 끈다. 옛 바닥 스위치(<see cref="LaserSwitch"/>)는 Last/ 맵용이다.
/// </summary>
public class Laser : MonoBehaviour
{
	[Header("이펙트")]
	public ParticleSystem hitSpark; // 부딪히는 곳에서 생길 파티클

	[Header("사운드")]
	[Tooltip("처음 레이저가 켜질 때 한 번 재생되는 발사 효과음입니다. 반사로 생성되는 후속 레이저에서는 재생되지 않습니다.")]
	public AudioClip fireSfx;
	[SerializeField, Range(0f, 1f)] private float fireSfxVolume = 1f;

	//레이저 프리팹
	public Laser prefab;

	// [중요 2] 코드가 실제로 만들어낸 다음 레이저의 정보를 저장 (Inspector에 안 보이게 함)
	private Laser nextLaser;

	public int bounce = 0;     // 현재 튕긴 횟수
	public int maxBounce = 5;  // 최대 튕길 횟수 (반사 횟수 제한!)

	private SpriteRenderer sr;
	private BoxCollider2D bc;

	// 레이저가 부딪힐 레이어 설정
	private LayerMask hitLayers;
	// 큐브(Pushable) 레이어 마스크. FixedUpdate마다 문자열로 찾지 않도록 한 번만 구해 둔다.
	private int pushableMask;
	private float maxDist = 100f;

	// [추가] 레이저 꺼짐 시퀀스 확인 변수
	private bool isTurningOff = false;
	// [추가] 현재 레이저가 닿고 있는 대상(옛 스위치, 빛 받이, 봉화)
	private ILaserTarget currentSwitch;

	// 탐험형 방에서 빔이 지나는 것을 모두 모아 멈출 것을 고르는 데 쓴다(매번 새로 만들지 않는다).
	private readonly List<RaycastHit2D> beamHits = new List<RaycastHit2D>(16);
	private ContactFilter2D beamFilter;

	// 탐험형 방: 이 토막이 시작된 거울. 시작점이 그 거울 안(대각선)이라 거울 자신은 무시한다.
	private LaserMirror sourceMirror;

	private void Awake()
	{
		GetReferences();
	}

	// 스위치 연결/끊김 로그. 에디터에서만 남기고, 빌드에서는 호출과 문자열 조립이 통째로 사라진다.
	[System.Diagnostics.Conditional("UNITY_EDITOR")]
	private static void LogLink(bool connected, string switchName, string culprit)
	{
		if (connected)
		{
			Debug.Log($"✅ 레이저 연결됨! 스위치({switchName}) ON!");
		}
		else
		{
			Debug.LogWarning($"🚨 레이저 끊어짐! 스위치({switchName}) OFF! 범인: {culprit}");
		}
	}

	private void GetReferences()
	{
		sr = GetComponent<SpriteRenderer>();
		bc = GetComponent<BoxCollider2D>();

		sr.drawMode = SpriteDrawMode.Tiled;
		// [수정] "Switch" 레이어도 감지할 수 있게 추가!
		// 큐브의 실제 물리 콜라이더는 Pushable 레이어에 있습니다.
		// InnerSuface(Ground)는 턱 보정용으로 더 작기 때문에, 레이저는
		// 반드시 Pushable도 함께 검사해 큐브 외형에 맞춰 차단되게 합니다.
		hitLayers = LayerMask.GetMask("Ground", "Mirror", "Interactable", "Portal", "Pushable");
		pushableMask = LayerMask.GetMask("Pushable");
		beamFilter = new ContactFilter2D();
		beamFilter.SetLayerMask(hitLayers);
		beamFilter.useTriggers = true;
		// [수정 1순위 추가!] 내 몸(자식 오브젝트)에 매달려 있는 파티클 시스템을 자동으로 찾아서 할당!
		hitSpark = GetComponentInChildren<ParticleSystem>();
	}

	private void FixedUpdate()
	{
		// [추가] 레이저가 꺼지는 중이라면 작동 중단!
		if (isTurningOff) return;
		FormLaser();
	}

	private void FormLaser()
	{
		// 중심선 하나가 아니라 보이는 빔의 두께만큼 검사합니다.
		Vector2 castSize = new Vector2(0.02f, Mathf.Max(0.02f, bc.size.y));
		Collider2D sourceOverlappingCube = Physics2D.OverlapBox(
			transform.position,
			castSize,
			transform.eulerAngles.z,
			pushableMask);

		// 포대와 큐브가 겹쳐 시작점이 큐브 안에 있는 경우도 즉시 차단합니다.
		// 단, 거울 상자에서 꺾여 시작한 토막은 그 상자 안에서 시작하므로 그 상자는 막지 않는다.
		if (sourceOverlappingCube != null && IsSourceMirror(sourceOverlappingCube))
			sourceOverlappingCube = null;
		bool isBlockedAtSource = sourceOverlappingCube != null;
		RaycastHit2D ray = isBlockedAtSource ? default : CastBeam(castSize);
		Collider2D hitCollider = isBlockedAtSource ? sourceOverlappingCube : ray.collider;
		Vector2 hitPoint = isBlockedAtSource ? transform.position : ray.point;
		float dist = hitCollider != null ? ray.distance : maxDist;
		if (isBlockedAtSource)
			dist = 0f;

		// 탐험형 방의 거울: 빔은 거울 칸의 대각선까지 들어가 꺾인다. 가장자리에 닿으면(bendDir = 0) 멈춘다.
		LaserMirror hitMirror = null;
		Vector2 bendDir = Vector2.zero;
		if (!isBlockedAtSource && hitCollider != null && RoomInfo.Current != null)
		{
			hitMirror = hitCollider.GetComponentInParent<LaserMirror>();
			if (hitMirror != null && hitMirror.TryReflect(transform.position, transform.right, out Vector2 bendPoint, out bendDir))
			{
				hitPoint = bendPoint;
				dist = Vector2.Distance(transform.position, bendPoint);
			}
			else
			{
				bendDir = Vector2.zero;
			}
		}

		sr.size = new Vector2(dist, sr.size.y);
		bc.size = new Vector2(dist, bc.size.y);
		bc.offset = new Vector2(dist / 2f, bc.offset.y);

		ILaserTarget hitSwitch = null; // 이번 프레임에 찾은 대상(스위치, 빛 받이, 봉화)

		// 무언가에 맞았을 때
		if (hitCollider != null)
		{
			// [파티클 추가] 부딪힌 위치로 파티클을 이동시킨다!
			if (hitSpark != null)
			{
				hitSpark.transform.position = hitPoint; // 부딪힌 지점으로 이동
				if (!hitSpark.isPlaying) hitSpark.Play(); // 멈춰있다면 재생
			}

			// 0. 탐험형 방의 거울(LaserMirror)에 맞았을 때: 대각선에서 직각으로 꺾인 다음 토막
			if (hitMirror != null)
			{
				if (bendDir != Vector2.zero && bounce < maxBounce)
				{
					if (nextLaser == null)
					{
						nextLaser = Instantiate(prefab);
						nextLaser.bounce = this.bounce + 1;
					}
					nextLaser.sourceMirror = hitMirror;
					nextLaser.gameObject.SetActive(true);
					nextLaser.transform.position = hitPoint;
					nextLaser.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(bendDir.y, bendDir.x) * Mathf.Rad2Deg);
				}
				else if (nextLaser != null)
				{
					nextLaser.gameObject.SetActive(false);
				}
			}
			// 1. 거울에 맞았을 때
			else if (hitCollider.CompareTag("Mirror"))
			{
				// [반사 계산]
				Vector2 inDir = transform.right;
				Vector2 refDir = Vector2.Reflect(inDir, ray.normal);

				if (Mathf.Abs(refDir.x) > Mathf.Abs(refDir.y))
					refDir = new Vector2(Mathf.Sign(refDir.x), 0f);
				else
					refDir = new Vector2(0f, Mathf.Sign(refDir.y));

				// [다음 레이저 생성]
				if (bounce < maxBounce)
				{
					if (nextLaser == null)
					{
						nextLaser = Instantiate(prefab);
						nextLaser.bounce = this.bounce + 1;
					}
					nextLaser.sourceMirror = null;
					nextLaser.gameObject.SetActive(true);
					nextLaser.transform.position = hitPoint + (refDir * 0.05f);
					nextLaser.transform.right = refDir;
				}
			}
			else if (hitCollider.CompareTag("Portal"))
			{
				// 들어온 포탈의 스크립트 가져오기
				Portal inPortal = hitCollider.GetComponent<Portal>();

				// 연결된 반대편 포탈이 있고, 탐험형 방이면 들어가는 포탈에 색이 닿아 있다면?
				if (inPortal != null && inPortal.linkedPortal != null && inPortal.IsColorReady)
				{
					if (bounce < maxBounce)
					{
						if (nextLaser == null)
						{
							nextLaser = Instantiate(prefab);
							nextLaser.bounce = this.bounce + 1;
						}
						nextLaser.sourceMirror = null;
						nextLaser.gameObject.SetActive(true);

						// 1. 위치: 반대편 포탈 위치에서, '원래 날아가던 방향'으로 살짝 띄워서 생성
						nextLaser.transform.position = inPortal.linkedPortal.transform.position + (transform.right * 0.6f);

						// 2. 방향: 들어온 포탈의 각도와 상관없이, '원래 날아가던 방향'을 그대로 유지!
						nextLaser.transform.right = transform.right;
					}
				}
				else if (nextLaser != null)
				{
					// 색이 없는(또는 짝이 없는) 포탈은 벽처럼 빔을 멈춘다.
					nextLaser.gameObject.SetActive(false);
				}
			}
			// 2. 스위치에 맞았을 때
			else if (hitCollider.CompareTag("Switch"))
			{
				if (nextLaser != null) nextLaser.gameObject.SetActive(false); // 다음 레이저는 끈다

				hitSwitch = hitCollider.GetComponent<ILaserTarget>();
			}
			// 3. 벽이나 다른 물체에 맞았을 때(탐험형 방에서는 빛 받이, 봉화도 여기서 찾는다)
			else
			{
				if (nextLaser != null) nextLaser.gameObject.SetActive(false); // 다음 레이저는 끈다

				if (RoomInfo.Current != null)
				{
					hitSwitch = hitCollider.GetComponentInParent<ILaserTarget>();
				}
			}
		}
		// 허공일 때
		else
		{
			if (nextLaser != null) nextLaser.gameObject.SetActive(false); // 다음 레이저는 끈다

			// [파티클 중지]
			if (hitSpark != null) hitSpark.Stop();
		}

		// --- 스위치 작동 제어 로직 ---
		//if (hitSwitch != currentSwitch)
		//{
		//	if (IsAlive(currentSwitch)) currentSwitch.SetLaserPower(false);
		//	currentSwitch = hitSwitch;
		//	if (IsAlive(currentSwitch)) currentSwitch.SetLaserPower(true);
		//}
		
		if (hitSwitch != currentSwitch)
		{
			// 1. 레이저가 스위치에서 떨어져서 꺼질 때!
			if (IsAlive(currentSwitch))
			{
				// 도대체 누가 레이저를 막았는지(또는 허공인지) 이름을 알아냅니다.
				string culprit = hitCollider != null ? hitCollider.gameObject.name : "허공(아무것도 없음)";
				LogLink(false, NameOf(currentSwitch), culprit);

				currentSwitch.SetLaserPower(false);
			}

			currentSwitch = hitSwitch;

			// 2. 레이저가 스위치에 닿아서 켜질 때!
			if (IsAlive(currentSwitch))
			{
				LogLink(true, NameOf(currentSwitch), null);
				currentSwitch.SetLaserPower(true);
			}
		}
	}

	/// <summary>
	/// 빔이 처음 멈출 곳을 찾는다. 기존 맵(Last/)은 예전처럼 처음 닿은 것(상호작용 트리거 포함)에서 멈춘다.
	/// 탐험형 방은 지나는 것을 모두 모아 단단한 것과 빔에 반응하는 트리거(<see cref="StopsBeam"/>) 중 가장 가까운 것에서 멈춘다.
	/// </summary>
	private RaycastHit2D CastBeam(Vector2 castSize)
	{
		if (RoomInfo.Current == null)
		{
			return Physics2D.BoxCast(transform.position, castSize, transform.eulerAngles.z, transform.right, maxDist, hitLayers);
		}

		int count = Physics2D.BoxCast(transform.position, castSize, transform.eulerAngles.z, transform.right, beamFilter, beamHits, maxDist);
		RaycastHit2D best = default;
		for (int i = 0; i < count; i++)
		{
			RaycastHit2D hit = beamHits[i];
			if (hit.collider == null || !StopsBeam(hit.collider) || IsSourceMirror(hit.collider))
			{
				continue;
			}

			if (best.collider == null || hit.distance < best.distance)
			{
				best = hit;
			}
		}

		return best;
	}

	// 인터페이스로 들고 있는 대상은 Unity의 null 비교가 안 걸리므로, 씬을 바꾸며 지워진 대상을 따로 거른다.
	private static bool IsAlive(ILaserTarget target)
	{
		Object unityObject = target as Object;
		return unityObject != null || (target != null && !(target is Object));
	}

	private static string NameOf(ILaserTarget target)
	{
		Component component = target as Component;
		return component != null ? component.name : "?";
	}

	/// <summary>탐험형 방에서 빔이 멈추는 콜라이더: 단단한 것, 또는 거울·포탈·스위치·빔을 받는 대상의 트리거. 표지판, 레버, 문 같은 다른 트리거는 지나간다.</summary>
	private static bool StopsBeam(Collider2D col)
	{
		if (!col.isTrigger)
		{
			return true;
		}

		return col.CompareTag("Mirror") || col.CompareTag("Portal") || col.CompareTag("Switch")
			|| col.GetComponentInParent<ILaserTarget>() != null || col.GetComponentInParent<LaserMirror>() != null;
	}

	/// <summary>이 토막이 시작된 거울(또는 그 거울의 자식 콜라이더)인지. 그 거울은 빔을 막지 않는다.</summary>
	private bool IsSourceMirror(Collider2D col)
	{
		return sourceMirror != null && col.GetComponentInParent<LaserMirror>() == sourceMirror;
	}

	public void TurnOffSequence()
	{
		if (gameObject.activeInHierarchy)
			StartCoroutine(TurnOffRoutine());
	}

	private IEnumerator TurnOffRoutine()
	{
		isTurningOff = true; // 1. 레이저 작동 로직 중단
		sr.enabled = false;   // 2. 렌더러 끄기
		bc.enabled = false;   // 3. 충돌체 끄기

		// [추가] 레이저 꺼질 때, 닿아있던 스위치도 꺼지도록 처리!
		if (IsAlive(currentSwitch))
		{
			currentSwitch.SetLaserPower(false);
			currentSwitch = null;
		}

		// [파티클 중지] 레이저 사라질 때 같이 사라짐
		if (hitSpark != null) hitSpark.Stop();

		yield return new WaitForSeconds(0.05f); // 4. 짧은 대기 (연쇄적으로 사라지는 효과)

		// 5. 다음 레이저가 있다면 재귀적으로 끈다
		if (nextLaser != null)
			nextLaser.TurnOffSequence();

		gameObject.SetActive(false); // 6. 오브젝트 비활성화
	}

	private void OnEnable()
	{
		isTurningOff = false;
		if (sr != null) sr.enabled = true;
		if (bc != null) bc.enabled = true;

		PlayFireSfxIfRootLaser();
	}

	private void PlayFireSfxIfRootLaser()
	{
		if (bounce != 0 || fireSfx == null || SfxManager.Instance == null)
		{
			return;
		}

		SfxManager.Instance.PlaySfx(fireSfx, fireSfxVolume);
	}

	private void OnDisable()
	{
		// 1. 레이저 끄기 전 닿아있던 스위치가 있다면 끈다!
		if (IsAlive(currentSwitch))
		{
			currentSwitch.SetLaserPower(false);
			currentSwitch = null;
		}

		// 2. 파티클 중지
		if (hitSpark != null) hitSpark.Stop();

		// 3. 자식 레이저들도 모두 비활성화
		if (nextLaser != null)
		{
			nextLaser.gameObject.SetActive(false);
		}

		isTurningOff = false;
	}
}
