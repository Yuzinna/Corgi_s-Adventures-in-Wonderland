using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메뉴 Tools/Corgi/Menu/Build World Pause Menu: PauseCanvas 프리팹 안에 탐험형 방의 일시정지 메뉴(<see cref="WorldPauseMenu"/>, progress.md 3-94장)를 만든다.
/// 메인 메뉴(<see cref="TitleMenuSetup"/>)의 UI 도우미와 설정 창, 확인 창을 그대로 써서 모양이 같다. 다시 실행하면 WorldPause를 지우고 새로 만든다
/// (WorldPause 안을 손으로 고친 것은 사라진다).
/// 예전 화면(PausePanel: 스테이지 번호, 음량 막대)은 옛 맵(Last/)이 쓰므로 지우지 않고, 프리팹에서는 꺼 둔다(일시정지할 때만 켜진다).
/// 그래서 씬마다 일시정지 캔버스(Canvas)를 켜 둬도 씬 뷰에 화면 크기의 UI가 보이거나 클릭에 걸리지 않는다.
/// </summary>
public static class PauseMenuSetup
{
	public const string PrefabPath = "Assets/04_Prefabs/GameInit/PauseCanvas.prefab";
	private const string MenuName = "WorldPause";
	private const int SortingOrder = 420;   // HudOverlay(400) 위, DialogueBox(450) 아래
	private const float IconBox = 64f;

	[MenuItem("Tools/Corgi/Menu/Build World Pause Menu")]
	public static void Build()
	{
		TitleMenuSetup.LoadStyle();
		GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
		try
		{
			Transform old = root.transform.Find(MenuName);
			if (old != null)
			{
				Object.DestroyImmediate(old.gameObject);
			}

			PauseMenuLogic logic = root.GetComponent<PauseMenuLogic>();
			if (logic == null)
			{
				Debug.LogError("[PauseMenuSetup] PauseMenuLogic이 없습니다: " + PrefabPath);
				return;
			}

			WorldPauseMenu menu = BuildMenu((RectTransform)root.transform);

			SerializedObject logicSo = new SerializedObject(logic);
			TitleMenuSetup.SetRef(logicSo, "worldMenu", menu);
			logicSo.ApplyModifiedPropertiesWithoutUndo();

			// 예전 화면은 일시정지할 때만 켜진다(PauseMenuLogic.ShowMenu). 프리팹에서 꺼 두면 씬 뷰를 가리지 않는다.
			if (logic.pauseMenuUI != null)
			{
				logic.pauseMenuUI.SetActive(false);
			}

			menu.gameObject.SetActive(false);
			PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
			Debug.Log("[PauseMenuSetup] " + PrefabPath + "에 일시정지 메뉴(" + MenuName + ")를 만들었습니다.");
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	private static WorldPauseMenu BuildMenu(RectTransform canvas)
	{
		RectTransform root = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect(MenuName, canvas));
		Canvas sub = root.gameObject.AddComponent<Canvas>();
		sub.overrideSorting = true;
		sub.sortingOrder = SortingOrder;
		root.gameObject.AddComponent<GraphicRaycaster>();
		CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
		group.alpha = 0f;
		group.interactable = false;
		group.blocksRaycasts = false;
		WorldPauseMenu menu = root.gameObject.AddComponent<WorldPauseMenu>();

		Image dim = TitleMenuSetup.NewImage("Dim", root, null, Vector2.zero, Vector2.zero);
		dim.color = new Color(0.03f, 0.03f, 0.08f, 0.78f);
		dim.raycastTarget = true;
		TitleMenuSetup.Stretch(dim.rectTransform);

		RectTransform window = TitleMenuSetup.Window(root, new Vector2(900f, 660f));

		TMP_Text title = TitleMenuSetup.NewText("Title", window, "일시정지", 56f, TitleSelectable.SelectedColor, TextAlignmentOptions.Center, new Vector2(600f, 76f));
		TitleMenuSetup.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(600f, 76f));
		Divider(window, -128f);

		// 찾은 주민: 수와 얼굴 칸(찾으면 원래 그림, 못 찾으면 그림자).
		TMP_Text count = TitleMenuSetup.NewText("VillagerCount", window, "찾은 주민  0 / 10", 36f, TitleMenuSetup.InfoColor, TextAlignmentOptions.Center, new Vector2(760f, 50f));
		TitleMenuSetup.Place(count.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -176f), new Vector2(760f, 50f));

		int total = LostVillagerSetup.Villagers.Count;
		RectTransform row = TitleMenuSetup.NewRect("Villagers", window);
		float spacing = 10f;
		float rowWidth = total * (IconBox + 8f) + (total - 1) * spacing;
		TitleMenuSetup.Place(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -256f), new Vector2(rowWidth, IconBox + 8f));
		Image[] icons = new Image[total];
		for (int i = 0; i < total; i++)
		{
			LostVillagerSetup.Villager villager = LostVillagerSetup.Villagers[i];
			float x = -rowWidth * 0.5f + (IconBox + 8f) * 0.5f + i * (IconBox + 8f + spacing);
			Image slot = TitleMenuSetup.NewImage("Slot_" + villager.Key, row, null, new Vector2(IconBox + 8f, IconBox + 8f), new Vector2(x, 0f));
			slot.color = new Color(0.95f, 0.9f, 0.78f, 0.07f);

			Sprite sprite = LostVillagerSetup.PortraitSprite(villager);
			icons[i] = TitleMenuSetup.NewImage("Icon", slot.rectTransform, sprite, PixelSize(sprite), Vector2.zero);
			icons[i].preserveAspect = true;
		}

		Divider(window, -320f);

		Button resume = TitleMenuSetup.SelectableRow<Button>(window, "Resume", "이어하기", 42f, new Vector2(420f, 62f), new Vector2(0.5f, 1f), new Vector2(0f, -352f), 8f);
		Button settings = TitleMenuSetup.SelectableRow<Button>(window, "Settings", "설정", 42f, new Vector2(420f, 62f), new Vector2(0.5f, 1f), new Vector2(0f, -426f), 8f);
		Button mainMenu = TitleMenuSetup.SelectableRow<Button>(window, "MainMenu", "메인 메뉴로", 42f, new Vector2(420f, 62f), new Vector2(0.5f, 1f), new Vector2(0f, -500f), 8f);

		TMP_Text hint = TitleMenuSetup.NewText("Hint", root, "↑↓ 고르기     Enter 결정     Esc 돌아가기", 26f, TitleMenuSetup.DimColor, TextAlignmentOptions.BottomRight, new Vector2(1000f, 40f));
		TitleMenuSetup.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-56f, 36f), new Vector2(1000f, 40f));
		hint.rectTransform.pivot = new Vector2(1f, 0f);
		hint.rectTransform.anchoredPosition = new Vector2(-56f, 36f);

		RectTransform panels = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect("Panels", root));
		TitleSettingsPanel settingsPanel = TitleMenuSetup.BuildSettingsPanel(panels);
		TitleConfirmDialog confirm = TitleMenuSetup.BuildConfirmDialog(panels);
		HidePanel(settingsPanel);
		HidePanel(confirm);

		SerializedObject so = new SerializedObject(menu);
		TitleMenuSetup.SetRef(so, "window", window.gameObject);
		TitleMenuSetup.SetRef(so, "resumeButton", resume);
		TitleMenuSetup.SetRef(so, "settingsButton", settings);
		TitleMenuSetup.SetRef(so, "mainMenuButton", mainMenu);
		TitleMenuSetup.SetRef(so, "villagerCount", count);
		TitleMenuSetup.SetArray(so, "villagerIcons", icons.Cast<Object>().ToArray());
		TitleMenuSetup.SetRef(so, "settingsPanel", settingsPanel);
		TitleMenuSetup.SetRef(so, "confirmDialog", confirm);
		TitleMenuSetup.SetRef(so, "moveSound", AssetDatabase.LoadAssetAtPath<AudioClip>(TitleMenuSetup.MoveSoundPath));
		TitleMenuSetup.SetRef(so, "confirmSound", AssetDatabase.LoadAssetAtPath<AudioClip>(TitleMenuSetup.ConfirmSoundPath));
		so.ApplyModifiedPropertiesWithoutUndo();
		return menu;
	}

	private static void Divider(RectTransform window, float y)
	{
		Image divider = TitleMenuSetup.NewImage("Divider", window, null, new Vector2(780f, 4f), Vector2.zero);
		divider.color = new Color(0.95f, 0.9f, 0.78f, 0.35f);
		TitleMenuSetup.Place(divider.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(780f, 4f));
	}

	// 도트 그림이 고르게 보이도록 칸(64) 안에 들어가는 가장 큰 정수 배율로 키운다.
	private static Vector2 PixelSize(Sprite sprite)
	{
		if (sprite == null)
		{
			return new Vector2(IconBox, IconBox);
		}

		Rect rect = sprite.rect;
		float largest = Mathf.Max(1f, Mathf.Max(rect.width, rect.height));
		float scale = Mathf.Max(1f, Mathf.Floor(IconBox / largest));
		return new Vector2(rect.width * scale, rect.height * scale);
	}

	private static void HidePanel(TitlePanel panel)
	{
		CanvasGroup group = panel.GetComponent<CanvasGroup>();
		if (group != null)
		{
			group.alpha = 0f;
			group.interactable = false;
			group.blocksRaycasts = false;
		}

		panel.gameObject.SetActive(false);
	}
}
