using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 챕터마다 방(씬)과 방을 잇는 문만 만드는 메뉴. 방 안쪽(지형, 퍼즐, 위험물)은 비워 둔다:
/// 바닥과 벽, 시작 위치, 문, 역할을 적은 표지판, 그리고 챕터 진행에 꼭 필요한 것(캠프의 세이브 포인트, 틈, 지름길 레버)만 둔다.
///
/// 뼈대(map-structure-ideas.pdf의 추천, 그림은 progress.md 3-58장)
/// - 동굴(수직 우물형, 10방)은 CaveRoomScaffold, 분홍 산맥(두 길과 가로대, 9방)과 최종 지역(되짚기, 5방)은 CaveRoomScaffold.Mountain이
///   지형과 장치까지 만든다(progress.md 3-64, 3-67~3-69장). 그래서 지금 이 메뉴가 만들 방은 없다(새 챕터의 빈 방을 더할 때 쓴다).
///
/// 이미 있는 씬은 건너뛴다(다시 눌러도 덮어쓰지 않는다). 문 하나짜리 임시 방(루트가 PlaceholderRoom)은 교체한다.
/// 기존 방(초원)의 문 재연결은 이 메뉴가 하지 않는다.
/// </summary>
public static class ChapterSkeletons
{
	private const string Tag = "[ChapterSkeletons] ";

	private const int RoomWidth = 40;
	private const int RoomHeight = 14;
	private const float LeftDoor = 3.5f;
	private const float RightDoor = RoomWidth - 3.5f;
	private const float MiddleDoor = RoomWidth * 0.5f + 0.5f;

	[MenuItem("Tools/Corgi/Rooms/Build Chapter Skeletons")]
	public static void BuildAll()
	{
		int built = 0;
		int skipped = 0;
		foreach (Room room in Rooms())
		{
			Room current = room;
			if (CaveRoomScaffold.BuildRoom(current.Area, current.Scene, c => current.Build(c)))
			{
				built++;
			}
			else
			{
				skipped++;
			}
		}

		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		Debug.Log($"{Tag}챕터 뼈대: 만든 방 {built}개, 건너뜀 {skipped}개. 이어서 Tools/Corgi/Validate All Rooms로 검사하세요.");
	}

	private sealed class Room
	{
		public RoomArea Area;
		public string Scene;
		public Action<CaveRoomScaffold.IRoomScaffold> Build;
	}

	private struct DoorSpec
	{
		public string Name;
		public float X;
		public string Target;
		public string TargetEntrance;
		public string Flag;
		public string Locked;

		public DoorSpec(string name, float x, string target, string targetEntrance = null, string flag = null, string locked = null)
		{
			Name = name;
			X = x;
			Target = target;
			TargetEntrance = targetEntrance;
			Flag = flag;
			Locked = locked;
		}
	}

	private static IEnumerable<Room> Rooms()
	{
		// 지금은 만들 방이 없다. 동굴은 CaveRoomScaffold, 분홍 산맥과 최종 지역은 CaveRoomScaffold.Mountain이 지형과 장치까지 만든다
		// (progress.md 3-64, 3-67~3-69장). 새 챕터의 빈 방이 필요하면 여기에 Make(...)로 더한다.
		yield break;
	}

	private static Room Make(RoomArea area, string scene, string displayName, int width, int height, string sign, params DoorSpec[] doors)
	{
		return Make(area, scene, displayName, width, height, sign, null, doors);
	}

	private static Room Make(RoomArea area, string scene, string displayName, int width, int height, string sign, Action<CaveRoomScaffold.IRoomScaffold> extra, params DoorSpec[] doors)
	{
		return new Room
		{
			Area = area,
			Scene = scene,
			Build = c =>
			{
				c.Setup(width, height, displayName);
				c.Spawn(6.5f, 0f);
				foreach (DoorSpec door in doors)
				{
					c.Door(door.Name, door.X, 0f, door.Target, door.TargetEntrance, door.Flag, door.Locked);
				}

				c.Sign("Sign_Room", 10.5f, 0f, sign);
				if (area == RoomArea.Cave)
				{
					for (float x = 12.5f; x < width - 4f; x += 12f)
					{
						c.Torch(x, 2.2f);
					}
				}

				extra?.Invoke(c);
			},
		};
	}
}
