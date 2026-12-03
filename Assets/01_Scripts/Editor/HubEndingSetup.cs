using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 허브(Hub_Village)에 색이 돌아오는 연출, 마지막 인사, 엔딩을 조립하는 도구(progress.md 3-84장). 메뉴: Tools/Corgi/Events/Add Hub Color And Ending.
///
/// 흐름
///  1) 초원·동굴을 되찾고 허브에 오면 그 지역 문(초원 = 왼쪽 Door_ToChapter1, 동굴 = 아래층 가운데 Door_ToMeadowStart2) 둘레에 색이 돌아온다(그대로 남음).
///  2) 분홍 산맥까지 되찾으면 오른쪽 Door_ToChapter3 둘레에 색이 돌아온 뒤, 그 문에서 색의 파동이 허브 전체로 퍼져 허브가 영구 컬러가 된다.
///  3) 이어서 카메라가 마을을 비추고 주민들과 마지막 인사(대화창) → 꼭대기 문을 보여 준다.
///  4) 꼭대기 Door_ToFinal은 최종 지역(Final_C01) 대신 엔딩: 화면이 흐려지며 검어지고 → 엔딩 컷씬(Menu_Epilogue, 3-95장. 끝에 "Thank you for Playing!") → 메인 메뉴.
///
/// 만드는 것
///  - HubRoom/HubColor/DoorColor_{Meadow,Cave,PinkMountain}: FlagColorGlow + ColorGlow(꺼 둠).
///  - HubRoom/HubEvents/HubColor_Meadow, HubColor_Cave, HubColor_All, HubFarewell: StoryEvent(FlagOn)과 단계들. 앞 연출을 본 플래그를 조건으로 넣어 차례대로만 나온다.
///  - HubRoom/HubEvents/KeeperHint_Meadow, KeeperHint_Cave: 지역 색 연출 바로 뒤 불의 지기가 먼저 말을 걸어 다음 목적지를 알려 준다(3-92장, 메뉴 Add Keeper Hints로 따로 더할 수 있다).
///  - Door_ToFinal: RoomExit를 지우고 StoryEvent(Interact) + ScreenFadeOutStep, SaveGameStep(마을 화톳불 SavePoint_Village에 저장, 3-96장), WaitStep, LoadSceneStep(Menu_Epilogue).
///    이미 있는 엔딩 문에 SaveGameStep만 없으면 그것만 더한다.
///  - 주민 넷(곰돌이, 손전등, 분홍 담요, 불의 지기)의 NpcDialogue 맨 앞에 "작별 뒤" 대사.
/// 이미 있는 것은 건너뛴다(다시 실행해도 겹치지 않는다). 만든 뒤 씬을 저장한다. 대사와 시간은 만든 오브젝트의 인스펙터에서 고친다.
/// </summary>
public static class HubEndingSetup
{
	private const string Tag = "[HubEndingSetup] ";
	private const string HubSceneName = "Hub_Village";
	private const string FarewellLabel = "작별 뒤";
	private const string VillageSavePointPath = "SavePoints/SavePoint_Village";

	[MenuItem("Tools/Corgi/Events/Add Hub Color And Ending")]
	public static void AddAll()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != HubSceneName)
		{
			Debug.LogError(Tag + $"{HubSceneName} 씬을 열고(활성 씬) 다시 실행하세요. 지금 활성 씬: {scene.name}");
			return;
		}

		Transform hubRoom = FindRoot(scene, "HubRoom");
		Transform doors = hubRoom != null ? hubRoom.Find("Doors") : null;
		Transform residents = hubRoom != null ? hubRoom.Find("Residents") : null;
		if (doors == null || residents == null)
		{
			Debug.LogError(Tag + "HubRoom/Doors 또는 HubRoom/Residents를 찾지 못했습니다.");
			return;
		}

		Transform meadowDoor = doors.Find("Door_ToChapter1");
		Transform caveDoor = doors.Find("Door_ToMeadowStart2");
		Transform pinkDoor = doors.Find("Door_ToChapter3");
		Transform finalDoor = doors.Find("Door_ToFinal");
		Transform bear = residents.Find("Resident_Bear/Bear");
		Transform flashlight = residents.Find("Resident_Flashlight/LampOn/Flashlight");
		Transform blanket = residents.Find("Resident_Blanket/Blanket");
		Transform keeper = residents.Find("Keeper");
		if (meadowDoor == null || caveDoor == null || pinkDoor == null || finalDoor == null
			|| bear == null || flashlight == null || blanket == null || keeper == null)
		{
			Debug.LogError(Tag + "문 넷(Door_ToChapter1, Door_ToMeadowStart2, Door_ToChapter3, Door_ToFinal) 또는 주민 넷(Bear, Flashlight, Blanket, Keeper)을 찾지 못했습니다.");
			return;
		}

		// 1) 문 둘레의 색
		Transform colorRoot = Group(hubRoom, "HubColor");
		FlagColorGlow meadowGlow = DoorGlow(colorRoot, "DoorColor_Meadow", meadowDoor, FlagIds.HubMeadowColorShown);
		FlagColorGlow caveGlow = DoorGlow(colorRoot, "DoorColor_Cave", caveDoor, FlagIds.HubCaveColorShown);
		FlagColorGlow pinkGlow = DoorGlow(colorRoot, "DoorColor_PinkMountain", pinkDoor, FlagIds.HubPinkMountainColorShown);

		// 2) 이벤트
		Transform events = Group(hubRoom, "HubEvents");
		BuildDoorColorEvent(events, "HubColor_Meadow", meadowGlow, meadowDoor, "초원의 색이 마을로 돌아왔다",
			new[] { FlagIds.AreaMeadowRestored },
			FlagIds.HubMeadowColorShown);
		BuildDoorColorEvent(events, "HubColor_Cave", caveGlow, caveDoor, "동굴의 색이 마을로 돌아왔다",
			new[] { FlagIds.AreaCaveRestored, FlagIds.HubMeadowColorShown },
			FlagIds.HubCaveColorShown);
		BuildAllColorEvent(events, pinkGlow, pinkDoor);
		BuildFarewellEvent(events, keeper, bear, flashlight, blanket, finalDoor);

		// 3) 엔딩 문
		Transform villageSave = hubRoom.Find(VillageSavePointPath);
		BuildEndingDoor(finalDoor, villageSave != null ? villageSave.GetComponent<RoomSavePoint>() : null);

		// 4) 주민의 작별 뒤 대사
		AddFarewellStage(bear, new[] { "이제 가는 거지? …괜찮아.", "푹신한 곰 인형은 언제나 네 편이야." });
		AddFarewellStage(flashlight, new[] { "길이 어두우면 나를 떠올려.", "내가 비춰 줄게." });
		AddFarewellStage(blanket, new[] { "…잘 다녀와… 포근하게 기다릴게…" });
		AddFarewellStage(keeper, new[] { "가 보렴, 코기.", "다시 꿈을 꾸는 밤이면 언제든 놀러 오렴. 우리는 늘 여기 있을 테니." });

		// 5) 지역을 되찾고 돌아오면 불의 지기가 먼저 말을 걸어 다음 목적지를 알려 준다
		BuildKeeperHints(hubRoom, events);

		EditorSceneManager.MarkSceneDirty(scene);
		Debug.Log(Tag + "허브의 색 연출, 마지막 인사, 엔딩 문을 조립했습니다. 씬을 저장하세요.");
	}

	/// <summary>
	/// 불의 지기의 다음 목적지 안내만 더한다(progress.md 3-92장). 초원을 되찾고 허브에 오면 초원 색 연출 바로 뒤에, 동굴을 되찾고 오면 동굴 색 연출 바로 뒤에
	/// 불의 지기(HubRoom/Village/Prop_Keeper)가 먼저 말을 건다. 이미 있는 이벤트는 건너뛴다.
	/// </summary>
	[MenuItem("Tools/Corgi/Events/Add Keeper Hints")]
	public static void AddKeeperHints()
	{
		Scene scene = SceneManager.GetActiveScene();
		if (scene.name != HubSceneName)
		{
			Debug.LogError(Tag + $"{HubSceneName} 씬을 열고(활성 씬) 다시 실행하세요. 지금 활성 씬: {scene.name}");
			return;
		}

		Transform hubRoom = FindRoot(scene, "HubRoom");
		if (hubRoom == null)
		{
			Debug.LogError(Tag + "HubRoom을 찾지 못했습니다.");
			return;
		}

		if (BuildKeeperHints(hubRoom, Group(hubRoom, "HubEvents")))
		{
			EditorSceneManager.MarkSceneDirty(scene);
			Debug.Log(Tag + "불의 지기의 다음 목적지 안내(KeeperHint_Meadow, KeeperHint_Cave)를 조립했습니다. 씬을 저장하세요.");
		}
	}

	// ------------------------------------------------------------------ 불의 지기의 다음 목적지 안내

	private static bool BuildKeeperHints(Transform hubRoom, Transform events)
	{
		Transform keeperSprite = hubRoom.Find("Village/Prop_Keeper");
		Transform keeperNpc = hubRoom.Find("Residents/Keeper");
		Transform caveDoor = hubRoom.Find("Doors/Door_ToMeadowStart2");
		Transform pinkDoor = hubRoom.Find("Doors/Door_ToChapter3");
		if (keeperSprite == null || caveDoor == null || pinkDoor == null)
		{
			Debug.LogError(Tag + "불의 지기 그림(HubRoom/Village/Prop_Keeper) 또는 문(Door_ToMeadowStart2, Door_ToChapter3)을 찾지 못했습니다.");
			return false;
		}

		// 초원: 동굴로 가는 문(초원 통로로 가는 마을 문)이 불의 지기 바로 옆이라 대화 동안 둘을 함께 비춘다.
		Transform meadow = NewEvent(events, "KeeperHint_Meadow", StoryTrigger.FlagOn,
			new[] { FlagIds.AreaMeadowRestored, FlagIds.HubMeadowColorShown },
			new[] { FlagIds.NpcKeeperMeadowHintGiven, FlagIds.AreaCaveRestored });
		if (meadow != null)
		{
			SetFloat(AddStep<WaitStep>(meadow, "1_Wait"), "seconds", 0.6f);
			ConversationStep talk = AddStep<ConversationStep>(meadow, "2_Talk");
			SerializedObject so = new SerializedObject(talk);
			SerializedProperty turns = so.FindProperty("turns");
			turns.arraySize = 2;
			SetTurn(turns.GetArrayElementAtIndex(0), "불의 지기", keeperSprite,
				"…코기, 돌아왔구나. 초원에 초록빛이 돌아온 게 여기서도 보였다.",
				"곰돌이도 제 오두막으로 돌아왔어. 나중에 얼굴을 보여 주렴.",
				"다음은 동굴이다. 초원 통로 끝에 굳게 잠긴 문이 있었지?");
			SetTurn(turns.GetArrayElementAtIndex(1), "불의 지기", caveDoor,
				"초원의 색이 돌아왔으니 이제 그 문도 열렸을 거다.",
				"이 화톳불 옆 문으로 나가 보렴.");
			so.ApplyModifiedPropertiesWithoutUndo();

			ToastStep toast = AddStep<ToastStep>(meadow, "3_Toast");
			SetString(toast, "message", "다음 목적지: 동굴 (초원 통로 끝의 잠긴 문)");
			SetFloat(toast, "seconds", 4f);
			SetString(AddStep<SetFlagStep>(meadow, "4_SetFlag"), "flagId", FlagIds.NpcKeeperMeadowHintGiven);
		}

		// 동굴: 분홍 산맥 문은 큰 나무 중턱 오른쪽이라 대화가 끝난 뒤 카메라가 따로 보여 준다.
		Transform cave = NewEvent(events, "KeeperHint_Cave", StoryTrigger.FlagOn,
			new[] { FlagIds.AreaCaveRestored, FlagIds.HubCaveColorShown },
			new[] { FlagIds.NpcKeeperCaveHintGiven, FlagIds.AreaPinkMountainRestored });
		if (cave != null)
		{
			SetFloat(AddStep<WaitStep>(cave, "1_Wait"), "seconds", 0.6f);
			ConversationStep talk = AddStep<ConversationStep>(cave, "2_Talk");
			SerializedObject so = new SerializedObject(talk);
			SerializedProperty turns = so.FindProperty("turns");
			turns.arraySize = 1;
			SetTurn(turns.GetArrayElementAtIndex(0), "불의 지기", keeperSprite,
				"…동굴의 어둠이 걷혔구나. 손전등도 돌아왔다.",
				"마을이 한결 밝아졌어. 이제 하나 남았다.",
				"큰 나무 중턱, 오른쪽의 분홍 문이 열렸을 거다. 가지 발판을 타고 올라가 보렴.",
				"분홍 산맥에는 꺼지지 않는 불꽃과 곧게 뻗는 빛이 있다더구나. 잘 살피면 길이 보일 거다.");
			so.ApplyModifiedPropertiesWithoutUndo();

			CameraFocusStep showDoor = AddStep<CameraFocusStep>(cave, "3_ShowDoor");
			SetObject(showDoor, "target", pinkDoor);
			SetFloat(showDoor, "moveSeconds", 1.2f);
			SetFloat(showDoor, "holdSeconds", 1.6f);
			SetFloat(showDoor, "returnSeconds", 1f);

			ToastStep toast = AddStep<ToastStep>(cave, "4_Toast");
			SetString(toast, "message", "다음 목적지: 분홍 산맥 (큰 나무 중턱 오른쪽 문)");
			SetFloat(toast, "seconds", 4f);
			SetString(AddStep<SetFlagStep>(cave, "5_SetFlag"), "flagId", FlagIds.NpcKeeperCaveHintGiven);
		}

		// 나중에 직접 말을 걸어도 다음 목적지를 한 번 더 듣게 진행도 대사에 한 줄씩 붙인다.
		if (keeperNpc != null)
		{
			AppendStageLine(keeperNpc, "주민 1명", "동굴로 가는 문은 초원 통로 끝에 있다. 이 화톳불 옆 문으로 나가 보렴.");
			AppendStageLine(keeperNpc, "주민 2명", "분홍 산맥은 큰 나무 중턱, 오른쪽 문 너머다.");
		}

		return true;
	}

	/// <summary>label 묶음의 대사 끝에 line을 붙인다(이미 있으면 그대로).</summary>
	private static void AppendStageLine(Transform npcTransform, string label, string line)
	{
		NpcDialogue npc = npcTransform.GetComponent<NpcDialogue>();
		if (npc == null)
		{
			return;
		}

		SerializedObject so = new SerializedObject(npc);
		SerializedProperty stages = so.FindProperty("stages");
		for (int i = 0; i < stages.arraySize; i++)
		{
			SerializedProperty stage = stages.GetArrayElementAtIndex(i);
			if (stage.FindPropertyRelative("label").stringValue != label)
			{
				continue;
			}

			SerializedProperty lines = stage.FindPropertyRelative("lines");
			for (int k = 0; k < lines.arraySize; k++)
			{
				if (lines.GetArrayElementAtIndex(k).stringValue == line)
				{
					return;
				}
			}

			lines.arraySize++;
			lines.GetArrayElementAtIndex(lines.arraySize - 1).stringValue = line;
			so.ApplyModifiedProperties();
			return;
		}
	}

	// ------------------------------------------------------------------ 문 둘레의 색

	private static FlagColorGlow DoorGlow(Transform parent, string name, Transform door, string shownFlag)
	{
		Transform existing = parent.Find(name);
		if (existing != null)
		{
			return existing.GetComponent<FlagColorGlow>();
		}

		GameObject go = new GameObject(name);
		Undo.RegisterCreatedObjectUndo(go, "Add Hub Door Color");
		go.transform.SetParent(parent, false);
		// 문 그림(위·아래 두 칸)의 가운데.
		go.transform.position = door.position + new Vector3(0f, -0.5f, 0f);

		FlagColorGlow flagGlow = go.AddComponent<FlagColorGlow>();
		SetString(flagGlow, "shownFlagId", shownFlag);

		ColorGlow glow = go.GetComponent<ColorGlow>();
		SerializedObject so = new SerializedObject(glow);
		so.FindProperty("radius").floatValue = 6f;
		so.FindProperty("softness").floatValue = 1.5f;
		so.FindProperty("flicker").floatValue = 0.15f;
		so.FindProperty("flickerSpeed").floatValue = 1.2f;
		so.FindProperty("growSeconds").floatValue = 0f;
		so.ApplyModifiedPropertiesWithoutUndo();
		glow.enabled = false;
		return flagGlow;
	}

	// ------------------------------------------------------------------ 이벤트

	private static void BuildDoorColorEvent(Transform parent, string name, FlagColorGlow glow, Transform door, string toast, string[] requires, string shownFlag)
	{
		Transform evt = NewEvent(parent, name, StoryTrigger.FlagOn, requires, new[] { shownFlag });
		if (evt == null)
		{
			return;
		}

		SetFloat(AddStep<WaitStep>(evt, "1_Wait"), "seconds", 0.6f);
		AddReveal(evt, "2_Reveal", glow, door);
		ToastStep t = AddStep<ToastStep>(evt, "3_Toast");
		SetString(t, "message", toast);
		SetFloat(t, "seconds", 3f);
	}

	private static void BuildAllColorEvent(Transform parent, FlagColorGlow pinkGlow, Transform pinkDoor)
	{
		Transform evt = NewEvent(parent, "HubColor_All", StoryTrigger.FlagOn,
			new[]
			{
				FlagIds.AreaMeadowRestored, FlagIds.AreaCaveRestored, FlagIds.AreaPinkMountainRestored,
				FlagIds.HubMeadowColorShown, FlagIds.HubCaveColorShown,
			},
			new[] { FlagIds.HubColorRestored });
		if (evt == null)
		{
			return;
		}

		SetFloat(AddStep<WaitStep>(evt, "1_Wait"), "seconds", 0.6f);
		AddReveal(evt, "2_Reveal", pinkGlow, pinkDoor);

		ToastStep pinkToast = AddStep<ToastStep>(evt, "3_Toast");
		SetString(pinkToast, "message", "분홍 산맥의 색이 마을로 돌아왔다");
		SetFloat(pinkToast, "seconds", 3f);

		SetFloat(AddStep<WaitStep>(evt, "4_Wait"), "seconds", 1.5f);

		ToastStep allToast = AddStep<ToastStep>(evt, "5_Toast");
		SetString(allToast, "message", "세 곳의 색이 모두 모였다");
		SetFloat(allToast, "seconds", 3f);

		ColorWaveStep wave = AddStep<ColorWaveStep>(evt, "6_Wave");
		SetObject(wave, "center", pinkDoor);
		SetFloat(wave, "seconds", 4f);
		SetFloat(wave, "radius", 60f);
		SetFloat(wave, "softness", 4f);
		SetString(wave, "flagId", FlagIds.HubColorRestored);
	}

	private static void BuildFarewellEvent(Transform parent, Transform keeper, Transform bear, Transform flashlight, Transform blanket, Transform finalDoor)
	{
		Transform evt = NewEvent(parent, "HubFarewell", StoryTrigger.FlagOn,
			new[] { FlagIds.HubColorRestored },
			new[] { FlagIds.HubFarewellDone });
		if (evt == null)
		{
			return;
		}

		ToastStep colorToast = AddStep<ToastStep>(evt, "1_Toast");
		SetString(colorToast, "message", "원더랜드 마을에 색이 돌아왔다");
		SetFloat(colorToast, "seconds", 3f);

		SetFloat(AddStep<WaitStep>(evt, "2_Wait"), "seconds", 1.5f);

		ConversationStep talk = AddStep<ConversationStep>(evt, "3_Farewell");
		SerializedObject so = new SerializedObject(talk);
		SerializedProperty turns = so.FindProperty("turns");
		turns.arraySize = 6;
		SetTurn(turns.GetArrayElementAtIndex(0), "불의 지기", keeper, "…마을에 색이 모두 돌아왔군.", "이렇게 환한 마을은 정말 오랜만이야. 고맙다, 코기.");
		SetTurn(turns.GetArrayElementAtIndex(1), "곰돌이", bear, "코기! 이제 큰 나무 꼭대기로 가는 거야?", "…조금 쓸쓸하지만 괜찮아. 푹신한 곰 인형은 언제나 네 편이니까.");
		SetTurn(turns.GetArrayElementAtIndex(2), "손전등", flashlight, "이제 어두운 길도 무섭지 않지?", "그래도 무서워지면 나를 떠올려. 내가 비춰 줄게.");
		SetTurn(turns.GetArrayElementAtIndex(3), "분홍 담요", blanket, "…으음… 벌써 가는 거야…?", "잘 다녀와, 코기… 포근하게 기다리고 있을게…");
		SetTurn(turns.GetArrayElementAtIndex(4), "", null, "슬라임이 코기 어깨 위에서 통통 튄다.");
		SetTurn(turns.GetArrayElementAtIndex(5), "불의 지기", keeper, "큰 나무 꼭대기의 문이 열렸을 거다.", "저 문 너머가 네가 돌아갈 곳이야. 가 보렴, 코기.");
		so.ApplyModifiedPropertiesWithoutUndo();

		CameraFocusStep showDoor = AddStep<CameraFocusStep>(evt, "4_ShowDoor");
		SetObject(showDoor, "target", finalDoor);
		SetFloat(showDoor, "moveSeconds", 1.4f);
		SetFloat(showDoor, "holdSeconds", 1.8f);
		SetFloat(showDoor, "returnSeconds", 1.2f);

		ToastStep doorToast = AddStep<ToastStep>(evt, "5_Toast");
		SetString(doorToast, "message", "큰 나무 꼭대기의 문으로 가 보자");
		SetFloat(doorToast, "seconds", 3.5f);

		SetString(AddStep<SetFlagStep>(evt, "6_SetFlag"), "flagId", FlagIds.HubFarewellDone);
	}

	private static void BuildEndingDoor(Transform door, RoomSavePoint savePoint)
	{
		if (savePoint == null)
		{
			Debug.LogWarning(Tag + $"허브의 마을 화톳불 세이브 포인트(HubRoom/{VillageSavePointPath})를 찾지 못했습니다. 엔딩 문의 저장 단계(2_Save)에 세이브 포인트를 직접 넣으세요.");
		}

		if (door.GetComponent<StoryEvent>() != null)
		{
			EnsureEndingSave(door, savePoint);
			return;
		}

		RoomExit exit = door.GetComponent<RoomExit>();
		if (exit != null)
		{
			Undo.DestroyObjectImmediate(exit);
		}

		StoryEvent storyEvent = Undo.AddComponent<StoryEvent>(door.gameObject);
		SerializedObject so = new SerializedObject(storyEvent);
		so.FindProperty("trigger").enumValueIndex = (int)StoryTrigger.Interact;
		so.FindProperty("once").enumValueIndex = (int)StoryOnce.None;
		so.FindProperty("hideWhenDone").boolValue = false;
		so.FindProperty("lockPlayer").boolValue = true;
		so.ApplyModifiedPropertiesWithoutUndo();

		GameObject steps = new GameObject("EndingSteps");
		Undo.RegisterCreatedObjectUndo(steps, "Add Ending Steps");
		steps.transform.SetParent(door, false);

		ScreenFadeOutStep fade = AddStep<ScreenFadeOutStep>(steps.transform, "1_FadeOut");
		SetFloat(fade, "seconds", 3.5f);
		SetFloat(fade, "blur", 4.5f);

		// 화면이 덮인 뒤 저장한다: 엔딩 뒤 메인 메뉴의 배경이 이 세이브(허브에 색이 돌아옴)를 읽어 화면 전체 컬러가 된다.
		SetObject(AddStep<SaveGameStep>(steps.transform, "2_Save"), "savePoint", savePoint);

		SetFloat(AddStep<WaitStep>(steps.transform, "3_Wait"), "seconds", 1.2f);

		// 엔딩 컷씬(EpilogueDirector)이 곡과 마지막 글("Thank you for Playing!")을 맡는다.
		SetString(AddStep<LoadSceneStep>(steps.transform, "4_Epilogue"), "sceneName", EpilogueSetup.SceneName);
	}

	/// <summary>이미 조립한 엔딩 문(3-84장)에 저장 단계(3-96장)가 없으면 화면을 덮는 단계 바로 뒤에 더한다. 뒤 단계의 기본 이름 번호도 하나씩 민다.</summary>
	private static void EnsureEndingSave(Transform door, RoomSavePoint savePoint)
	{
		Transform steps = door.Find("EndingSteps");
		if (steps == null || steps.GetComponentInChildren<SaveGameStep>(true) != null)
		{
			Debug.Log(Tag + "Door_ToFinal에 이미 엔딩 단계가 있습니다. 엔딩 문은 건너뜁니다.");
			return;
		}

		ScreenFadeOutStep fade = steps.GetComponentInChildren<ScreenFadeOutStep>(true);
		int index = fade != null ? fade.transform.GetSiblingIndex() + 1 : 0;

		SaveGameStep save = AddStep<SaveGameStep>(steps, "2_Save");
		Undo.RegisterCreatedObjectUndo(save.gameObject, "Add Ending Save");
		save.transform.SetSiblingIndex(index);
		SetObject(save, "savePoint", savePoint);

		RenameStep(steps, "2_Wait", "3_Wait");
		RenameStep(steps, "3_Epilogue", "4_Epilogue");
		Debug.Log(Tag + "Door_ToFinal 엔딩 단계에 저장(2_Save, 마을 화톳불)을 더했습니다.");
	}

	private static void RenameStep(Transform steps, string from, string to)
	{
		Transform step = steps.Find(from);
		if (step != null)
		{
			Undo.RecordObject(step.gameObject, "Rename Ending Step");
			step.gameObject.name = to;
		}
	}

	// ------------------------------------------------------------------ 주민 대사

	private static void AddFarewellStage(Transform npcTransform, string[] lines)
	{
		NpcDialogue npc = npcTransform.GetComponent<NpcDialogue>();
		if (npc == null)
		{
			return;
		}

		SerializedObject so = new SerializedObject(npc);
		SerializedProperty stages = so.FindProperty("stages");
		for (int i = 0; i < stages.arraySize; i++)
		{
			if (stages.GetArrayElementAtIndex(i).FindPropertyRelative("label").stringValue == FarewellLabel)
			{
				return;
			}
		}

		// 맨 앞에 넣는다(위에서 처음 맞는 묶음이 나온다).
		stages.InsertArrayElementAtIndex(0);
		SerializedProperty stage = stages.GetArrayElementAtIndex(0);
		stage.FindPropertyRelative("label").stringValue = FarewellLabel;
		SetStrings(stage.FindPropertyRelative("requiresFlags"), new[] { FlagIds.HubFarewellDone });
		SetStrings(stage.FindPropertyRelative("forbidsFlags"), new string[0]);
		SetStrings(stage.FindPropertyRelative("lines"), lines);
		stage.FindPropertyRelative("setFlagAfter").stringValue = string.Empty;
		so.ApplyModifiedProperties();
	}

	// ------------------------------------------------------------------ 도우미

	private static Transform NewEvent(Transform parent, string name, StoryTrigger trigger, string[] requires, string[] forbids)
	{
		if (parent.Find(name) != null)
		{
			Debug.Log(Tag + $"이미 {name}이(가) 있습니다. 건너뜁니다.");
			return null;
		}

		GameObject go = new GameObject(name);
		Undo.RegisterCreatedObjectUndo(go, "Add Hub Event");
		go.transform.SetParent(parent, false);

		StoryEvent storyEvent = go.AddComponent<StoryEvent>();
		// StoryEvent.Reset이 상호작용 레이어로 바꾸는데, E로 시작하지 않는 이벤트는 E 대상으로 잡히지 않게 기본 레이어로 둔다.
		go.layer = 0;
		SerializedObject so = new SerializedObject(storyEvent);
		so.FindProperty("trigger").enumValueIndex = (int)trigger;
		SetStrings(so.FindProperty("requiresFlags"), requires);
		SetStrings(so.FindProperty("forbidsFlags"), forbids);
		so.FindProperty("once").enumValueIndex = (int)StoryOnce.None;
		so.FindProperty("hideWhenDone").boolValue = false;
		so.FindProperty("lockPlayer").boolValue = true;
		so.ApplyModifiedPropertiesWithoutUndo();
		return go.transform;
	}

	private static void AddReveal(Transform evt, string name, FlagColorGlow glow, Transform door)
	{
		ColorGlowRevealStep reveal = AddStep<ColorGlowRevealStep>(evt, name);
		SetObject(reveal, "target", glow);
		SetObject(reveal, "focus", door);
		SetFloat(reveal, "seconds", 2.5f);
		SetFloat(reveal, "holdAfter", 0.8f);
	}

	private static T AddStep<T>(Transform parent, string name) where T : StoryStep
	{
		GameObject go = new GameObject(name);
		go.transform.SetParent(parent, false);
		return go.AddComponent<T>();
	}

	private static Transform Group(Transform parent, string name)
	{
		Transform existing = parent.Find(name);
		if (existing != null)
		{
			return existing;
		}

		GameObject go = new GameObject(name);
		Undo.RegisterCreatedObjectUndo(go, "Add Hub Group");
		go.transform.SetParent(parent, false);
		return go.transform;
	}

	private static Transform FindRoot(Scene scene, string name)
	{
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			if (root.name == name)
			{
				return root.transform;
			}
		}

		return null;
	}

	private static void SetTurn(SerializedProperty turn, string speaker, Transform who, params string[] lines)
	{
		turn.FindPropertyRelative("speaker").stringValue = speaker;
		turn.FindPropertyRelative("who").objectReferenceValue = who;
		SetStrings(turn.FindPropertyRelative("lines"), lines);
	}

	private static void SetStrings(SerializedProperty array, string[] values)
	{
		array.arraySize = values.Length;
		for (int i = 0; i < values.Length; i++)
		{
			array.GetArrayElementAtIndex(i).stringValue = values[i];
		}
	}

	private static void SetString(Object target, string property, string value)
	{
		SerializedObject so = new SerializedObject(target);
		so.FindProperty(property).stringValue = value;
		so.ApplyModifiedPropertiesWithoutUndo();
	}

	private static void SetFloat(Object target, string property, float value)
	{
		SerializedObject so = new SerializedObject(target);
		so.FindProperty(property).floatValue = value;
		so.ApplyModifiedPropertiesWithoutUndo();
	}

	private static void SetObject(Object target, string property, Object value)
	{
		SerializedObject so = new SerializedObject(target);
		so.FindProperty(property).objectReferenceValue = value;
		so.ApplyModifiedPropertiesWithoutUndo();
	}
}
