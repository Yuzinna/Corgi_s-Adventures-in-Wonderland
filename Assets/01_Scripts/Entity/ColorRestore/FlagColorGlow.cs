using System.Collections;
using UnityEngine;

/// <summary>
/// 플래그가 켜져 있으면 둘레가 원래 색으로 보이는 원(같은 오브젝트의 <see cref="ColorGlow"/>). 지역을 되찾은 뒤 허브의 그 지역 문 둘레에 색이 돌아와
/// 그대로 남는 데 쓴다(progress.md 3-84장).
///  - 방에 들어올 때 shownFlagId가 켜져 있으면 처음부터 보인다.
///  - 꺼져 있으면 숨어 있다가 이벤트 단계(<see cref="ColorGlowRevealStep"/>)가 <see cref="Reveal"/>을 부르면 0에서 커지며 나타나고, 다 커지면 shownFlagId를 켠다.
///    도중에 끊기면(방을 떠남) 플래그가 켜지지 않아 다음에 다시 나타나는 연출을 한다.
/// ColorGlow처럼 보이는 색일 뿐이라 퍼즐 판정과 색 사물에는 영향이 없다. ColorGlow는 꺼 둔 채로 저장하고 Grow Seconds는 0으로 둔다(들어올 때마다 커지지 않게).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ColorGlow))]
public class FlagColorGlow : MonoBehaviour
{
	[Tooltip("켜져 있으면 방에 들어올 때부터 보인다. 꺼져 있으면 숨어 있다가 Reveal(이벤트의 색 둘레 나타나기 단계)이 끝날 때 켠다. FlagIds의 값을 쓴다.")]
	[FlagId(FlagRole.Sets)] [SerializeField] private string shownFlagId;

	private ColorGlow _glow;
	private bool _revealing;

	/// <summary>지금 보이고 있다(나타나는 중 포함).</summary>
	public bool IsShown => Glow != null && Glow.enabled;

	/// <summary>그리는 원.</summary>
	public ColorGlow Glow
	{
		get
		{
			if (_glow == null)
			{
				_glow = GetComponent<ColorGlow>();
			}

			return _glow;
		}
	}

	private void Awake()
	{
		Apply();
	}

	private void OnEnable()
	{
		GameFlags.OnChanged += OnFlagChanged;
		Apply();
	}

	private void OnDisable()
	{
		GameFlags.OnChanged -= OnFlagChanged;
		_revealing = false;
	}

	private void OnFlagChanged(string changedId)
	{
		if (changedId == shownFlagId)
		{
			Apply();
		}
	}

	private void Apply()
	{
		if (_revealing || Glow == null)
		{
			return;
		}

		Glow.enabled = !string.IsNullOrEmpty(shownFlagId) && GameFlags.Has(shownFlagId);
	}

	/// <summary>원을 켜서 seconds 동안 0에서 반경까지 키우고, 다 커지면 shownFlagId를 켠다. 이벤트 단계가 끝날 때까지 기다린다.</summary>
	public IEnumerator Reveal(float seconds)
	{
		if (Glow == null)
		{
			yield break;
		}

		_revealing = true;
		Glow.enabled = true;
		Glow.Regrow(seconds);
		while (this != null && Glow != null && Glow.enabled && Glow.IsGrowing)
		{
			yield return null;
		}

		if (this == null)
		{
			yield break;
		}

		_revealing = false;
		if (!string.IsNullOrEmpty(shownFlagId))
		{
			GameFlags.Set(shownFlagId);
		}

		Apply();
	}
}
