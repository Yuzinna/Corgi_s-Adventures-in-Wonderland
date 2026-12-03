using UnityEngine;

/// <summary>
/// 탐험형 세이브 포인트(파란 네모). 입구(RoomEntrance)의 한 종류다: 같은 오브젝트가 입구 ID를 가지므로
/// "이어하기", "세이브 포인트 부활", "방 이동"이 모두 (씬, 입구 ID) 한 쌍으로 처리된다.
///
/// - **E를 눌러야만 저장한다**(닿기만 해서는 아무 일도 없다, progress.md 3-89장). 저장하면 언제나 대화창에 <see cref="savedLine"/>이 뜬다.
/// - E로 저장하면 이 방의 부활 위치도 여기가 되고(죽으면 여기서 다시 시작), 저장할 때마다 색 번짐 횟수가 가득 찬다(progress.md 3-102장).
///   (예전에는 같은 오브젝트에 붙인 RoomCheckpoint가 닿을 때 하던 일이다. 이제 세이브 포인트에 붙은 RoomCheckpoint는 아무 일도 하지 않는다.)
/// - E로 조사할 수 있다는 표시(<see cref="InteractSparkle"/>, 반짝이는 작은 도트)를 언제나 스스로 붙인다. 그래서 이미 놓인 방도 따로 고칠 필요가 없다.
/// - GameSession을 통해 디스크에 저장하고, 이 방의 장치 상태(방 기억)도 함께 저장한다.
/// 기존 SavePointLogic(Middle 씬 방식)은 레거시로 두고 건드리지 않는다. 입구 ID는 RoomEntrance의 Entrance Id를 쓴다(방 안에서 유일해야 한다).
/// </summary>
[RequireComponent(typeof(RoomEntrance))]
[RequireComponent(typeof(Collider2D))]
public class RoomSavePoint : MonoBehaviour, IInteractable
{
	[Tooltip("저장하면 대화창에 뜨는 문구. {Interact} 같은 키 표시는 지금 키 이름으로 바뀐다.")]
	[SerializeField, TextArea] private string savedLine = "진행 상황이 저장되었다.";

	[Tooltip("저장하면서 색 번짐 횟수가 다시 찼을 때(쓴 횟수가 있었을 때) 저장 문구 다음 줄에 붙는 문구. {0}은 능력 이름(색 번짐).")]
	[SerializeField] private string refilledLine = "{0}이 다시 찼다.";

	[Tooltip("디스크에 쓰지 못했을 때 뜨는 문구.")]
	[SerializeField] private string failedLine = "저장하지 못했다.";

	private RoomEntrance _entrance;
	private Collider2D _trigger;

	private void Reset()
	{
		InteractableDefaults.Apply(this);
	}

	private void Awake()
	{
		_entrance = GetComponent<RoomEntrance>();
		_trigger = GetComponent<Collider2D>();
		if (_trigger != null)
		{
			_trigger.isTrigger = true;
		}

		InteractSparkle.AttachTo(gameObject);
	}

	public void Interact(PlayerLogic player)
	{
		if (player == null || _entrance == null || string.IsNullOrEmpty(_entrance.EntranceId))
		{
			return;
		}

		string sceneName = gameObject.scene.name;
		string entranceId = _entrance.EntranceId;

		// 부활 위치를 여기로(체크포인트). 저장할 때마다 색 번짐 횟수도 가득 채운다(몇 번째 저장이든, 같은 세이브 포인트여도).
		GameSession.SetLastEntrance(sceneName, entranceId);
		PlayerColorBloom bloom = player.GetComponentInParent<PlayerColorBloom>();
		if (bloom == null)
		{
			bloom = player.GetComponentInChildren<PlayerColorBloom>();
		}

		bool refilled = bloom != null && bloom.RefillCharges();
		bool saved = SaveHere();
		if (saved)
		{
			GameSounds.Play(s => s.save); // E로 저장했을 때만(엔딩의 SaveGameStep은 화면이 덮인 뒤라 소리를 내지 않는다).
		}

		string text = saved ? savedLine : failedLine;
		if (refilled && !string.IsNullOrEmpty(refilledLine))
		{
			text += "\n" + string.Format(refilledLine, PlayerAbilities.DisplayName(AbilityIds.ColorBloom));
		}

		DialogueBox.Show(new[] { text }, null, player);
	}

	/// <summary>
	/// 이 세이브 포인트에 저장한다(부활 위치, 이 방의 장치 상태, 디스크). 대화창과 색 번짐 채우기는 하지 않는다.
	/// E로 저장할 때(<see cref="Interact"/>)와 엔딩 문의 <see cref="SaveGameStep"/>(progress.md 3-96장)이 쓴다. 디스크에 썼으면 true.
	/// </summary>
	public bool SaveHere()
	{
		if (_entrance == null || string.IsNullOrEmpty(_entrance.EntranceId))
		{
			return false;
		}

		string sceneName = gameObject.scene.name;
		string entranceId = _entrance.EntranceId;
		GameSession.SetLastEntrance(sceneName, entranceId);

		// 이 방의 장치 상태도 함께 저장한다(이어하기로 이 방에서 시작하면 그대로 놓인다).
		RoomDeviceMemory.Capture(gameObject.scene);
		RoomInfo room = RoomInfo.Current;
		string roomName = room != null ? room.DisplayName : null;
		bool saved = GameSession.SaveAtSavePoint(sceneName, entranceId, roomName: roomName);
		if (saved)
		{
			// 저장하는 방이 곧 이 세이브 포인트에서 시작하는 방이다. 사망 부활과 이어하기가 같은 값을 쓴다.
			GameSession.IsExploration = true;
			Debug.Log($"[RoomSavePoint] Saved at {sceneName}/{entranceId}");
		}

		return saved;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.9f);
		Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.45f);
	}
}
