using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 레일 톱날. 레일 위를 왕복하는 회전 톱날이다. 닿으면 죽는다. 어느 챕터에나 놓을 수 있도록 모양만 팔레트로 나눈다
/// (프리팹 RailSaw_Meadow / RailSaw_Cave / RailSaw_Mountain. 동작은 모두 이 스크립트 하나).
///
/// 규칙은 전기벽과 같다.
/// - 상자("Cube" 태그)가 레일 위 톱날 앞을 막으면 톱날이 멈춘다(걸린 상태). 상자를 치우면 다시 움직인다.
///   멈춘 톱날도 여전히 위험하다. 상자는 지나갈 길을 만들 때 쓴다.
/// - PowerSwitch로 전원을 켜고 끌 수 있다(IPowerable). 꺼지면 멈추고 어두워지며 위험하지 않다.
///
/// 로컬 X축이 레일 방향이다. 세로 레일은 오브젝트를 90도 돌리면 된다. 스케일은 1을 권장한다.
/// 톱날 중심은 로컬 0(시작)과 로컬 length(끝) 사이를 움직이고, 레일은 양끝으로 0.75칸(톱날 반지름)씩 더 그려진다.
/// 스프라이트는 Tools/sprite_gen/make_rail_saw.py가 만든다. 프리팹은 메뉴 Corgi/Setup Rail Saw로 만든다.
/// </summary>
public class RailSaw : MonoBehaviour, IPowerable
{
	private const float CapOffset = 0.625f;
	private const float RailOverhang = 0.75f;

	[Header("움직임")]
	[Tooltip("톱날 중심이 오가는 거리(유닛). 바꾸면 레일과 끝 막이가 바로 맞춰진다.")]
	[SerializeField, Min(0.5f)] private float length = 4f;

	[Tooltip("이동 속도(유닛/초).")]
	[SerializeField, Min(0.1f)] private float speed = 3f;

	[Tooltip("레일 끝에서 멈추는 시간(초).")]
	[SerializeField, Min(0f)] private float endPause = 0.4f;

	[Tooltip("시작 위치(0은 시작 끝, 1은 반대 끝). 여러 개를 놓을 때 엇갈리게 하는 데 쓴다.")]
	[SerializeField, Range(0f, 1f)] private float startPhase = 0f;

	[Tooltip("처음 움직이는 방향. 켜면 끝에서 시작 쪽으로 간다.")]
	[SerializeField] private bool startReversed;

	[Header("전원")]
	[Tooltip("시작할 때 켜져 있는지. PowerSwitch가 연결돼 있으면 스위치의 시작 상태가 덮어쓴다.")]
	[SerializeField] private bool startPowered = true;

	[Header("판정")]
	[Tooltip("죽는 반경(유닛). 그림(반지름 0.75)보다 조금 작게 두어 아슬아슬하게 피할 수 있게 한다.")]
	[SerializeField] private float killRadius = 0.62f;

	[Tooltip("상자를 감지하는 반경(유닛). 그림 크기와 같게 둔다.")]
	[SerializeField] private float blockRadius = 0.75f;

	[SerializeField] private string blockerTag = "Cube";
	[SerializeField] private LayerMask blockerMask = ~0;

	[Header("부품")]
	[SerializeField] private SpriteRenderer rail;
	[SerializeField] private SpriteRenderer capStart;
	[SerializeField] private SpriteRenderer capEnd;
	[SerializeField] private SpriteRenderer blade;
	[SerializeField] private ParticleSystem sparks;
	[SerializeField] private AudioSource loopSource;

	[Header("스프라이트")]
	[Tooltip("톱날 회전 프레임. 한 이빨 간격을 나눈 프레임이라 반복하면 매끄럽게 돈다.")]
	[SerializeField] private Sprite[] bladeFrames;

	[Header("소리")]
	[Tooltip("톱날이 상자에 걸려 있는 동안 반복 재생.")]
	[SerializeField] private AudioClip jamLoopSfx;
	[SerializeField, Range(0f, 1f)] private float jamLoopVolume = 0.5f;

	[Header("연출")]
	[Tooltip("회전 프레임 속도(프레임/초). 걸린 동안은 3분의 1로 느려진다.")]
	[SerializeField] private float spinFps = 20f;

	[Tooltip("전원이 꺼졌을 때 톱날 색에 곱할 값.")]
	[SerializeField] private Color offTint = new Color(0.5f, 0.5f, 0.55f, 1f);

	private readonly RaycastHit2D[] _castHits = new RaycastHit2D[8];
	private readonly Collider2D[] _overlaps = new Collider2D[8];
	private ContactFilter2D _blockFilter;
	private ContactFilter2D _killFilter;

	private float _distance;   // 로컬 X 기준 톱날 위치(0..length)
	private int _direction = 1;
	private float _pauseLeft;
	private bool _powered;
	private bool _blocked;
	private float _spinTimer;
	private int _spinFrame;
	private bool _initialized;

	public bool IsPowered => _powered;
	public bool IsBlocked => _blocked;
	public float Length => length;

	private void Awake()
	{
		_blockFilter = new ContactFilter2D();
		_blockFilter.useTriggers = false;
		_blockFilter.SetLayerMask(blockerMask);

		_killFilter = new ContactFilter2D();
		_killFilter.useTriggers = false;

		if (loopSource != null)
		{
			loopSource.playOnAwake = false;
			loopSource.loop = true;
			loopSource.spatialBlend = 0f;
		}

		_powered = startPowered;
		_direction = startReversed ? -1 : 1;
		_distance = Mathf.Clamp01(startPhase) * Mathf.Max(0.5f, length);
	}

	private void Start()
	{
		// SpriteRenderer의 크기/모드는 Awake 중에 바꾸면 경고가 나므로 첫 정리는 Start에서 한다.
		ApplyLayout();
		PlaceBlade();
		Refresh();
		_initialized = true;
	}

	private void OnDisable()
	{
		if (loopSource != null && loopSource.isPlaying)
		{
			loopSource.Stop();
		}

		if (sparks != null && sparks.isPlaying)
		{
			sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}
	}

	public void SetPowered(bool powered)
	{
		if (_powered == powered && _initialized)
		{
			return;
		}

		_powered = powered;
		if (_initialized)
		{
			Refresh();
		}
	}

	private void Update()
	{
		if (!_powered)
		{
			return;
		}

		Move(Time.deltaTime);
		PlaceBlade();
		Spin(Time.deltaTime);
		CheckKill();
		UpdateBlockedEffects();
	}

	private void Move(float deltaTime)
	{
		_blocked = false;

		if (_pauseLeft > 0f)
		{
			_pauseLeft -= deltaTime;
			return;
		}

		float step = speed * deltaTime;
		float allowed = AllowedStep(step);
		if (allowed < step - 0.0001f)
		{
			_blocked = true;
		}

		_distance += _direction * allowed;
		if (_distance >= length)
		{
			_distance = length;
			_direction = -1;
			_pauseLeft = endPause;
		}
		else if (_distance <= 0f)
		{
			_distance = 0f;
			_direction = 1;
			_pauseLeft = endPause;
		}
	}

	/// <summary>이동 방향 앞에 상자가 있으면 닿기 직전까지만 갈 수 있다.</summary>
	private float AllowedStep(float step)
	{
		Vector2 origin = transform.TransformPoint(new Vector3(_distance, 0f, 0f));
		Vector2 direction = transform.right * _direction;

		int count = Physics2D.CircleCast(origin, blockRadius, direction, _blockFilter, _castHits, step + 0.02f);
		float nearest = float.MaxValue;
		for (int i = 0; i < count; i++)
		{
			Collider2D hit = _castHits[i].collider;
			if (hit == null || !hit.CompareTag(blockerTag))
			{
				continue;
			}

			nearest = Mathf.Min(nearest, _castHits[i].distance);
		}

		if (nearest == float.MaxValue)
		{
			return step;
		}

		return Mathf.Clamp(nearest - 0.02f, 0f, step);
	}

	private void PlaceBlade()
	{
		if (blade != null)
		{
			blade.transform.localPosition = new Vector3(_distance, 0f, 0f);
		}
	}

	private void Spin(float deltaTime)
	{
		if (blade == null || bladeFrames == null || bladeFrames.Length == 0)
		{
			return;
		}

		float fps = _blocked ? spinFps / 3f : spinFps;
		_spinTimer += deltaTime * fps;
		while (_spinTimer >= 1f)
		{
			_spinTimer -= 1f;
			_spinFrame = (_spinFrame + 1) % bladeFrames.Length;
		}

		blade.sprite = bladeFrames[_spinFrame];
	}

	private void CheckKill()
	{
		if (blade == null)
		{
			return;
		}

		int count = Physics2D.OverlapCircle(blade.transform.position, killRadius * Mathf.Abs(transform.lossyScale.x), _killFilter, _overlaps);
		for (int i = 0; i < count; i++)
		{
			Collider2D other = _overlaps[i];
			if (other == null || !other.CompareTag("Player"))
			{
				continue;
			}

			Kill(other);
			return;
		}
	}

	private void Kill(Collider2D other)
	{
		PlayerDeath death = other.GetComponent<PlayerDeath>();
		if (death == null)
		{
			death = other.GetComponentInParent<PlayerDeath>();
		}

		if (death != null)
		{
			if (!death.IsDead)
			{
				death.Die();
			}
		}
		else
		{
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
		}
	}

	/// <summary>걸려 있는 동안만 접촉점에 불꽃과 소리를 낸다.</summary>
	private void UpdateBlockedEffects()
	{
		if (sparks != null && blade != null)
		{
			// 이동 방향 쪽 가장자리가 상자에 닿는 지점.
			Vector3 contact = blade.transform.position + transform.right * (_direction * blockRadius);
			sparks.transform.position = contact;
			if (_blocked && !sparks.isPlaying)
			{
				sparks.Play();
			}
			else if (!_blocked && sparks.isPlaying)
			{
				sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}

		if (loopSource != null && jamLoopSfx != null)
		{
			if (_blocked)
			{
				float master = SfxManager.Instance != null ? SfxManager.Instance.MasterVolume : 1f;
				loopSource.volume = jamLoopVolume * master;
				if (!loopSource.isPlaying)
				{
					loopSource.clip = jamLoopSfx;
					loopSource.Play();
				}
			}
			else if (loopSource.isPlaying)
			{
				loopSource.Stop();
			}
		}
	}

	/// <summary>전원이 바뀐 직후 표시를 맞춘다. 꺼지면 어둡게 멈추고 효과를 끈다.</summary>
	private void Refresh()
	{
		if (blade != null)
		{
			blade.color = _powered ? Color.white : offTint;
			if (bladeFrames != null && bladeFrames.Length > 0)
			{
				blade.sprite = bladeFrames[_powered ? _spinFrame : 0];
			}
		}

		if (!_powered)
		{
			_blocked = false;
			if (sparks != null && sparks.isPlaying) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
			if (loopSource != null && loopSource.isPlaying) loopSource.Stop();
		}
	}

	/// <summary>레일, 끝 막이, 톱날 위치를 length에 맞춘다.</summary>
	private void ApplyLayout()
	{
		length = Mathf.Max(0.5f, length);

		if (rail != null)
		{
			rail.drawMode = SpriteDrawMode.Tiled;
			rail.tileMode = SpriteTileMode.Continuous;
			rail.size = new Vector2(length + 2f * RailOverhang, 1f);
			rail.transform.localPosition = new Vector3(length * 0.5f, 0f, 0f);
		}

		if (capStart != null)
		{
			capStart.transform.localPosition = new Vector3(-CapOffset, 0f, 0f);
			capStart.flipX = true;
		}

		if (capEnd != null)
		{
			capEnd.transform.localPosition = new Vector3(length + CapOffset, 0f, 0f);
			capEnd.flipX = false;
		}

		if (!Application.isPlaying)
		{
			_distance = Mathf.Clamp01(startPhase) * length;
			PlaceBlade();
			if (blade != null && bladeFrames != null && bladeFrames.Length > 0)
			{
				blade.sprite = bladeFrames[0];
			}
		}
	}

	private void OnValidate()
	{
#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			// OnValidate 안에서는 SpriteRenderer를 바꿀 수 없으므로 한 박자 늦춰 적용한다.
			UnityEditor.EditorApplication.delayCall += () =>
			{
				if (this != null && !Application.isPlaying)
				{
					ApplyLayout();
				}
			};
		}
#endif
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(1f, 0.5f, 0.3f, 0.9f);
		Vector3 a = transform.TransformPoint(Vector3.zero);
		Vector3 b = transform.TransformPoint(new Vector3(Mathf.Max(0.5f, length), 0f, 0f));
		Gizmos.DrawLine(a, b);
		Gizmos.DrawWireSphere(a, killRadius);
		Gizmos.DrawWireSphere(b, killRadius);
	}
}
