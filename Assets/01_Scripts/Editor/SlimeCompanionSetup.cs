using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// PlayerOrigin 프리팹 아래에 어깨 위 슬라임 동료(SlimeCompanion)를 만들어 붙이는 일회용 설정 도구.
/// 메뉴: Corgi/Setup Slime Companion. 이미 있으면 아무것도 바꾸지 않는다.
/// 슬라임 동료는 FlagIds.CompanionSlimeJoined 플래그가 켜지기 전에는 보이지 않으므로, 설정만으로 기존 맵 동작은 바뀌지 않는다.
/// </summary>
public static class SlimeCompanionSetup
{
	private const string PlayerPrefabPath = "Assets/04_Prefabs/Prefabs/Player/PlayerOrigin.prefab";
	private const string SlimeSheetPath = "Assets/02_Resources/Sprites/Animations/Animations/SlimeballIdle_24x24.png";
	private const string SpriteLitDefaultPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
	private const string ChildName = "SlimeCompanion";

	[MenuItem("Corgi/Setup Slime Companion")]
	public static void Setup()
	{
		GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
		try
		{
			if (root.transform.Find(ChildName) != null)
			{
				Debug.Log($"[SlimeCompanionSetup] {PlayerPrefabPath}에 {ChildName}이 이미 있어 건너뜁니다.");
				return;
			}

			PlayerLogic playerLogic = root.GetComponent<PlayerLogic>();
			SpriteRenderer playerRenderer = root.GetComponent<SpriteRenderer>();
			if (playerLogic == null || playerRenderer == null)
			{
				Debug.LogError("[SlimeCompanionSetup] PlayerOrigin에 PlayerLogic 또는 SpriteRenderer가 없어 중단합니다.");
				return;
			}

			Sprite[] frames = LoadFrames(SlimeSheetPath);
			if (frames.Length == 0)
			{
				Debug.LogError($"[SlimeCompanionSetup] 슬라임 스프라이트를 찾지 못했습니다: {SlimeSheetPath}");
				return;
			}

			GameObject child = new GameObject(ChildName);
			child.transform.SetParent(root.transform, false);
			child.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

			SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
			renderer.sprite = frames[0];
			renderer.sortingLayerID = playerRenderer.sortingLayerID;
			renderer.sortingOrder = playerRenderer.sortingOrder + 1;

			// 코기는 자체 머티리얼(회색화 값)을 쓰므로 슬라임은 기본 스프라이트 머티리얼을 쓴다.
			Material litDefault = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitDefaultPath);
			if (litDefault != null)
			{
				renderer.sharedMaterial = litDefault;
			}

			PlayerCompanionSlime companion = child.AddComponent<PlayerCompanionSlime>();
			SerializedObject serialized = new SerializedObject(companion);
			serialized.FindProperty("player").objectReferenceValue = playerLogic;
			serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;

			SerializedProperty idleFrames = serialized.FindProperty("idleFrames");
			idleFrames.arraySize = frames.Length;
			for (int i = 0; i < frames.Length; i++)
			{
				idleFrames.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
			}

			serialized.ApplyModifiedPropertiesWithoutUndo();
			PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
			Debug.Log($"[SlimeCompanionSetup] {PlayerPrefabPath}에 {ChildName}을 추가했습니다(프레임 {frames.Length}개). 어깨 위치는 PlayerCompanionSlime의 Shoulder Offset으로 조정하세요.");
		}
		finally
		{
			PrefabUtility.UnloadPrefabContents(root);
		}
	}

	/// <summary>스프라이트 시트에서 슬라이스된 스프라이트를 이름 순서(숫자 순)로 가져온다.</summary>
	private static Sprite[] LoadFrames(string path)
	{
		List<Sprite> sprites = new List<Sprite>();
		foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
		{
			if (asset is Sprite sprite)
			{
				sprites.Add(sprite);
			}
		}

		sprites.Sort((a, b) => ExtractTrailingNumber(a.name).CompareTo(ExtractTrailingNumber(b.name)));
		return sprites.ToArray();
	}

	private static int ExtractTrailingNumber(string name)
	{
		int end = name.Length;
		int start = end;
		while (start > 0 && char.IsDigit(name[start - 1]))
		{
			start--;
		}

		return start < end && int.TryParse(name.Substring(start), out int value) ? value : 0;
	}
}
