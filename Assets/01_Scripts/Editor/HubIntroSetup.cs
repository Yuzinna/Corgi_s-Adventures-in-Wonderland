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
