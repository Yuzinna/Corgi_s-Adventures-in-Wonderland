using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class GravityCrusher : MonoBehaviour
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

	private CinemachineImpulseSource _impulseSource;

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
	}

	private void Update()
	{
		Vector2 smashDirection = (GravityManager.Instance.CurrentDirection == eGravityDirection.Normal) ? Vector2.down : Vector2.up;

		if (!_isSmashing && !_isReturning)
		{
			Debug.DrawRay(transform.position, smashDirection * detectRange, Color.red);
			RaycastHit2D hit = Physics2D.Raycast(transform.position, smashDirection, detectRange, detectLayer);

			if (hit.collider != null && hit.collider.CompareTag("Player"))
			{
				_isSmashing = true;

				// 💡 [핵심] 플레이어를 감지하고 떨어지기 시작할 때 '화난 얼굴'로 변경!
				if (_spriteRenderer != null && angryFace != null)
				{
					_spriteRenderer.sprite = angryFace;
				}
			}
		}
		else if (_isReturning)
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
		// ... (FixedUpdate 로직은 이전과 100% 동일하므로 건드리지 않으셔도 됩니다!)
		if (_isSmashing)
		{
			Vector2 smashDirection = (GravityManager.Instance.CurrentDirection == eGravityDirection.Normal) ? Vector2.down : Vector2.up;
			float moveDistance = smashSpeed * Time.fixedDeltaTime;

			Vector2 boxSize = new Vector2(_col.bounds.size.x * 0.85f, 0.05f);
			Vector2 origin = (Vector2)_col.bounds.center + (smashDirection * (_col.bounds.size.y * 0.5f));

			RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, boxSize, 0f, smashDirection, moveDistance);

			bool hitWall = false;
			float allowedDistance = moveDistance;

			foreach (RaycastHit2D hit in hits)
			{
				if (hit.collider.gameObject == this.gameObject) continue;

				if (hit.collider.CompareTag("Player"))
				{
					KillPlayer(hit.collider.gameObject);
				}
				else if (!hit.collider.isTrigger)
				{
					hitWall = true;
					if (hit.distance < allowedDistance) allowedDistance = hit.distance;
				}
			}

			_rb.position = _rb.position + (smashDirection * allowedDistance);

			if (hitWall)
			{
				_isSmashing = false;
				_isReturning = true;

				if (smashSfx != null && SfxManager.Instance != null) SfxManager.Instance.PlaySfx(smashSfx, 1f);

				if (smashDustParticle != null)
				{
					float rotZ = (GravityManager.Instance.CurrentDirection == eGravityDirection.Inverse) ? 180f : 0f;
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
		if (killSfx != null && SfxManager.Instance != null) SfxManager.Instance.PlaySfx(killSfx);
		PlayerDeath playerDeath = playerObj.GetComponent<PlayerDeath>();
		if (playerDeath != null) playerDeath.Die();
		else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
	}
}