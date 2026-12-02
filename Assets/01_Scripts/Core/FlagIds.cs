/// <summary>
/// 코드에서 쓰는 진행 플래그 ID 모음. 문자열 리터럴을 직접 쓰지 말고 여기에 상수를 추가해서 쓴다.
/// ID 규칙은 {분류}_{대상}_{상태}다. (<see cref="GameFlags"/> 참고)
/// </summary>
public static class FlagIds
{
	/// <summary>허브에서 슬라임을 만나 어깨 위 동료로 합류했다. 이후 구멍(심상의 틈)에 슬라임을 보낼 수 있다.</summary>
	public const string CompanionSlimeJoined = "companion_slime_joined";

	/// <summary>초원(챕터 1)을 끝냈다. 동굴(챕터 2)로 가는 문을 여는 조건이다. 켜는 쪽(초원 마지막 방)은 FlagPickup 등으로 이 ID를 쓴다.</summary>
	public const string AreaMeadowRestored = "area_meadow_restored";

	/// <summary>동굴(챕터 2)을 끝냈다. 허브의 분홍 산맥(챕터 3) 문을 여는 조건이다.</summary>
	public const string AreaCaveRestored = "area_cave_restored";

	/// <summary>분홍 산맥(챕터 3)을 끝냈다. 초원, 동굴과 함께 허브 꼭대기로 가는 봉인(FlagGate)을 여는 조건이다.</summary>
	public const string AreaPinkMountainRestored = "area_pinkmountain_restored";

	// 허브 주민(NpcDialogue)과의 대화 진행. 형식은 npc_{이름}_{상태}다.
	// greeted = 돌아온 뒤 첫 인사를 들었다, hint_given = 힌트를 들었다. 둘 다 켜지면 반복 대사만 나온다.
	public const string NpcBearGreeted = "npc_bear_greeted";
	public const string NpcBearHintGiven = "npc_bear_hint_given";
	public const string NpcFlashlightGreeted = "npc_flashlight_greeted";
	public const string NpcFlashlightHintGiven = "npc_flashlight_hint_given";
	public const string NpcBlanketGreeted = "npc_blanket_greeted";
	public const string NpcBlanketHintGiven = "npc_blanket_hint_given";

	/// <summary>초원을 되찾고 허브에 오면 불의 지기가 먼저 말을 걸어 다음 목적지(동굴)를 알려 줬다(progress.md 3-92장, HubEvents/KeeperHint_Meadow).</summary>
	public const string NpcKeeperMeadowHintGiven = "npc_keeper_meadow_hint_given";

	/// <summary>동굴을 되찾고 허브에 오면 불의 지기가 먼저 말을 걸어 다음 목적지(분홍 산맥)를 알려 줬다(progress.md 3-92장, HubEvents/KeeperHint_Cave).</summary>
	public const string NpcKeeperCaveHintGiven = "npc_keeper_cave_hint_given";

	// 허브(원더랜드 마을)에 색이 돌아오는 연출(progress.md 3-84장). 형식은 hub_{대상}_{상태}다.
	// 지역을 되찾고 허브에 오면 그 지역 문 둘레에 색이 돌아오고(FlagColorGlow), 세 곳을 모두 되찾으면 허브 전체에 색이 돌아온 뒤 마을 사람들과 마지막 인사를 한다.

	/// <summary>초원을 되찾은 뒤 허브 왼쪽 초원 문 둘레에 색이 돌아오는 연출을 봤다. 켜져 있으면 그 둘레가 처음부터 원래 색이다.</summary>
	public const string HubMeadowColorShown = "hub_meadow_color_shown";

	/// <summary>동굴을 되찾은 뒤 허브 아래층 가운데 문(튜토리얼 2, 동굴로 가는 길) 둘레에 색이 돌아오는 연출을 봤다.</summary>
	public const string HubCaveColorShown = "hub_cave_color_shown";

	/// <summary>분홍 산맥을 되찾은 뒤 허브 오른쪽 분홍 산맥 문 둘레에 색이 돌아오는 연출을 봤다.</summary>
	public const string HubPinkMountainColorShown = "hub_pinkmountain_color_shown";

	/// <summary>세 지역을 모두 되찾고 허브 전체에 색이 돌아오는 연출(색의 파동)을 봤다. 켜지면 허브가 영구 컬러다(RoomInfo.GreyscaleFactorFor).</summary>
	public const string HubColorRestored = "hub_color_restored";

	/// <summary>허브 전체에 색이 돌아온 뒤 마을 사람들과 마지막 인사를 마쳤다. 주민 대사가 작별 뒤 대사로 바뀐다.</summary>
	public const string HubFarewellDone = "hub_farewell_done";

	// 동굴(챕터 2, 수직 우물형). 광장 둘레 재료 방(P01~P03)의 열쇠 3개로 오두막 열쇠 문(정의 cave_hut, 플래그는 KeyDoorKeyCollected/KeyDoorOpen)을 열고,
	// 오두막 안의 갇힌 이를 구하면 갱도로 내려간다. 형식은 {분류}_{대상}_{상태}다. 이 값들은 Cave 방 틀(CaveRoomScaffold)이 쓴다.

	/// <summary>
	/// 초원을 되찾은 뒤 튜토리얼 2(Meadow_Start 2)의 동굴 문(Door_ToCave_Locked)이 열리는 모습을 봤다(DoorGate의 열리는 모습 보여 주기, progress.md 3-93장).
	/// 켜지기 전에는 문이 닫힌 그림으로 기다리고, 그 방에 들어오면 카메라가 문으로 가서 열리는 모습을 보여 준다.
	/// </summary>
	public const string DoorCaveEntranceOpenShown = "door_cave_entrance_open_shown";

	/// <summary>광장(Cave_C03)의 빗장을 풀어 동굴 입구(Cave_C01) 위층으로 가는 지름길이 양쪽에서 열렸다. 영구.</summary>
	public const string DoorCaveShortcutOpen = "door_cave_shortcut_open";

	/// <summary>우물 바닥(Cave_C05)의 레버를 당겨 승강기가 움직이고, 동굴 입구(Cave_C01) 위층의 승강기 문이 열렸다. 영구 지름길.</summary>
	public const string DoorCaveWellShortcutOpen = "door_cave_well_shortcut_open";

	/// <summary>재료 방 C(Cave_P03) 바닥의 레버를 당겨 쇠창살과 광장(Cave_C03) 쪽 문의 빗장이 열렸다. 처음에는 거리(Cave_C02)의 구덩이로만 들어간다. 영구.</summary>
	public const string DoorCaveP03GateOpen = "door_cave_p03_gate_open";

	/// <summary>초원 고리 1의 끝(캠프 Meadow_C00 왼쪽 위 굴)에서 레버를 당겨 캠프로 내려가는 엘리베이터가 움직인다. 영구 지름길.</summary>
	public const string DoorMeadowLoop1Open = "door_meadow_loop1_open";

	/// <summary>초원 고리 2의 끝(캠프 Meadow_C00 오른쪽 창살 굴)에서 레버를 당겨 쇠창살이 열렸다. 영구 지름길.</summary>
	public const string DoorMeadowLoop2Open = "door_meadow_loop2_open";

	/// <summary>Meadow_C05 위층 가시 우리의 레버를 당겨 오른쪽 문의 쇠창살 하나(와 위층 출구 창살)가 열렸다. 두 층은 방 안에서 이어지지 않으므로 영구.</summary>
	public const string DoorMeadowC05UpperGateOpen = "door_meadow_c05_upper_gate_open";

	/// <summary>Meadow_C05 아래층 끝의 레버를 당겨 오른쪽 문의 쇠창살 하나가 열렸다. 두 층은 방 안에서 이어지지 않으므로 영구.</summary>
	public const string DoorMeadowC05LowerGateOpen = "door_meadow_c05_lower_gate_open";

	// 분홍 산맥(챕터 3, 두 길과 가로대). 두 길 끝의 봉화가 정상(PinkMountain_C07)의 봉화 문(열쇠 문, 정의 KeyDoor_PinkMountainSummit, Id pinkmountain_summit)의
	// 열쇠 1, 2번을 맡는다(플래그는 KeyDoorKeyCollected("pinkmountain_summit", n), KeyDoorOpen("pinkmountain_summit"), progress.md 3-79장).
	// 이 값들은 산맥 방 틀(CaveRoomScaffold.Mountain)이 쓴다.

	/// <summary>정상(PinkMountain_C07)의 레버로 산기슭(C01)으로 내려가는 지름길 문이 양쪽에서 열렸다(한 길을 마치고 다른 길로 가는 길). 영구.</summary>
	public const string DoorPinkMountainSummitShortcutOpen = "door_pinkmountain_summit_shortcut_open";

	/// <summary>오두막(갱도 Cave_C04 왼쪽 위) 안의 갇힌 이와 대화해 구했다. 오두막 뒷문(쇠창살)이 열려 갱도로 내려간다. 영구.</summary>
	public const string NpcCaveCaptiveFreed = "npc_cave_captive_freed";

	// 잃어버린 주민(수집 요소). 맵 곳곳의 방에서 찾아 말을 걸면 고맙다고 하고 허브 마을로 돌아간다. 형식은 npc_{이름}_rescued다.
	// 켜는 쪽은 잃어버린 주민 프리팹(LostVillager_*)의 SetFlagStep, 읽는 쪽은 허브의 HubVillager_*(FlagGate)다.
	// 전체 목록과 찾은 수는 LostVillagers가 갖고 있다. 주민을 더하면 여기와 LostVillagers.RescuedFlags에 같이 더한다.
	public const string VillagerGhostRescued = "npc_ghost_rescued";
	public const string VillagerSpacemanRescued = "npc_spaceman_rescued";
	public const string VillagerPotatoRescued = "npc_potato_rescued";
	public const string VillagerDuckRescued = "npc_duck_rescued";
	public const string VillagerRobotRescued = "npc_robot_rescued";
	public const string VillagerDiceRescued = "npc_dice_rescued";
	public const string VillagerSockRescued = "npc_sock_rescued";
	public const string VillagerDinoRescued = "npc_dino_rescued";
	public const string VillagerCrayonRescued = "npc_crayon_rescued";
	public const string VillagerYarnRescued = "npc_yarn_rescued";

	/// <summary>
	/// 퍼즐 방을 한 번 풀었다(영구). 형식은 puzzle_{씬 이름}_solved다. 풀린 방은 다시 들어와도 보상 문이 처음부터 열려 있다.
	/// 퍼즐 오브젝트(상자, 스위치, 열쇠)는 방에 들어올 때마다 초기화되고 이 플래그만 남는다.
	/// </summary>
	public static string PuzzleSolved(string sceneName)
	{
		return "puzzle_" + sceneName + "_solved";
	}

	/// <summary>
	/// 열쇠 문의 number번 열쇠를 얻었다(영구). 형식은 item_{문 ID}_key{번호}_collected다.
	/// 문 ID는 열쇠 문 정의(KeyDoorDefinition)의 Id이고, 열쇠는 챕터의 여러 방에 흩어져 있다(<see cref="KeyDoorProgress"/>).
	/// </summary>
	public static string KeyDoorKeyCollected(string doorId, int number)
	{
		return "item_" + doorId + "_key" + number + "_collected";
	}

	/// <summary>열쇠 문의 열쇠를 모두 모아 문이 열렸다(영구). 형식은 door_{문 ID}_open이다. 문(RoomExit)의 열림 조건이다.</summary>
	public static string KeyDoorOpen(string doorId)
	{
		return "door_" + doorId + "_open";
	}
}
