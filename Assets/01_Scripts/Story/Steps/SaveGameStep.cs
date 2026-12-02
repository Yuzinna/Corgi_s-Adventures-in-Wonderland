using System.Collections;
using UnityEngine;

/// <summary>
/// 세이브 포인트에서 E를 누르지 않고 그 세이브 포인트에 저장한다(대화창 없음). 저장은 세이브 포인트에서만 한다는 규칙의 유일한 예외로,
/// 허브 꼭대기 문(Door_ToFinal)의 엔딩이 화면을 덮은 뒤 마을 화톳불(SavePoint_Village)에 저장한다(progress.md 3-96장).
/// 그래서 마지막 저장 뒤에 되찾은 지역과 허브의 색도 세이브에 남고, 엔딩 뒤 메인 메뉴의 배경이 화면 전체 컬러가 되며, 이어하기는 그 세이브 포인트에서 시작한다.
/// 세이브 포인트는 이 이벤트와 같은 씬(지금 방)의 것을 넣는다.
/// </summary>
[AddComponentMenu("Corgi/Story/Save Game Step")]
public class SaveGameStep : StoryStep
{
	[Tooltip("저장할 세이브 포인트(이 방의 것). 이어하기가 여기서 시작한다.")]
	[SerializeField] private RoomSavePoint savePoint;

	public override IEnumerator Run(StoryContext context)
	{
		if (savePoint == null)
		{
			Debug.LogError("[SaveGameStep] 저장할 세이브 포인트(Save Point)가 비어 있습니다.", this);
			yield break;
		}

		if (!savePoint.SaveHere())
		{
			Debug.LogError($"[SaveGameStep] {savePoint.name}에 저장하지 못했습니다.", this);
		}
	}
}
