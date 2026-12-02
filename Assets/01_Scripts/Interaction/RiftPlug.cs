using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 챕터 끝의 심상의 틈. 색이 빠져나가는 틈 앞에서 E를 누르면
///   1) 대사창(approachLines)
///   2) 슬라임이 코기 어깨에서 틈으로 날아가 틈을 막는다(틈 그림이 막힌 그림으로 바뀐다)
///   3) 틈에서 지역 전체로 색의 파동이 퍼진다(WorldColorStateManager.SetDoorRestoreZone의 원을 키운다)
///   4) restoredFlagId(예: area_meadow_restored)가 켜지고 지역이 영구 컬러가 된다(RoomInfo.GreyscaleFactorFor)
///   5) 슬라임이 코기에게 돌아오고 끝 대사창(sealedLines)이 뜬다.
/// 이미 막은 뒤에는 처음부터 막힌 모양이고 E를 누르면 alreadySealedLines가 나온다.
/// 슬라임이 합류하기 전(CompanionSlimeJoined 없음)에는 막을 수 없어서 blockedLines가 대사창에 뜬다(IInteractionGate).
/// 기존 SwitchLogic(Floating 구멍, 20초 복원)과 달리 시간 제한이 없고 한 번 막으면 영구다. 기존 Last/ 맵의 구멍은 그대로 둔다.
/// 트리거 콜라이더(레이어 Interactable)가 필요하다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class RiftPlug : MonoBehaviour, IInteractable, IInteractionGate
{
	[Header("결과")]
	[Tooltip("막으면 켤 플래그. 규칙: 초원 area_meadow_restored, 동굴 area_cave_restored, 분홍 산맥 area_pinkmountain_restored. FlagIds의 값을 쓴다.")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string restoredFlagId = FlagIds.AreaMeadowRestored;

	[Header("문구")]
	[Tooltip("처음 말을 걸었을 때(막기 전). E로 한 줄씩 넘기고 닫히면 슬라임이 날아간다.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] approachLines =
	{
		"틈이다. 색이 이곳으로 빠져나가고 있다.",
		"슬라임이 코기를 올려다본다. …막을 수 있을 것 같다.",
	};

	[Tooltip("막은 직후(슬라임이 돌아온 뒤).")]
	[TextArea(1, 3)]
	[SerializeField] private string[] sealedLines =
	{
		"틈이 막혔다.",
		"빠져나가던 색이 돌아온다. 이 세계가 다시 환해졌다.",
	};

	[Tooltip("이미 막힌 틈을 조사했을 때.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] alreadySealedLines =
	{
		"파란 슬라임 자국이 틈을 단단히 막고 있다.",
	};

	[Tooltip("슬라임이 합류하기 전에 조사했을 때.")]
	[TextArea(1, 3)]
	[SerializeField] private string[] blockedLines =
	{
		"틈이다. 색이 빠져나가고 있다.",
		"막으려면…무언가 필요하다.",
	};

	[Header("그림")]
	[Tooltip("틈 그림. 비워 두면 자식에서 찾는다.")]
	[SerializeField] private SpriteRenderer riftRenderer;
	[Tooltip("틈이 열려 있을 때 반복 재생하는 프레임.")]
	[SerializeField] private Sprite[] riftFrames;
	[SerializeField] private float riftFps = 6f;
	[Tooltip("막힌 뒤의 그림.")]
	[SerializeField] private Sprite sealedSprite;
	[Tooltip("틈 주변의 빛(선택). 열려 있을 때는 일렁이고 막힌 뒤에는 푸르게 고정된다.")]
	[SerializeField] private Light2D glow;
	[SerializeField] private Color openGlowColor = new Color(0.75f, 0.45f, 1f);
	[SerializeField] private Color sealedGlowColor = new Color(0.45f, 0.75f, 1f);
	[SerializeField] private float openGlowIntensity = 1.1f;
	[SerializeField] private float sealedGlowIntensity = 0.7f;

	[Header("연출")]
	[Tooltip("슬라임이 날아가 앉을 자리. 비우면 이 오브젝트의 위치.")]
	[SerializeField] private Transform plugPoint;
	[Tooltip("색의 파동이 퍼지는 시간(초)과 끝 반경(월드 유닛). 반경은 화면보다 충분히 크게.")]
	[SerializeField] private float waveSeconds = 3.2f;
	[SerializeField] private float waveRadius = 140f;
	[SerializeField] private float waveSoftness = 4f;

	private bool _sealed;
	private bool _busy;
	private bool _routineStarted;
	private PlayerLogic _lockedPlayer;
	private float _frameTimer;
	private int _frameIndex;

	/// <summary>틈이 막혔다(이 방을 열 때부터 막혀 있었거나 방금 막았다).</summary>
	public bool IsSealed => _sealed;

	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void OnDisable()
	{
		// 장면 도중에 이 오브젝트가 꺼지거나 사라져도(방 이동 등) 플레이어가 잠긴 채로 남지 않게 한다.
		ReleasePlayer();
		_busy = false;
	}

	private void Awake()
	{
		if (riftRenderer == null)
		{
			riftRenderer = GetComponentInChildren<SpriteRenderer>();
		}
	}

	private void Start()
	{
		if (!string.IsNullOrEmpty(restoredFlagId) && GameFlags.Has(restoredFlagId))
		{
			ApplySealedVisual();
		}
	}

	private void Update()
	{
		if (_sealed)
		{
			return;
		}

		if (riftRenderer != null && riftFrames != null && riftFrames.Length > 0)
		{
			if (riftFrames.Length > 1 && riftFps > 0f)
			{
				_frameTimer += Time.deltaTime;
				float interval = 1f / riftFps;
				while (_frameTimer >= interval)
				{
					_frameTimer -= interval;
					_frameIndex = (_frameIndex + 1) % riftFrames.Length;
				}
			}

			riftRenderer.sprite = riftFrames[Mathf.Clamp(_frameIndex, 0, riftFrames.Length - 1)];
		}

		if (glow != null)
		{
			glow.intensity = openGlowIntensity * (0.85f + 0.15f * Mathf.Sin(Time.time * 3.1f));
		}
	}

	#region IInteractionGate
	public bool CanInteract(PlayerLogic player)
	{
		return _sealed || GameFlags.Has(FlagIds.CompanionSlimeJoined);
	}

	public void OnInteractBlocked(PlayerLogic player)
	{
	}

	public string BlockedFallbackLine => string.Join("\n", blockedLines ?? new string[0]);
	#endregion

	public void Interact(PlayerLogic player)
	{
		if (_busy || player == null)
		{
			return;
		}

		if (_sealed)
		{
			DialogueBox.Show(alreadySealedLines, null, player);
			return;
		}

		_busy = true;
		_routineStarted = false;
		DialogueBox.Show(approachLines, () =>
		{
			_routineStarted = true;
			StartCoroutine(SealRoutine(player));
		}, player);

		// 대화창이 열리지 못했고(문구가 비었거나 이미 다른 대화 중) 장면도 시작되지 않았으면 다음 E를 받을 수 있게 한다.
		if (!DialogueBox.IsOpen && !_routineStarted)
		{
			_busy = false;
		}
	}

	private IEnumerator SealRoutine(PlayerLogic player)
	{
		// 대화창은 닫히면서 자기 몫의 이동 잠금을 풀기 때문에, 장면 동안 이 오브젝트 몫의 잠금을 건다.
		LockPlayer(player);

		PlayerCompanionSlime companion = player.GetComponentInChildren<PlayerCompanionSlime>(true);
		Vector3 target = plugPoint != null ? plugPoint.position : transform.position;

		// 1) 슬라임이 틈으로 날아간다
		if (companion != null)
		{
			companion.SendTo(target);
			float waited = 0f;
			while (waited < 2.5f && Vector3.Distance(companion.transform.position, target) > 0.3f)
			{
				waited += Time.deltaTime;
				yield return null;
			}
		}

		yield return new WaitForSeconds(0.25f);

		// 2) 틈이 막힌다
		ApplySealedVisual();
		StartCoroutine(PopRoutine());
		GameSounds.Play(s => s.riftSeal); // progress.md 3-97장

		// 3) 색의 파동: 틈을 중심으로 원이 화면 밖까지 퍼진다
		GameSounds.Play(s => s.colorWave);
		WorldColorStateManager colors = WorldColorStateManager.Instance;
		float elapsed = 0f;
		while (elapsed < waveSeconds)
		{
			elapsed += Time.deltaTime;
			float p = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, waveSeconds));
			float eased = 1f - (1f - p) * (1f - p);
			if (colors != null)
			{
				colors.SetDoorRestoreZone(transform, eased * waveRadius, waveSoftness);
			}

			yield return null;
		}

		// 4) 영구 컬러: 화면이 이미 색으로 덮여 있어서 기본 회색화를 바꿔도 튀지 않는다
		if (!string.IsNullOrEmpty(restoredFlagId))
		{
			GameFlags.Set(restoredFlagId);
		}

		if (colors != null)
		{
			colors.RefreshAreaColor();
			colors.SetDoorRestoreZone(null, 0f, 0.1f);
		}

		RoomInfo info = RoomInfo.Current;
		string areaName = info != null ? RoomInfo.AreaLabel(info.Area) : "";
		HudOverlay.Toast(string.IsNullOrEmpty(areaName) ? "색이 돌아왔다" : areaName + "의 색이 돌아왔다", 3.5f);
		GameSounds.Play(s => s.areaRestored);

		// 5) 슬라임이 코기에게 돌아온다
		if (companion != null)
		{
			companion.ReturnToShoulder();
		}

		yield return new WaitForSeconds(1.0f);

		DialogueBox.Show(sealedLines, () =>
		{
			ReleasePlayer();
			_busy = false;
		}, player);

		if (!DialogueBox.IsOpen)
		{
			ReleasePlayer();
			_busy = false;
		}
	}

	private void LockPlayer(PlayerLogic player)
	{
		player.LockMovement(this);
		_lockedPlayer = player;
	}

	private void ReleasePlayer()
	{
		if (_lockedPlayer != null)
		{
			_lockedPlayer.UnlockMovement(this);
		}

		_lockedPlayer = null;
	}

	private void ApplySealedVisual()
	{
		_sealed = true;
		if (riftRenderer != null && sealedSprite != null)
		{
			riftRenderer.sprite = sealedSprite;
		}

		if (glow != null)
		{
			glow.color = sealedGlowColor;
			glow.intensity = sealedGlowIntensity;
		}
	}

	private IEnumerator PopRoutine()
	{
		if (riftRenderer == null)
		{
			yield break;
		}

		Transform t = riftRenderer.transform;
		Vector3 baseScale = t.localScale;
		float elapsed = 0f;
		const float duration = 0.4f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float k = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * 0.12f;
			t.localScale = new Vector3(baseScale.x * k, baseScale.y * k, baseScale.z);
			yield return null;
		}

		t.localScale = baseScale;
	}
}
