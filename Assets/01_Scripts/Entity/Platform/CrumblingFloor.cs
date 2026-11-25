using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 균열 바닥. 코기가 위에 올라서면 시간차를 두고 무너지는 발판이다(동굴 시작 부분의 함정 등).
///
/// 흐름(시간 계산은 <see cref="CrumbleCycle"/>): 멀쩡함 → 밟힘 → 균열 진행(crumbleDelay초, 그림이 3단계로 갈라지고 떨린다)
/// → 무너짐(콜라이더가 꺼지고 조각이 떨어진다) → (복구 옵션) respawnSeconds 뒤 다시 생김.
/// - 위에 올라선 것만 센다(중력 방향 기준: 중력이 반전돼 천장에 서 있으면 그것도 올라선 것). 아래에서 머리를 부딪치거나 옆면에 닿는 것은 무시한다.
/// - 균열이 진행되는 동안은 아직 딛고 설 수 있다. 밟던 것이 내려가도 계속 진행한다(cancelIfLeft를 켜면 취소).
/// - 방에 다시 들어오거나 죽으면 씬이 다시 열리므로 처음 상태로 돌아간다(PersistentId를 쓰지 않는다).
/// - 시간은 Time.deltaTime이라 일시정지와 대화창에서 멈춘다.
///
/// 사용법: 프리팹(Puzzle/CrumblingFloor)을 놓고 Width(칸 수)를 정한다. 루트가 그림의 중심이라 홀수 폭이면 칸 중심(x.5),
/// 짝수 폭이면 칸 경계에 놓으면 격자에 맞는다. 윗면이 옆의 바닥 타일과 같은 높이가 되도록 y도 격자에 맞춘다.
/// 아래가 뚫려 있으면 코기가 떨어진다: 그 아래에 낮은 길이나 킬 타일을 둘지는 방에서 정한다
/// (아무것도 없으면 RoomBoundsGuard가 방 경계 밖에서 약 2초 뒤 입구 부활시킨다).
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class CrumblingFloor : MonoBehaviour
{
	[Header("모양")]
	[Tooltip("가로 칸 수. 그림(16x16)을 이어 붙이고 콜라이더 길이를 같게 맞춘다.")]
	[Min(1)]
	[SerializeField] private int width = 3;

	[Tooltip("바닥 그림. Tiled 모드로 width만큼 늘어난다.")]
	[SerializeField] private SpriteRenderer visual;

	[Tooltip("균열 단계별 그림(0 평소, 1 갈라짐, 2 곧 무너짐). 균열이 진행되는 동안 순서대로 바뀐다.")]
	[SerializeField] private Sprite[] crackFrames;

	[Tooltip("무너질 때 떨어지는 조각 그림(여러 종류 중 무작위).")]
	[SerializeField] private Sprite[] chunkSprites;

	[Header("붕괴")]
	[Tooltip("밟은 뒤 무너질 때까지의 시간(초). 이 동안은 아직 딛고 설 수 있다. 코기는 달리면 초당 5칸을 가므로, 폭 3칸을 멈추지 않고 건너면 약 0.65초가 걸린다: 0.5초면 달리는 코기도 붙잡고, 0.7초 이상이면 달려서 건널 수 있다.")]
	[Min(0.05f)]
	[SerializeField] private float crumbleDelay = 0.5f;

	[Tooltip("켜면 밟던 것이 내려가는 순간 균열이 멈추고 처음으로 돌아간다. 끄면(기본) 한 번 밟히면 무조건 무너진다.")]
	[SerializeField] private bool cancelIfLeft = false;

	[Tooltip("상자(GravityObjectLogic)가 올라서도 무너지게 할지. 기본은 코기만.")]
	[SerializeField] private bool triggerByCube = false;

	[Tooltip("무너진 뒤 다시 생길 때까지의 시간(초). 0이면 방을 다시 열 때까지 무너진 채로 있다. 다시 생길 자리에 코기나 상자가 있으면 비킬 때까지 기다린다.")]
	[Min(0f)]
	[SerializeField] private float respawnSeconds = 0f;

	[Header("연출")]
	[Tooltip("균열이 진행되는 동안 그림이 떨리는 세기(유닛). 점점 커진다. 1/16 단위로 끊어 도트가 번지지 않는다.")]
	[SerializeField] private float shakeAmount = 0.0625f;

	[Tooltip("균열이 시작될 때 나는 소리(낮은 울림).")]
	[SerializeField] private AudioClip crackSfx;

	[Tooltip("무너질 때 나는 소리.")]
	[SerializeField] private AudioClip collapseSfx;

	[Range(0f, 1f)]
	[SerializeField] private float sfxVolume = 0.8f;

	[Tooltip("먼지 파티클(자식). 균열이 시작될 때와 무너질 때 재생한다.")]
	[SerializeField] private ParticleSystem dust;

	[Tooltip("무너질 때 카메라를 살짝 흔든다(Cinemachine Impulse). 비워 두면 흔들지 않는다.")]
	[SerializeField] private CinemachineImpulseSource impulse;

	[Range(0f, 2f)]
	[SerializeField] private float impulseForce = 0.3f;

	/// <summary>올라선 것으로 칠 높이 여유(유닛). 코기 발이 바닥 윗면에서 이만큼 위로 떠 있어도 올라선 것이다.</summary>
	private const float StandTolerance = 0.2f;

	/// <summary>밟는 것이 마지막으로 확인된 뒤 이 시간(초)이 지나면 내려갔다고 본다(cancelIfLeft용).</summary>
	private const float LeaveGrace = 0.15f;

	private const float ChunkFallAcceleration = 28f;
	private const float ChunkLife = 0.9f;
	private const float RespawnFadeSeconds = 0.25f;

	private sealed class Chunk
	{
		public Transform transform;
		public SpriteRenderer renderer;
		public Vector2 velocity;
		public float age;
	}

	private readonly List<Chunk> _chunks = new List<Chunk>();
	private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
	private CrumbleCycle _cycle;
	private BoxCollider2D _box;
	private Vector3 _visualBasePosition;
	private Color _visualBaseColor = Color.white;
	private int _shownStage = -1;
	private float _lastRiderTime = float.NegativeInfinity;
	private float _respawnFade = 1f;
	private int _gravitySign = 1;

	/// <summary>지금 단계(시험과 디버깅용).</summary>
	public CrumblePhase Phase => _cycle != null ? _cycle.Phase : CrumblePhase.Intact;

	/// <summary>균열 진행률 0~1(시험과 디버깅용).</summary>
	public float Progress => _cycle != null ? _cycle.Progress : 0f;

	public int Width => width;

	private void Reset()
	{
		_box = GetComponent<BoxCollider2D>();
		if (visual == null)
		{
			visual = GetComponentInChildren<SpriteRenderer>();
		}

		ScheduleLayout();
	}

	private void OnValidate()
	{
		width = Mathf.Max(1, width);
		crumbleDelay = Mathf.Max(0.05f, crumbleDelay);
		respawnSeconds = Mathf.Max(0f, respawnSeconds);
		ScheduleLayout();
	}

	/// <summary>
	/// 에디터에서 값을 바꿨을 때 폭을 다시 맞춘다. 타일 그림의 크기를 바꾸면 Unity가 메시지를 보내는데
	/// OnValidate 중에는 보낼 수 없어서 한 박자 늦춰서 한다(ElectricBarrier, RailSaw와 같은 방식).
	/// </summary>
	private void ScheduleLayout()
	{
#if UNITY_EDITOR
		UnityEditor.EditorApplication.delayCall += () =>
		{
			if (this != null)
			{
				ApplyLayout();
			}
		};
#endif
	}

	private void Awake()
	{
		_box = GetComponent<BoxCollider2D>();
		_cycle = new CrumbleCycle(crumbleDelay, respawnSeconds);
		_cycle.OnCollapsed += HandleCollapsed;

		if (visual != null)
		{
			_visualBasePosition = visual.transform.localPosition;
			_visualBaseColor = visual.color;
		}

		ApplyLayout();
		ShowStage(0);
	}

	private void OnDestroy()
	{
		if (_cycle != null)
		{
			_cycle.OnCollapsed -= HandleCollapsed;
		}

		ClearChunks();
	}

	private void OnDisable()
	{
		ClearChunks();
	}

	// ------------------------------------------------------------------ 접촉

	private void OnCollisionEnter2D(Collision2D collision)
	{
		HandleContact(collision);
	}

	private void OnCollisionStay2D(Collision2D collision)
	{
		HandleContact(collision);
	}

	/// <summary>스크립트나 UnityEvent로 직접 붕괴를 시작한다(밟지 않아도). 이미 시작됐으면 아무 일도 없다.</summary>
	public void StartCrumbling()
	{
		if (_cycle != null && _cycle.Trigger())
		{
			OnCrackStarted();
		}
	}

	private void HandleContact(Collision2D collision)
	{
		if (_cycle == null || _cycle.Phase == CrumblePhase.Collapsed)
		{
			return;
		}

		Collider2D other = collision.collider;
		if (other == null)
		{
			return;
		}

		bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<PlayerLogic>() != null;
		bool isCube = !isPlayer && triggerByCube && other.GetComponentInParent<GravityObjectLogic>() != null;
		if (!isPlayer && !isCube)
		{
			return;
		}

		if (!IsStandingOnTop(collision, other))
		{
			return;
		}

		_lastRiderTime = Time.time;
		if (_cycle.Trigger())
		{
			OnCrackStarted();
		}
	}

	/// <summary>
	/// 접촉이 "위에 서 있는" 것인지. 접촉 법선의 부호를 믿지 않고, 세로 방향 접촉인지(|normal.y| ≥ 0.5)와
	/// 올라선 쪽 면의 위치(중력 방향 기준으로 상대의 발이 바닥 윗면 근처 이상에 있는지)를 함께 본다.
	/// 그래서 아래에서 점프로 부딪친 것, 옆면에 닿은 것, 옆 타일에서 비비는 것은 걸러진다.
	/// </summary>
	private bool IsStandingOnTop(Collision2D collision, Collider2D other)
	{
		bool vertical = false;
		for (int i = 0; i < collision.contactCount; i++)
		{
			if (Mathf.Abs(collision.GetContact(i).normal.y) >= 0.5f)
			{
				vertical = true;
				break;
			}
		}

		if (!vertical)
		{
			return false;
		}

		Bounds mine = _box.bounds;
		Bounds theirs = other.bounds;

		// 가로로 실제로 겹쳐 있어야 한다(모서리를 스치기만 한 것은 제외).
		float overlapX = Mathf.Min(mine.max.x, theirs.max.x) - Mathf.Max(mine.min.x, theirs.min.x);
		if (overlapX < 0.05f)
		{
			return false;
		}

		bool inverse = CurrentGravitySign() < 0;
		return inverse
			? theirs.max.y <= mine.min.y + StandTolerance
			: theirs.min.y >= mine.max.y - StandTolerance;
	}

	private static int CurrentGravitySign()
	{
		GravityManager manager = GravityManager.Instance;
		return manager != null && manager.CurrentDirection == eGravityDirection.Inverse ? -1 : 1;
	}

	// ------------------------------------------------------------------ 진행

	private void Update()
	{
		if (_cycle == null)
		{
			return;
		}

		float dt = Time.deltaTime;
		_cycle.Tick(dt);

		switch (_cycle.Phase)
		{
			case CrumblePhase.Cracking:
				if (cancelIfLeft && Time.time - _lastRiderTime > LeaveGrace && _cycle.Cancel())
				{
					ShowStage(0);
					ApplyShake(0f);
				}
				else
				{
					ShowStage(_cycle.Stage(StageCount));
					ApplyShake(_cycle.Progress);
				}

				break;

			case CrumblePhase.Collapsed:
				TryRespawn();
				break;
		}

		if (_respawnFade < 1f)
		{
			_respawnFade = Mathf.Min(1f, _respawnFade + dt / RespawnFadeSeconds);
			SetVisualAlpha(_respawnFade);
		}

		UpdateChunks(dt);
	}

	private int StageCount => crackFrames != null && crackFrames.Length > 0 ? crackFrames.Length : 1;

	private void OnCrackStarted()
	{
		_gravitySign = CurrentGravitySign();
		PlaySfx(crackSfx);
		PlayDust();
	}

	private void HandleCollapsed()
	{
		_gravitySign = CurrentGravitySign();

		if (_box != null)
		{
			_box.enabled = false;
		}

		if (visual != null)
		{
			visual.enabled = false;
			visual.transform.localPosition = _visualBasePosition;
		}

		SpawnChunks();
		PlayDust();
		PlaySfx(collapseSfx);

		if (impulse != null && impulseForce > 0f)
		{
			impulse.GenerateImpulse(impulseForce);
		}
	}

	/// <summary>복구 시간이 지났으면 다시 생긴다. 코기나 상자가 겹쳐 있으면 비킬 때까지 기다린다(끼임 방지).</summary>
	private void TryRespawn()
	{
		if (!_cycle.RespawnReady || _box == null || IsOccupied())
		{
			return;
		}

		if (!_cycle.Respawn())
		{
			return;
		}

		_box.enabled = true;
		_shownStage = -1;
		ShowStage(0);
		if (visual != null)
		{
			visual.enabled = true;
		}

		_respawnFade = 0f;
		SetVisualAlpha(0f);
	}

	/// <summary>
	/// 콜라이더가 있던 자리에 움직이는 물체(코기, 상자)가 겹쳐 있는지.
	/// 꺼진 콜라이더의 bounds는 빈 값이라서(Unity 규칙) 위치와 크기를 직접 계산한다.
	/// </summary>
	private bool IsOccupied()
	{
		Vector2 center = transform.TransformPoint(_box.offset);
		Vector3 scale = transform.lossyScale;
		// 닿기만 한 옆 타일이 잡히지 않도록 아주 조금 줄인다(어차피 움직이는 물체만 센다).
		Vector2 size = new Vector2(_box.size.x * Mathf.Abs(scale.x) - 0.04f, _box.size.y * Mathf.Abs(scale.y) - 0.04f);
		ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
		int count = Physics2D.OverlapBox(center, size, transform.eulerAngles.z, filter, _overlapBuffer);
		for (int i = 0; i < count; i++)
		{
			Rigidbody2D body = _overlapBuffer[i].attachedRigidbody;
			if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
			{
				return true;
			}
		}

		return false;
	}

	// ------------------------------------------------------------------ 그림

	private void ShowStage(int stage)
	{
		if (visual == null || crackFrames == null || crackFrames.Length == 0)
		{
			return;
		}

		stage = Mathf.Clamp(stage, 0, crackFrames.Length - 1);
		if (stage == _shownStage)
		{
			return;
		}

		_shownStage = stage;
		visual.sprite = crackFrames[stage];
	}

	/// <summary>그림만 떨게 한다(콜라이더가 붙은 루트는 움직이지 않는다). 도트가 번지지 않게 1/16 단위로 끊는다.</summary>
	private void ApplyShake(float progress)
	{
		if (visual == null)
		{
			return;
		}

		if (progress <= 0f)
		{
			visual.transform.localPosition = _visualBasePosition;
			return;
		}

		float amount = shakeAmount * (0.3f + 0.7f * progress);
		float t = Time.time;
		float x = Mathf.Sin(t * 70f) * amount;
		float y = Mathf.Sin(t * 91f + 1f) * amount * 0.5f;
		visual.transform.localPosition = _visualBasePosition + new Vector3(Snap(x), Snap(y), 0f);
	}

	private static float Snap(float value)
	{
		return Mathf.Round(value * 16f) / 16f;
	}

	private void SetVisualAlpha(float alpha)
	{
		if (visual == null)
		{
			return;
		}

		Color color = _visualBaseColor;
		color.a = _visualBaseColor.a * alpha;
		visual.color = color;
	}

	/// <summary>폭(칸 수)에 맞춰 그림과 콜라이더 길이를 맞춘다. 콜라이더는 옆 타일과 끼지 않도록 양옆으로 아주 조금 좁게 둔다.</summary>
	private void ApplyLayout()
	{
		if (_box == null)
		{
			_box = GetComponent<BoxCollider2D>();
		}

		if (_box != null)
		{
			_box.size = new Vector2(width - 0.02f, 1f);
			_box.offset = Vector2.zero;
		}

		// 값이 같으면 건드리지 않는다(Awake 중에 타일 설정을 바꾸면 Unity가 경고한다).
		if (visual != null)
		{
			Vector2 size = new Vector2(width, 1f);
			if (visual.drawMode != SpriteDrawMode.Tiled)
			{
				visual.drawMode = SpriteDrawMode.Tiled;
			}

			if (visual.tileMode != SpriteTileMode.Continuous)
			{
				visual.tileMode = SpriteTileMode.Continuous;
			}

			if (visual.size != size)
			{
				visual.size = size;
			}
		}
	}

	// ------------------------------------------------------------------ 조각과 효과

	private void SpawnChunks()
	{
		if (chunkSprites == null || chunkSprites.Length == 0)
		{
			return;
		}

		Vector2 fall = new Vector2(0f, -_gravitySign);
		int count = Mathf.Clamp(width * 3, 3, 18);
		for (int i = 0; i < count; i++)
		{
			Sprite sprite = chunkSprites[Random.Range(0, chunkSprites.Length)];
			if (sprite == null)
			{
				continue;
			}

			GameObject go = new GameObject("Chunk");
			go.transform.SetParent(transform, false);

			float x = Random.Range(-width * 0.5f + 0.2f, width * 0.5f - 0.2f);
			float y = Random.Range(-0.35f, 0.35f);
			go.transform.localPosition = new Vector3(x, y, 0f);

			SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
			renderer.sprite = sprite;
			renderer.flipX = Random.value < 0.5f;
			renderer.flipY = Random.value < 0.5f;
			if (visual != null)
			{
				renderer.sharedMaterial = visual.sharedMaterial;
				renderer.sortingLayerID = visual.sortingLayerID;
				renderer.sortingOrder = visual.sortingOrder + 1;
			}

			// 처음에 조금 튀어 올랐다가(중력 반대 방향) 떨어진다.
			Vector2 velocity = new Vector2(Random.Range(-1.4f, 1.4f), -fall.y * Random.Range(0.4f, 2.2f));
			_chunks.Add(new Chunk { transform = go.transform, renderer = renderer, velocity = velocity });
		}
	}

	private void UpdateChunks(float dt)
	{
		if (_chunks.Count == 0 || dt <= 0f)
		{
			return;
		}

		Vector2 fall = new Vector2(0f, -_gravitySign);
		for (int i = _chunks.Count - 1; i >= 0; i--)
		{
			Chunk chunk = _chunks[i];
			if (chunk.transform == null)
			{
				_chunks.RemoveAt(i);
				continue;
			}

			chunk.age += dt;
			if (chunk.age >= ChunkLife)
			{
				Destroy(chunk.transform.gameObject);
				_chunks.RemoveAt(i);
				continue;
			}

			chunk.velocity += fall * ChunkFallAcceleration * dt;
			chunk.transform.position += (Vector3)(chunk.velocity * dt);

			float fadeStart = ChunkLife * 0.55f;
			if (chunk.age > fadeStart)
			{
				Color color = chunk.renderer.color;
				color.a = 1f - (chunk.age - fadeStart) / (ChunkLife - fadeStart);
				chunk.renderer.color = color;
			}
		}
	}

	private void ClearChunks()
	{
		for (int i = 0; i < _chunks.Count; i++)
		{
			if (_chunks[i].transform != null)
			{
				Destroy(_chunks[i].transform.gameObject);
			}
		}

		_chunks.Clear();
	}

	private void PlayDust()
	{
		if (dust == null)
		{
			return;
		}

		// 코기가 서 있는 면(중력 방향 기준 윗면)에서 올라오게 한다.
		dust.transform.localPosition = new Vector3(0f, 0.5f * _gravitySign, 0f);
		dust.transform.localRotation = Quaternion.Euler(0f, 0f, _gravitySign < 0 ? 180f : 0f);
		dust.Play();
	}

	private void PlaySfx(AudioClip clip)
	{
		if (clip != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, sfxVolume);
		}
	}
}
