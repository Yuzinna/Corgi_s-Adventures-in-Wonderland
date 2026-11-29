using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 레일 톱날. 레일 위를 왕복하는 회전 톱날이다. 닿으면 죽는다. 어느 챕터에나 놓을 수 있도록 모양만 팔레트로 나눈다
/// (프리팹 RailSaw_Meadow / RailSaw_Cave / RailSaw_Mountain. 동작은 모두 이 스크립트 하나).
///
/// 규칙은 전기벽과 같다.
/// - 상자("Cube" 태그)가 레일 위 톱날 앞을 막으면 톱날이 멈춘다(걸린 상태). 상자를 치우면 다시 움직인다.
///   멈춘 톱날도 여전히 위험하다. 상자는 지나갈 길을 만들 때 쓴다.
/// - PowerSwitch로 전원을 켜고 끌 수 있다(IPowerable). 꺼지면 멈추고 어두워지며 위험하지 않다.
///
/// 레일 모양은 두 가지다.
/// - 직선(기본): 로컬 X축이 레일 방향이다. 톱날 중심은 로컬 0(시작)과 로컬 length(끝) 사이를 왕복한다.
///   세로 레일은 오브젝트를 90도 돌리면 된다. 레일은 양끝으로 톱날 반지름(0.75칸 x bladeScale)씩 더 그려진다.
/// - 경로(ㄱ자, ㅁ자 등): points에 꼭짓점을 2개 이상 적으면 그 점들을 잇는 레일을 따라 움직인다(length는 무시).
///   열린 경로는 끝에서 잠깐 멈췄다가 되돌아오고, closed를 켜면 마지막 점이 첫 점과 이어져 멈추지 않고 계속 돈다.
///   직각(수평/수직) 모서리에는 모서리 레일 그림이 붙는다. 한 구간은 1칸 이상으로 둔다. 씬에서 점을 끌어 옮길 수 있다.
///   경로 레일 그림은 실행 중과 에디터 미리보기에서 자동으로 만들어지는 자식(PathVisuals)이며 씬에는 저장되지 않는다.
///
/// 크기는 오브젝트 스케일이 아니라 bladeScale로 바꾼다(그림, 죽는 반경, 상자 감지 반경, 레일 끝 여유가 함께 커지고 레일 굵기는 그대로).
/// 동굴과 분홍 산맥 톱날은 2(지름 3칸)다: 죽는 범위 꼭대기가 레일을 놓은 면에서 2.74칸이라 코기의 점프 정점(점프력 12에서 약 2.33칸)보다 높아
/// 같은 면에서는 점프로 넘을 수 없고, 면에 판 1칸 홈에 숨어 지나 보낸다. 칼날 중심은 면에서 1.5칸 떨어진 곳에 둔다.
/// 1(초원 가시 열매)은 지름 1.5칸이라 점프로 넘는다. 오브젝트 스케일은 1을 권장한다.
/// 스프라이트는 Tools/sprite_gen/make_rail_saw.py가 만든다. 프리팹은 메뉴 Corgi/Setup Rail Saw로 만든다.
/// </summary>
[ExecuteAlways]
public class RailSaw : MonoBehaviour, IPowerable
{
	private const float BaseBladeRadius = 0.75f;   // 배율 1일 때 그림 반지름. 레일이 양끝으로 이만큼 더 그려진다.
	private const float CapInset = 0.125f;         // 끝 막이는 그림 가장자리에서 이만큼 안쪽에 놓는다.
	private const string VisualsName = "PathVisuals";

	[Header("움직임")]
	[Tooltip("직선 레일에서 톱날 중심이 오가는 거리(유닛). 바꾸면 레일과 끝 막이가 바로 맞춰진다. 경로(Points)를 쓰면 무시된다.")]
	[SerializeField, Min(0.5f)] private float length = 4f;

	[Tooltip("이동 속도(유닛/초).")]
	[SerializeField, Min(0.1f)] private float speed = 3f;

	[Tooltip("레일 끝에서 멈추는 시간(초). 닫힌 경로(ㅁ자)에서는 쓰지 않는다.")]
	[SerializeField, Min(0f)] private float endPause = 0.4f;

	[Tooltip("시작 위치(0은 시작 끝, 1은 반대 끝). 여러 개를 놓을 때 엇갈리게 하는 데 쓴다. 경로에서는 전체 길이에 대한 비율이다.")]
	[SerializeField, Range(0f, 1f)] private float startPhase = 0f;

	[Tooltip("처음 움직이는 방향. 켜면 끝에서 시작 쪽으로 간다.")]
	[SerializeField] private bool startReversed;

	[Header("경로 (ㄱ자, ㅁ자 레일)")]
	[Tooltip("레일이 지나는 꼭짓점(이 오브젝트 기준 좌표, 유닛). 2개 이상이면 Length 대신 이 경로를 따라 움직인다. 비워 두면 직선. 수평/수직 구간을 권장하고 한 구간은 1칸 이상으로 둔다. 씬에서 점을 끌어 옮길 수 있다(0.5칸 단위로 붙는다).")]
	[SerializeField] private List<Vector2> points = new List<Vector2>();

	[Tooltip("마지막 점을 첫 점과 이어 한 바퀴 도는 고리(ㅁ자)로 만든다. 점이 3개 이상일 때만 적용된다.")]
	[SerializeField] private bool closed;

	[Tooltip("직각 모서리 그림 4장. 순서: 왼쪽+아래(ld), 왼쪽+위(lu), 오른쪽+아래(rd), 오른쪽+위(ru). 프리팹 설정 도구가 채운다.")]
	[SerializeField] private Sprite[] cornerSprites;

	[Header("전원")]
	[Tooltip("시작할 때 켜져 있는지. PowerSwitch가 연결돼 있으면 스위치의 시작 상태가 덮어쓴다.")]
	[SerializeField] private bool startPowered = true;

	[Header("크기")]
	[Tooltip("톱날 크기 배율. 그림, 죽는 반경, 상자 감지 반경, 레일 끝 여유가 함께 커진다. 동굴과 분홍 산맥은 2(지름 3칸, 점프로 못 넘음), 초원 가시 열매는 1(지름 1.5칸, 점프로 넘음). 칼날 중심은 레일을 놓은 면에서 0.75 x 배율만큼 떨어뜨린다.")]
	[SerializeField, Min(0.5f)] private float bladeScale = 1f;

	[Header("판정")]
	[Tooltip("배율 1일 때 죽는 반경(유닛). 그림(반지름 0.75)보다 조금 작게 두어 아슬아슬하게 피할 수 있게 한다. 실제 값은 x bladeScale.")]
	[SerializeField] private float killRadius = 0.62f;

	[Tooltip("배율 1일 때 상자를 감지하는 반경(유닛). 그림 크기와 같게 둔다. 실제 값은 x bladeScale.")]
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

	// 경로. 직선도 점 2개짜리 경로로 다룬다. 닫힌 경로는 첫 점이 끝에 한 번 더 들어간다.
	private Vector2[] _path;
	private float[] _cum;       // 각 꼭짓점까지 누적 거리
	private bool _isPath;       // points로 만든 경로인지(false면 length 직선)
	private bool _closedPath;

	private float _distance;    // 경로를 따라 간 거리(0..TotalLength)
	private int _direction = 1;
	private float _pauseLeft;
	private bool _powered;
	private bool _blocked;
	private float _spinTimer;
	private int _spinFrame;
	private bool _initialized;

	public bool IsPowered => _powered;
	public bool IsBlocked => _blocked;

	/// <summary>톱날 크기 배율(bladeScale).</summary>
	public float BladeScale => bladeScale;

	/// <summary>실제 죽는 반경(로컬 유닛, 오브젝트 스케일 제외).</summary>
	public float KillRadius => killRadius * bladeScale;

	private float BlockRadius => blockRadius * bladeScale;
	private float BladeRadius => BaseBladeRadius * bladeScale;
	private float CapOffset => BladeRadius - CapInset;

	/// <summary>레일 전체 길이(유닛). 직선이면 length, 경로면 구간 길이의 합(닫힌 경로는 한 바퀴).</summary>
	public float Length
	{
		get
		{
			EnsurePath();
			return _cum[_cum.Length - 1];
		}
	}

	private int SegmentCount => _path.Length - 1;

	private void Awake()
	{
		_blockFilter = new ContactFilter2D();
		_blockFilter.useTriggers = false;
		_blockFilter.SetLayerMask(blockerMask);

		_killFilter = new ContactFilter2D();
		_killFilter.useTriggers = false;

		if (Application.isPlaying && loopSource != null)
		{
			loopSource.playOnAwake = false;
			loopSource.loop = true;
			loopSource.spatialBlend = 0f;
		}

		BuildPath();
		_powered = startPowered;
		_direction = startReversed ? -1 : 1;
		_distance = Mathf.Clamp01(startPhase) * Length;
	}

	private void OnEnable()
	{
#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			// 에디터에서는 켜질 때(씬을 열 때, 컴파일 후) 레일 그림을 다시 만든다.
			UnityEditor.EditorApplication.delayCall += RefreshInEditor;
		}
#endif
	}

	private void Start()
	{
		if (!Application.isPlaying)
		{
			return;
		}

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
		if (!Application.isPlaying || !_powered)
		{
			return;
		}

		Move(Time.deltaTime);
		PlaceBlade();
		Spin(Time.deltaTime);
		CheckKill();
		UpdateBlockedEffects();
	}

	// ───────────────────────── 경로 계산 ─────────────────────────

	private void EnsurePath()
	{
		if (_path == null || _cum == null)
		{
			BuildPath();
		}
	}

	/// <summary>points(또는 length 직선)로 꼭짓점과 누적 거리를 만든다. 겹치는 점은 건너뛴다.</summary>
	private void BuildPath()
	{
		List<Vector2> list = new List<Vector2>();
		if (points != null)
		{
			for (int i = 0; i < points.Count; i++)
			{
				if (list.Count == 0 || (points[i] - list[list.Count - 1]).sqrMagnitude > 0.0001f)
				{
					list.Add(points[i]);
				}
			}

			if (closed && list.Count >= 3 && (list[0] - list[list.Count - 1]).sqrMagnitude <= 0.0001f)
			{
				list.RemoveAt(list.Count - 1);
			}
		}

		_isPath = list.Count >= 2;
		if (!_isPath)
		{
			list.Clear();
			list.Add(Vector2.zero);
			list.Add(new Vector2(Mathf.Max(0.5f, length), 0f));
		}

		_closedPath = _isPath && closed && list.Count >= 3;
		if (_closedPath)
		{
			list.Add(list[0]);
		}

		_path = list.ToArray();
		_cum = new float[_path.Length];
		for (int i = 1; i < _path.Length; i++)
		{
			_cum[i] = _cum[i - 1] + Vector2.Distance(_path[i - 1], _path[i]);
		}
	}

	/// <summary>거리 d가 속한 구간. 꼭짓점 위에서는 진행 방향 쪽 구간을 돌려준다.</summary>
	private int SegmentIndex(float d, int dir)
	{
		int last = _path.Length - 2;
		if (dir > 0)
		{
			for (int i = last; i > 0; i--)
			{
				if (_cum[i] <= d)
				{
					return i;
				}
			}

			return 0;
		}

		for (int i = 0; i < last; i++)
		{
			if (_cum[i + 1] >= d)
			{
				return i;
			}
		}

		return last;
	}

	private Vector2 PointAt(float d, int seg)
	{
		float span = _cum[seg + 1] - _cum[seg];
		float t = span > 0.0001f ? (d - _cum[seg]) / span : 0f;
		return Vector2.LerpUnclamped(_path[seg], _path[seg + 1], t);
	}

	private Vector2 TangentOf(int seg)
	{
		return (_path[seg + 1] - _path[seg]).normalized;
	}

	// ───────────────────────── 움직임 ─────────────────────────

	private void Move(float deltaTime)
	{
		_blocked = false;

		if (_pauseLeft > 0f)
		{
			_pauseLeft -= deltaTime;
			return;
		}

		float total = Length;
		float remaining = speed * deltaTime;

		// 한 프레임에 꼭짓점을 넘을 수 있으므로 구간 단위로 나눠서 간다(상자 검사도 구간 방향으로 한다).
		for (int guard = 0; guard < 8 && remaining > 0.00001f; guard++)
		{
			if (_closedPath)
			{
				if (_direction > 0 && _distance >= total)
				{
					_distance = 0f;
				}
				else if (_direction < 0 && _distance <= 0f)
				{
					_distance = total;
				}
			}

			int seg = SegmentIndex(_distance, _direction);
			float segEnd = _direction > 0 ? _cum[seg + 1] : _cum[seg];
			float toEnd = Mathf.Abs(segEnd - _distance);
			float step = Mathf.Min(remaining, toEnd);

			float allowed = AllowedStep(step, seg);
			_distance += _direction * allowed;
			remaining -= allowed;
			if (allowed < step - 0.0001f)
			{
				_blocked = true;
				return;
			}

			if (step < toEnd - 0.00001f)
			{
				return;
			}

			// 꼭짓점에 닿았다.
			_distance = segEnd;
			if (!_closedPath)
			{
				if (_direction > 0 && seg == SegmentCount - 1)
				{
					_direction = -1;
					_pauseLeft = endPause;
					return;
				}

				if (_direction < 0 && seg == 0)
				{
					_direction = 1;
					_pauseLeft = endPause;
					return;
				}
			}
		}
	}

	/// <summary>이동 방향 앞에 상자가 있으면 닿기 직전까지만 갈 수 있다.</summary>
	private float AllowedStep(float step, int seg)
	{
		if (step <= 0f)
		{
			return 0f;
		}

		Vector2 origin = transform.TransformPoint(PointAt(_distance, seg));
		Vector2 direction = transform.TransformDirection(TangentOf(seg)) * _direction;

		int count = Physics2D.CircleCast(origin, BlockRadius, direction, _blockFilter, _castHits, step + 0.02f);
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
		if (blade == null)
		{
			return;
		}

		EnsurePath();
		int seg = SegmentIndex(_distance, _direction);
		blade.transform.localPosition = PointAt(_distance, seg);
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

		int count = Physics2D.OverlapCircle(blade.transform.position, KillRadius * Mathf.Abs(transform.lossyScale.x), _killFilter, _overlaps);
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
		PlayerKill.TryKill(other.gameObject);
	}

	/// <summary>걸려 있는 동안만 접촉점에 불꽃과 소리를 낸다.</summary>
	private void UpdateBlockedEffects()
	{
		if (sparks != null && blade != null)
		{
			// 이동 방향 쪽 가장자리가 상자에 닿는 지점.
			int seg = SegmentIndex(_distance, _direction);
			Vector3 moveDirection = transform.TransformDirection(TangentOf(seg)) * _direction;
			Vector3 contact = blade.transform.position + moveDirection * BlockRadius;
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

	// ───────────────────────── 레일 그림 ─────────────────────────

	/// <summary>레일, 끝 막이, 톱날 위치를 모양(직선 또는 경로)에 맞춘다.</summary>
	private void ApplyLayout()
	{
		length = Mathf.Max(0.5f, length);
		BuildPath();
		ApplyBladeScale();

		if (_isPath)
		{
			SetStraightPartsVisible(false);
			BuildPathVisuals();
		}
		else
		{
			ClearPathVisuals();
			SetStraightPartsVisible(true);
			ApplyStraightLayout();
		}

		if (!Application.isPlaying)
		{
			_direction = startReversed ? -1 : 1;
			_distance = Mathf.Clamp01(startPhase) * Length;
			PlaceBlade();
			if (blade != null && bladeFrames != null && bladeFrames.Length > 0)
			{
				blade.sprite = bladeFrames[0];
			}
		}
	}

	/// <summary>톱날 그림을 배율에 맞춘다. 같은 값이면 건드리지 않는다(에디터에서 씬이 괜히 수정됨으로 바뀌지 않게).</summary>
	private void ApplyBladeScale()
	{
		if (blade == null)
		{
			return;
		}

		Vector3 scale = new Vector3(bladeScale, bladeScale, 1f);
		if (blade.transform.localScale != scale)
		{
			blade.transform.localScale = scale;
		}
	}

	private void SetStraightPartsVisible(bool visible)
	{
		if (rail != null && rail.enabled != visible) rail.enabled = visible;
		if (capStart != null && capStart.enabled != visible) capStart.enabled = visible;
		if (capEnd != null && capEnd.enabled != visible) capEnd.enabled = visible;
	}

	private void ApplyStraightLayout()
	{
		if (rail != null)
		{
			rail.drawMode = SpriteDrawMode.Tiled;
			rail.tileMode = SpriteTileMode.Continuous;
			rail.size = new Vector2(length + 2f * BladeRadius, 1f);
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
	}

	private void ClearPathVisuals()
	{
		for (int i = transform.childCount - 1; i >= 0; i--)
		{
			Transform child = transform.GetChild(i);
			if (child.name != VisualsName)
			{
				continue;
			}

			child.gameObject.SetActive(false);
			if (Application.isPlaying)
			{
				Destroy(child.gameObject);
			}
			else
			{
				DestroyImmediate(child.gameObject);
			}
		}
	}

	/// <summary>경로의 구간마다 레일을, 직각 꼭짓점마다 모서리를, 열린 끝마다 막이를 자식으로 만든다.</summary>
	private void BuildPathVisuals()
	{
		ClearPathVisuals();
		if (rail == null || rail.sprite == null)
		{
			return;
		}

		Transform root = NewVisual(VisualsName, transform).transform;
		int segments = SegmentCount;
		bool haveCorners = cornerSprites != null && cornerSprites.Length >= 4;

		for (int i = 0; i < segments; i++)
		{
			Vector2 a = _path[i];
			Vector2 b = _path[i + 1];
			Vector2 u = (b - a).normalized;

			float trimStart = 0f;
			float trimEnd = 0f;
			if (!_closedPath && i == 0)
			{
				trimStart = -BladeRadius;
			}
			else if (haveCorners && CornerIndex(i, out _) >= 0)
			{
				trimStart = 0.5f;
			}

			if (!_closedPath && i == segments - 1)
			{
				trimEnd = -BladeRadius;
			}
			else if (haveCorners && CornerIndex(i + 1, out _) >= 0)
			{
				trimEnd = 0.5f;
			}

			float span = Vector2.Distance(a, b) - trimStart - trimEnd;
			if (span <= 0.01f)
			{
				continue;
			}

			Vector2 from = a + u * trimStart;
			Vector2 to = b - u * trimEnd;
			SpriteRenderer piece = NewSprite("Rail" + i, root, rail.sprite, rail, 0);
			piece.drawMode = SpriteDrawMode.Tiled;
			piece.tileMode = SpriteTileMode.Continuous;
			piece.size = new Vector2(span, 1f);
			piece.transform.localPosition = (from + to) * 0.5f;
			piece.transform.localRotation = Quaternion.Euler(0f, 0f, UprightAngle(u));
		}

		if (haveCorners)
		{
			int first = _closedPath ? 0 : 1;
			for (int v = first; v < segments; v++)
			{
				int index = CornerIndex(v, out Vector2 position);
				if (index < 0 || cornerSprites[index] == null)
				{
					continue;
				}

				SpriteRenderer corner = NewSprite("Corner" + v, root, cornerSprites[index], rail, 0);
				corner.transform.localPosition = position;
			}
		}

		if (!_closedPath && capStart != null && capStart.sprite != null)
		{
			Vector2 outward = (_path[0] - _path[1]).normalized;
			PlaceCap(root, "CapStart", _path[0], outward);
			outward = (_path[segments] - _path[segments - 1]).normalized;
			PlaceCap(root, "CapEnd", _path[segments], outward);
		}
	}

	private void PlaceCap(Transform root, string name, Vector2 end, Vector2 outward)
	{
		SpriteRenderer cap = NewSprite(name, root, capStart.sprite, capStart, 1);
		float angle = UprightAngle(outward);
		Vector2 axis = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
		cap.flipX = Vector2.Dot(outward, axis) < 0f;
		cap.transform.localPosition = end + outward * CapOffset;
		cap.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
	}

	/// <summary>
	/// 꼭짓점 v가 직각 모서리면 모서리 스프라이트 번호(ld, lu, rd, ru 순서 0..3)를, 아니면 -1을 돌려준다.
	/// 수평/수직 구간이 직각으로 만날 때만 모서리로 친다(그림의 빛이 항상 왼쪽 위에서 오므로 그림을 돌리지 않고 4장 중에 고른다).
	/// </summary>
	private int CornerIndex(int v, out Vector2 position)
	{
		position = Vector2.zero;
		int segments = SegmentCount;
		if (_closedPath)
		{
			v %= segments;
		}
		else if (v < 1 || v > segments - 1)
		{
			return -1;
		}

		Vector2 previous = v > 0 ? _path[v - 1] : _path[segments - 1];
		position = _path[v];
		Vector2 toPrevious = (previous - position).normalized;
		Vector2 toNext = (_path[v + 1] - position).normalized;
		if (Mathf.Abs(Vector2.Dot(toPrevious, toNext)) > 0.01f)
		{
			return -1;
		}

		Vector2 horizontal;
		Vector2 vertical;
		if (Mathf.Abs(toPrevious.x) > 0.99f && Mathf.Abs(toNext.y) > 0.99f)
		{
			horizontal = toPrevious;
			vertical = toNext;
		}
		else if (Mathf.Abs(toNext.x) > 0.99f && Mathf.Abs(toPrevious.y) > 0.99f)
		{
			horizontal = toNext;
			vertical = toPrevious;
		}
		else
		{
			return -1;
		}

		return (horizontal.x > 0f ? 2 : 0) + (vertical.y > 0f ? 1 : 0);
	}

	/// <summary>레일은 좌우 대칭이므로 방향을 뒤집어도 같다. 빛이 항상 위쪽/왼쪽에서 오도록 각도를 -90 초과 90 이하로 맞춘다.</summary>
	private static float UprightAngle(Vector2 direction)
	{
		float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
		if (angle > 90.01f)
		{
			angle -= 180f;
		}
		else if (angle <= -89.99f)
		{
			angle += 180f;
		}

		return angle;
	}

	private static GameObject NewVisual(string name, Transform parent)
	{
		GameObject go = new GameObject(name);
		if (!Application.isPlaying)
		{
			// 에디터 미리보기용 자식은 씬/프리팹에 저장하지 않고 계층 창에서도 숨긴다.
			go.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
		}

		go.transform.SetParent(parent, false);
		return go;
	}

	private static SpriteRenderer NewSprite(string name, Transform parent, Sprite sprite, SpriteRenderer style, int order)
	{
		GameObject go = NewVisual(name, parent);
		SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
		renderer.sprite = sprite;
		renderer.sharedMaterial = style.sharedMaterial;
		renderer.sortingLayerID = style.sortingLayerID;
		renderer.sortingOrder = order;
		return renderer;
	}

#if UNITY_EDITOR
	private void RefreshInEditor()
	{
		if (this != null && !Application.isPlaying && isActiveAndEnabled)
		{
			ApplyLayout();
		}
	}
#endif

	private void OnValidate()
	{
#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			_path = null;
			// OnValidate 안에서는 SpriteRenderer를 바꿀 수 없으므로 한 박자 늦춰 적용한다.
			UnityEditor.EditorApplication.delayCall += RefreshInEditor;
		}
#endif
	}

	private void OnDrawGizmos()
	{
		EnsurePath();
		Gizmos.color = new Color(1f, 0.5f, 0.3f, 0.9f);
		for (int i = 0; i < _path.Length; i++)
		{
			Vector3 world = transform.TransformPoint(_path[i]);
			if (i > 0)
			{
				Gizmos.DrawLine(transform.TransformPoint(_path[i - 1]), world);
			}

			Gizmos.DrawWireSphere(world, KillRadius);
		}
	}
}
