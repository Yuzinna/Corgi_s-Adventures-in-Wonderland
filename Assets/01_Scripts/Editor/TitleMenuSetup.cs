using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 탐험형 메인 메뉴 씬(World/MainMenu/Menu_Title, progress.md 3-85장)을 만든다. 메뉴 Tools/Corgi/Menu/Build Title Scene.
/// 그림(Tools/sprite_gen/make_title_menu.py가 만든 Sprites/UI/TitleMenu)의 가져오기 설정을 맞추고, 씬을 새로 만들어 저장한 뒤 빌드 설정 맨 앞(게임을 켜면 처음 나오는 씬)에 넣는다.
/// 이미 씬이 있으면 덮어쓸지 묻는다(손으로 고친 배치가 사라진다). 위치와 글자 크기는 1920 x 1080 캔버스 기준이고, 배경 그림 한 칸은 4단위다.
/// </summary>
public static class TitleMenuSetup
{
	public const string ScenePath = "Assets/00_Scenes/World/MainMenu/Menu_Title.unity";

	internal const string ArtDir = "Assets/02_Resources/Sprites/UI/TitleMenu";
	internal const string MaterialPath = "Assets/05_Materials/UI/TitleColorReveal.mat";
	private const string ShaderName = "Corgi/UI/TitleColorReveal";
	internal const string InitPrefabPath = "Assets/04_Prefabs/GameInit/Init.prefab";
	internal const string FontPath = "Assets/TextMesh Pro/Fonts/Korean/Galmuri11 SDF.asset";
	internal const string CorgiSheetPath = "Assets/ThirdParty/Corgi/Retro/Retro/Sprites/RetroCorgi/RetroCorgiIdle.png";
	internal const string SlimeDir = "Assets/02_Resources/Sprites/Companion/Slime";
	internal const string HubPropsDir = "Assets/02_Resources/Sprites/Props/HubProps";
	internal const string SparkleDir = "Assets/Resources/Effects/InteractSparkle";
	internal const string MoveSoundPath = "Assets/02_Resources/Audio/Mainmenu/tap.wav";
	internal const string ConfirmSoundPath = "Assets/02_Resources/Audio/Mainmenu/hurt.wav";

	internal const float ArtPixel = 4f;

	internal static readonly Color DimColor = new Color32(0x9A, 0x96, 0xB8, 0xFF);
	internal static readonly Color InfoColor = new Color32(0xC9, 0xC4, 0xE0, 0xFF);
	private static readonly Color KeyTextColor = new Color32(0x2A, 0x25, 0x40, 0xFF);

	private static TMP_FontAsset _font;
	private static Sprite _paw;

	[MenuItem("Tools/Corgi/Menu/Build Title Scene")]
	public static void BuildFromMenu()
	{
		if (File.Exists(ScenePath) &&
			!EditorUtility.DisplayDialog("메인 메뉴 씬", ScenePath + "이(가) 이미 있습니다. 새로 만들어 덮어쓸까요? 손으로 고친 배치는 사라집니다.", "덮어쓰기", "취소"))
		{
			return;
		}

		if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
		{
			return;
		}

		Build();
	}

	/// <summary>다른 빌더(일시정지 메뉴 등)가 이 파일의 UI 도우미를 쓰기 전에 글꼴과 발바닥 표시를 불러온다.</summary>
	internal static void LoadStyle()
	{
		_font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
		_paw = LoadSprite("ui_paw");
	}

	/// <summary>씬을 새로 만들어 저장한다. 열려 있던 씬은 닫힌다(부르는 쪽이 먼저 저장 여부를 정한다).</summary>
	public static void Build()
	{
		ImportArt();
		Material reveal = EnsureMaterial();
		_font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
		_paw = LoadSprite("ui_paw");

		Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
		Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

		GameObject init = AssetDatabase.LoadAssetAtPath<GameObject>(InitPrefabPath);
		if (init != null)
		{
			PrefabUtility.InstantiatePrefab(init, scene);
		}

		CreateCamera();
		InputSystemUIInputModule module = CreateEventSystem();

		GameObject canvasObject = new GameObject("TitleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		canvasObject.layer = 5;
		Canvas canvas = canvasObject.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		RectTransform canvasRect = (RectTransform)canvasObject.transform;

		TitleBackdrop backdrop = BuildBackdrop(canvasRect, reveal);
		TitleMenu menu = canvasObject.AddComponent<TitleMenu>();
		BuildMenu(canvasRect, menu);

		RectTransform panels = Stretch(NewRect("Panels", canvasRect));
		TitleSettingsPanel settings = BuildSettingsPanel(panels);
		TitleCreditsPanel credits = BuildCreditsPanel(panels);
		TitleConfirmDialog confirm = BuildConfirmDialog(panels);

		SerializedObject so = new SerializedObject(menu);
		SetRef(so, "settingsPanel", settings);
		SetRef(so, "creditsPanel", credits);
		SetRef(so, "confirmDialog", confirm);
		SetRef(so, "backdrop", backdrop);
		SetRef(so, "uiInputModule", module);
		SetRef(so, "moveSound", AssetDatabase.LoadAssetAtPath<AudioClip>(MoveSoundPath));
		SetRef(so, "confirmSound", AssetDatabase.LoadAssetAtPath<AudioClip>(ConfirmSoundPath));
		so.ApplyModifiedPropertiesWithoutUndo();

		EditorSceneManager.SaveScene(scene, ScenePath);
		AddToBuildSettingsFirst(ScenePath);
		Debug.Log("[TitleMenuSetup] Built " + ScenePath + " (build index 0).");
	}

	// --- 그림 가져오기 ---------------------------------------------------------------------------------------------------------------

	private static void ImportArt()
	{
		Dictionary<string, Vector4> borders = new Dictionary<string, Vector4>
		{
			{ "ui_panel", new Vector4(8, 8, 8, 8) },
			{ "ui_keycap", new Vector4(4, 5, 4, 4) },
			{ "ui_slider_track", new Vector4(3, 3, 3, 3) },
			{ "ui_slider_fill", new Vector4(3, 3, 3, 3) },
		};

		foreach (string path in Directory.GetFiles(ArtDir, "*.png"))
		{
			string assetPath = path.Replace('\\', '/');
			TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
			if (importer == null)
			{
				continue;
			}

			string name = Path.GetFileNameWithoutExtension(assetPath);
			importer.textureType = TextureImporterType.Sprite;
			importer.spriteImportMode = SpriteImportMode.Single;
			// 그림 한 칸 = 캔버스 4단위(캔버스 기준 100 PPU / 25).
			importer.spritePixelsPerUnit = 25f;
			importer.filterMode = FilterMode.Point;
			importer.textureCompression = TextureImporterCompression.Uncompressed;
			importer.mipmapEnabled = false;
			importer.alphaIsTransparency = true;
			importer.wrapMode = name == "title_clouds" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
			importer.spriteBorder = borders.TryGetValue(name, out Vector4 border) ? border : Vector4.zero;
			importer.SaveAndReimport();
		}
	}

	internal static Material EnsureMaterial()
	{
		Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
		if (material != null)
		{
			return material;
		}

		Shader shader = Shader.Find(ShaderName);
		material = new Material(shader) { name = "TitleColorReveal" };
		AssetDatabase.CreateAsset(material, MaterialPath);
		return material;
	}

	internal static Sprite LoadSprite(string name)
	{
		return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + name + ".png");
	}

	internal static Sprite[] LoadFrames(string directory, string prefix, int count)
	{
		Sprite[] frames = new Sprite[count];
		for (int i = 0; i < count; i++)
		{
			frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(directory + "/" + prefix + i + ".png");
		}

		return frames;
	}

	// --- 장면 기본 -------------------------------------------------------------------------------------------------------------------

	internal static void CreateCamera()
	{
		GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
		cameraObject.tag = "MainCamera";
		cameraObject.transform.position = new Vector3(0f, 0f, -10f);
		Camera camera = cameraObject.GetComponent<Camera>();
		camera.orthographic = true;
		camera.orthographicSize = 5f;
		camera.clearFlags = CameraClearFlags.SolidColor;
		camera.backgroundColor = new Color32(0x1B, 0x1C, 0x40, 0xFF);
	}

	internal static InputSystemUIInputModule CreateEventSystem()
	{
		GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
		InputSystemUIInputModule module = eventSystem.GetComponent<InputSystemUIInputModule>();
		module.AssignDefaultActions();
		return module;
	}

	// --- 배경 ----------------------------------------------------------------------------------------------------------------------

	/// <summary>그림 칸 좌표(640 x 270 그림의 왼쪽 위에서)를 Art 안의 위치(가운데 기준 캔버스 단위)로.</summary>
	internal static Vector2 Art(float x, float y)
	{
		return new Vector2((x - 320f) * ArtPixel, (135f - y) * ArtPixel);
	}

	private static TitleBackdrop BuildBackdrop(RectTransform canvas, Material reveal)
	{
		RectTransform root = Stretch(NewRect("Backdrop", canvas));
		TitleBackdrop backdrop = root.gameObject.AddComponent<TitleBackdrop>();

		// 16:9에서는 그림 가운데 480칸이 보인다. 왼쪽(메뉴 뒤)보다 오른쪽(분홍 산, 코기)이 더 보이게 30칸 왼쪽으로 민다.
		RectTransform art = NewRect("Art", root);
		Place(art, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30f * ArtPixel, 0f), new Vector2(640f, 270f) * ArtPixel);

		ArtLayer(art, "Sky", "title_sky", reveal);

		RawImage clouds = NewRect("Clouds", art).gameObject.AddComponent<RawImage>();
		Sprite cloudSprite = LoadSprite("title_clouds");
		clouds.texture = cloudSprite != null ? cloudSprite.texture : null;
		clouds.material = reveal;
		clouds.raycastTarget = false;
		Place(clouds.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f * ArtPixel), new Vector2(640f, 64f) * ArtPixel);
		clouds.rectTransform.pivot = new Vector2(0.5f, 1f);
		clouds.rectTransform.anchoredPosition = new Vector2(0f, -8f * ArtPixel);
		clouds.uvRect = new Rect(0f, 0f, 2f, 1f);

		ArtLayer(art, "Far", "title_far", reveal);
		ArtLayer(art, "Hills", "title_hills", reveal);
		ArtLayer(art, "Ground", "title_ground", reveal);

		RectTransform meadow = Point(art, "P_Meadow", 318f, 200f);
		RectTransform cave = Point(art, "P_Cave", 262f, 150f);
		RectTransform pink = Point(art, "P_Pink", 556f, 104f);
		RectTransform corgiPoint = Point(art, "P_Corgi", 512f, 214f);
		RectTransform tree = Point(art, "P_Tree", 382f, 110f);

		// 색 반짝임: 언덕 위로 떠오르는 작은 별(회색이 되지 않는 색 조각).
		RectTransform sparkleArea = NewRect("SparkleArea", art);
		Place(sparkleArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Art(400f, 205f), new Vector2(480f, 90f) * ArtPixel);
		Sprite[] sparkleFrames = LoadFrames(SparkleDir, "interact_sparkle_", 4);
		List<Image> sparkles = new List<Image>();
		for (int i = 0; i < 14; i++)
		{
			Image sparkle = NewImage("Sparkle" + i, sparkleArea, sparkleFrames[0], new Vector2(7f, 7f) * ArtPixel, Vector2.zero);
			sparkle.color = new Color(1f, 0.9f, 0.55f, 0f);
			UISpriteAnimator animator = sparkle.gameObject.AddComponent<UISpriteAnimator>();
			animator.Configure(sparkleFrames, 8f, 0.6f);
			sparkles.Add(sparkle);
		}

		// 등장인물(회색이 되지 않는다: 게임에서도 코기와 슬라임은 제 색이다).
		RectTransform cast = NewRect("Characters", art);
		Place(cast, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, art.sizeDelta);

		Sprite[] corgiFrames = AssetDatabase.LoadAllAssetsAtPath(CorgiSheetPath).OfType<Sprite>()
			.OrderBy(sprite => int.TryParse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1), out int n) ? n : 0).ToArray();
		Image corgi = NewImage("Corgi", cast, corgiFrames.Length > 0 ? corgiFrames[0] : null, new Vector2(24f, 24f) * ArtPixel, Art(512f, 216f));
		corgi.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // 왼쪽(세계 쪽)을 본다.
		corgi.gameObject.AddComponent<UISpriteAnimator>().Configure(corgiFrames, 6f, 1.2f);

		Image slime = NewImage("Slime", cast, null, new Vector2(16f, 16f) * ArtPixel, Art(518f, 205f));
		Sprite[] slimeFrames = LoadFrames(SlimeDir, "slime_idle_", 6);
		slime.sprite = slimeFrames[0];
		slime.gameObject.AddComponent<UISpriteAnimator>().Configure(slimeFrames, 8f, 0.4f);

		Image bear = NewImage("Bear", cast, AssetDatabase.LoadAssetAtPath<Sprite>(HubPropsDir + "/bear.png"), new Vector2(16f, 16f) * ArtPixel, Art(482f, 220f));
		Image flashlight = NewImage("Flashlight", cast, AssetDatabase.LoadAssetAtPath<Sprite>(HubPropsDir + "/flashlight.png"), new Vector2(16f, 16f) * ArtPixel, Art(548f, 220f));
		Image blanket = NewImage("Blanket", cast, AssetDatabase.LoadAssetAtPath<Sprite>(HubPropsDir + "/blanket.png"), new Vector2(16f, 16f) * ArtPixel, Art(572f, 220f));

		// 메뉴 뒤를 어둡게(글자가 잘 보이게).
		Image shade = NewImage("Shade", root, LoadSprite("title_shade"), Vector2.zero, Vector2.zero);
		Place(shade.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1100f, 0f));
		shade.rectTransform.pivot = new Vector2(0f, 0.5f);
		shade.rectTransform.anchoredPosition = Vector2.zero;

		SerializedObject so = new SerializedObject(backdrop);
		SetRef(so, "artRoot", art);
		SetRef(so, "meadowPoint", meadow);
		SetRef(so, "cavePoint", cave);
		SetRef(so, "pinkPoint", pink);
		SetRef(so, "corgiPoint", corgiPoint);
		SetRef(so, "fullPoint", tree);
		SetRef(so, "slime", slime.gameObject);
		SetRef(so, "bear", bear.gameObject);
		SetRef(so, "flashlight", flashlight.gameObject);
		SetRef(so, "blanket", blanket.gameObject);
		SetArray(so, "bobbers", new Object[] { bear.rectTransform, flashlight.rectTransform, blanket.rectTransform });
		SetArray(so, "cloudLayers", new Object[] { clouds });
		SetRef(so, "sparkleArea", sparkleArea);
		SetArray(so, "sparkles", sparkles.Cast<Object>().ToArray());
		so.ApplyModifiedPropertiesWithoutUndo();
		return backdrop;
	}

	internal static void ArtLayer(RectTransform art, string name, string sprite, Material reveal)
	{
		Image image = NewImage(name, art, LoadSprite(sprite), Vector2.zero, Vector2.zero);
		Stretch(image.rectTransform);
		image.material = reveal;
	}

	internal static RectTransform Point(RectTransform art, string name, float x, float y)
	{
		RectTransform point = NewRect(name, art);
		Place(point, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Art(x, y), new Vector2(8f, 8f));
		return point;
	}

	// --- 메뉴 ----------------------------------------------------------------------------------------------------------------------

	private static void BuildMenu(RectTransform canvas, TitleMenu menu)
	{
		RectTransform root = Stretch(NewRect("Menu", canvas));
		CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();

		Image logo = NewImage("Logo", root, LoadSprite("title_logo_color"), new Vector2(220f, 101f) * 3f, Vector2.zero);
		Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -56f), new Vector2(660f, 303f));
		logo.rectTransform.pivot = new Vector2(0f, 1f);
		logo.rectTransform.anchoredPosition = new Vector2(120f, -56f);

		RectTransform items = NewRect("Items", root);
		Place(items, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150f, -420f), new Vector2(700f, 440f));
		items.pivot = new Vector2(0f, 1f);
		items.anchoredPosition = new Vector2(150f, -420f);

		Button continueButton = MenuItem(items, "Continue", "이어하기", 0f);
		Button newGame = MenuItem(items, "NewGame", "처음부터", -132f);
		Button settings = MenuItem(items, "Settings", "설정", -208f);
		Button credits = MenuItem(items, "Credits", "만든 사람들", -284f);
		Button quit = MenuItem(items, "Quit", "게임 종료", -360f);

		// 이어하기 아래 줄: 방 이름과 플레이 시간, 되찾은 지역 보석, 찾은 주민.
		RectTransform info = NewRect("SaveInfo", items);
		Place(info, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -70f), new Vector2(680f, 40f));
		info.pivot = new Vector2(0f, 1f);
		info.anchoredPosition = new Vector2(60f, -70f);
		HorizontalLayoutGroup layout = info.gameObject.AddComponent<HorizontalLayoutGroup>();
		layout.spacing = 12f;
		layout.childAlignment = TextAnchor.MiddleLeft;
		layout.childControlWidth = false;
		layout.childControlHeight = false;
		layout.childForceExpandWidth = false;
		layout.childForceExpandHeight = false;

		TMP_Text infoText = NewText("Place", info, "아직 기록이 없다", 30f, InfoColor, TextAlignmentOptions.Left, new Vector2(10f, 40f));
		ContentSizeFitter fitter = infoText.gameObject.AddComponent<ContentSizeFitter>();
		fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
		Sprite empty = LoadSprite("ui_gem_empty");
		Image[] gems = new Image[3];
		for (int i = 0; i < 3; i++)
		{
			gems[i] = NewImage("Gem" + i, info, empty, new Vector2(32f, 32f), Vector2.zero);
		}

		TMP_Text villagers = NewText("Villagers", info, "주민 0/10", 30f, InfoColor, TextAlignmentOptions.Left, new Vector2(10f, 40f));
		villagers.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

		TMP_Text message = NewText("Message", root, string.Empty, 30f, new Color32(0xFF, 0xB8, 0xB8, 0xFF), TextAlignmentOptions.BottomLeft, new Vector2(1400f, 44f));
		Place(message.rectTransform, Vector2.zero, Vector2.zero, new Vector2(150f, 80f), new Vector2(1400f, 44f));
		message.rectTransform.pivot = Vector2.zero;
		message.rectTransform.anchoredPosition = new Vector2(150f, 80f);

		TMP_Text hint = NewText("Hint", canvas, "↑↓ 고르기     Enter 결정     Esc 뒤로", 26f, DimColor, TextAlignmentOptions.BottomRight, new Vector2(1000f, 40f));
		Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-56f, 36f), new Vector2(1000f, 40f));
		hint.rectTransform.pivot = new Vector2(1f, 0f);
		hint.rectTransform.anchoredPosition = new Vector2(-56f, 36f);

		SerializedObject so = new SerializedObject(menu);
		SetRef(so, "continueButton", continueButton);
		SetRef(so, "newGameButton", newGame);
		SetRef(so, "settingsButton", settings);
		SetRef(so, "creditsButton", credits);
		SetRef(so, "quitButton", quit);
		SetRef(so, "continueInfo", infoText);
		SetArray(so, "areaGems", gems.Cast<Object>().ToArray());
		SetArray(so, "litGemSprites", new Object[]
		{
			AssetDatabase.LoadAssetAtPath<Sprite>(HubPropsDir + "/gem_meadow.png"),
			AssetDatabase.LoadAssetAtPath<Sprite>(HubPropsDir + "/gem_cave.png"),
			AssetDatabase.LoadAssetAtPath<Sprite>(HubPropsDir + "/gem_pink.png"),
		});
		SetRef(so, "emptyGemSprite", empty);
		SetRef(so, "villagerInfo", villagers);
		SetRef(so, "menuGroup", group);
		SetRef(so, "messageText", message);
		so.ApplyModifiedPropertiesWithoutUndo();
	}

	/// <summary>메인 메뉴의 한 줄: 보이지 않는 누름 영역 + 발바닥 표시 + 글자.</summary>
	private static Button MenuItem(RectTransform parent, string name, string text, float y)
	{
		return SelectableRow<Button>(parent, name, text, 46f, new Vector2(600f, 64f), new Vector2(0f, 1f), new Vector2(0f, y), 12f);
	}

	internal static T SelectableRow<T>(RectTransform parent, string name, string text, float fontSize, Vector2 size, Vector2 anchor, Vector2 position, float shift)
		where T : Selectable
	{
		RectTransform row = NewRect(name, parent);
		Place(row, anchor, anchor, position, size);
		row.pivot = new Vector2(anchor.x, anchor.y);
		row.anchoredPosition = position;

		Image hit = row.gameObject.AddComponent<Image>();
		hit.color = new Color(0f, 0f, 0f, 0f);
		T selectable = row.gameObject.AddComponent<T>();
		selectable.transition = Selectable.Transition.None;
		selectable.targetGraphic = hit;

		Image cursor = NewImage("Cursor", row, _paw, new Vector2(9f, 8f) * ArtPixel, Vector2.zero);
		Place(cursor.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(36f, 32f));

		TMP_Text label = NewText("Label", row, text, fontSize, TitleSelectable.NormalColor, TextAlignmentOptions.Left, new Vector2(size.x - 56f, size.y));
		Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(size.x - 56f, size.y));
		label.rectTransform.pivot = new Vector2(0f, 0.5f);
		label.rectTransform.anchoredPosition = new Vector2(56f, 0f);

		TitleSelectable look = row.gameObject.AddComponent<TitleSelectable>();
		SerializedObject so = new SerializedObject(look);
		SetRef(so, "label", label);
		SetRef(so, "cursor", cursor.gameObject);
		so.FindProperty("selectedShift").floatValue = shift;
		so.ApplyModifiedPropertiesWithoutUndo();
		return selectable;
	}

	// --- 창 ------------------------------------------------------------------------------------------------------------------------

	internal static RectTransform PanelRoot(RectTransform parent, string name, float dim, out GameObject rootObject)
	{
		RectTransform root = Stretch(NewRect(name, parent));
		Image backdrop = root.gameObject.AddComponent<Image>();
		backdrop.color = new Color(0.03f, 0.03f, 0.08f, dim);
		root.gameObject.AddComponent<CanvasGroup>();
		rootObject = root.gameObject;
		return root;
	}

	internal static RectTransform Window(RectTransform parent, Vector2 size)
	{
		Image window = NewImage("Window", parent, LoadSprite("ui_panel"), size, Vector2.zero);
		window.type = Image.Type.Sliced;
		window.raycastTarget = true;
		return window.rectTransform;
	}

	internal static TitleSettingsPanel BuildSettingsPanel(RectTransform parent)
	{
		RectTransform root = PanelRoot(parent, "SettingsPanel", 0.55f, out GameObject rootObject);
		TitleSettingsPanel panel = rootObject.AddComponent<TitleSettingsPanel>();
		RectTransform window = Window(root, new Vector2(1180f, 960f));

		TMP_Text title = NewText("Title", window, "설정", 52f, TitleSelectable.SelectedColor, TextAlignmentOptions.Center, new Vector2(600f, 70f));
		Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(600f, 70f));

		string[] tabNames = { "소리", "조작", "화면" };
		Button[] tabs = new Button[3];
		for (int i = 0; i < 3; i++)
		{
			RectTransform tab = NewRect("Tab_" + tabNames[i], window);
			Place(tab, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 260f, -140f), new Vector2(240f, 64f));
			Image hit = tab.gameObject.AddComponent<Image>();
			hit.color = new Color(0f, 0f, 0f, 0f);
			Button button = tab.gameObject.AddComponent<Button>();
			button.transition = Selectable.Transition.None;
			button.targetGraphic = hit;
			TMP_Text label = NewText("Label", tab, tabNames[i], 40f, TitleSelectable.NormalColor, TextAlignmentOptions.Center, new Vector2(240f, 64f));
			Stretch(label.rectTransform);
			TitleSelectable look = tab.gameObject.AddComponent<TitleSelectable>();
			SerializedObject lookSo = new SerializedObject(look);
			SetRef(lookSo, "label", label);
			lookSo.FindProperty("selectedShift").floatValue = 0f;
			lookSo.ApplyModifiedPropertiesWithoutUndo();
			tabs[i] = button;
		}

		Image divider = NewImage("Divider", window, null, new Vector2(1060f, 4f), Vector2.zero);
		divider.color = new Color(0.95f, 0.9f, 0.78f, 0.35f);
		Place(divider.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -186f), new Vector2(1060f, 4f));

		RectTransform pageArea = NewRect("Pages", window);
		Place(pageArea, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(1080f, 640f));
		pageArea.pivot = new Vector2(0.5f, 1f);
		pageArea.anchoredPosition = new Vector2(0f, -210f);

		// 소리
		RectTransform soundPage = Stretch(NewRect("Page_Sound", pageArea));
		string[] soundNames = { "전체 음량", "배경음", "효과음" };
		Slider[] sliders = new Slider[3];
		TMP_Text[] values = new TMP_Text[3];
		for (int i = 0; i < 3; i++)
		{
			sliders[i] = VolumeRow(soundPage, soundNames[i], -30f - i * 100f, out values[i]);
		}

		// 조작
		RectTransform keysPage = Stretch(NewRect("Page_Keys", pageArea));
		RectTransform rows = NewRect("Rows", keysPage);
		Place(rows, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1040f, 520f));
		rows.pivot = new Vector2(0.5f, 1f);
		rows.anchoredPosition = Vector2.zero;
		Button template = KeyRowTemplate(rows);
		Button reset = SelectableRow<Button>(keysPage, "ResetKeys", "기본 키로 되돌리기", 32f, new Vector2(1040f, 52f), new Vector2(0.5f, 1f), new Vector2(0f, -540f), 8f);
		TMP_Text status = NewText("Status", keysPage, string.Empty, 28f, InfoColor, TextAlignmentOptions.Center, new Vector2(1040f, 40f));
		Place(status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -612f), new Vector2(1040f, 40f));

		// 화면
		RectTransform screenPage = Stretch(NewRect("Page_Screen", pageArea));
		TitleCycleButton fullscreen = CycleRow(screenPage, "Fullscreen", "전체 화면", -30f, out TMP_Text fullscreenValue);
		TitleCycleButton resolution = CycleRow(screenPage, "Resolution", "해상도", -130f, out TMP_Text resolutionValue);
		TMP_Text screenNote = NewText("Note", screenPage, "에디터에서는 바뀌지 않는다(빌드한 게임에서 적용).", 26f, DimColor, TextAlignmentOptions.Center, new Vector2(1040f, 40f));
		Place(screenNote.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(1040f, 40f));

		Button close = SelectableRow<Button>(window, "Close", "닫기", 40f, new Vector2(240f, 60f), new Vector2(0.5f, 0f), new Vector2(-60f, 30f), 8f);

		SerializedObject so = new SerializedObject(panel);
		SetArray(so, "tabs", tabs.Cast<Object>().ToArray());
		SetArray(so, "pages", new Object[] { soundPage.gameObject, keysPage.gameObject, screenPage.gameObject });
		SetArray(so, "volumeSliders", sliders.Cast<Object>().ToArray());
		SetArray(so, "volumeValues", values.Cast<Object>().ToArray());
		SetRef(so, "keyRowTemplate", template);
		SetRef(so, "keyRowParent", rows);
		SetRef(so, "resetKeysButton", reset);
		SetRef(so, "keyStatus", status);
		SetRef(so, "fullscreenButton", fullscreen);
		SetRef(so, "fullscreenValue", fullscreenValue);
		SetRef(so, "resolutionButton", resolution);
		SetRef(so, "resolutionValue", resolutionValue);
		SetRef(so, "closeButton", close);
		SetRef(so, "firstSelected", tabs[0]);
		so.ApplyModifiedPropertiesWithoutUndo();
		return panel;
	}

	private static Slider VolumeRow(RectTransform page, string text, float y, out TMP_Text value)
	{
		Slider slider = SelectableRow<Slider>(page, "Volume_" + text, text, 36f, new Vector2(1040f, 80f), new Vector2(0.5f, 1f), new Vector2(0f, y), 8f);
		RectTransform row = (RectTransform)slider.transform;
		// 줄 전체가 누름 영역이면 끌기가 줄 왼쪽 끝부터 먹으므로, 슬라이더의 누름은 홈 위로 줄인다.
		Image hit = row.GetComponent<Image>();
		hit.raycastTarget = false;

		RectTransform track = NewRect("Track", row);
		Place(track, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, 0f), new Vector2(440f, 24f));
		Image background = track.gameObject.AddComponent<Image>();
		background.sprite = LoadSprite("ui_slider_track");
		background.type = Image.Type.Sliced;

		RectTransform fillArea = NewRect("Fill Area", track);
		Stretch(fillArea);
		Image fill = NewImage("Fill", fillArea, LoadSprite("ui_slider_fill"), Vector2.zero, Vector2.zero);
		fill.type = Image.Type.Sliced;
		Stretch(fill.rectTransform);

		RectTransform handleArea = NewRect("Handle Slide Area", track);
		Stretch(handleArea);
		Image handle = NewImage("Handle", handleArea, LoadSprite("ui_slider_knob"), new Vector2(56f, 40f), Vector2.zero);
		handle.raycastTarget = true;
		handle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
		handle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
		background.raycastTarget = true;

		slider.fillRect = fill.rectTransform;
		slider.handleRect = handle.rectTransform;
		slider.targetGraphic = handle;
		slider.direction = Slider.Direction.LeftToRight;
		slider.minValue = 0f;
		slider.maxValue = 20f;
		slider.wholeNumbers = true;
		slider.value = 10f;

		value = NewText("Value", row, "50%", 34f, InfoColor, TextAlignmentOptions.Right, new Vector2(140f, 60f));
		Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-90f, 0f), new Vector2(140f, 60f));
		return slider;
	}

	private static Button KeyRowTemplate(RectTransform rows)
	{
		Button row = SelectableRow<Button>(rows, "KeyRowTemplate", "동작", 32f, new Vector2(1040f, 52f), new Vector2(0.5f, 1f), Vector2.zero, 8f);
		RectTransform rect = (RectTransform)row.transform;

		// 키 모양 칸: 테두리는 그림 한 칸을 2단위로 그려(배경 그림의 반) 글자 칸을 넓힌다.
		Image keycap = NewImage("Keycap", rect, LoadSprite("ui_keycap"), new Vector2(240f, 46f), Vector2.zero);
		keycap.type = Image.Type.Sliced;
		keycap.pixelsPerUnitMultiplier = 2f;
		Place(keycap.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(240f, 46f));
		TMP_Text key = NewText("Key", keycap.rectTransform, "-", 30f, KeyTextColor, TextAlignmentOptions.Center, new Vector2(240f, 40f));
		Place(key.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), new Vector2(240f, 40f));

		SerializedObject so = new SerializedObject(row.GetComponent<TitleSelectable>());
		SetRef(so, "tintTarget", keycap);
		so.ApplyModifiedPropertiesWithoutUndo();
		row.gameObject.SetActive(false);
		return row;
	}

	private static TitleCycleButton CycleRow(RectTransform page, string name, string text, float y, out TMP_Text value)
	{
		TitleCycleButton button = SelectableRow<TitleCycleButton>(page, name, text, 36f, new Vector2(1040f, 80f), new Vector2(0.5f, 1f), new Vector2(0f, y), 8f);
		value = NewText("Value", (RectTransform)button.transform, "◀ - ▶", 34f, InfoColor, TextAlignmentOptions.Center, new Vector2(460f, 60f));
		Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-260f, 0f), new Vector2(460f, 60f));
		return button;
	}

	private static TitleCreditsPanel BuildCreditsPanel(RectTransform parent)
	{
		RectTransform root = PanelRoot(parent, "CreditsPanel", 0.88f, out GameObject rootObject);
		TitleCreditsPanel panel = rootObject.AddComponent<TitleCreditsPanel>();

		RectTransform viewport = NewRect("Viewport", root);
		Place(viewport, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1300f, 860f));
		viewport.gameObject.AddComponent<RectMask2D>();
		TMP_Text text = NewText("Text", viewport, string.Empty, 40f, Color.white, TextAlignmentOptions.Top, new Vector2(1300f, 100f));
		text.textWrappingMode = TextWrappingModes.Normal;
		text.lineSpacing = 20f;

		Button close = SelectableRow<Button>(root, "Close", "닫기", 40f, new Vector2(240f, 60f), new Vector2(0.5f, 0f), new Vector2(-60f, 40f), 8f);

		SerializedObject so = new SerializedObject(panel);
		SetRef(so, "text", text);
		SetRef(so, "viewport", viewport);
		SetRef(so, "closeButton", close);
		SetRef(so, "firstSelected", close);
		so.ApplyModifiedPropertiesWithoutUndo();
		return panel;
	}

	internal static TitleConfirmDialog BuildConfirmDialog(RectTransform parent)
	{
		RectTransform root = PanelRoot(parent, "ConfirmDialog", 0.55f, out GameObject rootObject);
		TitleConfirmDialog dialog = rootObject.AddComponent<TitleConfirmDialog>();
		RectTransform window = Window(root, new Vector2(1000f, 400f));

		TMP_Text message = NewText("Message", window, "처음부터 시작할까요?", 40f, Color.white, TextAlignmentOptions.Center, new Vector2(900f, 200f));
		message.textWrappingMode = TextWrappingModes.Normal;
		message.lineSpacing = 20f;
		Place(message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(900f, 200f));

		Button yes = SelectableRow<Button>(window, "Yes", "처음부터", 40f, new Vector2(300f, 64f), new Vector2(0.5f, 0.5f), new Vector2(-190f, -110f), 8f);
		Button no = SelectableRow<Button>(window, "No", "그만두기", 40f, new Vector2(300f, 64f), new Vector2(0.5f, 0.5f), new Vector2(190f, -110f), 8f);
		yes.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = no, selectOnLeft = no };
		no.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = yes, selectOnRight = yes };

		SerializedObject so = new SerializedObject(dialog);
		SetRef(so, "message", message);
		SetRef(so, "yesButton", yes);
		SetRef(so, "noButton", no);
		SetRef(so, "yesLabel", yes.GetComponentInChildren<TMP_Text>(true));
		SetRef(so, "noLabel", no.GetComponentInChildren<TMP_Text>(true));
		SetRef(so, "firstSelected", no);
		so.ApplyModifiedPropertiesWithoutUndo();
		return dialog;
	}

	// --- 빌드 설정 -------------------------------------------------------------------------------------------------------------------

	private static void AddToBuildSettingsFirst(string path)
	{
		List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
		int existing = scenes.FindIndex(s => s.path == path);
		if (existing == 0 && scenes[0].enabled)
		{
			return;
		}

		if (existing >= 0)
		{
			scenes.RemoveAt(existing);
		}

		scenes.Insert(0, new EditorBuildSettingsScene(path, true));
		EditorBuildSettings.scenes = scenes.ToArray();
	}

	// --- UI 도우미 -------------------------------------------------------------------------------------------------------------------

	internal static RectTransform NewRect(string name, Transform parent)
	{
		GameObject go = new GameObject(name, typeof(RectTransform));
		go.layer = 5;
		go.transform.SetParent(parent, false);
		return (RectTransform)go.transform;
	}

	internal static RectTransform Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		return rect;
	}

	internal static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
	{
		rect.anchorMin = anchorMin;
		rect.anchorMax = anchorMax;
		rect.anchoredPosition = position;
		rect.sizeDelta = size;
	}

	internal static Image NewImage(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position)
	{
		RectTransform rect = NewRect(name, parent);
		Image image = rect.gameObject.AddComponent<Image>();
		image.sprite = sprite;
		image.raycastTarget = false;
		rect.sizeDelta = size;
		rect.anchoredPosition = position;
		return image;
	}

	internal static TMP_Text NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment, Vector2 rectSize)
	{
		RectTransform rect = NewRect(name, parent);
		TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
		if (_font != null)
		{
			tmp.font = _font;
		}

		tmp.text = text;
		tmp.fontSize = size;
		tmp.color = color;
		tmp.alignment = alignment;
		tmp.textWrappingMode = TextWrappingModes.NoWrap;
		tmp.overflowMode = TextOverflowModes.Overflow;
		tmp.raycastTarget = false;
		rect.sizeDelta = rectSize;
		return tmp;
	}

	internal static void SetRef(SerializedObject so, string field, Object value)
	{
		SerializedProperty property = so.FindProperty(field);
		if (property == null)
		{
			Debug.LogError("[TitleMenuSetup] Missing field " + field + " on " + so.targetObject.GetType().Name);
			return;
		}

		property.objectReferenceValue = value;
	}

	internal static void SetArray(SerializedObject so, string field, Object[] values)
	{
		SerializedProperty property = so.FindProperty(field);
		if (property == null)
		{
			Debug.LogError("[TitleMenuSetup] Missing field " + field + " on " + so.targetObject.GetType().Name);
			return;
		}

		property.arraySize = values.Length;
		for (int i = 0; i < values.Length; i++)
		{
			property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
		}
	}
}
