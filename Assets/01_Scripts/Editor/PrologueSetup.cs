using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 프롤로그 씬(World/MainMenu/Menu_Prologue, progress.md 3-87장)을 만든다. 메뉴 Tools/Corgi/Menu/Build Prologue Scene.
/// 그림은 Tools/sprite_gen/make_prologue.py(방, 잠든 코기, z, 빛, 글 띠)와 메인 메뉴의 원더랜드 그림(TitleMenu/title_*.png), 기존 캐릭터 스프라이트다.
/// 그림 한 칸 = 캔버스 4단위(메인 메뉴와 같다). UI 도우미는 <see cref="TitleMenuSetup"/>의 것을 쓴다.
/// 만든 뒤 메인 메뉴(Menu_Title)의 처음부터가 이 씬으로 가게 한다(TitleMenu.newGameScene이 옛 Synopsis일 때만 바꾼다).
/// 다시 만들면 손으로 고친 배치와 글은 사라진다(글은 PrologueDirector의 기본값으로 돌아간다).
/// </summary>
public static class PrologueSetup
{
	public const string ScenePath = "Assets/00_Scenes/World/MainMenu/Menu_Prologue.unity";
	public const string SceneName = "Menu_Prologue";

	private const string ArtDir = "Assets/02_Resources/Sprites/UI/Prologue";
	private const string RiftDir = "Assets/02_Resources/Sprites/Props/RiftProps";
	private const string VillagerDir = "Assets/02_Resources/Sprites/Characters/Villagers";
	private const string JumpSheetPath = "Assets/ThirdParty/Corgi/Retro/Retro/Sprites/RetroCorgi/RetroCorgiJump.png";
	private const string PeacefulBgmPath = "Assets/02_Resources/Audio/Background/Synopsis/peacefulBGM.ogg";
	private const string RiftBgmPath = "Assets/02_Resources/Audio/Background/Synopsis/acuteBGM.ogg";
	private const string OldNewGameScene = "Synopsis";

	private const float Px = TitleMenuSetup.ArtPixel;
	private static readonly Vector3 LampCentre = new Vector3(356f, 141f);

	private static TMP_FontAsset _font;

	[MenuItem("Tools/Corgi/Menu/Build Prologue Scene")]
	public static void BuildFromMenu()
	{
		if (File.Exists(ScenePath) &&
			!EditorUtility.DisplayDialog("프롤로그 씬", ScenePath + "이(가) 이미 있습니다. 새로 만들어 덮어쓸까요? 손으로 고친 배치와 글은 사라집니다.", "덮어쓰기", "취소"))
		{
			return;
		}

		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
		{
			return;
		}

		Build();
		HookTitleMenu();
	}

	/// <summary>씬을 새로 만들어 저장한다. 열려 있던 씬은 닫힌다.</summary>
	public static void Build()
	{
		ImportArt();
		Material reveal = TitleMenuSetup.EnsureMaterial();
		_font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleMenuSetup.FontPath);

		Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
		Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

		GameObject init = AssetDatabase.LoadAssetAtPath<GameObject>(TitleMenuSetup.InitPrefabPath);
		if (init != null)
		{
			PrefabUtility.InstantiatePrefab(init, scene);
		}

		TitleMenuSetup.CreateCamera();
		Camera.main.backgroundColor = Color.black;
		InputSystemUIInputModule module = TitleMenuSetup.CreateEventSystem();

		GameObject canvasObject = new GameObject("PrologueCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		canvasObject.layer = 5;
		Canvas canvas = canvasObject.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		RectTransform canvasRect = (RectTransform)canvasObject.transform;
		PrologueDirector director = canvasObject.AddComponent<PrologueDirector>();
		SerializedObject so = new SerializedObject(director);

		RectTransform scenes = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect("Scenes", canvasRect));
		BuildRoom(scenes, so);
		BuildDream(scenes, reveal, so);

		Image flash = FullScreen("Flash", canvasRect, new Color(0.78f, 0.92f, 1f, 0f));
		Image blackout = FullScreen("Blackout", canvasRect, Color.black);
		BuildNarration(canvasRect, so);

		TitleMenuSetup.SetRef(so, "flash", flash);
		TitleMenuSetup.SetRef(so, "blackout", blackout);
		TitleMenuSetup.SetRef(so, "uiInputModule", module);
		TitleMenuSetup.SetRef(so, "peacefulBgm", AssetDatabase.LoadAssetAtPath<AudioClip>(PeacefulBgmPath));
		TitleMenuSetup.SetRef(so, "riftBgm", AssetDatabase.LoadAssetAtPath<AudioClip>(RiftBgmPath));
		so.ApplyModifiedPropertiesWithoutUndo();

		EditorSceneManager.SaveScene(scene, ScenePath);
		AddToBuildSettingsAfterTitle(ScenePath);
		Debug.Log("[PrologueSetup] Built " + ScenePath + ".");
	}

	// --- 1. 방 --------------------------------------------------------------------------------------------------------------------

	private static void BuildRoom(RectTransform parent, SerializedObject so)
	{
		RectTransform root = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect("RoomScene", parent));
		RectTransform art = ArtRoot("Art", root, 0f);

		Image room = TitleMenuSetup.NewImage("Room", art, LoadArt("prologue_room"), Vector2.zero, Vector2.zero);
		TitleMenuSetup.Stretch(room.rectTransform);

		RectTransform cast = TitleMenuSetup.NewRect("Characters", art);
		TitleMenuSetup.Place(cast, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, art.sizeDelta);

		// 장난감 친구들(그림 칸: 왼쪽 x, 아래 y). 스탠드에서 멀수록 어둡다.
		Toy(cast, "Yarn", VillagerSprite("yarn"), 176f, 212f);
		Toy(cast, "Bear", HubSprite("bear"), 212f, 209f);
		Toy(cast, "Blanket", HubSprite("blanket"), 232f, 202f);
		Toy(cast, "Crayon", VillagerSprite("crayon"), 456f, 96f);
		Toy(cast, "Duck", VillagerSprite("duck"), 482f, 96f);
		Toy(cast, "Robot", VillagerSprite("robot"), 478f, 164f);
		Toy(cast, "Dino", VillagerSprite("dino"), 424f, 207f);
		Toy(cast, "Flashlight", HubSprite("flashlight"), 376f, 205f);

		// 게임 속 코기의 웅크린 그림에서 눈을 감기고 발을 넣은 것(make_prologue.py). 아래 두 줄은 침대 앞 테두리에 가린다.
		Sprite[] sleep = { LoadArt("corgi_sleep_0"), LoadArt("corgi_sleep_1") };
		Image corgi = Toy(cast, "CorgiAsleep", sleep[0], 257f, 205f);
		corgi.gameObject.AddComponent<UISpriteAnimator>().Configure(sleep, 0.9f, 0f);

		Image front = TitleMenuSetup.NewImage("BedFront", art, LoadArt("prologue_room_front"), Vector2.zero, Vector2.zero);
		TitleMenuSetup.Stretch(front.rectTransform);

		// 슬라임 공: 처음에는 장난감처럼 가만히, 빛나기 시작하면 움직인다(빛은 그 뒤).
		Sprite[] slimeFrames = TitleMenuSetup.LoadFrames(TitleMenuSetup.SlimeDir, "slime_idle_", 6);
		Image glow = TitleMenuSetup.NewImage("SlimeGlow", art, LoadArt("prologue_glow"), new Vector2(40f, 40f) * Px, Centre(300f, 211f, 16f, 16f));
		Image slime = Toy(art, "SlimeBall", slimeFrames[0], 300f, 211f);

		RectTransform zOrigin = TitleMenuSetup.Point(art, "Z_Origin", 274f, 185f);
		List<Image> zs = new List<Image>();
		for (int i = 0; i < 3; i++)
		{
			int size = 4 + i;
			Image z = TitleMenuSetup.NewImage("Z" + i, art, LoadArt("prologue_z_" + i), new Vector2(size, size) * Px, zOrigin.anchoredPosition);
			zs.Add(z);
		}

		TitleMenuSetup.SetRef(so, "roomScene", root.gameObject);
		TitleMenuSetup.SetRef(so, "roomSlime", slime);
		TitleMenuSetup.SetRef(so, "roomSlimeGlow", glow);
		TitleMenuSetup.SetArray(so, "slimeIdleFrames", slimeFrames.Cast<Object>().ToArray());
		TitleMenuSetup.SetArray(so, "zLetters", zs.Cast<Object>().ToArray());
		TitleMenuSetup.SetRef(so, "zOrigin", zOrigin);
	}

	private static Image Toy(RectTransform parent, string name, Sprite sprite, float left, float bottom)
	{
		Vector2 size = sprite != null ? new Vector2(sprite.rect.width, sprite.rect.height) : new Vector2(16f, 16f);
		Image image = TitleMenuSetup.NewImage(name, parent, sprite, size * Px, Centre(left, bottom, size.x, size.y));
		image.color = RoomTint(left + size.x * 0.5f, bottom - size.y * 0.5f);
		return image;
	}

	/// <summary>방 그림의 스탠드 불빛과 같은 감쇠로 캐릭터를 어둡게(따뜻하게) 칠한다(make_prologue.py의 tint_for).</summary>
	private static Color RoomTint(float x, float y)
	{
		float dx = x - LampCentre.x;
		float dy = (y - LampCentre.y) * 1.55f;
		float d = Mathf.Sqrt(dx * dx + dy * dy);
		float lamp = Mathf.Pow(Mathf.Max(0f, 1f - d / 175f), 1.55f);
		float k = 0.42f + 0.58f * lamp;
		return new Color(Mathf.Min(1f, k * 1.08f), k * 0.95f, k * 0.86f, 1f);
	}

	// --- 2~4. 꿈 ------------------------------------------------------------------------------------------------------------------

	private static void BuildDream(RectTransform parent, Material reveal, SerializedObject so)
	{
		RectTransform root = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect("DreamScene", parent));
		RectTransform art = ArtRoot("Art", root, 80f);

		TitleMenuSetup.ArtLayer(art, "Sky", "title_sky", reveal);

		RawImage clouds = TitleMenuSetup.NewRect("Clouds", art).gameObject.AddComponent<RawImage>();
		Sprite cloudSprite = TitleMenuSetup.LoadSprite("title_clouds");
		clouds.texture = cloudSprite != null ? cloudSprite.texture : null;
		clouds.material = reveal;
		clouds.raycastTarget = false;
		TitleMenuSetup.Place(clouds.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f * Px), new Vector2(640f, 64f) * Px);
		clouds.rectTransform.pivot = new Vector2(0.5f, 1f);
		clouds.rectTransform.anchoredPosition = new Vector2(0f, -8f * Px);
		clouds.uvRect = new Rect(0f, 0f, 2f, 1f);

		// 하늘의 틈(초원, 동굴, 분홍 산맥 위). 회색이 되지 않는다(원래 색의 보라).
		RectTransform riftLayer = TitleMenuSetup.NewRect("Rifts", art);
		TitleMenuSetup.Place(riftLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, art.sizeDelta);
		Sprite[] riftFrames = TitleMenuSetup.LoadFrames(RiftDir, "rift_", 3);
		RectTransform[] rifts =
		{
			Rift(riftLayer, "Rift_Meadow", riftFrames, 196f, 76f),
			Rift(riftLayer, "Rift_Cave", riftFrames, 292f, 52f),
			Rift(riftLayer, "Rift_Pink", riftFrames, 520f, 46f),
		};

		TitleMenuSetup.ArtLayer(art, "Far", "title_far", reveal);
		TitleMenuSetup.ArtLayer(art, "Hills", "title_hills", reveal);
		TitleMenuSetup.ArtLayer(art, "Ground", "title_ground", reveal);

		RectTransform home = TitleMenuSetup.Point(art, "P_SlimeHome", 382f, 186f);

		// 등장인물(회색이 되지 않는다: 게임에서도 코기와 슬라임은 제 색이다).
		RectTransform cast = TitleMenuSetup.NewRect("Characters", art);
		TitleMenuSetup.Place(cast, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, art.sizeDelta);

		Dictionary<string, RectTransform> friends = new Dictionary<string, RectTransform>
		{
			{ "Yarn", Villager(cast, "yarn", 256f, 239f) },
			{ "Crayon", Villager(cast, "crayon", 282f, 238f) },
			{ "Sock", Villager(cast, "sock", 306f, 239f) },
			{ "Dino", Villager(cast, "dino", 332f, 238f) },
			{ "Dice", Villager(cast, "dice", 360f, 239f) },
			{ "Robot", Villager(cast, "robot", 386f, 238f) },
			{ "Duck", Villager(cast, "duck", 412f, 239f) },
			{ "Bear", Still(cast, "Bear", HubSprite("bear"), 474f, 228f) },
			{ "Flashlight", Still(cast, "Flashlight", HubSprite("flashlight"), 548f, 228f) },
			{ "Blanket", Still(cast, "Blanket", HubSprite("blanket"), 570f, 228f) },
		};

		Sprite[] corgiFrames = AssetDatabase.LoadAllAssetsAtPath(TitleMenuSetup.CorgiSheetPath).OfType<Sprite>()
			.OrderBy(sprite => int.TryParse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1), out int n) ? n : 0).ToArray();
		Image corgi = TitleMenuSetup.NewImage("Corgi", cast, corgiFrames.Length > 0 ? corgiFrames[0] : null, new Vector2(24f, 24f) * Px, Centre(500f, 228f, 24f, 24f));
		corgi.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // 왼쪽(세계 쪽)을 본다.
		corgi.gameObject.AddComponent<UISpriteAnimator>().Configure(corgiFrames, 6f, 1.2f);
		Sprite jump = AssetDatabase.LoadAllAssetsAtPath(JumpSheetPath).OfType<Sprite>()
			.OrderBy(sprite => int.TryParse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1), out int n) ? n : 0).FirstOrDefault();

		RectTransform slimeRoot = TitleMenuSetup.NewRect("Slime", cast);
		TitleMenuSetup.Place(slimeRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Centre(526f, 228f, 16f, 16f), new Vector2(16f, 16f) * Px);
		Image slimeGlow = TitleMenuSetup.NewImage("Glow", slimeRoot, LoadArt("prologue_glow"), new Vector2(40f, 40f) * Px, Vector2.zero);
		Sprite[] slimeFrames = TitleMenuSetup.LoadFrames(TitleMenuSetup.SlimeDir, "slime_idle_", 6);
		Image slime = TitleMenuSetup.NewImage("Body", slimeRoot, slimeFrames[0], new Vector2(16f, 16f) * Px, Vector2.zero);
		slime.gameObject.AddComponent<UISpriteAnimator>().Configure(slimeFrames, 8f, 0.4f);

		// 빨려 가는 차례(좌우를 섞는다)와 갈 틈(0 초원, 1 동굴, 2 분홍 산맥). 곰돌이·손전등·분홍 담요는 돌아오는 챕터의 틈으로.
		(string name, int rift)[] order =
		{
			("Yarn", 2), ("Bear", 0), ("Crayon", 0), ("Flashlight", 1), ("Sock", 0),
			("Duck", 1), ("Blanket", 2), ("Dice", 0), ("Robot", 1), ("Dino", 2),
		};

		TitleMenuSetup.SetRef(so, "dreamScene", root.gameObject);
		TitleMenuSetup.SetRef(so, "dreamArt", art);
		TitleMenuSetup.SetRef(so, "shakeTarget", art);
		TitleMenuSetup.SetArray(so, "cloudLayers", new Object[] { clouds });
		TitleMenuSetup.SetRef(so, "corgi", corgi);
		TitleMenuSetup.SetRef(so, "corgiJumpSprite", jump);
		TitleMenuSetup.SetRef(so, "dreamSlime", slimeRoot);
		TitleMenuSetup.SetRef(so, "dreamSlimeGlow", slimeGlow);
		TitleMenuSetup.SetRef(so, "slimeHome", home);
		TitleMenuSetup.SetArray(so, "friends", order.Select(entry => (Object)friends[entry.name]).ToArray());
		SerializedProperty riftIndex = so.FindProperty("friendRift");
		riftIndex.arraySize = order.Length;
		for (int i = 0; i < order.Length; i++)
		{
			riftIndex.GetArrayElementAtIndex(i).intValue = order[i].rift;
		}

		TitleMenuSetup.SetArray(so, "rifts", rifts.Cast<Object>().ToArray());
	}

	private static RectTransform Villager(RectTransform parent, string id, float left, float bottom)
	{
		Sprite[] frames = TitleMenuSetup.LoadFrames(VillagerDir, "villager_" + id + "_", 3);
		Image image = TitleMenuSetup.NewImage("Villager_" + id, parent, frames[0], new Vector2(24f, 24f) * Px, Centre(left, bottom, 24f, 24f));
		image.gameObject.AddComponent<UISpriteAnimator>().Configure(frames, 3f, 1.6f);
		return image.rectTransform;
	}

	private static RectTransform Still(RectTransform parent, string name, Sprite sprite, float left, float bottom)
	{
		return TitleMenuSetup.NewImage(name, parent, sprite, new Vector2(16f, 16f) * Px, Centre(left, bottom, 16f, 16f)).rectTransform;
	}

	private static RectTransform Rift(RectTransform parent, string name, Sprite[] frames, float centreX, float centreY)
	{
		Image image = TitleMenuSetup.NewImage(name, parent, frames[0], new Vector2(32f, 64f) * Px, TitleMenuSetup.Art(centreX, centreY));
		image.gameObject.AddComponent<UISpriteAnimator>().Configure(frames, 6f, 0f);
		return image.rectTransform;
	}

	// --- 글 ----------------------------------------------------------------------------------------------------------------------

	private static void BuildNarration(RectTransform canvas, SerializedObject so)
	{
		RectTransform groupRect = TitleMenuSetup.Stretch(TitleMenuSetup.NewRect("Narration", canvas));
		CanvasGroup group = groupRect.gameObject.AddComponent<CanvasGroup>();
		group.blocksRaycasts = false;
		group.interactable = false;

		Image band = TitleMenuSetup.NewImage("Band", groupRect, LoadArt("prologue_band"), Vector2.zero, Vector2.zero);
		TitleMenuSetup.Place(band.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 250f));
		band.rectTransform.pivot = new Vector2(0.5f, 0f);
		band.rectTransform.anchoredPosition = Vector2.zero;

		// 글은 화면 맨 아래(들판 주민의 발보다 아래)에 아래 맞춤으로 둔다. 두 줄이면 위로 자란다.
		TMP_Text text = TitleMenuSetup.NewText("Text", groupRect, string.Empty, 44f, new Color32(0xF4, 0xEF, 0xE0, 0xFF), TextAlignmentOptions.Bottom, new Vector2(1600f, 160f));
		ApplyFont(text);
		text.textWrappingMode = TextWrappingModes.Normal;
		text.lineSpacing = 18f;
		TitleMenuSetup.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1600f, 160f));
		text.rectTransform.pivot = new Vector2(0.5f, 0f);
		text.rectTransform.anchoredPosition = new Vector2(0f, 64f);

		TMP_Text hint = TitleMenuSetup.NewText("Hint", canvas, string.Empty, 24f, new Color(0.82f, 0.8f, 0.92f, 0.7f), TextAlignmentOptions.BottomRight, new Vector2(900f, 40f));
		ApplyFont(hint);
		TitleMenuSetup.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 28f), new Vector2(900f, 40f));
		hint.rectTransform.pivot = new Vector2(1f, 0f);
		hint.rectTransform.anchoredPosition = new Vector2(-40f, 28f);

		Image bar = TitleMenuSetup.NewImage("SkipBar", canvas, null, new Vector2(220f, 6f), Vector2.zero);
		bar.color = new Color(1f, 0.89f, 0.6f, 0.9f);
		TitleMenuSetup.Place(bar.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 76f), new Vector2(220f, 6f));
		bar.rectTransform.pivot = new Vector2(1f, 0f);
		bar.rectTransform.anchoredPosition = new Vector2(-40f, 76f);

		TitleMenuSetup.SetRef(so, "narration", text);
		TitleMenuSetup.SetRef(so, "narrationGroup", group);
		TitleMenuSetup.SetRef(so, "narrationBand", band);
		TitleMenuSetup.SetRef(so, "hint", hint);
		TitleMenuSetup.SetRef(so, "skipBar", bar.rectTransform);
	}

	private static void ApplyFont(TMP_Text text)
	{
		if (_font != null)
		{
			text.font = _font;
		}
	}

	// --- 메인 메뉴 연결 ------------------------------------------------------------------------------------------------------------

	/// <summary>메인 메뉴의 처음부터가 옛 시놉시스로 가고 있으면 이 씬으로 바꾼다(다른 값을 넣어 두었으면 그대로 둔다).</summary>
	public static void HookTitleMenu()
	{
		if (!File.Exists(TitleMenuSetup.ScenePath))
		{
			return;
		}

		Scene current = SceneManager.GetActiveScene();
		Scene title = EditorSceneManager.OpenScene(TitleMenuSetup.ScenePath, OpenSceneMode.Additive);
		bool changed = false;
		foreach (GameObject root in title.GetRootGameObjects())
		{
			foreach (TitleMenu menu in root.GetComponentsInChildren<TitleMenu>(true))
			{
				SerializedObject so = new SerializedObject(menu);
				SerializedProperty property = so.FindProperty("newGameScene");
				if (property != null && (property.stringValue == OldNewGameScene || string.IsNullOrEmpty(property.stringValue)))
				{
					property.stringValue = SceneName;
					so.ApplyModifiedPropertiesWithoutUndo();
					changed = true;
				}
			}
		}

		if (changed)
		{
			EditorSceneManager.MarkSceneDirty(title);
			EditorSceneManager.SaveScene(title);
			Debug.Log("[PrologueSetup] Menu_Title: 처음부터 → " + SceneName);
		}

		if (title != current)
		{
			EditorSceneManager.CloseScene(title, true);
		}
	}

	// --- 도우미 -------------------------------------------------------------------------------------------------------------------

	private static void ImportArt()
	{
		foreach (string path in Directory.GetFiles(ArtDir, "*.png"))
		{
			string assetPath = path.Replace('\\', '/');
			TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
			if (importer == null)
			{
				AssetDatabase.ImportAsset(assetPath);
				importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
				if (importer == null)
				{
					continue;
				}
			}

			importer.textureType = TextureImporterType.Sprite;
			importer.spriteImportMode = SpriteImportMode.Single;
			// 그림 한 칸 = 캔버스 4단위(메인 메뉴와 같다).
			importer.spritePixelsPerUnit = 25f;
			importer.filterMode = FilterMode.Point;
			importer.textureCompression = TextureImporterCompression.Uncompressed;
			importer.mipmapEnabled = false;
			importer.alphaIsTransparency = true;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.SaveAndReimport();
		}
	}

	private static RectTransform ArtRoot(string name, RectTransform parent, float offsetArtPixels)
	{
		RectTransform art = TitleMenuSetup.NewRect(name, parent);
		TitleMenuSetup.Place(art, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(offsetArtPixels * Px, 0f), new Vector2(640f, 270f) * Px);
		return art;
	}

	private static Image FullScreen(string name, RectTransform parent, Color color)
	{
		Image image = TitleMenuSetup.NewImage(name, parent, null, Vector2.zero, Vector2.zero);
		TitleMenuSetup.Stretch(image.rectTransform);
		image.color = color;
		return image;
	}

	/// <summary>그림 칸의 왼쪽 x, 아래 y와 크기로 스프라이트 가운데의 캔버스 위치.</summary>
	private static Vector2 Centre(float left, float bottom, float width, float height)
	{
		return TitleMenuSetup.Art(left + width * 0.5f, bottom - height * 0.5f);
	}

	private static Sprite LoadArt(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + name + ".png");
	}

	private static Sprite HubSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>(TitleMenuSetup.HubPropsDir + "/" + name + ".png");
	}

	private static Sprite VillagerSprite(string id)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>(VillagerDir + "/villager_" + id + "_0.png");
	}

	private static void AddToBuildSettingsAfterTitle(string path)
	{
		List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
		if (scenes.Any(s => s.path == path))
		{
			return;
		}

		int title = scenes.FindIndex(s => s.path == TitleMenuSetup.ScenePath);
		scenes.Insert(title >= 0 ? title + 1 : scenes.Count, new EditorBuildSettingsScene(path, true));
		EditorBuildSettings.scenes = scenes.ToArray();
	}
}
