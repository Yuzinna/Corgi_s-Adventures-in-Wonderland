using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 씬 오브젝트에 영구 상태(먹은 아이템, 연 문)를 붙이기 위한 고유 ID.
/// 상태는 GameFlags에 "{씬이름}:{guid}" 키로 기록되므로 저장과 불러오기가 자동으로 따라온다.
///
/// - GUID는 에디터에서 자동으로 부여된다.
/// - 프리팹 원본에는 부여하지 않는다(모든 인스턴스가 같은 ID를 갖게 되므로). 씬에 배치한 인스턴스가 각자 받는다.
/// - Ctrl+D 등으로 같은 씬에 중복된 ID가 생기면 한쪽을 새로 발급한다.
/// - 씬 이름이 바뀌면 키가 바뀌므로, 저장 이후에 방 이름을 바꾸지 않는다.
/// </summary>
public class PersistentId : MonoBehaviour
{
	[SerializeField] private string id;

	public string Id => id;

	/// <summary>GameFlags에 기록되는 키.</summary>
	public string Key => $"{gameObject.scene.name}:{id}";

	/// <summary>이미 처리된 상태인지(예: 이미 먹은 아이템).</summary>
	public bool IsDone => GameFlags.Has(Key);

	public void MarkDone()
	{
		GameFlags.Set(Key);
	}

#if UNITY_EDITOR
	private void Reset()
	{
		EnsureUniqueId();
	}

	private void OnValidate()
	{
		if (Application.isPlaying)
		{
			return;
		}

		EnsureUniqueId();
	}

	[ContextMenu("Regenerate Id")]
	private void RegenerateId()
	{
		Undo.RecordObject(this, "Regenerate PersistentId");
		id = System.Guid.NewGuid().ToString("N");
		EditorUtility.SetDirty(this);
	}

	private void EnsureUniqueId()
	{
		if (PrefabUtility.IsPartOfPrefabAsset(this))
		{
			return;
		}

		if (string.IsNullOrEmpty(id) || IsDuplicateInScene())
		{
			Undo.RecordObject(this, "Assign PersistentId");
			id = System.Guid.NewGuid().ToString("N");
			EditorUtility.SetDirty(this);
		}
	}

	private bool IsDuplicateInScene()
	{
		PersistentId[] all = FindObjectsByType<PersistentId>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (PersistentId other in all)
		{
			if (other != this && other.gameObject.scene == gameObject.scene && other.id == id)
			{
				return true;
			}
		}

		return false;
	}
#endif
}
