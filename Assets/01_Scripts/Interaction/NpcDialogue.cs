using System;
using UnityEngine;

/// <summary>
/// NpcDialogue가 고르는 대사 묶음 하나. 위에서부터 차례로 조건을 보고 처음 맞는 묶음을 쓴다.
/// </summary>
[Serializable]
public class NpcDialogueStage
{
	[Tooltip("에디터에서 구분하기 위한 이름(동작에는 쓰이지 않는다).")]
	public string label;

	[Tooltip("전부 켜져 있어야 이 묶음을 쓴다. 비우면 조건이 없다. FlagIds의 상수 값을 쓴다.")]
	[FlagId(FlagRole.Requires)] public string[] requiresFlags;

	[Tooltip("하나라도 켜져 있으면 이 묶음을 쓰지 않는다.")]
	[FlagId(FlagRole.Forbids)] public string[] forbidsFlags;

	[Tooltip("E로 한 줄씩 넘기는 대사.")]
	[TextArea(1, 3)]
	public string[] lines;

	[Tooltip("대화창이 닫힌 뒤 켤 플래그(첫 인사를 들음, 힌트를 들음 등). 비우면 켜지 않는다.")]
	[FlagId(FlagRole.Sets)] public string setFlagAfter;
}

/// <summary>
/// 진행 플래그에 따라 대사가 바뀌는 NPC. 대화창에는 말하는 사람의 이름표가 붙는다.
/// 상호작용 대상(트리거 콜라이더, 레이어 Interactable)에 붙인다. 허브 주민은 이렇게 쓴다:
///   1) 첫 인사(돌아왔구나)  2) 힌트  3) 반복 대사
/// 처럼 stages를 위에서 아래로 놓고, 앞 묶음이 끝나면 켜지는 플래그(setFlagAfter)를 다음 묶음의 조건(requiresFlags /
/// forbidsFlags)으로 쓴다. 맞는 묶음이 없으면 아무 일도 하지 않는다.
/// NPC가 나타나는 시점(챕터를 깬 뒤)은 FlagGate가 이 오브젝트를 켜고 끄는 것으로 정한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NpcDialogue : MonoBehaviour, IInteractable
{
	[Tooltip("대화창 이름표에 보일 이름.")]
	[SerializeField] private string speakerName;

	[Tooltip("위에서부터 차례로 조건을 보고 처음 맞는 묶음을 쓴다.")]
	[SerializeField] private NpcDialogueStage[] stages;

	[Header("그림")]
	[Tooltip("비워 두면 자식에서 찾는다. 통통 튀는 것은 이 그림만이고 콜라이더는 움직이지 않는다.")]
	[SerializeField] private SpriteRenderer spriteRenderer;
	[Tooltip("코기가 가까이 있으면 그쪽을 본다.")]
	[SerializeField] private bool facePlayer = true;
	[Tooltip("가만히 있을 때 위아래로 움직이는 높이와 주기. 0이면 움직이지 않는다.")]
	[SerializeField] private float bobHeight = 0.04f;
	[SerializeField] private float bobPeriod = 1.8f;

	[Header("조사 표시")]
	[Tooltip("말을 걸 수 있다는 표시(반짝이는 작은 도트)를 띄운다. 일부러 숨겨 두고 싶은 NPC만 끈다.")]
	[SerializeField] private bool showSparkle = true;

	private PlayerLogic _player;
	private Vector3 _spriteBasePosition;

	public string SpeakerName => speakerName;

	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void Awake()
	{
		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponentInChildren<SpriteRenderer>();
		}

		if (spriteRenderer != null)
		{
			_spriteBasePosition = spriteRenderer.transform.localPosition;
		}

		// 그림을 찾은 뒤에 붙인다. 반짝임 자식은 InteractSparkle.Start에서 만들어지므로 위의 GetComponentInChildren에 섞이지 않는다.
		if (showSparkle)
		{
			InteractSparkle.AttachTo(gameObject);
		}
	}

	private void Update()
	{
		if (spriteRenderer == null)
		{
			return;
		}

		if (bobHeight > 0f)
		{
			float bob = (Mathf.Sin(Time.time * 2f * Mathf.PI / Mathf.Max(0.1f, bobPeriod)) * 0.5f + 0.5f) * bobHeight;
			spriteRenderer.transform.localPosition = _spriteBasePosition + Vector3.up * bob;
		}

		if (facePlayer)
		{
			if (_player == null)
			{
				_player = FindFirstObjectByType<PlayerLogic>();
			}

			if (_player != null)
			{
				float dx = _player.transform.position.x - transform.position.x;
				if (Mathf.Abs(dx) > 0.2f)
				{
					spriteRenderer.flipX = dx < 0f;
				}
			}
		}
	}

	public void Interact(PlayerLogic player)
	{
		NpcDialogueStage stage = PickStage();
		if (stage == null || player == null)
		{
			return;
		}

		string flagAfter = stage.setFlagAfter;
		DialogueBox.Show(stage.lines, () =>
		{
			if (!string.IsNullOrEmpty(flagAfter))
			{
				GameFlags.Set(flagAfter);
			}
		}, player, speakerName);
	}

	/// <summary>지금 진행 상태에 맞는 대사 묶음. 없으면 null.</summary>
	public NpcDialogueStage PickStage()
	{
		if (stages == null)
		{
			return null;
		}

		for (int i = 0; i < stages.Length; i++)
		{
			NpcDialogueStage stage = stages[i];
			if (stage != null && HasText(stage.lines) && Matches(stage))
			{
				return stage;
			}
		}

		return null;
	}

	private static bool Matches(NpcDialogueStage stage)
	{
		if (stage.requiresFlags != null)
		{
			for (int i = 0; i < stage.requiresFlags.Length; i++)
			{
				string id = stage.requiresFlags[i];
				if (!string.IsNullOrEmpty(id) && !GameFlags.Has(id))
				{
					return false;
				}
			}
		}

		if (stage.forbidsFlags != null)
		{
			for (int i = 0; i < stage.forbidsFlags.Length; i++)
			{
				string id = stage.forbidsFlags[i];
				if (!string.IsNullOrEmpty(id) && GameFlags.Has(id))
				{
					return false;
				}
			}
		}

		return true;
	}

	private static bool HasText(string[] texts)
	{
		if (texts == null)
		{
			return false;
		}

		for (int i = 0; i < texts.Length; i++)
		{
			if (!string.IsNullOrWhiteSpace(texts[i]))
			{
				return true;
			}
		}

		return false;
	}
}
