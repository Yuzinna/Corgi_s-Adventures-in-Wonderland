using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 엔딩 컷씬 씬(World/MainMenu/Menu_Epilogue, progress.md 3-95장)을 만든다. 메뉴 Tools/Corgi/Menu/Build Epilogue Scene.
/// 프롤로그(<see cref="PrologueSetup"/>)와 같은 캔버스, 원더랜드(메인 메뉴와 같은 구도 -30, 틈은 감추고 원래 색), 글 띠, 코기 방 배치를 쓰고,
/// 방은 아침 그림(Tools/sprite_gen/make_epilogue.py: epilogue_room, epilogue_room_front, corgi_wake_0)으로 바꾼다.
/// 마지막 글("Thank you for Playing!")은 검은 막 위에 둔다. 허브 꼭대기 문(Door_ToFinal)의 LoadSceneStep이 이 씬을 부른다.
/// 다시 만들면 손으로 고친 배치와 글은 사라진다(글은 EpilogueDirector의 기본값으로 돌아간다).
/// </summary>
public static class EpilogueSetup
{
	public const string ScenePath = "Assets/00_Scenes/World/MainMenu/Menu_Epilogue.unity";
	public const string SceneName = "Menu_Epilogue";

	private const string ArtDir = "Assets/02_Resources/Sprites/UI/Epilogue";
	private const string EndingBgmPath = "Assets/02_Resources/Audio/Background/Ending/Ending 1.mp3";
	private static readonly Vector2 Window = new Vector2(192f, 90f);

	[MenuItem("Tools/Corgi/Menu/Build Epilogue Scene")]
	public static void BuildFromMenu()
	{
		if (File.Exists(ScenePath) &&
			!EditorUtility.DisplayDialog("엔딩 컷씬", ScenePath + "이(가) 이미 있습니다. 새로 만들어 덮어쓸까요? 손으로 고친 배치와 글은 사라집니다.", "덮어쓰기", "취소"))
		{
			return;
		}

		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
		{
			return;
		}

		Build();
	}

	/// <summary>씬을 새로 만들어 저장하고 빌드 설정에서 프롤로그 뒤에 넣는다. 열려 있던 씬은 닫힌다.</summary>
	public static void Build()
	{
		PrologueSetup.ImportArt(PrologueSetup.ArtDir);
		PrologueSetup.ImportArt(ArtDir);
		Material reveal = TitleMenuSetup.EnsureMaterial();
		Scene scene = PrologueSetup.NewStorybookScene(ScenePath, "EpilogueCanvas", out RectTransform canvasRect, out InputSystemUIInputModule module);
		EpilogueDirector director = canvasRect.gameObject.AddComponent<EpilogueDirector>();
		SerializedObject so = new SerializedObject(director);

		RectTransform scenes = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect("Scenes", canvasRect));
		BuildMorningRoom(scenes, so);
		PrologueSetup.BuildDream(scenes, reveal, so, PrologueSetup.DreamPanTitle);

		PrologueSetup.BuildScreens(canvasRect, so, module);
		BuildThanks(canvasRect, so);
		TitleMenuSetup.SetRef(so, "endingBgm", AssetDatabase.LoadAssetAtPath<AudioClip>(EndingBgmPath));
		so.ApplyModifiedPropertiesWithoutUndo();

		EditorSceneManager.SaveScene(scene, ScenePath);
		PrologueSetup.AddToBuildSettingsAfter(ScenePath, PrologueSetup.ScenePath);
		Debug.Log("[EpilogueSetup] Built " + ScenePath + ".");
	}

	private static void BuildMorningRoom(RectTransform parent, SerializedObject so)
	{
		PrologueSetup.RoomParts room = PrologueSetup.BuildRoomBase(parent, LoadArt("epilogue_room"), LoadArt("epilogue_room_front"), MorningTint);
		room.Corgi.gameObject.name = "Corgi";

		Sprite[] sleep = { PrologueSetup.LoadArt("corgi_sleep_0"), PrologueSetup.LoadArt("corgi_sleep_1") };
		Sprite[] stand = AssetDatabase.LoadAllAssetsAtPath(TitleMenuSetup.CorgiSheetPath).OfType<Sprite>()
			.OrderBy(sprite => int.TryParse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1), out int n) ? n : 0).ToArray();

		TitleMenuSetup.SetRef(so, "roomScene", room.Root.gameObject);
		TitleMenuSetup.SetRef(so, "roomSlime", room.Slime);
		TitleMenuSetup.SetRef(so, "roomSlimeGlow", room.SlimeGlow);
		TitleMenuSetup.SetArray(so, "slimeIdleFrames", room.SlimeFrames.Cast<Object>().ToArray());
		TitleMenuSetup.SetRef(so, "roomCorgi", room.Corgi);
		TitleMenuSetup.SetArray(so, "sleepFrames", sleep.Cast<Object>().ToArray());
		TitleMenuSetup.SetRef(so, "wakeSprite", LoadArt("corgi_wake_0"));
		TitleMenuSetup.SetArray(so, "standFrames", stand.Cast<Object>().ToArray());
	}

	/// <summary>아침 햇살 속의 캐릭터 색: 창 쪽이 조금 더 밝다(make_epilogue.py의 tint_for_day).</summary>
	private static Color MorningTint(float x, float y)
	{
		float dx = x - Window.x;
		float dy = (y - Window.y) * 1.2f;
		float d = Mathf.Sqrt(dx * dx + dy * dy);
		float k = 0.84f + 0.16f * Mathf.Max(0f, 1f - d / 230f);
		return new Color(Mathf.Min(1f, k * 1.02f), k * 0.99f, k * 0.95f, 1f);
	}

	/// <summary>검은 막 위의 마지막 글. 감독이 화면 아래에서 가운데로 올린다.</summary>
	private static void BuildThanks(RectTransform canvas, SerializedObject so)
	{
		TMP_Text text = TitleMenuSetup.NewText("Thanks", canvas, "Thank you for Playing!", 88f, new Color32(0xF4, 0xEF, 0xE0, 0xFF), TextAlignmentOptions.Center, new Vector2(1600f, 160f));
		PrologueSetup.ApplyFont(text);
		TitleMenuSetup.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -620f), new Vector2(1600f, 160f));
		text.alpha = 0f;

		// 조작 안내와 건너뛰기 막대보다 아래(먼저) 그린다: 마지막 글 동안 둘은 감춘다.
		Transform hint = canvas.Find("Hint");
		if (hint != null)
		{
			text.transform.SetSiblingIndex(hint.GetSiblingIndex());
		}

		TitleMenuSetup.SetRef(so, "thanksText", text);
	}

	private static Sprite LoadArt(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + name + ".png");
	}
}
