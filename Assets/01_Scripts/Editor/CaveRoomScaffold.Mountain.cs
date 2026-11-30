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
	/// 거울과 불꽃 길(분홍 산맥 다시 짜기): E 회전 거울을 E로 돌려 빛을 위로 꺾어 받이 → 쇠창살, F 거울 상자를 턱까지 밀어 빛을 받이로 꺾음,
	/// G 높은 턱의 상자를 떠 있는 바위 위로 떨어뜨리면 불꽃 길이 1칸 높아져 그 높이의 매달린 봉화에 닿음, H 불꽃이 바위 위 회전 거울을 지날 때마다 돌려 받이가 번갈아 켜짐.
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
		c.Setup(146, 16, "빛과 불 시험");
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

		// E: 회전 거울(x=86, '\')이 빛을 바닥으로 꺾는다. 거울 앞에서 E를 누르면 '/'가 되어 위의 받이(x=86, y=6)로 꺾여 쇠창살이 열린다.
		c.LightEmitter("E_Emitter", 81, 0, 0f, true);
		c.RotatingMirror("E_Mirror", 86, 0, false, true, false);
		c.Fill(89, 4, 3, 12);
		global::IronGate gateE = c.IronGate("E_Gate", 90.5f, 0f, 4, null);
		c.LightReceiver("E_Receiver", 86, 6, false, false, gateE);

		// F: 거울 상자('/')가 빛을 위로 꺾는다. 턱(x=105)까지 밀면 꺾인 빛이 받이(x=104, y=7)에 닿아 쇠창살이 열린다.
		c.LightEmitter("F_Emitter", 96, 0, 0f, true);
		c.MirrorCube("F_Cube", 99.5f, 0f, false, true);
		c.Fill(105, 0, 1, 1);
		c.Fill(108, 4, 3, 12);
		global::IronGate gateF = c.IronGate("F_Gate", 109.5f, 0f, 4, null);
		c.LightReceiver("F_Receiver", 104, 7, false, false, gateF);

		// G: 떠 있는 바위(x 120..123, y=2) 위를 도는 불꽃은 바위 윗면 + 1까지만 닿는다. 높은 턱(x 114..120, 윗면 7)의 상자를 밀어 떨어뜨려
		// 바위 위에 얹으면 불꽃 길이 상자를 넘어가며 1칸 높아져 매달린 봉화(트리거 바닥 4.52)에 닿는다.
		c.Fill(120, 2, 4, 1);
		c.Fireball("G_Fire", 120.5f, 3.5f, true);
		c.Fill(114, 6, 7, 1);
		c.Cube("G_Cube", 118.5f, 7f, false);
		c.HangingBeacon("G_Beacon", 121.5f, 5f, null, "(시험) 상자를 넘은 불꽃이 봉화를 켰다", 10.55f, 0f);

		// H: 불꽃이 바위(x 132..135, y=3) 윗면의 회전 거울(x=134)을 지날 때마다 돌린다. '/'일 때만 빛(y=4.5)이 받이(x=134, y=8)로 꺾여 쇠창살이 열린다.
		c.Fill(132, 3, 4, 1);
		c.Fireball("H_Fire", 132.5f, 4.5f, true);
		c.LightEmitter("H_Emitter", 128, 4, 0f, true);
		c.RotatingMirror("H_Mirror", 134, 4, true, false, true);
		c.Fill(139, 4, 3, 12);
		global::IronGate gateH = c.IronGate("H_Gate", 140.5f, 0f, 4, null);
		c.LightReceiver("H_Receiver", 134, 8, false, false, gateH);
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
	/// PinkMountain_C02 윗길 1: 빛을 처음 잇는 방(progress.md 3-77장). 들어오는 선반(x 0..8, 윗면 1) 끝의 빛 대포(x=0)가 쏘는 빛(y 1.5)을 상자(x=7)가 막고 있다.
	/// 상자를 선반 끝에서 바닥(x 9..11, 윗면 0)으로 밀어 떨어뜨리면 빛이 상자 위로 용암(x 12..39)을 건너 가운데 턱 밑의 받이(x=22, y=1)에 닿고,
	/// 받이가 이동 발판(윗면 3, x 13..21 왕복)을 움직인다. 떨어진 상자를 디딤돌로 발판에 올라 가운데 턱(x 22..27, 윗면 4, 가로대 문 → C05)으로 건너간다. 그 위로는 꽃 점프대 둘(조연, 번짐)로 턱 C(윗면 7)와 꼭대기 턱(윗면 10, 문 → C03)에 오른다.
	/// 가운데 턱의 체크포인트에서 번짐이 다시 찬다.
	/// </summary>
	private static void BuildMountainC02(Ctx c)
	{
		c.Setup(40, 18, "윗길 1");
		c.Fill(0, 0, 9, 1);           // 들어오는 선반 x 0..8, 윗면 1
		c.Spawn(5.5f, 1f);
		c.Door("Door_ToC01", 3.5f, 1f, "PinkMountain_C01", "C01_3", null, null, "C02_1");
		c.Lava(12, -1, 28, 1);        // 용암 바닥 x 12..39

		// 빛 잇기: 상자를 선반에서 떨어뜨리면 빛이 받이에 닿아 이동 발판이 움직인다. 떨어진 상자는 발판에 오르는 디딤돌이다.
		c.LightEmitter("Emitter_Shelf", 0, 1, 0f, true);
		c.Cube("Cube_Block", 7.5f, 1f, false);
		c.Fill(22, 2, 6, 2);          // 가운데 턱 x 22..27, 윗면 4
		global::PoweredMover mover = c.Mover("Mover", 14.5f, 2.5f, 5f, 0f, 2f);
		c.LightReceiver("Receiver_Ledge", 22, 1, false, false, mover);
		c.Door("Door_ToC05", 23.5f, 4f, "PinkMountain_C05", "C05_2", null, null, "C02_2");
		c.Checkpoint("Checkpoint_A", 22.5f, 4f, "save_pinkmountain_c02_a");

		// 꽃 둘(조연): 꽃은 꽃 윗면 + 3.3까지 튕긴다. 꽃 뒤에 2칸 이상 발판을 남겨 지나쳐도 용암에 빠지지 않게 한다.
		c.BouncePad("Bounce_2", 25.5f, 4f);
		c.Fill(28, 5, 5, 2);          // 턱 C x 28..32, 윗면 7
		c.BouncePad("Bounce_3", 30.5f, 7f);
		c.Fill(33, 8, 7, 2);          // 꼭대기 턱 x 33..39, 윗면 10
		c.Door("Door_ToC03", 37.5f, 10f, "PinkMountain_C03", "C03_1", null, null, "C02_3");

		c.Sign("Sign_Light", 6f, 1f, "(임시) 빛줄기는 다치지 않는다. 상자가 빛을 막고 있다.\n빛이 받이에 닿으면 발판이 움직인다.");
		c.Sign("Sign_Climb", 26.5f, 4f, "(임시) 꽃을 피워 오르자.");
	}

	/// <summary>
	/// PinkMountain_C03 윗길 2: 회전 거울(progress.md 3-77장). 왼쪽 선반(x 0..3, 윗면 7) 위의 빛 대포가 오른쪽으로 쏘는 빛(y 7.5)을
	/// 높은 거울(x=10, y=7, 바닥 레버 x=8로 돌림)이 아래로, 바닥 거울(x=10, E)이 오른쪽으로, 바닥 거울(x=33, E)이 위로 꺾어
	/// 꼭대기 턱 밑의 받이(x=33, y=7, 한 번 닿으면 계속, 방 기억)에 닿게 하면 승강기(높이 10)가 켜져 위의 문(→ C04)으로 간다.
	/// 세 거울은 처음에 모두 엇나가 있다. 가로대 문(→ C06, x=34.5)으로 들어와도 같은 거울을 돌려 올라간다.
	/// </summary>
	private static void BuildMountainC03(Ctx c)
	{
		c.Setup(44, 14, "윗길 2");
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToC02", 2.5f, 0f, "PinkMountain_C02", "C02_3", null, null, "C03_1");

		c.Fill(0, 6, 4, 1);           // 선반 x 0..3(밑면 6, 윗면 7)
		c.LightEmitter("Emitter", 3, 7, 0f, true);
		global::RotatingMirror high = c.RotatingMirror("Mirror_High", 10, 7, true, false, false);   // '/': 위로 엇나감. 레버로 '\'(아래)
		c.GateLever("Lever_High", 8.5f, 0f, high, false, null);
		c.RotatingMirror("Mirror_Low", 10, 0, true, true, false);   // '/': 왼쪽으로 엇나감. E로 '\'(오른쪽)
		c.RotatingMirror("Mirror_Lift", 33, 0, false, true, false); // '\': 바닥으로 엇나감. E로 '/'(위)

		c.Door("Door_ToC06", 34.5f, 0f, "PinkMountain_C06", "C06_2", null, null, "C03_2");
		c.Fill(33, 8, 11, 2);         // 꼭대기 턱 x 33..43, 윗면 10
		c.Carve(37, 8, 3, 2);         // 승강기 구멍
		c.Carve(37, -1, 3, 1);        // 승강기 홈
		Elevator lift = c.Elevator("Lift", 38.5f, 0f, 10, null, 35.5f, 36.5f);
		c.LightReceiver("LiftReceiver", 33, 7, true, false, lift);
		c.Door("Door_ToC04", 41.5f, 10f, "PinkMountain_C04", "C04_1", null, null, "C03_3");

		c.Sign("Sign_Mirror", 6.5f, 0f, "(임시) 거울 앞에서 E를 누르면 돈다. 높은 거울은 레버로 돌린다.\n빛을 받이까지 이으면 승강기가 움직인다.");
	}

	/// <summary>
	/// PinkMountain_C04 윗길 3(윗길 끝). 바닥이 거의 용암이라 반전을 따르는 거울 상자(x=5)와 함께 뒤집어 천장(y=10)으로 간다.
	/// 상자는 거울 상자('\')다(progress.md 3-77장). 천장 줄(y 9.5)로 오는 빛을 천장의 상자가 아래로 꺾는다(상자를 따라 움직이는 빛 기둥).
	/// 미는 길 가운데를 셋으로 채웠다(progress.md 3-83장):
	/// - 빛 받이 문(x 6..8): 왼쪽 빛 대포(x=1, y=9)의 빛 기둥이 기둥(x=6) 위 래치 받이로 떨어지는데 회색 벽이 받이를 덮고 있다.
	///   상자를 받이 위(x=6.5)에 두고 번짐으로 회색 벽을 치우면 빛이 닿아 천장의 쇠창살(x=8.5, 문턱 바위 (8,6) 위 높이 3)이 열린다.
	///   회색 벽 충돌은 받이보다 넓게(1.1칸) 해서 상자를 밀며 지나갈 때 빛 기둥이 가장자리로 새지 않는다. 바닥에서는 기둥(회색 벽까지 8칸)을 못 넘는다.
	/// - 아래로 돌아가기(x 7..17): 매달린 바위(x 12..13, y 6..9)가 천장 길을 막는다. 상자를 바위에 붙이면 코기는 천장 표시(x=10) 위라
	///   E로 함께 섬(x 7..17, 양끝 1칸 턱)에 떨어진다. 바위 밑의 쿵쿵이(x=13)는 아래로 찍으므로 상자를 앞세워 지나고, 상자가 오른쪽 턱에 닿으면
	///   코기는 바닥 표시(x=15) 위라 E로 함께 천장에 오른다(위의 천장 표시 x=15로 다시 내려올 수 있다). 바위가 빛을 막으므로 바위 오른쪽 면의
	///   빛 대포(x=13, y=9)가 같은 줄로 이어 쏜다. 받이 문에서 켠 번짐(5초)은 섬을 오가는 동안 끝난다.
	/// - 천장 구멍(x 22..27, 위에 전기)은 번짐 발판 둘로 상자째 건넌다(6칸: 점프는 가로 약 4칸이라 발판 없이는 못 건넌다).
	///   기둥 위 쿵쿵이(x=36)는 뒤집힌 코기에게 위로 찍으므로 천장에서 상자를 앞세워 민다(상자 없이는 못 지나간다).
	/// 끝에서 거울 상자를 천장 턱(x=44)까지 밀면 꺾인 빛이 봉화 턱(x 40..44, 윗면 3)의 봉화(x=43.5)에 닿아 켜진다(윗길 봉화 = 정상 봉화 문의 1번, progress.md 3-79장).
	/// 켜지면 정상(C07)의 봉화 문에 불꽃 표시가 생기는 것을 보여 주고 돌아온다(방은 다시 불러와 거울 상자는 처음 자리, 코기는 천장 그 자리).
	/// 천장 표시(x=41)로 봉화 턱에 내려와 문(→ C07)으로 내려간다. 정상에서 문으로 들어오면 봉화 턱(3칸)에 못 올라 봉화를 못 켠다.
	/// </summary>
	private static void BuildMountainC04(Ctx c)
	{
		c.Setup(48, 14, "윗길 3");
		c.Fill(0, 10, 48, 4);         // 천장 y=10
		c.Spawn(3.5f, 0f);
		c.Door("Door_ToC03", 1.5f, 0f, "PinkMountain_C03", "C03_3", null, null, "C04_1");
		c.Lava(18, -1, 22, 1);        // 용암 바닥 x 18..39(x 6..17은 받이 기둥과 섬)

		c.FlipPad("FloorPad", 4, -1, false);
		c.FlipPad("CeilingPad_Back", 2, 10, true);
		c.MirrorCube("Cube_Mirror", 5.5f, 0f, true, false);   // 반전 표시 옆. 함께 천장으로 올라간다. 오른쪽으로 오는 빛을 아래로 꺾는다
		c.LightEmitter("BeaconEmitter", 1, 9, 0f, true);       // 천장 줄(y 9.5)을 오른쪽으로 쏜다

		// 빛 받이 문: 상자를 받이 위에 두고 번짐으로 회색 벽을 치우면 쇠창살이 열린다
		c.Fill(6, 0, 1, 4);           // 받이 기둥 x=6, 윗면 4
		c.Fill(8, 6, 1, 1);           // 쇠창살 문턱(윗면 7)
		global::IronGate lightGate = c.IronGate("LightGate", 8.5f, 7f, 3, null);
		c.LightReceiver("GateReceiver", 6, 4, true, false, lightGate);
		GameObject cover = c.GrayWall("ReceiverCover", 6.5f, 6.5f);   // y 5..8, 천장의 코기(번짐 판정 4칸) 안
		BoxCollider2D coverBox = cover != null ? cover.GetComponent<BoxCollider2D>() : null;
		if (coverBox != null)
		{
			SerializedObject so = new SerializedObject(coverBox);
			so.FindProperty("m_Size").vector2Value = new Vector2(1.1f, so.FindProperty("m_Size").vector2Value.y);
			so.ApplyModifiedPropertiesWithoutUndo();
		}

		// 아래로 돌아가기: 매달린 바위 밑의 쿵쿵이를 섬에서 상자를 앞세워 지난다
		c.Fill(7, 0, 1, 1);           // 섬 왼쪽 턱
		c.Fill(17, 0, 1, 1);          // 섬 오른쪽 턱: 상자가 여기서 멈추면 코기는 바닥 표시 위
		c.Fill(12, 6, 2, 4);          // 매달린 바위 x 12..13, 밑면 6
		c.Carve(13, 9, 1, 1);
		c.LightEmitter("RockEmitter", 13, 9, 0f, true);         // 바위 오른쪽 면에서 같은 줄로 이어 쏜다
		c.Crusher("Ceiling_1", 13f, 6f);
		c.FlipPad("CeilingPad_Drop", 10, 10, true);
		c.FlipPad("FloorPad_Rise", 15, -1, false);
		c.FlipPad("CeilingPad_Island", 15, 10, true);

		c.Carve(22, 10, 6, 2);        // 천장 구멍 x 22..27(점프로 못 건너게 5칸 이상)
		c.Barrier("GapBarrier", 21.5f, 11.5f, 0f, 7f);
		c.ColorPlatform("GapBridge_1", 23.5f, 10.5f);
		c.ColorPlatform("GapBridge_2", 26.5f, 10.5f);
		c.Fill(35, 0, 2, 2);
		c.Crusher("Floor_2", 36f, 2f, true);

		c.Fill(40, 0, 5, 3);          // 봉화 턱 x 40..44, 윗면 3
		c.Fill(44, 9, 1, 1);          // 천장 턱: 천장에서 민 거울 상자가 x=43.5(봉화 위)에서 멈춘다
		c.FlipPad("CeilingPad_Down", 41, 10, true);
		c.DoorBeacon("UpperBeacon", 43.5f, 3f, EnsurePinkMountainSummitDefinition(), 1);   // 문 봉화(progress.md 3-80장)
		c.Door("Door_ToC07", 46.5f, 0f, "PinkMountain_C07", "C07_1", null, null, "C04_2");

		c.Sign("Sign_Run", 5f, 0f, "(임시) 바닥은 용암. 쿵쿵이도 상자도 중력을 따른다.\n천장의 거울 상자는 빛을 아래로 꺾는다. 빛이 받이에 닿으면 쇠창살이 열린다.");
		c.Sign("Sign_Under", 8.5f, 0f, "(임시) 매달린 쿵쿵이는 아래로 찍는다. 상자를 앞세워 밑을 지나\n바닥 표시에서 다시 천장으로 올라가자.");
		c.Sign("Sign_Beacon", 41.5f, 3f, "(임시) 윗길의 봉화. 손으로는 켤 수 없다.\n천장의 거울 상자를 끝까지 밀면 빛이 봉화로 꺾인다.\n봉화가 타오르면 정상의 봉화 문에 불이 붙는다.");
	}

	/// <summary>
	/// PinkMountain_C05 아랫길 1: 불꽃을 배우는 용암 굴(천장 y=7, progress.md 3-77장). 불꽃은 떠 있는 바위 둘레를 돌고 띠는 바위 겉면에서 1칸이다.
	/// 바위 밑면을 바닥 + 3에 두어 띠는 바닥 + 2부터라 걸으면 안 닿고 뛰면 닿는다. 왼쪽부터:
	/// - S1(바위 x 9..13): 불꽃 밑을 걸어서 지난다.
	/// - S2(바위 x 18..23, 밑에 용암 구덩이 x 20..21): 불꽃이 밑면을 지나지 않을 때 뛰어넘는다.
	/// - 가운데 체크포인트와 가로대 문(→ C02 가운데 턱).
	/// - S3(바위 x 35..38): 불꽃이 바위 위 레버를 칠 때마다 쇠창살(x=41)이 열렸다 닫힌다(박자, 한 바퀴 약 2.6초).
	/// - S4(바위 x 46..50, 밑에 구덩이 x 47..48): 박자 쇠창살(x=54)이 열린 동안, 불꽃이 밑면에 없을 때 구덩이를 뛴다(한 바퀴 약 3초).
	/// 양끝과 가운데에 문이 있어 어느 쪽에서 와도 같은 구간을 거꾸로 지난다. 쿵쿵이와 상자는 없다.
	/// </summary>
	private static void BuildMountainC05(Ctx c)
	{
		c.Setup(60, 12, "아랫길 1");
		c.Fill(0, 7, 60, 5);          // 천장 y=7
		c.Spawn(5.5f, 0f);
		c.Door("Door_ToC01", 3.5f, 0f, "PinkMountain_C01", "C01_2", null, null, "C05_1");

		// S1: 불꽃 밑을 걸어서 지난다
		c.Fill(9, 3, 5, 1);           // 바위 x 9..13(밑면 3, 윗면 4)
		c.Fireball("Fire_Walk", 9.5f, 4.5f, true);

		// S2: 불꽃이 밑면을 떠났을 때 바위 밑 구덩이를 뛰어넘는다
		c.Fill(18, 3, 6, 1);          // 바위 x 18..23
		c.Lava(20, -1, 2, 1);         // 구덩이 x 20..21
		c.Fireball("Fire_Jump", 18.5f, 4.5f, true);

		c.Checkpoint("Checkpoint_A", 27.5f, 0f, "save_pinkmountain_c05_a");
		c.Door("Door_ToC02", 30.5f, 0f, "PinkMountain_C02", "C02_2", null, null, "C05_2");

		// S3: 박자 쇠창살
		c.Fill(35, 3, 4, 1);          // 바위 x 35..38
		c.Fireball("Fire_Gate1", 35.5f, 4.5f, true);
		global::IronGate gate1 = c.IronGate("FireGate_1", 41.5f, 0f, 7, null);
		c.FireLever("FireLever_1", 37.5f, 5f, 0f, false, gate1);

		// S4: 박자 쇠창살 앞, 불꽃이 도는 바위 밑의 구덩이
		c.Fill(46, 3, 5, 1);          // 바위 x 46..50
		c.Lava(47, -1, 2, 1);         // 구덩이 x 47..48
		c.Fireball("Fire_Gate2", 46.5f, 4.5f, true);
		global::IronGate gate2 = c.IronGate("FireGate_2", 54.5f, 0f, 7, null);
		c.FireLever("FireLever_2", 49.5f, 5f, 0f, false, gate2);
		c.Door("Door_ToC06", 57.5f, 0f, "PinkMountain_C06", "C06_1", null, null, "C05_3");

		c.Sign("Sign_Walk", 7.5f, 0f, "(임시) 불꽃은 바위 둘레를 돈다.\n바위 밑은 걸어서 지나가고, 뛰면 닿는다.");
		c.Sign("Sign_Jump", 16.5f, 0f, "(임시) 불꽃이 바위 밑을 지나지 않을 때 뛰어라.");
		c.Sign("Sign_Gate", 33.5f, 0f, "(임시) 불꽃이 레버를 칠 때마다 창살이 열리고 닫힌다.");
	}

	/// <summary>
	/// PinkMountain_C06 아랫길 2(아랫길 끝, progress.md 3-77장). 불꽃은 상자 겉면도 타서 떠 있는 바위에 상자를 얹으면 불꽃 길이 1칸 높아진다.
	/// - 앞 구간: 계단(윗면 2, 4)과 기둥(x 14..15, 윗면 6)으로 다리(x 16..29, 윗면 7)에 오른다. 다리의 구멍(x 21..22)으로 상자를 밀어 떨어뜨리면
	///   밑의 바위(x 20..23, 밑면 2, 윗면 3)에 얹히고, 상자를 넘는 불꽃이 구멍 밑에 매달린 화로(x=22.5, 트리거 바닥 4.52)를 켜 쇠창살(x=38)을 연다.
	///   다리는 바위에서 3칸 위라 높아진 불꽃(윗면 + 2)이 닿지 않는다. 다리 밑(바위가 있는 구덩이)은 떨어지면 못 나온다. 다리 끝 계단(윗면 5, 3, 1)으로 내려간다.
	/// - 뒤 구간(바닥은 용암 x 44..61): 반전 표시(x=40)로 반전을 따르는 상자와 함께 천장(y=10)으로 올라가 상자를 천장 턱(x=54)까지 밀고,
	///   돌아와 천장 표시(x=46)에서 내려오면 코기는 기둥(x 46..47, 윗면 2)에, 상자는 용암 위 바위(x 51..53, 밑면 3, 윗면 4)에 떨어진다.
	///   상자를 넘는 불꽃이 매달린 봉화(x=52.5, 트리거 바닥 5.52)를 켠다(아랫길 봉화 = 정상 봉화 문의 2번, progress.md 3-79장. 켜지면 문을 보여 주고 돌아온다). 기둥의 반전 표시로 다시 천장에 올라 오른쪽 벽 옆 천장 표시(x=69)에서 문(→ C07) 쪽에 내려간다.
	/// 정상에서 문으로 들어오면 오른쪽 바닥에 반전 표시가 없고 용암(8칸 이상)을 못 건너 봉화를 못 켠다. 시작 쪽에 가로대 문(→ C03).
	/// </summary>
	private static void BuildMountainC06(Ctx c)
	{
		c.Setup(70, 14, "아랫길 2");
		c.Fill(0, 10, 70, 4);         // 천장 y=10
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToC05", 2.5f, 0f, "PinkMountain_C05", "C05_3", null, null, "C06_1");
		c.Door("Door_ToC03", 7.5f, 0f, "PinkMountain_C03", "C03_2", null, null, "C06_2");
		c.Checkpoint("Checkpoint_A", 5.5f, 0f, "save_pinkmountain_c06_a");

		// 앞 구간: 다리 구멍으로 상자를 떨어뜨려 바위에 얹는다 → 높아진 불꽃이 화로를 켠다 → 쇠창살
		c.Fill(10, 0, 2, 2);          // 계단 윗면 2
		c.Fill(12, 0, 2, 4);          // 계단 윗면 4
		c.Fill(14, 0, 2, 6);          // 기둥 윗면 6
		c.Fill(16, 6, 14, 1);         // 다리 x 16..29(밑면 6, 윗면 7)
		c.Carve(21, 6, 2, 1);         // 다리 구멍 x 21..22
		c.Fill(30, 0, 2, 5);          // 내려가는 계단 윗면 5
		c.Fill(32, 0, 2, 3);          // 윗면 3
		c.Fill(34, 0, 2, 1);          // 윗면 1
		c.Cube("Cube_Bridge", 18.5f, 7f, false);
		c.Fill(20, 2, 4, 1);          // 바위 x 20..23(밑면 2, 윗면 3)
		c.Fireball("Fire_Bridge", 20.5f, 3.5f, true);
		global::IronGate gate = c.IronGate("Gate_Brazier", 38.5f, 0f, 10, null);
		global::Beacon brazier = c.HangingBeacon("Brazier", 22.5f, 5f, null, null, 4.55f, 0f);
		c.BeaconTargets(brazier, gate);

		// 뒤 구간: 천장으로 상자를 옮겨 용암 위 바위에 떨어뜨린다 → 높아진 불꽃이 아랫길 봉화를 켠다
		c.Checkpoint("Checkpoint_B", 39.5f, 0f, "save_pinkmountain_c06_b");
		c.FlipPad("FloorPad", 40, -1, false);
		c.Cube("Cube_Flip", 42.5f, 0f, true);
		c.Lava(44, -1, 2, 1);         // 용암 x 44..45
		c.Fill(46, -1, 2, 3);         // 기둥 x 46..47(윗면 2)
		c.FlipPad("PillarPad", 47, 1, false);
		c.FlipPad("CeilingPad_Pillar", 46, 10, true);
		c.Lava(48, -1, 14, 1);        // 용암 x 48..61
		c.Fill(51, 3, 3, 1);          // 바위 x 51..53(밑면 3, 윗면 4)
		c.Fireball("Fire_Beacon", 51.5f, 4.5f, true);
		c.Fill(54, 9, 1, 1);          // 천장 턱: 천장에서 민 상자가 x=53.5(바위 위)에서 멈춘다
		c.HangingDoorBeacon("LowerBeacon", 52.5f, 6f, EnsurePinkMountainSummitDefinition(), 2, 3.03f, 0f);   // 매달린 문 봉화, 사슬은 천장(y=10)까지
		c.FlipPad("CeilingPad_Exit", 69, 10, true);   // 오른쪽 벽 옆: 천장을 걷다 벽에 막힌 자리
		c.Door("Door_ToC07", 67.5f, 0f, "PinkMountain_C07", "C07_2", null, null, "C06_3");

		c.Sign("Sign_Box", 9f, 0f, "(임시) 불꽃은 상자 겉면도 탄다.\n상자를 바위에 얹으면 불꽃이 그만큼 높이 지나간다.");
		c.Sign("Sign_Beacon", 36.5f, 0f, "(임시) 아랫길의 봉화는 불꽃이 닿아야 탄다.\n천장에서 상자를 바위 위로 옮기고 내려와라.");
	}

	/// <summary>
	/// PinkMountain_C07 정상. 윗길(C04)과 아랫길(C06) 문, 화톳불, 산기슭으로 내려가는 지름길 레버와 문,
	/// 불꽃과 빛을 섞는 맛보기(progress.md 3-77장): 떠 있는 바위(x 41..44, 밑면 3)를 도는 불꽃이
	/// 바위 위 회전 거울(x=43)을 지날 때마다 돌려, 빛 대포(x=36, y=4)의 빛이 '/'일 때만 위의 받이(x=43, y=9)로 꺾여 쇠창살(x=48)이 열린다(약 2.6초마다).
	/// 그 너머에 시험장으로 가는 봉화 문(x=50.5, progress.md 3-79장): 열쇠 문처럼 윗길(C04)과 아랫길(C06) 끝의 봉화를 켤 때마다 불그릇에 불꽃 표시가 생기고 둘 다 켜면 열린다.
	/// </summary>
	private static void BuildMountainC07(Ctx c)
	{
		c.Setup(52, 16, "정상");
		c.Spawn(6.5f, 0f);
		c.Door("Door_ToC04", 3.5f, 0f, "PinkMountain_C04", "C04_2", null, null, "C07_1");
		c.Door("Door_ToC06", 8.5f, 0f, "PinkMountain_C06", "C06_3", null, null, "C07_2");
		c.SavePoint("Bonfire", 12.5f, 0f, "save_pinkmountain_c07");
		c.Lever("ShortcutLever", 16.5f, 0f, FlagIds.DoorPinkMountainSummitShortcutOpen);
		c.Door("Door_Shortcut_ToC01", 19.5f, 0f, "PinkMountain_C01", "C01_4", FlagIds.DoorPinkMountainSummitShortcutOpen, "레버를 당기면 열릴 것 같다.", "C07_4");

		// 섞기 맛보기: 불꽃이 거울을 돌리고, 거울이 '/'일 때만 빛이 받이에 닿아 쇠창살이 열린다.
		c.LightEmitter("MixEmitter", 36, 4, 0f, true);
		c.Fill(41, 3, 4, 1);          // 떠 있는 바위 x 41..44(밑면 3, 윗면 4)
		c.Fireball("MixFire", 41.5f, 4.5f, true);
		c.RotatingMirror("MixMirror", 43, 4, true, false, true);
		c.Fill(43, 10, 1, 6);         // 받이를 매단 기둥
		c.Fill(46, 6, 6, 10);         // 쇠창살 위 천장 x 46..51, y=6
		global::IronGate mixGate = c.IronGate("MixGate", 48.5f, 0f, 6, null);
		c.LightReceiver("MixReceiver", 43, 9, false, false, mixGate);
		c.BeaconDoor("BeaconDoor_ToAbility", 50.5f, 0f, EnsurePinkMountainSummitDefinition(), "PinkMountain_Ability", "Ability_1", "C07_3");

		c.Sign("Sign_Summit", 22.5f, 0f, "(임시) 정상. 시험장으로 가는 봉화 문은 윗길과 아랫길의 봉화를 밝히면 열린다.\n레버를 당기면 산기슭으로 바로 내려가는 길이 열린다.");
		c.Sign("Sign_Mix", 38.5f, 0f, "(임시) 불꽃이 거울을 돌린다. 빛이 받이에 닿는 동안 창살이 열린다.");
	}

	/// <summary>
	/// PinkMountain_Ability: 챕터 3의 시험장(불꽃과 빛, progress.md 3-77장). 시험마다 체크포인트(번짐 다시 참). 앞으로만 가는 방이다(돌아가는 길은 틈 방의 허브 지름길).
	/// - 시험 1 "거울 상자와 반전"(x 0..41, 천장 y=8, 바닥 용암 x 10..32): 반전을 따르는 거울 상자('\')와 함께 뒤집어 천장에서 상자를 앞세워 민다(기둥 위 쿵쿵이 x 16, 23, 30을 막는다).
	///   왼쪽 빛 대포(x=1, y=7)의 빛(y 7.5)이 천장의 거울 상자에서 아래로 꺾인다. 천장 턱(x=36)까지 밀면 바닥에 묻힌 받이(x=35, 한 번 닿으면 계속)에 닿아 쇠창살(x=40)이 열린다. 천장 표시(x=33)로 내려온다.
	/// - 시험 2 "불꽃 길과 빛"(x 42..75, 천장 y=12): 계단과 기둥으로 다리(x 50..59, 윗면 7)에 올라 구멍(x 54..55)으로 상자를 떨어뜨리면 바위(x 53..56, 윗면 3)를 도는 불꽃이 상자를 넘어
	///   화로(x=55)를 켜고, 화로가 빛 대포(x=67)를 켠다. 바닥 거울(x=71)을 E로 돌려 빛을 위의 받이(x=71, y=6)로 꺾으면 쇠창살(x=74)이 열린다.
	/// - 시험 3 "번짐과 빛"(x 76..99, 천장 y=8): 빛 대포(x=76, y=3)와 받이(x=88, 한 번 닿으면 계속) 사이를 회색 벽(x=82.5)이 막고 있다. 번짐으로 벽을 지우면 빛이 닿아 쇠창살(x=90)이 열린다.
	///   그 너머는 빛(x=92 → 받이 x=98, y 2.5)이 닿는 동안 켜져 있는 전기벽(x=96.5). 번짐을 켜면 나타나는 세운 색 발판(x=95)이 빛을 가려 전기벽이 꺼지는 동안 지나간다.
	/// - 시험 4 "불꽃 박자로 빛을 이어라"(x 100..129, 천장 y=9, progress.md 3-76장): 바닥 빛 대포(x=102)의 빛줄기를 막는 상자를 구덩이(x 108..109)에 떨어뜨리고,
	///   떠 있는 바위(x 114..116, y=3)를 도는 불꽃이 바위 위 레버를 칠 때마다 빛 대포가 켜지고 꺼진다. 빛이 받이(x=119)에 닿는 동안만 쇠창살(x=121)이 열린다.
	/// 끝에 틈 문. 챕터 3은 능력을 주지 않는다(능력은 거꾸로 발바닥과 색 번짐 둘뿐, progress.md 8장).
	/// </summary>
	private static void BuildMountainAbility(Ctx c)
	{
		const int width = 130;
		c.Setup(width, 16, "산맥 끝 (시험장)");
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToC07", 2.5f, 0f, "PinkMountain_C07", "C07_3", null, null, "Ability_1");
		c.Sign("Sign_Intro", 1f, 0f, "(임시) 산맥 끝의 시험장. 한번 들어가면 되돌아올 수 없다.");

		// ---- 시험 1: 거울 상자와 반전 (천장 y=8, x 0..41)
		c.Fill(0, 8, 42, 8);
		c.Lava(10, -1, 23, 1);        // 용암 x 10..32
		c.FlipPad("T1_FloorPad", 5, -1, false);
		c.FlipPad("T1_CeilingPad_Back", 3, 8, true);
		c.MirrorCube("T1_Cube", 7.5f, 0f, true, false);
		c.LightEmitter("T1_Emitter", 1, 7, 0f, true);   // 천장 줄(y 7.5)을 오른쪽으로 쏜다
		foreach (int x in new[] { 15, 22, 29 })
		{
			c.Fill(x, 0, 2, 4);       // 기둥 윗면 4
			c.Crusher("T1_Crusher_" + x, x + 1f, 4f, true);
		}

		c.Fill(36, 7, 1, 1);          // 천장 턱: 천장에서 민 거울 상자가 x=35.5에서 멈춘다
		c.FlipPad("T1_CeilingPad_Down", 33, 8, true);
		global::IronGate t1Gate = c.IronGate("T1_Gate", 40.5f, 0f, 8, null);
		c.Carve(35, -1, 1, 1);
		c.LightReceiver("T1_Receiver", 35, -1, true, false, t1Gate);   // 바닥에 묻힌 받이(윗면 0)
		c.Sign("Sign_T1", 8.5f, 0f, "첫째 시험. 거울 상자를 천장 끝까지 지켜라.\n빛이 받이에 닿으면 창살이 열린다.");

		// ---- 시험 2: 불꽃 길과 빛 (천장 y=12, x 42..75)
		c.Checkpoint("Checkpoint_T2", 42.5f, 0f, "save_pinkmountain_ability_t2");
		c.Fill(42, 12, 34, 4);
		c.Fill(44, 0, 2, 2);          // 계단 윗면 2
		c.Fill(46, 0, 2, 4);          // 계단 윗면 4
		c.Fill(48, 0, 2, 6);          // 기둥 윗면 6
		c.Fill(50, 6, 10, 1);         // 다리 x 50..59(밑면 6, 윗면 7)
		c.Carve(54, 6, 2, 1);         // 다리 구멍 x 54..55
		c.Fill(60, 0, 2, 5);          // 내려가는 계단 윗면 5
		c.Fill(62, 0, 2, 3);          // 윗면 3
		c.Fill(64, 0, 2, 1);          // 윗면 1
		c.Cube("T2_Cube", 51.5f, 7f, false);
		c.Fill(53, 2, 4, 1);          // 바위 x 53..56(밑면 2, 윗면 3), 다리와 3칸
		c.Fireball("T2_Fire", 53.5f, 3.5f, true);
		LaserEmitter t2Emitter = c.LightEmitter("T2_Emitter", 67, 0, 0f, false);
		global::Beacon t2Brazier = c.HangingBeacon("T2_Brazier", 55f, 5f, null, null, 6.55f, 0f);
		c.BeaconTargets(t2Brazier, t2Emitter);
		c.RotatingMirror("T2_Mirror", 71, 0, false, true, false);   // '\': 바닥으로 엇나감. E로 '/'(위)
		c.Fill(71, 7, 1, 5);          // 받이를 매단 기둥
		global::IronGate t2Gate = c.IronGate("T2_Gate", 74.5f, 0f, 12, null);
		c.LightReceiver("T2_Receiver", 71, 6, true, false, t2Gate);
		c.Sign("Sign_T2", 43.5f, 0f, "둘째 시험. 화로가 빛 대포를 켠다.");

		// ---- 시험 3: 번짐과 빛 (천장 y=8, x 76..99)
		c.Checkpoint("Checkpoint_T3", 76.5f, 0f, "save_pinkmountain_ability_t3");
		c.Fill(76, 8, 24, 8);
		c.Fill(76, 4, 1, 4);          // 빛 대포를 매단 기둥
		c.LightEmitter("T3_Emitter", 76, 3, 0f, true);
		c.GrayWall("T3_GrayWall", 82.5f, 3.5f);
		c.Fill(88, 4, 1, 4);          // 받이를 매단 기둥
		global::IronGate t3Gate = c.IronGate("T3_Gate", 90.5f, 0f, 8, null);
		c.LightReceiver("T3_Receiver", 88, 3, true, false, t3Gate);
		c.Fill(92, 3, 1, 5);
		c.LightEmitter("T3_ShieldEmitter", 92, 2, 0f, true);   // 빛 y 2.5: 세운 색 발판이 낮아 번짐(코기 둘레 4칸)이 오래 닿는다
		c.ColorPlatform("T3_Shield", 95f, 2.5f, 90f);   // 번짐 동안만 나타나 빛을 가린다(밑으로 코기가 지나간다)
		global::ElectricBarrier t3Barrier = c.Barrier("T3_Barrier", 96.5f, -0.5f, 90f, 9f);
		c.Fill(98, 3, 1, 5);
		c.LightReceiver("T3_ShieldReceiver", 98, 2, false, false, t3Barrier);
		c.Sign("Sign_T3", 78.5f, 0f, "셋째 시험. 회색 벽은 빛을 막는다. 색 발판도 나타나면 빛을 막는다.");

		// ---- 시험 4: 불꽃 박자로 빛을 이어라 (x 100..129, 천장 y=9)
		c.Checkpoint("Checkpoint_T4", 100.5f, 0f, "save_pinkmountain_ability_t4");
		c.Fill(100, 9, 30, 7);        // 천장 y=9 (x 100..129)
		LaserEmitter t4Emitter = c.LightEmitter("T4_Emitter", 102, 0, 0f, false);
		c.Cube("T4_Cube", 105.5f, 0f, false);
		c.Carve(108, -1, 2, 1);       // 상자를 떨어뜨릴 구덩이(빛줄기 밑으로)
		c.Fill(114, 3, 3, 1);         // 떠 있는 바위 x 114..116, y=3(밑면 3, 윗면 4)
		c.Fireball("T4_Fire", 114.5f, 4.5f, true);
		c.FireLever("T4_Lever", 115.5f, 5f, 0f, false, t4Emitter);
		global::IronGate t4Gate = c.IronGate("T4_Gate", 121.5f, 0f, 9, null);
		c.LightReceiver("T4_Receiver", 119, 0, false, false, t4Gate);
		c.Sign("Sign_T4", 103.5f, 0f, "넷째 시험. 불꽃이 빛 대포를 켜고 끈다.\n빛이 받이에 닿는 동안 창살이 열린다.");

		// ---- 틈 문
		c.Door("Door_ToRift", 127.5f, 0f, "PinkMountain_Rift", "Rift_1", null, null, "Ability_2");
	}

	/// <summary>
	/// PinkMountain_Rift: 챕터 3 끝. 불꽃과 빛 복습 구간 셋 + 틈(area_pinkmountain_restored) + 막은 뒤 열리는 허브 지름길(→ 허브 from_PinkMountain_C01). progress.md 3-77장.
	/// - R1(x 6..30, 천장 y=7): 불꽃이 도는 바위(x 10..14) 밑의 용암 구덩이(x 11..12)를 불꽃이 밑면에 없을 때 뛰고, 불꽃이 레버를 칠 때마다 열리는 쇠창살(x=26)을 지난다.
	/// - R2(x 31..52, 천장 y=7): 바닥 빛 대포(x=32)의 빛을 거울 상자('/', x=35)가 위로 꺾는다. 턱(x=45)까지 밀면 꺾인 빛이 받이(x=44, y=6)에 닿아 쇠창살(x=49)이 열린다.
	/// - R3(x 53..73, 천장 y=8, 3-76장의 R4): 빛 대포(x=58, 선반 밑)가 쏘는 빛이 받이(x=69)에 닿는 동안 전기벽(x=71)이 켜져 있다.
	///   선반(x 53..58, 윗면 2) 위의 상자를 밀어 떨어뜨려 빛줄기를 가리면 전기벽이 꺼진다. 선반 위 바위(x 54..56, y=5)를 도는 불꽃 때문에 선반에서는 뛰면 안 된다.
	/// </summary>
	private static void BuildMountainRift(Ctx c)
	{
		c.Setup(92, 14, "분홍 산맥의 틈");
		c.Spawn(4.5f, 0f);
		c.Door("Door_ToAbility", 2.5f, 0f, "PinkMountain_Ability", "Ability_2", null, null, "Rift_1");

		// R1: 불꽃 밑 구덩이와 박자 쇠창살
		c.Fill(6, 7, 25, 7);          // 천장 y=7 (x 6..30)
		c.Fill(10, 3, 5, 1);          // 바위 x 10..14(밑면 3)
		c.Lava(11, -1, 2, 1);         // 구덩이 x 11..12
		c.Fireball("R1_Fire_Pit", 10.5f, 4.5f, true);
		c.Fill(19, 3, 4, 1);          // 바위 x 19..22
		c.Fireball("R1_Fire_Gate", 19.5f, 4.5f, true);
		global::IronGate r1Gate = c.IronGate("R1_Gate", 26.5f, 0f, 7, null);
		c.FireLever("R1_Lever", 21.5f, 5f, 0f, false, r1Gate);
		c.Checkpoint("Checkpoint_A", 29.5f, 0f, "save_pinkmountain_rift_a");

		// R2: 거울 상자로 빛을 위로 꺾는다
		c.Fill(31, 7, 22, 7);         // 천장 y=7 (x 31..52)
		c.LightEmitter("R2_Emitter", 32, 0, 0f, true);
		c.MirrorCube("R2_Cube", 35.5f, 0f, false, true);
		c.Fill(45, 0, 1, 1);          // 턱: 거울 상자가 x=44.5에서 멈춘다
		global::IronGate r2Gate = c.IronGate("R2_Gate", 49.5f, 0f, 7, null);
		c.LightReceiver("R2_Receiver", 44, 6, false, false, r2Gate);
		c.Checkpoint("Checkpoint_B", 51.5f, 0f, "save_pinkmountain_rift_b");

		// R3: 상자로 빛을 가려 전기벽을 끈다(받이에 빛이 닿는 동안 전기벽이 켜진다).
		c.Fill(53, 8, 21, 6);         // 천장 y=8 (x 53..73)
		c.Fill(53, 1, 6, 1);          // 선반 x 53..58, y=1(밑면 1, 윗면 2). 밑으로 코기가 지나간다
		c.Cube("R3_Cube", 55.5f, 2f, false);
		c.Fill(54, 5, 3, 1);          // 떠 있는 바위 x 54..56, y=5(밑면 5, 윗면 6). 선반에서 뛰면 불꽃에 닿는다
		c.Fireball("R3_Fire", 54.5f, 6.5f, true);
		c.LightEmitter("R3_Emitter", 58, 0, 0f, true);
		global::ElectricBarrier r3Barrier = c.Barrier("R3_Barrier", 71.5f, -0.5f, 90f, 9f);
		c.LightReceiver("R3_Receiver", 69, 0, false, false, r3Barrier);
		c.Checkpoint("Checkpoint_C", 74.5f, 0f, "save_pinkmountain_rift_c");

		c.RiftPlug(82.5f, FlagIds.AreaPinkMountainRestored);
		c.Door("Door_ToHub_Shortcut", 88.5f, 0f, "Hub_Village", "from_PinkMountain_C01", FlagIds.AreaPinkMountainRestored, "아직 열리지 않는다", "Rift_2");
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
