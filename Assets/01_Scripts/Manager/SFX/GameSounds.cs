using System;
using UnityEngine;

/// <summary>
/// 어디서나 같은 효과음을 모은 에셋 하나(<c>Assets/Resources/GameSounds.asset</c>, progress.md 3-97장). 메뉴 Tools/Corgi/Play Test/Game Sounds가 이 에셋을 선택한다.
/// 능력(거꾸로 발바닥, 색 번짐), 세이브, 문, 대화창, 능력 획득, 주민 구출, 색 장치(수정, 수정 문, 이동 발판, 색 사물), 틈과 허브의 색 연출처럼
/// 프리팹마다 칸을 두기 어렵거나 어디서나 같은 소리를 여기서 고른다. 칸을 비우면 그 소리는 나지 않는다.
/// 장치마다 소리가 다른 것(레버, 쇠창살, 승강기, 위험물)은 지금처럼 그 프리팹의 칸에 둔다.
/// 소리는 <see cref="SfxManager"/>로 내므로 설정의 효과음 음량을 따른다. 시험 방은 World/_Test/Test_Sounds.
/// </summary>
[CreateAssetMenu(menuName = "Corgi/Game Sounds", fileName = "GameSounds")]
public class GameSounds : ScriptableObject
{
	/// <summary>Resources.Load 경로(Assets/Resources/ 아래, 확장자 없음).</summary>
	public const string ResourcePath = "GameSounds";

	/// <summary>에셋 위치. 에디터 메뉴가 없을 때 이 자리에 만든다.</summary>
	public const string AssetPath = "Assets/Resources/GameSounds.asset";

	/// <summary>소리 하나: 파일, 크기, 앞쪽 무음을 건너뛸 시작 위치.</summary>
	[Serializable]
	public class Sound
	{
		public AudioClip clip;

		[Range(0f, 1f)] public float volume = 1f;

		[Tooltip("앞쪽 무음을 건너뛰고 이 위치(초)부터 낸다. 보통 0.")]
		[Min(0f)] public float startAt;

		[NonSerialized] private float _lastPlayed = -100f;

		public void Play()
		{
			if (clip != null && SfxManager.Instance != null)
			{
				SfxManager.Instance.PlaySfx(clip, volume, startAt);
				_lastPlayed = Time.unscaledTime;
			}
		}

		/// <summary>마지막으로 낸 뒤 interval초가 지났을 때만 낸다(한꺼번에 여러 사물이 바뀔 때).</summary>
		public void PlayAtMostEvery(float interval)
		{
			if (Time.unscaledTime - _lastPlayed >= interval)
			{
				Play();
			}
		}
	}

	[Header("능력")]
	[Tooltip("거꾸로 발바닥으로 중력이 뒤집힐 때(천장으로, 바닥으로 모두).")]
	public Sound gravityFlip = new Sound();

	[Tooltip("색 번짐을 켤 때.")]
	public Sound bloomOn = new Sound();

	[Tooltip("색 번짐이 꺼질 때(직접 끄거나 게이지가 다했을 때).")]
	public Sound bloomOff = new Sound();

	[Tooltip("색 번짐을 쓸 수 없을 때(이 방에서 다 썼거나 쓸 수 없는 곳).")]
	public Sound bloomDenied = new Sound();

	[Tooltip("새 능력을 얻을 때(능력 줍기, 능력 획득 단계, 슬라임 합류).")]
	public Sound abilityGet = new Sound();

	[Header("진행")]
	[Tooltip("세이브 포인트에서 저장했을 때.")]
	public Sound save = new Sound();

	[Tooltip("잃어버린 주민을 찾았을 때(마을로 돌아가며 n/10 알림이 뜰 때).")]
	public Sound villagerRescued = new Sound();

	[Header("문")]
	[Tooltip("문(E로 들어가는 출구)으로 다른 방에 갈 때. 화면 가장자리 통로는 소리가 없다.")]
	public Sound doorEnter = new Sound();

	[Tooltip("닫힌 문이나 통로에 들어가려 했을 때(문이 흔들릴 때).")]
	public Sound doorLocked = new Sound();

	[Header("대화창")]
	[Tooltip("E로 다음 줄로 넘기거나 창을 닫을 때.")]
	public Sound dialogueNext = new Sound();

	[Tooltip("글자가 나오는 동안 몇 글자마다 한 번 나는 소리. 비우면 조용히 나온다.")]
	public Sound dialogueType = new Sound();

	[Tooltip("글자 소리(Dialogue Type)를 몇 글자마다 낼지. 띄어쓰기는 세지 않는다.")]
	[Min(1)] public int typeEveryCharacters = 2;

	[Header("색 장치")]
	[Tooltip("색 수정이 켜질 때(빛을 다 받았을 때).")]
	public Sound crystalOn = new Sound();

	[Tooltip("색 수정이 꺼질 때(Hold 수정에서 빛이 떠났을 때).")]
	public Sound crystalOff = new Sound();

	[Tooltip("수정 문(PoweredGate)이 열리기 시작할 때.")]
	public Sound poweredGateOpen = new Sound();

	[Tooltip("수정 문이 닫히기 시작할 때.")]
	public Sound poweredGateClose = new Sound();

	[Tooltip("이동 발판(PoweredMover)이 움직이기 시작할 때.")]
	public Sound moverStart = new Sound();

	[Tooltip("이동 발판이 멈출 때.")]
	public Sound moverStop = new Sound();

	[Tooltip("색이 닿아 사물이 깨어날 때(색 발판이 나타남, 회색 벽이 사라짐). 한꺼번에 여러 개가 바뀌어도 Color Object Interval 안에는 한 번만.")]
	public Sound colorObjectWake = new Sound();

	[Tooltip("색이 떠나 사물이 돌아갈 때(색 발판이 사라짐, 회색 벽이 돌아옴).")]
	public Sound colorObjectSleep = new Sound();

	[Tooltip("색 사물 소리를 다시 낼 수 있는 가장 짧은 간격(초).")]
	[Min(0f)] public float colorObjectInterval = 0.15f;

	[Header("틈과 허브")]
	[Tooltip("슬라임이 틈을 막는 순간.")]
	public Sound riftSeal = new Sound();

	[Tooltip("색의 파동이 퍼질 때(틈을 막을 때, 허브 전체에 색이 돌아올 때).")]
	public Sound colorWave = new Sound();

	[Tooltip("허브의 문 둘레에 색이 돌아오는 원이 커질 때.")]
	public Sound colorReveal = new Sound();

	[Tooltip("지역의 색이 돌아왔다는 알림이 뜰 때(틈을 막은 뒤).")]
	public Sound areaRestored = new Sound();

	private static GameSounds s_current;

	/// <summary>지금 쓰는 소리 모음. 에셋이 없으면 소리가 없는 임시 인스턴스.</summary>
	public static GameSounds Current
	{
		get
		{
			if (s_current == null)
			{
				s_current = Resources.Load<GameSounds>(ResourcePath);
				if (s_current == null)
				{
					s_current = CreateInstance<GameSounds>();
					s_current.hideFlags = HideFlags.DontSave;
					Debug.LogWarning("[GameSounds] " + AssetPath + "이 없어 이 효과음들을 내지 않습니다. 메뉴 Tools/Corgi/Play Test/Game Sounds로 만들 수 있습니다.");
				}
			}

			return s_current;
		}
	}

	/// <summary>모음에서 소리 하나를 골라 낸다. 예: <c>GameSounds.Play(s =&gt; s.save)</c>.</summary>
	public static void Play(Func<GameSounds, Sound> pick)
	{
		Sound sound = pick != null ? pick(Current) : null;
		sound?.Play();
	}

	/// <summary>여러 사물이 한꺼번에 바뀌는 소리(색 사물): <see cref="colorObjectInterval"/> 안에는 한 번만 낸다.</summary>
	public static void PlayLimited(Func<GameSounds, Sound> pick)
	{
		GameSounds sounds = Current;
		Sound sound = pick != null ? pick(sounds) : null;
		sound?.PlayAtMostEvery(sounds.colorObjectInterval);
	}
}
