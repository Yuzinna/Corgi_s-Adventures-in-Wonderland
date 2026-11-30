using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 분홍 산맥(챕터 3)과 최종 지역 방의 지형과 장치(progress.md 3-67장). 동굴 방과 같은 도우미(Ctx)를 쓴다.
///
/// 분홍 산맥은 두 길과 가로대다. 윗길(C02 → C03 → C04)은 오르기와 빛(꽃 점프대, 쿵쿵이 굴, 빛 대포와 받이, 거꾸로 달리기),
/// 아랫길(C05 → C06)은 용암 굴과 불꽃(쿵쿵이 밑 상자, 불꽃 박자 쇠창살, 상자 방패, 매달린 봉화).
/// 두 길 끝의 봉화(Beacon, door_pinkmountain_upper/lower_beacon_lit)를 모두 켜야 정상(C07)의 쇠창살 둘이 열린다. 봉화는 손으로 켤 수 없다:
/// 윗길 봉화는 빛 대포의 빛줄기로, 아랫길 봉화는 불꽃으로 켠다(progress.md 3-76장).
/// 정상의 레버(door_pinkmountain_summit_shortcut_open)가 산기슭(C01)으로 내려가는 지름길을 열어, 한 길을 마치고 다른 길로 간다.
/// 봉화를 켜는 장치는 그 방의 상자를 끝까지 가져와야 움직여서, 정상에서 끝 문으로 거꾸로 들어와도 켤 수 없다.
///
/// 산맥의 새 장치: 용암(KillTilemap, Ctx.Lava), 쿵쿵이(Ctx.Crusher. 중력 방향으로 찍고 상자에 막힌다), 꽃 점프대(Ctx.BouncePad),
/// 불꽃(Ctx.Fireball, Ctx.FireLever), 빛 대포와 빛 받이(Ctx.LightEmitter, Ctx.LightReceiver), 봉화(Ctx.Beacon, Ctx.HangingBeacon), 발판 스위치(Ctx.PressurePlate).
/// 덮어쓰는 입구는 <see cref="RebuildChapterRoom"/>(메뉴 없음, 손으로 고친 방이 사라진다).
/// </summary>
public static partial class CaveRoomScaffold
{
	/// <summary>분홍 산맥과 최종 지역의 방. RebuildChapterRoom이 아는 이름이다.</summary>
	public static readonly string[] MountainRoomNames =
	{
		"PinkMountain_C01", "PinkMountain_C02", "PinkMountain_C03", "PinkMountain_C04",
		"PinkMountain_C05", "PinkMountain_C06", "PinkMountain_C07", "PinkMountain_Ability", "PinkMountain_Rift",
		"Final_C01", "Final_C02", "Final_C03", "Final_C04", "Final_C05",
	};

	/// <summary>분홍 산맥(또는 최종 지역) 방 하나를 이 틀로 덮어쓴다(.meta 유지). 손으로 고친 내용은 사라진다. 에디터에 열린 방은 건너뛴다.</summary>
	public static bool RebuildChapterRoom(string sceneName)
	{
		if (!CanRun())
		{
			return false;
		}

		Action<Ctx> build = ChapterRoomBuilder(sceneName);
		if (build == null)
		{
			Debug.LogWarning(Tag + "알 수 없는 방: " + sceneName);
			return false;
		}

		RoomArea area = sceneName.StartsWith("Final_", StringComparison.Ordinal) ? RoomArea.Final : RoomArea.PinkMountain;
		bool built = BuildRoom(sceneName, StyleFor(area), build, true);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		return built;
	}

	/// <summary>
	/// 꽃 점프대 위를 가로로 오가는 톱날(지름 3칸, 죽는 반경 1.24칸, 레일 5칸). 칼날 중심은 꽃이 놓인 면 + 4라서
	/// 면이나 꽃 위에 서 있는 코기(꽃 위에서 머리가 면 + 1.73)에는 닿지 않고, 꽃에서 튕겨 오르는 길(면 + 1 ~ 5.03)에만 걸린다.
	/// 레일 오른쪽 끝은 내려설 턱의 가장자리(landingEdgeX)에서 1.5칸 앞이라 턱에 내려선 코기에는 닿지 않는다.
	/// 톱날이 왼쪽으로 멀어질 때 꽃을 밟으면 지나간다. 아래 꽃의 튕김(머리가 면 + 5.03)은 위 턱 톱날(위 면 + 4 − 1.24)에 닿지 않는다.
	/// </summary>
	private static void FlowerSaws(Ctx c, string name, float flowerX, float floorTop, float landingEdgeX)
	{
		const float railLength = 5f;
		float railEnd = landingEdgeX - 1.5f;
		c.Saw(name, railEnd - railLength, floorTop + 4f, railLength);
	}

	/// <summary>
	/// 시험 씬 Test_LightAndFire(World/_Test)를 이 틀로 다시 만든다(.meta 유지). 빛 대포·빛 받이·봉화·불꽃 박자·매달린 봉화를 한 방에서 해 본다.
	/// A 빛줄기를 막는 상자를 구덩이에 떨어뜨려 받이 → 쇠창살, B 상자를 발판에 → 빛 대포 → 봉화, C 불꽃이 바위 위 레버를 쳐 쇠창살이 박자에 맞춰 열고 닫힘,
	/// D 발판을 밟으면 매달린 봉화가 내려와 바위를 도는 불꽃에 닿음.
	/// </summary>
	public static bool BuildLightFireTestRoom()
	{
		if (!CanRun())
		{
			return false;
		}

		RoomStyle style = StyleFor(RoomArea.PinkMountain);
		style.Folder = "Assets/00_Scenes/World/_Test";
		bool built = BuildRoom("Test_LightAndFire", style, BuildLightFireTest, true);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		return built;
	}

	private static void BuildLightFireTest(Ctx c)
	{
		c.Setup(80, 16, "빛과 불 시험");
		c.Spawn(5.5f, 0f);

		// A: 빛줄기(바닥 + 0.5)를 막는 상자를 구덩이(x 12..13)에 떨어뜨리면 받이에 닿아 쇠창살이 열린다. 표지판 트리거는 빛줄기가 지나간다.
		c.LightEmitter("A_Emitter", 1, 0, 0f, true);
		c.Sign("A_Sign", 7.5f, 0f, "(시험) 빛줄기는 표지판을 지나간다. 상자를 구덩이에 떨어뜨려라.");
		c.Cube("A_Cube", 9.5f, 0f, false);
		c.Carve(12, -1, 2, 1);
		c.Fill(17, 4, 3, 12);
		global::IronGate gateA = c.IronGate("A_Gate", 18.5f, 0f, 4, null);
		c.LightReceiver("A_Receiver", 16, 0, false, false, gateA);

		// B: 상자를 발판(x 26..28, 상자 전용)에 올리면 오른쪽 빛 대포가 왼쪽으로 쏴 서 있는 봉화를 켠다.
		c.Cube("B_Cube", 23.5f, 0f, false);
		LaserEmitter emitterB = c.LightEmitter("B_Emitter", 39, 0, 180f, false);
		c.PressurePlate("B_Plate", 27f, 0f, false, true, false, emitterB);
		c.Beacon("B_Beacon", 31.5f, 0f, null, "(시험) 봉화가 타올랐다");

		// C: 불꽃이 떠 있는 바위(x 46..49, y 4) 윗면의 레버를 한 바퀴마다 쳐서 쇠창살이 열렸다 닫혔다 한다.
		c.Fill(46, 4, 4, 1);
		c.Fireball("C_Fire", 46.5f, 5.5f, true);
		c.Fill(54, 4, 3, 12);
		global::IronGate gateC = c.IronGate("C_Gate", 55.5f, 0f, 4, null);
		c.FireLever("C_Lever", 48.5f, 6f, 0f, false, gateC);

		// D: 발판(x 63..65)을 밟는 동안 매달린 봉화가 1.5칸 내려와 바위(x 68..71, y 3)를 도는 불꽃에 닿는다.
		c.Fill(68, 3, 4, 1);
		c.Fireball("D_Fire", 68.5f, 4.5f, true);
		global::Beacon hanging = c.HangingBeacon("D_Beacon", 70f, 6.3f, null, "(시험) 매달린 봉화가 타올랐다", 9.25f, 1.5f);
		c.PressurePlate("D_Plate", 64f, 0f, false, true, true, hanging);
	}

	private static Action<Ctx> ChapterRoomBuilder(string sceneName)
	{
		switch (sceneName)
		{
			case "PinkMountain_C01": return BuildMountainC01;
			case "PinkMountain_C02": return BuildMountainC02;
			case "PinkMountain_C03": return BuildMountainC03;
			case "PinkMountain_C04": return BuildMountainC04;
			case "PinkMountain_C05": return BuildMountainC05;
			case "PinkMountain_C06": return BuildMountainC06;
			case "PinkMountain_C07": return BuildMountainC07;
			case "PinkMountain_Ability": return BuildMountainAbility;
			case "PinkMountain_Rift": return BuildMountainRift;
			case "Final_C01": return BuildFinalC01;
			case "Final_C02": return BuildFinalC02;
			case "Final_C03": return BuildFinalC03;
			case "Final_C04": return BuildFinalC04;
			case "Final_C05": return BuildFinalC05;
			default: return null;
		}
	}

	/// <summary>
	/// PinkMountain_C01 산기슭(허브 쪽 입구). 용암 웅덩이(x 12..14), 낮은 천장(y=7)의 쿵쿵이(x=24) 밑에 상자가 놓여 있어 그 상자를 밀며 지나 아랫길 문(→ C05),
	/// 꽃 점프대(x=35, 번짐)로 오른쪽 턱(윗면 3)의 윗길 문(→ C02). 정상에서 내려오는 지름길 문(x=17, 정상의 레버로 열림).
	/// 상자가 쿵쿵이 바로 밑이라 어느 쪽에서 와도(허브 쪽, 두 길에서 돌아올 때) 그 상자로 지난다.
	/// </summary>
	private static void BuildMountainC01(Ctx c)
	{
		c.Setup(48, 16, "산기슭");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToHub", 3.5f, 0f, "Hub_Village");
		c.SavePoint("Bonfire", 8.5f, 0f, "save_pinkmountain_c01");

		c.Lava(12, -1, 3, 1);
		c.Door("Door_Shortcut_ToC07", 17.5f, 0f, "PinkMountain_C07", "C07_4", FlagIds.DoorPinkMountainSummitShortcutOpen, "위에서 잠겨 있다. 정상에서 내려오는 길 같다.", "C01_4");

		c.Fill(20, 7, 11, 9);         // 낮은 천장 x 20..30, y=7
		c.Crusher("Crusher", 24f, 7f);
		c.Cube("Cube_Crusher", 24f, 0f, false);   // 쿵쿵이 바로 밑(양쪽 어디서 와도 밀고 지난다)
		c.Door("Door_ToC05", 28.5f, 0f, "PinkMountain_C05", "C05_1", null, null, "C01_2");

		c.Fill(38, 0, 10, 3);         // 윗길 턱 x 38..47, 윗면 3(꽃은 꽃 윗면 + 3.3까지 튕기므로 1칸 이상 여유)
		c.BouncePad("BouncePad", 35.5f, 0f);
		c.Door("Door_ToC02", 43.5f, 3f, "PinkMountain_C02", "C02_1", null, null, "C01_3");

		c.Sign("Sign_Foot", 10.5f, 0f, "(임시) 분홍 산맥 산기슭. 윗길(오른쪽 위)과 아랫길(쿵쿵이 너머)로 갈라진다.\n두 길 끝의 봉화를 모두 켜야 정상 너머로 갈 수 있다.");
		c.Sign("Sign_Crusher", 19.5f, 0f, "(임시) 쿵쿵이 밑은 상자 없이는 못 지나간다. 밑의 상자를 밀며 지나가라.");
		c.Sign("Sign_Bounce", 32.5f, 0f, "(임시) 꽃에 빛을 비추고 뛰어올라라.");
	}

	/// <summary>
	/// PinkMountain_C02 윗길 1. 용암 바닥 위 기둥(x 11..13, 16..21)을 건너 꽃 점프대 셋으로 오른다: 기둥 B의 꽃 → 가운데 턱(윗면 4, 가로대 문 → C05)
	/// → 턱 끝의 꽃 → 턱 C(윗면 7) → 꽃 → 꼭대기 턱(윗면 10, 문 → C03). 꽃마다 번짐이 필요하다(빨리 하면 한 번에 둘). 가운데 턱의 체크포인트에서 번짐이 다시 찬다.
	/// </summary>
	private static void BuildMountainC02(Ctx c)
	{
		c.Setup(40, 18, "윗길 1");
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToC01", 3.5f, 0f, "PinkMountain_C01", "C01_3", null, null, "C02_1");
		c.Lava(10, -1, 30, 1);        // 용암 바닥 x 10..39

		// 꽃은 꽃 윗면 + 3.3까지 튕긴다. 턱마다 그보다 1.3칸 낮게 두고, 꽃 뒤에 2칸 이상 발판을 남겨
		// 꽃에 올라서다 지나쳐도 용암에 빠지지 않게 한다(튕긴 뒤에만 용암 위를 난다).
		c.Fill(11, 0, 3, 1);          // 기둥 A x 11..13, 윗면 1
		c.Fill(16, 0, 6, 1);          // 기둥 B x 16..21, 윗면 1
		c.BouncePad("Bounce_1", 18.5f, 1f);
		c.Fill(22, 2, 6, 2);          // 가운데 턱 x 22..27, 윗면 4
		c.Door("Door_ToC05", 23.5f, 4f, "PinkMountain_C05", "C05_2", null, null, "C02_2");
		c.Checkpoint("Checkpoint_A", 22.5f, 4f, "save_pinkmountain_c02_a");
		c.BouncePad("Bounce_2", 25.5f, 4f);
		c.Fill(28, 5, 5, 2);          // 턱 C x 28..32, 윗면 7
		c.BouncePad("Bounce_3", 30.5f, 7f);
		c.Fill(33, 8, 7, 2);          // 꼭대기 턱 x 33..39, 윗면 10
		c.Door("Door_ToC03", 37.5f, 10f, "PinkMountain_C03", "C03_1", null, null, "C02_3");

		c.Sign("Sign_Climb", 7.5f, 0f, "(임시) 꽃을 피워 오르자. 빛은 세 번, 가운데 턱에서 다시 찬다.");
	}

	/// <summary>
	/// PinkMountain_C03 윗길 2. 낮은 굴(x 8..31, 천장 y=3)에 쿵쿵이 셋(x 14, 20, 26)이 매달려 있어 달려도 못 피한다(바닥까지 1칸).
	/// 상자를 앞세워 밀면 쿵쿵이가 상자 위에서 멈추고(상자가 코기보다 높다) 그 밑을 지난다.
	/// 굴 끝에서 그 상자를 발판(x 32..33, 상자 전용)에 올리면 굴 바깥 벽의 빛 대포(x=32, y=7)가 꼭대기 턱 밑의 빛 받이(x=36, y=7)를 비추고,
	/// 받이(한 번 닿으면 계속, 방 기억)가 승강기(높이 10)를 켜 위의 문(→ C04)으로 간다. 빛 장치를 처음 배우는 방이다(progress.md 3-76장).
	/// 굴 끝에 가로대 문(→ C06). 가로대로 들어오면 상자가 굴 반대편에 있어 받이를 켜기 전에는 위로 못 간다.
	/// </summary>
	private static void BuildMountainC03(Ctx c)
	{
		c.Setup(44, 14, "윗길 2");
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToC02", 2.5f, 0f, "PinkMountain_C02", "C02_3", null, null, "C03_1");

		c.Cube("Cube_Shield", 7.5f, 0f, false);
		c.Fill(8, 3, 24, 11);         // 낮은 굴 천장 x 8..31, y=3
		c.Crusher("Crusher_1", 14f, 3f);
		c.Crusher("Crusher_2", 20f, 3f);
		c.Crusher("Crusher_3", 26f, 3f);

		c.Door("Door_ToC06", 34.5f, 0f, "PinkMountain_C06", "C06_2", null, null, "C03_2");
		c.Fill(36, 8, 8, 2);          // 꼭대기 턱 x 36..43, 윗면 10
		c.Carve(37, 8, 3, 2);         // 승강기 구멍
		c.Carve(37, -1, 3, 1);        // 승강기 홈
		Elevator lift = c.Elevator("Lift", 38.5f, 0f, 10, null, 35.5f, 36.5f);
		c.Door("Door_ToC04", 41.5f, 10f, "PinkMountain_C04", "C04_1", null, null, "C03_3");

		// 빛 장치: 상자 → 발판 → 빛 대포(굴 바깥 벽, 빛줄기 y=7.5) → 빛 받이(꼭대기 턱 밑, 래치) → 승강기
		c.LightReceiver("LiftReceiver", 36, 7, true, false, lift);
		LaserEmitter emitter = c.LightEmitter("LiftEmitter", 32, 7, 0f, false);
		c.PressurePlate("LiftPlate", 33f, 0f, false, true, false, emitter);

		c.Sign("Sign_Shield", 5.5f, 0f, "(임시) 쿵쿵이는 단단한 것에 닿으면 멈춘다. 상자를 앞세워라.");
		c.Sign("Sign_Light", 36.5f, 0f, "(임시) 상자를 발판에 올리면 빛 대포가 쏜다.\n빛이 받이에 닿으면 승강기가 움직인다.");
	}

	/// <summary>
	/// PinkMountain_C04 윗길 3(윗길 끝). 바닥이 모두 용암(x 6..41)이라 반전을 따르는 상자(x=5)와 함께 뒤집어 천장(y=10)으로 간다.
	/// 기둥 위의 쿵쿵이(x 18, 36)는 뒤집힌 코기에게 위로 찍으므로 천장에서 상자를 앞세워 민다(상자 없이는 못 지나간다).
	/// 천장 구멍(x 22..27, 위에 전기)은 번짐 발판 둘로 상자째 건넌다(6칸: 점프는 가로 약 4칸이라 발판 없이는 못 건넌다).
	/// 천장에 매달린 쿵쿵이는 상자를 밀고 넘을 수 없는 턱이 돼서 두지 않는다.
	/// 끝에서 상자를 천장 발판(x 39..40, 상자 전용)에 올리면 오른쪽 벽의 빛 대포(x=47, y=3)가 왼쪽으로 쏴 봉화 턱(윗면 3)의 봉화를 켠다(윗길 봉화, progress.md 3-76장).
	/// 천장 표시(x=43)로 봉화 턱에 내려와 문(→ C07)으로 내려간다. 정상에서 문으로 들어오면 천장으로 올라갈 상자가 없어 봉화를 못 켠다.
	/// </summary>
	private static void BuildMountainC04(Ctx c)
	{
		c.Setup(48, 14, "윗길 3");
		c.Fill(0, 10, 48, 4);         // 천장 y=10
		c.Spawn(3.5f, 0f);
		c.Door("Door_ToC03", 1.5f, 0f, "PinkMountain_C03", "C03_3", null, null, "C04_1");
		c.Lava(6, -1, 36, 1);         // 용암 바닥 x 6..41

		c.FlipPad("FloorPad", 4, -1, false);
		c.FlipPad("CeilingPad_Back", 2, 10, true);
		c.Cube("Cube_Shield", 5.5f, 0f, true);   // 반전 표시 옆. 함께 천장으로 올라간다
		c.Fill(17, 0, 2, 2);
		c.Crusher("Floor_1", 18f, 2f, true);
		c.Carve(22, 10, 6, 2);        // 천장 구멍 x 22..27(점프로 못 건너게 5칸 이상)
		c.Barrier("GapBarrier", 21.5f, 11.5f, 0f, 7f);
		c.ColorPlatform("GapBridge_1", 23.5f, 10.5f);
		c.ColorPlatform("GapBridge_2", 26.5f, 10.5f);
		c.Fill(35, 0, 2, 2);
		c.Crusher("Floor_2", 36f, 2f, true);

		c.Fill(42, 0, 3, 3);          // 봉화 턱 x 42..44, 윗면 3
		c.FlipPad("CeilingPad_Down", 43, 10, true);
		c.Beacon("UpperBeacon", 43.5f, 3f, FlagIds.DoorPinkMountainUpperBeaconLit, "윗길의 봉화가 타올랐다");
		LaserEmitter emitter = c.LightEmitter("BeaconEmitter", 47, 3, 180f, false);
		c.PressurePlate("BeaconPlate", 40f, 10f, true, true, false, emitter);
		c.Door("Door_ToC07", 46.5f, 0f, "PinkMountain_C07", "C07_1", null, null, "C04_2");

		c.Sign("Sign_Run", 5f, 0f, "(임시) 바닥은 용암. 쿵쿵이도 상자도 중력을 따른다.");
		c.Sign("Sign_Beacon", 42.5f, 3f, "(임시) 윗길의 봉화. 손으로는 켤 수 없다.\n천장 발판에 상자를 올리면 빛 대포가 봉화를 비춘다.");
	}

	/// <summary>
	/// PinkMountain_C05 아랫길 1. 천장 y=7의 용암 굴. 쿵쿵이 셋(x 15, 24, 37) 밑에 상자가 하나씩 놓여 있어 그 상자를 밀며 지나고, 사이사이 용암 구덩이(2칸)를 뛰어넘는다.
	/// 문이 양끝과 가운데(가로대 → C02 가운데 턱)에 있어 어느 쪽에서 와도 지나가게 상자를 쿵쿵이 바로 밑에 둔다.
	/// 구덩이는 쿵쿵이 밑을 벗어날 만큼만 민 상자가 빠지지 않게 쿵쿵이 밑 가장자리에서 2칸 이상 떨어뜨렸다.
	/// 끝(x 44..56)은 불꽃을 처음 보는 곳이다: 떠 있는 바위(x 46..48, y 2..3)를 도는 불꽃이 바위 위 레버를 칠 때마다 쇠창살(x=53)이 열렸다 닫힌다(박자, progress.md 3-76장).
	/// 불꽃의 띠는 바닥 + 1부터라 걸어서는 바위 밑을 지나지만 뛰면 닿는다.
	/// </summary>
	private static void BuildMountainC05(Ctx c)
	{
		c.Setup(60, 12, "아랫길 1");
		c.Fill(0, 7, 60, 5);          // 천장 y=7
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToC01", 3.5f, 0f, "PinkMountain_C01", "C01_2", null, null, "C05_1");

		c.Lava(10, -1, 2, 1);
		c.Crusher("Crusher_1", 15f, 7f);
		c.Cube("Cube_1", 15f, 0f, false);
		c.Lava(19, -1, 2, 1);
		c.Crusher("Crusher_2", 24f, 7f);
		c.Cube("Cube_2", 24f, 0f, false);
		c.Checkpoint("Checkpoint_A", 27.5f, 0f, "save_pinkmountain_c05_a");
		c.Door("Door_ToC02", 30.5f, 0f, "PinkMountain_C02", "C02_2", null, null, "C05_2");
		c.Lava(32, -1, 2, 1);
		c.Crusher("Crusher_3", 37f, 7f);
		c.Cube("Cube_3", 37f, 0f, false);
		c.Lava(41, -1, 2, 1);

		// 불꽃 박자: 바위 위 레버를 한 바퀴(약 2.6초)마다 쳐서 쇠창살이 열렸다 닫힌다.
		c.Fill(46, 2, 3, 2);          // 떠 있는 바위 x 46..48, y 2..3(밑면 2, 윗면 4)
		c.Fireball("Fire_Metronome", 46.5f, 4.5f, true);
		global::IronGate gate = c.IronGate("FireGate", 53.5f, 0f, 7, null);
		c.FireLever("FireLever", 47.5f, 5f, 0f, false, gate);
		c.Door("Door_ToC06", 57.5f, 0f, "PinkMountain_C06", "C06_1", null, null, "C05_3");

		c.Sign("Sign_Tunnel", 7.5f, 0f, "(임시) 쿵쿵이 밑의 상자를 밀며 지나가라. 발밑의 용암도 조심.");
		c.Sign("Sign_Fire", 44.5f, 0f, "(임시) 불꽃이 레버를 칠 때마다 창살이 열리고 닫힌다.\n불꽃 밑에서는 뛰지 마라.");
	}

	/// <summary>
	/// PinkMountain_C06 아랫길 2(아랫길 끝). 낮은 굴(x 12..44, 천장 y=3)의 쿵쿵이 셋을 상자를 앞세워 지나는데, 가운데 용암 구덩이(x 21..26, 2칸 깊이)는
	/// 번짐 발판(용암보다 한 칸 위)으로만 상자를 밀고 건넌다.
	/// 굴 밖(x 45..)에서 그 상자를 발판(x 47..48, 상자 전용)에 올리면 매달린 봉화가 1.5칸 내려와, 떠 있는 바위(x 50..53, y=4)를 도는 불꽃에 닿아 타오른다(아랫길 봉화, progress.md 3-76장).
	/// 봉화는 손으로 켤 수 없고, 정상에서 문(x=57)으로 들어오면 상자가 굴 반대편에 있어 못 켠다.
	/// 시작 쪽에 가로대 문(→ C03).
	/// </summary>
	private static void BuildMountainC06(Ctx c)
	{
		c.Setup(60, 14, "아랫길 2");
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToC05", 2.5f, 0f, "PinkMountain_C05", "C05_3", null, null, "C06_1");
		c.Door("Door_ToC03", 7.5f, 0f, "PinkMountain_C03", "C03_2", null, null, "C06_2");
		c.Checkpoint("Checkpoint_A", 5.5f, 0f, "save_pinkmountain_c06_a");

		c.Cube("Cube_Shield", 10.5f, 0f, false);
		c.Fill(12, 3, 33, 11);        // 낮은 굴 천장 x 12..44, y=3
		c.Crusher("Crusher_1", 17f, 3f);
		c.Carve(21, -1, 6, 1);        // 구덩이 x 21..26
		c.Lava(21, -2, 6, 1);         // 용암은 한 칸 아래(발판 위에 서도 닿지 않게)
		c.ColorPlatform("Bridge_1", 22.5f, -0.5f);
		c.ColorPlatform("Bridge_2", 25.5f, -0.5f);
		c.Crusher("Crusher_2", 31f, 3f);
		c.Crusher("Crusher_3", 38f, 3f);

		// 아랫길 봉화: 상자 → 발판 → 매달린 봉화가 내려와 바위를 도는 불꽃에 닿는다.
		c.Fill(50, 4, 4, 1);          // 떠 있는 바위 x 50..53, y=4(밑면 4, 윗면 5)
		c.Fireball("Fire_Beacon", 50.5f, 5.5f, true);
		global::Beacon beacon = c.HangingBeacon("LowerBeacon", 52f, 7.3f, FlagIds.DoorPinkMountainLowerBeaconLit, "아랫길의 봉화가 타올랐다", 6.25f, 1.5f);
		c.PressurePlate("BeaconPlate", 48f, 0f, false, true, false, beacon);
		c.Door("Door_ToC07", 57.5f, 0f, "PinkMountain_C07", "C07_2", null, null, "C06_3");

		c.Sign("Sign_Bridge", 9.5f, 0f, "(임시) 상자를 앞세우고, 용암 위에서는 빛으로 다리를 놓아라.");
		c.Sign("Sign_Beacon", 46.5f, 0f, "(임시) 아랫길의 봉화는 손으로 켤 수 없다.\n상자를 발판에 올려 봉화를 불꽃까지 내려라.");
	}

	/// <summary>
	/// PinkMountain_C07 정상. 윗길(C04)과 아랫길(C06) 문, 화톳불, 산기슭으로 내려가는 지름길 레버와 문,
	/// 봉화 쇠창살 둘(윗길/아랫길 봉화 플래그로 열림) 너머의 능력 방 문.
	/// </summary>
	private static void BuildMountainC07(Ctx c)
	{
		c.Setup(40, 16, "정상");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC04", 3.5f, 0f, "PinkMountain_C04", "C04_2", null, null, "C07_1");
		c.Door("Door_ToC06", 8.5f, 0f, "PinkMountain_C06", "C06_3", null, null, "C07_2");
		c.SavePoint("Bonfire", 12.5f, 0f, "save_pinkmountain_c07");

		c.Lever("ShortcutLever", 16.5f, 0f, FlagIds.DoorPinkMountainSummitShortcutOpen);
		c.Door("Door_Shortcut_ToC01", 19.5f, 0f, "PinkMountain_C01", "C01_4", FlagIds.DoorPinkMountainSummitShortcutOpen, "레버를 당기면 열릴 것 같다.", "C07_4");

		c.Fill(26, 4, 10, 12);        // 쇠창살 위 천장 x 26..35, y=4
		c.IronGate("UpperBeaconGate", 28.5f, 0f, 4, FlagIds.DoorPinkMountainUpperBeaconLit);
		c.IronGate("LowerBeaconGate", 32.5f, 0f, 4, FlagIds.DoorPinkMountainLowerBeaconLit);
		c.Door("Door_ToAbility", 37.5f, 0f, "PinkMountain_Ability", "Ability_1", null, null, "C07_3");

		c.Sign("Sign_Summit", 22.5f, 0f, "(임시) 정상. 두 쇠창살은 윗길과 아랫길의 봉화로 열린다.\n레버를 당기면 산기슭으로 바로 내려가는 길이 열린다.");
	}

	/// <summary>
	/// PinkMountain_Ability: 챕터 3의 시험장. 시험마다 체크포인트(번짐 다시 참). 앞으로만 가는 방이다(돌아가는 길은 틈 방의 허브 지름길).
	/// - 시험 1 "거꾸로 상자 방패"(x 0..37, 천장 y=8, 바닥 용암): 반전을 따르는 상자와 함께 뒤집어 천장에서 상자를 앞세워 민다.
	///   기둥 위 쿵쿵이(x 16, 23, 30)는 천장까지 2칸뿐이라 달려도 못 피하고, 앞의 상자에 막힌다. 천장 표시(x=36)로 내려온다.
	/// - 시험 2 "톱날을 피해 튕겨라"(x 33..61, 천장 y=10): 꽃 점프대(x 43, 50) 위를 톱날이 가로로 오간다(<see cref="FlowerSaws"/>).
	///   서 있을 때는 닿지 않고 튕겨 오르는 길에만 걸리므로, 톱날이 멀어질 때 꽃을 밟아 위 턱(윗면 3, 6)으로 오른다.
	///   (처음에는 쿵쿵이를 꾀어 지나는 시험이었는데, 쿵쿵이는 상자 없이는 못 지나가게 바뀌어서 톱날로 바꿨다. progress.md 3-75장)
	/// - 시험 3 "모두"(x 61..96, 천장 y=8, 바닥 용암): 뒤집어 상자를 천장으로 민다. 기둥 쿵쿵이(x 71, 83)는 상자로 막고,
	///   천장 구멍(x 75..77, 위에 전기)은 번짐 발판으로 상자째 건너고, 홈(x=88, 뒤 턱 x=89)에 끼워 천장~용암 전기를 끊고, x=93에서 내려온다.
	/// - 시험 4 "불꽃 박자로 빛을 이어라"(x 97..126, 천장 y=9, progress.md 3-76장): 바닥 빛 대포(x=99)의 빛줄기(바닥 + 0.5)를 막는 상자를
	///   구덩이(x 105..106)에 떨어뜨리고, 떠 있는 바위(x 111..113, y=3)를 도는 불꽃이 바위 위 레버를 칠 때마다 빛 대포가 켜지고 꺼진다.
	///   빛이 받이(x=116)에 닿는 동안만 쇠창살(x=118)이 열리므로 박자를 맞춰 지난다. 바위 밑은 걸어서 지나고 뛰면 불꽃에 닿는다.
	/// 끝에 틈 문. 챕터 3은 능력을 주지 않는다(능력은 거꾸로 발바닥과 색 번짐 둘뿐, progress.md 8장).
	/// </summary>
	private static void BuildMountainAbility(Ctx c)
	{
		const int width = 127;
		c.Setup(width, 16, "산맥 끝 (시험장)");
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToC07", 2.5f, 0f, "PinkMountain_C07", "C07_3", null, null, "Ability_1");
		c.Sign("Sign_Intro", 1f, 0f, "(임시) 산맥 끝의 시험장. 한번 들어가면 되돌아올 수 없다.");

		// ---- 시험 1: 거꾸로 상자 방패
		// 천장 y=8 (x 0..41). 내려오는 표시(x=36) 뒤로 천장을 몇 칸 더 둬서 지나쳐도 천장 위에 남는다(바로 끊기면 높은 천장으로 떨어져 갇힌다).
		c.Fill(0, 8, 42, 8);
		c.Lava(10, -1, 23, 1);        // 용암 x 10..32
		c.FlipPad("T1_FloorPad", 5, -1, false);
		c.FlipPad("T1_CeilingPad_Back", 3, 8, true);
		c.Cube("T1_Cube", 7.5f, 0f, true);
		foreach (int x in new[] { 15, 22, 29 })
		{
			c.Fill(x, 0, 2, 4);       // 기둥 윗면 4
			c.Crusher("T1_Crusher_" + x, x + 1f, 4f, true);
		}

		c.FlipPad("T1_CeilingPad_Down", 36, 8, true);
		c.Sign("Sign_T1", 8.5f, 0f, "첫째 시험. 쿵쿵이도 상자도 중력을 따른다.");

		// ---- 시험 2: 톱날을 피해 튕겨라 (바닥 x 33..47, 윗면 0)
		c.Checkpoint("Checkpoint_T2", 38.5f, 0f, "save_pinkmountain_ability_t2");
		c.Fill(38, 10, 33, 6);        // 천장 y=10 (x 38..70)
		c.Lava(48, -1, 13, 1);        // 턱 아래 용암 x 48..60
		c.BouncePad("T2_Bounce_A", 43.5f, 0f);
		c.Fill(46, 1, 7, 2);          // 턱 1 x 46..52, 윗면 3
		c.BouncePad("T2_Bounce_B", 49.5f, 3f);
		c.Fill(52, 4, 9, 2);          // 턱 2 x 52..60, 윗면 6(꽃 B에서 2.5칸)
		FlowerSaws(c, "T2_Saw_A", 43.5f, 0f, 46f);
		FlowerSaws(c, "T2_Saw_B", 49.5f, 3f, 52f);
		c.Sign("Sign_T2", 35.5f, 0f, "둘째 시험. 톱날이 멀어질 때 꽃을 밟아라.");

		// ---- 시험 3: 모두 (바닥 x 61..66, 용암 x 67..90, 끝 단 x 91..96)
		c.Checkpoint("Checkpoint_T3", 63.5f, 0f, "save_pinkmountain_ability_t3");
		c.Fill(61, 8, 36, 8);         // 천장 y=8 (x 61..96, 내려오는 표시 x=93 뒤로 3칸 더)
		c.Lava(67, -1, 24, 1);
		c.FlipPad("T3_FloorPad", 62, -1, false);
		c.FlipPad("T3_CeilingPad_Back", 61, 8, true);
		c.Cube("T3_Cube", 64.5f, 0f, true);
		c.Fill(70, 0, 2, 4);
		c.Crusher("T3_Crusher_1", 71f, 4f, true);
		c.Carve(75, 8, 3, 2);         // 천장 구멍 x 75..77
		c.Barrier("T3_HoleBarrier", 74.5f, 9.5f, 0f, 4f);
		c.ColorPlatform("T3_Bridge", 76.5f, 8.5f);
		c.Fill(81, 0, 2, 4);
		c.Crusher("T3_Crusher_2", 82f, 4f, true);
		c.Carve(88, 8, 1, 1);         // 상자 홈
		c.Fill(89, 7, 1, 1);          // 홈 뒤 천장 턱
		c.Barrier("T3_Barrier", 88.5f, 9.5f, -90f, 10f);
		c.FlipPad("T3_CeilingPad_Down", 93, 8, true);
		c.Sign("Sign_T3", 65.5f, 0f, "셋째 시험. 상자를 끝까지 지켜라.");

		// ---- 시험 4: 불꽃 박자로 빛을 이어라 (x 97..126, 천장 y=9)
		c.Checkpoint("Checkpoint_T4", 97.5f, 0f, "save_pinkmountain_ability_t4");
		c.Fill(97, 9, 30, 7);         // 천장 y=9 (x 97..126)
		LaserEmitter t4Emitter = c.LightEmitter("T4_Emitter", 99, 0, 0f, false);
		c.Cube("T4_Cube", 102.5f, 0f, false);
		c.Carve(105, -1, 2, 1);       // 상자를 떨어뜨릴 구덩이(빛줄기 밑으로)
		c.Fill(111, 3, 3, 1);         // 떠 있는 바위 x 111..113, y=3(밑면 3, 윗면 4). 구덩이에서 뛰어나와 내려선 뒤에 바위 밑을 지나게 2칸 띄운다
		c.Fireball("T4_Fire", 111.5f, 4.5f, true);
		c.FireLever("T4_Lever", 112.5f, 5f, 0f, false, t4Emitter);
		global::IronGate t4Gate = c.IronGate("T4_Gate", 118.5f, 0f, 9, null);
		c.LightReceiver("T4_Receiver", 116, 0, false, false, t4Gate);
		c.Sign("Sign_T4", 100.5f, 0f, "넷째 시험. 불꽃이 빛 대포를 켜고 끈다.\n빛이 받이에 닿는 동안 창살이 열린다.");

		// ---- 틈 문
		c.Door("Door_ToRift", 124.5f, 0f, "PinkMountain_Rift", "Rift_1", null, null, "Ability_2");
	}

	/// <summary>
	/// PinkMountain_Rift: 챕터 3 끝. 복습 구간 넷 + 틈(area_pinkmountain_restored) + 막은 뒤 열리는 허브 지름길(→ 허브 from_PinkMountain_C01).
	/// - R1(x 6..24, 천장 y=7): 상자를 앞세워 쿵쿵이 둘 밑을 지나고 용암 구덩이를 뛰어넘는다. - R2(x 25..45): 꽃으로 턱 둘을 오르는데 둘째 꽃 위를 톱날이 오간다.
	/// - R3(x 46..64, 천장 y=3): 상자를 앞세워 쿵쿵이 굴을 지난다.
	/// - R4(x 68..88, 천장 y=8, progress.md 3-76장): 빛 대포(x=73, 선반 밑)가 쏘는 빛이 받이(x=84)에 닿는 동안 전기벽(x=86)이 켜져 있다.
	///   선반(x 68..73, 윗면 2) 위의 상자를 밀어 떨어뜨려 빛줄기를 가리면 전기벽이 꺼진다. 선반 위 바위(x 69..71, y=5)를 도는 불꽃 때문에 선반에서는 뛰면 안 된다.
	/// </summary>
	private static void BuildMountainRift(Ctx c)
	{
		c.Setup(100, 14, "분홍 산맥의 틈");
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToAbility", 2.5f, 0f, "PinkMountain_Ability", "Ability_2", null, null, "Rift_1");

		// R1: 상자를 앞세워 쿵쿵이 둘을 지나고(상자가 지나는 길에는 구덩이가 없다) 끝의 구덩이를 뛰어넘는다.
		c.Fill(6, 7, 19, 7);          // 천장 y=7 (x 6..24)
		c.Cube("R1_Cube", 8.5f, 0f, false);
		c.Crusher("R1_Crusher_1", 13f, 7f);
		c.Crusher("R1_Crusher_2", 19f, 7f);
		c.Lava(22, -1, 2, 1);
		c.Checkpoint("Checkpoint_A", 25.5f, 0f, "save_pinkmountain_rift_a");

		// R2
		c.BouncePad("R2_Bounce_A", 28.5f, 0f);
		c.Lava(32, -1, 14, 1);        // x 32..45
		c.Fill(31, 1, 7, 2);          // 턱 1 x 31..37, 윗면 3
		c.BouncePad("R2_Bounce_B", 34.5f, 3f);
		c.Fill(37, 4, 9, 2);          // 턱 2 x 37..45, 윗면 6(꽃 B에서 2.5칸)
		FlowerSaws(c, "R2_Saw", 34.5f, 3f, 37f);
		c.Checkpoint("Checkpoint_B", 48.5f, 0f, "save_pinkmountain_rift_b");

		// R3
		c.Cube("R3_Cube", 50.5f, 0f, false);
		c.Fill(52, 3, 13, 11);        // 낮은 굴 천장 x 52..64, y=3
		c.Crusher("R3_Crusher_1", 56f, 3f);
		c.Crusher("R3_Crusher_2", 61f, 3f);
		c.Checkpoint("Checkpoint_C", 66.5f, 0f, "save_pinkmountain_rift_c");

		// R4: 상자로 빛을 가려 전기벽을 끈다(받이에 빛이 닿는 동안 전기벽이 켜진다).
		c.Fill(68, 8, 21, 6);         // 천장 y=8 (x 68..88)
		c.Fill(68, 1, 6, 1);          // 선반 x 68..73, y=1(밑면 1, 윗면 2). 밑으로 코기가 지나간다
		c.Cube("R4_Cube", 70.5f, 2f, false);
		c.Fill(69, 5, 3, 1);          // 떠 있는 바위 x 69..71, y=5(밑면 5, 윗면 6). 선반에서 뛰면 불꽃에 닿는다
		c.Fireball("R4_Fire", 69.5f, 6.5f, true);
		c.LightEmitter("R4_Emitter", 73, 0, 0f, true);
		global::ElectricBarrier r4Barrier = c.Barrier("R4_Barrier", 86.5f, -0.5f, 90f, 9f);
		c.LightReceiver("R4_Receiver", 84, 0, false, false, r4Barrier);
		c.Checkpoint("Checkpoint_D", 89.5f, 0f, "save_pinkmountain_rift_d");

		c.RiftPlug(92.5f, FlagIds.AreaPinkMountainRestored);
		c.Door("Door_ToHub_Shortcut", 97.5f, 0f, "Hub_Village", "from_PinkMountain_C01", FlagIds.AreaPinkMountainRestored, "아직 열리지 않는다", "Rift_2");
		c.Sign("Sign_Rift", 1f, 0f, "(임시) 분홍 산맥의 틈. 배운 것을 모두 써서 건너라.");
	}

	// ------------------------------------------------------------------ 최종 지역(되짚기)
	// 세 챕터의 장치를 되짚는다. 모두 앞으로만 가는 방이다(입구 방의 표지판이 알린다). 구간 구성은 앞 챕터에서 봇으로 확인한 모양을 다시 쓴다.

	/// <summary>Final_C01 최종 지역 입구. 화톳불, 상자를 앞세워 쿵쿵이 둘 밑 지나기(천장 y=7), 회색 벽 문(번짐) 너머 C02 문.</summary>
	private static void BuildFinalC01(Ctx c)
	{
		c.Setup(44, 14, "최종 지역 입구");
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToHub", 3.5f, 0f, "Hub_Village");
		c.SavePoint("Bonfire", 8.5f, 0f, "save_final_c01");
		c.Sign("Sign_Final", 11f, 0f, "(임시) 최종 지역. 초원, 동굴, 산맥에서 배운 것을 모두 되짚는다.\n여기서부터는 끝까지 돌아올 수 없다.");

		c.Fill(14, 7, 13, 7);         // 천장 y=7 (x 14..26)
		c.Cube("Cube_Shield", 13.5f, 0f, false);
		c.Crusher("Crusher_1", 18f, 7f);
		c.Crusher("Crusher_2", 23f, 7f);
		c.GrayWall("GrayDoor", 33.5f, 1.5f);   // 바닥 위 회색 벽 문(1 x 3)
		c.Door("Door_ToC02", 40.5f, 0f, "Final_C02", "C02_1", null, null, "C01_2");
	}

	/// <summary>
	/// Final_C02 되짚는 길: 초원(번짐). A(x 6..34): 번짐 발판 구덩이(x 8..18) → 수정 문(x=24) → 매달린 회색 벽 함정(x=29).
	/// B(x 36..63, 바닥 용암 x 41..63): 꽃 둘로 턱 둘(윗면 3, 6)을 오르고 번짐 발판 둘(x 54..59, 6칸 틈이라 점프로는 못 건넘)을 건너 끝 턱(윗면 6)의 문(→ C03).
	/// </summary>
	private static void BuildFinalC02(Ctx c)
	{
		c.Setup(64, 16, "되짚는 길: 초원");
		c.Spawn(3.5f, 0f);
		c.Door("Door_ToC01", 1.5f, 0f, "Final_C01", "C01_2", null, null, "C02_1");
		c.Checkpoint("Checkpoint_A", 4.5f, 0f, "save_final_c02_a");

		c.Carve(8, -1, 11, 1);        // 구덩이 x 8..18
		c.Barrier("A_PitBarrier", 7.5f, -0.5f, 0f, 12f);
		c.ColorPlatform("A_Bridge_1", 9.5f, -0.5f);
		c.ColorPlatform("A_Bridge_2", 13.5f, -0.5f);
		c.ColorPlatform("A_Bridge_3", 17.5f, -0.5f);
		global::PoweredGate gate = c.PoweredGate("A_Gate", 24.5f, 1.5f);
		c.Crystal("A_Crystal", 21.5f, 0.5f, false, gate);
		c.Fill(26, 8, 8, 8);          // 함정 위 천장 x 26..33, y=8
		c.GrayWall("A_GrayHang", 29.5f, 3.5f);
		c.Barrier("A_Barrier", 29.5f, 8.5f, -90f, 9f);

		c.Checkpoint("Checkpoint_B", 36.5f, 0f, "save_final_c02_b");
		c.Lava(41, -1, 23, 1);        // 용암 x 41..63
		c.BouncePad("B_Bounce_1", 39.5f, 0f);
		c.Fill(42, 1, 7, 2);          // 턱 1 x 42..48, 윗면 3
		c.BouncePad("B_Bounce_2", 45.5f, 3f);
		c.Fill(48, 4, 6, 2);          // 턱 2 x 48..53, 윗면 6
		c.ColorPlatform("B_Bridge_1", 55.5f, 5.5f);   // x 54..56, 윗면 6
		c.ColorPlatform("B_Bridge_2", 58.5f, 5.5f);   // x 57..59
		c.Fill(60, 4, 4, 2);          // 끝 턱 x 60..63, 윗면 6
		c.Door("Door_ToC03", 61.5f, 6f, "Final_C03", "C03_1", null, null, "C02_2");
		c.Sign("Sign_C02", 6f, 0f, "(임시) 초원의 빛을 되짚는다.");
	}

	/// <summary>
	/// Final_C03 되짚는 길: 동굴(반전과 상자). 천장 y=10. A(x 9..33)는 동굴 시험장 시험 1(상자 순서 바꾸기)과 같은 모양,
	/// B(x 36..70)는 시험 3(천장 구멍을 번짐 발판으로 상자째 건너 홈에 끼우고 천장 톱날을 피함)과 같은 모양이다. 끝 문(→ C04).
	/// </summary>
	private static void BuildFinalC03(Ctx c)
	{
		const int width = 72;
		c.Setup(width, 14, "되짚는 길: 동굴");
		c.UseCaveColorPlatform = true;   // 동굴을 되짚는 방이라 색 발판도 동굴 그림
		c.Fill(0, 10, width, 4);      // 천장 y=10
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToC02", 3.5f, 0f, "Final_C02", "C02_2", null, null, "C03_1");
		c.Checkpoint("Checkpoint_A", 6.5f, 0f, "save_final_c03_a");

		// A: 상자 순서 바꾸기
		c.Fill(9, 3, 1, 7);
		c.Cube("A_CubeFollow", 14.5f, 0f, true);
		c.Cube("A_CubeFixed", 17.5f, 0f, false);
		c.FlipPad("A_FloorPad", 20, -1, false);
		c.FlipPad("A_CeilingPad_Back", 12, 10, true);
		c.Carve(21, 10, 2, 1);
		c.Barrier("A_Barrier", 24.5f, 10.5f, -90f, 11f);
		c.Fill(25, 0, 1, 1);
		c.FlipPad("A_CeilingPad_Down", 29, 10, true);

		// B: 상자 나르기 + 천장 톱날
		c.Checkpoint("Checkpoint_B", 37.5f, 0f, "save_final_c03_b");
		c.FlipPad("B_CeilingPad_Back", 38, 10, true);
		c.FlipPad("B_FloorPad", 39, -1, false);
		c.Cube("B_Cube", 41.5f, 0f, true);
		c.Fill(43, 0, 1, 1);
		c.Carve(45, 10, 3, 2);
		c.Barrier("B_HoleBarrier", 44.5f, 11.5f, 0f, 4f);
		c.ColorPlatform("B_Bridge", 46.5f, 10.5f);
		c.Carve(51, 10, 1, 1);
		c.Fill(52, 9, 1, 1);
		c.Barrier("B_Barrier", 51.5f, 11.5f, -90f, 12f);
		c.Saw("B_Saw", 56f, 8.5f, 6f);
		c.Carve(58, 10, 2, 1);
		c.FlipPad("B_CeilingPad_Down", 67, 10, true);
		c.Door("Door_ToC04", 70.5f, 0f, "Final_C04", "C04_1", null, null, "C03_2");
		c.Sign("Sign_C03", 7.5f, 0f, "(임시) 동굴의 거꾸로를 되짚는다.");
	}

	/// <summary>
	/// Final_C04 되짚는 길: 산맥(쿵쿵이). A(x 0..37)는 산맥 시험장 시험 1(거꾸로 상자 방패), B(x 33..61)는 시험 2(톱날을 피해 꽃 오르기)와 같은 모양,
	/// C(x 61..79, 천장 y=7)는 상자를 앞세워 쿵쿵이 둘 밑 지나기. 끝 문(→ C05).
	/// </summary>
	private static void BuildFinalC04(Ctx c)
	{
		c.Setup(82, 16, "되짚는 길: 산맥");
		c.UseMountainSaw = true;   // 산맥을 되짚는 방이라 톱날도 산맥 그림
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToC03", 2.5f, 0f, "Final_C03", "C03_2", null, null, "C04_1");

		// A: 거꾸로 상자 방패 (천장 x 0..41, 내려오는 표시 x=36 뒤로 여유)
		c.Fill(0, 8, 42, 8);
		c.Lava(10, -1, 23, 1);
		c.FlipPad("A_FloorPad", 5, -1, false);
		c.FlipPad("A_CeilingPad_Back", 3, 8, true);
		c.Cube("A_Cube", 7.5f, 0f, true);
		foreach (int x in new[] { 15, 22, 29 })
		{
			c.Fill(x, 0, 2, 4);
			c.Crusher("A_Crusher_" + x, x + 1f, 4f, true);
		}

		c.FlipPad("A_CeilingPad_Down", 36, 8, true);

		// B: 톱날을 피해 튕겨라
		c.Checkpoint("Checkpoint_B", 38.5f, 0f, "save_final_c04_b");
		c.Fill(38, 10, 23, 6);        // 천장 y=10 (x 38..60)
		c.Lava(48, -1, 13, 1);
		c.BouncePad("B_Bounce_A", 43.5f, 0f);
		c.Fill(46, 1, 7, 2);
		c.BouncePad("B_Bounce_B", 49.5f, 3f);
		c.Fill(52, 4, 9, 2);
		FlowerSaws(c, "B_Saw_A", 43.5f, 0f, 46f);
		FlowerSaws(c, "B_Saw_B", 49.5f, 3f, 52f);

		// C: 상자를 앞세워 쿵쿵이 둘 밑 지나기 (바닥 x 61..81)
		c.Checkpoint("Checkpoint_C", 62.5f, 0f, "save_final_c04_c");
		c.Fill(64, 7, 18, 9);         // 천장 y=7 (x 64..81)
		c.Cube("C_Cube", 65.5f, 0f, false);
		c.Crusher("C_Crusher_1", 70f, 7f);
		c.Crusher("C_Crusher_2", 76f, 7f);
		c.Door("Door_ToC05", 80.5f, 0f, "Final_C05", "C05_1", null, null, "C04_2");
		c.Sign("Sign_C04", 8.5f, 0f, "(임시) 산맥의 무게를 되짚는다.");
	}

	/// <summary>
	/// Final_C05 마지막 방. A(x 6..34): 번짐 발판 구덩이 → 매달린 회색 벽 함정. B(x 36..72, 천장 y=8, 바닥 용암): 반전을 따르는 상자와 함께 뒤집어
	/// 기둥 쿵쿵이(x 45, 55)를 상자로 막고 홈(x=63, 뒤 턱 x=64)에 끼워 천장~용암 전기를 끊고 x=68에서 내려온다. 끝에 SLOT_Ending.
	/// </summary>
	private static void BuildFinalC05(Ctx c)
	{
		c.Setup(80, 16, "마지막 방");
		c.Spawn(3.5f, 0f);
		c.Door("Door_ToC04", 1.5f, 0f, "Final_C04", "C04_2", null, null, "C05_1");
		c.Checkpoint("Checkpoint_A", 4.5f, 0f, "save_final_c05_a");

		c.Carve(8, -1, 11, 1);
		c.Barrier("A_PitBarrier", 7.5f, -0.5f, 0f, 12f);
		c.ColorPlatform("A_Bridge_1", 9.5f, -0.5f);
		c.ColorPlatform("A_Bridge_2", 13.5f, -0.5f);
		c.ColorPlatform("A_Bridge_3", 17.5f, -0.5f);
		c.Fill(21, 8, 9, 8);          // 함정 위 천장 x 21..29
		c.GrayWall("A_GrayHang", 25.5f, 3.5f);
		c.Barrier("A_Barrier", 25.5f, 8.5f, -90f, 9f);

		c.Checkpoint("Checkpoint_B", 33.5f, 0f, "save_final_c05_b");
		c.Fill(36, 8, 44, 8);         // 천장 y=8 (x 36..79, 내려오는 표시 x=68 뒤로 끝까지)
		c.Lava(41, -1, 25, 1);        // 용암 x 41..65
		c.FlipPad("B_FloorPad", 37, -1, false);
		c.FlipPad("B_CeilingPad_Back", 36, 8, true);
		c.Cube("B_Cube", 39.5f, 0f, true);
		foreach (int x in new[] { 44, 54 })
		{
			c.Fill(x, 0, 2, 4);
			c.Crusher("B_Crusher_" + x, x + 1f, 4f, true);
		}

		c.Carve(63, 8, 1, 1);
		c.Fill(64, 7, 1, 1);
		c.Barrier("B_Barrier", 63.5f, 9.5f, -90f, 10f);
		c.FlipPad("B_CeilingPad_Down", 68, 8, true);

		c.Slot("SLOT_Ending", 74.5f, 1f);
		c.Sign("Sign_End", 72f, 0f, "(임시) 마지막 방. 엔딩 연결은 나중에 SLOT_Ending에 한다.");
		c.Sign("Sign_C05", 6f, 0f, "(임시) 마지막 방. 모든 것을 되짚는다.");
	}
}
