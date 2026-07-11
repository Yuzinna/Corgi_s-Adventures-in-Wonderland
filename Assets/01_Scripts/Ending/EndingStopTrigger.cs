using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EndingStopTrigger : MonoBehaviour, IInteractable
{
	[Header("엔딩 대사 대상")]
	[Tooltip("StopTrigger에 닿았을 때 자동으로 대사를 시작할 슬라임 NPC입니다.")]
	[SerializeField] private NPCGuideLogic slimeNpc;

	[Header("대사 시작 타이밍")]
	[Tooltip("플레이어가 StopTrigger에 닿은 뒤 대사가 시작되기 전까지 기다리는 시간입니다.")]
	[SerializeField] private float dialogueStartDelay = 0.75f;

	[Header("플레이어 제어")]
	[Tooltip("플레이어가 트리거에 닿으면 이동/점프를 잠그고 E 입력만 대사 진행에 사용합니다.")]
	[SerializeField] private bool lockPlayerMovement = true;

	[Header("슬라임 퇴장 연출")]
	[Tooltip("마지막 대사 이후 슬라임이 서서히 사라지는 시간입니다.")]
	[SerializeField] private float slimeFadeDuration = 5f;
	[Tooltip("페이드가 끝난 뒤 슬라임 오브젝트를 비활성화합니다.")]
	[SerializeField] private bool deactivateSlimeAfterFade = true;

	private PlayerLogic _player;
	private bool _hasStarted;
	private bool _dialogueReady;
	private bool _isFading;

	private void Reset()
	{
		Collider2D triggerCollider = GetComponent<Collider2D>();
		triggerCollider.isTrigger = true;
	}

	private void Awake()
	{
		Collider2D triggerCollider = GetComponent<Collider2D>();
		triggerCollider.isTrigger = true;
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (_hasStarted || !other.CompareTag("Player"))
		{
			return;
		}

		PlayerLogic player = other.GetComponent<PlayerLogic>();
		if (player == null)
		{
			return;
		}

		StartEndingDialogue(player);
	}

	public void Interact(PlayerLogic player)
	{
		if (!_hasStarted || !_dialogueReady || _isFading || slimeNpc == null)
		{
			return;
		}

		bool completed = slimeNpc.ContinueExternalDialogue();
		if (completed)
		{
			StartCoroutine(FadeOutSlimeRoutine());
		}
	}

	private void StartEndingDialogue(PlayerLogic player)
	{
		_hasStarted = true;
		_player = player;

		if (lockPlayerMovement)
		{
			_player.SetMovementLocked(true);
		}
		_player.SetForcedInteractable(this);

		if (slimeNpc == null)
		{
			Debug.LogWarning($"{nameof(EndingStopTrigger)} on {name} has no Slime NPC assigned.");
			ReleasePlayer();
			return;
		}

		StartCoroutine(BeginDialogueAfterDelayRoutine());
	}

	private IEnumerator BeginDialogueAfterDelayRoutine()
	{
		float delay = Mathf.Max(0f, dialogueStartDelay);
		if (delay > 0f)
		{
			yield return new WaitForSeconds(delay);
		}

		if (_player == null || slimeNpc == null)
		{
			ReleasePlayer();
			yield break;
		}

		_dialogueReady = true;
		slimeNpc.BeginExternalDialogue(_player.transform);
	}

	private IEnumerator FadeOutSlimeRoutine()
	{
		_isFading = true;

		if (slimeNpc == null)
		{
			ReleasePlayer();
			yield break;
		}

		SpriteRenderer[] renderers = slimeNpc.GetComponentsInChildren<SpriteRenderer>(true);
		Color[] originalColors = new Color[renderers.Length];
		for (int i = 0; i < renderers.Length; i++)
		{
			originalColors[i] = renderers[i].color;
		}

		float duration = Mathf.Max(0.01f, slimeFadeDuration);
		float elapsed = 0f;

		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float alpha = 1f - t;

			for (int i = 0; i < renderers.Length; i++)
			{
				if (renderers[i] == null)
				{
					continue;
				}

				Color color = originalColors[i];
				color.a *= alpha;
				renderers[i].color = color;
			}

			yield return null;
		}

		for (int i = 0; i < renderers.Length; i++)
		{
			if (renderers[i] == null)
			{
				continue;
			}

			Color color = originalColors[i];
			color.a = 0f;
			renderers[i].color = color;
		}

		if (deactivateSlimeAfterFade)
		{
			slimeNpc.gameObject.SetActive(false);
		}

		ReleasePlayer();
	}

	private void ReleasePlayer()
	{
		if (_player != null)
		{
			_player.SetForcedInteractable(null);
			if (lockPlayerMovement)
			{
				_player.SetMovementLocked(false);
			}
		}
	}
}
