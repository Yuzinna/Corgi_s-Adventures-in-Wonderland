using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 포탈 쌍. 코기나 상자가 들어가면 연결된 반대편 포탈로 보낸다.
/// 탐험형 방(RoomInfo가 있는 방)에서는 들어가는 포탈에 색이 닿아 있을 때(색 번짐 안, 또는 화면 전체 복원)만 작동한다(<see cref="requireColor"/>).
/// 색 없이 들어가 포탈 안에 머물러 있다가 색이 닿으면 그때 보낸다. RoomInfo가 없는 기존 맵(Last/)은 예전처럼 언제나 작동한다.
/// </summary>
public class Portal : MonoBehaviour
{
	[Header("이펙트")]
	public ParticleSystem teleportParticle; // 인스펙터에서 연결할 파티클
	[Header("연결될 반대편 포탈")]
	public Portal linkedPortal;

	// 포탈 전용 효과음 변수
	[Header("사운드")]
	public AudioClip teleportSfx;
	[Range(0f, 1f)] public float sfxVolume = 1f; // 볼륨 조절용

	// 💡 [여기 추가!] 무한 낙하 시 도달할 수 있는 최대 속도를 제한합니다.
	[Header("포탈 물리 설정")]
	[Tooltip("무한 텔레포트 시 허용할 최대 속도 (숫자를 낮추면 더 천천히 떨어집니다)")]
	public float maxFallSpeed = 15f;

	[Header("색 조건 (탐험형 방)")]
	[Tooltip("켜면 탐험형 방(RoomInfo가 있는 방)에서는 이 포탈에 색이 닿아 있을 때(색 번짐 안, 또는 화면 전체 복원)만 순간이동한다. RoomInfo가 없는 기존 맵(Last/)은 언제나 작동한다.")]
	[SerializeField] private bool requireColor = true;

	[Tooltip("이 포탈 자리의 색 복원 정도(0~1)가 이 값을 넘어야 작동한다. 0.5가 색 번짐의 판정선이다(색 수정과 같다).")]
	[SerializeField, Range(0.05f, 1f)] private float colorThreshold = 0.5f;

	// 무한 텔레포트를 막기 위한 안전장치
	private bool canTeleport = true;

	// 색이 없어서 못 보낸 채 포탈 안에 머물러 있는 것(들어올 때 넣고 나갈 때 뺀다). 그 사이 색이 닿으면 바로 보낸다.
	private readonly List<Collider2D> _waitingForColor = new List<Collider2D>();

	/// <summary>지금 색 조건을 만족하는지. 조건을 끈 포탈이나 RoomInfo가 없는 기존 맵은 언제나 true.</summary>
	public bool IsColorReady => !requireColor || RoomInfo.Current == null || ColorWorld.AmountAt(transform.position) > colorThreshold;

	public Space RotationSpace = Space.Self;
	//포탈이 회전하는 속도
	public Vector3 RotationSpeed = new Vector3(0f, 0f, 100f);
	private void Awake()
	{
		teleportParticle = GetComponentInChildren<ParticleSystem>();
	}

	private void Update()
	{
		transform.Rotate(RotationSpeed * Time.deltaTime, RotationSpace);
	}
	private void OnTriggerEnter2D(Collider2D col)
	{
		if (!col.CompareTag("Player") && !col.CompareTag("Cube"))
		{
			return;
		}

		// 색이 없으면 보내지 않고 기다린다. 반대편에서 막 넘어온 것(쿨타임 중)은 기다리지 않는다(되돌아가는 핑퐁 방지).
		if (canTeleport && !IsColorReady)
		{
			if (!_waitingForColor.Contains(col))
			{
				_waitingForColor.Add(col);
			}

			return;
		}

		Teleport(col);
	}

	// 기다리는 것은 OnTriggerStay2D 대신 여기서 본다(가만히 서 있으면 물리 몸이 잠들어 Stay가 오지 않는다).
	private void FixedUpdate()
	{
		if (_waitingForColor.Count == 0)
		{
			return;
		}

		_waitingForColor.RemoveAll(c => c == null || !c.isActiveAndEnabled);
		if (_waitingForColor.Count == 0 || !canTeleport || !IsColorReady)
		{
			return;
		}

		Collider2D col = _waitingForColor[0];
		// 같은 몸의 다른 콜라이더가 함께 기다리고 있었으면 한 번만 보낸다.
		Rigidbody2D body = col.attachedRigidbody;
		_waitingForColor.RemoveAll(c => c == col || (body != null && c.attachedRigidbody == body));
		Teleport(col);
	}

	private void OnTriggerExit2D(Collider2D col)
	{
		_waitingForColor.Remove(col);
	}

	private void Teleport(Collider2D col)
	{
		// 닿은 오브젝트가 플레이어이거나 큐브이고, 포탈이 켜져(canTeleport) 있다면?
		if (canTeleport && (col.CompareTag("Player") || col.CompareTag("Cube")))
		{
			if (linkedPortal != null)
			{
				linkedPortal.StartCoroutine(linkedPortal.CooldownRoutine());

				//내 포탈(들어가는 곳)과 반대편 포탈(나오는 곳) 양쪽에서 파티클 터뜨리기
				if (teleportParticle != null) teleportParticle.Play();
				if (linkedPortal.teleportParticle != null) linkedPortal.teleportParticle.Play();

				// SfxManager를 이용해 텔레포트 효과음 1회 재생!
				if (teleportSfx != null && SfxManager.Instance != null)
				{
					SfxManager.Instance.PlaySfx(teleportSfx, sfxVolume, 0.2f);
				}

				// ==========================================
				// 🚨 [여기가 추가된 핵심 로직!] 안전한 도착 지점(destPos) 찾기
				// ==========================================
				Vector2 destPos = linkedPortal.transform.position;
				Vector2 checkSize = new Vector2(0.8f, 0.8f); // 겹침을 검사할 박스 크기

				// 중력 방향에 따라 위로 쌓을지 아래로 쌓을지 결정
				float stackOffset = 1.0f; // 기본은 위로(+1) 
				if (GravityManager.Instance != null && GravityManager.Instance.CurrentDirection == eGravityDirection.Inverse)
				{
					stackOffset = -1.0f; // 역중력이면 아래로(-1)
				}

				int safetyCount = 0;
				// 빈 공간을 찾을 때까지 최대 10번 반복해서 위로 올리며 검사합니다. (큐브가 여러 개 쌓여있을 때를 대비)
				while (safetyCount < 10)
				{
					bool isOccupied = false;
					Collider2D[] overlaps = Physics2D.OverlapBoxAll(destPos, checkSize, 0f);

					foreach (Collider2D over in overlaps)
					{
						// 나 자신은 제외, 포탈 같은 트리거 제외하고, 다른 '플레이어'나 '큐브'가 있다면?
						if (over.gameObject != col.gameObject && !over.isTrigger)
						{
							if (over.CompareTag("Cube") || over.CompareTag("Player"))
							{
								isOccupied = true;
								break;
							}
						}
					}

					if (isOccupied)
					{
						destPos.y += stackOffset; // 자리가 꽉 찼네? 한 칸 위(혹은 아래)로 올려서 다시 검사!
						safetyCount++;
					}
					else
					{
						break; // 자리 비었음! 루프 탈출!
					}
				}
				// ==========================================

				// 들어온 게 큐브인지 확인
				GravityObjectLogic gravityObj = col.GetComponent<GravityObjectLogic>();
				if (gravityObj != null)
				{
					// 🚨 [수정됨] 무작정 포탈 위치가 아니라, 방금 계산한 '안전한 위치(destPos)'로 이동!
					gravityObj.TeleportTo(destPos);
				}
				else
				{
					// 🚨 [수정됨] 플레이어도 안전한 위치(destPos)로 이동!
					col.transform.position = destPos;
				}

				// 텔레포트 직후 속도 제한 (놀이기구 효과)
				Rigidbody2D rb = col.GetComponent<Rigidbody2D>();
				if (rb != null)
				{
					if (Mathf.Abs(rb.linearVelocity.y) > maxFallSpeed)
					{
						rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Sign(rb.linearVelocity.y) * maxFallSpeed);
					}
				}
			}
		}
	}

	// 포탈을 잠시 껐다가 켜는 타이머
	public IEnumerator CooldownRoutine()
	{
		canTeleport = false;                    // 포탈 작동 정지
		yield return new WaitForSeconds(0.5f);  // 0.5초 대기 (이 숫자로 쿨타임 조절 가능)
		canTeleport = true;                     // 0.5초 뒤 포탈 다시 작동!
	}
}