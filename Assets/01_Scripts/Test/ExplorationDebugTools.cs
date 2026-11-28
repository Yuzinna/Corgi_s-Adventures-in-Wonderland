using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// M1 검증용 디버그 도구. _Test 씬에 빈 오브젝트로 붙여서 쓴다. 에디터와 개발 빌드에서만 동작한다.
///   F5: 현재 상태를 저장 / F9: 저장을 불러오고 씬 다시 로드 / F8: 메모리와 저장 파일 초기화 후 씬 다시 로드
///   F6: 슬라임 동료 합류 플래그(companion_slime_joined) 토글
///   F7: 능력 '거꾸로 발바닥'(ability_gravity_flip) 토글 / F3: 초원 클리어 플래그(area_meadow_restored) 토글
/// 화면 왼쪽 위에 켜진 플래그와 카운터를 표시한다.
/// </summary>
public class ExplorationDebugTools : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
	[SerializeField] private string debugSavePointId = "debug";

	[Header("슬라임 동료")]
	[Tooltip("켜면 플레이 시작과 동시에 슬라임이 합류한 상태가 됩니다. 허브 없이 슬라임을 확인하는 테스트 씬용입니다. 끄면 F6으로 직접 켜야 슬라임이 보입니다.")]
	[SerializeField] private bool startWithSlimeJoined;

	[Header("능력과 진행")]
	[Tooltip("켜면 플레이 시작과 동시에 거꾸로 발바닥(중력 반전)을 가진 상태가 됩니다. 능력 획득 전의 길을 건너뛰고 확인할 때 씁니다.")]
	[SerializeField] private bool startWithGravityFlip;

	private string _message = string.Empty;
	private readonly StringBuilder _builder = new StringBuilder();
	private GUIStyle _statusStyle;

	private void Start()
	{
		if (startWithSlimeJoined)
		{
			GameFlags.Set(FlagIds.CompanionSlimeJoined);
		}

		if (startWithGravityFlip)
		{
			PlayerAbilities.Grant(AbilityIds.GravityFlip);
		}
	}

	private void Update()
	{
		Keyboard keyboard = Keyboard.current;
		if (keyboard == null)
		{
			return;
		}

		if (keyboard.f5Key.wasPressedThisFrame)
		{
			bool saved = GameSession.SaveAtSavePoint(SceneManager.GetActiveScene().name, debugSavePointId);
			_message = saved ? "저장 완료" : "저장 실패(콘솔 확인)";
		}
		else if (keyboard.f9Key.wasPressedThisFrame)
		{
			if (GameSession.LoadFromDisk())
			{
				SceneManager.LoadScene(SceneManager.GetActiveScene().name);
			}
			else
			{
				_message = "불러올 세이브가 없음";
			}
		}
		else if (keyboard.f8Key.wasPressedThisFrame)
		{
			GameSession.Reset();
			SaveSystem.Delete();
			SceneManager.LoadScene(SceneManager.GetActiveScene().name);
		}
		else if (keyboard.f7Key.wasPressedThisFrame)
		{
			if (PlayerAbilities.Has(AbilityIds.GravityFlip))
			{
				PlayerAbilities.Revoke(AbilityIds.GravityFlip);
				_message = "능력 거꾸로 발바닥: 해제";
			}
			else
			{
				PlayerAbilities.Grant(AbilityIds.GravityFlip);
				_message = "능력 거꾸로 발바닥: 획득 (화살표 표시 위에서 E)";
			}
		}
		else if (keyboard.f3Key.wasPressedThisFrame)
		{
			if (GameFlags.Has(FlagIds.AreaMeadowRestored))
			{
				GameFlags.Clear(FlagIds.AreaMeadowRestored);
				_message = "초원 클리어: 해제";
			}
			else
			{
				GameFlags.Set(FlagIds.AreaMeadowRestored);
				_message = "초원 클리어: 켜짐";
			}
		}
		else if (keyboard.f6Key.wasPressedThisFrame)
		{
			// 허브 없이 슬라임 동료 합류 상태를 켜고 끈다.
			if (GameFlags.Has(FlagIds.CompanionSlimeJoined))
			{
				GameFlags.Clear(FlagIds.CompanionSlimeJoined);
				_message = "슬라임 동료: 합류 해제";
			}
			else
			{
				GameFlags.Set(FlagIds.CompanionSlimeJoined);
				_message = "슬라임 동료: 합류";
			}
		}
	}

	private void OnGUI()
	{
		_builder.Clear();
		_builder.AppendLine("[F5] 저장  [F9] 불러오기  [F8] 초기화  [F6] 슬라임 동료 합류 토글  [F7] 거꾸로 발바닥 토글  [F3] 초원 클리어 토글");
		if (!string.IsNullOrEmpty(_message))
		{
			_builder.AppendLine(_message);
		}

		_builder.AppendLine($"세이브 파일: {(SaveSystem.Exists() ? "있음" : "없음")}");
		_builder.AppendLine("능력: " + (GameSession.Abilities.Count == 0 ? "없음" : string.Join(", ", GameSession.Abilities)));
		_builder.AppendLine("플래그:");
		foreach (string flag in GameSession.Flags.ExportFlags())
		{
			_builder.AppendLine("  " + flag);
		}

		foreach (IntFlag counter in GameSession.Flags.ExportCounters())
		{
			_builder.AppendLine($"  {counter.id} = {counter.value}");
		}

		GUI.Label(new Rect(10f, 10f, 700f, 600f), _builder.ToString());

		// 슬라임은 합류 플래그가 켜져야만 보이므로, 지금 상태와 켜는 방법을 큰 글씨로 계속 보여준다.
		if (_statusStyle == null)
		{
			_statusStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
			_statusStyle.normal.textColor = Color.yellow;
		}

		bool joined = GameFlags.Has(FlagIds.CompanionSlimeJoined);
		string status = joined
			? "슬라임 동료: 합류함 (F6으로 해제)"
			: "슬라임 동료: 아직 합류 전이라 안 보임 — 게임 뷰를 클릭한 뒤 F6";
		GUI.Label(new Rect(10f, Screen.height - 44f, Screen.width - 20f, 40f), status, _statusStyle);
	}
#endif
}
