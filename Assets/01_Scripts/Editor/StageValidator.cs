#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class StageValidator
{
	[MenuItem("Tools/Corgi/Validate Current Stage")]
	public static void ValidateCurrentStage()
	{
		int warnings = 0;

		if (Object.FindFirstObjectByType<PlayerLogic>() == null)
		{
			Debug.LogWarning("[StageValidator] 현재 씬에 PlayerLogic이 없습니다.");
			warnings++;
		}

		if (Object.FindFirstObjectByType<ClearDoor>() == null)
		{
			Debug.LogWarning("[StageValidator] 현재 씬에 ClearDoor가 없습니다.");
			warnings++;
		}

		if (Object.FindFirstObjectByType<SwitchLogic>() == null)
		{
			Debug.LogWarning("[StageValidator] 현재 씬에 SwitchLogic이 없습니다.");
			warnings++;
		}

		if (warnings == 0)
		{
			Debug.Log("[StageValidator] 기본 체크 통과: 주요 오브젝트가 존재합니다.");
		}
		else
		{
			Debug.LogWarning($"[StageValidator] 기본 체크 완료: {warnings}개 경고가 있습니다.");
		}
	}
}
#endif
