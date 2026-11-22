using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// M1 검증용 디버그 도구. _Test 씬에 빈 오브젝트로 붙여서 쓴다. 에디터와 개발 빌드에서만 동작한다.
///   F5: 현재 상태를 저장 / F9: 저장을 불러오고 씬 다시 로드 / F8: 메모리와 저장 파일 초기화 후 씬 다시 로드
///   F6: 슬라임 동료 합류 플래그(companion_slime_joined) 토글
/// 화면 왼쪽 위에 켜진 플래그와 카운터를 표시한다.
/// </summary>
public class ExplorationDebugTools : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
	[SerializeField] private string debugSavePointId = "debug";

	private string _message = string.Empty;
	private readonly StringBuilder _builder = new StringBuilder();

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
		_builder.AppendLine("[F5] 저장  [F9] 불러오기  [F8] 초기화  [F6] 슬라임 동료 합류 토글");
		if (!string.IsNullOrEmpty(_message))
		{
			_builder.AppendLine(_message);
		}

		_builder.AppendLine($"세이브 파일: {(SaveSystem.Exists() ? "있음" : "없음")}");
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
	}
#endif
}
