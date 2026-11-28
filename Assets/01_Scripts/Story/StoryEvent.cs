using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>이벤트가 언제 시작되는가.</summary>
public enum StoryTrigger
{
	/// <summary>코기가 가까이서 E를 누르면. 콜라이더(트리거)와 Interactable 레이어가 필요하다.</summary>
	Interact,

	/// <summary>코기가 이 오브젝트의 트리거 콜라이더에 들어오면. Interactable 레이어에 두지 않는다(E 대상으로 잡히기 때문).</summary>
	Enter,

	/// <summary>
	/// 조건(requires/forbids)이 맞게 되는 순간. 방에 들어올 때 이미 맞아 있어도 한 번 시작한다.
	/// 맞는 상태가 이어지는 동안 다른 플래그가 바뀌어도 다시 시작하지 않는다(맞다가 틀어졌다 다시 맞을 때만).
	/// </summary>
	FlagOn,

	/// <summary>방이 시작될 때(플레이어가 생성되기를 기다렸다가).</summary>
	RoomStart,

	/// <summary>코드나 UnityEvent에서 Play()를 부를 때만.</summary>
	Manual,
}

/// <summary>이벤트를 몇 번 실행하는가.</summary>
public enum StoryOnce
{
	/// <summary>시작 조건이 맞을 때마다 실행한다.</summary>
	None,

	/// <summary>끝까지 실행하면 영구히 기록하고(저장됨, PersistentId) 다시는 실행하지 않는다.</summary>
	Persistent,
}

/// <summary>
/// 이벤트 하나: "언제(trigger), 어떤 조건에서(requires/forbids), 몇 번(once), 무엇을(자식의 StoryStep들)" 한다.
/// 능력 획득, 컷신, 한 번만 일어나는 사건을 이벤트마다 전용 스크립트를 짜지 않고 이것 하나로 조립한다.
///
/// 이 컴포넌트가 대신 책임지는 것(이벤트마다 다시 짜던 부분)
///  - 시퀀스 동안 플레이어 이동 잠금(lockPlayer)을 걸고, 정상 종료, 오브젝트 꺼짐, 방 이동 어느 쪽이든 푼다.
///  - 같은 이벤트가 동시에 두 번 시작되지 않게 한다.
///  - 한 단계에서 예외가 나도 다음 단계로 넘어가서 코기가 갇히지 않는다.
///  - "이미 했으면 숨김/무시"(once = Persistent). 끝까지 실행했을 때만 기록하므로, 도중에 끊기면 다음에 처음부터 다시 한다
///    (그래서 단계의 플래그 켜기는 여러 번 실행돼도 안전해야 한다).
///
/// 사용법: 오브젝트에 StoryEvent를 붙이고, 자식 오브젝트에 StoryStep 컴포넌트(DialogueStep, ToastStep, SetFlagStep,
/// GrantAbilityStep, WaitStep, ActivateStep, UnityEventStep)를 순서대로 붙인다. 새 단계는 StoryStep을 상속해 만든다.
/// 조건 판단은 <see cref="FlagCondition"/>, 플래그 필드의 드롭다운과 오타 경고는 [FlagId]가 맡는다.
/// 이 틀은 새 이벤트용이다. 기존 SlimeMeeting, RiftPlug, AbilityPickup, NpcDialogue는 그대로 둔다.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PersistentId))]
public class StoryEvent : MonoBehaviour, IInteractable, IInteractionGate
{
	// 플레이어는 PlayerSpawner가 씬 시작 뒤에 만들기 때문에, 시작 직후에 시작하는 이벤트는 그동안 기다린다.
	private const float PlayerWaitSeconds = 5f;

	[Header("언제")]
	[Tooltip("이 이벤트가 시작되는 때. Enter는 트리거 콜라이더, Interact는 트리거 콜라이더 + Interactable 레이어가 필요하다.")]
	[SerializeField] private StoryTrigger trigger = StoryTrigger.Interact;

	[Tooltip("전부 켜져 있어야 시작한다. 비우면 조건이 없다. FlagIds의 상수 값을 쓴다.")]
	[FlagId(FlagRole.Requires)] [SerializeField] private string[] requiresFlags;

	[Tooltip("하나라도 켜져 있으면 시작하지 않는다.")]
	[FlagId(FlagRole.Forbids)] [SerializeField] private string[] forbidsFlags;

	[Header("몇 번")]
	[Tooltip("Persistent: 끝까지 실행하면 영구히 기록하고 다시는 실행하지 않는다(저장 포함). 씬 이름을 바꾸면 기록이 풀리므로 이름을 정한 뒤에 쓴다.")]
	[SerializeField] private StoryOnce once = StoryOnce.None;

	[Tooltip("Persistent로 끝났거나 이미 끝난 상태로 방에 들어왔을 때 이 오브젝트(와 자식)를 숨긴다.")]
	[SerializeField] private bool hideWhenDone = true;

	[Header("실행 중")]
	[Tooltip("시퀀스 동안 코기를 움직이지 못하게 한다. 끝나거나 오브젝트가 꺼지면 이 이벤트가 건 잠금만 푼다.")]
	[SerializeField] private bool lockPlayer = true;

	[Tooltip("Interact 트리거에서 조건이 안 맞을 때, 같은 오브젝트의 InteractionDialogue 막힘 문구가 없으면 보일 한 줄. 비우면 아무 반응이 없다.")]
	[SerializeField] private string blockedFallbackLine;

	[Header("끝났을 때")]
	[Tooltip("모든 단계가 끝난 뒤(기록과 이동 잠금 해제 뒤) 부른다.")]
	[SerializeField] private UnityEvent onFinished;

	private PersistentId _persistentId;
	private PlayerLogic _lockedPlayer;
	private bool _running;
	private bool _pendingStart;
	private bool _wasMatching;

	public bool IsRunning => _running;

	/// <summary>once가 Persistent이고 이미 끝까지 실행한 적이 있다.</summary>
	public bool IsDone => once == StoryOnce.Persistent && _persistentId != null && _persistentId.IsDone;

	/// <summary>requires/forbids 조건이 지금 맞는다.</summary>
	public bool ConditionsMet => FlagCondition.Matches(requiresFlags, forbidsFlags, GameFlags.Has);

	// ------------------------------------------------------------------
	// 수명
	// ------------------------------------------------------------------
	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void Awake()
	{
		_persistentId = GetComponent<PersistentId>();

#if UNITY_EDITOR
		// Interact가 아닌데 Interactable 레이어에 있으면 E의 "가장 가까운 대상" 탐색이 이 이벤트를 골라서 다른 대상(NPC 등)을 가릴 수 있다.
		int interactableLayer = LayerMask.NameToLayer(InteractableDefaults.LayerName);
		if (trigger != StoryTrigger.Interact && interactableLayer >= 0 && gameObject.layer == interactableLayer)
		{
			Debug.LogWarning($"[StoryEvent] '{name}': 트리거가 {trigger}인데 레이어가 {InteractableDefaults.LayerName}입니다. E 상호작용 대상으로 잡혀서 가까운 다른 대상을 가릴 수 있으니 레이어를 바꾸세요.", this);
		}
#endif
	}

	private void OnEnable()
	{
		GameFlags.OnChanged += OnFlagChanged;
		_wasMatching = false;
	}

	private void Start()
	{
		if (IsDone)
		{
			if (hideWhenDone)
			{
				gameObject.SetActive(false);
			}

			return;
		}

		switch (trigger)
		{
			case StoryTrigger.RoomStart:
				BeginSoon();
				break;

			case StoryTrigger.FlagOn:
				EvaluateFlagOn();
				break;
		}
	}

	private void OnDisable()
	{
		GameFlags.OnChanged -= OnFlagChanged;
		_pendingStart = false;

		// 시퀀스 도중에 오브젝트가 꺼지거나 방을 떠나도 코기가 잠긴 채로 남지 않게 한다. 정상 종료 때는 이미 풀려 있어 아무 일도 하지 않는다.
		Release();
	}

	// ------------------------------------------------------------------
	// 시작
	// ------------------------------------------------------------------

	/// <summary>코드나 UnityEvent에서 이벤트를 시작한다(trigger와 무관). 조건이 안 맞거나 이미 실행 중이거나 끝났으면 false.</summary>
	public bool Play()
	{
		return TryBegin(FindFirstObjectByType<PlayerLogic>());
	}

	/// <summary>player를 일으킨 쪽으로 해서 시작한다. 조건이 안 맞거나 이미 실행 중이거나 끝났으면 false.</summary>
	public bool TryBegin(PlayerLogic player)
	{
		if (_running || IsDone || !ConditionsMet || !isActiveAndEnabled)
		{
			return false;
		}

		StartCoroutine(Sequence(player));
		return true;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (trigger != StoryTrigger.Enter)
		{
			return;
		}

		PlayerLogic player = other.GetComponentInParent<PlayerLogic>();
		if (player != null && !KeyDoorVision.SuppressRoomEvents)
		{
			TryBegin(player);
		}
	}

	private void OnFlagChanged(string changedId)
	{
		if (trigger == StoryTrigger.FlagOn)
		{
			EvaluateFlagOn();
		}
	}

	// 조건이 "맞지 않던 상태 → 맞는 상태"로 바뀌는 순간에만 시작한다.
	private void EvaluateFlagOn()
	{
		bool matching = ConditionsMet;
		bool rising = matching && !_wasMatching;
		_wasMatching = matching;

		if (rising && !_running && !IsDone)
		{
			BeginSoon();
		}
	}

	private void BeginSoon()
	{
		// 열쇠를 얻고 문이 있는 방을 잠깐 보여 주는 중이면(KeyDoorVision) 이 방의 자동 이벤트는 시작하지 않는다.
		// 그 방에 실제로 들어올 때 다시 판단한다.
		if (_pendingStart || _running || !isActiveAndEnabled || KeyDoorVision.SuppressRoomEvents)
		{
			return;
		}

		_pendingStart = true;
		StartCoroutine(BeginWhenPlayerReady());
	}

	private IEnumerator BeginWhenPlayerReady()
	{
		PlayerLogic player = FindFirstObjectByType<PlayerLogic>();
		float waited = 0f;
		while (player == null && waited < PlayerWaitSeconds)
		{
			waited += Time.unscaledDeltaTime;
			yield return null;
			player = FindFirstObjectByType<PlayerLogic>();
		}

		_pendingStart = false;

		// 플레이어가 끝내 없으면 잠금 없이 실행한다(대화창은 알림으로 대신 보인다).
		TryBegin(player);
	}

	// ------------------------------------------------------------------
	// 실행
	// ------------------------------------------------------------------
	private IEnumerator Sequence(PlayerLogic player)
	{
		_running = true;

		if (lockPlayer && player != null)
		{
			player.LockMovement(this);
			_lockedPlayer = player;
		}

		StoryContext context = new StoryContext(this, player);
		List<StoryStep> steps = CollectSteps();
		for (int i = 0; i < steps.Count; i++)
		{
			StoryStep step = steps[i];
			if (step == null || !step.isActiveAndEnabled)
			{
				continue; // 꺼 둔 단계는 건너뛴다.
			}

			yield return RunStep(step, context);
		}

		// 잠금부터 풀고 기록한다. 기록(PersistentId.MarkDone)은 플래그 변경 이벤트를 일으키므로 이 이벤트가 이미 끝난 상태여야 한다.
		Release();

		if (once == StoryOnce.Persistent && _persistentId != null)
		{
			_persistentId.MarkDone();
		}

		onFinished?.Invoke();

		if (IsDone && hideWhenDone)
		{
			gameObject.SetActive(false);
		}
	}

	// 단계 하나를 끝까지 구동한다. 단계가 예외를 던지면 로그만 남기고 그 단계를 끝낸 것으로 친다.
	// (try/catch 안에서는 yield return을 쓸 수 없어서 MoveNext만 감싼다.)
	private static IEnumerator RunStep(StoryStep step, StoryContext context)
	{
		IEnumerator routine = step.Run(context);
		while (true)
		{
			bool hasNext;
			object current = null;
			try
			{
				hasNext = routine.MoveNext();
				if (hasNext)
				{
					current = routine.Current;
				}
			}
			catch (Exception exception)
			{
				Debug.LogException(exception, step);
				hasNext = false;
			}

			if (!hasNext)
			{
				yield break;
			}

			yield return current;
		}
	}

	// 이 이벤트의 단계만 하이어라키 순서대로 모은다(자식 StoryEvent의 단계는 그 이벤트의 것이다).
	private List<StoryStep> CollectSteps()
	{
		StoryStep[] all = GetComponentsInChildren<StoryStep>(true);
		List<StoryStep> mine = new List<StoryStep>(all.Length);
		for (int i = 0; i < all.Length; i++)
		{
			if (all[i].GetComponentInParent<StoryEvent>(true) == this)
			{
				mine.Add(all[i]);
			}
		}

		return mine;
	}

	private void Release()
	{
		if (_lockedPlayer != null)
		{
			_lockedPlayer.UnlockMovement(this);
		}

		_lockedPlayer = null;
		_running = false;
	}

	// ------------------------------------------------------------------
	// E 상호작용(Interact 트리거)
	// ------------------------------------------------------------------
	public void Interact(PlayerLogic player)
	{
		if (trigger != StoryTrigger.Interact)
		{
			return;
		}

		TryBegin(player);
	}

	public bool CanInteract(PlayerLogic player)
	{
		// 실행 중에는 true로 두고 Interact가 무시하게 한다(막힘 문구가 대화창을 덮어쓰지 않도록).
		return trigger != StoryTrigger.Interact || _running || (!IsDone && ConditionsMet);
	}

	public void OnInteractBlocked(PlayerLogic player)
	{
	}

	public string BlockedFallbackLine => blockedFallbackLine;
}
