using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 허브에 처음 들어올 때의 연출(이벤트)을 Hub_Village에 조립하는 도구. 메뉴: Tools/Corgi/Events/Add Hub Intro.
/// 튜토리얼을 지나 허브에 처음 오면 카메라가 허브 맨 위에서 코기까지 내려오고, 그동안 게임 로고 "이상한 나라의 코기"가 떴다 사라진다.
///
/// 만드는 것: HubRoom/HubIntro = StoryEvent(방이 시작될 때, 한 번만, 끝나면 숨김, 코기 잠금)
///   + 1_Logo(ShowImageStep: 로고, 기다리지 않음) + 2_CameraPan(CameraPanStep: 방 맨 위 → 코기, 6초).
/// 로고 그림은 Tools/sprite_gen/make_title_logo.py가 만든 Assets/02_Resources/Sprites/UI/TitleLogo.png(허브처럼 회색 처리한 그림)이고, 임포트 설정(Point, 무압축)도 맞춘다.
/// 이미 HubIntro가 있으면 만들지 않는다. 만든 뒤 씬을 저장한다. 시간과 위치는 만든 오브젝트의 인스펙터에서 바꾼다.
/// </summary>
public static class HubIntroSetup
{
	private const string Tag = "[HubIntroSetup] ";
	private const string HubSceneName = "Hub_Village";
	private const string LogoPath = "Assets/02_Resources/Sprites/UI/TitleLogo.png";

	[MenuItem("Tools/Corgi/Events/Add Hub Intro")]
	public static void AddHubIntro()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != HubSceneName)
		{
			Debug.LogError(Tag + $"{HubSceneName} 씬을 열고(활성 씬) 다시 실행하세요. 지금 활성 씬: {scene.name}");
			return;
		}

		Sprite logo = ConfigureAndLoadLogo();
		if (logo == null)
		{
			Debug.LogError(Tag + $"로고 그림이 없습니다: {LogoPath} (python -B Tools/sprite_gen/make_title_logo.py {LogoPath} 로 생성)");
			return;
		}

		Transform hubRoom = null;
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			if (root.name == "HubRoom")
			{
				hubRoom = root.transform;
				break;
			}
		}

		if (hubRoom == null)
		{
			Debug.LogError(Tag + "HubRoom을 찾지 못했습니다.");
			return;
		}

		if (hubRoom.Find("HubIntro") != null)
		{
			Debug.Log(Tag + "이미 HubRoom/HubIntro가 있습니다. 새로 만들지 않았습니다.");
			return;
		}

		GameObject intro = new GameObject("HubIntro");
		Undo.RegisterCreatedObjectUndo(intro, "Add Hub Intro");
		intro.transform.SetParent(hubRoom, false);

		StoryEvent storyEvent = intro.AddComponent<StoryEvent>();
		SerializedObject so = new SerializedObject(storyEvent);
		so.FindProperty("trigger").enumValueIndex = (int)StoryTrigger.RoomStart;
		so.FindProperty("once").enumValueIndex = (int)StoryOnce.Persistent;
		so.FindProperty("hideWhenDone").boolValue = true;
		so.FindProperty("lockPlayer").boolValue = true;
		so.ApplyModifiedPropertiesWithoutUndo();

		GameObject logoStep = new GameObject("1_Logo");
		logoStep.transform.SetParent(intro.transform, false);
		ShowImageStep show = logoStep.AddComponent<ShowImageStep>();
		SerializedObject s = new SerializedObject(show);
		s.FindProperty("image").objectReferenceValue = logo;
		s.ApplyModifiedPropertiesWithoutUndo();

		GameObject panStep = new GameObject("2_CameraPan");
		panStep.transform.SetParent(intro.transform, false);
		panStep.AddComponent<CameraPanStep>();

		EditorSceneManager.MarkSceneDirty(scene);
		Selection.activeGameObject = intro;
		Debug.Log(Tag + "HubRoom/HubIntro를 만들었습니다. 씬을 저장하세요. 허브에 처음 들어올 때 한 번만 나온다(다시 보려면 새 게임).");
	}

	/// <summary>
	/// 슬라임 없이 허브를 지나 초원으로 가지 못하게 하는 강제 합류 이벤트를 Hub_Village에 조립한다. 메뉴: Tools/Corgi/Events/Add Forced Slime Meeting.
	/// 허브에 슬라임 없이 들어오면(어느 문으로 오든) 첫 입장 연출(HubIntro)이 끝나기를 기다렸다가 슬라임 공이 코기 앞으로 다가와 합류한다.
	/// 만드는 것: HubRoom/HubEvents/SlimeMeeting_Forced = StoryEvent(방이 시작될 때, companion_slime_joined가 없을 때만, 코기 잠금)
	///   + 1_WaitForIntro(WaitForOtherEventsStep) + 2_SlimeMeeting(SlimeMeetingStep → HubRoom/Village/Slime_Meeting).
	/// 이미 있으면 만들지 않는다. 만든 뒤 씬을 저장한다.
	/// </summary>
	[MenuItem("Tools/Corgi/Events/Add Forced Slime Meeting")]
	public static void AddForcedSlimeMeeting()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != HubSceneName)
		{
			Debug.LogError(Tag + $"{HubSceneName} 씬을 열고(활성 씬) 다시 실행하세요. 지금 활성 씬: {scene.name}");
			return;
		}

		if (BuildForcedSlimeMeeting(scene))
		{
			EditorSceneManager.MarkSceneDirty(scene);
			Debug.Log(Tag + "HubRoom/HubEvents/SlimeMeeting_Forced를 만들었습니다. 씬을 저장하세요.");
		}
	}

	/// <summary>배치 모드용(-executeMethod HubIntroSetup.AddForcedSlimeMeetingBatch): Hub_Village를 열어 강제 합류 이벤트를 조립하고 저장한다.</summary>
	public static void AddForcedSlimeMeetingBatch()
	{
		string path = null;
		foreach (string guid in AssetDatabase.FindAssets($"t:Scene {HubSceneName}"))
		{
			string candidate = AssetDatabase.GUIDToAssetPath(guid);
			if (System.IO.Path.GetFileNameWithoutExtension(candidate) == HubSceneName)
			{
				path = candidate;
				break;
			}
		}

		if (path == null)
		{
			Debug.LogError(Tag + $"{HubSceneName} 씬을 찾지 못했습니다.");
			EditorApplication.Exit(1);
			return;
		}

		Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
		BuildForcedSlimeMeeting(scene);
		bool saved = EditorSceneManager.SaveScene(scene);
		Debug.Log(Tag + $"배치 조립 끝, 저장 {(saved ? "성공" : "실패")}: {path}");
		EditorApplication.Exit(saved ? 0 : 1);
	}

	private static bool BuildForcedSlimeMeeting(Scene scene)
	{
		Transform hubRoom = null;
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			if (root.name == "HubRoom")
			{
				hubRoom = root.transform;
				break;
			}
		}

		Transform slime = hubRoom != null ? hubRoom.Find("Village/Slime_Meeting") : null;
		SlimeMeeting meeting = slime != null ? slime.GetComponent<SlimeMeeting>() : null;
		if (meeting == null)
		{
			Debug.LogError(Tag + "HubRoom/Village/Slime_Meeting(SlimeMeeting)을 찾지 못했습니다.");
			return false;
		}

		Transform events = hubRoom.Find("HubEvents");
		if (events == null)
		{
			GameObject group = new GameObject("HubEvents");
			Undo.RegisterCreatedObjectUndo(group, "Add Hub Events");
			group.transform.SetParent(hubRoom, false);
			events = group.transform;
		}

		if (events.Find("SlimeMeeting_Forced") != null)
		{
			Debug.Log(Tag + "이미 HubRoom/HubEvents/SlimeMeeting_Forced가 있습니다. 새로 만들지 않았습니다.");
			return false;
		}

		GameObject go = new GameObject("SlimeMeeting_Forced");
		Undo.RegisterCreatedObjectUndo(go, "Add Forced Slime Meeting");
		go.transform.SetParent(events, false);

		StoryEvent storyEvent = go.AddComponent<StoryEvent>();
		// StoryEvent.Reset이 상호작용 레이어로 바꾸는데, E로 시작하지 않는 이벤트는 E 대상으로 잡히지 않게 기본 레이어로 둔다.
		go.layer = 0;
		SerializedObject so = new SerializedObject(storyEvent);
		so.FindProperty("trigger").enumValueIndex = (int)StoryTrigger.RoomStart;
		SerializedProperty forbids = so.FindProperty("forbidsFlags");
		forbids.arraySize = 1;
		forbids.GetArrayElementAtIndex(0).stringValue = FlagIds.CompanionSlimeJoined;
		so.FindProperty("requiresFlags").arraySize = 0;
		so.FindProperty("once").enumValueIndex = (int)StoryOnce.None;
		so.FindProperty("hideWhenDone").boolValue = false;
		so.FindProperty("lockPlayer").boolValue = true;
		so.ApplyModifiedPropertiesWithoutUndo();

		GameObject waitStep = new GameObject("1_WaitForIntro");
		waitStep.transform.SetParent(go.transform, false);
		waitStep.AddComponent<WaitForOtherEventsStep>();

		GameObject meetStep = new GameObject("2_SlimeMeeting");
		meetStep.transform.SetParent(go.transform, false);
		SlimeMeetingStep step = meetStep.AddComponent<SlimeMeetingStep>();
		SerializedObject s = new SerializedObject(step);
		s.FindProperty("meeting").objectReferenceValue = meeting;
		s.ApplyModifiedPropertiesWithoutUndo();

		Selection.activeGameObject = go;
		return true;
	}

	private static Sprite ConfigureAndLoadLogo()
	{
		TextureImporter importer = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
		if (importer == null)
		{
			return null;
		}

		bool dirty = importer.textureType != TextureImporterType.Sprite
			|| importer.spriteImportMode != SpriteImportMode.Single
			|| importer.filterMode != FilterMode.Point
			|| importer.textureCompression != TextureImporterCompression.Uncompressed
			|| importer.mipmapEnabled
			|| !importer.alphaIsTransparency;
		if (dirty)
		{
			importer.textureType = TextureImporterType.Sprite;
			importer.spriteImportMode = SpriteImportMode.Single;
			importer.filterMode = FilterMode.Point;
			importer.textureCompression = TextureImporterCompression.Uncompressed;
			importer.mipmapEnabled = false;
			importer.alphaIsTransparency = true;
			importer.SaveAndReimport();
		}

		return AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
	}
}
