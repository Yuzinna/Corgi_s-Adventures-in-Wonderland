using System.Collections;
using UnityEngine;

/// <summary>
/// 여러 진행 플래그가 전부 켜지면 열리는 봉인. 허브 꼭대기로 가는 길(세 지역을 모두 클리어해야 자라나는 가지)에 쓴다.
/// - 닫혀 있는 동안은 closedVisual(윤곽만 보이는 가지 등)을, 열리면 openVisual(실제 발판 등)을 켠다.
/// - indicators[i]는 requiredFlagIds[i]가 켜져 있을 때만 켜지는 표시다(세 지역 인장의 불빛).
/// - 플래그는 매 프레임 확인하므로 저장을 불러오거나 방을 다시 열어도 알맞은 모양으로 시작한다.
/// 문(RoomExit) 하나에 플래그 하나를 거는 DoorGate와 달리, 방 안의 길을 막고 플래그 여러 개를 요구하는 용도다.
/// </summary>
public class FlagGate : MonoBehaviour
{
	[Tooltip("전부 켜져 있어야 열린다. FlagIds의 상수 값을 쓴다.")]
	[FlagId(FlagRole.Requires)] [SerializeField] private string[] requiredFlagIds;

	[Tooltip("requiredFlagIds와 같은 순서. i번째 플래그가 켜져 있을 때만 i번째 오브젝트가 켜진다.")]
	[SerializeField] private GameObject[] indicators;

	[Tooltip("닫혀 있을 때만 보일 것(윤곽만 보이는 가지 등). 충돌 없는 그림만 둔다.")]
	[SerializeField] private GameObject closedVisual;

	[Tooltip("열렸을 때만 켜질 것(실제 발판 등). 닫혀 있는 동안은 꺼져 있어 충돌도 없다.")]
	[SerializeField] private GameObject openVisual;

	private bool _open;
	private bool _applied;
	private Coroutine _pulse;

	/// <summary>필요한 플래그가 전부 켜져 있다. 목록이 비어 있으면 열린 것으로 본다.</summary>
	public bool IsOpen => AllFlagsSet();

	private void OnEnable()
	{
		Apply(AllFlagsSet(), false);
	}

	private void OnDisable()
	{
		_pulse = null;
	}

	private void Update()
	{
		bool open = AllFlagsSet();
		if (open != _open)
		{
			Apply(open, true);
			return;
		}

		RefreshIndicators();
	}

	private bool AllFlagsSet()
	{
		if (requiredFlagIds == null)
		{
			return true;
		}

		for (int i = 0; i < requiredFlagIds.Length; i++)
		{
			if (!string.IsNullOrEmpty(requiredFlagIds[i]) && !GameFlags.Has(requiredFlagIds[i]))
			{
				return false;
			}
		}

		return true;
	}

	private void RefreshIndicators()
	{
		if (indicators == null || requiredFlagIds == null)
		{
			return;
		}

		for (int i = 0; i < indicators.Length && i < requiredFlagIds.Length; i++)
		{
			if (indicators[i] == null)
			{
				continue;
			}

			bool lit = !string.IsNullOrEmpty(requiredFlagIds[i]) && GameFlags.Has(requiredFlagIds[i]);
			if (indicators[i].activeSelf != lit)
			{
				indicators[i].SetActive(lit);
			}
		}
	}

	private void Apply(bool open, bool animate)
	{
		bool opening = open && !_open && _applied;
		_open = open;
		_applied = true;

		if (closedVisual != null) closedVisual.SetActive(!open);
		if (openVisual != null) openVisual.SetActive(open);
		RefreshIndicators();

		if (animate && opening && openVisual != null)
		{
			if (_pulse != null) StopCoroutine(_pulse);
			_pulse = StartCoroutine(Pulse(openVisual.transform));
		}
	}

	private IEnumerator Pulse(Transform target)
	{
		float duration = 0.4f;
		float elapsed = 0f;
		Vector3 baseScale = target.localScale;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float scale = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * 0.06f;
			target.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
			yield return null;
		}

		target.localScale = baseScale;
		_pulse = null;
	}
}
