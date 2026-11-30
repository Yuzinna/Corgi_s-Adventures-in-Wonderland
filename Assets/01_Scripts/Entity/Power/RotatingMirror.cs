using UnityEngine;

/// <summary>
/// 회전 거울. 제자리에서 90도씩 돌아 빛줄기를 꺾는 방향을 '/'와 '\' 사이로 바꾼다(<see cref="LaserMirror"/>는 양면이라 두 모양뿐이다).
/// 돌리는 방법은 셋이고 모두 같은 거울을 한 번씩 돌린다.
/// - E(<see cref="playerCanRotate"/>가 켜졌을 때): 코기가 거울 앞에서 누른다. 꺼져 있으면 살펴보기 문구만 나온다.
/// - 불꽃(<see cref="IFireActivatable"/>): 불꽃이 거울 칸을 지날 때마다 돈다(<see cref="fireRotates"/>). 불꽃 길 옆에 두면 박자 거울이 된다.
/// - 전원(<see cref="IPowerable"/>): 레버나 발판, 빛 받이의 Targets에 넣으면 전원이 들어오면 한 번, 나가면 다시 한 번 돈다(켜진 동안 반대 모양).
/// 코기가 돌린 것은 탐험형 방에서 문으로 나갔다 와도 그대로다(방 기억, <see cref="IRememberedDevice"/>). 불꽃과 전원으로 돈 것은 신호를 따라 되살아난다.
///
/// 루트: 1 x 1 트리거(Interactable 레이어. 빛줄기는 멈추고, 코기와 상자는 지나간다), <see cref="LaserMirror"/>, 이 컴포넌트.
/// 자식 "Plate"가 도는 거울판 그림('/'로 그림), 루트 그림은 돌지 않는 틀이다. 프리팹은 메뉴 Corgi/Setup Light Mirrors.
/// </summary>
[RequireComponent(typeof(LaserMirror))]
public class RotatingMirror : MonoBehaviour, IInteractable, IInteractionGate, IFireActivatable, IPowerable, IRememberedDevice
{
	[Header("돌리기")]
	[Tooltip("켜면 코기가 E로 돌린다. 끄면 불꽃이나 전원으로만 돈다(살펴보면 Locked Line).")]
	[SerializeField] private bool playerCanRotate = true;

	[Tooltip("켜면 불꽃이 지날 때마다 돈다.")]
	[SerializeField] private bool fireRotates = true;

	[Tooltip("E로 돌릴 수 없을 때 살펴보면 나오는 문구.")]
	[SerializeField] private string lockedLine = "단단히 박혀 있어 손으로는 돌아가지 않는다.";

	[Header("표시")]
	[Tooltip("도는 거울판(자식). '/' 모양으로 그린 그림이다.")]
	[SerializeField] private Transform plate;

	[Tooltip("거울판이 도는 속도(도/초).")]
	[SerializeField, Min(1f)] private float turnDegreesPerSecond = 540f;

	[SerializeField] private AudioClip rotateSfx;
	[SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

	private LaserMirror _mirror;
	private bool _startSlash;
	private bool _manualFlip;
	private bool _poweredFlip;
	private bool _awoken;
	private bool _remembered;
	private float _visualAngle;
	private float _targetAngle;

	/// <summary>지금 '/' 모양인지.</summary>
	public bool IsSlash => Mirror.IsSlash;

	/// <inheritdoc/>
	public bool IsChangedFromStart => _awoken ? _manualFlip : _remembered;

	/// <inheritdoc/>
	public bool CanBeActivatedByFire => fireRotates;

	private LaserMirror Mirror
	{
		get
		{
			if (_mirror == null)
			{
				_mirror = GetComponent<LaserMirror>();
			}

			return _mirror;
		}
	}

	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void Awake()
	{
		_startSlash = Mirror.IsSlash;
		_awoken = true;
		_manualFlip = _remembered;
		Apply(true, false);
	}

	/// <inheritdoc/>
	public void RestoreRemembered(bool changed)
	{
		_remembered = changed;
		if (_awoken)
		{
			_manualFlip = changed;
			Apply(true, false);
		}
	}

	// ---- 돌리기

	/// <inheritdoc/>
	public void Interact(PlayerLogic player)
	{
		if (!playerCanRotate)
		{
			return;
		}

		_manualFlip = !_manualFlip;
		Apply(false, true);
	}

	/// <inheritdoc/>
	public bool CanInteract(PlayerLogic player)
	{
		return playerCanRotate;
	}

	/// <inheritdoc/>
	public void OnInteractBlocked(PlayerLogic player)
	{
	}

	/// <inheritdoc/>
	public string BlockedFallbackLine => lockedLine;

	/// <inheritdoc/>
	public void ActivateByFire()
	{
		if (!fireRotates)
		{
			return;
		}

		_manualFlip = !_manualFlip;
		Apply(false, true);
	}

	/// <inheritdoc/>
	public void SetPowered(bool powered)
	{
		if (_poweredFlip == powered)
		{
			return;
		}

		_poweredFlip = powered;
		Apply(!_awoken, _awoken);
	}

	/// <summary>모양을 정하고 거울판을 돌린다. snap이면 바로 그 각도로(방을 불러올 때).</summary>
	private void Apply(bool snap, bool playSound)
	{
		bool slash = _startSlash ^ _manualFlip ^ _poweredFlip;
		bool changed = Mirror.IsSlash != slash;
		Mirror.IsSlash = slash;

		// 그림은 언제나 시계 방향으로 90도씩 돈다('/' = 0, -180 ..., '\' = -90, -270 ...).
		if (snap)
		{
			_targetAngle = slash ? 0f : -90f;
			_visualAngle = _targetAngle;
			ApplyPlateAngle();
		}
		else if (changed)
		{
			_targetAngle -= 90f;
		}

		if (changed && playSound && rotateSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(rotateSfx, sfxVolume, 0f);
		}
	}

	private void Update()
	{
		if (Mathf.Approximately(_visualAngle, _targetAngle))
		{
			return;
		}

		_visualAngle = Mathf.MoveTowards(_visualAngle, _targetAngle, turnDegreesPerSecond * Time.deltaTime);
		ApplyPlateAngle();
	}

	private void ApplyPlateAngle()
	{
		if (plate != null)
		{
			plate.localRotation = Quaternion.Euler(0f, 0f, _visualAngle);
		}
	}

	private void OnValidate()
	{
		// 에디터에서 모양을 바꾸면 거울판 그림도 맞춘다(실행 중이 아닐 때).
		if (!Application.isPlaying && plate != null && Mirror != null)
		{
			plate.localRotation = Quaternion.Euler(0f, 0f, Mirror.IsSlash ? 0f : -90f);
		}
	}
}
