using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 다른 씬(컷씬, 메뉴)을 바로 불러온다. 로딩 화면을 거치지 않으므로 앞에서 화면을 덮어 둔 뒤(보통 ScreenFadeOutStep) 쓴다.
/// 허브 꼭대기 문(Door_ToFinal)의 엔딩이 이것으로 엔딩 컷씬(Menu_Epilogue, progress.md 3-95장)으로 넘어간다.
/// 방(RoomExit)으로 가는 이동에는 쓰지 않는다(입구와 방 기억은 SceneTransitionManager.LoadRoom이 맡는다).
/// </summary>
[AddComponentMenu("Corgi/Story/Load Scene Step")]
public class LoadSceneStep : StoryStep
{
	[Tooltip("불러올 씬 이름(빌드 설정에 있어야 한다).")]
	[SerializeField] private string sceneName = "Menu_Epilogue";

	public override IEnumerator Run(StoryContext context)
	{
		if (string.IsNullOrEmpty(sceneName))
		{
			yield break;
		}

		if (!Application.CanStreamedLevelBeLoaded(sceneName))
		{
			Debug.LogError($"[LoadSceneStep] '{sceneName}' 씬이 빌드 설정에 없습니다.", this);
			yield break;
		}

		GameTime.ResetToNormal();
		SceneManager.LoadScene(sceneName);
	}
}
