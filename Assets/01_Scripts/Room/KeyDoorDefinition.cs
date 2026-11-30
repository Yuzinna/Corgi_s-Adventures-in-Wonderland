using UnityEngine;

/// <summary>
/// 열쇠 문 하나의 정의. 문(<see cref="KeyDoor"/>)과 그 문의 열쇠들(<see cref="KeyDoorKey"/>)이 같은 에셋을 가리킨다.
/// 열쇠는 챕터의 여러 방에 흩어 놓고, 번호 1~<see cref="KeyCount"/>를 하나씩 맡는다. 모두 모으면 문이 열린다.
/// 한 챕터에 열쇠 문이 여럿이면 문마다 에셋을 하나씩 만든다(열쇠는 자기 문의 에셋을 가리킨다).
/// 봉화 문(<see cref="Style"/> = Beacon)은 열쇠 대신 봉화(<see cref="Beacon"/>)가 번호를 맡고, 불꽃이나 빛으로 켜면 얻은 것이 된다.
/// 만들기: Project 창에서 Create/Corgi/Key Door. 보관 위치는 Assets/04_Prefabs/Prefabs/Doors/KeyDoor/Definitions.
///
/// 진행은 플래그로 남는다(item_{Id}_key{번호}_collected, door_{Id}_open). 그래서 Id는 저장 파일의 키다:
/// 게임을 배포하거나 세이브를 남긴 뒤에는 Id를 바꾸지 않는다(바꾸면 모은 열쇠가 사라진 것처럼 보인다).
/// </summary>
[CreateAssetMenu(menuName = "Corgi/Key Door", fileName = "KeyDoor_New")]
public class KeyDoorDefinition : ScriptableObject
{
	/// <summary>문을 여는 것이 무엇인지. 알림과 문구만 달라지고 동작(플래그, 연출)은 같다.</summary>
	public enum KeyStyle
	{
		/// <summary>주워 모으는 열쇠(<see cref="KeyDoorKey"/>). 초원, 동굴.</summary>
		Key,

		/// <summary>불꽃이나 빛으로 켜는 봉화(<see cref="Beacon"/>의 열쇠 문 칸). 문에는 열쇠 구멍 대신 불꽃 표시가 생긴다. 분홍 산맥(progress.md 3-79장).</summary>
		Beacon,
	}

	[Tooltip("문을 여는 것. Key는 주워 모으는 열쇠, Beacon은 불꽃이나 빛으로 켜는 봉화(봉화의 Key Door 칸에 이 정의를 넣는다). 알림과 문구만 달라진다.")]
	[SerializeField] private KeyStyle style = KeyStyle.Key;

	[Tooltip("플래그에 쓰는 ID. 영어 소문자, 숫자, 밑줄만(예: meadow_gate). 비워 두면 에셋 이름을 바꾼 뒤 인스펙터를 고칠 때 이름으로 채운다. 세이브가 생긴 뒤에는 바꾸지 않는다.")]
	[SerializeField] private string id;

	[Tooltip("이 문을 여는 열쇠의 수. 열쇠마다 번호 1~이 값을 하나씩 맡는다.")]
	[SerializeField, Min(1)] private int keyCount = 3;

	[Tooltip("화면에 보일 문 이름(예: 초원의 큰 문). 열쇠를 얻을 때와 문을 조사할 때 쓴다.")]
	[SerializeField] private string displayName = "큰 문";

	[Tooltip("화면에 보일 열쇠 이름(예: 초원의 열쇠).")]
	[SerializeField] private string keyName = "열쇠";

	[Tooltip("문이 있는 씬 이름. 열쇠를 얻으면 이 방에 잠깐 다녀오며 열쇠 구멍에 불이 들어오는 것을 보여 준다. 문을 씬에 놓으면 에디터가 자동으로 채운다.")]
	[SerializeField] private string doorScene;

	public string Id => id;
	public int KeyCount => Mathf.Max(1, keyCount);
	public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? "큰 문" : displayName;
	public string KeyName => string.IsNullOrWhiteSpace(keyName) ? "열쇠" : keyName;
	public string DoorScene => doorScene;
	public KeyStyle Style => style;

	/// <summary>열쇠(봉화) 하나를 얻었을 때의 알림. collected는 얻은 뒤의 수.</summary>
	public string CollectToast(int collected)
	{
		bool all = collected >= KeyCount;
		if (style == KeyStyle.Beacon)
		{
			return all
				? $"{KeyName}이(가) 모두 타올랐다! ({collected}/{KeyCount})"
				: $"{KeyName}이(가) 타올랐다. ({collected}/{KeyCount})";
		}

		return all
			? $"{KeyName}을(를) 모두 모았다! ({collected}/{KeyCount})"
			: $"{KeyName}을(를) 얻었다. ({collected}/{KeyCount})";
	}

	/// <summary>문에서 구멍(불꽃 표시)이 채워질 때의 알림. opens면 문이 열리는 알림.</summary>
	public string InsertToast(int collected, bool opens)
	{
		if (opens)
		{
			return $"{DisplayName}이(가) 열렸다!";
		}

		return style == KeyStyle.Beacon
			? $"{DisplayName}에 불꽃 표시가 하나 생겼다. ({collected}/{KeyCount})"
			: $"{DisplayName}의 열쇠 구멍에 불이 들어왔다. ({collected}/{KeyCount})";
	}

	/// <summary>닫힌 문을 조사했을 때의 문구.</summary>
	public string LockedLine(int collected)
	{
		if (style == KeyStyle.Beacon)
		{
			return collected <= 0
				? $"불꽃 표시 자리가 {KeyCount}개 있다. 산 어딘가의 {KeyName}을(를) 밝히면 불이 붙을 것 같다."
				: $"불꽃 표시 자리가 {KeyCount}개 있다. 지금 {collected}개에 불이 붙어 있다.";
		}

		return collected <= 0
			? $"열쇠 구멍이 {KeyCount}개 있다. 어딘가에 맞는 열쇠가 있을 것 같다."
			: $"열쇠 구멍이 {KeyCount}개 있다. 지금 {collected}개에 열쇠가 꽂혀 있다.";
	}

	/// <summary>Id가 규칙에 맞는지(<see cref="KeyDoorProgress.IsValidDoorId"/>). 틀리면 문과 열쇠가 동작하지 않는다.</summary>
	public bool HasValidId => KeyDoorProgress.IsValidDoorId(id);

	public string KeyFlag(int number) => FlagIds.KeyDoorKeyCollected(id, number);
	public string OpenFlag => FlagIds.KeyDoorOpen(id);

	/// <summary>지금 게임에서 모은 열쇠 수.</summary>
	public int CountCollected() => KeyDoorProgress.CountCollected(id, KeyCount);

	public bool IsKeyCollected(int number) => GameFlags.Has(KeyFlag(number));

	/// <summary>문이 열렸는지. 열림 플래그가 켜졌거나 열쇠가 모두 모였으면 열린 것이다.</summary>
	public bool IsOpen => GameFlags.Has(OpenFlag) || CountCollected() >= KeyCount;

#if UNITY_EDITOR
	private void OnValidate()
	{
		// 막 만든 에셋의 기본 이름(KeyDoor_New)으로는 채우지 않는다. 이름을 바꾼 뒤 인스펙터를 고치면 그 이름으로 채운다.
		if (string.IsNullOrEmpty(id) && !name.StartsWith("KeyDoor_New", System.StringComparison.Ordinal))
		{
			string fromName = ToId(name);
			if (KeyDoorProgress.IsValidDoorId(fromName))
			{
				id = fromName;
				UnityEditor.EditorUtility.SetDirty(this);
			}
		}
	}

	/// <summary>문이 놓인 씬을 기록한다(KeyDoor가 에디터에서 부른다).</summary>
	public void EditorSetDoorScene(string sceneName)
	{
		if (doorScene == sceneName || string.IsNullOrEmpty(sceneName))
		{
			return;
		}

		if (!string.IsNullOrEmpty(doorScene))
		{
			Debug.Log($"[KeyDoorDefinition] '{name}'의 문 씬을 '{doorScene}'에서 '{sceneName}'(으)로 바꿉니다. 같은 정의의 문이 두 방에 있으면 방 검사가 알려 줍니다.", this);
		}

		doorScene = sceneName;
		UnityEditor.EditorUtility.SetDirty(this);
	}

	/// <summary>에셋 이름을 ID 규칙에 맞게 바꾼다(예: KeyDoor_MeadowGate → keydoor_meadowgate).</summary>
	public static string ToId(string assetName)
	{
		if (string.IsNullOrEmpty(assetName))
		{
			return string.Empty;
		}

		var sb = new System.Text.StringBuilder();
		foreach (char raw in assetName.ToLowerInvariant())
		{
			char c = raw == ' ' || raw == '-' ? '_' : raw;
			bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
			if (!ok || (c == '_' && (sb.Length == 0 || sb[sb.Length - 1] == '_')))
			{
				continue;
			}

			sb.Append(c);
		}

		return sb.ToString().TrimEnd('_');
	}
#endif
}
