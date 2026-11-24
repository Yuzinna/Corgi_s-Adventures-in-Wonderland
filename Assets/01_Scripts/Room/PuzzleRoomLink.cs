using System.Collections;
using UnityEngine;

/// <summary>
/// 기존 퍼즐 맵(Last/ 복제)의 보상 문(<see cref="ClearDoor"/>)을 탐험형 방 이동에 잇는다. ClearDoor와 같은 오브젝트에 붙인다.
/// - 열쇠를 모두 모아 열린 문에 들어가면 영구 플래그(<see cref="FlagIds.PuzzleSolved"/>)를 켜고 지정한 방(보통 갈림길)의 입구로 돌아간다.
///   ClearDoor.nextSceneName의 일방통행을 대신한다(ClearDoor가 이 컴포넌트를 발견하면 여기로 넘긴다).
/// - 이미 푼 방에 다시 들어오면 문이 연출 없이 처음부터 열려 있다. 상자, 스위치, 열쇠 같은 퍼즐 오브젝트는 방에 들어올 때마다 초기화된다.
/// </summary>
[RequireComponent(typeof(ClearDoor))]
public class PuzzleRoomLink : MonoBehaviour
{
	[Tooltip("문에 들어가면 돌아갈 방의 씬 이름(보통 이 방과 이어진 갈림길). 빌드 설정에 등록돼 있어야 한다.")]
	[SerializeField] private string returnScene;

	[Tooltip("돌아갈 방의 RoomEntrance ID. 비워 두면 \"from_{이 방의 씬 이름}\" 입구로 간다.")]
	[SerializeField] private string returnEntranceId;

	[SerializeField] private float fadeDuration = 0.35f;

	private ClearDoor _door;
	private bool _leaving;

	public string ReturnScene => returnScene;
	public string ReturnEntranceId => string.IsNullOrEmpty(returnEntranceId)
		? RoomEntrance.IdFromScene(gameObject.scene.name)
		: returnEntranceId;

	/// <summary>이 방의 "해결됨" 플래그 ID.</summary>
	public string SolvedFlagId => FlagIds.PuzzleSolved(gameObject.scene.name);

	public bool IsSolved => GameFlags.Has(SolvedFlagId);

	private void Awake()
	{
		_door = GetComponent<ClearDoor>();
	}

	private IEnumerator Start()
	{
		// ClearDoor.Start가 열쇠 수를 세고 문 빛을 끈 다음에 열린 상태로 만든다.
		yield return null;

		if (IsSolved && _door != null)
		{
			_door.OpenInstantly();
		}
	}

	/// <summary>ClearDoor가 열린 문에 플레이어가 들어왔을 때 부른다.</summary>
	public void OnCleared()
	{
		if (_leaving)
		{
			return;
		}

		if (SceneTransitionManager.Instance == null)
		{
			Debug.LogWarning("[PuzzleRoomLink] SceneTransitionManager is missing.", this);
			return;
		}

		_leaving = true;
		GameFlags.Set(SolvedFlagId);
		SceneTransitionManager.Instance.LoadRoom(returnScene, ReturnEntranceId, fadeDuration);
	}
}
