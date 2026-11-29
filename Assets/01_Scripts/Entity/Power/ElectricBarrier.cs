using UnityEngine;

/// <summary>
/// 새 전기벽. 기존 ElectricWall(Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/ElectricWall.cs)을 대체한다.
///
/// 기존과 다른 점
/// - 빔이 한 장의 연속 스프라이트(타일 모드)라서 길이가 자유롭고, 상자가 막으면 상자의 "가까운 가장자리"에서 정확히 끊긴다.
///   (기존: 칸 단위 조각을 상자 중심 기준으로 켜고 꺼서 막았는지 애매했다.)
/// - 빔이 그려진 구간과 죽는 구간(트리거 콜라이더)이 항상 같다. 상자 뒤쪽은 보이지도 않고 안전하다.
/// - PowerSwitch로 전원을 켜고 끌 수 있다(IPowerable). 전원이 꺼지면 빔, 판정, 효과가 모두 꺼진다.
///
/// 로컬 X축이 빔 방향이다. 세로 벽은 오브젝트를 90도 돌리면 된다. 스케일은 1을 권장한다.
/// 시작 기둥 중심이 로컬 0, 끝 기둥 중심이 로컬 length다. 상자는 "Cube" 태그의 비트리거 콜라이더로 찾는다.
/// 단단한 색 사물(ColorRestoredObject: 회색 벽, 색 발판, 꽃 점프대)도 상자처럼 막는다. 회색 벽은 번짐이 닿으면 사라져 빔이 다시 뻗고,
/// 색 발판은 번짐이 닿는 동안만 단단해져 빔을 막는다(사라진 색 사물은 콜라이더가 꺼져 있어 잡히지 않는다).
/// 스프라이트는 Tools/sprite_gen/make_electric_barrier.py가 만든다. 프리팹은 메뉴 Corgi/Setup Electric Barrier로 만든다.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class ElectricBarrier : MonoBehaviour, IPowerable
{
	private const float PostHalf = 0.5f;

	[Header("크기")]
	[Tooltip("시작 기둥 중심에서 끝 기둥 중심까지의 거리(유닛). 바꾸면 기둥과 빔이 바로 맞춰진다.")]
	[SerializeField, Min(2f)] private float length = 4f;

	[Tooltip("죽는 영역의 두께(유닛). 빔 그림의 굵기와는 별개다.")]
	[SerializeField] private float beamThickness = 0.5f;

	[Header("전원")]
	[Tooltip("시작할 때 켜져 있는지. PowerSwitch가 연결돼 있으면 스위치의 시작 상태가 덮어쓴다.")]
	[SerializeField] private bool startPowered = true;

	[Header("막는 물체")]
	[Tooltip("빔을 막는 물체의 태그(상자). 이 태그가 아니어도 단단한 색 사물(회색 벽, 색 발판)은 항상 막는다.")]
	[SerializeField] private string blockerTag = "Cube";
	[SerializeField] private LayerMask blockerMask = ~0;

	[Header("부품")]
	[SerializeField] private SpriteRenderer startPost;
	[SerializeField] private SpriteRenderer endPost;
	[SerializeField] private SpriteRenderer beam;
	[SerializeField] private SpriteRenderer flare;
	[SerializeField] private ParticleSystem sparks;
	[Tooltip("빛 번짐용 Light2D(선택). 전원과 빔 길이를 따라간다.")]
	[SerializeField] private Behaviour glow;
	[SerializeField] private AudioSource loopSource;

	[Header("스프라이트")]
	[SerializeField] private Sprite[] beamFrames;
	[SerializeField] private Sprite[] postOnFrames;
	[SerializeField] private Sprite postOff;
	[SerializeField] private Sprite[] flareFrames;

	[Header("소리")]
	[Tooltip("플레이어가 전기에 닿아 죽을 때 한 번 재생.")]
	[SerializeField] private AudioClip zapSfx;
	[Tooltip("상자가 전기를 막고 있는 동안 반복 재생(지지직).")]
	[SerializeField] private AudioClip blockedLoopSfx;
	[SerializeField, Range(0f, 1f)] private float blockedLoopVolume = 0.6f;

	[Header("연출")]
	[Tooltip("빔 모양이 바뀌는 간격(초)의 범위. 매번 이 범위에서 무작위로 뽑아 단조롭지 않게 한다.")]
	[SerializeField] private Vector2 beamFrameInterval = new Vector2(0.05f, 0.11f);
	[SerializeField] private float postPulseInterval = 0.25f;
	[SerializeField] private float sparkRate = 28f;

	private BoxCollider2D _hazard;
	private ContactFilter2D _filter;
	private readonly Collider2D[] _hits = new Collider2D[8];

	private bool _powered;
	private bool _blocked;
	private float _beamLength;
	private float _beamTimer;
	private float _postTimer;
	private int _beamIndex;
	private int _postIndex;
	private float _lastHazardLength = -1f;

	public bool IsPowered => _powered;
	public bool IsBlocked => _blocked;
	public float Length => length;

	private float BeamStart => PostHalf;
	private float BeamEnd => length - PostHalf;

	private void Awake()
	{
		_hazard = GetComponent<BoxCollider2D>();
		_hazard.isTrigger = true;

		_filter = new ContactFilter2D();
		_filter.useTriggers = false;
		_filter.SetLayerMask(blockerMask);

		if (loopSource != null)
		{
			loopSource.playOnAwake = false;
			loopSource.loop = true;
			loopSource.spatialBlend = 0f;
		}

		if (sparks != null)
		{
			ParticleSystem.EmissionModule emission = sparks.emission;
			emission.rateOverTime = sparkRate;
		}

		_powered = startPowered;
	}

	private void Start()
	{
		// SpriteRenderer의 크기/모드는 Awake 중에 바꾸면 경고가 나므로 첫 정리는 Start에서 한다.
		// PowerSwitch가 먼저 신호를 보냈다면 _powered는 이미 그 값이다.
		ApplyLayout();
		Refresh();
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

	/// <summary>경로형(ElectricBarrierPath)이 구간 길이를 정할 때 쓴다. 에디터 미리보기에서는 바로 그림에 반영한다.</summary>
	public void SetLength(float value)
	{
		length = Mathf.Max(2f, value);
		if (!Application.isPlaying)
		{
			ApplyLayout();
		}
	}

	public void SetPowered(bool powered)
	{
		if (_powered == powered && _hazard != null)
		{
			return;
		}

		_powered = powered;
		Refresh();
	}

	private void Update()
	{
		if (!_powered)
		{
			return;
		}

		Measure();
		ApplyBeam();
		Animate(Time.deltaTime);
		UpdateLoop();
	}

	/// <summary>빔 영역 안의 상자(와 단단한 색 사물)를 찾아, 가장 가까운 것의 가까운 가장자리까지를 빔 길이로 정한다.</summary>
	private void Measure()
	{
		float start = BeamStart;
		float end = BeamEnd;
		Vector3 scale = transform.lossyScale;
		Vector2 center = transform.TransformPoint(new Vector3((start + end) * 0.5f, 0f, 0f));
		Vector2 size = new Vector2((end - start) * Mathf.Abs(scale.x), beamThickness * Mathf.Abs(scale.y));

		int count = Physics2D.OverlapBox(center, size, transform.eulerAngles.z, _filter, _hits);
		float blockX = float.MaxValue;
		for (int i = 0; i < count; i++)
		{
			Collider2D hit = _hits[i];
			if (hit == null || !IsBlocker(hit))
			{
				continue;
			}

			blockX = Mathf.Min(blockX, LocalMinX(hit.bounds));
		}

		_blocked = blockX < end - 0.001f;
		_beamLength = Mathf.Clamp(Mathf.Min(blockX, end) - start, 0f, end - start);
	}

	/// <summary>상자이거나 지금 단단한 색 사물이면 빔을 막는다.</summary>
	private bool IsBlocker(Collider2D hit)
	{
		if (hit.CompareTag(blockerTag))
		{
			return true;
		}

		ColorRestoredObject colorObject = hit.GetComponentInParent<ColorRestoredObject>();
		return colorObject != null && colorObject.IsSolid;
	}

	/// <summary>월드 바운즈의 네 모서리를 벽 로컬로 옮겨 가장 작은 X(시작 기둥에 가까운 쪽)를 구한다.</summary>
	private float LocalMinX(Bounds bounds)
	{
		Vector3 c = bounds.center;
		Vector3 e = bounds.extents;
		float z = transform.position.z;
		float min = float.MaxValue;
		for (int sx = -1; sx <= 1; sx += 2)
		{
			for (int sy = -1; sy <= 1; sy += 2)
			{
				float x = transform.InverseTransformPoint(new Vector3(c.x + sx * e.x, c.y + sy * e.y, z)).x;
				if (x < min)
				{
					min = x;
				}
			}
		}

		return min;
	}

	private void ApplyBeam()
	{
		bool hasBeam = _beamLength > 0.02f;
		float centerX = BeamStart + _beamLength * 0.5f;

		if (beam != null)
		{
			beam.enabled = hasBeam;
			if (hasBeam)
			{
				beam.size = new Vector2(_beamLength, 1f);
				beam.transform.localPosition = new Vector3(centerX, 0f, 0f);
			}
		}

		// 죽는 영역은 그려진 빔과 같은 구간. 값이 바뀔 때만 건드려 물리 갱신을 줄인다.
		if (_hazard != null)
		{
			if (_hazard.enabled != hasBeam)
			{
				_hazard.enabled = hasBeam;
			}

			if (hasBeam && Mathf.Abs(_beamLength - _lastHazardLength) > 0.001f)
			{
				_hazard.offset = new Vector2(centerX, 0f);
				_hazard.size = new Vector2(_beamLength, beamThickness);
				_lastHazardLength = _beamLength;
			}
		}

		if (glow != null)
		{
			glow.enabled = hasBeam;
			glow.transform.localPosition = new Vector3(centerX, 0f, 0f);
		}

		Vector3 cutPoint = new Vector3(BeamStart + _beamLength, 0f, 0f);
		if (flare != null)
		{
			flare.enabled = _blocked;
			flare.transform.localPosition = cutPoint;
		}

		if (sparks != null)
		{
			sparks.transform.localPosition = cutPoint;
			if (_blocked && !sparks.isPlaying)
			{
				sparks.Play();
			}
			else if (!_blocked && sparks.isPlaying)
			{
				sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}
	}

	private void Animate(float deltaTime)
	{
		_beamTimer -= deltaTime;
		if (_beamTimer <= 0f)
		{
			_beamTimer = Random.Range(beamFrameInterval.x, beamFrameInterval.y);
			NextBeamLook();
		}

		_postTimer -= deltaTime;
		if (_postTimer <= 0f)
		{
			_postTimer = postPulseInterval;
			if (postOnFrames != null && postOnFrames.Length > 0)
			{
				_postIndex = (_postIndex + 1) % postOnFrames.Length;
				SetPostSprite(postOnFrames[_postIndex]);
			}
		}
	}

	/// <summary>빔 모양을 매번 다른 프레임과 뒤집기 조합으로 바꿔 같은 그림이 반복돼 보이지 않게 한다.</summary>
	private void NextBeamLook()
	{
		if (beam != null && beamFrames != null && beamFrames.Length > 0)
		{
			_beamIndex = NextIndex(_beamIndex, beamFrames.Length);
			beam.sprite = beamFrames[_beamIndex];
			beam.flipX = Random.value < 0.5f;
			beam.flipY = Random.value < 0.5f;
		}

		if (flare != null && flare.enabled && flareFrames != null && flareFrames.Length > 0)
		{
			flare.sprite = flareFrames[Random.Range(0, flareFrames.Length)];
			flare.flipX = Random.value < 0.5f;
			flare.flipY = Random.value < 0.5f;
		}
	}

	private static int NextIndex(int current, int count)
	{
		if (count <= 1)
		{
			return 0;
		}

		int next = Random.Range(0, count - 1);
		return next >= current ? next + 1 : next;
	}

	private void SetPostSprite(Sprite sprite)
	{
		if (startPost != null)
		{
			startPost.sprite = sprite;
		}

		if (endPost != null)
		{
			endPost.sprite = sprite;
		}
	}

	private void UpdateLoop()
	{
		if (loopSource == null || blockedLoopSfx == null)
		{
			return;
		}

		if (_blocked)
		{
			float master = SfxManager.Instance != null ? SfxManager.Instance.MasterVolume : 1f;
			loopSource.volume = blockedLoopVolume * master;
			if (!loopSource.isPlaying)
			{
				loopSource.clip = blockedLoopSfx;
				loopSource.Play();
			}
		}
		else if (loopSource.isPlaying)
		{
			loopSource.Stop();
		}
	}

	/// <summary>전원이 바뀐 직후 모든 표시를 한 번에 맞춘다.</summary>
	private void Refresh()
	{
		if (_powered)
		{
			_postIndex = 0;
			if (postOnFrames != null && postOnFrames.Length > 0)
			{
				SetPostSprite(postOnFrames[0]);
			}

			_beamTimer = 0f;
			Measure();
			ApplyBeam();
			NextBeamLook();
			return;
		}

		_blocked = false;
		_beamLength = 0f;
		_lastHazardLength = -1f;
		SetPostSprite(postOff);

		if (beam != null) beam.enabled = false;
		if (flare != null) flare.enabled = false;
		if (glow != null) glow.enabled = false;
		if (_hazard != null) _hazard.enabled = false;
		if (sparks != null && sparks.isPlaying) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		if (loopSource != null && loopSource.isPlaying) loopSource.Stop();
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		TryKill(other);
	}

	private void OnTriggerStay2D(Collider2D other)
	{
		TryKill(other);
	}

	private void TryKill(Collider2D other)
	{
		if (!_powered || !other.CompareTag("Player"))
		{
			return;
		}

		PlayerKill.TryKill(other.gameObject, zapSfx);
	}

	/// <summary>기둥과 빔, 판정을 length에 맞춘다. 플레이 중이 아니면 보기용으로 빔을 전체 길이로 그린다.</summary>
	private void ApplyLayout()
	{
		length = Mathf.Max(2f, length);

		if (startPost != null)
		{
			startPost.transform.localPosition = Vector3.zero;
			startPost.flipX = false;
		}

		if (endPost != null)
		{
			endPost.transform.localPosition = new Vector3(length, 0f, 0f);
			endPost.flipX = true;
		}

		_beamLength = BeamEnd - BeamStart;
		if (!Application.isPlaying)
		{
			if (beam != null)
			{
				if (beamFrames != null && beamFrames.Length > 0)
				{
					beam.sprite = beamFrames[0];
				}

				beam.size = new Vector2(_beamLength, 1f);
				beam.transform.localPosition = new Vector3(BeamStart + _beamLength * 0.5f, 0f, 0f);
			}

			if (startPost != null && postOnFrames != null && postOnFrames.Length > 0)
			{
				SetPostSprite(postOnFrames[0]);
			}

			BoxCollider2D col = GetComponent<BoxCollider2D>();
			if (col != null)
			{
				col.isTrigger = true;
				col.offset = new Vector2(BeamStart + _beamLength * 0.5f, 0f);
				col.size = new Vector2(_beamLength, beamThickness);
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
		Gizmos.color = new Color(0.4f, 0.95f, 1f, 0.8f);
		Gizmos.matrix = transform.localToWorldMatrix;
		float len = Mathf.Max(0f, length - 2f * PostHalf);
		Gizmos.DrawWireCube(new Vector3(PostHalf + len * 0.5f, 0f, 0f), new Vector3(len, beamThickness, 0f));
	}
}
