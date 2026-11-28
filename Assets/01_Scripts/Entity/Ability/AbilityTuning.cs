using System;
using UnityEngine;

/// <summary>
/// 능력 수치를 모은 에셋 하나(<c>Assets/Resources/AbilityTuning.asset</c>). 메뉴 Tools/Corgi/Play Test/Ability Tuning이 이 에셋을 선택한다.
///
/// - 플레이 중에 인스펙터에서 바꾸면 다음 프레임부터 바로 반영되고, **플레이를 꺼도 값이 남는다**(씬 오브젝트와 달리 에셋은 되돌아가지 않는다).
///   디스크에는 Ctrl+S(또는 File/Save Project)로 저장되고, 이 에셋을 커밋하면 수치가 확정된다.
/// - 능력 컴포넌트(<see cref="PlayerColorBloom"/> 등)는 PlayerInput이 실행 중에 붙여서 인스펙터 값이 저장되지 않으므로, 조정할 수치는 여기에 둔다.
/// - 새 능력에 조정할 수치가 생기면 [Serializable] 묶음 클래스를 하나 더하고 이 클래스에 필드로 단다.
/// - 에셋이 없으면 코드 기본값(아래 필드 초기값)으로 동작한다.
/// </summary>
[CreateAssetMenu(menuName = "Corgi/Ability Tuning", fileName = "AbilityTuning")]
public class AbilityTuning : ScriptableObject
{
	/// <summary>Resources.Load 경로(Assets/Resources/ 아래, 확장자 없음).</summary>
	public const string ResourcePath = "AbilityTuning";

	/// <summary>에셋 위치. 에디터 메뉴가 없을 때 이 자리에 만든다.</summary>
	public const string AssetPath = "Assets/Resources/AbilityTuning.asset";

	[Tooltip("색 번짐(슬라임 합류 뒤 F). 반경을 바꾸면 이미 만든 방의 퍼즐 거리도 달라진다(레벨 가이드의 4.9칸).")]
	public ColorBloomTuning colorBloom = new ColorBloomTuning();

	private static AbilityTuning s_current;

	/// <summary>지금 쓰는 수치. 에셋이 없으면 코드 기본값으로 만든 임시 인스턴스.</summary>
	public static AbilityTuning Current
	{
		get
		{
			if (s_current == null)
			{
				s_current = Resources.Load<AbilityTuning>(ResourcePath);
				if (s_current == null)
				{
					s_current = CreateInstance<AbilityTuning>();
					s_current.hideFlags = HideFlags.DontSave;
					Debug.LogWarning("[AbilityTuning] " + AssetPath + "이 없어 코드 기본값을 씁니다. 메뉴 Tools/Corgi/Play Test/Ability Tuning으로 만들 수 있습니다.");
				}
			}

			return s_current;
		}
	}
}

/// <summary>색 번짐 수치. 읽는 곳은 <see cref="PlayerColorBloom"/>이다. 진행도는 progress.md 3-10, 3-36장.</summary>
[Serializable]
public class ColorBloomTuning
{
	[Header("반경")]
	[Tooltip("번짐이 퍼지는 최대 반경(월드 유닛, 타일 1칸 = 1). 사물이 깨어나는 경계(색이 닿았다고 보는 선)다. 가장자리 부드러움은 이 선의 양쪽에 걸리므로, 부드러움을 바꿔도 이 경계는 움직이지 않는다. 거리는 코기 콜라이더 중심 기준이다.")]
	[Min(0.5f)] public float maxRadius = 4.9f;

	[Tooltip("번짐 가장자리가 회색에서 색으로 섞이는 폭(월드 유닛). 경계(최대 반경) 양쪽으로 절반씩 걸린다. 좁을수록 또렷한 가장자리가 된다. 화면에 그려지는 단계 수는 InnerWorldColorRestore 머티리얼의 Bloom Edge Steps.")]
	[Min(0.05f)] public float edgeSoftness = 0.3f;

	[Tooltip("누르고 나서 최대 반경까지 퍼지는 시간(초). 길수록 파동이 천천히 나간다.")]
	[Min(0.05f)] public float expandSeconds = 0.4f;

	[Tooltip("퍼지는 곡선의 감속 정도. 1이면 일정한 속도, 클수록 처음에 빠르게 터지고 끝에서 천천히 멈춘다. 퍼즐 판정이 직선일 때보다 늦지 않으므로(1 이상) 올려도 어려워지지 않는다.")]
	[Range(1f, 5f)] public float expandEase = 2.5f;

	[Tooltip("끄거나 게이지가 다했을 때 반경이 줄어드는 시간(초).")]
	[Min(0.05f)] public float collapseSeconds = 0.25f;

	[Tooltip("줄어드는 곡선의 정도. 1이면 일정한 속도, 클수록 처음에는 천천히 줄다가 끝에서 한꺼번에 빨려 들어간다(퍼질 때의 반대). 1 이상이라 직선일 때보다 사물이 일찍 꺼지지 않는다.")]
	[Range(1f, 5f)] public float collapseEase = 2f;

	[Tooltip("번짐이 줄어드는 동안(그리고 막 퍼지기 시작할 때) 파동의 중심이 슬라임 쪽으로 모이는 정도(0~1). 0이면 항상 코기 중심. 반경이 작을 때만 크게 움직여서 큰 사물의 판정은 거의 달라지지 않는다.")]
	[Range(0f, 1f)] public float gatherToSlime = 1f;

	[Header("게이지")]
	[Tooltip("켜져 있을 때 가득 찬 게이지가 바닥나는 시간(초). 이 시간이 지나면 저절로 꺼진다.")]
	[Min(0.1f)] public float drainSeconds = 3.5f;

	[Tooltip("꺼져 있을 때 빈 게이지가 가득 차는 시간(초).")]
	[Min(0.1f)] public float rechargeSeconds = 6f;

	[Tooltip("꺼진 뒤 충전이 시작되기까지 기다리는 시간(초). 켰다 껐다 반복해도 이득이 없게 한다.")]
	[Min(0f)] public float rechargeDelay = 0.35f;

	[Tooltip("꺼진 뒤 다시 켜는 데 필요한 최소 게이지(0~1). 바닥에서 깜빡거리는 연타를 막는다.")]
	[Range(0f, 1f)] public float restartThreshold = 0.25f;

	[Header("연출")]
	[Tooltip("번짐이 퍼져 있는 동안 가장자리 띠의 세기(0~1). 퍼져 나가는 순간에는 항상 1이다.")]
	[Range(0f, 1f)] public float steadyRing = 0.3f;

	[Tooltip("가장자리 띠의 폭(월드 유닛, 타일 1칸 = 1). 가장자리 부드러움과는 따로 정한다. 색은 InnerWorldColorRestore 머티리얼의 Bloom Ring Color, 단계 수는 Bloom Ring Steps.")]
	[Min(0.05f)] public float ringWidth = WorldColorStateManager.DefaultBloomRingWidth;

	[Tooltip("게이지가 비었을 때 슬라임 빛 반경의 최소 배율(0~1). 0이면 완전히 사라진다.")]
	[Range(0f, 1f)] public float minGlowScale = 0.4f;

	[Header("꺼지기 전 깜빡임")]
	[Tooltip("남은 시간이 이만큼(초) 아래로 내려가면 번짐이 깜빡이기 시작한다. 0이면 깜빡이지 않는다. 게이지 전체 시간(Drain Seconds)보다 길면 켜자마자 깜빡인다.")]
	[Min(0f)] public float warnSeconds = 1f;

	[Tooltip("깜빡이기 시작할 때 한 박자(어두움 또는 밝음 하나)의 길이(초).")]
	[Min(0.02f)] public float blinkStartInterval = 0.18f;

	[Tooltip("꺼지기 직전 한 박자의 길이(초). 시작 값보다 짧으면 끝날수록 빨라진다.")]
	[Min(0.02f)] public float blinkEndInterval = 0.06f;

	[Tooltip("어두운 박자에 번짐 색이 남는 정도(0 = 회색, 1 = 깜빡이지 않음). 띠도 같이 어두워진다. 화면에만 영향이 있고, 사물이 깨어나는 판정은 실제로 꺼질 때까지 그대로다.")]
	[Range(0f, 1f)] public float blinkDimStrength = 0.35f;
}
