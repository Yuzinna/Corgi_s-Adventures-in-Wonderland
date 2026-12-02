using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 소리 시험 방 Test_Sounds(World/_Test). 효과음 1단계(빈 소리 칸 채우기)에서 넣은 소리를 장치를 직접 써서 듣고,
/// 반짝이는 스피커에서 E를 눌러 1순위(지금 프리팹에 넣은 것)와 다른 후보를 나란히 들어 본다. 메뉴 없음, <see cref="BuildSoundTestRoom"/>을 부른다(.meta 유지, 덮어씀).
///
/// 왼쪽에서 오른쪽으로: 걷기(어디서나) → 레버 둘(나무 레버는 가시덩굴, 전원 스위치는 전기벽을 끈다) → 가시덩굴(상자로 막으면 반복음, 닿으면 죽음)
/// → 전기벽 → 승강기(레버를 당기고 올라타면 반복음) → 꽃 점프대(색 번짐을 켜고 점프로 올라섬) → 쿵쿵이(상자를 밀고 지나감, 맨몸은 죽음) → 불꽃(바위 밑을 걷고, 뛰면 죽음)
/// → 2단계(공통 소리 모음 GameSounds): 반전 표시 → 색 번짐 → 대화창(종이비행기) → 문(같은 방으로 돌아오는 문) → 세이브·능력 획득·주민 구출(스피커만)
/// → 색 장치(수정, 수정 문, 이동 발판, 색 발판, 회색 벽) → 틈과 허브의 색 연출(스피커만) → 허브 배경음 후보(배경음 스피커, <see cref="BgmPreviewSpot"/>).
/// 스피커의 소리는 SfxManager를 거치지 않으므로 효과음 음량 기본값(0.5)으로 맞춰 넣는다. 프리팹의 소리를 바꾸면 장치 쪽은 따라오고 스피커는 그대로다.
/// </summary>
public static partial class CaveRoomScaffold
{
	private const float SpeakerVolume = 0.5f;
	private const string HintNotePath = PrefabRoot + "World/HintNote/HintNote.prefab";

	public static bool BuildSoundTestRoom()
	{
		if (!CanRun())
		{
			return false;
		}

		RoomStyle style = StyleFor(RoomArea.Meadow);
		style.Folder = "Assets/00_Scenes/World/_Test";
		bool built = BuildRoom("Test_Sounds", style, BuildSoundTest, true);
		AssetDatabase.SaveAssets();
		AssetDatabase.Refresh();
		return built;
	}

	private static void BuildSoundTest(Ctx c)
	{
		c.Setup(368, 12, "소리 시험");
		c.Spawn(3.5f, 0f);
		c.Sign("Intro_Sign", 5.5f, 0f, "(소리 시험) 걸으면 걷기 소리가 난다. 반짝이는 스피커 앞에서 E를 누르면 그 소리만 들린다. 1순위는 지금 프리팹에 넣은 소리, 후보는 바꿀 때 쓸 수 있는 소리.");

		// 걷기(코기 프리팹의 반복음)
		Speaker(c, "Walk_1", 8f, "걷기2", "걷기\n1순위 걷기2");
		Speaker(c, "Walk_2", 10.5f, "footsteps", "걷기 후보\nfootsteps");
		Speaker(c, "Walk_3", 13f, "걷기1", "걷기 후보\n걷기1");

		// 레버 둘: 나무 레버는 가시덩굴, 전원 스위치는 전기벽을 끈다. 아래에서 대상과 이어 준다.
		c.Sign("Lever_Sign", 15.5f, 0f, "(소리 시험) 나무 레버는 가시덩굴을, 전원 스위치는 전기벽을 끈다. E로 당기면 당김 소리.");
		Speaker(c, "Lever_1", 24f, "LoftMechanism", "레버\n1순위 LoftMechanism");
		Speaker(c, "Lever_2", 26.5f, "버튼2", "레버 후보\n버튼2");
		Speaker(c, "Lever_3", 29f, "기계음4", "레버 후보\n기계음4");

		// 가시덩굴: 천장에서 바닥까지. 상자를 밀어 넣으면 막힘 반복음, 맨몸으로 닿으면 죽음 소리.
		c.Sign("Thorn_Sign", 31.5f, 0f, "(소리 시험) 가시덩굴: 상자를 밀어 넣으면 막힘 반복음, 닿으면 죽음 소리. 나무 레버로 끄고 지나간다.");
		Speaker(c, "Thorn_Loop_1", 34f, "WindLoop", "덩굴 막힘\n1순위 WindLoop");
		Speaker(c, "Thorn_Loop_2", 36.5f, "white_noise_long", "덩굴 막힘 후보\nwhite_noise_long");
		Speaker(c, "Thorn_Kill_1", 39f, "GrassCut", "덩굴 죽음\n1순위 GrassCut");
		Speaker(c, "Thorn_Kill_2", 41.5f, "Hit5", "덩굴 죽음 후보\nHit5");
		c.Cube("Thorn_Cube", 44.5f, 0f, false);
		global::ElectricBarrier thorn = c.Barrier("Thorn_Barrier", 48.5f, 12.5f, -90f, 13f, ThornBarrierPath);

		// 전기벽: 같은 모양. 막힘 반복음(white_noise_long)은 원래 있던 소리다.
		c.Sign("Electric_Sign", 51.5f, 0f, "(소리 시험) 전기벽: 닿으면 지지직 죽음 소리. 전원 스위치로 끄고 지나간다.");
		Speaker(c, "Electric_Kill_1", 54f, "laser-rifle_uvJVY5a", "전기 죽음\n1순위 laser-rifle");
		Speaker(c, "Electric_Kill_2", 56.5f, "KoalaLaser2", "전기 죽음 후보\nKoalaLaser2");
		c.Cube("Electric_Cube", 59.5f, 0f, false);
		global::ElectricBarrier electric = c.Barrier("Electric_Barrier", 63.5f, 12.5f, -90f, 13f);

		c.ToggleLever("WoodLever", 18f, 0f, thorn, WoodLeverPath);
		c.ToggleLever("PowerSwitch", 21f, 0f, electric, PowerSwitchPath);

		// 승강기: 레버를 당기면 움직인다. 올라타면 움직이는 반복음, 깔림 소리는 스피커로.
		c.Sign("Elevator_Sign", 66.5f, 0f, "(소리 시험) 승강기: 레버를 당긴 뒤 올라타면 움직이는 반복음. 깔리는 소리는 스피커로 듣는다.");
		Speaker(c, "Elevator_Loop_1", 69f, "stone_push_long", "승강기 반복\n1순위 stone_push_long");
		Speaker(c, "Elevator_Loop_2", 71.5f, "기계음6", "승강기 반복 후보\n기계음6");
		Speaker(c, "Crush_1", 74f, "KoalaImpact", "깔림(승강기·쿵쿵이)\n1순위 KoalaImpact");
		Speaker(c, "Crush_2", 76.5f, "LoftHit2", "깔림 후보\nLoftHit2");
		c.Fill(85, 4, 8, 1);
		global::Elevator lift = c.Elevator("Elevator", 83.5f, 0f, 5, null, 80.5f, 86.5f);
		c.Lever("ElevatorLever", 78.5f, 0f, null, lift, LeverPath);

		// 꽃 점프대: 색 번짐이 닿아야 피고, 점프로 올라서야 튕긴다.
		c.Sign("Bounce_Sign", 95f, 0f, "(소리 시험) 꽃 점프대: 색 번짐(Q)을 켜고 점프로 올라서면 튕긴다.");
		Speaker(c, "Bounce_1", 97.5f, "LoftSpring", "꽃 점프대\nLoftSpring");
		c.BouncePad("BouncePad", 100.5f, 0f);

		// 쿵쿵이: 상자를 앞세워 지나가면 상자를 찍는 소리, 맨몸이면 깔려 죽는 소리.
		c.Sign("Crusher_Sign", 103.5f, 0f, "(소리 시험) 쿵쿵이: 상자를 밀고 지나가면 살고, 맨몸이면 깔린다(깔림 소리는 승강기와 같다).");
		c.Cube("Crusher_Cube", 107.5f, 0f, false);
		c.Crusher("Crusher", 113f, 12f);

		// 불꽃: 떠 있는 바위(밑면 y=3)를 돈다. 바위 밑을 걸으면 안전하고, 뛰어서 닿으면 죽음 소리.
		c.Sign("Fire_Sign", 118.5f, 0f, "(소리 시험) 불꽃: 바위 밑을 걸으면 안전하고, 뛰어서 닿으면 타는 소리.");
		Speaker(c, "Fire_Kill_1", 121f, "Fire3", "불꽃 죽음\n1순위 Fire3");
		Speaker(c, "Fire_Kill_2", 123.5f, "Fireball", "불꽃 죽음 후보\nFireball");
		c.Fill(127, 3, 4, 1);
		c.Fireball("Fire", 127.5f, 4.5f, true);

		BuildSoundTestStep2(c);
	}

	/// <summary>
	/// 2단계(공통 소리 모음 GameSounds, progress.md 3-97장): 반전 표시, 색 번짐, 대화창, 문, 세이브·능력 획득·주민 구출.
	/// 세이브 포인트는 놓지 않는다(저장하면 실제 세이브의 이어하기가 이 방이 된다). 저장, 능력 획득, 주민 구출, 잠긴 문은 스피커로 듣는다.
	/// </summary>
	private static void BuildSoundTestStep2(Ctx c)
	{
		c.Sign("Step2_Sign", 136f, 0f, "(소리 시험) 여기부터는 공통 소리 모음(메뉴 Tools/Corgi/Play Test/Game Sounds)의 소리다. 그 에셋에서 바꾸면 게임 전체가 바뀐다.");

		// 반전 표시: 바닥 표시(x=142)에서 E로 천장에, 천장 표시(x=145)에서 E로 다시 바닥에.
		c.Sign("Flip_Sign", 139.5f, 0f, "(소리 시험) 반전 표시 위에서 E를 누르면 뒤집히는 소리. 천장의 주황 표시에서 E로 돌아온다.");
		c.FlipPad("Flip_Floor", 142, -1, false);
		c.FlipPad("Flip_Ceiling", 145, 12, true);
		Speaker(c, "Flip_1", 148f, "LoftSwoosh", "뒤집힘\n1순위 LoftSwoosh");
		Speaker(c, "Flip_2", 150.5f, "Magic2", "뒤집힘 후보\nMagic2");
		Speaker(c, "Flip_3", 153f, "KoalaDash", "뒤집힘 후보\nKoalaDash");

		// 색 번짐: 어디서나 Q. 이 방에서 다 쓰면 거절 소리.
		c.Sign("Bloom_Sign", 156f, 0f, "(소리 시험) Q로 색 번짐을 켜고 끈다(켜는 소리, 꺼지는 소리). 이 방에서 다 쓴 뒤 Q를 누르면 거절 소리.");
		Speaker(c, "BloomOn_1", 159f, "Magic1", "번짐 켜기\n1순위 Magic1");
		Speaker(c, "BloomOn_2", 161.5f, "Spirit", "번짐 켜기 후보\nSpirit");
		Speaker(c, "BloomOn_3", 164f, "PowerUp1", "번짐 켜기 후보\nPowerUp1");
		Speaker(c, "BloomOff_1", 166.5f, "Fx", "번짐 꺼짐\n1순위 Fx");
		Speaker(c, "BloomOff_2", 169f, "power_down_2", "번짐 꺼짐 후보\npower_down_2");
		Speaker(c, "BloomDenied_1", 171.5f, "Cancel", "번짐 거절\n1순위 Cancel");
		Speaker(c, "BloomDenied_2", 174f, "KoalaLocked", "번짐 거절 후보\nKoalaLocked");

		// 대화창: 종이비행기에서 E. 글자가 나오는 동안 글자 소리, E로 넘길 때 넘기기 소리.
		c.Sign("Dialogue_Sign", 177f, 0f, "(소리 시험) 종이비행기에서 E: 글자가 나오는 소리와 E로 넘기는 소리.");
		GameObject note = c.PlacePrefabOnFloor(HintNotePath, "Dialogue_Note", 180.5f, 0f);
		if (note != null)
		{
			InteractionDialogue dialogue = note.GetComponent<InteractionDialogue>();
			if (dialogue != null)
			{
				SerializedObject so = new SerializedObject(dialogue);
				SerializedProperty lines = so.FindProperty("lines");
				string[] text =
				{
					"종이비행기에 삐뚤빼뚤한 글씨가 적혀 있다.",
					"글자가 나오는 동안 두 글자마다 작은 소리가 난다.",
					"E를 누르면 다음 줄로 넘어가는 소리가 난다. 이 줄이 마지막이다.",
				};
				lines.arraySize = text.Length;
				for (int i = 0; i < text.Length; i++)
				{
					lines.GetArrayElementAtIndex(i).stringValue = text[i];
				}

				so.ApplyModifiedPropertiesWithoutUndo();
			}
		}

		Speaker(c, "DialogueNext_1", 183.5f, "Menu1", "넘기기\n1순위 Menu1");
		Speaker(c, "DialogueNext_2", 186f, "Menu3", "넘기기 후보\nMenu3");
		Speaker(c, "DialogueNext_3", 188.5f, "tap", "넘기기 후보\ntap");
		Speaker(c, "DialogueType_1", 191f, "Voice4", "글자 소리\n1순위 Voice4");
		Speaker(c, "DialogueType_2", 193.5f, "Voice3", "글자 소리 후보\nVoice3");
		Speaker(c, "DialogueType_3", 196f, "Menu2", "글자 소리 후보\nMenu2");

		// 문: 이 문으로 들어가면 방을 다시 불러와 이 문 앞에 나온다(들어가는 소리). 잠긴 문 소리는 스피커로.
		c.Sign("Door_Sign", 199f, 0f, "(소리 시험) 문에서 E: 들어가는 소리(방을 다시 불러와 이 문 앞에 나온다). 잠긴 문 소리는 스피커로.");
		c.Door("Door_Loop", 202.5f, 0f, "Test_Sounds", "Sounds_Door", null, null, "Sounds_Door");
		Speaker(c, "DoorEnter_1", 206f, "문1", "문 들어가기\n1순위 문1(앞 0.7초 무음)");
		Speaker(c, "DoorEnter_2", 208.5f, "문2", "문 들어가기 후보\n문2");
		Speaker(c, "DoorEnter_3", 211f, "LoftBump", "문 들어가기 후보\nLoftBump");
		Speaker(c, "DoorLocked_1", 213.5f, "KoalaLocked", "잠긴 문\n1순위 KoalaLocked");
		Speaker(c, "DoorLocked_2", 216f, "Cancel", "잠긴 문 후보\nCancel");

		// 진행: 세이브, 능력 획득, 주민 구출.
		c.Sign("Progress_Sign", 219f, 0f, "(소리 시험) 세이브, 능력 획득(슬라임 합류 포함), 주민 구출 소리. 실제로 저장하지 않게 스피커로만 둔다.");
		Speaker(c, "Save_1", 222f, "Success1", "세이브\n1순위 Success1");
		Speaker(c, "Save_2", 224.5f, "Bonus", "세이브 후보\nBonus");
		Speaker(c, "Save_3", 227f, "Gold1", "세이브 후보\nGold1");
		Speaker(c, "Ability_1", 229.5f, "Success3", "능력 획득\n1순위 Success3");
		Speaker(c, "Ability_2", 232f, "Secret1", "능력 획득 후보\nSecret1");
		Speaker(c, "Ability_3", 234.5f, "Item_14", "능력 획득 후보\nItem_14");
		Speaker(c, "Villager_1", 237f, "Success2", "주민 구출\n1순위 Success2");
		Speaker(c, "Villager_2", 239.5f, "Gold2", "주민 구출 후보\nGold2");
		Speaker(c, "Villager_3", 242f, "Secret1", "주민 구출 후보\nSecret1");

		BuildSoundTestStep2b(c);
	}

	/// <summary>
	/// 2단계 뒷부분: 색 장치(수정, 수정 문, 이동 발판, 색 발판, 회색 벽), 틈과 허브의 색 연출(스피커만), 허브 배경음 후보(배경음 스피커).
	/// 수정 문과 이동 발판은 길을 막지 않게 공중에 둔다. 색 번짐을 켜고 수정 옆(x 252~255)에 서면 수정 → 문·발판, 색 발판·회색 벽이 함께 바뀐다.
	/// </summary>
	private static void BuildSoundTestStep2b(Ctx c)
	{
		c.Sign("Device_Sign", 247f, 0f, "(소리 시험) 색 장치: Q로 번짐을 켜고 수정 옆에 서면 수정이 켜지고 → 공중의 수정 문이 열리고 이동 발판이 움직인다. 색 발판이 나타나고 회색 벽이 사라진다. 번짐이 꺼지면 반대 소리.");
		global::PoweredGate gate = c.PoweredGate("Device_Gate", 255.5f, 6.5f);
		global::PoweredMover mover = c.Mover("Device_Mover", 259.5f, 6.5f, 3f, 0f, 2f);
		c.Crystal("Device_Crystal", 252.5f, 0.5f, false, gate, mover);
		c.ColorPlatform("Device_ColorPlatform", 254.5f, 2.5f);
		c.GrayWall("Device_GrayWall", 256.5f, 3.5f); // 바닥 위 2~5칸에 떠 있어 밑으로 지나가고, x=254.5에 서서 켠 번짐(반경 4)이 닿는다.

		Speaker(c, "CrystalOn_1", 264f, "LoftGlassyTap", "수정 켜짐\n1순위 LoftGlassyTap");
		Speaker(c, "CrystalOn_2", 266.5f, "glass click", "수정 켜짐 후보\nglass click");
		Speaker(c, "CrystalOff_1", 269f, "LoftSpoon", "수정 꺼짐\n1순위 LoftSpoon");
		Speaker(c, "CrystalOff_2", 271.5f, "power_down_2", "수정 꺼짐 후보\npower_down_2");
		Speaker(c, "GateOpen_1", 274f, "Scrape-wav", "수정 문 열림\n1순위 Scrape-wav");
		Speaker(c, "GateOpen_2", 276.5f, "문2", "수정 문 열림 후보\n문2");
		Speaker(c, "GateClose_1", 279f, "LoftThump", "수정 문 닫힘\n1순위 LoftThump");
		Speaker(c, "GateClose_2", 281.5f, "LoftImpact", "수정 문 닫힘 후보\nLoftImpact");
		Speaker(c, "MoverStart_1", 284f, "기계음5", "발판 움직임\n1순위 기계음5(앞 0.5초 무음)");
		Speaker(c, "MoverStart_2", 286.5f, "LoftMechanism", "발판 움직임 후보\nLoftMechanism");
		Speaker(c, "MoverStop_1", 289f, "LoftBump", "발판 멈춤\n1순위 LoftBump");
		Speaker(c, "MoverStop_2", 291.5f, "LoftThump", "발판 멈춤 후보\nLoftThump");
		Speaker(c, "ColorWake_1", 294f, "LoftBubble", "색 사물 깨어남\n1순위 LoftBubble");
		Speaker(c, "ColorWake_2", 296.5f, "LoftFingerSnap", "색 사물 깨어남 후보\nLoftFingerSnap");
		Speaker(c, "ColorWake_3", 299f, "Magic2", "색 사물 깨어남 후보\nMagic2");
		Speaker(c, "ColorSleep_1", 301.5f, "LoftTape", "색 사물 돌아감\n1순위 LoftTape");
		Speaker(c, "ColorSleep_2", 304f, "Fx", "색 사물 돌아감 후보\nFx");

		// 틈 막기와 허브의 색 연출: 실제로 켜면 지역 플래그가 켜지므로 스피커로만 듣는다.
		c.Sign("Rift_Sign", 307f, 0f, "(소리 시험) 틈을 막는 순간, 색의 파동(틈과 허브), 허브 문 둘레의 색 원, 지역의 색이 돌아왔다는 알림. 스피커로 듣는다.");
		Speaker(c, "RiftSeal_1", 310f, "Explosion", "틈 막힘\n1순위 Explosion");
		Speaker(c, "RiftSeal_2", 312.5f, "LoftExplosion", "틈 막힘 후보\nLoftExplosion");
		Speaker(c, "RiftSeal_3", 315f, "KoalaImpact", "틈 막힘 후보\nKoalaImpact");
		Speaker(c, "ColorWave_1", 317.5f, "Magic3", "색의 파동\n1순위 Magic3");
		Speaker(c, "ColorWave_2", 320f, "Strange", "색의 파동 후보\nStrange");
		Speaker(c, "ColorWave_3", 322.5f, "Spirit", "색의 파동 후보\nSpirit");
		Speaker(c, "ColorReveal_1", 325f, "Secret1", "허브 색 원\n1순위 Secret1");
		Speaker(c, "ColorReveal_2", 327.5f, "Magic1", "허브 색 원 후보\nMagic1");
		Speaker(c, "ColorReveal_3", 330f, "Gold1", "허브 색 원 후보\nGold1");
		Speaker(c, "AreaRestored_1", 332.5f, "Retro Success Melody 04 - electric piano 2", "지역 복원 알림\n1순위 Retro Success");
		Speaker(c, "AreaRestored_2", 335f, "Bonus", "지역 복원 알림 후보\nBonus");
		Speaker(c, "AreaRestored_3", 337.5f, "Success2", "지역 복원 알림 후보\nSuccess2");

		// 허브 배경음 후보: E를 누르면 지금 배경음이 그 곡으로 바뀐다(방을 다시 불러오면 원래 곡).
		c.Sign("Bgm_Sign", 341f, 0f, "(소리 시험) 허브 배경음 후보: E를 누르면 배경음이 그 곡으로 바뀐다. 마지막 것은 지금 메인 메뉴 곡(비교용).");
		BgmSpeaker(c, "HubBgm_1", 344.5f, "5 - Peaceful", "허브 곡(고름)\n5 - Peaceful");
		BgmSpeaker(c, "HubBgm_2", 348f, "4 - Village", "허브 곡 후보\n4 - Village");
		BgmSpeaker(c, "HubBgm_3", 351.5f, "26 - Lost Village", "허브 곡 후보\n26 - Lost Village");
		BgmSpeaker(c, "HubBgm_4", 355f, "27 - Chill", "허브 곡 후보\n27 - Chill");
		BgmSpeaker(c, "HubBgm_5", 358.5f, "31 - Sunny", "허브 곡 후보\n31 - Sunny");
		BgmSpeaker(c, "HubBgm_Menu", 362f, "time_for_adventure", "지금 메인 메뉴 곡\ntime_for_adventure");
	}

	private static void BgmSpeaker(Ctx c, string name, float x, string clipName, string label)
	{
		c.BgmSpeaker("Bgm_" + name, x, 0f, LoadSoundClip(clipName), label);
	}

	private static void Speaker(Ctx c, string name, float x, string clipName, string label)
	{
		c.SoundSpeaker("Speaker_" + name, x, 0f, LoadSoundClip(clipName), SpeakerVolume, label);
	}

	/// <summary>이름(확장자 없이)이 같은 오디오 파일을 프로젝트에서 찾는다. 없으면 null(스피커는 소리 없이 놓인다).</summary>
	private static AudioClip LoadSoundClip(string clipName)
	{
		foreach (string guid in AssetDatabase.FindAssets(clipName + " t:AudioClip"))
		{
			string path = AssetDatabase.GUIDToAssetPath(guid);
			if (Path.GetFileNameWithoutExtension(path) == clipName)
			{
				return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
			}
		}

		Debug.LogWarning($"{Tag}소리 파일을 찾지 못했습니다: {clipName}");
		return null;
	}
}
