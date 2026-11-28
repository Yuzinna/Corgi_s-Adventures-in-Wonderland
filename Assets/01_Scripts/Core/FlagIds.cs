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

	// 동굴(챕터 2) 구출 퀘스트. 재료 3개(재료 방 P01~P03)를 모으면 오두막이 열리고, 갇힌 이와 대화하면 구출된다.
	// 형식은 {분류}_{대상}_{상태}다. 이 값들은 Cave 방 틀(CaveRoomScaffold)이 쓴다.

	/// <summary>동굴 재료 A를 얻었다(재료 방 Cave_P01).</summary>
	public const string ItemCavePartA = "item_cave_part_a_collected";

	/// <summary>동굴 재료 B를 얻었다(재료 방 Cave_P02).</summary>
	public const string ItemCavePartB = "item_cave_part_b_collected";

	/// <summary>동굴 재료 C를 얻었다(재료 방 Cave_P03).</summary>
	public const string ItemCavePartC = "item_cave_part_c_collected";

	/// <summary>광장(Cave_C03)의 빗장을 풀어 야영지(Cave_C01)로 가는 지름길이 열렸다. 영구.</summary>
	public const string DoorCaveShortcutOpen = "door_cave_shortcut_open";

	/// <summary>갇힌 이를 구했다. 능력 방(Cave_Ability)으로 가는 문을 여는 조건이다. 영구.</summary>
	public const string NpcCaveCaptiveFreed = "npc_cave_captive_freed";

	// 잃어버린 주민(수집 요소). 숨겨진 길에서 찾아 말을 걸면 고맙다고 하고 허브 마을로 돌아간다. 형식은 npc_{이름}_rescued다.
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
