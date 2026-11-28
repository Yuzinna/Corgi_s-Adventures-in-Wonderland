# 탐험형 전환 — 진행 현황

기준 설계는 `design.md`(무엇을 만들 것인가)이고, 이 문서는 **어디까지 왔는가**를 적는다.
작업을 이어갈 때 이 문서를 먼저 읽는다. 마지막 갱신: 2026-11-29(방 만들기 창의 타일 칠하기 도구가 오브젝트 버튼이나 Hierarchy 선택으로 저절로 꺼짐: 3-33장, 챕터 열쇠 문과 열쇠를 얻으면 문을 보여 주는 연출: 3-56장, 색 발판과 회색 벽은 완전히 사라지고, 문은 수정이 빛나는 동안만 열림: 3-55장, 색 번짐이 꺼지기 전 깜빡임: 3-54장, 능력 수치를 플레이 중에 보며 조정하는 `AbilityTuning` 에셋: 3-53장, 능력을 가진 채 플레이 시작하는 메뉴: 3-52장, 사각 지우기 뒤에 타일 충돌이 남던 진짜 원인: 3-51장, 배경 프리팹이 장식을 가리지 않게: 3-50장), 2026-11-28(거꾸로 발바닥을 반전 표시 위에서 E로, 방 단위 허용 삭제: 3-49장, 허브 첫 입장 연출과 게임 로고: 3-48장, 레버를 당기면 카메라가 대상을 보여 줌, 엘리베이터 깔림: 3-47장, 거꾸로 발바닥은 반전 표시 위에서만: 3-46장, 타일을 지운 자리에 남는 보이지 않는 벽: 3-45장, 잃어버린 주민 수집 요소: 3-44장, 횃불과 광석 빛이 원래 색을 넘지 않게: 3-43장, 레버로 여닫는 쇠창살 문: 3-42장, 돌 타일 충돌 구멍 수정: 3-41장, 레버로 작동시키는 엘리베이터: 3-40장, 02_Resources 타일 팔레트를 02_Resources 사본으로: 3-33장), 2026-11-27(타일 칠하기가 같은 이름의 타일 사본을 맞춰 씀: 3-33장, 상자 낮은 턱 보정과 공통 `StepUpSolver`: 3-39장, 플레이어 낮은 턱 보정 다시 짬: 3-38장, 조사 오브젝트 반짝임 표시: 3-37장, 색 번짐 연출 다듬기와 회색 정도: 3-36장), 2026-11-26(`PlayerLogic` 분할, `PlayerInteractor`, 이동 잠금, 강제 상호작용 대상, 시간과 일시정지 소유권: 3-22장, 죽은 코드 삭제와 불꽃의 스위치: 3-23장, 방 검사 `StageValidator`: 3-24장, 구멍 부유 잠금 누수 수정: 3-25장, `GravityManager` 구독 정리: 3-26장, `RoomInfo` 연결(BGM, HUD, 일시정지) 확인과 `BgmManager` 크로스페이드 수정: 3-27장, 초원 확장(갈림길 `Meadow_C00`과 퍼즐 방 `Meadow_P01`): 3-28장, 동굴(챕터 2) 방 틀 `CaveRoomScaffold`: 3-29장, 균열 바닥 `CrumblingFloor`: 3-30장, 숲 배경 장식: 3-31장, 이벤트 관리(플래그 보고서, `StoryEvent`): 3-32장, 방 만들기 창 `Room Builder`: 3-33장, 초원과 용암 산 지형 타일 세트: 3-34장, 초원 장애물 그림 교체(가시덩굴 세트): 3-35장, 코드 구조 개선 SOLID: 3-21장).
`CLAUDE.md`가 이 파일을 매 세션 가져오므로 **짧게 유지한다**(끝난 항목은 줄이고, 자세한 이력은 git 로그에 맡긴다).

## 1. 한눈에 보기

| 마일스톤 | 상태 |
|---|---|
| Phase 0 (CLAUDE.md, 설계서, 죽은 코드 정리) | 완료 |
| M1 기반 시스템 (GameFlags, SaveSystem 등) | 구현과 커밋 완료. EditMode 테스트 실행 결과는 이 문서에 기록돼 있지 않다(5장) |
| 슬라임 동료 (M3·M4의 일부를 앞당김) | 구현 완료, 테스트 씬에서 검증함 |
| 튜토리얼 씬 2개 + 허브 씬 | `Meadow_Start`, `Meadow_Start 2`, `Hub_Village` 구성과 플레이 확인 완료(3-12~3-14장). 허브 문이 가리키는 임시 방 4개도 있어 문 이동이 전부 이어진다(3-15장). 허브의 슬라임 합류 연출도 있다(3-16장). 허브 NPC(챕터 주민 3명 + 불의 지기)도 구현했다(3-17장). 초원 본 방은 갈림길 `Meadow_C00`(퍼즐 방 `Meadow_P01`이 가지로 붙음, 3-28장) → 긴 회랑 `Meadow_C01`(3-18장) → 중력 반전 획득 방 `Meadow_Ability`(3-19장) → 심상의 틈 방 `Meadow_Rift`(3-20장)까지 한 줄이 이어지고, 틈을 막으면 `area_meadow_restored`가 켜진다. 동굴은 틀(방 8개)만 만들었고(3-29장), 분홍 산맥 등 나머지 챕터 본 방은 아직 |
| **M2 방 이동** | **진행 중.** 입구/출구/`LoadRoom`/입구 기반 생성과 부활 코드 작성, 컴파일 통과, `RoomInfo`(부활 방식)/`RoomSavePoint` 포함해 메인(`try-exploration`)에 병합, 테스트 씬에서 플레이 검증 완료(입구 이동, 입구 부활, 세이브 포인트 부활). `RoomInfo`를 BGM/HUD/일시정지에 연결하고 방을 옮기며 플레이로 확인함(3-27장). `StageValidator`의 방 검사는 3-24장, `GravityManager` 구독 정리는 3-26장. **M2 항목은 모두 끝났다.** 확인 중 찾은 `BgmManager` 크로스페이드 문제는 고쳤다(3-27장) |
| **M4 능력 (최소판)** | `PlayerAbilities`, 거꾸로 발바닥(중력 반전), 능력 획득 오브젝트, 봉인 구역, 조건부 문 구현과 플레이 확인(3-7장). **HUD 능력 아이콘(지금은 글자 한 줄), 능력 획득 연출, 효과음은 아직** |
| **색 번짐 (슬라임의 기본 능력)** | 구멍 앞 전용 방식을 대체. 구현, 컴파일, EditMode 36개 통과(기존 24 + `BloomGauge` 12), 시험 씬 `Test_ColorBloom`에서 플레이 확인(3-10장). 회색 정도와 연출(띠, 퍼지고 줄어드는 곡선, 가장자리, 슬라임으로 모임)은 3-36장에서 다듬었다. **밸런스(반경, 속도, 게이지)와 실제 초원 맵에서의 연출 확인, 챕터 최종 구멍 연출(2차)은 아직** |
| **이벤트 관리 (`StoryEvent`, 플래그 보고서)** | 구현과 시험 씬 `Test_StoryEvent` 확인 완료(3-32장). 새 이벤트(능력 획득 연출, 컷신, 한 번만 일어나는 사건)부터 이 틀로 조립한다. 기존 `SlimeMeeting`, `RiftPlug`, `AbilityPickup`, `NpcDialogue`는 그대로 둔다 |
| M3 초원 수직 슬라이스, M5~M7 | 미착수 |

**저장소 상태 (2026-11-25)**
- 지금은 메인 체크아웃의 브랜치 `try-exploration`에서 직접 작업하고 커밋한다(Unity 에디터와 UnityMCP가 여기에 연결돼 있다). 씬을 만들고 플레이로 확인하려면 에디터가 필요하기 때문이다. 아무것도 push하지 않았고 `main`은 `7786b26`로 그대로다.
- **`World/` 씬과 빌드 설정 등록은 모두 커밋했다**(동굴 틀 `5e09cac`, 튜토리얼 `3d25df6`, 허브 `beb2a51`, 초원 방 5개 `9ed2a33`, 임시 방 2개 `83d7aa3`, 빌드 설정 `f03c50c`). 코드 수정을 워크트리(`.claude/worktrees/add-claude-md`, 브랜치 `exploration`)에서 하던 방식은 10장 참고.

## 2. 완료한 것 (커밋 순)

| 커밋 | 내용 |
|---|---|
| `1b2ed5b`, `204635f` | CLAUDE.md, 설계서(`design.md`) |
| `b7455ee` | 죽은 코드 삭제(`GameRoot`, `SceneManagerWithCine`, `MainMenuUI`, `GameSceneSaver`, `SimplexWall`, `LaserEmitter` 등) |
| `796863d` | M1: `Assets/01_Scripts/Core/`(어셈블리 `Corgi.Core`)에 `GameFlags`, `FlagStore`, `SaveData`, `SaveSystem`, `GameSession`, `PersistentId`, `FlagPickup`. EditMode 테스트 24개(`Assets/Tests/EditMode/`) |
| `a77562e` | 구 씬 폴더 `...MapComplete`, `...MapsBuild` 삭제 |
| `76fb01f`, `111d93e` | CLAUDE.md: 탐험형 씬은 `Assets/00_Scenes/World/` 아래, 답변은 한국어 |
| `3f0ba83` | 설계서 "새 방 ↔ 원본 맵" 표에 `Meadow_Start` 기록 |
| `14fcae2` | 플레이어 스크립트 정리: `PlayerLogic`의 중복 검사 통합, 물리 쿼리 버퍼화, `MoveX`/`GravityDirection` 프로퍼티화, `PlayerDeath`에서 걷기 소리 정지 버그 수정 |
| `d3f2725` | `ClearDoor.OpenInstantly()`. 열쇠 없는 맵에서 시작 시 열림 연출 제거 |
| `3628305`, `9d1f8af`, `cda15d0`, `6554080` | 슬라임 동료 코드, 색 유지 셰이더, 프리팹 설정 메뉴, 문서 |
| `a167f21` | 슬라임 도트 9프레임과 생성기(`Tools/sprite_gen/make_slime_companion.py`) |
| `e83921d`, `2e71cd4`, `793e271` | `noFilter` 경고 수정, 눌린 구멍으로만 슬라임 보내기, 디버그 도구 자동 합류 옵션과 상태 줄 |

**씬 (초기 기록. 지금은 `World/` 씬 전부 커밋됨)**
- `Assets/00_Scenes/World/01_Meadow/Meadow_Start.unity`: 동굴이야기 오프닝식 첫 방(처음에는 자리 표시용 `ClearDoor`였고, 지금은 `OpenDoor`로 튜토리얼 2에 이어진다. 3-12장).
- `Assets/00_Scenes/World/_Test/Test_SlimeCompanion.unity`: 슬라임 확인용. 구멍 2개(A는 `requiredFlagId` 있음, B는 없음), `ExplorationDebugTools`(`startWithSlimeJoined` 켬).

## 3. 슬라임 동료 시스템 (요약)

세계관: 이 세계는 코기의 **심상**이다. 슬라임은 코기의 장난감 "슬라임 공"이고, 구멍은 **심상의 틈**이다. 틈을 막으면 월드와 코기의 색이 돌아와 점프력 ×1.3, 상자 이동이 가능해진다(20초). 이 설정은 이미 게임 안(시놉시스, NPC 대사, Ending1, `WorldColorStateManager`)에 있다.

동작
- 튜토리얼 구간에는 슬라임도 구멍도 없다. 허브에서 슬라임을 만나면(`SlimeMeeting`, 3-16장) `FlagIds.CompanionSlimeJoined`(`companion_slime_joined`)가 켜지고, 슬라임이 코기 어깨에 붙는다.
- 구멍(`SwitchLogic`, `Floating`) 앞에서 E: 슬라임이 구멍으로 날아가 막고, 20초 뒤 틈이 다시 열리면 어깨로 돌아온다. 구멍이 여러 개면 **눌린 구멍으로만** 간다(`SwitchLogic.TimedFloatingOwner`).
- 새 맵의 구멍은 `SwitchLogic.requiredFlagId`에 위 플래그를 넣어 합류 전에는 눌리지 않게 한다. 비워 두면 기존 동작이고, 동료가 없는 기존 맵(`Last/`)은 안내 NPC 슬라임이 구멍을 막는 연출 그대로다.
- 회색 세계에서도 슬라임은 파란색이다. 회색화가 화면 전체 후처리라서 `InnerWorldColorRestore.shader`에 두 번째 복원 원(`_Spot*`)을 추가했고, `WorldColorStateManager.SetColorSpot`으로 슬라임 주변 반경 0.5만 원래 색을 유지한다.

파일
- `Assets/01_Scripts/Entity/Player/PlayerCompanionSlime.cs` (프리팹 `PlayerOrigin` 아래 자식 `SlimeCompanion`에 붙음)
- `Assets/01_Scripts/Entity/Switch/SlimeRiftLink.cs`, `SwitchLogic.cs`
- `Assets/01_Scripts/Core/FlagIds.cs`
- `Assets/01_Scripts/Editor/SlimeCompanionSetup.cs` (메뉴 `Corgi/Setup Slime Companion`: 자식 추가/갱신과 스프라이트 임포트 설정)
- `Assets/02_Resources/Sprites/Companion/Slime/*.png` (대기 6, 비행 2, 공중 1. 코드에서 공중 프레임은 아직 안 씀)
- `Assets/01_Scripts/Test/ExplorationDebugTools.cs` (F6: 합류 토글, 화면 아래에 상태 줄)

## 3-2. 새 전기벽과 전원 스위치 (2026-11-23)

기존 `ElectricWall`(칸 단위 조각을 상자 중심 기준으로 가려서 막았는지 애매함, 파티클 단조로움)을 대체하는 신형. **기존 프리팹과 스크립트는 그대로 두었다**(`Last/` 맵이 계속 쓴다). 새 방에서만 신형을 쓴다.
- `ElectricBarrier`(프리팹 `Assets/04_Prefabs/Prefabs/Hazards/ElectricWall/ElectricBarrier.prefab`): 빔이 연속 타일 스프라이트라 길이가 자유롭고, 상자의 **가까운 가장자리**에서 정확히 끊긴다. 그려진 구간과 죽는 구간이 항상 같다. 길이는 인스펙터 `length`(기둥 중심 간 거리). 세로 벽은 90도 회전. 프레임, 뒤집기, 간격을 무작위로 바꿔 단조롭지 않게 했고 상자 접촉점에 도트 불꽃(파티클)과 섬광이 나온다.
- `PowerSwitch`(프리팹 `PowerSwitch.prefab`): E로 켜고 끄는 레버. `targets`에 `IPowerable`(지금은 `ElectricBarrier`만)을 끌어다 놓는다. 켜짐 = 전원 공급, `invertSignal`로 뒤집을 수 있다. 방 상태는 입장 때마다 초기화된다. 불꽃(`SurfaceCrawler`)이 닿으면 눌린다(`IFireActivatable`, 3-23장).
- 코드는 `Assets/01_Scripts/Entity/Power/`, 스프라이트는 `Assets/02_Resources/Sprites/Props/ElectricBarrier/`(생성기 `Tools/sprite_gen/make_electric_barrier.py`), 프리팹 생성은 메뉴 `Corgi/Setup Electric Barrier`(다시 실행하면 프리팹을 새로 만든다).
- 확인용 씬 `World/_Test/Test_ElectricBarrier`: 상자로 막은 벽, 스위치 연동 벽. 플레이로 확인함(상자 뒤 안전, 앞 사망, 전원 꺼짐 안전, 안에 서 있을 때 전원 켜면 사망, 사망 후 방 초기화).
- 위험물(전기벽, 쿵쿵이 `GravityCrusher`, 불꽃)은 **색 복원과 무관하게 항상 작동**한다(확정). 색의 역할은 3-4장.

## 3-3. 문 두 종류: 잠긴 문(ClearDoor)과 방 연결문(OpenDoor) (2026-11-23)

탐험형에서는 맵마다 열쇠를 다 모을 필요가 없으므로, 문의 역할을 나눈다.
- `ClearDoor`(그림은 닫힌 문): 열쇠로 여는 **잠긴 문**. 이번에 스크립트와 프리팹은 바꾸지 않았다(열려도 그림은 그대로이고 빛만 켜진다. 열릴 때 그림을 바꾸는 선택 기능은 아직 없음).
- `OpenDoor`(`Assets/04_Prefabs/Prefabs/Doors/ClearDoor/OpenDoor.prefab`, 그림 `OpenDoor_Upper/Lower.png`): 열린 그림 + `RoomExit`(문, E로 이동) + 발밑의 `RoomEntrance`(도착 지점). 씬에 놓고 `RoomExit`의 Target Scene(필요하면 Target Entrance Id)과 `Entrance`의 Entrance Id(`from_{출발 씬 이름}`)를 채운다. 새 스크립트는 없고 기존 `RoomExit`, `RoomEntrance`를 재사용한다.
- 그림 생성기 `Tools/sprite_gen/make_open_door.py`, 프리팹 생성 메뉴 `Corgi/Setup Open Door`(다시 실행하면 프리팹을 새로 만든다). 플레이로 확인함(E로 `Test_RoomB`로 이동해 지정한 입구에서 생성).

## 3-4. 색 복원의 효과: 도움이 되는 것이 깨어난다 (2026-11-23)

색 복원 = 상자 이동 + 점프력 x1.3은 서사가 이어지지 않아, 색은 **세계의 도움이 되는 것들이 깨어나는 것**으로 좁혔다. 코기 본인의 능력은 중력 반전뿐이다.
- **점프 보너스 끔:** `PlayerLogic.CurrentJumpForce`가 `RoomInfo.CurrentRestoredJumpBonus`를 본다. `RoomInfo`가 있는 방(탐험형)은 기본 꺼짐, 기존 맵(`Last/`, `RoomInfo` 없음)은 기존대로 x1.3. 점프 보너스가 필요한 탐험형 방은 `RoomInfo`의 Restored Jump Bonus를 켠다. 소리(`floatingJumpSound`)는 그대로다.
- **`ColorRestoredObject`** (`Assets/01_Scripts/Entity/ColorRestore/`): 오브젝트에 붙이면 회색 세계에서는 흐릿한 윤곽(투명도 `dormantAlpha` 0.3)에 충돌 없음(지나갈 수 있음), 색이 돌아오면 또렷해지고 단단해진다(밟을 수 있음). 기준은 `WorldColorStateManager.ColorRestoreAmount`(화면의 색 복원 정도)이고 `solidThreshold`(0.5)를 넘으면 단단해진다. 색이 빠질 때도 절반이 지나야 사라져 점프 타이밍에 여유가 있다. 켜지는 순간 코기나 상자가 겹쳐 있으면 겹침이 풀릴 때까지 단단해지지 않는다(끼임 방지). 비워 두면 자신과 자식의 트리거가 아닌 콜라이더와 모든 `SpriteRenderer`를 쓴다.
- 확인용 씬 `World/_Test/Test_ColorRestored`(빌드 설정 등록, `RoomInfo` 있음, 발판 2개). 플레이로 확인함: 회색일 때 콜라이더 꺼짐, 색이 돌아오면 켜지고 발판 위에 섬, 색이 빠지면 사라지고 낙하, 겹쳐 있으면 대기했다가 비켜나면 단단해짐, 점프력 9(보너스 꺼짐)/11.7(켬)/11.7(`RoomInfo` 없음).
- 아직 없는 것: 발판 전용 프리팹과 도트(지금은 아무 스프라이트에 붙여 쓴다), 회색일 때 윤곽만 그리는 전용 스프라이트.

## 3-5. 공통 장애물: 레일 톱날 (2026-11-23)

챕터에 묶이지 않고 어느 맵에나 놓을 수 있는 장애물. 전기벽과 같은 규칙(상자, 전원 스위치)을 쓰고 팔레트만 챕터별로 나눈다.
- `RailSaw`(`Assets/01_Scripts/Entity/Power/`): 레일 위를 왕복하는 회전 톱날. 닿으면 `PlayerDeath.Die()`. 인스펙터 `length`(톱날 중심이 오가는 거리), `speed`, `endPause`, `startPhase`(여러 개를 엇갈리게), `startReversed`. 로컬 X축이 레일 방향이고 세로는 90도 회전.
- **상자("Cube")가 앞을 막으면 톱날이 멈춘다**(걸린 상태, 불꽃과 소리). 상자를 치우면 다시 움직인다. 멈춘 톱날도 위험하다. 이미 톱날과 겹친 채 놓인 상자는 계속 걸리게 한다.
- `PowerSwitch`(`IPowerable`)로 켜고 끈다. 꺼지면 멈추고 어두워지며 위험하지 않다(켜질 때 겹쳐 있으면 죽는다).
- 프리팹 `Assets/04_Prefabs/Prefabs/Hazards/RailSaw/`: `RailSaw_Meadow`(풀색, 노란 가시), `RailSaw_Cave`(푸른 결정), `RailSaw_Mountain`(붉은 불씨). 동작은 모두 같은 스크립트. 메뉴 `Corgi/Setup Rail Saw`(다시 실행하면 프리팹을 새로 만든다).
- 그림: 톱날 24x24(지름 1.5칸) 4프레임, 레일 타일, 끝 막이. 생성기 `Tools/sprite_gen/make_rail_saw.py`, 출력 `Assets/02_Resources/Sprites/Props/RailSaw/`. 톱날 반지름이 0.75라서 바닥에 올리려면 중심을 바닥에서 0.75 위에 둔다.
- 확인용 씬 `World/_Test/Test_RailSaw`(빌드 설정 등록). 플레이로 확인함: 왕복과 끝 정지, 상자에 걸림(간격 0.755)과 해제 후 재개, 스위치로 끄면 안전과 켜면 사망, 세로 레일, 사망 후 방 초기화.
- 아직 없는 것: 톱날 전용 회전 소리(지금은 걸렸을 때 전기벽과 같은 소리).

## 3-6. 경로형 톱날과 전기벽: ㄱ자, ㅁ자 (2026-11-23)

직선만 되던 `RailSaw`와 전기벽을 꺾이는 모양으로도 쓸 수 있게 했다. 직선 프리팹과 `Last/` 맵의 동작은 그대로다.
- **톱날(`RailSaw`)**: 같은 스크립트에 `points`(꼭짓점, 로컬 좌표)와 `closed`를 추가했다. 점이 2개 이상이면 `length` 대신 그 경로를 따라 움직인다. 열린 경로(ㄱ자)는 끝에서 멈췄다 되돌아오고, `closed`(ㅁ자)는 멈추지 않고 계속 돈다. 구간마다 상자 검사를 하고(걸림, 불꽃, 소리는 그대로), 한 프레임에 꼭짓점을 넘어도 구간 단위로 나눠 간다. 직각 모서리에는 모서리 레일 그림이 붙고(`corner_<skin>_<ld|lu|rd|ru>`, 빛이 항상 왼쪽 위에서 오도록 4장을 따로 그림), 열린 끝에는 막이가 붙는다. 프리팹 `RailSawPath_Meadow/_Cave/_Mountain`(닫힌 ㅁ자 5x3 예시)이 추가됐다. 직선 프리팹에 `points`를 채워도 같다.
- **전기벽(`ElectricBarrierPath`, 프리팹 `ElectricBarrierPath`)**: 점 사이마다 직선 `ElectricBarrier`를 자식으로 놓는 컨테이너다. 꼭짓점에서는 두 벽의 기둥이 겹쳐 하나로 보이고, **구간마다 따로** 상자에 막힌다(직선 벽을 이은 것과 같음. 한 구간을 막아도 다른 구간은 켜져 있다). `PowerSwitch`의 대상으로 넣으면 전체가 켜지고 꺼진다. 기본 모양은 ㄱ자, 한 구간은 2칸 이상.
- **편집**: 씬에서 점을 끌어 옮길 수 있다(0.5칸 단위, `PathPointsEditors.cs`). 경로 그림은 자동으로 만들어지는 자식(`PathVisuals`, `PathSegments`)이고 **씬과 프리팹에는 저장되지 않는다**(`DontSave`). 두 컴포넌트는 `[ExecuteAlways]`라 에디터에서도 미리보기가 보이지만, 에디터가 놀고 있으면 `delayCall`이 늦게 돌아 몇 초 뒤에 나타날 수 있다. 수평/수직 구간이 아닌 꺾임은 모서리 그림 없이 레일이 겹쳐 그려진다.
- 확인용 씬 `World/_Test/Test_PathHazards`(빌드 설정 등록): ㅁ자 톱날, ㄱ자 톱날, 스위치에 연결한 ㄱ자 전기벽, ㅁ자 전기벽. 플레이로 확인함: 닫힌 경로 한 바퀴(16칸/3 = 5.33초)와 모서리 통과, 열린 경로의 끝 정지와 되돌아옴, 세로 구간에서 상자에 걸림(간격 0.015)과 해제 후 재개, 톱날과 전기벽에 닿으면 사망 후 방 초기화(자식이 중복되지 않음), 스위치 전원 켜고 끄기(모든 구간 판정이 함께 꺼짐), 한 구간만 상자로 막힘(다른 구간 그대로), 기존 직선 톱날(가로, 세로)이 그대로 동작.
- 아직 없는 것: 비직각 꺾임의 모서리 그림, 점 추가/삭제 핸들(목록에서 한다), 경로 위 속도 변화.

## 3-7. 능력, 조건부 문, 새 게임 시작 (2026-11-23)

튜토리얼 구조(튜토리얼 1에 능력 획득 후 다시 와야 닿는 숨겨진 방, 튜토리얼 2에 허브로 가는 문과 챕터 1 클리어 뒤 열리는 동굴 문)를 만들 수 있게 한 시스템이다. 맵 제작은 사용자가 한다.
- **능력(`PlayerAbilities`, `Assets/01_Scripts/Entity/Player/`)**: 보유 여부는 `GameSession.Abilities`(세이브에 포함)이고, 얻으면 같은 ID의 플래그도 켜진다(그래서 문 조건에 `ability_gravity_flip`을 그대로 쓸 수 있다). ID는 `AbilityIds`(`Core`). `PlayerInput`이 플레이어에 컴포넌트를 붙여 주므로 프리팹은 고치지 않았다. 능력이 없으면 아무 일도 하지 않는다(기존 `Last/` 맵 그대로).
- **거꾸로 발바닥(Q)**: 중력 방향을 뒤집는다. `GravityManager.TryChangeDirectionManual`을 쓰므로 스위치가 방향을 잠그고 있으면 거부된다. **뒤집은 뒤 착지해야 다시 쓸 수 있다**(설계서 5.1). 입력은 `Platformer.inputactions`에 `Ability` 액션(Q)을 추가했다. **토글/홀드 결정(CLAUDE.md 7장)은 확정이 아니다**: 지금은 "누를 때마다 뒤집기(토글) + 착지 제한"이고 키도 임시다.
- **방 단위 허용(`RoomInfo.allowGravityFlip`)**: 방이 허용하지 않으면 능력을 쓸 수 없다(HUD 능력 줄이 회색이고, Q를 누르면 "이곳에서는 거꾸로 발바닥을 쓸 수 없다" 문구가 뜬다. 능력이 없으면 문구도 없다). 기본은 허용이고, 퍼즐 방은 끈다. **`RoomInfo`가 없는 기존 `Last/` 맵은 항상 금지**라서 능력을 얻고 1맵으로 돌아가도 기존 퍼즐이 깨지지 않는다. 그래서 튜토리얼 1, 2와 허브처럼 능력을 쓰게 할 `World/` 씬에는 `RoomInfo`를 꼭 둔다(`Area`는 BGM과 HUD 이름에 영향). 중력은 씬이 로드될 때마다 초기화되므로 뒤집힌 채 다른 방으로 넘어가지 않는다.
- **방 경계 안전장치(`RoomBoundsGuard`)**: `RoomInfo.guardRoomBounds`(기본 켜짐)이면 자동으로 붙는다. 플레이어가 카메라 경계(`CinemachineConfiner2D`의 Bounding Shape)에서 `margin`(3칸) 넘게 벗어나 `graceSeconds`(2초) 넘게 있으면 `PlayerDeath.Die()`로 입구 부활. 카메라 경계가 없는 방에서는 아무 일도 하지 않는다. **경계 밖에 숨겨진 방을 두면 부활해 버리므로** 숨겨진 방은 카메라 경계 안에 넣거나 `margin`을 키운다.
- **`AbilityBlockZone`**: 트리거 콜라이더 안에서는 능력을 쓸 수 없다(기존 퍼즐 방 보호용). 능력으로 뒤집힌 채 들어오면 갇히지 않도록 중력을 원래대로 돌린다.
- **`AbilityPickup`(프리팹 `Assets/04_Prefabs/Prefabs/Abilities/Ability/AbilityPickup_GravityFlip`)**: 닿으면 능력을 주고 영구히 사라진다(`PersistentId`로 기억. **씬 이름을 바꾸면 "먹음" 기록이 풀리므로 이름을 정한 뒤에 쓴다**). 그림은 거꾸로 된 발바닥 도트(`Tools/sprite_gen/make_ability_icon.py`). 메뉴 `Corgi/Setup Ability Pickup`.
- **화면 안내(`HudOverlay`)**: 위쪽에 잠깐 뜨는 문구(토스트)와 왼쪽 아래의 능력 줄(`[Q] 거꾸로 발바닥`, 쓸 수 없을 때 회색). 글꼴은 `GameplayHUD`의 글꼴을 따라간다.
- **조건부 문(`GatedDoor` 프리팹 + `DoorGate`)**: `RoomExit`의 Required Flag Id(예: `area_meadow_restored`, `ability_gravity_flip`)가 안 맞으면 닫힌 문(`ClearDoor` 그림), 맞으면 열린 문 그림이다. 닫힌 문에서 E를 누르면 문이 흔들리고 `RoomExit`의 Locked Message가 화면에 뜬다. 조건이 맞는 순간 문이 열린 그림으로 바뀐다. 메뉴 `Corgi/Setup Open Door`가 `OpenDoor`와 함께 만든다.
- **플래그**: `FlagIds.AreaMeadowRestored`(`area_meadow_restored`) = 챕터 1(초원) 클리어. 초원의 켜는 쪽은 `Meadow_Rift`의 `RiftPlug`(3-20장)다. 동굴, 분홍 산맥을 켜는 쪽은 아직 없다.
- **새 게임 시작**: `Synopsis`의 `IntroCutscene.nextSceneName`과 `GameProgressSave.FirstPlayableSceneName`을 `Meadow_Start`(튜토리얼 1)로 바꿨고, 새 게임을 누르면 `GameSession.Reset()`으로 이전 판의 플래그와 능력을 지운다. **씬 이름을 바꾸면 이 두 곳을 같이 바꾼다.** 이어하기는 아직 옛 스테이지 흐름이라 `World/` 씬을 이어서 시작하지 못한다(세이브 포인트 이어하기는 M2 이후).
- 디버그(`ExplorationDebugTools`): F7 능력 토글, F3 초원 클리어 플래그 토글, 인스펙터 `startWithGravityFlip`으로 능력을 가진 채 시작.
- 확인용 씬 `World/_Test/Test_Abilities`(빌드 설정 등록). 플레이로 확인함: 능력 없을 때 Q 무반응과 문 닫힘, 획득(토스트, 능력 줄, 능력 문이 열림, 초원 문은 그대로), Q로 뒤집기와 공중에서 두 번째 거부, 착지 후 되돌리기, 봉인 구역에서 사용 불가와 자동 복귀, 닫힌 문 상호작용(흔들림, 문구), 플래그로 문이 열리고 `Test_RoomA`로 이동, 방을 다시 열어도 획득 오브젝트가 사라진 채 문이 열려 있음, 실제 Q 키 입력(Input System 이벤트).
- 아직 없는 것: HUD 능력 아이콘, 획득 연출(멈춤, 반짝임, 소리)과 효과음, 새 게임 → 튜토리얼 1 전체 흐름(시놉시스를 끝까지 보고 도착하는 것)의 플레이 확인.

## 3-8. 프리팹 폴더 구조와 튜토리얼 맵 제작 체크리스트 (2026-11-23)

프리팹은 `Assets/04_Prefabs/Prefabs/` 아래 쓰임새별 폴더에 둔다(커밋 `797a217`, GUID 유지). 새 프리팹도 같은 분류로 넣는다.
- `Hazards`(장애물): `ElectricWall`, `RailSaw`(+`path/`), `FireBall`, `GravityCrusher`, `Rock`, `PowerSupply`(레이저, 거울), `simplexWall`
- `Abilities`: `Ability` / `Puzzle`(퍼즐 장치): `Switch`, `Cube`, `Belt`, `MovingBlock`, `platform`, `Teleport`
- `Doors`: `ClearDoor`(OpenDoor, GatedDoor 포함), `Key` / `World`: `SavePoint`, `Sign`, `Torch`, `MineralLight`, `Backgrounds` / `Characters`: `Player`, `NPC`, `PlayerStart`
- 그대로 둔 것: `GameInit`, `Synopsis`, `Tilemap`, `Guide.prefab`. 설정 도구(`Corgi/Setup ...`)의 경로는 새 위치로 바꿨다. 옛 `Last/` 맵 씬은 열어서 점검하지 않았다(GUID는 모두 유지).

**튜토리얼 1, 2, 허브 씬을 만들 때**
1. `World/` 아래에 두고 이름을 프로젝트 전체에서 겹치지 않게 한다. Build Settings에 등록한다.
2. 씬마다 `RoomInfo`를 둔다(없으면 능력 금지). 튜토리얼과 허브는 `Allow Gravity Flip` 켬, 퍼즐 방은 끔. `Area`는 BGM에 영향(`None`=메뉴 곡).
3. 능력으로 올라가는 숨겨진 방은 카메라 경계(`CinemachineConfiner2D`의 Bounding Shape) 안에 둔다. 밖이면 `RoomBoundsGuard`가 부활시킨다.
4. 문: `RoomExit`의 Target Scene과 도착 쪽 `RoomEntrance`(`from_{씬 이름}`)를 채운다. 능력을 얻고 튜토리얼 1로 돌아오려면 튜토리얼 2에서 1로 가는 문도 필요하다.
5. 튜토리얼 2의 동굴 문은 `GatedDoor`의 Required Flag Id에 `area_meadow_restored`. 켜는 쪽은 `Meadow_Rift`의 `RiftPlug`(3-20장)다.
6. 씬 이름을 바꾸면 `IntroCutscene.nextSceneName`(Synopsis)과 `GameProgressSave.FirstPlayableSceneName`을 같이 바꾼다. 능력 획득 오브젝트의 "먹음" 기록도 씬 이름이 키라서 이름을 확정한 뒤에 놓는다.

## 3-9. 하단 대화창 (쯔꾸르식 조사 코멘트) (2026-11-24, `Meadow_Start`에서 플레이 확인함: 조사 오브젝트, 잠긴 문, 못 누르는 구멍, 줄 넘김, Esc/Q/이동 차단, 닫은 뒤 복구)

못 여는 문, 아직 못 누르는 스위치, 조사 오브젝트에 E를 누르면 **게임이 멈추고** 화면 아래 네모난 창에 문구가 나온다.
- `DialogueBox`(`Assets/01_Scripts/UI/`): `HudOverlay`처럼 스스로 만들어지는 오버레이(sorting 450). `DialogueBox.Show(string[] lines, onClose, player)`, 열려 있는 동안 `DialogueBox.IsOpen`. 글자는 한 글자씩(unscaled), **E로 즉시 완성 → 다음 줄 → 닫기**. 열리면 시간을 멈추고(`GameTime.Freeze(this)`, 슬라임 20초 타이머도 같이 멈춤), `LockMovement(this)` + `AddForcedInteractable(this)`라서 새 키 바인딩이 없다. `GameManager.IsPaused`는 건드리지 않는다.
- 그림은 Ninja Adventure 팩(CC0)의 `DialogueBoxSimple`/`Arrow`를 `Assets/Resources/UI/DialogueBox.png`, `DialogueArrow.png`로 복사해 쓴다(테두리 6px 9-slice, PPU 20). 글꼴은 HUD와 같은 Galmuri(`HudOverlay.ResolveFont`). 메뉴 `Corgi/Setup Dialogue Box`가 임포트 설정과 프리팹을 맞춘다.
- **구조(문구는 한 컴포넌트, 막힘 판단은 인터페이스)** — 모두 `Assets/01_Scripts/Interaction/`
  - `InteractionDialogue`: 대화창에 띄울 문구를 들고 있는 컴포넌트. **상호작용 오브젝트(프리팹)에 붙인다.** `lines`(조사 문구), `blockedLines`(막혔을 때 문구). `IInteractable`이 아니라서 스위치처럼 이미 `IInteractable`인 오브젝트에 붙여도 `GetComponent<IInteractable>()`이 모호해지지 않는다.
  - `IInteractionGate`: 상호작용 가능 여부를 스스로 관리하는 대상이 `IInteractable`과 함께 구현한다. `CanInteract`, `OnInteractBlocked`(효과음, 문 흔들림 등 고유 반응), `BlockedFallbackLine`(InteractionDialogue가 없을 때 기본 문구). **`PlayerLogic.OnInputInteract` 한 곳**이 가장 가까운 대상이 `IInteractionGate`이고 막혀 있으면 `Interact` 대신 `OnInteractBlocked` + `InteractionDialogue.ShowBlocked`를 부른다. 그래서 대상 스크립트에는 대화창 호출 코드가 없다.
  - `ExamineObject`: 조사 전용 오브젝트용의 얇은 `IInteractable`. `RequireComponent`로 `InteractionDialogue`가 함께 붙고 E에서 그 `lines`를 띄운다. 프리팹 `World/ExamineSpot`(트리거 콜라이더, 레이어 Interactable). 기본 문구 "여기엔 아무것도 없다."
  - 새 상호작용 대상이 "막힐 수 있다"면 `IInteractionGate`만 구현하고 프리팹에 `InteractionDialogue`를 붙이면 된다. 지금 구현한 대상은 `SwitchLogic`(Floating의 `requiredFlagId` 미충족, 기본 "아직 아무 일도 일어나지 않는다."), `RoomExit`(Door 타입이 닫힘, 기본 `lockedMessage` → "굳게 닫혀 있다."). 가장자리 통로(`EdgeTrigger`)는 멈추면 안 되므로 기존 토스트 그대로.
- 대화 중 막는 입력: Esc(`GameManager.TogglePause` 한 곳), Q(`PlayerAbilities.OnInputAbility`), R(`PlayerInput.OnRestart`). 이동, 점프, 드롭, 당기기는 이동 잠금(`LockMovement`)이 막는다.
- 창 위치: 기본은 화면 아래. 코기가 화면 아래쪽(뷰포트 y < 0.42)에 있어 창에 가려질 것 같으면 **위쪽에 띄운다**(방 맨 아래에 서 있을 때 코기가 가려지는 것을 확인하고 추가). 위치 판정은 열릴 때 한 번.
- **예시 씬 `World/_Test/Test_Dialogue`**(빌드 설정 등록, 메인 체크아웃에만 있고 git에는 없음): 왼쪽에서 오른쪽으로 걸으며 E로 눌러 보는 7개 정거장. 1 조사 오브젝트(여러 줄), 2 기본 문구, 3 잠긴 문(`InteractionDialogue` 문구, F7로 열림), 4 잠긴 문(`lockedMessage`만, F3로 열림), 5 못 누르는 구멍(`InteractionDialogue` 문구, F6 합류 후 눌림), 6 못 누르는 구멍(기본 문구), 7 높은 발판 위 조사(코기가 위쪽이면 창이 아래로 뜸). 각 정거장 위의 라벨이 설명이다. `Test_Abilities`를 복제해 만들었다.
- 재시작 키는 Y에서 **R**로 바꿨다(`Platformer.inputactions`의 Restart 바인딩, 2026-11-24).
- 이름표는 3-17장에서 넣었다(`DialogueBox.Show`의 `speaker`).
- 아직 안 한 것: R 재시작 차단과 E의 실제 키 입력 확인, 얼굴/선택지, 저장 완료와 능력 획득 안내를 대화창으로 바꾸는 일.

## 3-10. 색 번짐: 슬라임의 기본 능력 (2026-11-24, 구현과 시험 씬 플레이 확인까지)

색을 "구멍 앞에서 20초 켜는 세계 상태"에서 **코기가 어디서나 쓰는 능력**으로 바꿨다. 한 번 누르면 켜져서 코기 주변 반경에 색이 파동처럼 번지고 그 안의 사물이 깨어난다.
- **수치는 3-36장에서 바뀌었다(2026-11-27):** 이 장의 반경 4.5와 0.35초, 가장자리 0.8칸, 일정한 속도는 당시 값이다. 지금은 판정 반경 4.9칸, 퍼짐 0.4초(감속 곡선), 줄어듦 0.25초(곡선), 가장자리 0.3칸이고 현재 값은 3-36장의 표가 기준이다.
- **발동(토글):** 슬라임 동료가 합류하면(`companion_slime_joined`) 쓴다(획득 오브젝트 없음). 한 번 누르면 켜지고 **게이지 소모형**이라 게이지가 다하면 저절로 꺼진다(`Corgi.Core`의 `BloomGauge`, 기본 3.5초 분량). 켜진 동안 다시 누르면 일찍 끈다. 꺼진 0.35초 뒤부터 6초에 걸쳐 충전되고(켜져 있는 동안은 안 참), 다시 켜려면 25% 이상이어야 한다. 처음에는 누르는 동안만 켜지는 홀드형이었으나 오래 눌러야 해서 불편해 토글로 바꿨다. 남은 양은 슬라임 빛(색 유지 원, `PlayerCompanionSlime.GlowScale`)의 크기와 능력 줄(`[F] 색 번짐 [||||....]`)로 보인다.
- **키는 임시로 F**(`Platformer.inputactions`의 `ColorBloom`). `Platformer.cs`는 에디터에서 다시 생성하기 전까지 손으로 같은 형태로 맞춰 두었으니, 메인에서 에셋을 다시 임포트한 뒤 diff가 크게 나지 않는지 본다.
- **색 상태:** `WorldColorStateManager`에 번짐 원 슬롯(`SetBloom`/`ClearBloom`, 셰이더 `_Bloom*`)과 **위치 기반 조회** `GetRestoreAmountAt(worldPos)`(번짐 원과 화면 전체 복원 중 큰 값)를 추가했다. 셰이더에 파동 가장자리 밝은 띠도 있다(`_BloomRing`). 코기 스프라이트 색도 번짐 안이면 돌아온다.
- **사물:** `ColorRestoredObject`가 위치 기반으로 바뀌었고 `ColorMode`(`ColorOnly`: 색이 닿아야 단단한 발판, `GrayOnly`: 회색일 때만 단단한 벽)가 생겼다. 사물의 중심 위치로만 판정하므로 긴 다리는 여러 개로 나눈다. 탐험형 방(`RoomInfo` 있음)에서는 번짐 반경 안의 상자도 밀 수 있다(`GravityObjectLogic`).
- **제한:** `RoomInfo.allowColorBloom`(기본 켬)이 꺼진 방, `AbilityBlockZone` 안, 사망 중에는 쓸 수 없다. `RoomInfo`가 없는 기존 맵(`Last/`)은 번짐이 금지라서 구멍 20초 복원이 그대로다. 위험물은 색과 무관하게 항상 작동한다.
- **구멍의 새 역할:** 능력의 발동 조건이 아니라 **챕터 최종 목표**(색이 빠져나가는 틈을 막으면 지역 전체가 파동으로 컬러가 되고 `area_*_restored`가 켜진다). 이 연출은 2차 작업이다.
- 파일: `Core/BloomGauge.cs`, `Entity/Player/PlayerColorBloom.cs`(`PlayerInput`이 붙임), `PlayerAbilities`, `RoomInfo`, `WorldColorStateManager`, `InnerWorldColorRestore.shader`, 테스트 `Tests/EditMode/BloomGaugeTests.cs`(Test Runner에서 `Corgi.Core.Tests` 36개 전부 통과: 기존 M1 24개 + 12개).
- **시험 씬 `World/_Test/Test_ColorBloom`**(`Test_ColorRestored` 복제, 빌드 설정 등록, `ExplorationDebugTools`로 슬라임 자동 합류): `ColorOnly` 발판 2개, `GrayOnly` 회색 벽(x=6), 상자(x=21), 세로 전기벽(x=25), 봉인 구역(x=1.25). F로 켜고 끈다.
- **플레이로 확인한 것:** F 키(Input System 이벤트)로 켜짐/꺼짐 토글, 반경이 0.35초에 0→4.5로 퍼지고 파동이 닿는 순간 `GrayOnly` 벽의 콜라이더가 꺼지고 `ColorOnly` 발판이 깨어남, 게이지가 3.5초에 걸쳐 줄어 0이면 자동으로 꺼지고 0.35초 뒤부터 6초에 걸쳐 참(켜진 동안은 안 참), 일찍 끄면 남은 양 유지, 꺼질 때 반경 수축 중 약 0.15초 더 밟을 수 있음(발판 위에 서 있다가 번짐이 끝나면 떨어짐), 코기 스프라이트 색과 슬라임 빛 크기 연동, 반경 밖 상자는 X 고정이고 반경 안 상자는 밀림, 번짐 중에도 전기벽에 닿으면 사망(사망 시 번짐 즉시 꺼짐), 봉인 구역 안에서 꺼지고 못 켬, `allowColorBloom` 끈 방과 `RoomInfo`가 없는 방에서 못 켜고 "이곳에서는 색 번짐을 쓸 수 없다" 안내, `RoomInfo` 없는 방에서 기존 Floating(구멍) 복원이 그대로(발판 단단, 벽 사라짐, 상자 이동, 끄면 원상복구). 스크린샷으로 파동 가장자리 띠가 보이는 것 확인.
- 아직 없는 것: 반경(지금 4.9)·파동 속도(지금 퍼짐 0.4초, 줄어듦 0.25초)·게이지(3.5초/6초)를 실제 맵에서 손으로 해 보며 맞추기, 컬러 그림이 있는 실제 초원 맵에서 회색→채색 연출 확인(시험 씬은 흰색, 회색, 검정 위주라 원 안쪽 색 변화가 잘 안 보임), 챕터 최종 구멍 연출, HUD 게이지 그림, 효과음, 실제 키보드로 한 번 눌러 보기(지금은 Input System 이벤트로만 확인).
- 알려진 한계: 사물의 중심 위치로만 판정(긴 다리는 여러 개로), 파동 반경의 감속 곡선은 3-36장에서 넣었다.
- 알려진 기존 문제(이번 범위 밖): `FloatingSwitch.prefab`의 `floatingDuration: 40`, `SwitchLogic.StartTimedFloating`의 락 카운트 누수 가능성. 둘 다 3-25장에서 처리했다(락 누수는 고침, 40초는 `Last/` 맵용 값이라 유지하기로 결정).

## 3-11. 색 번짐에 반응하는 사물 (2026-11-24, 구현과 시험 씬 `Test_ColorProps` 플레이 확인까지)

설계서 5.1의 "색 번짐에 반응하는 사물" 표가 목록이다. 이번에 추가한 것:
- 코드: `ColorWorld`(공용 위치 조회), `ColorCrystal`(색 수정, 번짐이 닿으면 `IPowerable`에 신호, Latch/Hold/신호 뒤집기, 차오르는 표시), `PoweredGate`(전원 문), `PoweredMover`(전원 이동 발판, 위에 탄 코기·상자를 함께 옮김), `ColorBouncePad`(꽃 점프대), `ColorLight`(색 조명). 컴파일 통과. 기존 `MovingBlock`, `Belt`는 `Last/` 맵이 쓰므로 건드리지 않았다.
- 그림: `Tools/sprite_gen/make_color_props.py`가 `Assets/02_Resources/Sprites/Props/ColorProps/`에 PNG 10장을 만든다(수정 켜짐/꺼짐, 문, 이동 발판, 점프대 2프레임, 등 켜짐/꺼짐, 발판, 회색 벽). 문의 홈과 발판의 룬이 수정과 같은 청록색이라 서로 연결된 것이 보인다.
- 설정 도구: 메뉴 `Corgi/Setup Color Props`가 임포트 설정과 프리팹 7개(`ColorPlatform`, `GrayWall`, `ColorCrystal`, `PoweredGate`, `PoweredMover`, `ColorBouncePad`, `ColorLamp`)를 `Assets/04_Prefabs/Prefabs/Puzzle/ColorProps/`에 만든다. 에디터 전용이라 컴파일 검사 스크립트가 보지 않는다(메인 에디터에서 실행해 확인했고 오류 없음).
- **시험 씬 `World/_Test/Test_ColorProps`**(`Test_ColorBloom` 복제, 빌드 설정 등록): 왼쪽에서 오른쪽으로 5개 구간. S1 Latch 수정이 쌓은 문 2개를 연다, S2 조명 2개와 쌓은 회색 벽, S3 Hold 수정(신호 뒤집기)이 전기벽을 끈다, S4 Hold 수정이 이동 발판을 움직인다, S5 꽃 점프대와 높은 발판. 객체 이름이 `S1_...`처럼 구간 번호로 시작한다.
- **플레이로 확인한 것:** 수정이 번짐을 0.4초 받아야 켜지고(차오르는 표시), Latch는 번짐이 끝나도 문이 열린 채, 문은 0.6초에 걸쳐 열리고 닫히는 문 아래에 코기가 있으면 닫기를 멈췄다가 비키면 닫음, 회색 벽 프리팹(쌓은 2개)이 번짐에 열렸다 닫힘, 조명이 서서히 켜지고 꺼짐, Hold 수정(`invertSignal`)이 번짐 동안 전기벽을 끄고 번짐이 끝나면 0.3초 뒤 다시 켜서 안에 서 있던 코기가 사망, 이동 발판이 Hold 수정이 켜진 동안만 5칸을 왕복하고 위에 탄 코기를 정확히 싣고 감(X 차이 일정), 점프대가 번짐이 닿아야 피어나고 밟을 때마다 속도 14로 튕김(정점이 발판 윗면보다 약 3.3칸 위)해서 오른쪽으로 이동하면 높이 3.4의 발판에 착지, 스크린샷으로 수정, 문, 벽, 조명이 번짐 안팎에서 달라지는 것 확인.
- **알아 둘 것(설계용 수치):** 코기의 일반 점프는 정점이 약 1.4칸이다(점프력 9, 중력 배율 3). 점프대는 약 3.3칸이라 "일반 점프로는 못 닿고 점프대로만 닿는 높이"를 만들 수 있다. 번짐 판정 반경은 4.9(3-36장, 사물의 중심이 이 선 안에 들어와야 한다), 수정이 켜지려면 0.4초가 필요하니 반경 가장자리에 수정을 두면 코기가 가까이 서 있어야 한다. 전기벽 구간은 수정이 반경 안에 있어야 벽이 꺼지므로 수정을 벽 가까이 두면 "번짐을 켠 채로 통과"하는 퍼즐이 된다.
- 쓰는 법: 수정의 `Targets`에 문, 이동 발판, 전기벽, 톱날 등을 끌어다 놓는다. 문과 이동 발판은 `Start Powered`를 끄고(수정이 시작 신호를 보낸다), 전기벽처럼 "수정이 켜지면 꺼져야" 하는 대상은 수정의 `Invert Signal`을 켠다. 수정의 Latch는 방을 나갈 때까지 유지, Hold는 번짐이 닿아 있는 동안만 켜진다.
- 아직 안 한 것: 점프대 튕김 높이(`bounceSpeed` 14)와 수정 시간(0.4초, 0.3초)을 실제 맵에서 손으로 맞추기, 효과음(수정, 문, 점프대), 번짐으로 자라나는 덩굴(Grow 표현), 번짐이 닿아야 보이는 숨은 수집 아이템, 긴 사물의 판정(지금은 중심 위치 하나로만 본다), 상자를 점프대나 이동 발판에 올리는 확인.

## 3-12. 튜토리얼 1 `Meadow_Start` 구성 (2026-11-24, 플레이로 확인함)

사용자가 만든 동굴 복도(타일맵, 표지판 3개, 횃불 4개)에 시스템을 채웠다. 새로 놓은 것은 모두 씬의 `TutorialRoom` 아래에 있다.
- **`RoomInfo`**: Area 초원, 이름 "초원 입구", 중력 반전 허용(없었기 때문에 능력이 금지였다).
- **대사 오브젝트(`ExamineSpot`, 전부 "별거 없다" 계열)**: 시작부 천장 구멍 아래(x=3, "천장에 구멍이 뚫려 있다. 너무 높아서 지금은 닿지 않는다."), 항아리(x=15.2), 돌무더기(x=23.5), 굳게 닫힌 문(x=28.5, 다크소울식 예고), 비밀 방 안(x=5.5, 임시 문구). 항아리, 돌무더기, 닫힌 문 그림은 `Tools/sprite_gen/make_tutorial_props.py`(출력 `Assets/02_Resources/Sprites/Props/TutorialProps/`)로 만들었다.
- **비밀 방**: 시작부 천장(x 2~4, y 4~6)에 폭 2칸 통로를 뚫고 그 위에 8×3칸 방(x 0~8, y 6~9)을 만들었다(타일맵 직접 수정). 평소 점프는 1.29칸이라 닿지 못하고, 능력(`ability_gravity_flip`)이 있으면 통로 아래에서 Q → 방 천장에 선다 → 옆으로 이동해 Q → 방 바닥에 선다 → 통로로 내려온다. 잠금은 물리적(능력이 있어야만 닿음)이라 플래그 조건이 따로 없다. 방 안과 통로 입구에 `Light2D`가 있다. **방 안에 보상은 아직 없다**(수집 요소가 정해지면 `FlagPickup`을 놓는다).
- **세이브 지점**(`SavePoint_Start`, x=46.5): `RoomEntrance`(`save_meadow_start`) + `RoomSavePoint`. E를 누르면 저장 로그가 찍힌다. 이 씬을 위한 전용 프리팹은 아직 없고 레거시 `savePoint.png` 그림을 썼다.
- **다음 방 문**(`Door_ToMeadowStart2`, x=50): 프리팹 `OpenDoor`, `RoomExit.targetScene = "Meadow_Start 2"`. 문 안의 `RoomEntrance` ID는 `from_Meadow_Start 2`(튜토리얼 2에서 돌아올 때 도착).
- **플레이로 확인한 것**: 능력 없이 점프 → 통로에 닿지 않음(상승 1.29칸), 능력 있음 → Q로 통로를 지나 방 천장에 서고 Q로 방 바닥에 착지, 대사 오브젝트 5개 모두 E로 열림, 줄 넘김, 닫은 뒤 시간과 이동 복구, 세이브 저장, 문 E로 `Meadow_Start 2` 로드. 경고/오류 없음(아래 1건만 예상된 경고).
- **점프 높이 보정**: 일반 점프의 최대 높이는 약 1.37칸이라 **1칸 단차까지만** 넘는다. 기존 지형에 넘지 못하는 곳이 있어서 타일 3개를 더했다: x=33(y=0)에 계단 1칸(평지→2칸 벽이 1칸씩 둘로 나뉨), 구덩이 양쪽 안쪽 x=17, x=21(y=-2)에 1칸 계단(발판 윗면에서 바닥까지 1.36칸이라 아슬아슬했음). 키 입력 봇으로 시작→문 방향과 문→시작 방향 전 구간을 통과했다. **지형을 새로 만들 때는 단차를 1칸 이하로** 맞춘다(건너는 틈의 최대 폭은 아직 재지 않았다).
- **`Meadow_Start 2`**: 구성했다(3-13장).
- **씬 이름에 공백**(`Meadow_Start 2`): 입구 ID가 `from_Meadow_Start 2`가 되어 불편하다. 나중에 공백 없는 이름으로 바꾸길 권한다(바꾸면 문의 `targetScene`, 입구 ID, 빌드 설정을 같이 바꾼다).
- 아직 안 한 것: 비밀 방 보상, 위험물(전기벽, 톱날)을 튜토리얼 1에 넣을지(지금은 튜토리얼 2로 미룸), 비밀 방 안에서 나오는 길 안내 표지판, 이 씬 전용 세이브 지점 프리팹.

## 3-13. 튜토리얼 2 `Meadow_Start 2` 구성 (2026-11-24, 플레이로 확인함)

튜토리얼 1에서 문으로 들어와 허브(와 나중에 챕터 2)로 나가는 통로 방. 씬은 `Init`, 카메라, 타일맵 등이 갖춰진 템플릿 상태였고 지형 타일만 없었다. 지형을 새로 만들었다(바닥 단차는 모두 1칸 이하).
- 길: 왼쪽 도착 문(x=-2) → 평지 → 1칸 오름(x=9) → 표지판 "전기벽 위험 스위치 E"(x=21) → **터널**(x 24~35, 높이 3칸) 안에 `PowerSwitch`(x=26)와 세로 `ElectricBarrier`(x=30) → 홀(x 36~52)에서 계단 두 번 → 문 두 개.
- **위험물 학습**: 스위치가 켜진 채로 전기벽에 들어가면 죽고 방 입구에서 부활한다. 스위치를 E로 끄면 통과할 수 있다. 확인함.
- **문 3개** (`TutorialRoom` 아래)
  - `Door_ToMeadowStart`(x=-2, `OpenDoor`): `Meadow_Start`로 돌아간다. 이 문의 `Entrance`는 `from_Meadow_Start`(튜토리얼 1의 문이 도착하는 곳)이다. 튜토리얼 1의 문에서 이 방으로, 이 문에서 튜토리얼 1로 왕복해서 도착 위치를 확인함(튜토리얼 1 쪽 (50, 3.62), 튜토리얼 2 쪽 (-2, 0.62)).
  - `Door_ToHub`(x=50, `OpenDoor`): `Hub_Village`로 간다(도착 입구 `from_Hub_Village`).
  - `Door_ToCave_Locked`(x=40, `GatedDoor`): `FlagIds.AreaMeadowRestored`(초원 클리어)가 켜질 때까지 닫혀 있다. E를 누르면 대화창 "초원의 색이 돌아오기 전에는 열리지 않는다."가 뜬다. 플래그를 켜면 대화창 없이 이동을 시도한다. 대상 `Cave_C01`(도착 입구 `from_Cave_C01`).
- **문 너머의 씬**: `Hub_Village`(3-14장)와 동굴 쪽 임시 방 `Cave_C01`(3-15장)이 생겨서 두 문 모두 이동한다. `Cave_C01`의 도착 입구는 `from_Meadow_Start 2`이고, 돌아오면 이 방의 `from_Cave_C01` 입구(동굴 문 앞)로 온다.
- `RoomInfo`: 초원, "초원 통로", 중력 반전 허용. 템플릿에 있던 옛 `ClearDoor`, 구멍(`Inverted Floating Switch`), `platform3`는 지웠다(튜토리얼에는 구멍이 없다는 규칙).
- **대사 오브젝트(`ExamineSpot`, 별거 없음) 4개**: 돌무더기(x=6.5), 나무 상자(x=14.5), 깨진 항아리(x=34.5, 터널 끝), 허브 문 옆 돌무더기(x=46.5, "문 너머에서 희미하게 사람 소리가 들린다."). 상자 그림(`crate.png`)은 `make_tutorial_props.py`에 추가했다. E로 열리고 닫히는 것과 화면 배치를 확인함.
- **세이브 지점**(`SavePoint_Tunnel`, x=19, 전기벽 터널 앞): `RoomEntrance`(`save_meadow_start2`) + `RoomSavePoint`. E로 저장되는 로그를 확인함(`Saved at Meadow_Start 2/save_meadow_start2`).
- 아직 안 한 것: 이 방 전용 그림(지형은 튜토리얼 1과 같은 타일), 허브 연결 연출, 세이브 지점 전용 프리팹(두 방 모두 레거시 `savePoint.png`를 직접 조립).

## 3-14. 허브 `Hub_Village` 구성 (2026-11-24, 플레이로 확인함)

세로로 긴 한 방이다. 다크소울 3의 불의 계승 제사장(화톳불 곁에서 쉬는 곳)과 동굴이야기의 마을을 모티브로, **가운데 거대한 나무(탑)를 가지 발판으로 타고 올라가는** 구조다. 씬은 `World/00_Hub/Hub_Village`(빌드 설정 등록, `Template` 복제)이고 모든 오브젝트는 `HubRoom` 아래에 있다.
- **크기와 층**: 안쪽 x −18~18, y 0~38. 가운데에 줄기(배경 그림, x −3~3)가 천장까지 서 있고, 층이 셋이다. ① 마을(바닥 y=0) ② 중턱 광장(바닥 윗면 y=10) ③ 꼭대기(바닥 윗면 y=26).
- **오르는 법**: 층 사이는 일방향 가지 발판(`platform3` 프리팹, 폭 3칸)을 **1칸씩 번갈아 위로** 밟고 오른다(점프 최대 1.37칸이라 발판 간격은 모두 1칸). 마을 → 광장은 가운데 양옆의 사다리 둘(왼쪽 x −10~−4, 오른쪽 x 4~10)이 광장 바닥의 구멍으로 이어지고, 광장 → 꼭대기는 줄기 안의 중앙 사다리(x −3~3)가 꼭대기 바닥의 구멍으로 이어진다. 아래로는 가지에서 드롭(S)하거나 걸어서 떨어진다.
- **마을(y=0)**: 가운데에 튜토리얼 2에서 오는 문 `Door_ToMeadowStart2`(도착 입구 `from_Meadow_Start 2`), 곁에 화톳불 세이브 포인트(`save_hub_village`)와 로브를 쓴 "불의 지기"(조사 대사), 양옆에 오두막 둘(조사 대사), 표지판 둘("동굴로 가는 문은 처음 온 통로에 있다", "가운데 큰 나무를 오르면 왼쪽 초원 / 오른쪽 분홍 산맥").
- **중턱 광장(y=10)**: 왼쪽 날개(x −18~−10)에 **초원(챕터 1) 문** `Door_ToChapter1`(→ `Meadow_C01`, 도착 입구 `from_Meadow_C01`), 오른쪽 날개에 **분홍 산맥(챕터 3) 문** `Door_ToChapter3`(`GatedDoor`, `area_cave_restored`가 있어야 열림, → `PinkMountain_C01`, 입구 `from_PinkMountain_C01`). 가운데 바닥에 세이브 포인트(`save_hub_plaza`)와 **인장 석비**.
- **꼭대기 봉인**: 중앙 사다리의 첫 가지 4개는 `FlagGate`(`Seal`) 뒤에 있다. 초원·동굴·분홍 산맥 클리어 플래그(`area_meadow_restored`, `area_cave_restored`, `area_pinkmountain_restored`)가 **셋 다** 켜져야 가지가 자란다. 닫혀 있는 동안은 반투명 윤곽만 보이고, 석비 홈 세 개에 지역별 보석(초록, 파랑, 분홍)이 플래그가 켜질 때마다 하나씩 켜진다. 석비를 조사하면 안내 대사가 나온다.
- **꼭대기(y=26)**: 바닥 가운데 구멍으로 올라온다. 오른쪽에 `Door_ToFinal`(→ `Final_C01`, 입구 `from_Final_C01`), 왼쪽에 세이브 포인트(`save_hub_summit`).
- **배경**: 프리팹 `World/Backgrounds/RetroForestBackground`(숲 4겹, 하늘 + 덤불)를 방 전체(y −2~38)에 맞춰 놓았다. 처음 놓았던 동굴 배경(`CaveBackground`)은 너무 어두워서 뺐다. 인스턴스에서만 바꾼 것: ① 4겹의 `MeshRenderer` 정렬 순서를 −10으로(기본 0이면 줄기와 석비 그림 위에 덮인다) ② 프로젝트에 없는 스크롤 스크립트(원본 팩의 `HorizontalSpeed`)가 깨진 컴포넌트로 남아 있어 인스턴스에서 제거했다. 그래서 숲은 **움직이지 않는다**(프리팹 원본은 건드리지 않았다. 시놉시스 씬이 같은 프리팹을 쓴다). 숲 재질이 라이팅을 받지 않는 `Unlit/Transparent`라서 방이 환하다. 암반 벽과 층 바닥은 그대로 어둡다.
- **`RoomInfo`**: 허브, 이름 "원더랜드 마을", **중력 반전 금지**. 반전하면 위로 "떨어져" 꼭대기 바닥을 우회해 봉인을 건너뛸 수 있어서다. 색 번짐은 허용(기본).
- **새 코드**: `FlagGate`(`Assets/01_Scripts/Room/`, 플래그 여러 개를 요구하는 봉인. 닫힘/열림 그림, 플래그별 표시등), `FlagIds.AreaCaveRestored`, `FlagIds.AreaPinkMountainRestored`. 프리팹 `World/SavePoint/RoomSavePoint`(세이브 포인트: 그림 + `RoomEntrance` + `RoomSavePoint`, Entrance Id만 채운다. 튜토리얼 1, 2의 세이브 지점은 손으로 조립한 것이라 아직 이 프리팹으로 바꾸지 않았다). 도트 `Assets/02_Resources/Sprites/Props/HubProps/`(줄기 타일, 오두막 2, 불의 지기, 석비, 보석 3. 생성기 `Tools/sprite_gen/make_hub_props.py`).
- **플레이로 확인한 것(키 입력 봇)**: 마을 → 왼쪽 사다리 → 광장 왼쪽 날개 전 구간 통과, 오른쪽 사다리 → 광장 가운데 통과, 봉인 닫힘(가지 없음, 윤곽 보임, 석비 보석 없음, 광장에서 점프해도 첫 가지에 못 닿음), 플래그 2개만(보석 2개 켜짐, 계속 닫힘), 3개(가지 자람, 윤곽 사라짐, 보석 3개), 중앙 사다리 14칸을 따라 꼭대기 도착, 꼭대기 바닥의 구멍을 가로질러 오른쪽 바닥까지. 초원 문, 분홍 산맥 문(잠김 대사창 → 플래그 후 이동 시도), 꼭대기 문은 E로 이동을 시도하고(대상 씬이 없어서 `not in the build settings` 오류만 남음), 세이브 포인트 3곳 저장 로그, 석비 대사창, 튜토리얼 2 ↔ 허브 왕복(도착 위치 허브 (0, 0.62), 튜토리얼 2 (50, 3.62)).
- **알아 둘 것**: ① `Meadow_C01`, `PinkMountain_C01`, `Final_C01`은 지금 **임시 방**이다(3-15장). 진짜 방을 만들 때 도착 입구 `from_Hub_Village`와 돌아가는 문(허브 입구 `from_Meadow_C01` 등)을 그대로 둔다. ② 챕터 3 문의 조건(`area_cave_restored`)은 내가 정한 값이다(동굴 클리어 뒤에 분홍 산맥). 바꾸려면 `Door_ToChapter3`의 `RoomExit.requiredFlagId`. ③ 동굴(챕터 2)은 허브가 아니라 튜토리얼 2의 문(`Cave_C01`)으로 간다. 이 때문에 설계서 6.1의 "허브 동쪽 동굴 / 서쪽 분홍 산맥" 배치와 다르다. ④ NPC 대사는 전부 임시 문구다(허브 NPC 구성은 6장의 열린 결정). ⑤ 사다리를 한 번 오르는 데 광장까지 약 9초, 꼭대기까지 약 14초 더 걸려서 **챕터를 다녀올 때마다 반복하면 번거롭다**. 설계서의 텔레포터(허브 ↔ 지역 입구)를 넣으면 해소된다.
- 아직 안 한 것: 허브 NPC(M3), 꼭대기의 하늘 연출과 봉인이 풀리는 순간의 연출(지금은 다음에 허브에 들어올 때 이미 열려 있는 상태로 보임, 열리는 순간 가지가 한 번 부푼다), 허브용 BGM, 텔레포터.

## 3-15. 문 너머의 임시 방 4개 (2026-11-24, 플레이로 왕복 확인함)

허브와 튜토리얼 2의 문이 가리키는 씬이 없어서 문이 오류 로그만 남기던 것을, 진짜 방을 만들기 전까지 **임시 방**으로 메웠다. 방마다 `Template` 복제, 가로 28 x 세로 14칸의 빈 방, 돌아가는 문(`OpenDoor`) 하나, 표지판("(임시 방) 아직 만들어지지 않았다"), 횃불 둘, `RoomInfo`가 있다. 배경은 지역별 기존 프리팹이다(초원 `RetroForestBackground`, 동굴 `CaveBackground`, 분홍 산맥 `RetroMountainsBackground`, 최종 `RetroCloudsBackground`).

| 씬 | 폴더 | 들어오는 문 | 도착 입구 ID | 돌아가는 문의 대상 |
|---|---|---|---|---|
| `Meadow_C01` (**3-18장에서 긴 회랑으로 교체**) | `01_Meadow` | 허브 중턱 왼쪽 `Door_ToChapter1` | `from_Hub_Village` | `Hub_Village`(허브 `from_Meadow_C01`) |
| `Cave_C01` (**3-29장에서 야영지로 교체**) | `02_Cave` | 튜토리얼 2의 `Door_ToCave_Locked` | `from_Meadow_Start 2` | `Meadow_Start 2`(`from_Cave_C01`) |
| `PinkMountain_C01` | `03_PinkMountain` | 허브 중턱 오른쪽 `Door_ToChapter3` | `from_Hub_Village` | `Hub_Village`(허브 `from_PinkMountain_C01`) |
| `Final_C01` | `04_Final` | 허브 꼭대기 `Door_ToFinal` | `from_Hub_Village` | `Hub_Village`(허브 `from_Final_C01`) |

- 방은 문 하나가 도착 입구(`Entrance`)와 돌아가는 출구를 겸한다. 도착 위치는 (−10, 0.6). 모두 빌드 설정에 등록했다.
- **플레이로 확인한 것**: 허브 ↔ `Meadow_C01`, `PinkMountain_C01`(동굴 플래그를 켠 뒤), `Final_C01` 왕복, 튜토리얼 2 ↔ `Cave_C01` 왕복(초원 플래그가 꺼져 있을 때는 잠김 대사창, 켜면 이동). 도착 위치와 `RoomInfo` 방 이름이 맞다.
- **알려진 경고**: 숲, 산맥 배경 프리팹에 프로젝트에 없는 스크롤 스크립트가 깨진 채 붙어 있어서(3-14장), 이 배경을 쓰는 씬(허브, `Meadow_C01`, `PinkMountain_C01`, 시놉시스)을 불러올 때마다 "The referenced script on this Behaviour is missing!" 경고가 뜬다. 인스턴스에서 컴포넌트를 지워도 프리팹 원본을 읽을 때 경고가 나서 안 없어진다. 없애려면 프리팹 원본에서 깨진 컴포넌트를 지운다(시놉시스도 같은 프리팹을 쓴다).
- 이 방들은 **임시**다. 챕터 클리어 플래그(`area_*_restored`)를 켜는 장치가 없어서, 지금은 허브 봉인과 챕터 3 문, 동굴 문을 플레이로 열려면 플래그를 직접 켜야 한다(디버그 도구 F3은 초원 플래그만). 진짜 방으로 바꿀 때 지운다.

## 3-16. 허브의 슬라임 합류 연출 (2026-11-24, 플레이로 확인함)

튜토리얼에는 없던 슬라임이 허브에서 처음 동료가 되는 장면이다. 허브 마을(문 왼쪽 x=−4.2)에 파란 **슬라임 공**(`HubRoom/Village/Slime_Meeting`)이 통통 튀고 있다.
- **순서**: 가까이서 E → 만남 대사창 4줄(E로 넘김) → 슬라임이 코기 어깨로 호를 그리며 날아가 올라탐(0.8초, 이 동안 코기는 못 움직임) → 어깨에 닿는 순간 `companion_slime_joined`가 켜짐(어깨 위 `PlayerCompanionSlime`이 그 자리에 나타나고 색 번짐 능력이 생김, 능력 줄 `[F] 색 번짐`이 보임) → 화면 위 알림 "슬라임이 동료가 되었다" → 안내 대사창 2줄 → 슬라임 공이 사라짐.
- **코드**: `SlimeMeeting`(`Assets/01_Scripts/Interaction/`, `IInteractable`). 문구(`meetLines`, `joinedLines`, `joinedToast`)와 움직임 수치(통통 튀는 높이/주기, 날아가는 시간/호 높이)를 인스펙터에서 바꾼다. 슬라임 그림은 동료와 같은 프레임(idle 6장, fly 2장)이다. `PlayerCompanionSlime.ShoulderPosition`(어깨의 월드 좌표)을 새로 열었다. 새 입력 키는 없다.
- **이미 합류한 뒤**: 플래그가 켜져 있으면 슬라임 공이 처음부터 숨는다(방을 다시 열거나 저장을 불러와도). 플래그는 세이브 포인트에서 저장되는 `GameSession` 값이라, **저장하기 전에 끄면 다시 만나게 된다**.
- **플레이로 확인한 것**: E → 대사 4줄 → 날아감 → 플래그와 능력(`ability_color_bloom`) 켜짐, 어깨 위 슬라임 표시, 안내 대사창, 닫은 뒤 이동 복구(D 입력으로 이동), F로 번짐 켜짐, 허브 → 튜토리얼 2 → 허브 왕복 뒤에도 슬라임 공은 없고 어깨 슬라임은 그대로(튜토리얼 2에서도 보임).
- **문구는 임시**다(허브 NPC 구성이 정해지면 바꾼다). 대사에 키 이름을 적지 않고 능력 줄을 가리킨다(F는 임시 키).
- 아직 안 한 것: 효과음, 날아가기 전에 슬라임이 코기 쪽으로 다가오는 연출, 합류 때 첫 색 번짐을 보여 주는 장면, 디버그 도구(F6)로 합류를 끌 때 슬라임 공이 다시 나타나지 않는 점(씬을 다시 열어야 함).

## 3-17. 허브 NPC: 챕터 주민 3명과 불의 지기 (2026-11-24, 플레이로 확인함)

결정(4장, 설계서 6.5장)대로 코기의 장난감 주민이 챕터 클리어마다 한 명씩 돌아온다. 새로 만든 것은 대화창 이름표, 조건부 대사 컴포넌트, 주민 도트 3종과 손전등 집이다.
- **대화창 이름표**: `DialogueBox.Show(lines, onClose, player, speaker)`에 `speaker`를 추가했다(기본 null = 이름표 없음, 기존 호출은 그대로). 이름표는 창과 같은 그림이고, 창이 아래에 있으면 윗변에, 위에 있으면(코기가 화면 아래쪽일 때) 아랫변에 붙는다.
- **`NpcDialogue`**(`Assets/01_Scripts/Interaction/`, `IInteractable`): 이름(`speakerName`)과 대사 묶음 목록(`stages`)을 들고 있다. 묶음마다 `requiresFlags`(전부 켜져 있어야 함), `forbidsFlags`(하나라도 켜져 있으면 안 됨), `lines`, `setFlagAfter`(대화창이 닫힌 뒤 켤 플래그)가 있고, **위에서부터 처음 맞는 묶음**을 쓴다. 코기 쪽을 보고 살짝 통통 튀는 연출은 옵션이다. 불의 지기는 `facePlayer`와 `bobHeight`를 꺼 두었다.
- **주민이 나타나는 시점**: 기존 `FlagGate`를 재사용한다. 챕터 플래그가 켜지면 거처의 닫힌 모습(조사 대사만 있는 오두막, 꺼진 가로등)이 꺼지고 주민이 켜진다.
- **대사 흐름(주민마다)**: 처음 말을 걸면 "돌아왔구나" 인사(`npc_{이름}_greeted`가 켜짐) → 다음에 힌트(`npc_{이름}_hint_given`) → 그 뒤로는 반복 대사. 플래그 ID는 `FlagIds`에 있다(`NpcBearGreeted` 등 6개).

| 주민 | 나타나는 조건 | 위치 | 힌트 |
|---|---|---|---|
| **곰돌이**(이름표 "곰돌이") | `area_meadow_restored` | 왼쪽 오두막 옆(x=−11.4) | 튜토리얼 1 천장 구멍은 거꾸로 발바닥으로 오른다 |
| **손전등** | `area_cave_restored` | 도착 문 왼쪽 가로등 집(x=−2.6, 주민은 x=−3.7). 돌아오면 가로등이 켜지고 빛이 생김 | 색이 닿아야 열리는 벽이 있다 |
| **분홍 담요** | `area_pinkmountain_restored` | 오른쪽 오두막 옆(x=11.4) | 세 곳의 색이 모이면 큰 나무 위 가지가 자란다 |

- **불의 지기**(이름표 "불의 지기", 화톳불 오른쪽 x=4.5): 진행도별 대사. 주민 3명(분홍 산맥 클리어) → 2명(동굴) → 1명(초원) → 슬라임 합류 후 → 처음 순으로 위에서부터 맞는 것을 쓴다. 챕터가 초원 → 동굴 → 분홍 산맥 순으로 잠겨 있다는 가정(챕터 3 문이 동굴 클리어를 요구)이라, 이 순서를 바꾸면 불의 지기 묶음도 같이 고친다.
- **도트**: `bear.png`, `flashlight.png`, `blanket.png`(16x16), `lamp_off.png`, `lamp_on.png`(24x40). 생성기 `Tools/sprite_gen/make_hub_props.py`(`HubProps/`).
- **씬 정리**: 모든 주민은 `HubRoom/Residents` 아래에 있다. 손전등 집 자리를 만들려고 "동굴로 가는 문은 처음 온 통로에 있다" 표지판을 문 바로 옆(x=−1.2)으로 옮겼다. 기존 `Examine_Keeper`(조사 오브젝트)는 `Keeper`(NPC)로 바꿨다.
- **플레이로 확인한 것**: 플래그가 없을 때 주민 3명이 꺼져 있고 오두막이 닫힌 상태, 초원 플래그 → 곰돌이가 나타나고 오두막 조사 대사가 사라짐, 곰돌이 3번 대화(인사 → 힌트 → 반복, 플래그가 차례로 켜짐), 불의 지기 대사가 "주민 1명"으로 바뀜, 동굴 + 분홍 산맥 플래그 → 손전등(가로등 점등)과 분홍 담요 등장, 손전등, 분홍 담요도 각각 3번 대화가 같은 순서로 진행, 불의 지기가 "주민 3명" 대사, 이름표가 창 위/아래에 붙는 것을 화면으로 확인.
- **알아 둘 것**: ① 불의 지기(x=4.5)와 화톳불(x=3.0)이 가까워서 **화톳불 쪽에 서서 E를 누르면 저장**, 불의 지기 쪽(오른쪽)에 서면 대화가 된다(E는 가장 가까운 대상). ② 손전등 자리(x=−3.7)는 슬라임 공(x=−4.2)과 겹치지만, 슬라임은 동굴을 깨기 훨씬 전에 합류해 사라진다. ③ 대사는 모두 초안이다(설계서 6.5장의 문구 그대로).
- 아직 안 한 것: 대사 문구 확정, 주민 효과음, 주민이 처음 돌아왔을 때의 도착 연출(안 만들기로 함), 사다리 위쪽(광장, 꼭대기)의 NPC 배치.

## 3-18. 초원 본 방: 긴 회랑 `Meadow_C01` (2026-11-24, 구간별 키 입력 봇으로 확인함)

동굴이야기 알의 방(긴 복도의 아래 길은 위험, 위 길이 정답)을 모티브로 한 가로로 아주 긴 방이다. 임시 방이던 `Meadow_C01`을 이 방으로 **교체**했다(허브 초원 문의 도착 입구 `from_Hub_Village` 그대로, 방 이름 "초원 회랑").
- **크기**: 안쪽 x 0~226, y 0~16(카메라 경계 226 x 16). 초원 숲 배경. 왼쪽 끝에 허브로 가는 문(x=4), 오른쪽 끝(x=221)에 초원 끝 방 `Meadow_Ability`로 가는 문(도착 입구 `from_Meadow_Ability`). 처음에는 이 자리에 빈 임시 방 `Meadow_C02`를 만들어 연결했으나 3-19장에서 `Meadow_Ability`로 바꾸고 `Meadow_C02`는 지웠다.
- **아래 길(톱날 지대)**: 바닥(y=0) 위 높이 3칸의 길에 `RailSaw_Meadow` 56개를 4칸 간격으로 깔았다(레일 길이 3, 속도 2.2, 정지 0.25초, 위상을 번갈아 0/0.5로 어긋나게). 톱날 중심 높이가 1.0이라 **바닥으로 지나가면 몸이 걸리고, 점프(최대 1.37칸)로 넘을 수도 없다**. 톱날이 각 칸을 오가며 훑어서 레인 안 어디에 서 있어도 결국 닿는다(떨어지면 갇히지 않고 죽는다. 구덩이에서 떨어지면 0.4초 만에 사망을 확인함). **ㅁ자 레일은 쓰지 않았다**: 닫힌 경로 톱날은 시뮬레이션에서 코기가 건널 수 있는 틈이 생겼다(2~4개를 엇갈려 놓아도 이상적인 조작으로 건넘). 짧은 가로 레일은 코기가 톱날을 지나치려면 같은 칸에서 겹쳐야 해서 확실히 못 건넌다. 시뮬레이션 스크립트는 남기지 않았다.
- **위 길(퍼즐 7구간)**: 공중에 뜬 섬(윗면 y=6)들이 구덩이로 끊겨 있고, 구덩이 아래가 톱날 지대다. 섬은 `Puzzle/ColorProps` 프리팹으로 이어 건넌다. 구간마다 번짐으로 켜는 사물을 하나씩 소개한다.

| 구간 | 위치(x) | 내용 |
|---|---|---|
| S1 | 16~25 | 구덩이 9칸 위에 회색 `ColorPlatform` 둘. 번짐을 켠 채로 건넌다 |
| S2 | 58 | 닫힌 `PoweredGate`와 문 너머의 Latch `ColorCrystal`. 번짐으로 수정을 켜면 문이 열린다 |
| S3 | 84, 89~95 | `GrayWall`(색이 닿으면 사라지는 벽) 뒤에 구덩이와 발판 하나. 한 번의 번짐으로 벽과 구덩이를 모두 지난다 |
| S4 | 113~128 | `PoweredMover`(11칸 왕복) 위에 Hold 수정이 붙어 있다. 번짐이 켜져 있는 동안만 움직여서 번짐이 켜진 채 올라타 건넌다 |
| S5 | 140~165 | `ColorBouncePad`(꽃)로 높은 발판(윗면 y=9)에 올라 구덩이를 건너고, 문 앞의 수정(x=163.5, 3-55장에서 높은 발판 위에서 옮김)을 번짐으로 켠 채 문을 지난다 |
| S6 | 190 | 세로 `ElectricBarrier`(빔 y 6~9)와 신호를 뒤집은 Hold 수정. 번짐을 켠 채 통과한다 |
| S7 | 197~213 | `GrayWall` → Latch 수정 → 문(번짐 한 번), 쉬었다가 두 번째 번짐으로 마지막 구덩이의 발판 둘을 건너 출구로 |

- **체크포인트**: 새 컴포넌트 `RoomCheckpoint`(`Assets/01_Scripts/Room/`)를 `RoomSavePoint` 프리팹에 붙여 8곳(x=30, 68, 100, 131, 170, 193.5, 203.5, 218)에 놓았다. 닿으면 이 방의 "마지막 입구"가 그 자리로 바뀌어 죽으면 방 처음이 아니라 그 자리에서 다시 시작한다(디스크 저장은 E를 눌러야 한다). 입구 ID는 `save_meadow_c01_a`~`h`다. 방의 부활 방식은 기본(`Entrance`)이다.
- **표지판**: 구간마다 힌트 표지판(`Sign_S1`~`S6`)이 있다.
- **플레이로 확인한 것**: 구간별 봇이 번짐 키(F)와 달리기, 점프로 S1~S7을 끝까지 통과(S1은 1회 실패 후 재시도 통과), 게이지는 구간 끝에 0~0.2 남음(S3, S6가 빠듯함: 번짐을 켜는 위치를 벽 2~3칸 앞으로 잡아야 한다), 아래 길 사망, 체크포인트 접촉 후 사망하면 그 체크포인트에서 부활, 출구 → 다음 방(당시 임시 방) → 돌아오면 출구 앞, 입구 문 → 허브 → 허브의 초원 문 → 입구 앞.
- **알아 둘 것**: ① 점프대(꽃)는 **위에 점프로 올라서야** 튕긴다(옆으로 걸어 들이받으면 막힌다). ② 번짐은 슬라임 합류(`companion_slime_joined`)가 있어야 쓴다(허브에서 합류하므로 정상 흐름에서는 항상 있다). ③ 챕터 끝의 심상의 틈 방(`Meadow_Rift`, 3-20장)에서 `area_meadow_restored`를 켠다(그 뒤로 이 방도 영구 컬러가 된다. 사물은 여전히 번짐으로 깨운다). ④ 이 방은 후반 구간으로 갈수록 번짐을 켜는 시점에 여유가 적다. 실제 손으로 해 보며 게이지와 거리를 조정해야 한다. ⑤ 톱날 56개는 방에 들어올 때마다 레일 그림을 만들어서 로드가 약간 느릴 수 있다(문제는 확인하지 못함).
- 아직 안 한 것: 실제 키보드로 직접 해 보기, 구간별 난이도 조정, 대사 오브젝트와 연출(색이 퍼지는 장면 등), 이 방 전용 BGM, 다음 방들은 3-19, 3-20장에 있다.

## 3-19. 초원 끝 방: 중력 반전 획득 방 `Meadow_Ability` (2026-11-24, 키 입력 봇으로 확인함)

설계서의 "능력 획득 방"이다. 긴 회랑 `Meadow_C01`의 출구가 이 방으로 이어지고, 이 방의 출구는 심상의 틈 방 `Meadow_Rift`(3-20장)로 이어진다. **능력 획득만** 다루고 챕터 클리어(틈 막기, `area_meadow_restored`)는 `Meadow_Rift`가 맡는다.
- **흐름**: 종합 시험(번짐 퍼즐 3구간) → 획득 → **중력 반전으로만 닿는 천장의 출구**("얻고 바로 쓴다").
- **크기**: 안쪽 x 0~100, y 0~26(카메라 경계 100 x 27). 초원 숲 배경. 왼쪽 문(x=4)이 `Meadow_C01`로(도착 입구 `from_Meadow_C01`).
- **E1 색 계단**: 땅 → 회색 발판 → 단 → 회색 발판 → 단 → 회색 발판 → 높은 단(윗면 y=6). 발판이 하나씩이라 구간마다 번짐을 한 번씩 켠다(구간당 약 1.5초 소모, 게이지 40~50%). 쉬는 단은 체크포인트(x=26.5)가 있다.
- **E2 승강 발판**: 단 위의 Latch 수정을 켜면 세로 `PoweredMover`(6칸)가 계속 오르내린다. 타고 올라가 윗단(윗면 y=12)으로 건넌다.
- **E3 톱날 터널**: 높이 3칸, 길이 7칸의 터널을 `RailSaw` 하나가 막고 있다(중심 높이 1.0이라 지나갈 수도 넘을 수도 없다). 터널 천장 한가운데 매달린 Hold 수정(신호 뒤집음)을 번짐으로 켜면 톱날이 멈추고 위험하지 않다. 번짐을 터널 입구(x≈61.4)에서 켜고 지나간다. 수정이 터널 가운데에 있어야 지나가는 동안 번짐이 닿는다(처음에 수정을 터널 앞에 두었다가 번짐이 못 닿아 죽는 문제가 있어 옮겼다).
- **획득**: 알코브(x 69~100, 윗면 y=12)에 `AbilityPickup_GravityFlip`(x=88.5). 획득하면 `ability_gravity_flip`이 켜지고 능력 줄에 `[Q] 거꾸로 발바닥`이 보인다.
- **탈출**: 알코브 위로 14칸 높이의 빈 공간이 있고 출구(`OpenDoor`를 180도 돌린 문, x=94)가 **천장에 매달려** 있다(y=24.5). 일반 점프로 닿지 않는다. Q로 뒤집으면 천장에 착지(0.9초)하고, 천장을 걸어 문 앞에서 E를 누르면 `Meadow_Rift`로 간다. `RoomInfo.allowGravityFlip`은 켜져 있다(기본). 돌아오면 `Meadow_Rift`의 문(입구 `from_Meadow_Rift`)에서 알코브 바닥 위(x=94)에 나타나고 중력은 평소대로다.
- **체크포인트**: 4곳(x=26.5, 40, 54, 76). 표지판 4개.
- **플레이로 확인한 것**: E1 세 구간, E2 수정, 승강 발판 타기, E3 톱날 정지와 통과, 획득(`flipOwned=true`), Q로 천장 착지, 천장 문으로 `Meadow_Rift` 이동과 복귀, `Meadow_C01` ↔ 이 방 왕복.
- **알아 둘 것**: ① 봇이 번짐 게이지를 거의 최적으로 썼을 때 E3이 약 0.2~0.8초의 여유다. 사람이 손으로 하면 빠듯할 수 있어 조정할 수 있다. ② 능력이 없을 때는 천장 문에 닿을 수 없지만, 방을 나가는 길(왼쪽 문)로는 언제든 돌아갈 수 있다(능력을 얻은 뒤 다시 올 때는 알코브까지 시험을 다시 거쳐야 한다. 획득 오브젝트는 사라진 채다). ③ 능력 획득 연출(멈춤, 반짝임, 소리)은 아직 없다(3-7장). ④ 이 방에서는 구덩이 위 톱날 지대가 없어서 떨어져도 죽지 않는다(아래층으로 내려가 다시 오르면 된다).
- 아직 안 한 것: 획득 연출, 능력을 쓰는 법을 알려 주는 표지판(알코브 표지판은 "천장에 문이 보인다" 한 줄뿐), 이 방 전용 BGM, 튜토리얼 1의 비밀 방과의 연결 확인(능력을 얻은 뒤 다시 가는 흐름).

## 3-20. 초원 끝 틈 방 `Meadow_Rift`와 지역 영구 컬러 (2026-11-24, 키 입력 봇으로 확인함)

챕터 1의 마지막 방이다. 설계서의 "구멍은 챕터 최종 목표" 규칙을 구현했다: 능력의 발동 조건이 아니라, 슬라임이 **심상의 틈**을 직접 막아 지역의 색을 되찾는 장면이다. 임시 방이던 `Meadow_Rift`를 **교체**했다(`Meadow_Ability`의 천장 문이 도착하는 입구 `from_Meadow_Ability`, 방 이름 "심상의 틈").
- **결정(사용자)**: ① 틈 앞에서 E → 대사 → 슬라임이 날아가 틈을 막음 → 색의 파동 → 슬라임이 돌아옴 ② 막은 뒤 **초원의 모든 방이 영구 컬러**이고 허브는 되찾은 지역 수만큼 밝아짐(퍼즐 판정은 그대로 번짐 기준, 보이는 색만 바뀜) ③ 시험은 번짐 + 중력 반전을 함께 쓰는 짧은 구간 3개 ④ 막은 뒤 허브로 가는 지름길 문이 열림.
- **크기**: 안쪽 x 0~99, 복도 높이 6칸(천장 y=6), 카메라 경계 100 x 23(y −7~16, 구덩이 바닥의 톱날이 보이게 낮췄다). 숲 배경은 5칸 내려 구덩이까지 덮는다. 왼쪽 끝 문(x=4)이 `Meadow_Ability`(입구 `from_Meadow_Rift`)로, 오른쪽 끝 지름길 문(x=97.5)이 허브로.
- **구간 (모두 체크포인트 `RoomCheckpoint`가 앞에 있다: x=11, 34, 62, 87)**

| 구간 | 위치(x) | 내용 |
|---|---|---|
| R1 | 16~27 | 폭 12칸 구덩이(바닥에 `RailSaw_Meadow` 3개). 점프로는 못 건넌다. 구덩이 앞에서 Q → 천장에 서서 걸어 건너고 건너편 바닥에서 Q로 내려온다 |
| R2 | 40~57 | 폭 18칸 구덩이(톱날 5개). 천장을 걷다가 중간(x=48.5)에 매달린 `GrayWall`(높이 3칸)이 막는다. 벽 3~4칸 앞에서 F(번짐)로 열고 지나간다 |
| R3 | 69~72, 80 | 터널 앞의 `ColorCrystal`(77.5, 0.5)을 번짐으로 켠 채 낮은 터널(x 79~82)의 `PoweredGate`(80.5)를 지난다. 3-55장에서 수직 통로(x 69~72, 위로 10칸) 꼭대기의 수정을 여기로 옮겨서 통로는 지금 쓰임이 없다 |
| 틈 방 | 83~99 | 천장이 9칸으로 높아진 방. 틈 `Rift`(x=92, 2 x 4칸)와 지름길 문 `Door_ToHub_Shortcut`(`GatedDoor`, `area_meadow_restored`가 켜져야 열림, 허브의 `from_Meadow_C01` 입구로 감) |

- **새 코드**
  - `RiftPlug`(`Assets/01_Scripts/Interaction/`, `IInteractable` + `IInteractionGate`): 순서는 대화창(`approachLines`) → 슬라임이 틈으로(`PlayerCompanionSlime.SendTo`) → 틈 그림이 막힌 그림으로 바뀌고 한 번 부푼다 → `WorldColorStateManager.SetDoorRestoreZone`의 원을 틈 중심으로 3.2초 동안 화면 밖까지 키움(파동) → `restoredFlagId`(기본 `area_meadow_restored`)를 켜고 `RefreshAreaColor()` → 토스트("초원의 색이 돌아왔다") → 슬라임이 코기에게 돌아옴 → 끝 대사창. 슬라임 합류 전에는 `IInteractionGate`로 막혀 `blockedLines`가 뜬다. 이미 막은 뒤에는 처음부터 막힌 모양이고 조사하면 `alreadySealedLines`가 뜬다. 동굴, 분홍 산맥 틈은 같은 컴포넌트에 `restoredFlagId`만 바꿔 쓴다.
  - **영구 컬러**: `RoomInfo.GreyscaleFactorFor(area)`(지역을 되찾았으면 그 지역 방은 0, 허브는 `1 − 되찾은 지역 수/3`, 그 밖은 1)를 `WorldColorStateManager`가 방 기본 회색화에 곱한다(`ApplySceneDefaultColorState`, 파동이 끝난 순간 `RefreshAreaColor()`). `RoomInfo`가 없는 기존 맵(`Last/`)은 1이라 그대로다. **`GetRestoreAmountAt`(퍼즐 판정)에는 영향이 없다**: 영구 컬러가 된 방에서도 `ColorRestoredObject`는 번짐을 받아야 깨어난다.
  - 틈과 막힌 그림은 `Tools/sprite_gen/make_rift.py`가 `Assets/02_Resources/Sprites/Props/RiftProps/`에 만든다(열림 3프레임 + 막힘 1장, 32x64).
- **플레이로 확인한 것**: 전 구간 봇(`GameFlags`에 슬라임 합류, 능력 지급): R1 천장 걷기(15.5→29), R2 천장 걷기와 번짐으로 벽 열기(F 후 0.45초, 벽 콜라이더 꺼짐, 게이지 0.05까지 사용: 번짐을 끈 채 가면 더 여유), R3 통로 수정 점등과 문 열림, 터널 통과, 틈 E → 대사 → 슬라임 이동 → 깃발 켜짐(회색화 0.5 → 0) → 슬라임 복귀 → 끝 대사창. 파동 중간(반경 10)을 멈춘 화면으로 확인. 깃발 켜진 뒤 지름길 문 → 허브(도착 (−15, 10.6), 허브 회색화 0.333), 허브의 초원 문 → `Meadow_C01`(회색화 0.000, 사물은 여전히 흐릿한 윤곽). 능력 없이 R1을 점프로 건너려 하면 구덩이에 빠져 사망, 체크포인트에 닿은 뒤 사망하면 그 자리에서 부활. 닫힌 상태에서 벽과 문의 콜라이더가 켜져 있음. `Meadow_Rift` ↔ `Meadow_Ability` 문 왕복(도착 위치 (4, 0.62)와 (94, 12.62)). 콘솔에는 기존 배경 스크립트 경고만.
- **알아 둘 것**: ① 번짐 게이지는 R2에서 많이 쓴다(벽을 지나면 번짐을 끄는 습관이 필요). R3의 수정은 게이지 25% 이상이면 켠다. ② R3 통로 구멍은 폭 4칸이라 아래에서 Q를 누를 때 구멍 안에 서 있어야 한다. 천장을 걷다가 구멍에 들어가도 통로 꼭대기로 "떨어진다"(허용). ③ 초원 지역 방은 모두 영구 컬러가 된다(튜토리얼 `Meadow_Start`, `Meadow_Start 2`도 `RoomInfo`의 지역이 초원이라 포함. 튜토리얼을 회색으로 다시 보여 주려면 지역을 `None`으로 바꾼다). ④ 틈의 열린 그림(검은 틈 + 보라 테두리)과 막힌 그림(파란 슬라임 + 새싹)은 초안이다. ⑤ 허브에 `from_Meadow_Rift` 입구를 따로 만들지 않고 지름길 문이 `from_Meadow_C01`로 가게 했다(허브 중턱 초원 문 앞에 도착).
- 아직 안 한 것: 틈과 파동의 효과음, 파동 가장자리 연출 다듬기(시험 씬과 같은 셰이더 띠), 틈 방 전용 BGM, 대사 문구 확정, 구간 난이도 조정(손으로 해 보기), 동굴, 분홍 산맥의 틈 방.

## 3-21. 코드 구조 개선: SOLID / 객체지향 (2026-11-24, 컴파일, EditMode 44개, 플레이 회귀로 확인함)

`01_Scripts`와 `04_Prefabs`의 스크립트를 영역별로 분석(읽기 전용 4개 병렬)한 뒤, **동작을 바꾸지 않거나 버그만 고치는 저위험 항목**을 직접 코드로 확인하고 고쳤다. 큰 분할은 아래 보류 목록으로 남겼다.

**공통 규칙으로 모은 것 (새 코드는 이것을 쓴다)**
| 새 요소 | 한 일 |
|---|---|
| `PlayerKill.TryKill(go, sfx)` (`Entity/Player`) | 전기벽, 불꽃, 쿵쿵이, 바위, 킬 타일맵, 전기 방벽, 톱날이 복사해 쓰던 "효과음 → `PlayerDeath.Die()` → 없으면 씬 재시작" 7벌을 하나로. 이미 죽었으면 효과음 없이 무시(예전 5곳은 가드가 없어 효과음이 겹칠 수 있었다) |
| `PowerTargets.Send/Validate` (`Entity/Power`) | `PowerSwitch`와 `ColorCrystal`의 `IPowerable` 대상 전송, `OnValidate` 검증 중복(직렬화 필드는 그대로) |
| `ConveyorContact` (`Entity/Belt`) | `PlayerLogic`과 `GravityObjectLogic`에 글자까지 같게 복사돼 있던 컨베이어 접촉 상태(유예 0.05초 포함) |
| `AbilityCatalog` (`Core`, 테스트 있음) | 능력 표시 이름과 안내를 표로. `AbilityPickup`이 모든 능력에 "[Q]로 중력을 뒤집는다"를 붙이던 문제와 `PlayerAbilities.DisplayName`의 `switch`를 대체 |
| `CameraConfinerUtility` (`Manager`) | `PlayerSpawner`와 `StageRestartManager`에 같게 복사돼 있던 줌 클램프와 컨파이너 캐시 갱신 |
| `InteractableDefaults.Apply` (`Interaction`) | `ExamineObject`, `NpcDialogue`, `SlimeMeeting`, `RiftPlug`의 `Reset()` 중복(트리거 콜라이더 + Interactable 레이어) |
| `GameSession.SetLastEntrance/IsLastEntrance/TryGetLastEntrance/MarkVisited` (테스트 있음) | 흩어져 있던 "마지막 입구" 직접 대입 3곳을 메서드로. `RoomEntrance`, `RoomCheckpoint`가 사용 |
| `CameraFocusSequenceLock` | `SwitchLogic.cs` 맨 아래에 숨어 `ClearDoor`와 공용으로 쓰이던 클래스를 자기 파일로(동작 변화 없음) |

**고친 버그**
- `DoorGate`: 반짝임(`Pulse`)이 열린 문 그림의 크기를 `(1,1,1)`로 덮어썼고, 흔들림(`Shake`)이 도중에 다시 시작되면 어긋난 위치를 기준으로 잡아 위치가 누적해서 밀렸고, 연출 도중 비활성화되면 복원되지 않았다. 기준값을 한 번만 저장하고 `OnDisable`에서 복원한다.
- `RiftPlug`, `SlimeMeeting`: 연출 도중 오브젝트가 꺼지거나 방을 떠나면 이동 잠금이 풀리지 않을 수 있었다. 잠근 플레이어를 기억하고 `OnDisable`에서 푼다.
- `PlayerLogic`: 점프만 "`GameManager`가 없으면 막힘" 형태였고 드롭(아래로 내려가기)은 일시정지 검사가 없었다. `IsGamePaused` 하나로 모든 입력 진입점을 통일.
- `GameSession.Apply`(이어하기): `IsExploration`이 꺼진 채라 첫 사망에서 세이브 포인트 부활이 조용히 빠지는 함정이 있었다. 불러온 세션은 탐험형으로 표시.
- `GravityCrusher`: `GravityManager.Instance`를 가드 없이 써서 매니저가 없는 씬에서 예외. 다른 위험물처럼 가드.

**성능과 정리**
- `ElectricWall`: 매 프레임 `GetComponentsInChildren` 할당 제거(자식 수가 바뀔 때만 다시 모음), 쓰이지 않는 `_isElectricOn` 삭제.
- `LaserSwitch`: 매 프레임 새로 만들던 `List` 재사용. `Laser`: 매 FixedUpdate의 `LayerMask.GetMask` 캐시, 연결/끊김 로그는 에디터에서만(`[Conditional("UNITY_EDITOR")]`).
- `RoomInfo.Current`: 매번 `FindFirstObjectByType` 하던 것을 켜진 목록 우선으로(목록이 비었을 때만 탐색 폴백). 같은 클래스의 복사된 프로퍼티 3개와 지역 수 `/3f`는 표(`RestorableAreas`)로 정리.
- `WorldColorStateManager`: 뷰포트 원 변환 3벌과 `HasProperty` 분기를 `ViewportCircle`과 도우미 두 개로, 기본 회색화 계산 중복은 `ComputeDefaultGreyscaleBlend`로.
- `StageRestartManager`: 수동 재시작과 사망 재시작의 같은 꼬리를 `FinishRestartAndLoad`로.
- `ColorRestoredObject`가 `ColorWorld.AmountAt`을 쓰도록(직접 매니저를 조회하던 복사본 제거).

**확인한 것**: 컴파일 경고는 기존 1건(`disableConfinerDuringRestartCameraMove`)만, EditMode 44개 통과(기존 36 + `AbilityCatalog` 4 + `GameSession` 4). `Meadow_Rift` 전 구간 봇을 리팩터링 뒤에 다시 돌려 이전과 같은 수치로 통과(수정 점등 → 문 열림, 사망 헬퍼, 영구 컬러, 허브 밝기). 임시 컨베이어 위에서 플레이어와 큐브가 같은 속도로 실려 가고 벗어나면 속도가 0으로 돌아옴. `PlayerKill`은 첫 호출 true, 죽은 동안 두 번째 false, 부활 정상. 레거시 `map1-4`(`RoomInfo` 없음)에서 `ElectricWall`: 큐브가 빔 중간을 막으면 7조각 중 4개만 켜지고 치우면 7개 복구, 빔 안에 서면 사망.

**일부러 하지 않은 것 (보류, 이유와 함께)**
- `PlayerLogic` 분할과 이동 잠금의 소유자 카운트화는 3-22장에서 끝냈다.
- `PushableStepCorrection`(670줄, 이름과 달리 4가지 책임)과 플레이어/상자 단차 보정의 병합: 둘이 같지 않고(머리 위 법선 검사, 올라선 상자 무시 등) 상자 밀기 체감이 달라질 수 있어 **고위험**. (턱 보정 부분만 3-39장에서 코기와 같은 `StepUpSolver`로 바꿨다. 나머지 책임은 그대로다.)
- `SwitchLogic`(901줄, `switchType` 13분기, 정적 상태): 두 컴포넌트로 쪼개면 `Last/` 씬과 프리팹의 직렬화, 외부 호출(`Laser`, `SurfaceCrawler`, `SlimeRiftLink`)이 깨진다. 쪼개지 말고 내부 협력자(카메라 포커스)만 뺀다. **`SlimeRiftLink`의 폴링을 `GravityManager` 이벤트로 바꾸지 말 것**: `StartTimedFloating`이 소유자를 정하기 전에 락을 걸어 이벤트가 먼저 오면 슬라임이 모든 틈으로 간다.
- `ClearDoor`와 `SwitchLogic`의 카메라 연출 공용화: 타이밍 위험이 크고 `ClearDoor`는 M7 삭제 대상.
- `RailSaw`(840줄): 순수 경로(`PolylinePath`)와 화면 구성(`RailSawVisuals`) 분리, `ElectricBarrier`와 공통 `JamFx`. 중간 위험(`ExecuteAlways`, `hideFlags`). 필요해지면 `Test_RailSaw`, `Test_PathHazards`로 회귀 확인.
- (`Time.timeScale` 쓰기와 일시정지 소유권 일원화, Esc 이중 처리는 3-22장에서 끝냈다.)
- `StageRestartManager`(682줄) 분할(`RestartCameraDirector`, `PlayerVanishEffect`, `RespawnPointResolver`)과 이어하기, 새 게임, 삭제를 한 번에 맡는 `ProgressService` 퍼사드(`PlayerPrefs`와 `SaveSystem` 양쪽 호출). 레거시 삭제(M7)와 같이 한다.
- `DoorKey`의 `FindAnyObjectByType<ClearDoor>`, `TutorialSign` 페이지 분할 알고리즘(Core로 빼면 테스트 가능), `NPCGuideLogic` 중복 블록, `Tags.Player` 같은 문자열 상수화.
- (죽은 코드 삭제와 `SurfaceCrawler`의 `PowerSwitch` 누르기는 3-23장에서 했다.)
- **인코딩 주의**: `DoorKey.cs`, `ElectricBeamTrigger.cs`, `MirrorLogic.cs`, `IInteractable.cs`, `MovingBlock.cs`, `SinglePlatformDectect.cs`는 UTF-8이 아니고, `SinglePlatformLogic.cs`는 섞여 있다. 다시 저장하지 말고 바이트를 보존하는 방식으로 고친다.

## 3-22. `PlayerLogic` 분할과 겹침 정리 (2026-11-24, `PlayerInteractor`, 이동 잠금, 강제 대상, 시간과 일시정지는 2026-11-25, 단계마다 기준 프로브와 비교해 확인함)

`PlayerLogic`는 894줄 → **436줄**이 됐다(이동 잠금과 강제 상호작용 API 추가분 포함). 인스펙터 필드(프리팹 `PlayerOrigin`에 저장된 값)는 모두 `PlayerLogic`에 그대로 두고, 판단과 상태(입력, 이동/점프 판단, 중력 적용, 잠금, 상호작용)만 남겼다. 뺀 부분은 **순수 C# 협력 객체**라서 프리팹과 씬을 건드리지 않았고, 설정 값은 호출할 때마다 `PlayerLogic`의 현재 필드에서 읽어(구조체 또는 인터페이스) 플레이 중 인스펙터 수정이 그대로 반영된다.

| 새 클래스 | 맡은 일 |
|---|---|
| `PlayerPushSensor` | 이동 방향 앞의 밀 수 있는 상자 찾기, 밀기 요청, 상자 위에 서 있는지 판정(`IsStandingOnPushable`), 옆면 접촉 밀기 |
| `PlayerGroundSensor` | 바닥 판정(`IsGrounded`)과 낮은 턱 보정(`TryStepUp`, 3-38장에서 새로 짬. 계산은 상자와 같이 쓰는 `StepUpSolver`, 3-39장). 설정은 `GroundProbeSettings`, `StepCorrectionSettings` 구조체로 넘긴다 |
| `PlayerFeedback` | 걷기 반복음, 점프음, 하드 랜딩(추락 거리 추적, 먼지 파티클, 카메라 진동, 소리). 설정은 `IPlayerFeedbackSettings`(`PlayerLogic`가 명시적으로 구현) |
| `PlayerVisuals` | 애니메이터 파라미터, 좌우 반전, 중력에 따른 상하 반전 |
| `PlayerPhysics` | 공용 `ContactFilter2D` 생성 |
| `GameTime` (`Manager`) | `Time.timeScale`의 유일한 쓰기 주인. 정지 owner 목록(`OwnerLock`)으로 시간을 멈추고 푼다. 일시정지, 대화창, 재시작 연출이 서로 덮어쓰지 않는다. 아래 "시간과 일시정지" 참고 |
| `OwnerLock` (`Corgi.Core`) | 호출자별 잠금(엔진 비의존, 테스트 9개). 이동 잠금이 쓴다. 아래 "이동 잠금" 참고 |
| `TargetStack<T>` (`Corgi.Core`) | "가장 나중에 올린 것이 먼저" 받는 대상 목록(엔진 비의존, 테스트 10개). 강제 상호작용 대상이 쓴다. 아래 "강제 상호작용 대상" 참고 |
| `PlayerInteractor` | E 상호작용: 강제 대상(대화창, 엔딩 연출)이 있으면(여러 개면 가장 나중에 올린 쪽) 그 대상에게만 보내고, 없으면 반경 안에서 가장 가까운 `IInteractable` 하나를 골라 실행한다. 대상이 `IInteractionGate`로 막혀 있으면 `Interact` 대신 `OnInteractBlocked`와 막힘 대화창. 설정은 `InteractionScanSettings`(반경, 레이어) 구조체로 넘기고, 일시정지 검사와 이동 잠금은 `PlayerLogic`에 남는다 |

**이동 잠금(소유자 카운트)**: 예전 `SetMovementLocked(bool)`은 겹치는 호출자끼리 서로의 잠금을 풀 수 있었다(대화창이 닫히면서 연출이 건 잠금까지 풀려서, 연출이 대화창 콜백에서 "다시 잠그는" 우회를 하고 있었다). 이제 `PlayerLogic.LockMovement(owner)` / `UnlockMovement(owner)`를 쓴다.
- 호출자(보통 `this`)마다 잠금을 따로 기억하고, **하나라도 남아 있으면 잠겨 있다**(`PlayerLogic.IsMovementLocked`). 같은 호출자가 여러 번 잠가도 한 번으로 치고, 잠그지 않은 호출자가 풀어도 아무 일도 없다.
- 파괴된 호출자(`UnityEngine.Object`가 `null`)의 잠금은 없는 것으로 본다. 연출 오브젝트가 풀지 못한 채 사라져도 코기가 영영 잠기지 않는다.
- 잠그는 순간 걷던 것을 멈추는 효과(입력, 당기기, 점프 예약, 가로 속도, 걷기음)는 예전과 같다. 풀 때는 플래그만 바뀐다.
- 호출처 5곳을 바꿨다: `DialogueBox`, `RiftPlug`, `SlimeMeeting`, `EndingStopTrigger`, `PlayerDeath`. 사망 잠금은 풀지 않는다(씬을 다시 불러온다). **새 코드는 `bool` 대신 이 API를 쓴다**(CLAUDE.md 3장). 연출이 대화창과 겹쳐도 대화창 몫만 풀리므로, 대화창 콜백에서 다시 잠그는 우회는 필요 없다(지금 코드의 그 줄은 "이 오브젝트 몫의 잠금을 거는" 일반 호출이다).

**강제 상호작용 대상(스택)**: 예전 `SetForcedInteractable(IInteractable)`은 슬롯이 하나라서, 겹치면 나중에 빠지는 쪽이 `null`로 덮어써 앞선 대상의 입력 가로채기까지 지웠다(강제 대상을 올려 둔 채 대화창이 열렸다 닫히면 그 대상이 사라졌다). 이제 `PlayerLogic.AddForcedInteractable(target)` / `RemoveForcedInteractable(target)`을 쓴다.
- 올린 순서를 기억하고 **가장 나중에 올린 대상이 E를 받는다.** 그 대상이 빠지면 이전 대상이 다시 받는다. 이미 올라온 대상을 다시 올리면 맨 위로 옮긴다. 올리지 않은 대상을 빼면 아무 일도 없다(다른 대상은 그대로).
- 빼지 못한 채 파괴된 대상은 건너뛴다(예전에는 파괴된 대상에게 E를 보냈다).
- 호출처 2곳을 바꿨다: `DialogueBox`(열 때 올리고 닫을 때 뺌), `EndingStopTrigger`(연출 시작 때 올리고 끝날 때 뺌). **새 코드도 `null`로 덮어쓰지 말고 `Add`/`Remove`를 짝으로 쓴다.**

**시간과 일시정지(소유권 일원화)**: 예전에는 `Time.timeScale`을 12곳이 직접 썼고, 일시정지 상태도 `GameManager.IsPaused`와 `PauseMenuLogic._isPaused` 두 곳에 있었으며, Esc를 입력 시스템(`PlayerInput.OnPause`)과 레거시 `Input.GetKeyDown`(`PauseMenuLogic.Update`)이 둘 다 처리했다. 대화창은 열 때 이전 값을 저장했다가 닫을 때 복원해서, 일시정지나 재시작 연출과 겹치면 시간이 어긋났다(그래서 곳곳에 `DialogueBox.IsOpen` 가드가 있었다).
- `GameTime`(`Manager/GameTime.cs`)이 **`Time.timeScale`의 유일한 쓰기 주인**이다(프로젝트에서 이 파일만 쓴다). 시간을 멈추는 이유마다 owner를 기억하고(`OwnerLock` 재사용) 하나라도 있으면 0, 없으면 1이다: `Freeze(this)` / `Unfreeze(this)` / `ResetToNormal()`(화면 전환이나 메뉴로 나가면서 전부 풀고 1배속). owner는 일시정지 = `GameManager`, 대화창 = `DialogueBox`, 재시작 연출 = `StageRestartManager`다. 한쪽이 풀어도 다른 쪽이 멈추고 있으면 계속 멈춰 있다.
- `GameManager.IsPaused`는 **읽기 전용**이고 `GameTime`의 정지 목록에서 읽는다(중복된 bool이 없다). 바꾸는 입구는 `SetPaused(bool)` 하나이고(`OnPauseToggled`는 상태가 바뀔 때만), `TogglePause()`가 "대화창이 열려 있으면 Esc 무시" 정책을 한 곳에서 맡는다.
- Esc는 **입력 시스템의 Pause 액션 하나**(`PlayerInput.OnPause` → `GameManager.TogglePause`)로만 처리한다. `PauseMenuLogic`의 레거시 폴링과 자체 `_isPaused`는 없앴고, 메뉴는 `GameManager.IsPaused`를 따라 켜지고 꺼지는 보기일 뿐이다(`ResumeGame`, `GoToMainMenu`는 프리팹 버튼이 이름으로 부르므로 그대로 둔다).
- `Time.timeScale = 1f`(+ `IsPaused = false`)를 쓰던 곳(`SceneTransitionManager` 3곳, `SimpleLoadingManager`, `GameManager` 2곳, `PauseMenuLogic.GoToMainMenu`, `MainMenuController` 3곳, `StageSelectController`, `StageRestartManager.FinishRestartAndLoad`)은 `GameTime.ResetToNormal()`로, 재시작 연출 시작(`Time.timeScale = 0` + 일시정지 해제)은 `GameTime.Freeze(this)` + `SetPaused(false)`로 바꿨다. **새 코드는 `Time.timeScale`을 직접 쓰지 않는다**(CLAUDE.md 3장).
- **바뀐 동작(의도)**: ① 일시정지 중에 재시작(R)하거나 메인 메뉴로 나가면 일시정지 메뉴가 바로 닫힌다(예전에는 `IsPaused`만 풀리고 메뉴 UI가 재시작 연출 내내 켜져 있었다). ② 사망 연출 중에는 Esc로 일시정지할 수 없다(사망하면 `PlayerInput`이 꺼지고, 예전에는 레거시 폴링만 동작했다). 그 밖의 결과(Esc 일시정지/해제, 대화 중 Esc 무시, 이어하기 버튼, 사망 재시작의 시간 흐름)는 같다.
- 아직 안 한 것: 풀지 못한 채 파괴된 owner의 정지는 `IsFrozen`에서는 빠지지만, `Time.timeScale` 자체는 다음 `Freeze`/`Unfreeze`/`ResetToNormal` 때 맞춰진다(`DialogueBox.OnDestroy`는 직접 푼다). 대화창과 일시정지는 겹치지 않게 정책으로 막고 있다(API는 겹쳐도 안전하다).

**확인 방법**: 리팩터링 **전** 코드로 `Test_ColorBloom`에서 기준을 재고, 단계마다 같은 프로브를 다시 돌려 비교했다. 프로브는 임시 시험물(0.1칸과 0.3칸 턱, 더미 걷기음)을 얹어 쓰고 저장하지 않았다.
- 밀기: 상자 이동 3.20칸, 플레이어 x 23.50, 밀기 애니메이션 켜짐, 애니 `Speed` 5.00
- 턱 보정: 0.1칸 턱 통과(0.78초, 발 높이 0.115), 0.3칸 턱은 x 14.82에서 막힘
- 점프: 정점 1.287칸, 체공 0.58초, 바닥 전환 2회, 애니 `YSpeed` 최대 8.41
- 하드 랜딩: 먼지 파티클 재생(0.64초), 회전 0
- 걷기음: 재생, 볼륨 0.50(`SfxManager` 마스터 값), 이동 잠금 시 정지, 이동 방향 전환 시 `flipX`
- 상자 위에서 걷기: 상자는 밀리지 않고(`cubeDx=0.00`) 높이 유지(`y=1.61`)
- 스프라이트 상하 반전: 0.80 ↔ −0.80, `Meadow_Rift` 전 구간 봇(천장 걷기, 수정, 틈 봉인, 대화 잠금)이 분할 전과 같은 수치로 통과, 천장에서 스프라이트가 뒤집혔다 복귀
- 컴파일 경고는 기존 1건뿐, EditMode 44개는 그대로 통과(`Corgi.Core`만 건드리지 않았다)
- **이동 잠금(소유자 카운트)**: EditMode 53개 통과(기존 44 + `OwnerLock` 9). 연출 두 개의 잠금 타임라인을 분할 전 코드와 같은 프로브(매 프레임 `잠김/대화창/timeScale`을 샘플링해 연속 구간으로 압축)로 비교해 **완전히 같았다**: `Meadow_Rift`(`RiftPlug`) `Ld0×48 → L-1×231 → Ld0×37 → F-1×150`, `Hub_Village`(`SlimeMeeting`) `Ld0×96 → L-1×64 → Ld0×37 → F-1×150`(L 잠김/F 자유, d 대화창 열림/- 닫힘, 0/1 timeScale). 대화창 12개 시나리오도 그대로(대화 중 잠김과 `timeScale` 0, 닫으면 풀림과 1, 닫는 데 필요한 E 횟수는 줄 수와 같음). 새로 보장되는 것을 직접 확인: 두 호출자가 잠그면 한 쪽이 풀어도 잠김, 걸지 않은 호출자가 풀어도 잠김 유지, **다른 호출자가 잠근 상태에서 대화창이 열렸다 닫혀도 계속 잠김**(예전에는 여기서 풀렸다), 파괴된 호출자의 잠금은 자동으로 사라짐, `null` 호출자는 `ArgumentNullException`, 사망 시 잠김(`MoveX` 0).
- **`PlayerInteractor`(`Test_Dialogue`, 12개 시나리오)**: 분할 전과 뒤에 같은 프로브를 돌려 모두 같았다. 조사 오브젝트(여러 줄, 기본 문구, 높은 발판), 막힌 문 둘(문구 있음, `lockedMessage`만)과 막힌 구멍 둘(문구 있음, 기본 문구), 임시 복제 오브젝트로 만든 **가장 가까운 대상 선택**(복제가 더 가까우면 복제, 원본이 더 가까우면 원본, 복제와 막힌 문이 함께 있으면 복제), 범위 밖(대화창 안 뜸), **강제 상호작용**(대화창이 열린 채 다른 대상 곁으로 옮겨도 E는 그 대화만 넘김). 대화 중 이동 입력 0, `timeScale` 0, 닫으면 1과 이동 복구. 대화를 닫는 데 필요한 E 횟수(한 줄 2회, 두 줄 4회)도 같았다. 처음 한 번은 누르는 간격을 시간으로 재서 한 시나리오가 3회로 나왔고(글자가 다 찍히는 타이밍 차이), 프레임 기준으로 고정하니 같아졌다.
- **시간과 일시정지**: EditMode 64개 통과(기존 63 + `OwnerLock.Clear` 1). `Meadow_Rift`에서 **실제 Esc 입력(Input System 이벤트)** 으로 바꾸기 전후를 같은 프로브로 비교했다(바꾸기 전에는 레거시 폴링 쪽을 에뮬레이션): Esc 1회 `ts=0 paused=T ui=T`, 2회 `ts=1 paused=F ui=F`, 이어하기 버튼 `ts=1 F F`, 대화창 `ts=0 paused=F`와 대화 중 Esc 무시 후 닫으면 `ts=1`, 일시정지 상태 모두 **같음**. 사망 재시작의 시간 흐름 `ts=1`×101 → `ts=0` → `ts=1`도 같음(길이는 `unscaledDeltaTime`이 실시간이라 실행마다 ±7% 다름). **의도한 차이**: 일시정지 중 재시작은 `ui=T`×195 → `ui=T`×1 → `ui=F`로(메뉴가 바로 닫힘), 일시정지 중 메인 메뉴 이동도 `ui=T` → `ui=F`. 새로 보장되는 것을 직접 확인: owner 둘이 얼려도 한쪽이 풀면 계속 얼어 있고, 걸지 않은 owner가 풀어도 그대로, `SetPaused(true)` 중복은 이벤트 1회, 일시정지 + 대화창이 겹쳐도 한쪽이 풀리면 계속 정지하고 둘 다 풀려야 1배속, 다른 정지(재시작 연출) 중에 대화창이 닫혀도 계속 정지, 대화 중 `TogglePause` 무시, `ResetToNormal`은 일시정지까지 해제, 사망 연출 중 Esc는 무시.
- **강제 상호작용 대상(스택)**: EditMode 63개 통과(기존 53 + `TargetStack` 10). 같은 프로브를 바꾸기 전 코드와 새 코드로 돌렸다. **버그 재현(바꾸기 전)**: 강제 대상 S1을 올리고 E → 대화창이 열렸다 닫힌 뒤 E를 다시 눌러도 열리지 않음(대화창이 슬롯을 지워 S1의 강제 상호작용이 사라짐). **새 코드**: 닫은 뒤 E를 다시 누르면 S1의 대화가 다시 열림, S1을 빼면 열리지 않음, "S1 올림 → S2 올림 → S1 뺌" 뒤 E는 S2의 문구, 파괴된 강제 대상은 예외 없이 건너뜀. 엔딩 연출(`Ending1`, `EndingStopTrigger`)은 바꾸기 전과 후의 타임라인이 **완전히 같았다**: `Ls-×61 → Lsr×584 → Fsr×20`(L 잠김/F 자유, s 연출 시작, r 대사 준비), 대사를 넘기는 E 35번(글자가 다 찍힌 뒤에 누름), 끝나고 슬라임 비활성화. `Test_Dialogue` 12개 시나리오도 그대로.

**알아 둘 것**: ① 걷기음은 프리팹의 `walkSound`가 비어 있어 실제 게임에서는 소리가 나지 않는다(분할 전부터). ② 협력 객체들은 직렬화되지 않는다. (프로브가 "대화창을 닫는 데 필요한 E 횟수"를 재면 글자가 다 찍히는 타이밍 때문에 줄 수보다 1 적게 나올 때가 있다. 글자가 다 찍힌 뒤에 누르게 하면 줄 수와 같아진다.) `PlayerPushSensor`, `PlayerGroundSensor`, `PlayerFeedback`, `PlayerVisuals`는 `PlayerLogic.Awake`에서, `PlayerInteractor`는 다른 컴포넌트의 `Awake`가 먼저 `AddForcedInteractable`을 불러도 안전하도록 처음 쓸 때 만든다. ③ 일시정지 검사는 `IsGamePaused` 하나다(3-21장). ④ 강제 상호작용 대상 목록에는 `IInteractable`을 올리므로, 파괴 검사는 `UnityEngine.Object`인 대상에만 적용된다(C# 객체인 대상은 항상 살아 있다고 본다). 대화창과 엔딩 연출은 닫을 때 `RemoveForcedInteractable(this)`로 직접 뺀다.

## 3-23. 죽은 코드 삭제와 불꽃의 스위치 (2026-11-25, 프로브와 컴파일로 확인함)

**불꽃(`SurfaceCrawler`)이 `PowerSwitch`도 누른다.** `SurfaceCrawler`가 `SwitchLogic`만 찾아서, `PowerSwitch` 문서에는 "불꽃이 눌러도 동작한다"고 적혀 있었지만 실제로는 안 눌렸다.
- 새 인터페이스 `IFireActivatable`(`Interaction/`): `CanBeActivatedByFire`와 `ActivateByFire()`. 불꽃은 닿은 대상의 종류를 알 필요 없이 이것만 본다. `SwitchLogic`(Floating 구멍은 제외)과 `PowerSwitch`가 구현한다. 기존 규칙(처음 닿을 때 한 번 토글, 벗어났다가 다시 닿으면 또 토글)은 그대로다.
- 확인: `VolcanoFlame` 프리팹을 `InverseSwitch`, `FloatingSwitch`, `PowerSwitch` 위에 겹쳐 놓고 바꾸기 전후를 비교했다. Inverse는 닿을 때마다 토글(같음), Floating은 안 눌림(같음), **`PowerSwitch`는 바꾸기 전에는 안 눌렸고 지금은 토글**된다(`True → False`, 0.4초 뒤 다시 닿으면 `False → True`, 안에 머무는 동안은 재작동 없음). `PowerSwitch`에는 연타 방지 쿨다운(0.15초, 실시간)이 있어서 불꽃이 그 안에 다시 닿으면 무시된다.

**죽은 코드 삭제.** 이름 참조(코드, 씬, 프리팹, `UnityEvent`)를 전부 스캔했다. 타입 단위로는 완전히 죽은 것이 없었고(남은 건 에디터 도구, 테스트, 자동 생성 `Platformer.cs`뿐), 멤버 단위 후보 50개를 코드로 읽어 분류해서 아래만 지웠다.
- 클래스, 파일: `BaseInput`(`PlayerInput`의 기반이었지만 쓰는 건 아무도 읽지 않는 `MoveDir` 설정뿐이라 상속을 빼고 지움, `PlayerInput`은 이제 `MonoBehaviour`), `VFXManager`(`Instance`를 쓰는 곳이 없음, `Init.prefab`의 오브젝트도 함께 제거), `GameManager.GameState` enum, 프리팹 `PausePanel`과 `PauseUICanvas`(참조 0건, 후자는 없는 `PauseUI` 스크립트를 가리킴).
- 메서드, 프로퍼티: `InputManager.SwitchToGameplay/SwitchToUI`(와 안 쓰는 `using` 둘), `GravityManager.SetDirection/SetFloatingMode/floatingGravityScale`, `GravityObjectLogic.IsTouchedByPlayer`, `SceneTransitionManager.RestartCurrentScene/FadeFromBlack`, `MainMenuController.ClickBackToMenu/OpenStageSelectPanel/ClickSelectStageButton`, `GameProgressSave.FirstPlayableScene`.
- **일부러 남긴 것**: 읽기 전용 상태 접근자(`IsLit`, `IsSealed`, `IsOn` 등. 프로브와 디버깅이 쓴다), 인터페이스 구현(`OnPointerExit` 등), `[ContextMenu]`나 `[RuntimeInitializeOnLoadMethod]` 메서드, `BGMManager.StopBgm`, `PauseMenuLogic.PauseGame`(짝이 되는 공개 메서드), `ElectricWall.SetupWall`(에디터 도우미).
- CLAUDE.md 5장의 "바로 지워도 되는 죽은 코드" 목록은 이미 지운 것들이라 정리했다.
- 확인: 컴파일 오류 없음(기존 경고 1건), EditMode 64개 통과. `Meadow_Rift`(`Init.prefab` 사용)에서 실제 입력(Input System)으로 이동(0.6초에 3.00칸), 점프(상승 1.29칸), Esc 일시정지와 해제가 `PlayerInput` 변경 뒤에도 같다. 콘솔에는 3-15장에 적은 `RetroForestBackground` 깨진 스크립트 경고만 있다.
- 아직 안 한 것: 쓰이지 않는 프리팹 전반(참조가 없어도 디자이너가 놓을 라이브러리 프리팹일 수 있어 건드리지 않았다), 에디터 도구와 테스트 쪽 죽은 멤버 검사.

## 3-24. 방 검사: `StageValidator` (2026-11-25, 실제 씬과 임시 씬으로 확인함)

문을 만들고 대상 씬이나 입구를 잘못 적으면 플레이해서 문을 열어 봐야 알 수 있었다(허브 문이 가리키는 씬이 없어서 "not in the build settings" 오류만 남던 일). 에디터에서 미리 잡는 검사를 `StageValidator`(`Assets/01_Scripts/Editor/`)에 넣었다. 기존 `Validate Current Stage`(`ClearDoor`, `SwitchLogic`이 있는지 보는 검사)는 `Last/` 맵용이라 그대로 두었다.

- **메뉴**: `Tools/Corgi/Validate Current Room`(열려 있는 활성 씬 하나, 저장하지 않은 변경도 반영), `Tools/Corgi/Validate All Rooms`(`Assets/00_Scenes/World` 아래 전부). 결과는 콘솔에 오류(빨강), 경고(노랑)로 남고 클릭하면 그 씬 에셋이 선택된다. 플레이 중에는 실행하지 않는다. 코드에서는 `StageValidator.CollectRoomIssues(bool allWorldScenes, out int sceneCount)`가 문제 목록(`RoomIssue`)을 돌려준다.
- **검사 항목**

| 대상 | 검사 | 등급 |
|---|---|---|
| `RoomExit` | Target Scene이 비어 있음 | 오류 |
| | 그 이름의 씬이 프로젝트에 없음(오타, 아직 안 만든 방) | 오류 |
| | 씬은 있지만 빌드 설정에 없거나 꺼져 있음 | 오류 |
| | 대상 씬에 도착 입구가 없음(직접 적은 ID, 비워 두면 `from_{이 방 이름}`), 있어도 꺼진 오브젝트 아래(런타임 `RoomEntrance.Find`가 꺼진 것은 못 찾는다) | 오류 |
| | 콜라이더가 트리거가 아님, 문(Door)인데 레이어가 `Interactable`이 아님 | 경고 |
| `RoomEntrance` | 같은 방에 ID가 중복됨 | 오류 |
| | Entrance Id가 비어 있음(출구 전용 문에 딸린 입구면 무시해도 됨) | 경고 |
| 씬 | `RoomEntrance`도 `PlayerStart` 태그도 없어 플레이어가 나타날 자리가 없음 | 오류 |
| | 같은 이름의 씬이 프로젝트에 둘 이상(`LoadRoom`이 이름으로 찾는다) | 오류 |
| | World 씬인데 빌드 설정에 없음, `RoomInfo`가 없음 | 경고 |

- **동작 방식**: 씬 하나에서 입구(ID, 꺼짐 여부), 출구, `RoomInfo`, `PlayerStart` 유무만 값으로 뽑는다. 문이 가리키는 씬은 확인하려고 잠깐 추가로 열었다가 바로 닫는다(저장하지 않는다. 이미 열려 있는 씬은 열린 상태를 그대로 쓴다). 추가로 열 때 URP가 `More than one global light` 로그를 남기는데 정상이다(씬마다 전역 조명이 있어서). 로그 마지막 줄에 같은 안내가 붙는다.
- **확인**
  - World 씬 20개 전체 검사: 초원 `Meadow_Start`~`Meadow_Rift`, 허브, 임시 방 3개를 포함한 실제 방은 문제 없음. 열려 있던 `Meadow_Rift`만 검사해도 통과.
  - 시험 씬에서 진짜 문제를 찾았다(오류 4, 경고 9): `Test_Abilities`, `Test_Dialogue`의 잠긴 문 4개가 `Test_RoomA/B`로 가지만 `from_Test_Abilities`, `from_Test_Dialogue` 입구가 없어 `PlayerStart`로 대체된다. `Test_SlimeCompanion`은 빌드 설정에 없다. `Test_ElectricBarrier`, `Test_RoomA`, `Test_RoomB`, `Test_SlimeCompanion`은 `RoomInfo`가 없다. 문에 딸린 빈 Entrance Id 4건은 경고. 시험 씬은 커밋하지 않는 파일이고 시험용이라 **고치지 않았다**.
  - 일부러 틀리게 만든 임시 씬(저장 안 함)으로 각 검사가 잡는지 확인: 빈 대상, 없는 씬, 빌드 미등록, 없는 입구, 직접 적은 입구(맞는 값은 통과, 틀린 값은 오류), 비트리거(`RoomExit.Reset()`이 트리거로 바꾸므로 컴포넌트를 붙인 뒤에 꺼야 재현된다), 문 레이어, 중복 입구, 빈 입구 ID, 꺼진 입구(실제 허브 씬을 메모리에서만 수정), 시작점 없음.
  - 검사 전후로 씬 파일의 수정 시각이 그대로이고, 열린 씬은 활성 씬 하나로 돌아오며 저장하지 않은 변경이 생기지 않는다.
- 아직 안 한 것: `requiredFlagId`와 `requiredFlagId`를 켜는 쪽(`FlagIds` 상수, `FlagPickup`, `restoredFlagId`)의 오타 비교, 도착 입구가 타일 안에 묻혔는지 검사, 명령줄/CI에서 돌리기.

## 3-25. 구멍(Floating Switch)의 부유 잠금 누수 수정 (2026-11-25, 수정 전후를 같은 프로브로 비교해 확인함)

`SwitchLogic`의 제한시간 부유(`StartTimedFloating`)는 `GravityManager`의 부유 락 카운트를 하나 올리고, 타이머가 끝날 때 하나 내렸다. 그런데 타이머가 **중간에 끊기면**(`StopTimedFloatingVisual`) 락을 내리지 않아 카운트가 남았다.
- 재현되는 상황: ① 한 구멍의 타이머가 도는 중에 다른 구멍이나 레이저가 새로 시작 ② 타이머가 끝난 뒤의 종료 카메라 연출 중에 다시 누름 ③ 같은 구멍에 눌림과 레이저가 겹침. 락이 2가 되고 타이머가 끝나도 1이 남아 **부유가 영원히 켜진 채 잠겼고** 수동 스위치가 거부됐다.
- 반대쪽 문제도 있었다: 레이저가 꺼질 때 무조건 락을 하나 내려서, 이미 타이머가 끝난 뒤에 꺼지면 다른 스위치가 쥔 락을 빼앗을 수 있었다.

**수정**(`SwitchLogic.cs`만): 스위치마다 자기가 락을 쥐고 있는지(`_holdsFloatingLock`)를 기억하고 `AcquireFloatingLock()`/`ReleaseFloatingLock()`으로만 건다.
- 스위치마다 락은 **최대 1개**다. 눌림과 레이저가 겹쳐도 두 번 걸리지 않는다.
- `StopTimedFloatingVisual()`이 기본으로 락도 푼다(같은 스위치를 다시 시작할 때만 `false`로 이어 쓴다). 타이머 종료와 레이저 해제도 같은 `Release`를 쓰고, 이미 풀렸으면 아무 일도 없다.
- 새 타이머는 **락을 먼저 쥐고** 이전 타이머를 정리해서, 그 사이 부유가 한 번 꺼졌다 켜지는 깜빡임이 없다.
- 바꾸지 않은 것: `GravityManager`의 락 카운트 API, `TimedFloatingOwner`(`SlimeRiftLink`가 읽음)와 소유자를 정하는 순서, 타이머와 종료 연출의 시간 흐름.

**확인**: `Meadow_Rift`에서 임시 `SwitchLogic` 둘(제한시간 1초로 줄임)을 만들고 레이저는 `SetLaserPower`를 직접 불러 재현했다(`lock` = 부유 락 카운트).

| 시나리오 | 수정 전 | 수정 후 |
|---|---|---|
| 정상: 누르고 한 번 더 눌러 충전, 만료 | 락 1 → 0, 부유 꺼짐 | **같음**(해제와 소유자 정리 시점도 같은 프레임) |
| L1: A 타이머 중 B 레이저 켬, 끔 | 켤 때 락 2, 끈 뒤 **락 1·부유 켜짐으로 고착** | 켤 때 락 1(깜빡임 없음), 끈 뒤 락 0·꺼짐 |
| L2: 종료 연출 중에 A를 다시 누름 | 락 2, 끝난 뒤 **락 1·부유 켜짐으로 고착** | 락 1 유지, 끝난 뒤 락 0·꺼짐 |
| L3: A를 누른 채 A에 레이저 켬, 끔 | 락 2, 끈 뒤 **락 1·켜짐으로 고착** | 락 1 유지, 끈 뒤 락 0·꺼짐 |
| L4: 레이저로 켠 타이머가 끝난 뒤 레이저를 끔 | 락 0·꺼짐 | **같음**(락을 더 빼지 않는다) |

콘솔에는 기존 `RetroForestBackground` 경고뿐이고 컴파일 경고는 늘지 않았다.
- 확인하지 않은 것: 실제 `Last/` 맵의 레이저와 구멍 조합(레이저는 `SetLaserPower` 호출로만 재현), 구멍 오브젝트가 씬 안에서 파괴될 때(쥔 락이 남지만 씬을 불러올 때마다 `GravityManager`가 락을 0으로 초기화하고 구멍을 도중에 파괴하는 코드는 없다).

**`floatingDuration: 40` (결정: 유지)**: `FloatingSwitch.prefab`(`Puzzle/Switch/`)만 40초이고 `Legacy/Inverted Floating Switch`는 20초다. 이 프리팹은 `Last/` 맵 20개 이상이 쓰고 씬에서 값을 덮어쓰지도 않아서, 40초를 전제로 설계된 맵이 있을 수 있다. 기존 맵의 동작을 바꾸지 않기로 했다. 새 탐험형 방은 구멍을 챕터 최종 목표(`RiftPlug`, 타이머 없음)로만 쓰므로 이 값과 무관하다. 구멍 프리팹의 시간을 바꿀 때는 `Last/` 맵에 미치는 영향을 먼저 확인한다(CLAUDE.md 2장에도 적었다).

## 3-26. `GravityManager` 구독 정리 (2026-11-25, 플레이 프로브로 확인함)

`GravityManager.ResetGravityState`는 씬이 로드될 때마다 `OnGravityDirectionChanged`, `OnFloatingStateChanged`를 `null`로 지워서 **모든 구독자를 한꺼번에 끊었다**. 이전 씬의 유령 구독자가 에러를 내지 않게 하려는 안전장치였다. 그런데 `sceneLoaded`는 새 씬의 `Awake`/`OnEnable` **뒤**, `Start` 앞에 불리므로, 그 전에 구독한 대상은 조용히 끊기고(구독했다고 믿는데 이벤트가 안 온다), 해제를 빠뜨린 구독자는 가려졌다.
- 구독자 3곳(`SwitchLogic`, `SinglePlatformLogic`은 `Start`에서 구독하고 `OnDestroy`에서 해제, `PlayerAbilities`는 `OnEnable`/`OnDisable`)은 **이미 스스로 해제하고 있어서 코드를 바꾸지 않았다.** 옛 `PlatformLogic`도 구독자였지만 이 체크아웃에서는 파일이 지워진 상태라 보지 않았다(되살린다면 `OnDestroy`의 해제를 확인한다).
- **바꾼 것(`GravityManager.cs`만)**: `null` 대입 두 줄을 없앴다. 대신 에디터에서만 도는 `WarnAboutLeakedSubscribers()`(`[Conditional("UNITY_EDITOR")]`)가 씬 로드 때 **이미 파괴된 오브젝트의 구독이 남아 있으면** `[GravityManager] ...: 이미 파괴된 오브젝트의 구독이 남아 있다 (클래스.메서드)` 경고를 낸다. 빌드에는 들어가지 않는다.
- **바꾸지 않은 것**: 구독 시점과 해제 위치. `SwitchLogic`, `SinglePlatformLogic`을 `OnEnable`/`OnDisable`로 옮기지 않았다(꺼져 있는 동안 이벤트를 놓쳐 상태가 어긋나서 다시 맞추는 코드가 필요하고, `Last/` 맵의 동작이 바뀔 위험이 이득보다 크다). `SlimeRiftLink`의 폴링도 그대로다(3-21장).
- **확인**(플레이 모드 프로브로 구독자 목록을 리플렉션으로 읽음): 컴파일 경고는 기존 1건뿐.
  - `Meadow_Rift` → `Meadow_Ability` → `Meadow_Rift` 이동에서 방향 구독은 계속 1(`PlayerAbilities`)이고 중복이나 누락이 없다. 파괴된 구독자(ghost)는 0.
  - 일부러 만든 유령 구독자(파괴된 `SinglePlatformLogic`의 핸들러 1개)는 **씬을 불러온 뒤에도 남고**(예전에는 지워졌다) 경고가 정확히 1번 떴다. 실제 씬 전환 4번(`Meadow_Rift` ↔ `Meadow_Ability`, `map1-4`, `map1-8`)에서는 경고 0건이다.
  - 기존 맵: `map1-4`는 방향 구독 10(플레이어 1 + 단일 플랫폼 9), 부유 구독 3(구멍 3). `map1-8`은 방향 10(플레이어 1 + 플랫폼 7 + Inverse 스위치 2), 부유 2(구멍 2). 같은 씬을 다시 불러도 개수가 그대로다(중복 구독 없음).
  - `map1-8` 동작: 방향을 Inverse로 → Inverse 스위치 둘이 켜지고 플랫폼 7개가 전부 뒤집힘. 부유를 켜면 Floating 스위치 둘이 켜짐. 씬을 다시 불러오면 모두 꺼진 원래 상태로 시작하고, 다시 Inverse로 하면 똑같이 반응한다.
- 알아 둘 것: 경고는 에디터에서 씬이 로드되는 순간에만 검사한다. 파괴되지 않은 채 비활성이 되어 구독이 남는 경우는 잡지 못한다(그런 구독자는 파괴될 때 `OnDestroy`에서 풀린다).

## 3-27. `RoomInfo` 연결 확인: BGM, HUD, 일시정지 (2026-11-25, 플레이 프로브로 확인함)

`RoomInfo`가 있는 방에서 BGM, 화면 위 방 이름(`GameplayHUD`), 일시정지 화면의 방 이름이 `RoomInfo`를 따르는지 플레이로 확인했다. `LoadRoom`으로 방을 옮기며 **도착 3.2초 뒤**(크로스페이드 1.5초가 끝난 뒤) 값을 읽었다. 코드는 바꾸지 않았다.

| 방 (`RoomInfo.area`) | BGM | HUD 방 이름 | 일시정지 화면 방 이름 |
|---|---|---|---|
| `Meadow_Rift`, `Meadow_Ability`, `Meadow_Start`(초원) | 챕터 1 곡 `The Forest and the Trees` | 방 이름 | 방 이름(`Meadow_Start`는 아래 문제 2) |
| `Cave_C01`(동굴) | 챕터 2 곡 `Night Cave` | 방 이름 | 방 이름 |
| `PinkMountain_C01`(분홍 산맥) | 챕터 3 곡 `ZigZag` | 방 이름 | 방 이름 |
| `Hub_Village`(허브), `Final_C01`(최종) | 메뉴 곡 `time_for_adventure`(전용 곡이 없어서 설계대로) | 방 이름 | 방 이름 |
| `map1-4`, `map2-1`(`RoomInfo` 없음, 기존 맵) | 이름 규칙 그대로(챕터 1, 2 곡) | `현재 스테이지 : 1-4`, `남은 열쇠 : 1` | 숫자 이미지 |

- HUD의 열쇠 줄은 탐험형 방에서는 열쇠 퍼즐이 없으면 숨고, 기존 맵에서는 보인다.
- 일시정지(`GameManager.SetPaused(true)`)는 시간 정지(`timeScale` 0)와 메뉴 켜짐, 방 이름 표시가 모든 방에서 같았다. 풀면 닫힌다. 방을 옮길 때마다 이름이 갱신된다(HUD는 `sceneLoaded`, 일시정지 UI는 씬마다 새로 만들어져 `Start`에서).
- 확인하지 않은 것: `MainMenu` 같은 `RoomInfo` 없는 비게임 씬에서 HUD가 숨는지, 일시정지의 숫자 이미지가 맞는 숫자인지, 실제 Esc 키 입력(여기서는 `SetPaused` 호출).

**확인 중 찾은 문제 2건**
1. **`BgmManager` 크로스페이드 도중에 원래 곡의 방으로 돌아오면 틀린 곡이 계속 재생됐다. 고쳤다(`BGMManager.cs`).** 허브(메뉴 곡) → 동굴로 가서 곡이 바뀌는 중에 곧바로 허브로 돌아오면 허브에서 `Night Cave`가 계속 재생됐다. 원인은 `PlayIfDifferent`와 `CrossFadeTo`가 "현재 main 곡과 같으면 볼륨만 올리고 끝"이었는데, 크로스페이드 도중의 main은 이미 페이드 아웃 중인 옛 곡이고 진행 중인 `CrossFadeRoutine`을 취소하지 않아서 루틴이 끝나면 동굴 곡이 main이 되는 것이었다. 같은 지역 안의 이동에는 영향이 없고, 지역이 다른 방을 1.5초 안에 들어갔다 나올 때만 생겼다.
   - **수정**: 크로스페이드 루틴이 두 소스(`from`, `to`)를 받는 형태로 바뀌었다. 넘어가는 중에 ① 같은 곡을 다시 요청하면 그대로 둔다(예전에는 곡이 처음부터 다시 재생됐다), ② **원래 곡으로 되돌아오면** 곡을 다시 틀지 않고 지금 음량에서 되살리면서 넘어오던 곡을 내린다, ③ 제3의 곡이면 예전처럼 새 곡으로 갈아탄다. 크로스페이드를 쓰지 않는 즉시 전환(`PlayTemporaryBgm`, 페이드 0)도 진행 중이던 크로스페이드를 취소하면서 넘어오던 곡(`_fadeSource`)을 끈다(예전에는 그 곡이 계속 작게 재생됐다. 시놉시스 컷신이 쓴다). 새 `CancelCrossFade()`가 한다.
   - **확인(플레이)**: 허브 → 동굴 도착 0.2초 뒤 곧바로 허브로 돌아오면 허브 곡(`time_for_adventure` 0.10, 재생 소스 1개)이 유지된다(수정 전에는 `Night Cave`). 초원 곡에서 허브(메뉴 곡)로 넘어가는 중에 동굴로 가는 제3의 곡 전환은 `Night Cave` 0.40, 재생 소스 1개로 끝났다. `PlayTemporaryBgm`으로 같은 프레임에 직접 부른 경로: 같은 곡 재요청은 같은 루틴이라 다시 시작하지 않고, 원래 곡으로 되돌리면 같은 소스에서 재생 시간이 이어지면서(16.4초 → 21.4초) 0.40으로 끝나고 다른 소스는 꺼진다. 즉시 전환은 넘어가는 중에 불러도 재생 소스가 1개뿐이다.
   - 확인하지 않은 것: 시놉시스 컷신(`IntroCutscene`)에서 실제로 곡이 이어지는 모습(`CrossFadeToSceneBgm`, `PlayTemporaryBgm`을 쓰는 유일한 곳). 컴파일과 위 직접 호출만 확인했다.
2. **`Meadow_Start.unity`의 일시정지 UI가 꺼져 있었다. 2026-11-25에 켜고 커밋했다(`3d25df6`).** 씬 안의 `PauseCanvas` 프리팹 인스턴스 루트(`Canvas`)가 `m_IsActive: 0`으로 저장돼 있었다. 씬뷰에서 맵을 고칠 때 캔버스가 가려서 일시적으로 꺼 둔 것이었다. 꺼진 동안 Esc를 누르면 시간은 멈추는데 일시정지 화면이 뜨지 않고 방 이름도 갱신되지 않는다. **맵을 고치려고 다시 끄면 커밋하기 전에 켠다**(씬 파일에서 `4787517875347460486`을 대상으로 한 `m_IsActive`가 `1`이어야 한다).
3. **HUD 방 이름이 길면 왼쪽이 잘렸다. 고쳤다(`HUDCanvas.prefab`).** 방 이름 라벨(`StageText`)이 화면 중앙 기준으로 왼쪽 190칸 지점(1920x1080 기준)에 **가운데 정렬**돼 있어서, 글이 380칸(36pt로 약 11글자)보다 길면 왼쪽 화면 밖으로 잘렸다(`초원 끝 (거꾸로 발바닥)`의 첫 글자). 라벨을 **화면 왼쪽 위 기준 + 왼쪽 정렬**로 바꿨다(앵커 (0,1), 피벗 (0,0.5), 위치 x 48, 폭 900. 세로 위치는 그대로). 씬과 다른 프리팹에는 이 라벨의 덮어쓴 값이 없어서 이 프리팹 한 곳만 고쳤다. 확인(플레이): 방 이름 7곳(짧은 이름부터 `초원 끝 (거꾸로 발바닥)`까지)과 기존 맵 `map1-4`, `map2-1`의 `현재 스테이지 : N-N`이 모두 한 줄이고 왼쪽 끝이 64px(화면 2560 기준)이며, 오른쪽 열쇠 줄과 겹치지 않는다. 기존 맵의 라벨은 가운데 정렬 때보다 약 39px 오른쪽에서 시작한다.

## 3-28. 초원 확장: 갈림길과 퍼즐 방 (2026-11-25, 키 입력 봇으로 이동 흐름 확인, 퍼즐 자체는 사람이 풀어 봐야 함)

초원이 한 줄(튜토리얼 → 회랑 → 능력 방 → 틈 방)이라 단출해서 분량을 늘리는 작업의 첫 조각이다. **결정(사용자)**: ① 분량은 **갈림길 + 기존 퍼즐 방 혼합**(새 통로 방 2~3개와 기존 `map1-x` 퍼즐 4~8개를 복제해 가지로 붙임, 설계서 6.2장) ② 비밀 방 **보상은 나중에**(길과 방만 먼저, `FlagPickup` 자리는 비움) ③ 비밀 길을 여는 능력은 **중력 반전 + 챕터 2 능력 자리 예약**.

```
허브 중턱 초원 문 → Meadow_C00 갈림길 ── (높은 발판 위의 문) → Meadow_P01 (map1-2 복제)
                        └─ (오른쪽 문) → Meadow_C01 긴 회랑 → Meadow_Ability → Meadow_Rift → 허브 지름길
```
(`Meadow_C01`의 왼쪽 문, 틈 방의 지름길도 이제 갈림길을 거친다. 3-14, 3-15, 3-18, 3-20장의 `Meadow_C01`, `from_Meadow_C01` 표기는 이 변경 전 값이다.)

**코드 (공통, 퍼즐 방을 더 만들 때 그대로 쓴다)**
- `FlagIds.PuzzleSolved(sceneName)`(`Corgi.Core`): `puzzle_{씬 이름}_solved` ID를 만든다. EditMode 테스트 3개(기존 64 + 3 = **67개 통과**).
- `PuzzleRoomLink`(`Assets/01_Scripts/Room/`): 기존 퍼즐 맵의 보상 문(`ClearDoor`)과 같은 오브젝트에 붙인다. 열린 문에 들어가면 해결 플래그를 켜고 `returnScene`(입구 ID를 비우면 `from_{이 방}`)로 돌아간다. **이미 푼 방에 다시 들어오면 문이 연출 없이 처음부터 열려 있다**(퍼즐 오브젝트는 들어올 때마다 초기화되고 플래그만 남는다. 열쇠도 다시 놓이지만 문은 열려 있다). `ClearDoor.nextSceneName`(일방통행)을 대신한다.
- `ClearDoor.OnTriggerEnter2D`: `PuzzleRoomLink`가 있으면 거기로 넘기고 끝낸다(8줄 추가). 링크가 없는 기존 맵은 동작이 그대로다.
- `StageValidator`: `PuzzleRoomLink`도 출구로 검사한다(메시지 앞이 `PuzzleRoomLink '...'`). 돌아갈 방 이름이나 입구 ID를 일부러 틀리게 해서 오류로 잡히는 것을 확인했다(저장하지 않음).

**방**
- **`Meadow_C00` 갈림길**(신규, `Template` 기반): 안쪽 64 x 16칸, 바닥 윗면 y=0. 왼쪽 문(x=4, 허브, 도착 입구 `from_Hub_Village`), 표지판(x=9.5), 세이브 포인트(x=14, `save_meadow_c00`), 일방통행 발판 `platform3` 5개를 한 칸씩 오르면 높은 발판(타일, 윗면 y=6, x 27~39)에 퍼즐 방 문(x=34), 아래 길(바닥)을 따라 오른쪽 끝 문(x=60, 회랑 `Meadow_C01`)과 표지판("아래 길은 톱날 투성이다. 위쪽의 길로 가자"). 숲 배경, 나무와 덤불과 바위 장식 19개. `RoomInfo`는 초원, "초원 갈림길", 능력과 번짐 허용(기본).
- **`Meadow_P01` 퍼즐 방**(`map1-2` 복제): 상자 밀기, 구멍 2개, 열쇠 3개. 원래 첫 구상은 `map1-1`이었으나 그 맵은 이동, 점프, E 안내판이 있는 **기존 튜토리얼**이라 튜토리얼 1, 2와 겹쳐서 `map1-2`부터 쓴다. 변환 절차(다른 퍼즐 방도 같다):
  1. 씬을 `World/01_Meadow/`로 복제(원본은 그대로). 2. 안내 슬라임 NPC(`NPCGuideLogic`)를 지운다(이 세계에서는 슬라임이 동료라 대사가 겹친다). 안내판 중 이야기가 맞는 것(상자 힌트 2개)은 남겼다. 3. `PuzzleRoom/RoomInfo`: 초원, "초원 퍼즐 1", **점프력 보너스 켬**(기존 구멍 퍼즐은 ×1.3을 전제로 설계됨), **중력 반전과 번짐 금지**. 4. 시작 지점 왼쪽에 `OpenDoor`(갈림길로 돌아가는 문, 도착 입구 `from_Meadow_C00`). 5. `ClearDoor`에 `PuzzleRoomLink`(돌아갈 방 `Meadow_C00`, 입구는 `from_Meadow_P01`). 6. 구멍(Floating)의 `requiredFlagId`에 슬라임 합류 플래그를 넣는다(허브를 건너뛰면 안내 대사가 뜬다). 7. 빌드 설정 등록과 방 검사.
- **재배선**: 허브 `Door_ToChapter1` → `Meadow_C00`(도착 입구는 `from_Meadow_C01`에서 `from_Meadow_C00`으로 이름을 바꿈), `Meadow_C01`의 `Door_ToHub` → `Door_ToMeadowC00`(대상 `Meadow_C00`, 도착 입구 `from_Meadow_C00`), 틈 방 지름길 문의 직접 지정 입구 → `from_Meadow_C00`.

**확인**(키 입력 봇, 플레이): 허브 문 → 갈림길 도착 (4, 0.6) → 발판 5개를 차례로 올라(코기 중심 y가 1.6, 2.6, … 5.6) 높은 발판(중심 y 6.62)에 서서 문 E → 퍼즐 방 도착 (−31.5, −3.4). `RoomInfo`(초원 퍼즐 1, 반전 금지, 번짐 금지, 점프 보너스 켬)와 열쇠 3개와 문 닫힘 확인. 열쇠를 3번 `AddKey` → 문 열림 → `ClearDoor`에 들어가면 `puzzle_Meadow_P01_solved`가 켜지고 갈림길의 퍼즐 문 앞 (34, 6.6)으로 돌아온다. 다시 들어가면 문이 처음부터 열려 있다. 시작 문으로 나가 갈림길로, 갈림길 → 회랑 → 갈림길 → 허브 왕복도 도착 위치가 모두 맞다. `Validate All Rooms`에서 새 방의 오류 없음(남은 13건은 기존 테스트 씬).

**만들면서 알게 된 것(함정)**
- `platform3`(일방통행 발판): `SinglePlatformLogic`이 시작할 때 콜라이더를 루트 위로 옮겨서 **윗면 = 루트 y + 0.23**, 가로는 루트 x−0.5 ~ x+2.5다(에디터에서 프리팹만 놓았을 때의 값과 다르다). 윗면이 정수가 되게 루트 y를 (윗면 − 0.23)에 둔다. 한 칸씩 위로, 가로로 1칸 겹치게 놓으면 점프로 오른다.
- 숲 배경(`RetroForestBackground`)의 메시 정렬 순서가 0이라 장식(나무, 덤불)을 음수 정렬 순서로 두면 배경에 가려진다. 장식을 넣을 때 배경의 정렬 순서를 −10으로 바꾼다(허브와 같은 방식). 3-50장에서 배경 프리팹 자체를 −100으로 내려 이제는 바꾸지 않아도 된다.
- 장식 프리팹(`Tree1/2`, `Bush1/2`, `Rock1~3`, `TreeStump`)은 **중심 피벗**이다(바닥 + 높이/2에 놓는다). 1칸짜리 표지판과 세이브 포인트는 바닥 윗면 + 0.45~0.5, 문은 바닥 + 1.5.
- 퍼즐 방의 색 상태: `RoomInfo`가 있어도 기본 회색화는 0.5(`worldGreyscaleBlendInInnerWorld`)라 알록달록한 기존 맵 그림은 회색 50%로도 색이 남아 보인다. 문제가 아니다.

**아직 안 한 것(다음)**: 갈림길의 나머지 가지 `Meadow_P02`(`map1-3`), 두 번째 갈림길 `Meadow_C02`와 `P03`, `P04`(`map1-4`, `map1-5`). 각 방은 안내판 문구(예: `map1-3`의 "[ Y ] 키로 리셋"은 지금 R)와 안내 슬라임 대사를 점검한다. **비밀 길**(보상 없이 길만): 갈림길 천장의 틈(중력 반전으로 걸어 올라가는 비밀 방), 챕터 2 능력용 "금이 간 벽/바닥" 표식 자리(능력 이름은 미정). P01을 사람이 직접 풀어 보기(퍼즐 자체와 구멍 20초는 이번에 확인하지 않았다), 퍼즐 방에서 번짐을 쓸 수 없다는 안내.

## 3-29. 동굴(챕터 2) 방 틀 (2026-11-25, 봇으로 이동과 진행 흐름 확인, 퍼즐과 함정은 비어 있음)

사용자가 씬을 직접 손볼 것이라 **바로 플레이되고 고치기 쉬운 틀**만 만들었다(연결된 방, 문과 입구, 플래그, 조명, 체크포인트, 단순한 지형). 레퍼런스: 다크소울 3 불사자의 거리(긴 내리막 거리, 위/아래 두 길, 화톳불, 반대편에서 여는 지름길)와 동굴이야기 카즈마(갇힌 이가 있는 잠긴 오두막을 열려고 재료 3개를 모은다).

```
[Meadow_Start 2] ─ C01 야영지 ─ C02 망자의 거리 ─ C03 광장(잠긴 오두막)
                    ▲ 지름길(C03의 빗장으로 열림)─┘   ├ P01/P02/P03 (재료 A/B/C)
                                                      └ (갇힌 이 구출 후) Cave_Ability → Cave_Rift → 허브 지름길
```

| 씬 (`World/02_Cave/`) | 안쪽 크기 | 내용 |
|---|---|---|
| `Cave_C01` (임시 방 교체, GUID 유지) | 36×14 | 야영지. 화톳불, 문 3개(튜토리얼 2, C02, 지름길) |
| `Cave_C02` | 104×24 | 윗길(윗면 y=12, x 0~49)과 그 아래 아랫길(y=0). 윗길 중간(x 38~40)에 낙하 구멍, x 50~61은 골짜기(오른쪽으로 오르는 계단 12개), x 64~74는 내려가는 계단. 골짜기 바닥에서 왼쪽이 아랫길(막다른 곳). 단차는 모두 1칸이라 능력 없이 지난다 |
| `Cave_C03` | 72×16 | 광장. 화톳불, 지름길 빗장(x 15.5)과 문(x 19.5), 오두막과 갇힌 이(x 31~38), 재료 방 문 3개(x 45.5/51.5/57.5), 능력 방 문(x 67.5) |
| `Cave_P01`~`P03` | 40×14, P03은 40×20 | 재료 방. 문 하나가 입구 겸 출구, 끝에 재료. P01 평지+낮은 블록, P02 계단 3칸+높은 단, P03 계단 12칸 |
| `Cave_Ability` | 48×20 | **능력 슬롯(빈 방)**. 계단 6칸 위 알코브에 `SLOT_AbilityPickup`, 지금은 알코브의 문이 `Cave_Rift`로 간다 |
| `Cave_Rift` | 80×14 | 종합 시험 슬롯 3개, `RiftPlug`(x 72.5), 막은 뒤 열리는 허브 지름길 문 |

**진행 장치와 플래그** (`FlagIds`, 새 코드는 `KeyItemPickup` 하나뿐이고 나머지는 기존 부품 조합)
- 재료: 재료 방 끝의 `KeyItemPickup`이 `item_cave_part_a/b/c_collected`를 켠다(영구, 획득 문구, 방에 다시 들어와도 숨음).
- 오두막: `FlagGate`가 재료 3개가 모이면 창살을 치우고 표시등 3개를 켠다. 창살 충돌체는 **방 높이 전체**라 중력 반전으로 넘을 수 없다.
- 갇힌 이: `NpcDialogue` 3단계(구출 / 구출 후 / 갇힘 힌트). 재료 3개가 모인 뒤 대화하면 `npc_cave_captive_freed`가 켜져 능력 방 문(`GatedDoor`)이 열린다.
- 지름길: C03의 빗장(`NpcDialogue`)을 E로 풀면 `door_cave_shortcut_open`이 켜져 C03와 C01의 `GatedDoor`가 둘 다 열린다. 화톳불 근처라 저장하고 쓴다.
- 틈: 새 프리팹 `World/Rift/RiftPlug.prefab`(`Meadow_Rift`의 틈을 복제, 씬은 건드리지 않음)에 `restoredFlagId`=`area_cave_restored`. 막으면 동굴 방이 영구 컬러가 되고 허브 지름길 문(입구 `from_Meadow_Start 2`, 허브 가운데 문 앞)이 열린다.

**방 구조(고칠 때 기준)**: `{씬 이름}Root` 아래 `Doors`, `Checkpoints`, `Signs`, `Decor`, `Lights`, `Hazards`, `Puzzle`, `Slots`, `RoomInfo`. 지형은 `RootGrid/WallTilemap`에 `RetroCave_rules_0` 룰 타일(벽 두께 3, 바닥 윗면 y=0). `Slots` 아래 `SLOT_*` 빈 오브젝트가 채울 자리다: `SLOT_Gap_UpperLane`, `SLOT_Hazard_Street`, `SLOT_StreetReward`, `SLOT_Hazard_Descent`(C02), `SLOT_Plaza_Decor`(C03), `SLOT_Puzzle`(P01~P03), `SLOT_AbilityPickup`, `SLOT_AbilityExit`, `SLOT_AbilityTest`(Ability), `SLOT_TestSection1~3`(Rift). 조명은 `Global Light 2D` 0.5(구 `map2-x`는 0.3)에 `Torch`. 카메라 경계는 `cinemachine/CameraBoundary`의 `BoxCollider2D` 하나(방 크기와 같음). 입구 ID는 `from_{출발 씬}`, 체크포인트는 `save_cave_{방}_{a,b,..}`.

**도구** `Assets/01_Scripts/Editor/CaveRoomScaffold.cs`(에디터 전용)
- 메뉴 `Tools/Corgi/Cave/Build Chapter Frame`: 위 8개 방을 만든다. **이미 있는 씬은 건너뛴다**(예외: 루트에 `PlaceholderRoom`이 있는 `Cave_C01`만 교체). 같은 이름의 씬이 다른 폴더에 있으면 만들지 않는다. 빌드 설정에 등록한다. 방을 고친 뒤 다시 눌러도 덮어쓰지 않는다.
- 메뉴 `Tools/Corgi/Cave/New Cave Room...`: 이름, 폭, 높이, 좌우 문 대상으로 같은 구조의 빈 방을 하나 만든다(`NewCaveRoomWindow.cs`). 대상 방에는 `from_{이 방}` 입구가 있어야 한다.
- 메뉴 `Tools/Corgi/Cave/Make RiftPlug Prefab`: 틈 프리팹이 없을 때 `Meadow_Rift`에서 만든다(위 빌드가 자동으로 부른다).
- 임시 그림은 기존 스프라이트다: 오두막 `HubProps/hut_a`, 갇힌 이 `flashlight`, 재료 `TutorialProps/jar`, 빗장 `crate`, 창살 `sealed_door`, 표시등 `gem_cave`.

**확인한 것**(플레이 모드 봇, `SetMoveInput`/`OnInputJump`/`OnInputInteract` 직접 호출): `Validate All Rooms` 새 오류 없음(기존 시험 씬의 오류 4, 경고 9 그대로). 튜토리얼 2의 동굴 문 → `Cave_C01`(도착 (3.5, 0.62)), `Cave_C02`를 능력 없이 입구 → 낙하 구멍 → 아랫길 → 골짜기 계단 → 윗길 → 내려가는 계단 → 출구까지(20.5초), 윗길만으로 골짜기를 건너 출구까지도 통과, C02 출구 → C03 도착, C03에서 갇힌 이(갇힘 단계, 플래그 변화 없음), 빗장(지름길 문이 잠김 → 풀림, 잠긴 문에서 E는 대화창), 재료 3개 → 오두막 열림(창살 사라짐, 표시등 3개) → 갇힌 이 구출(`npc_cave_captive_freed`, 능력 방 문 열림), P01~P03 끝의 재료 획득과 재입장 시 숨김, Ability 알코브 문 → `Cave_Rift`, 틈 막기(`area_cave_restored`, 동굴 회색화 0, 허브 0.667)와 허브 지름길 문 → `Hub_Village`(도착 (0, 0.62)), 지름길로 C01 → C03(도착 (19.5, 0.62)), 체크포인트 접촉 후 사망 시 그 자리 부활.

**알아 둘 것**
- 능력 방은 비어 있다. 능력이 정해지면 `AbilityIds`와 `AbilityCatalog`에 한 줄씩 더하고 `AbilityPickup_GravityFlip`을 복제해 `SLOT_AbilityPickup`에 놓고, 알코브의 문을 `SLOT_AbilityExit` 쪽으로 옮겨 능력으로만 닿게 한다.
- 대사, 갇힌 이의 정체(허브 손전등으로 할지)는 전부 임시다. 지형은 단순한 직사각형 채움이라 타일맵을 다시 칠해도 된다.
- 씬 이름을 바꾸면 재료의 "먹음" 기록(`PersistentId`)이 풀린다. 이름을 정한 뒤에 쓴다.
- 도구가 `Meadow_Rift`가 열려 있을 때 틈 프리팹을 만들면 그 씬이 수정됨(*)으로 보일 수 있다. 저장하지 않는다.
- 아직 안 한 것: 구간별 퍼즐과 함정(톱날, 낙석, 전기벽, 번짐 사물), 전용 그림과 효과음, 챕터 2 능력, 틈 방의 종합 시험, 난이도 조정(손으로 해 보기), 이어하기 연결.

## 3-30. 균열 바닥 `CrumblingFloor` (2026-11-25, 시험 씬 `Test_CrumblingFloor`에서 봇으로 확인함)

코기가 위에 올라서면 시간차를 두고 무너지는 발판이다(동굴 시작 부분의 함정 등). **전용 도트 그림을 직접 그려 넣는 오브젝트 시리즈의 첫 번째**다. 동굴 씬에는 아직 놓지 않았다(아래가 어떻게 되는지는 방에서 정한다).
- **프리팹** `Assets/04_Prefabs/Prefabs/Puzzle/CrumblingFloor/CrumblingFloor.prefab`. 씬에 놓고 인스펙터에서 `Width`(칸 수, 기본 3)를 정한다. 루트가 그림의 중심이라 **홀수 폭은 칸 중심(x.5), 짝수 폭은 칸 경계에 놓고**, 윗면이 옆 바닥 타일과 같은 높이가 되도록 y도 격자에 맞춘다(y는 `-0.5`처럼 칸 중심). 레이어는 Ground, 그림 1칸(16x16)을 `Tiled`로 늘린다.
- **동작**: 올라서면(중력 방향 기준: 반전 중에는 천장에 선 것도 올라선 것) 균열 단계가 0→1→2로 진행하고 `Crumble Delay`(기본 **0.5초**) 뒤 콜라이더가 꺼지며 조각이 떨어진다. 균열이 진행되는 동안은 아직 서 있을 수 있다. 중간에 내려와도 **기본은 그대로 무너진다**(`Cancel If Left`를 켜면 취소되고 다시 밟으면 처음부터). 아래에서 점프로 부딪치기, 옆면에 닿기, 옆 타일에서 스치기는 무시한다. 상자는 기본 무시(`Trigger By Cube`). `Respawn Seconds`(기본 0 = 방을 다시 열 때까지 무너진 채)를 정하면 그 시간 뒤 다시 생긴다. 코기나 상자(움직이는 물체)가 그 자리에 있으면 **비킬 때까지 기다린다**. 죽거나 방을 다시 열면 처음 상태다(`PersistentId` 안 씀).
- **기본값 0.5초의 이유**: 코기는 달리면 초당 5칸이라 3칸 폭을 멈추지 않고 건너면 약 0.65초 걸린다. 0.7초 이상이면 달려서 건너 버리고(처음 값 0.7초로 시험해 확인함), 0.5초면 달리는 코기도 떨어진다. 함정이 아니라 "건너는 구간"으로 쓰려면 지연을 늘리거나 폭을 줄인다.
- **연출**: 그림만 1/16 단위로 떨림(콜라이더 루트는 안 움직임), 시작과 붕괴 때 먼지(`LandGroundParticle`), 붕괴 때 조각 3종이 **중력 방향으로** 떨어짐(반전 중이면 위로. Rigidbody가 없어 코기와 충돌하지 않음), 약한 카메라 흔들림(`CinemachineImpulseSource`), 효과음(임시: 시작 `LoftSand`, 붕괴 `LoftImpact`, 인스펙터에서 바꾼다). 시간은 `Time.deltaTime`이라 일시정지와 대화창에서 멈춘다.
- **방 설계 메모**: 무너진 구멍 아래에 아무것도 없으면 `RoomBoundsGuard`가 방 경계 밖에서 약 2초 뒤 입구 부활시킨다. 낮은 길을 두려면 아래에 바닥을, 즉사 함정으로 쓰려면 `KillTilemap`을 둔다. 스크립트나 `UnityEvent`로 직접 시작하려면 `StartCrumbling()`.
- **그림** `Assets/02_Resources/Sprites/Props/CrumblingFloor/`: `crumble_floor_0..2`(균열 단계. 0은 평소에도 균열이 읽히고, 1은 갈라짐과 보라 비침, 2는 곧 무너짐), `crumble_chunk_a/b/c`(조각). 동굴 타일 `RetroCave_7`(얇은 바닥)을 그대로 바탕으로 해서 **동굴 바닥과 이음새 없이 이어진다**(순검정 외곽선, `#202020` 본체, `#2A343B` 얼룩, `#4D5F6A` 하이라이트, 균열 틈의 보라 `#704770`). 생성기 `Tools/sprite_gen/make_crumbling_floor.py`(`python -B make_crumbling_floor.py <출력 폴더> [미리보기.png]`), 프리팹 생성 메뉴 `Corgi/Setup Crumbling Floor`(임포트 설정과 프리팹. 다시 실행하면 프리팹을 새로 만든다).
- **코드**: `Core/CrumbleCycle.cs`(엔진에 의존하지 않는 시간 흐름. EditMode 테스트 15개 → 전체 **82개 통과**), `Entity/Platform/CrumblingFloor.cs`, `Editor/CrumblingFloorSetup.cs`.
- **확인한 것**(시험 씬 `World/_Test/Test_CrumblingFloor`, 빌드 설정 등록): 서면 0.02초에 시작해 0.50초 뒤 무너지고 코기가 구덩이 바닥까지 떨어짐, 균열 단계 0→1→2 진행, 달려서 건너려 해도 잡힘, 잠깐 밟고 내려도 무너짐, `Cancel If Left`는 내려오면 취소되고 다시 밟으면 0.51초에 무너짐, 복구는 3초 뒤이고 틈에 움직이는 물체가 있으면 4.6초가 지나도 복구하지 않다가 비키자 바로 복구되며 복구 뒤 다시 밟으면 또 무너짐, 아래에서 점프해 부딪쳐도 옆면으로 걸어 부딪쳐도 무너지지 않음, 상자는 기본 무시하고 `Trigger By Cube`를 켜면 무너짐, 중력 반전으로 천장 조각 아래면에 서면 무너지고 조각이 위로 떨어짐, 일시정지하면 균열 진행이 멈췄다가 풀면 이어짐, 방을 다시 열면 처음 상태. 게임 화면으로 동굴 바닥 옆에서 단계 0과 단계 2를 확인함.
- **만들면서 찾은 것**: Unity는 **꺼진 콜라이더의 `bounds`를 빈 값으로 돌려준다.** 복구 때 겹침 검사를 `_box.bounds`로 하면 틈에 있는 코기를 못 보므로 위치와 크기를 직접 계산한다(`IsOccupied`). `OnValidate`에서 타일 그림 크기를 바꾸면 Unity가 경고하므로 `delayCall`로 한 박자 늦춰 맞춘다(`ElectricBarrier`와 같은 방식).
- 아직 안 한 것: 조각마다 다른 균열 무늬(지금은 한 칸 그림이 반복됨), 연쇄 붕괴(옆 조각이 이어서 무너짐), 전용 효과음, 동굴 씬에 배치, 직접 손으로 해 보며 지연과 폭 조절. 배경 장식과 다른 기능 오브젝트는 같은 구성(`Tools/sprite_gen` + `Corgi/Setup ...`)으로 이어서 만든다.

## 3-31. 숲 배경 장식: 작은 나무, 그루터기, 고목, 잎 더미 (2026-11-25, 게임 화면에서 기존 장식과 나란히 놓고 확인함)

기능이 없는 **배경 장식 프리팹 5개**다. 기존 장식(Grasslands 시트의 `Tree1/2`, `Bush`, `TreeStump`)과 같은 화풍으로 직접 그렸다. 사용자가 원한 "작은 나무, 나무 그루터기, 엄청 큰 고목, 잎사귀 무더기"에 해당한다.

| 프리팹 (`Assets/04_Prefabs/Prefabs/World/Decor/`) | 그림 크기 | 월드 크기(유닛) | 소팅 오더 | 설명 |
|---|---|---|---|---|
| `ForestAncientTree` | 96x160 | 12 x 20 | −4 | 고목. 넓게 퍼진 뿌리, 옹이구멍, 이끼, 긴 가지 3개, 잎 없는 마른 가지 그루터기 4개, 무거운 수관 |
| `ForestSmallTree` | 26x38 | 3.3 x 4.8 | −3 | 둥근 수관의 어린 나무(기존 `Tree2`보다 작다) |
| `ForestStump` | 28x20 | 3.5 x 2.5 | −2 | 나이테가 보이는 잘린 그루터기 |
| `ForestLeafPile_A` / `_B` | 36x14 / 22x9 | 4.5 x 1.8 / 2.8 x 1.1 | −2 | 낙엽 더미. 초록 위주에 갈색과 주황이 섞였다. 크기가 다른 두 가지 |

- **기존 장식과 맞춘 것**: 8 PPU(기존 `Decor.png`와 같다. 16 PPU인 Retro 소품보다 도트가 두 배 크고, 같은 방에 놓으면 기존 `Tree1/2`와 도트 크기가 같다), 초록 3톤(`#1EBC73`, `#239063`, `#165A4C`), 어두운 회색 윤곽 `#313638`(검정이 아님. 빛이 오는 왼쪽 위는 끊어서 가볍게), 갈색 3톤(`#9E5639`, `#6E3027`, `#412429`), 잎을 2~3px 덩어리로 칠하고 어두운 점을 섞는 표현, 빛은 왼쪽 위.
  - 새로 더한 색은 둘이다: 그루터기 윗면의 연한 나무색 `#C98E62`, 잎 더미의 주황 `#C9792E`.
- **쓰는 법**: 프리팹을 씬에 놓고 **바닥 타일 윗면의 y에 놓는다**. 피벗이 그림의 **바닥 중앙**이라서(기존 장식은 중심 피벗이라 높이/2를 더해야 했다) 놓은 자리에 그대로 서 있다. 충돌이 없고 소팅 오더가 음수라서 타일맵(0), 코기, 발판 뒤에 그려진다. 큰 것이 더 뒤(더 작은 값)다. 머티리얼은 `Sprite-Lit-Default`라 방의 조명(어두운 동굴 등)을 받는다(기존 장식은 조명을 안 받는 기본 머티리얼이라 어두운 방에서 혼자 밝게 뜬다). 고목이 너무 크면 인스턴스의 Scale로 줄인다(도트가 번지지 않게 0.5나 1.5처럼 정수비에 가깝게).
- **그림 생성**: `Tools/sprite_gen/make_forest_decor.py`(`python -B make_forest_decor.py <출력 폴더> [미리보기.png]`, 출력 `Assets/02_Resources/Sprites/Props/ForestDecor/`), 프리팹과 임포트 설정은 메뉴 `Corgi/Setup Forest Decor`(`ForestDecorSetup.cs`. 다시 실행하면 프리팹을 새로 만든다). 생성기는 고정 시드라서 다시 돌려도 같은 그림이 나온다. 모양을 바꾸려면 생성기의 `make_*` 함수나 시드를 고친다.
- **확인한 것**: `Meadow_C00`(기존 `Tree1/2`, `Bush`, `TreeStump`가 있는 방)에 임시로 놓고(저장하지 않음) 게임 화면으로 비교했다. 바닥 윗면에 정확히 서고, 기존 나무와 도트 크기가 같고, 타일맵과 발판 뒤에 그려진다. 고목은 화면 높이(14유닛)를 넘는다.
- **알아 둘 것**: 숲 배경이나 중립 지역이 아니라 **초원 전용 색**이다(초록). 동굴 같은 어두운 지역에는 맞지 않는다. 지역마다 색을 바꾼 변형(분홍 산맥의 분홍 잎, 가을 낙엽)이 필요하면 생성기의 `LEAF_*` 팔레트만 바꿔 같은 형태로 다시 만들면 된다.
- 아직 안 한 것: 흔들리는 잎이나 떨어지는 낙엽 같은 움직임, 풀, 꽃, 덩굴, 고목의 속이 빈 곳에 들어가는 연출, 지역별 색 변형.

## 3-32. 이벤트 관리: 플래그 보고서와 `StoryEvent` (2026-11-25, EditMode 109개, 시험 씬 `Test_StoryEvent`의 키 입력 봇으로 확인함)

배경: 상태(플래그)는 `GameFlags` 한 곳이지만 이벤트(대사 → 이동 → 플래그 → 토스트 같은 연출 순서)는 `SlimeMeeting`(250줄), `RiftPlug`(318줄) 등이 각자 코루틴으로 짜서, 이동 잠금과 `OnDisable` 정리, "이미 했으면 숨김"이 이벤트마다 복사돼 있었다(3-21장의 잠금 누수가 두 곳에서 따로 났다). 설계서 7.7의 액션 목록은 `setFlagAfter`만 구현돼 있었다. **결정(사용자)**: 범위는 "플래그 목록·검사 + 연출 실행기", 기존 `SlimeMeeting`, `RiftPlug`, `AbilityPickup`, `NpcDialogue`는 그대로 두고 새 이벤트부터 새 틀을 쓴다. Timeline/카메라 편집기는 하지 않는다.

**플래그 표식과 보고서**
- `[FlagId(FlagRole.Requires/Forbids/Sets)]`(`Core`): 플래그 ID를 담는 string, string[] 필드의 표식. 붙인 곳: `RoomExit`, `SwitchLogic.requiredFlagId`, `RiftPlug.restoredFlagId`, `NpcDialogueStage`의 세 필드, `FlagGate`, `KeyItemPickup`, `FlagPickup`, `AbilityPickup.abilityId`, `StoryEvent`와 `SetFlagStep`, `GrantAbilityStep`(직렬화 이름과 값은 그대로라 씬, 프리팹 수정 없음). `FlagIdDrawer`가 인스펙터에 FlagIds/AbilityIds 드롭다운을 보여 주고 목록에 없는 값에는 노란 경고를 띄운다. **새 플래그를 `FlagIds`에 const로 추가하면 드롭다운과 보고서에 자동으로 따라온다.**
- 메뉴 `Tools/Corgi/Flags/Report`(`FlagReport`): World 씬(`_Test` 제외), 프리팹, 코드(`GameFlags.Set/Has(FlagIds.X)`, `PlayerAbilities.Grant/Has(AbilityIds.X)`를 정규식으로)를 훑어 `specs/002-exploration-structure/flag-report.md`(플래그 → 켜는 곳 / 읽는 곳)와 콘솔 경고를 만든다. `Validate All Rooms` 끝에서도 경고만 돈다. 판단은 엔진과 무관한 `FlagUsageAnalyzer`(`Core`)가 한다: 경고는 켜는 곳 없는 조건, `FlagIds`에 없는 값(비슷한 값을 추천), ID 규칙 위반이고, 정보는 켜기만 하고 안 읽음, 선언만 있음이다.
- 처음 돌렸을 때 실제로 잡힌 것: `area_pinkmountain_restored`(허브 봉인과 담요 주민이 읽는데 켜는 곳이 없음. 분홍 산맥 틈 방이 아직 없어서 정상). 한계: 코드는 정규식이라 변수로 넘기는 호출은 빠지고, 코드에 Set/Grant가 없는 규칙(색 번짐은 슬라임 합류로 자동 획득)은 `FlagReport.AddImplicitSetters`에 한 줄씩 더한다.

**`StoryEvent`** (`Assets/01_Scripts/Story/`)
- 이벤트 하나 = `StoryEvent` + 자식 오브젝트의 `StoryStep`들(하이어라키 순서대로 실행, 단계를 꺼 두면 건너뜀). 트리거: `Interact`(E), `Enter`(트리거 콜라이더), `FlagOn`(조건이 "안 맞다가 맞게 되는" 순간 한 번, 방에 들어올 때 이미 맞아도 한 번), `RoomStart`(플레이어가 생성되기를 기다림), `Manual`(`Play()`). 조건 `requiresFlags/forbidsFlags`(`FlagCondition`), `once = Persistent`(`PersistentId`)와 `hideWhenDone`, `onFinished`.
- **끝까지 실행했을 때만 기록한다.** 도중에 끊기면(방 이동, 오브젝트 꺼짐) 다음에 처음부터 다시 하므로 단계의 플래그 켜기는 여러 번 실행돼도 안전해야 한다.
- 실행기가 맡는 것: 시퀀스 전체의 이동 잠금(`LockMovement(this)`)을 정상 종료, 오브젝트 꺼짐, 방 이동 어느 쪽에서든 풀기, 같은 이벤트의 이중 시작 방지, 한 단계의 예외는 로그만 남기고 다음 단계로, 대화창이 열리지 못해도 멈추지 않기. Interact에서 조건이 안 맞으면 `IInteractionGate`로 막혀 `InteractionDialogue`의 막힘 문구나 `blockedFallbackLine`이 뜬다.
- 기본 단계(`Story/Steps/`): `DialogueStep`(대화창이 닫힐 때까지), `ToastStep`, `SetFlagStep`, `GrantAbilityStep`(처음 얻을 때만 안내 문구와 멈춤, 효과음과 반짝임은 `onGranted`에 연결), `WaitStep`, `ActivateStep`, `UnityEventStep`(탈출구). 새 단계는 `StoryStep`을 상속해 `Run`을 구현한다. `ClearFlagStep`은 쓸 곳이 없어 만들지 않았다.
- **새 이벤트는 이것으로 조립하고 전용 스크립트를 새로 만들지 않는다.** Interact가 아닌 이벤트는 Interactable 레이어에 두지 않는다(E의 "가장 가까운 대상" 탐색이 다른 대상을 가린다. 플레이 시작 때 에디터에서 경고한다).
- 시험 씬 `World/_Test/Test_StoryEvent`(`Test_Dialogue` 복제, 빌드 설정 등록): S1 Interact, S2 조건(F3), S3 Enter + 영구 + 능력, S4 FlagOn(F6), S5 3초 대기(중단 시험), S6 예외 단계(자동 시험용), S7 RoomStart.

**확인한 것**
- 컴파일 경고는 기존 1건뿐. EditMode 109개 통과(기존 82 + `FlagCondition` 9 + `FlagUsageAnalyzer` 18).
- **보고서로 찾은 버그**: 오타 추천이 엉뚱한 값을 골랐다(`area_meadow_restord` → `ability_color_bloom`). 편집 거리의 상한을 현재 최고 거리와 같게 줘서 "상한 이상"이 동점으로 보였다. 고치고 회귀 테스트 2개를 더했다. 고친 뒤 `area_meadow_restord` → `area_meadow_restored`, `door_cave_shortcut_opn` → `door_cave_shortcut_open`. 임시 씬에 `RoomExit`/`NpcDialogue`를 만들어 `[FlagId]` 필드 → 리플렉션 → 분석기 전체 흐름이 오타를 잡는 것도 확인했다(씬은 저장하지 않음).
- 키 입력 봇(`Test_StoryEvent`, `OnInputInteract`와 `GameFlags`로 구동): RoomStart는 시작 직후 실행됨. S1은 대사 중 잠김과 `timeScale` 0, 닫으면 플래그와 잠금 해제와 `timeScale` 1, `onFinished` 1회. S2는 조건이 안 맞으면 막힘 문구(이벤트는 시작 안 함), 맞으면 실행. S4는 플래그를 켜면 1회, 무관한 플래그가 바뀌어도 그대로 1회, 껐다 다시 켜면 2회. S5는 도중에 오브젝트를 끄면 잠금이 풀리고 `onFinished` 없음, 다시 켜서 `TryBegin` 두 번 하면 첫 번째만 true, 3초 뒤 1회 완료. S6은 예외를 던지는 단계가 있어도 다음 단계(플래그)가 실행되고 잠금이 풀림. S3은 지나가면 능력과 플래그가 켜지고 끝난 뒤 숨겨지며, 씬을 다시 열어도 숨은 채이고 다시 지나가도 능력이 안 생김. 확인 중 능력 지급 단계가 한창일 때(0.6초 대기) 씬을 다시 열면 기록이 남지 않고 잠금이 풀리는 것도 봤다(위 "끝까지 실행했을 때만 기록"대로).
- `Validate All Rooms`는 이전과 같은 결과다(씬 31개로 시험 씬 하나가 늘었고, 오류 4와 경고 9는 기존 시험 씬 것, `Test_StoryEvent`는 문제 없음). 끝에 플래그 요약(경고 1: `area_pinkmountain_restored`)이 함께 나온다.
- 확인하지 못한 것: 인스펙터 드롭다운과 경고 상자의 실제 모양(컴파일과 로직만 확인했다. 인스펙터에서 `RoomExit`나 `StoryEvent`를 눌러 보면 된다), 실제 키보드 E 입력.
- 아직 안 한 것: `GrantAbilityStep`의 실제 효과음과 반짝임, 동굴 능력 방(`SLOT_AbilityPickup`)에 쓰기, 기존 이벤트 이전(손댈 일이 생기면 그때).

## 3-33. 방 만들기 창 `Room Builder` (2026-11-25, 임시 씬에서 69개 버튼을 모두 눌러 확인함, 이후 초원 장애물 2개 추가)

메뉴 `Tools/Corgi/Room Builder`(`RoomBuilderWindow`, 생성 로직 `RoomBuilder`, `Assets/01_Scripts/Editor/`). 버튼 69개가 활성 씬의 Scene 뷰 가운데(0.5칸 단위)에 **기본값이 채워진 오브젝트**를 만들고 선택하며 Ctrl+Z로 되돌린다. 프리팹은 인스턴스로 놓이고, 프리팹이 없던 것(NPC `NpcDialogue`, `StoryEvent` 3종, 가장자리 통로, 키 아이템, 플래그 아이템, 능력 봉인 구역, `RoomInfo`)은 코드로 조립한다(트리거 콜라이더, 레이어, `PersistentId`, 임시 그림 포함). 세이브 포인트의 입구 ID는 `save_{씬}_{a,b,..}`로 자동, `RoomInfo`의 지역은 씬 폴더로 자동 판정한다(`_Test`는 초원).
- **"방 필수 오브젝트 채우기"**: `Init`, `cinemachine`, `RootGrid`(오프셋 0), 일시정지 캔버스, `RoomInfo`, 시작 지점 중 **빠진 것만** 넣는다(이미 있으면 건드리지 않고, 두 번 눌러도 추가 0). Main Camera, Global Light 2D, EventSystem은 프리팹이 없어서 알려만 준다(Template 복제 권장).
- 새 항목은 `RoomBuilder.BuildItems()`에 프리팹이면 `P(...)` 한 줄, 코드 조립이면 `Add(...)`와 만드는 메서드를 더한다.
- 창의 실제 모양은 2026-11-26에 창 캡처로 확인했다(한글, 버튼 배치 정상). **확인하지 못한 것**: 버튼을 마우스로 직접 누르는 것(코드 호출로만 확인).
- **타일 칠하기 (2026-11-26)**: 창 맨 위의 "타일 칠하기"(`RoomTilePainter`)에서 지형을 마우스로 칠한다. 타일은 `Assets/02_Resources/Tilemap` 아래 룰 타일과 애니메이션 타일(초원, 분홍 산맥, 용암, 동굴, 돌, 기존 Retro)을 섬네일로 고른다(이름은 마우스를 올리면 뜬다). 층은 `WallTilemap`(충돌), `BackgroundTilemap`, `KillTilemap`(닿으면 사망), `DecorTilemap`(풀, 꽃, 덩굴 장식. 없으면 `RootGrid` 아래에 만들고 소팅 오더 1로 벽 앞, 플레이어 뒤에 둔다)이다. 도구는 사각형(드래그한 영역 채움), 사각 지우기, 붓, 지우개이고 Alt+드래그는 카메라 이동, Esc는 드래그 취소 또는 도구 끄기다. 도구가 켜진 채 아래의 오브젝트 버튼을 누르거나 Hierarchy에서 씬 오브젝트를 고르면 도구가 저절로 꺼져서 그 오브젝트를 바로 끌어 옮길 수 있다(2026-11-29 사용자 요청, `RoomBuilderWindow.PlaceItem`, `OnSelectionChanged`). 선택 해제, 프로젝트 창의 에셋 선택, 되돌리기(Ctrl+Z)가 되살린 선택(0.25초 안에 함께 일어난 것)으로는 꺼지지 않는다. 이벤트를 직접 불러 확인했고, 마우스로 눌러 보지는 않았다. 칠한 뒤 타일 충돌(`TilemapCollider2D`, `CompositeCollider2D`)을 자동으로 갱신하고 전부 Ctrl+Z로 되돌린다. **방 테두리 칠하기**는 Scene 뷰 가운데를 방 안쪽 왼쪽 아래 칸으로 삼아 안쪽 폭, 높이, 두께(기본 3)대로 바닥, 벽, 천장을 칠하고(천장, 양쪽 벽은 끌 수 있다) 원하면 `cinemachine/CameraBoundary`의 위치와 크기도 안쪽에 맞춘다. 타일맵 오프셋(튜토리얼 방의 (-4, -2))은 `Tilemap.WorldToCell`이 알아서 반영한다. 확인: 임시 씬에서 테두리 204칸(20x8, 두께 3)과 카메라 경계 크기와 위치, 사각 지우기와 Undo, 죽음 층과 장식 층 생성, 붓 선 긋기를 코드로 확인했고 Scene 뷰에 마우스 이벤트를 보내 드래그로 칠해지는 것도 확인했다. 창 모양은 캡처로 확인했다. **직접 마우스로 칠해 본 것은 아니다.**
- **같은 이름의 타일 사본 (2026-11-27 수정)**: `Meadow_Start`에서 동굴 타일을 덧칠하면 기존 지형과 이어지지 않고 경계선이 생겼다. 원인은 `RetroCave_rules_0`이 ThirdParty(`Assets/ThirdParty/Corgi/Retro/Retro/Tilemaps`)와 `02_Resources/Tilemap`에 규칙과 그림이 같은 사본으로 두 개 있고(룰 타일 16종이 이렇다), 룰 타일은 같은 에셋끼리만 이어지기 때문이다. `Meadow_Start`(965칸)는 ThirdParty 사본, 다른 방은 02_Resources 사본으로 칠해져 있었고 이 창은 02_Resources 사본만 보여 준다. 이제 칠하기(사각형, 붓, 방 테두리)는 대상 타일맵에 이름과 규칙이 같은 다른 사본이 있으면 칸이 더 많은 사본으로 칠하고 창에 안내 문구를 띄운다(`RoomTilePainter.TileForMap`). 확인: `Meadow_Start`의 `WallTilemap`에서 동굴 타일 → ThirdParty 사본, 돌과 초원 타일 → 그대로, 이미 칠한 3칸을 다시 칠하면 위 칸의 그림이 끝 모양(6, 10, 17)에서 안쪽 모양(1, 5, 9)으로 바뀌어 이어짐. 그 뒤 `Meadow_Start`의 동굴 타일 968칸을 02_Resources 사본으로 바꿔 통일했다(`Tilemap.SwapTile`. 바꾸기 전후로 칸마다 그림, 회전, 충돌 종류가 같고 합친 충돌 모양도 경로 2개, 점 64개로 같다). `_Test` 시험 씬 12개도 바꿨다(씬마다 타일 에셋 참조 한 줄만 고침. Unity로 다시 저장하면 일시정지 UI 위치 등 다른 값까지 다시 써져서 그 줄만 바꿨고, 열어서 360칸 모두 02_Resources 사본, 빠진 그림 없음, 충돌 모양 그대로를 확인). `Meadow_P01`(`map1-2` 복제)도 원본 4종(`RetroGround`, `RetroGroundDark`, `RetroDecoration`, `RetroWater`)을 02_Resources 사본으로 바꿨다(2026-11-28, 참조 7줄만 고침, 타일맵 9장 1593칸 모두 타일 이름, 그림, 색, 회전, 충돌 종류가 같고 합친 충돌 모양도 같다). 이제 `World/` 씬은 모두 02_Resources 사본이고, ThirdParty 사본은 `Last/` 맵 46개, `Ending1`, `EndingReality`, `Synopsis`만 쓴다. 기존 맵을 복제해 새 방을 만들면 원본 타일이 딸려 오니 같은 방법으로 바꾼다. 그래서 ThirdParty `Tilemaps` 폴더는 아직 지우면 안 된다(쓰이는 28종은 모두 02_Resources에 같은 사본이 있어서, M7에 참조를 바꾸면 지울 수 있다). **02_Resources 타일 팔레트(2026-11-28)**: `02_Resources/Tilemap/RetroPalette.prefab`의 원래 Retro 28칸도 ThirdParty 원본을 가리키고 있어서(초원, 용암 산 16칸만 02_Resources) 팔레트로 칠하면 경계선 문제가 다시 생겼다. 28칸을 같은 이름의 02_Resources 사본으로 바꿨다(파일에서 GUID 28줄만 고침. 바꾸기 전에 28쌍이 종류, 규칙, 그림까지 같은지 확인했고, 바꾼 뒤 45칸 모두 02_Resources 사본이며 칸마다 타일 이름, 그림, 색, 회전이 같다). 탐험형 방은 이 팔레트로 칠한다.
- `PlayerStart` 프리팹의 초록 발바닥 상자(에디터용 표식)는 `PlayerStartMarker`(`Room/`)가 **`RoomInfo`가 있는 방에서만** 플레이 중에 숨긴다(에디터에서는 보이고, `Last/` 등 `RoomInfo` 없는 기존 맵은 그대로 보인다). `PlayerStart`는 새 게임 첫 방, 에디터 바로 실행, 입구 ID 오류 때의 대체 자리라서 방마다 하나씩 둔다.

## 3-34. 지형 타일 세트: 초원과 용암 산 (2026-11-26, 임시 씬에서 실제 타일 에셋을 칠해 화면으로 확인함)

모든 `World/` 방이 동굴 타일(`RetroCave_rules_0`) 하나만 써서 초원 방도 동굴처럼 보였다. 초원(챕터 1)과 용암 산(챕터 3)용 지형 타일 16개를 직접 그려 `Assets/02_Resources/Tilemap/`에 추가하고 타일 팔레트(`RetroPalette.prefab`) 아래쪽 세 줄에 한 칸씩 넣었다. 기존 타일과 씬은 건드리지 않았다.
- 16x16, 16 PPU, 기존 화풍(어두운 1px 외곽선, 왼쪽 위에서 빛). 초원은 Grasslands 팔레트(초록 `#1EBC73 #239063 #165A4C`, 흙 `#9E5639 #6E3027 #412429`).
- **룰 타일(8방향 이웃을 보는 47조각: 평지, 모서리, 안쪽 모서리, 기둥, 천장, 외톨이)**: `Meadow/MeadowGrass`(풀 덮인 흙, 윗면에 풀), `MeadowSoil`(풀 없는 흙), `MeadowStone`(이끼 낀 돌벽돌), `PinkMountain/PinkRock`(분홍 돌 + 연분홍 서리 덮개), `MagmaRock`(균열에 용암빛이 도는 현무암), `BasaltBrick`(어두운 벽돌, 틈에 불씨), `Lava/LavaPool`(애니메이션 용암, 8프레임, 윗면이 출렁이고 거품이 터짐). 평지, 안쪽 칸은 변형이 2~4개라 반복이 덜 보인다(`LavaPool`은 애니메이션이라 변형이 없다).
- `Meadow/MeadowLedge`: 얇은 풀 발판(왼쪽 끝, 가운데, 오른쪽 끝, 하나). 충돌은 이 타일만 그림 높이(Sprite)이고 나머지는 칸 단위(Grid)다.
- **애니메이션**: `MeadowGrassTuft`, `MeadowTallGrass`, `MeadowFlowerPink/Yellow/White/Blue`(바람에 흔들림, 장식 타일맵에 놓는다, 충돌 없음), `MeadowVine`(천장에서 늘어지는 덩굴: 위쪽에 붙은 칸/가운데/끝/하나를 위아래 이웃으로 고름), `Lava/LavaFall`(위에서 아래로 흐르는 용암 폭포, 같은 방식).
- **쓰는 법**: 타일 팔레트에서 골라 `WallTilemap`에 칠한다. 장식(풀, 꽃, 덩굴)과 `LavaFall`은 별도 타일맵(소팅 오더가 더 높은)에 놓는다. 용암에 닿으면 죽게 하려면 `LavaPool`을 `KillTilemap`에 칠한다. **다른 종류 타일끼리는 이어 그려지지 않는다**(예: 흙 옆에 돌을 놓으면 사이에 외곽선이 생긴다). 한 지형은 한 타일로 칠하는 것을 권한다.
- **만든 방법**: `Tools/sprite_gen/make_terrain_tiles.py`(+`terrain_lib.py`, `terrain_painters.py`)가 `Assets/02_Resources/Sprites/Tiles/`에 시트 PNG 4장과 `tiles_spec.json`(규칙 설명)을 만들고(`python -B make_terrain_tiles.py Assets/02_Resources/Sprites/Tiles [미리보기 폴더]`), 메뉴 `Corgi/Setup Terrain Tiles`(`TerrainTilesSetup.cs`)가 스프라이트를 자르고 타일 에셋과 팔레트를 만든다. 다시 실행하면 같은 에셋을 갱신하고 스프라이트 ID가 유지돼서 씬에 칠한 타일이 깨지지 않는다. 모양을 바꾸려면 `terrain_painters.py`의 색, 함수를 고친 뒤 위 두 단계를 다시 돈다.
- **확인한 것**: 컴파일 오류 없음, 메뉴 실행 후 타일 16개와 팔레트 45칸(기존 29 + 16), 임시 씬(저장 안 함)에 실제 타일 에셋으로 초원, 돌벽, 얇은 발판, 덩굴, 분홍 돌, 현무암, 용암 웅덩이, 용암 폭포를 칠해 카메라로 찍어 규칙이 맞는 조각을 고르는 것을 확인했다(게임의 회색화 후처리 때문에 색이 흐릿하게 찍혔다).
- **아직 안 한 것**: 실제 방에 적용(기존 방은 그대로 동굴 타일), 사람이 직접 칠해 보며 모양 다듬기, 용암 애니메이션이 게임 화면에서 도는 모습(편집 모드에서는 첫 프레임만 확인), 용암과 지형이 만나는 면의 연출, 지역별 배경 장식(분홍 산맥 나무, 용암 수정 등).

## 3-35. 초원 장애물 그림 교체: 가시덩굴 세트 (2026-11-26, 편집 모드에서 방 화면으로 확인함)

초원에 금속 톱날과 전기 번개 벽, 금속 레버가 있어 분위기가 맞지 않았다. **동작은 그대로(닿으면 사망, 상자가 막으면 멈춤/뒤가 안전, 전원으로 켜고 끔)이고 그림만 초원에 맞게 바꿨다.** 결정(사용자): 가시덩굴 세트, 초원 방 전부 교체.
- **톱날 → 가시 열매**: `RailSaw_Meadow`의 그림(`Sprites/Props/RailSaw/*_meadow*.png`)을 가시 밤송이(초록 껍질, 연노랑 가시 8개, 돌면서 보임)와 이끼 낀 나무 가지 레일(레일, 끝막이, 모서리)로 바꿨다. 파일 이름과 크기가 같아서 프리팹과 씬은 그대로 따라온다(회랑 56개 포함). 동굴, 산맥 그림은 그대로다. 생성기 `Tools/sprite_gen/make_rail_saw.py`(meadow 스킨만 `make_burr`와 `rail_*` 색을 쓴다).
- **전기벽 → 가시덩굴 벽(`ThornBarrier`)**, **전원 스위치 → 나무 레버(`WoodLever`)**: `Hazards/ThornBarrier/`의 프리팹 변형(Prefab Variant)이다. `ElectricBarrier`, `PowerSwitch`와 코드가 같고 스프라이트, 불꽃 입자(잎사귀와 가시 조각 색), 조명 색만 다르다. 번개처럼 번쩍이지 않고 살랑거리도록 프레임 간격을 늘렸고 지직거리는 소리 루프는 껐다. 켜짐 = 가시덩굴이 쭉 뻗어 흔들리고 말뚝의 빨간 열매가 빛남, 꺼짐 = 시든 덩굴과 마른 열매. 레버는 꺼짐 = 닫힌 꽃봉오리와 죽은 새싹, 켜짐 = 활짝 핀 꽃과 초록 새싹이다. 그림은 `Tools/sprite_gen/make_thorn_barrier.py`(`Sprites/Props/ThornBarrier/`).
- **적용**: 메뉴 `Corgi/Setup Thorn Barrier`가 임포트 설정과 프리팹 두 개를 만들고, `Corgi/Apply Thorn Barrier To Meadow Rooms`가 `Meadow_Start 2`, `Meadow_C01`에 놓인 전기벽 2개와 스위치 1개를 새 프리팹으로 바꿨다(Length, 위치, 회전, `Targets`와 수정이 가리키는 연결 유지, 인스턴스 이름은 프리팹 이름으로 바뀜). Room Builder에도 두 항목이 있다. **새 초원 방에는 `ElectricBarrier`/`PowerSwitch` 대신 `ThornBarrier`/`WoodLever`를 쓴다.** 전기벽은 동굴, 산맥, 시험 씬에 남는다.
- **표지판 문구**도 맞췄다: `Meadow_Start 2` "가시덩굴 위험 레버 E", `Meadow_C01` "수정이 빛나는 동안만 가시덩굴이 시든다", `Meadow_Ability` "...가시 열매가 멈춘다", `Meadow_C00` "아래 길은 가시 열매 투성이다". 문서와 코드의 이름은 그대로 톱날(`RailSaw`), 전기벽(`ElectricBarrier`)이다.
- **확인한 것**: 컴파일 오류 없음, 프리팹 변형이 원본을 가리키고 원본은 그대로, 씬 교체 뒤 `PowerSwitch.targets`가 새 가시덩굴 벽을 가리킴, `Length` 3 유지, 방 화면(`Meadow_Start 2` 터널, `Meadow_C01` 수정 구간과 아래 길)을 찍어 새 그림과 한글 문구를 확인. **플레이로 켜고 끄기, 사망은 아직 확인하지 않았다**(코드는 원본과 같다).
- **알아 둘 것**: 세로 벽은 오브젝트를 90도 돌리므로 말뚝도 같이 눕는다(바닥에서 천장으로 덩굴이 자라는 모양으로 보인다). 사망, 막힘 소리는 전과 같은 기본음이다(덩굴용 효과음은 없음). 가시 열매의 불꽃(걸렸을 때)은 기존 금속 불꽃 그대로다.

## 3-36. 색 번짐 연출 다듬기와 회색 정도 (2026-11-27, 컴파일, EditMode 138개, 플레이로 수치와 화면 확인함, 커밋 `a3207bb`)

회색 세계가 채도가 높아 거의 회색으로 보이지 않았고, 번짐 파동이 뿌옇고 일정한 속도로 퍼져서 도트 화풍과 어울리지 않았다. **판정(퍼즐)은 어렵게 만들지 않고** 화면과 곡선만 바꿨다. 순서는 ① 띠 ② 퍼지는 곡선 ③ 가장자리 ④ 줄어드는 모양이다.

**현재 값** (수치를 바꿀 곳. 번짐 수치는 **`AbilityTuning` 에셋의 Color Bloom**에 있다(3-53장). 플레이 중에 바꾸면 바로 반영되고 플레이를 꺼도 남는다)

| 항목 | 값 | 어디서 |
|---|---|---|
| 회색 정도(탐험형 방) | 0.9 (`RoomInfo` 없는 `Last/` 맵은 0.5 그대로) | `Init.prefab`의 `WorldColorStateManager.worldGreyscaleBlendInExplorationRoom` |
| 판정 반경(사물이 깨어나는 선) | 4.9칸 | `maxRadius` |
| 가장자리 흐린 폭 | 0.3칸(판정선 양쪽으로 절반씩), 화면에서는 3단계 | `edgeSoftness`, 머티리얼 `_BloomEdgeSteps` |
| 파동 앞머리 띠 | 폭 0.45칸, 4단계, 색은 크림색 | `ringWidth`, 머티리얼 `_BloomRingSteps`, `_BloomRingColor` |
| 퍼지는 곡선 | 0.4초, ease-out 2.5 | `expandSeconds`, `expandEase` |
| 줄어드는 곡선 | 0.25초, 퍼짐의 시간 반대 2.0 | `collapseSeconds`, `collapseEase` |
| 슬라임으로 모임 | 1(0이면 코기 중심 그대로) | `gatherToSlime` |
| 꺼지기 전 깜빡임(3-54장) | 남은 1초부터, 박자 0.18초 → 0.06초, 어두운 박자에 색 35% | `warnSeconds`, `blinkStartInterval`, `blinkEndInterval`, `blinkDimStrength` |

- **회색 정도:** 탐험형 방(`RoomInfo` 있음)은 `worldGreyscaleBlendInExplorationRoom`(기본 0.9), 없는 기존 맵은 `worldGreyscaleBlendInInnerWorld` 0.5를 쓴다(`Last/` 화면은 그대로). 지역 영구 컬러(`GreyscaleFactorFor`)는 이 값에 곱하는 것이라 그대로다. 코기 스프라이트는 `PlayerInnerWorldColor`가 따로 회색화하는데, 탐험형 방에서는 3-43장에서 0으로 바꿔 월드와 같이 후처리로만 회색이 된다(`Last/`는 0.8 위에 후처리가 한 번 더 걸린다). **씬뷰(와 프리팹, 인스펙터 미리보기)에는 회색화를 걸지 않는다**(2026-11-27, 맵 편집이 불편해서). 게임 뷰만 회색이다. 씬뷰에서도 회색 화면을 보려면 `Assets/Settings/Renderer2D.asset`의 `InnerWorldColorRendererFeature` → `Apply In Scene View`를 켠다.
- **판정선과 가장자리(`maxRadius`의 뜻이 바뀜):** 사물이 깨어나는 기준은 모두 `amount > 0.5`(`ColorRestoredObject`, `ColorCrystal`, 상자, 코기)라서 판정선은 그라데이션의 한가운데다. 예전에는 `반경 4.5 + 부드러움 0.8÷2 = 4.9칸`이었다. 부드러움만 줄이면 판정선이 안쪽으로 밀려 퍼즐이 어려워지므로, 이제 **`maxRadius`가 판정선 자체**(4.9)이고 부드러움은 그 선의 양쪽에 절반씩 걸린다(매니저에는 안쪽 반경 = 판정선 − 부드러움÷2를 넘긴다). 그래서 **부드러움을 바꿔도 판정선은 움직이지 않는다.** 화면의 가장자리 단계(`_BloomEdgeSteps`, 홀수면 0.5 지점에 단계 경계가 있다)는 그리기만 바꾸고, 판정(`GetBloomAmountAt`)은 매끈한 값을 그대로 쓴다. **맵을 설계할 때의 거리는 4.9칸**이다(가이드에 적혀 있던 4.5는 온전한 색이 끝나는 반경이라 실제 판정 거리보다 0.4칸 짧았다. 가이드를 고쳤다).
- **띠(`_BloomRing`):** 폭을 가장자리 부드러움에서 분리했다(`SetBloom(..., ringWidth)`). 바깥은 날카롭고 안쪽은 꼬리가 끌리는 파동 앞머리 모양을 몇 단계로 끊어 도트 느낌을 낸다. 퍼지는 동안 세기 1, 다 퍼진 뒤 0.3(`steadyRing`)은 그대로다.
- **퍼지는 곡선:** 처음에 빠르게 터지고 끝에서 느려진다(`1 − (1 − t)^2.5`). 반경이 유일한 상태라서 현재 반경에서 진행도를 거꾸로 구해 이어 간다(줄어드는 도중에 다시 켜도 튀지 않는다).
- **줄어드는 곡선:** 퍼질 때의 시간 반대다(`1 − t^2`). 처음에는 천천히 줄다가 끝에서 한꺼번에 빨려 든다.
- **슬라임으로 모임:** 파동의 중심이 반경이 줄수록 슬라임(`PlayerCompanionSlime`의 화면 위치)으로 모이고, 퍼지기 시작할 때는 슬라임에서 터져 나온다. 비율은 `(1 − 반경비율)²`라서 반경이 70% 이상 남은 동안은 0.1칸 안쪽만 움직인다. 슬라임이 합류하지 않았거나 어깨를 떠나 있으면(구멍으로 가는 중) 코기 중심 그대로다.
- **순수 계산:** `Corgi.Core`의 `BloomExpansion`(`Ease/Progress/Advance`, `Collapse/CollapseProgress/AdvanceCollapse`, `GatherWeight`)과 테스트 `BloomExpansionTests` 29개. **두 곡선은 power ≥ 1이면 직선보다 늘 같거나 유리하다**(퍼질 때는 더 멀리, 줄어들 때는 더 크게 남는다)는 성질을 테스트로 고정했다.

**판정이 어려워지지 않는다는 측정** (플레이, 콜라이더 중심 기준, 예전 = 일정 속도)

| 상황 | 예전 | 지금 |
|---|---|---|
| 3.5칸 지점이 깨어나는 시점 | 0.246초 | 0.162초 |
| 4.8칸 지점이 깨어나는 시점 | 약 0.346초 | 0.338초 |
| 1.0 / 2.5 / 4.0 / 4.7칸 사물이 꺼지는 시점 | 0.192 / 0.122 / 0.048 / 0.013초 | 0.221 / 0.175 / 0.108 / 0.052초 |
| 최대 반경 도달 / 반경 0이 되는 시점 | 0.351 / 0.252초 | 0.385 / 0.252초 |

- 예외는 판정선 바로 안쪽 0.5% 구간(퍼질 때 0.03초 늦게 닿음)뿐이다. 판정선은 완전히 퍼진 상태에서 중심 4.9칸이고 예전(4.5 + 0.4)과 같다.

**확인한 것:** 컴파일 오류 없음, EditMode 138개 통과(기존 109 + 29). `Meadow_C00`과 `Cave_C01`에서 0.5와 0.9, 예전과 새 띠, 폭 0.8과 0.3을 같은 구도로 찍어 비교했고 `map1-4`는 0.50 그대로다. 줄어드는 도중에 다시 켜면 반경 2.947에서 3.006으로 이어서 4.5까지 줄어듦 없이 올라간다. 줄어드는 반경 60% / 25% / 8% 지점에서 원이 슬라임 쪽으로 올라가 작은 색 점으로 남는다. 가이드 그림 `bloom_off.png`, `bloom_on.png`를 새 모습으로 다시 찍었다.

**알아 둘 것**
- 콜라이더 중심이 `transform.position`에서 (−0.045, −0.242) 떨어져 있다. 번짐 원의 중심은 콜라이더 중심이라서, 판정 거리를 재거나 프로브를 놓을 때는 콜라이더 중심 기준으로 한다(처음에 `transform.position` 기준으로 재서 판정선이 4.85로 나왔다).
- 가이드(PDF)의 다른 게임 화면(`colorprops_on/off`, `thorn_c01`, `burr_lane`, `hub_village`, `rift` 등)은 예전 회색(0.5) 모습이다. 다시 찍지는 않았다.
- 시험 씬 `Test_ColorBloom`을 `LoadScene`으로 불러 찍으면 방 이름 글자(HUD)가 안 나오고 `ExplorationDebugTools`의 글자가 겹친다. 그림에서는 그 컴포넌트를 끄고 찍었다.

**아직 안 한 것:** 실제 키보드로 F를 눌러 보며 곡선과 가장자리의 체감 확인(끈 직후 약 0.1초 동안 반경이 거의 그대로라 굼뜨게 느껴지면 `collapseEase`를 1.5 정도로), 중력 반전 중에 슬라임으로 모이는 모습 확인, 다른 가이드 그림 재촬영, 효과음, 번짐이 켜지는 첫 프레임의 느낌.

## 3-37. 조사 오브젝트 반짝임 표시 (2026-11-27, `Meadow_Start`에서 플레이로 확인함)

처음 하는 사람은 어떤 물건이 E로 조사 문구를 띄우는지 알 수 없었다. 조사할 수 있는 오브젝트(`ExamineObject`)와 NPC(`NpcDialogue`)의 **콜라이더 안쪽에서 작은 별 도트가 반짝였다 사라진다.**
- **`InteractSparkle`**(`Assets/01_Scripts/Interaction/`): 반짝임 3개가 각자 주기(평균 2.4초)로 콜라이더 범위(크기의 70%, 중심에서 최대 1.25칸) 안의 새 자리에서 자라났다 줄어든다. 하나는 큰 별(7x7, 프레임 0→3→0), 둘은 작은 별(프레임 2까지). 위치는 도트 격자(1/16칸)에 맞춘다. 자식 오브젝트로 만들어져 씬에 저장되지 않고, `Time.time`을 써서 일시정지와 대화창 동안 멈춘다.
- **자동으로 붙는다**: `ExamineObject`와 `NpcDialogue`가 Awake에서 `InteractSparkle.AttachTo`(이미 붙어 있으면 그대로)를 부르므로 각자의 `showSparkle`(기본 켬)만 켜져 있으면 **이미 놓인 방은 하나도 고치지 않았다.** 숨기고 싶은 오브젝트나 NPC만 `Show Sparkle`을 끈다. `NpcDialogue`는 자기 그림(`spriteRenderer`)을 Awake에서 찾고 반짝임 자식은 `InteractSparkle.Start`에서 만들어지므로 서로 섞이지 않는다. 개수, 범위, 주기, 그리는 순서(기본 10, 코기 15·16보다 아래)를 바꾸려면 `InteractSparkle`을 직접 붙여 인스펙터에서 정한다(이미 붙어 있으면 새로 만들지 않는다).
- **그림**: `Assets/Resources/Effects/InteractSparkle/interact_sparkle_0~3.png`(흰색 + 크림 + 금색, 외곽선 없음), 생성기 `Tools/sprite_gen/make_interact_sparkle.py`. 런타임에서 `Resources.Load`로 읽으므로 `Resources` 폴더에 둔다(`DialogueBox`와 같은 방식). 머티리얼 `Resources/Effects/SparkleUnlit.mat`(2D Sprite-Unlit)은 조명을 받지 않아 어두운 동굴에서도 보인다. 메뉴 `Corgi/Setup Interact Sparkle`이 임포트 설정(Point, 16 PPU)과 머티리얼을 맞춘다.
- **적용 범위**: `ExamineObject`(`Meadow_Start` 5, `Meadow_Start 2` 4, 허브 4)와 `NpcDialogue`(허브 불의 지기와 주민 3명, `Cave_C03`의 빗장과 갇힌 이)다. 잠긴 문, 구멍, 표지판, 세이브 포인트, `StoryEvent`, `SlimeMeeting`, `RiftPlug`는 그대로다. 다른 대상에도 쓰려면 `InteractSparkle`을 붙이거나 `AttachTo`를 부른다(콜라이더가 있어야 범위가 잡히고, 없으면 오브젝트 위치 주변 1칸).
- **확인한 것**: 컴파일 오류 없음. `Meadow_Start`의 조사 오브젝트 5개 모두에 반짝임 3개가 붙어 돎, 8초 동안 서로 다른 9개 자리에 뜨고 항상 콜라이더 범위 안(상한 0.525칸, 최대 0.531: 도트 격자 맞춤 오차), 큰 별이 정점인 순간을 화면으로 확인(회색 세계, 어두운 동굴에서 항아리 곁에 선명히 보임), E로 대화창이 그대로 열리고 닫힘(반짝임은 콜라이더가 없어 E 탐색에 영향 없음).
- **NPC 확인(`Hub_Village`, `Cave_C03`)**: 허브는 불의 지기와 주민 3명(챕터 플래그를 켜서 나타나게 함), `Cave_C03`는 빗장과 갇힌 이 모두 반짝임 3개가 붙어 돎. 주민 3명의 `spriteRenderer`는 자기 `Visual`이고 그림이 없는 불의 지기는 `null`이라 반짝임이 NPC 그림으로 잘못 잡히지 않았다. 곰돌이 곁에서 큰 별이 정점인 순간을 화면으로 확인(밝은 허브 배경에서도 보이고 몸을 가리지 않음). NPC의 콜라이더가 넓으면(`Cave_C03`의 갇힌 이 5 x 2.4) 반짝임도 그만큼 넓게 퍼진다(중심에서 최대 1.25칸).
- 스크린샷 캡처 직후에만 `PlayerLoop internal function has been called recursively` 경고가 5건 떴다(캡처 도구 쪽 문제로 보임, 캡처 없이 플레이한 구간에는 없음).
- 아직 안 한 것: 한 번 조사한 오브젝트의 반짝임을 줄이거나 끄기, 코기가 가까이 갔을 때 반짝임을 강하게 하기, 실제 손으로 해 보며 크기와 빈도 체감 확인(1920x1080에서 큰 별은 약 20px), 다른 방(밝은 초원 낮 배경)에서의 눈에 띄는 정도.

## 3-38. 플레이어 낮은 턱 보정 다시 짬 (2026-11-27, 수정 전후를 같은 프로브로 비교해 확인함)

타일맵 지형과 따로 놓인 스프라이트 바닥(플랫폼, 균열 바닥, 상자 등)의 윗면이 조금만 달라도 각진 몸 콜라이더가 그 턱에 걸려 멈췄다. 보정 코드(`PlayerGroundSensor.TryCorrectStep`)가 있었지만 구조적으로 못 넘는 높이가 있어 **알고리즘을 새로 짰다**(`TryStepUp`). 몸 콜라이더 모양과 바닥 판정(`IsGrounded`)은 그대로다.
- **예전 방식의 문제(실측)**: 발바닥 0.03 위에서 앞으로 레이를 쏘고 맞으면 0.1씩 들어 올렸다. 서 있을 때 발바닥은 바닥에서 0.015 떠 있어서(접촉 여유) **높이 0.015~0.04의 턱은 레이가 위로 지나가 영영 걸렸고**(보정 0회), 바닥 판정이 발밑 0.145까지만 닿아 0.1씩 두 번 올리면 공중 판정이 되어 **0.3, 0.38 턱도 영영 걸렸다**(설정 최대값은 0.4, 올렸다 떨어지기를 111번 반복). 0.05~0.2는 넘었지만 턱 높이와 상관없이 매번 약 0.09 튀었다. 머리 위 공간도 항상 최대값(0.4)을 요구해서 낮은 통로에서는 보정하지 않았다.
- **새 방식**(`TryStepUp`): ① 몸 앞쪽, 이번 물리 스텝에 지나갈 띠(이동량 + 접촉 여유 폭)를 최대 높이 위에서 아래로 얇은 상자로 훑어 가장 높은 디딤면을 찾는다(사각지대 없음). ② 그 면이 발바닥보다 접촉 여유의 절반(0.005) 이상 낮으면 평지나 이음새라 그대로 둔다(물리가 지나감). 최대 높이보다 높거나 띠가 처음부터 무언가에 겹쳐 있으면 벽으로 본다. ③ "턱 높이 + 두 콜라이더의 접촉 여유(0.02) + 이번 스텝의 낙하량(약 0.012)"만큼 **한 번에** 들어 올린다. ④ 머리 위는 실제로 올릴 만큼만 비어 있으면 되고, 올린 자리에서 이번 스텝만큼 앞으로 갈 수 있어야 한다. 막는 것의 검사는 플레이어와 충돌하는 모든 레이어, 디딤면은 `standableLayers`로 한다. 한쪽 방향 발판(`PlatformEffector2D`)과 `IgnoreCollision`된 짝(아래로 내려가기)은 보지 않는다.
- **바뀐 점**: 입력 방향 대신 실제 속도(입력 + 컨베이어)로 이동량을 넘겨서 컨베이어에 실려 턱에 닿아도 넘는다. 중력 반전(천장 걷기)도 같은 코드로 된다. 설정은 `enableStepCorrection`과 `maxStepCorrectionHeight`(프리팹 0.4)만 남겼다. 의미가 없어진 `stepCorrectionCheckDistance`, `stepCorrectionBottomInset`, `stepCorrectionSearchSteps`는 코드와 `PlayerOrigin.prefab`에서 지웠다. `PlayerGroundSensor`는 이제 `PlayerPushSensor`에 의존하지 않는다(상자 위에 서 있을 때의 예외 처리가 필요 없어졌다).
- **의도한 동작 변화**: 3-22장 기준값의 "0.3칸 턱은 막힘"은 예전 코드의 한계였다. 지금은 최대값 0.4까지 실제로 걸어 올라선다. 프리팹 86개를 훑어 높이 0.5 이하의 단단한 물체는 한쪽 방향 발판(0.1), 컨베이어 윗면 감지판(0.01), 옛 전기벽 받침(0.449, 최대값을 넘어 계속 막힘)뿐인 것을 확인했다. 꽃 점프대는 해당하지 않는다. 걸어서 넘으면 안 되는 낮은 물체는 0.45칸 이상으로 만든다(가이드 4장).
- **확인(`Meadow_C00`의 평지 x 42~56, 프로브: 높이차 h의 상자를 놓고 양방향으로 걸어 통과 여부, 멈춘 프레임, 튀어 오른 양을 잼)**

| 경우 | 예전 | 지금 |
|---|---|---|
| 스프라이트 바닥이 h만큼 높음, h 0~0.01 | 통과 | 통과(보정 없음 또는 0.02) |
| h 0.015~0.04 | **영구히 걸림** | 통과, 들어 올림 1회(h + 0.01), 멈춘 프레임 0 |
| h 0.05~0.2 | 통과, 매번 0.09 튐(0.2는 3번 나눠 오름) | 통과, 1회(h + 0.01) |
| h 0.3, 0.38, 0.40 | **영구히 걸림**(0.4는 측정 안 함) | 통과, 1회 |
| h 0.42, 0.45, 높이 1의 벽과 Pushable 블록 | 걸림 | 걸림(들어 올리려는 시도 0회, 정상) |
| 구덩이를 메운 바닥에서 타일로(타일 쪽 턱) h 0.02, 0.03, 0.3 | **영구히 걸림** | 통과, 1회 |
| 한쪽 방향 발판 h 0~0.2 | 통과(0.05, 0.1은 0.09 튐) | 통과, 튀지 않음 |
| 머리 위 여유 0.21인 낮은 통로의 턱 0.05, 0.15 | (예전 코드는 0.4 여유를 요구해 거부) | 통과, 1회 |
| 중력 반전으로 천장을 걸으며 턱 0.02, 0.1, 0.3 | - | 통과, 1회 |
| 평지(대조군) | 보정 0회 | 보정 0회 |

  컴파일 경고는 기존 1건뿐. 시험물은 플레이 중에만 만들고 지웠다(씬은 저장하지 않음).
- **알아 둘 것**: 들어 올림은 한 프레임에 일어난다(0.4 턱이면 0.41이 한 번에). 시네머신이 카메라를 부드럽게 따라가서 화면이 튀지는 않지만 스프라이트는 계단을 오르듯 한 번에 올라간다. 상자도 같은 방식으로 바꿨다(3-39장). 계산은 공통 클래스 `StepUpSolver`로 옮겼고, 턱 높이는 발바닥이 아니라 딛고 선 면에서 잰다(평소에는 같은 값).
- 확인하지 않은 것: 실제 키보드로 걸어 보기, 실제 방에 놓인 스프라이트 바닥(균열 바닥, 색 발판)과 `Last/` 맵에서의 플레이.

## 3-39. 상자 낮은 턱 보정도 같은 방식으로 (2026-11-27, 수정 전후를 같은 프로브로 비교해 확인함)

밀리는 상자(`PushableStepCorrection`)의 턱 보정도 예전 방식이라 같은 이유로 턱에 걸렸다. 3-38장의 계산을 공통 클래스 **`StepUpSolver`**(`Assets/01_Scripts/Entity/Common/`)로 빼서 플레이어(`PlayerGroundSensor.TryStepUp`)와 상자가 같이 쓴다. 상자의 나머지 책임(밀기 보조, 연쇄 밀기, Shift 끌기, 쌓인 상자 운반)은 그대로다.
- **예전 상자 방식의 문제(실측)**: 바닥 0.03 위에서 앞으로 레이를 쏘고 0.075씩 들어 올렸다. 0.03, 0.04 턱은 레이가 위로 지나가 영영 걸렸고, 0.15~0.3 턱은 0.063 들렸다 떨어지기를 101번 되풀이하며 넘지 못했다. 쌓인 상자를 밀면 아래 상자만 턱에 막히고 위 상자는 혼자 앞으로 미끄러졌다.
- **상자에만 더한 것**: ① 위에 차례로 쌓인 상자(최대 8개)를 함께 들어 올린다. 상자마다 머리 위와 앞 자리를 보고 하나라도 막히면 올리지 않는다(코기가 맨 위에 서 있어도 올리지 않는다). ② X가 고정된 상자(밀 수 없는 상태)는 올리지 않는다. 최대 높이는 상자 프리팹 값 0.3 그대로다(코기는 0.4). 의미가 없어진 `stepCorrectionCheckDistance`, `stepCorrectionBottomInset`, `stepCorrectionSearchSteps`는 코드와 상자 프리팹 2개(`inverseOnCube`, `InverseOffcube`)에서 지웠다.
- **공통으로 고친 것(코기에도 적용)**: ① 들어 올린 뒤 내려앉은 직후에는 몸이 접촉 여유 안쪽으로 파고들어 발바닥이 바닥에서 0.0015만 떠 있다(평소 0.015). 발바닥 기준으로 재면 그 바닥 자체를 턱으로 보고 다시 올려서, 상자가 두 프레임마다 0.0235씩 통통 튀며 나아갔다. 이제 발밑에 딛고 선 면을 먼저 찾고(아래로 0.04까지, 한쪽 방향 발판도 딛는 면으로 본다) **그 면보다 0.01 넘게 높은 면만 턱으로 본다.** 평소(0.015 떠 있음)에는 3-38장 기준(발바닥보다 0.005 낮은 면까지)과 같다. 발밑에 아무것도 없으면(떠 있으면) 보정하지 않는다. ② 올린 자리에서 앞을 막은 것이 같은 방향으로 이번 이동 속도의 90% 이상 움직이고 있으면 비켜 줄 것으로 본다(Shift로 끌 때 앞에 선 코기, 연쇄로 밀리는 앞 상자).
- **확인(`Meadow_C00`의 평지 x 42~56, 코기가 상자를 밀어 h만큼 높은 바닥으로)**

| 경우 | 예전 | 지금 |
|---|---|---|
| h 0~0.01 | 통과 | 통과 |
| h 0.02 | 통과 | 통과, 들어 올림 1회 |
| h 0.03, 0.04 | **영구히 걸림** | 통과, 1회(h + 0.01) |
| h 0.06, 0.1 | 통과(0.1은 6번 나눠 오름) | 통과, 1회 |
| h 0.15~0.3 | **영구히 걸림**(101번 들렸다 떨어짐) | 통과, 1회 |
| h 0.35, 0.5 | 걸림 | 걸림(시도 0회) |
| 2단으로 쌓은 상자 h 0.03, 0.1, 0.25 | **아래 상자 걸림, 위 상자만 미끄러짐** | 통과, 쌓인 채 함께 오름 |
| Shift로 끌기 h 0.03, 0.2 / 중력 반전(천장) h 0.03, 0.2 / 연쇄 밀기(상자 2개) h 0.1 | - | 모두 통과, 상자마다 1회 |
| 밀 수 없는 상자(Floating 꺼짐)를 턱 앞에서 밂 | - | 움직이지 않음, 0회 |
| 코기 혼자 h 0.02, 0.2, 0.4 / 0.45 | 3-38장 | 통과 1회 / 걸림, 3-38장과 같음 |

  들어 올린 다음 프레임에 0.0135 파고들었다가 물리가 4~5프레임에 걸쳐 0.015로 밀어 올린다(다시 들어 올리지 않음). 컴파일 경고는 기존 1건뿐이다. 시험물은 플레이 중에만 만들고 지웠다.
- **알아 둘 것**: 상자가 0.3칸 이하의 턱을 이제 실제로 넘는다. `Last/` 맵에 낮은 스프라이트 물체로 상자를 막는 곳이 있었다면 지금은 넘어간다(예전에도 0.06~0.1은 넘었다). 상자를 막아야 하는 낮은 물체는 0.35칸 이상으로 만든다(가이드 4장). 상자를 쓰는 `Last/` 맵 40여 개와 `Meadow_P01`은 열어 보지 않았다.
- 확인하지 않은 것: 실제 키보드로 밀어 보기, 실제 퍼즐 방, 컨베이어에 실린 상자, 쌓인 상자 위에 코기가 서 있을 때(올리지 않게 짰지만 시험하지 않음).

## 3-40. 레버로 작동시키는 엘리베이터 (2026-11-28, 시험 씬 `Test_Elevator`에서 봇으로 확인함)

다크소울 3의 승강기다. 레버를 당기기 전에는 올라서도 움직이지 않고, 당긴 뒤에는 **올라서서 멈춰 있기만 하면** 아래에 있으면 위로, 위에 있으면 아래로 간다. 놓는 법은 가이드 3장.
- **프리팹** `Puzzle/Elevator/Elevator`(루트 `Elevator` + `Car` 바닥판(Ground, Kinematic, 3 x 1칸, 등 조명) + 천장 `Pulley` + `ChainLeft/Right` + 호출 발판 `CallPlate_Bottom/Top`)와 `ElevatorLever`(`PowerSwitch.prefab`의 변형, 1 x 2칸). 메뉴 `Corgi/Setup Elevator`(다시 실행하면 새로 만든다), Room Builder 퍼즐 칸에 둘 다 있다. 그림은 `Tools/sprite_gen/make_elevator.py`(`Sprites/Props/Elevator/`, 나무 갑판 + 동굴 타일의 청회색 쇠 + 호박색 등, 쇠사슬은 피벗이 아래인 Tiled).
- **동작**(계산은 `Corgi.Core`의 `ElevatorRide`, 테스트 18개): 레버(`IPowerable` 신호) 또는 `Powered By Flag`가 켜져야 움직인다. 코기가 바닥판에 **몸 전체로 올라서서 이동 입력 없이** 0.4초(`Depart Delay`) 있으면 출발한다(걸어서 지나가기만 하면 안 간다). 최고 3칸/초, 가속도 8로 출발하고 끝에서 같은 감속으로 정확히 선다. 도착했을 때 타고 있으면 **한 번 내렸다가 다시 올라서야** 되돌아간다. 호출 발판은 밟고 있는 동안 반대쪽 끝에 서 있는 엘리베이터를 그 층으로 부른다. 움직이는 중에 전원이 끊겨도 끝까지 간다. 탄 코기와 상자는 함께 실린다. **움직이는 동안에는 탄 코기가 내릴 수 없다**(2026-11-28 사용자 요청): 처음에는 `LockMovement`로 묶었다가, 바닥판 위에서 좌우로는 움직이게 해 달라는 요청으로 **바닥판 양쪽 끝에 보이지 않는 벽**(`RideGuardLeft/Right`, 바닥판 Rigidbody의 자식, 높이 `Guard Height` 4칸)을 세우는 방식으로 바꿨다. 코기가 타고 움직이는 동안만 켜지고(뛰어서 잠깐 떠도 도착할 때까지 유지), 도착하면 꺼진다. 안쪽 면은 바닥판 끝에서 0.05칸 바깥이라 켜지는 순간 코기와 겹치지 않는다. 이동이 잠긴 동안 중력 반전을 막는 규칙(`PlayerAbilities.CanUse`)은 대화와 이벤트 연출용으로 남았다. **막힘**: 내려가는 자리에 타지 않은 코기나 상자가 있거나, 탄 것의 머리 위(올라갈 때), 발밑(내려갈 때)에 부딪칠 것이 있으면 그 자리에서 기다렸다가 비키면 다시 가속한다(끼임 방지). 기다리는 동안에는 벽을 치워 막은 것을 치우러 내릴 수 있다(갇히지 않게). 운행 중 벽은 컴파일만 확인했다. **깔림**(2026-11-28 사용자 요청): 내려가는 바닥판 바로 밑(이번 스텝에 닿을 거리)에 타지 않은 코기가 있으면 `PlayerKill.TryKill`(소리 `Crush Sfx`, 비어 있음)로 죽고 그 자리에서 선다. 상자는 예전처럼 기다린다. 컴파일만 확인했다. 전원 전에 올라서서 멈추면 "움직이지 않는다. 어딘가에 레버가 있을 것 같다." 토스트(내렸다 다시 오르면 3초 간격으로 다시). 출발 대기 중에는 바닥판 그림이 1/16칸 덜컹거리고, 움직이는 동안 도르래 바퀴가 돈다. 방에 들어올 때마다 처음 끝(`Start At Top`)에서 시작한다. 중력 반전 중에는 타지 않는다.
- **`PowerSwitch` 확장**: `One Way`(한 번 켜면 끌 수 없고 콜라이더를 꺼서 E와 불꽃의 대상에서 빠진다), `On Flag Id`(`[FlagId(Sets)]`, `One Way`일 때만. 켜는 순간 플래그를 켜고, 방에 들어올 때 켜져 있으면 처음부터 당겨진 채 시작). 기본값이 꺼져 있어 기존 레버는 그대로다.
- **공통 `PlatformRiders`**(`Entity/Platform/`): `PoweredMover`가 안에 들고 있던 "윗면 띠에 닿은 동적 물체 찾기, 함께 옮기기"를 빼서 엘리베이터와 같이 쓴다. **고친 버그**: 위로 올라가는 발판이 탄 것을 위치로도 옮기고 물리 엔진도 발판 속도만큼 밀어 올려서, 탄 것이 계속 통통 튀었다(엘리베이터 3칸/초에서 0.2초마다 0.12칸, 기존 세로 `PoweredMover` 2칸/초에서 0.064칸). 이제 가로와 아래 방향만 위치로 옮기고 위 방향은 물리에 맡긴다. 한 물체에 콜라이더가 여럿이면 한 번만 옮긴다.
- **확인한 것**(봇, `SetMoveInput`/`OnInputInteract`): 전원 전 올라서기와 호출 발판 무반응과 토스트, 레버 E → 고정, 콜라이더 꺼짐, 다시 E 무반응. 호출 발판으로 2.4초 만에 위 끝(6.000)에 섬. 걸어서 올라타 멈추면 출발, 도착 후 2초 그대로, 내렸다 다시 타면 반대로. 걸어서 지나가기만 하면 출발 안 함. 코기와 바닥판의 높이 차가 올라갈 때 0.620 고정, 내려갈 때 0.599~0.620. 상자도 실림(올라갈 때 0.505 고정, 내려갈 때 0.485~0.508). 홈에 상자가 있으면 0.08칸 위에서 기다렸다가 치우면 내려와 섬. 머리 위에 막는 것을 놓으면 0.086칸 앞에서 기다렸다가 치우면 끝까지 감. 플래그를 넣은 레버를 새로 만들면 처음부터 당겨진 채 고정, `Powered By Flag` 연결. 기존 `PoweredMover`: 가로 이동은 바뀌기 전과 같고(코기와 x 차이 1.000 고정), 세로 이동은 이동 중 0.901~0.915로 붙어 감(순간 정지하는 끝에서만 0.04칸 뜸). 나무 레버(기본값) 켜고 끄기 그대로. EditMode 156개 통과, 컴파일 경고는 기존 1건, `Validate Current Room` 통과, 플래그 보고서에 새 경고 없음. 화면으로 꺼진/켜진 모습 확인.
- 확인하지 않은 것: 실제 키보드로 타 보기, 실제 방에 놓기(아직 어느 방에도 없다), 움직이는 동안의 반복음(비워 둠, 출발 `LoftBump`, 도착 `LoftThump`, 레버 `LoftMechanism`, 잠김 `KoalaLocked`, 발판 `LoftTinySelect`는 임시), 쌓인 상자 위의 코기(바닥판 위에 직접 선 것만 탄 것으로 본다), 기존 방의 세로 `PoweredMover`(`Meadow_Ability` E2)를 직접 플레이.

## 3-41. 돌 타일 충돌 구멍 수정 (2026-11-28, 임시 씬과 플레이로 확인함)

돌 타일(`RetroRocks_rules_0`)로 지형을 칠하면 충돌이 칠한 대로 생기지 않고 일부 칸에만 생겼다(Room Builder 이전부터).
- **원인**: Corgi Engine 데모에서 온 이 룰 타일은 규칙 47개 중 위가 비어 있는 칸(맨 윗면)의 13개만 충돌이 `Sprite`이고 34개는 `None`이었다. 데모에서 아래로 뚫고 올라가 윗면에 서는 두꺼운 발판으로 쓰던 설정이다. 우리 `WallTilemap`은 단단한 벽이라 코기가 옆면으로 벽 속에 걸어 들어갔다. `RetroGroundDark`(29개 중 21개 `None`)도 같았고, 돌 낱장 타일 `RetroRocks_0~46`(쓰는 곳 없음)은 02_Resources 사본만 `None`이었다(원본은 `Sprite`).
- **수정**: 02_Resources 사본(`RetroRocks_rules_0`, `RetroGroundDark`, 돌 낱장 47개)의 충돌을 모두 `Sprite`로 바꿨다(그림의 물리 모양이 전부 16x16 사각형이라 칸 전체가 막힌다. 동굴 타일과 같다). 파일마다 `m_ColliderType` 줄만 바꿨다. Room Builder의 타일 칠하기가 "같은 타일의 다른 사본"을 고를 때(3-33장) 충돌도 비교하게 해서(`RoomTilePainter.SameLook`), 원본 돌이 칠해진 타일맵에서도 고친 사본으로 칠한다.
- **ThirdParty 원본은 그대로다**: `Last/map2-0`의 `WallTilemap`(돌 114칸 중 29칸만 충돌)과 `Synopsis`(204칸 중 52칸)가 쓴다. 씬을 불러올 때 타일 충돌을 다시 계산하므로 원본을 고치면 이 맵들의 동작이 바뀐다(M7 전까지 기존 맵을 바꾸지 않는다). 같은 이유로 이미 칠해 둔 칸은 다시 칠하지 않아도 고친 충돌을 쓴다.
- **확인**: 임시 씬(저장 안 함)에서 고치기 전에는 53칸 중 맨 윗면 12칸만 막혔고(동굴 타일은 53칸), 고친 뒤에는 가운데 구멍, 1칸 기둥, 1칸 띠가 섞인 56칸 모양에서 동굴 타일과 결과가 같다(칸마다 9개 점이 막힘. 복합 콜라이더 안쪽 경계선에 걸린 칸 중심 2개만 빠지는 것도 동굴과 같다). 플레이(`Meadow_Start 2`, 저장 안 함)에서 3x4칸 벽을 칠해 부딪쳤다: 고친 타일은 양쪽에서 막히고(오른쪽 끝 3.985 / 벽 4, 왼쪽 끝 7.015 / 벽 7) 윗면에 서고, 원본은 양쪽 모두 벽을 지나가고 윗면에만 선다. `Meadow_P01`의 `RetroGroundDark`는 충돌이 없는 배경 타일맵에만 있어 영향이 없다. 컴파일 오류 없음.

## 3-42. 레버로 여닫는 쇠창살 문 (2026-11-28, 시험 씬 `Test_IronGate`에서 봇으로 확인함)

엘리베이터(3-40장)와 같은 구조의 레버 장치다. 레버를 당기면 1칸 폭의 세로 쇠창살이 천장 덮개 속으로 올라가 열리고, 다시 당기면 떨어지듯 쾅 닫힌다. 닫혀 있으면 코기, 상자, **레이저**를 막는다. 놓는 법은 가이드 3장.
- **프리팹** `Puzzle/IronGate/IronGate`(루트 + `Bars`(Ground 레이어, 3/4칸 폭 콜라이더) + `Bars/Body`(Tiled 창살, 피벗이 아래라 무늬가 창끝과 함께 올라간다) + `Bars/Tips`(창끝) + `Housing`(천장 덮개, 충돌 없음) + `Dust`)와 `IronGateLever`(`PowerSwitch.prefab`의 변형, 엘리베이터 레버 그림, 당길 때마다 열고 닫음). 메뉴 `Corgi/Setup Iron Gate`(다시 실행하면 새로 만든다), Room Builder 퍼즐 칸에 둘 다 있다. 그림은 `Tools/sprite_gen/make_iron_gate.py`(`Sprites/Props/IronGate/`, 엘리베이터와 같은 청회색 쇠).
- **동작**(계산은 `Corgi.Core`의 `IronGateMotion`, 테스트 14개): 신호(`IPowerable`) 또는 `Opened By Flag`가 켜지면 열린다. 열 때는 일정한 속도(2.5칸/초, 3칸 문 1.2초), 닫을 때는 가속도 30, 최고 12칸/초로 떨어진다(3칸 약 0.45초). 도중에 신호가 바뀌면 그 자리에서 되돌아간다. 닫히는 동안 창살 아래에 코기나 상자(움직이는 물체)가 있으면 그 위에서 멈췄다가 비키면 0에서부터 다시 가속한다. 콜라이더는 보이는 창살과 같이 줄어들고(1/16칸 단위), 다 열리면 꺼진다. 방에 들어올 때는 첫 물리 프레임에 그 상태로 놓인다(움직이지 않는다). 쾅 닫힐 때 먼지와 약한 화면 흔들림, 소리(임시: 여는 `Scrape-wav`, 다 열림 `LoftThump`, 닫힘 `LoftImpact`, 레버 `LoftMechanism`).
- **레이저**: `Laser`는 Ground에 부딪히면 멈추므로 코드 수정 없이 막힌다. 창끝이 레이저 빔(두께 0.19)보다 높이 올라가야 지나간다.
- **확인한 것**(봇, `SetMoveInput`/`OnInputInteract`): 닫힌 문에 걸어 부딪치면 창살 앞(오른쪽 끝 10.110 / 창살 10.125)에서 막힘, 레버 E → 1.20초에 열림(0.4초에 1.000칸, 다 열리면 콜라이더 꺼짐), 열린 문 통과, 문 아래에 서서 레버를 끄면 창살 끝 0.948 / 머리 0.745에서 기다리고 비킨 0.26초 뒤 쾅 닫힘(콜라이더 다시 3칸), 4칸 문 B: 닫혀 있을 때 레이저 길이 7.110(창살 앞에서 멈춤), 레버를 당긴 1.06초 뒤 창끝 2.650(빔 2.405~2.595)에서 레이저가 벽까지(18.985) 지나감, 1.60초에 다 열림, 닫힐 때 창끝 2.368에서 다시 막힘, 문 아래 상자 위(창살 끝 1.240 / 상자 윗면 0.995)에서 기다렸다가 상자를 치우면 0.28초 뒤 닫힘. 화면으로 닫힘, 반쯤 열림(띠가 창끝과 함께 올라감), 열림(창살이 덮개 뒤로 사라지고 레이저가 지나감)을 확인했다. EditMode 170개 통과, 컴파일 경고는 기존 1건, `Validate All Rooms` 새 문제 없음.
- **알아 둘 것**: EditMode 테스트를 MCP로 돌리면 Test Runner가 저장 안 된 열린 씬을 저장한다(`SaveModifiedSceneTask`). 이번에 열려 있던 `Meadow_Start 2`의 편집이 이렇게 디스크에 저장됐다(커밋하지 않음). 테스트 전에 열린 씬이 수정됨(*)인지 본다.
- 확인하지 않은 것: 실제 키보드로 해 보기, 실제 방에 놓기, 중력 반전으로 천장에 선 코기의 끼임 방지(창살 끝 바로 아래에 있으니 막힘으로 보도록 짰지만 시험하지 않음), 덮개 위에 천장이 없는 곳.

## 3-43. 횃불과 광석 빛이 원래 색을 넘지 않게 (2026-11-28, 셰이더 계산으로 확인, 에디터 화면 확인은 아직)

`World/Torch/Torch`와 `World/MineralLight/Mineral`에 가까이 가면 코기와 사물이 원래 색을 넘어 거의 흰색이 됐다. 원하는 것은 **가장 가까이 가면 원래 색**이다.
- **원인**: 2D 조명은 빛을 모두 더한 값(전역 조명 + 빛들)을 그림 색에 곱한다. 두 프리팹의 빛이 더하기(Additive)이고 세기가 커서 1을 크게 넘었다. 횃불은 주황 x1.5 + `Rim Light`(회갈색 x6, 반경 4.7), 광석은 파랑 x1 + `Rim Light`(파랑 x8, 혼합 방식 2번 `Multiply with Mask`. 마스크 그림이 없는 그림은 마스크가 흰색이라 모든 그림에 더해진다). URP 공식으로 계산하면 동굴(전역 0.5)에서 횃불 바로 옆이 약 4배, 광석은 파란 채널이 약 4.9배였다. 빛 텍스처가 실수 형식(`B10G11R11`)이라 1에서 잘리지도 않는다.
- **고친 것**: 빛 4개를 모두 **흰색 x 세기 1, 겹침 `AlphaBlend`** 로 바꿨다. AlphaBlend는 빛을 더하지 않고 "앞서 그린 밝기(전역 조명, 다른 빛) → 이 빛의 색"으로 옮겨 가므로, 빛이 겹치거나 밝은 방(허브 등 전역 1.0)이어도 1을 넘지 않는다. 횃불 `Rim Light`는 안쪽 반경 3(이 안에서는 완전히 원래 색, 벽의 횃불 바로 아래에 선 코기도 포함. 처음 2였다가 사용자 요청으로 3), 광석 `Rim Light`는 혼합 방식 0번, 감쇠 0.5, 안쪽 반경 3으로 바꿨다(횃불과 같이 3). 광석의 계단식 빛 무늬(쿠키)는 AlphaBlend에서 알파가 섞는 비율이라서, 흰색에 예전 밝기 단계를 알파로 담은 `texture/Mineral/Sprites/SpotLight_Alpha.png`를 새로 만들어 쓴다(원래 `SpotLight.png`는 그대로).
- **안전장치 `RevealLight`**(`Entity/Common/`, 두 프리팹 루트에 붙음): 플레이 중에 자기와 자식의 Light2D를 AlphaBlend로 맞추고, 색 x 세기의 가장 큰 채널이 1을 넘으면 1로 낮춘다. 씬에서 인스턴스의 색이나 세기를 덮어쓴 경우용이다(기존 맵 `map2-3`, `map2-3Middle`의 분홍 광석 16개가 `Rim Light`를 분홍 x12로 덮어써 두었다. 씬은 고치지 않았다). 에디터 편집 중에는 값을 바꾸지 않는다(씬에 덮어쓰기가 생기지 않게).
- **바뀐 모습**: 예전 주황, 파랑으로 물들이던 색은 없어졌다(색을 넣으면 밝은 방에서 다른 채널이 어두워지므로). 불꽃과 광석 그림 자체의 색은 그대로다. 횃불 기준 거리별 밝기(전역 0.5): 0~3칸 1.00(예전 1.1~4.1), 3.5칸 0.77, 4칸 0.61, 4.5칸 0.53, 6칸 0.50(전역 0.4이면 3칸까지 1.00, 4칸 0.53, 6칸 0.40). 안쪽 반경을 바꾸면 이 구간이 그만큼 넓어지거나 좁아진다. 광석은 3칸 안 1.00(예전 파랑 2.0~4.9), 3.5칸 0.72, 4칸에서 전역 밝기로 돌아온다(바깥 반경이 4라 가장자리가 1칸으로 짧다. 계단식 무늬는 3~4칸 가장자리에만 보인다).
- **코기만 회색이던 문제**: 빛을 고친 뒤에도 씬뷰(회색 후처리 없음)에서 월드는 원래 색인데 코기만 회색빛이었고, 전역 조명을 1로 올려도 채도가 돌아오지 않았다. 빛과 무관하게 `PlayerInnerWorldColor`가 코기 그림의 셰이더(AllIn1, `_GreyscaleBlend`)에 회색화 0.8을 직접 걸고 있었기 때문이다. 같은 이유로 되찾은 지역(영구 컬러)에서도 코기만 80% 회색으로 남았다(`IsPlayerColorRestored`가 지역 복원을 보지 않는다). 탐험형 방(`RoomInfo.HasActiveRoom`)에서는 새 필드 `explorationRoomGreyscaleBlend`(기본 0)를 써서 코기도 월드와 똑같이 화면 후처리로만 회색이 되게 했다. `Last/` 맵은 `defaultGreyscaleBlend` 0.8 그대로다. 게임 뷰에서는 화면 전체가 0.9 회색이라 코기 채도가 약 2%에서 10%(월드와 같음)가 될 뿐이다.
- **영향 범위**: 횃불은 `World/` 방 거의 전부와 `Last/` 2챕터 맵, 광석은 `Last/` 2챕터 맵과 `map3-1`에만 있다(`World/`에는 아직 없다). 기존 맵도 같이 어두워지고 하얗게 날아가지 않는다.
- **알아 둘 것**: 새 빛을 만들 때도 "원래 색까지만"을 지키려면 겹침 AlphaBlend, 색 x 세기 1 이하, 혼합 방식 0번(전역 조명과 같은 것)으로 둔다. 혼합 방식이 다르면 다른 빛 텍스처에 그려져 결국 더해진다. AlphaBlend에서 그림자는 빛 색만 줄이므로 그림자 진 곳이 전역 밝기보다 어두워질 수 있다(지금 `World/`에는 그림자를 드리우는 물체가 없다). `Tools/compile_check.ps1`이 소스가 늘어 명령줄 길이 제한(`The filename or extension is too long`)에 걸려 실행되지 않던 것을, 컴파일러 인자를 응답 파일(`%TEMP%\corgi_compile_check\*.rsp`)로 넘기게 고쳤다(`/noconfig`는 응답 파일 안에서 무시되므로 명령줄에 둔다). 지금 128개 통과, 일부러 넣은 오류 파일은 오류 줄과 `exit=1`로 잡힌다.
- 확인하지 않은 것: 에디터와 게임 화면에서 실제 모습(이번 세션은 UnityMCP가 연결되지 않아 플레이로 보지 못했다), `map2-3` 분홍 광석의 런타임 결과, 광석 빛이 크기 물결(`Scale Wave`)로 커지고 작아질 때의 모습.

## 3-44. 잃어버린 주민: 수집 요소 (2026-11-28, 컴파일만 확인, 에디터 메뉴 실행과 플레이는 아직)

젤다 시간의 오카리나의 황금 스탈튤라 같은 수집 요소가 없어서, **숨겨진 길에 원래 허브 마을의 주민 10명**을 두기로 했다(사용자). E로 말을 걸면 고맙다고 하고 허브 마을로 돌아가고(`npc_{이름}_rescued`), 허브에 가면 그 주민이 서 있다. 모았을 때의 보상은 아직 정하지 않았다(CLAUDE.md 7장).
- **주민**: 솜 유령(`RetroGhost`), 꼬마 우주인(`RetroSpacemanIdle`), 감자 병정(`RetroSwordsman`의 칼 없는 대기 프레임)은 Retro 팩 그림, 고무 오리, 태엽 로봇, 주사위, 짝짝이 양말, 공룡 인형, 크레용, 털실 뭉치는 같은 화풍(검은 1px 외곽선, 기본색 + 그림자 + 하이라이트, 분홍 볼)으로 그렸다(`Tools/sprite_gen/make_villagers.py`, 24x24, 프레임 3장: 기본, 숨쉬기, 깜빡임, 출력 `Sprites/Characters/Villagers/`). `RetroBlobIdle`, `RetroFireball`은 이미 쓰고 있고 `RetroBlobWalk`는 동료 슬라임과 같은 모습이라 뺐다. 이름, 대사, 허브 자리는 `LostVillagerSetup.Villagers` 표에 있다(대사는 초안).
- **찾을 때**(`LostVillager_{이름}` 프리팹): `StoryEvent`(E, 한 번만, 끝나면 숨김) + 단계 `DialogueStep`(고맙다는 말) → `VanishStep`(떠오르며 투명해지고 별이 흩어짐) → `SetFlagStep`(`npc_{이름}_rescued`) → `VillagerCountToastStep`("고무 오리가 마을로 돌아갔다 (3/10)", 10명째에는 "잃어버린 주민을 모두 찾았다!"를 3초 뒤 하나 더 띄우고 그동안 코기가 멈춘다). 조사 반짝임이 붙어 있다. 새 단계 `VanishStep`, `VillagerCountToastStep`과 그림 넘기기 `SpriteFlipbook`은 다른 이벤트에도 쓸 수 있다.
- **허브에서**(`HubVillager_{이름}` 프리팹): `FlagGate`가 플래그가 켜졌을 때만 주민(`NpcDialogue`, 이름표, 코기를 봄, 반짝임)을 켠다. 자리(발 위치): 마을 바닥 감자 병정 (6.3, 0), 고무 오리 (−16.5, 0), 태엽 로봇 (16.5, 0), 첫 가지 발판 주사위 (−8.5, 1.05), 털실 뭉치 (8.5, 1.05), 중턱 광장 솜 유령 (−17, 10), 꼬마 우주인 (17, 10), 짝짝이 양말 (−11, 10), 공룡 인형 (11, 10), 크레용 (3, 10). 문, 표지판, 세이브 포인트와 가까운 곳은 피했지만 화면으로 보지 않았다.
- **찾은 수**: `Corgi.Core`의 `LostVillagers`(목록 `RescuedFlags`, `Total`, `CountRescued`), 테스트 `LostVillagersTests` 6개. 주민을 더하면 `FlagIds`, `LostVillagers.RescuedFlags`, `LostVillagerSetup.Villagers` 세 곳을 같이 고친다.
- **쓰는 법**: ① 메뉴 `Corgi/Setup Lost Villagers`(그림 임포트 설정, 프리팹 20개. 다시 실행하면 새로 만들어서 프리팹에서 손으로 고친 대사는 사라진다) ② `Hub_Village`를 열고 `Tools/Corgi/Villagers/Place Hub Villagers`(`HubRoom/Villagers` 아래에 10명, 이미 있으면 건너뜀) → 씬 저장 ③ Room Builder의 **수집 (잃어버린 주민)** 칸에서 숨겨진 길의 바닥 윗면에 놓는다(루트가 발 위치). 주민마다 한 곳에만, 씬 이름을 정한 뒤에 놓는다(`PersistentId`).
- **확인한 것**: `compile_check.ps1` 통과(런타임 131개), 에디터 스크립트와 EditMode 테스트를 같은 방식으로 따로 컴파일해 통과(테스트를 실행하지는 않았다), 그림 21장을 Retro 원본과 나란히 놓고 확인.
- 두 메뉴는 사용자가 실행해 프리팹을 커밋했고 허브에도 세웠다(2026-11-28). 숨겨진 길에는 아직 아무도 없다.
- 확인하지 않은 것: Test Runner 실행, 플레이(말 걸기 → 사라짐 → 알림 → 허브에 나타남), 허브 자리의 실제 화면, 어두운 방에서 주민이 잘 보이는지(그림은 조명을 받고 반짝임은 받지 않는다), 효과음(없음), 숨겨진 길 배치(아직 어느 방에도 없다. `Meadow_Start`의 비밀 방이 첫 후보).

## 3-45. 타일을 지운 자리에 남는 보이지 않는 벽 (2026-11-28, 저장된 씬 데이터로 원인 확인, 컴파일 확인, 에디터 실행과 플레이는 아직)

Room Builder로 타일을 지우면 그 자리에 충돌이 남을 때가 있었다(사용자, `Meadow_Start 2`, 플레이 모드에서도 남음).
- **원인**: 벽 타일맵(`RootGrid/WallTilemap`)은 `TilemapCollider2D`를 `CompositeCollider2D`에 합치고(Merge), 합친 모양(`m_CompositePaths`, `m_ColliderPaths`)은 씬 파일에 저장되어 방을 불러올 때 그대로 쓰인다. 벽 타일맵은 `RootGrid` 프리팹의 인스턴스라서, 합친 충돌을 다시 만들어도(`GenerateGeometry`) `PrefabUtility.RecordPrefabInstancePropertyModifications`로 기록하지 않으면 씬에 저장되지 않는다. 칠하기 도구는 타일맵만 Undo에 기록했으므로 **타일만 저장되고 충돌은 지우기 전 모양으로 남았다.** 플레이 모드도 씬을 다시 읽어서 같은 벽이 생긴다. Unity 타일 팔레트로 칠하거나 Undo로 되돌린 경우도 같다. 5장의 "스크립트로 칠한 타일맵은 콜라이더가 안 생길 수 있다"도 같은 원인으로 보인다. **Room Builder로 지운 칸이 남는 진짜 원인은 3-51장(타일 충돌 껐다 켜기)이다.**
- **확인(저장된 씬 데이터)**: 씬마다 저장된 타일과 저장된 합친 모양을 비교했다(칸 중심이 모양 안에 있는지). World 씬 34개 중 두 곳만 어긋났다. `Meadow_Start 2`(사용자가 고치던 중, 커밋 안 됨)는 x 15~16, y −12~−7의 12칸, `Meadow_Ability`(커밋된 상태)는 x 69~72, y 15~17의 12칸(알코브 위 공중의 4x3칸 벽)에 타일 없이 충돌만 있다. 타일은 있는데 충돌이 없는 칸은 없었다. 커밋된 `Meadow_Start 2`는 맞았다.
- **고친 것**
  - `TilemapColliderRebuild`(`Manager/`, 런타임): `RoomInfo`가 있는 방을 불러올 때마다(`sceneLoaded`) 타일맵 충돌을 지금 타일로 다시 만든다(`ProcessTilemapChanges` → `GenerateGeometry`). 저장된 모양이 틀려도 게임에는 영향이 없다. `RoomInfo`가 없는 `Last/` 맵은 그대로다.
  - `TilemapColliderWatcher`(`Editor/`, `[InitializeOnLoad]`): 타일이 바뀌면(`Tilemap.tilemapTileChanged`) 그 타일맵을, Undo/Redo 뒤에는 타일이 바뀐 타일맵을 한 프레임에 모아 다시 만들고 프리팹 인스턴스 값으로 기록한다. Room Builder 칠하기(`RoomTilePainter.RefreshColliders`)도 이것을 부른다.
  - 메뉴 `Tools/Corgi/Rebuild Tile Colliders`(열린 씬, 저장은 직접), `Tools/Corgi/Rebuild Tile Colliders (All World Rooms)`(World 씬을 하나씩 열어 바뀐 방만 저장, 이미 열려 있던 씬은 저장하지 않는다).
- **할 일(사용자)**: 에디터에서 `Tools/Corgi/Rebuild Tile Colliders (All World Rooms)`를 한 번 실행해 `Meadow_Ability`를 고치고, `Meadow_Start 2`는 열린 채로 `Tools/Corgi/Rebuild Tile Colliders`를 실행한 뒤 저장한다. 그 뒤로는 칠하고 지울 때마다 자동으로 맞춰진다.
- 확인하지 않은 것: 에디터에서 메뉴 실행과 자동 갱신(이번 세션은 UnityMCP가 연결되지 않았다), 플레이로 벽이 사라진 것, 큰 방(`Meadow_C01`)을 불러올 때 다시 만드는 시간, 씬을 열 때도 `tilemapTileChanged`가 불리는지(불리면 어긋난 방은 열자마자 고쳐지고 수정됨(*)이 된다). 메뉴가 씬을 다시 저장하면 다른 값(일시정지 UI 위치 등)까지 다시 써질 수 있다(3-33장).

## 3-46. 거꾸로 발바닥은 반전 표시 위에서만 (2026-11-28, 컴파일만 확인, 프리팹 메뉴 실행과 플레이는 아직)

결정(사용자): 중력 반전을 아무 데서나 쓰지 않고 **정해진 표시 위에서만**, 능력을 얻었을 때만 쓴다. 바닥 표시는 Retro 팩 `RetroProps1_5`(파란 블록, 위쪽 화살표), 천장 표시는 `RetroFallingBlock`(주황 블록, 아래쪽 화살표).
- **`GravityFlipPad`**(`Entity/Ability/`): 1칸의 단단한 블록(Ground 레이어, `BoxCollider2D` 1x1, 루트가 칸 가운데). `Side`가 `Floor`면 평소 중력으로 위에 서 있을 때, `Ceiling`이면 뒤집혀 천장에 서 있을 때만 듣는다. 코기의 몸 가운데가 표시 폭 안에 있고 발(뒤집혔으면 머리 쪽)이 표시 면에서 0.12칸 안이며 바닥에 서 있으면(`IsGrounded`) "위에 서 있다"로 본다. 켜진 표시는 정적 목록에 올라가 `FindUnder`로 찾는다(트리거 없음). 쓸 수 있는 동안 그림이 깜빡인다.
- **`PlayerAbilities`**: `CanUse(GravityFlip)`에 "표시 위에 서 있다"(`PadUnderPlayer`)를 더했다. 능력이 있고 방이 허용하는데 표시 밖에서 Q를 누르면 "거꾸로 발바닥은 화살표 표시 위에서만 쓸 수 있다"가 뜬다(1.5초 간격, 이동이 잠긴 동안은 조용히 무시). 능력 줄은 표시 위에서만 밝아진다. 획득 안내 문구(`AbilityCatalog`)는 "화살표 표시 위에서 [Q]로 중력을 뒤집는다". 방 허용(`RoomInfo.allowGravityFlip`), 봉인 구역, 착지해야 다시 쓰기, 스위치 잠금 규칙은 그대로다.
- **프리팹**: 메뉴 `Corgi/Setup Gravity Flip Pads`가 `Abilities/GravityFlipPad/GravityFlipPad_Floor`, `_Ceiling`을 만든다(다시 실행하면 새로 만든다). Room Builder "아이템과 능력" 칸에 둘 다 있다.
- **기존 방에 표시가 아직 없다(진행이 막힌다)**. 아래 자리는 지금까지 아무 데서나 Q를 쓰던 곳이라 표시를 놓아야 한다(좌표는 이 문서의 기록 기준, 놓을 때 화면으로 맞춘다).
  - `Meadow_Ability`(**초원 진행 필수**): 알코브 바닥(윗면 y=12)의 천장 문(x=94) 아래쪽에 바닥 표시. 천장에서 다시 내려오게 하려면 천장에도 표시.
  - `Meadow_Rift`(**초원 진행 필수**): R1 구덩이(x 16~27) 앞 바닥 표시와 건너편 천장 표시, R2 구덩이(x 40~57) 앞 바닥 표시와 건너편 천장 표시(가운데 회색 벽은 그대로), R3 통로(x 69~72) 아래 바닥 표시와 통로 꼭대기 천장 표시.
  - `Meadow_Start`(튜토리얼 1) 비밀 방: 천장 구멍(x 2~4) 아래 바닥 표시, 비밀 방(x 0~8, y 6~9) 천장에서 통로를 벗어난 곳에 천장 표시.
  - 시험 씬 `Test_Abilities`, `Test_StoryEvent`도 표시가 없어 Q가 안 된다.
- 확인하지 않은 것: 메뉴 실행, 플레이(표시 위 판정, 깜빡임, 안내 문구, 표시를 타일 위에 겹쳐 놓았을 때), 위 방들에 표시 놓기. 표시를 놓기 전까지 초원 챕터는 끝까지 갈 수 없다.

## 3-47. 레버를 당기면 작동한 장치를 보여 주는 카메라 연출 (2026-11-28, 컴파일만 확인, 플레이는 아직)

요청(사용자): 나무 레버, 엘리베이터 레버 등 무언가를 작동시키는 레버를 당기면, 작동한 오브젝트가 씬에 있을 때 카메라를 그쪽으로 옮겨 클로즈업하고 작동했다는 것을 강조한다.
- **`CameraFocusShot`**(`Manager/`): 우선순위가 높은 Cinemachine 카메라를 잠깐 하나 더 띄워 Brain 블렌드로 옮겨 가고(0.6초), 머문 뒤(레버 `Focus Hold Seconds`, 기본 1.2초) 그 카메라를 꺼서 원래 카메라로 돌아온다(0.5초). 원래 카메라는 계속 코기를 따라가므로 돌아올 때 튀지 않고, 방 경계(Confiner2D)는 원래 카메라의 것을 복사해 쓴다. 블렌드 시간은 Brain의 기본 블렌드(2초)를 잠깐 바꿨다가 되돌린다. 크기는 대상 범위 + 여백 1.5칸에 맞추되 3칸보다 더 다가가지 않고, 원래보다 멀어지지 않는다. 그동안 코기는 이동 잠금, E는 이 연출이 받아 버린다(`AddForcedInteractable`). 도착하면 대상 둘레로 별 10개가 흩어진다. 겹치는 연출은 `CameraFocusSequenceLock`으로 막는다(구멍, 클리어 도어 연출과 같은 잠금). 도중에 방을 떠나도 `OnDestroy`가 잠금, 블렌드, 미뤄 둔 신호를 정리한다.
- **`PowerSwitch`**(나무 레버, 엘리베이터 레버, 쇠창살 문 레버는 이 프리팹의 변형): 코기가 E로 당기면 레버 그림과 소리는 바로 바뀌고, **대상에 보내는 신호는 카메라가 도착한 순간 보낸다**(문이 열리고 등이 켜지는 모습이 보이게). 보여 줄 범위는 켜져 있는 대상들의 그림 범위를 합친 것이고, 엘리베이터는 `ICameraFocusTarget`으로 바닥판 쪽을 보여 준다. 새 필드: `Focus Camera`(기본 켬), `Focus Only First Time`(기본 켬, 방에서 처음 당길 때만. 퍼즐처럼 자주 당기는 레버가 번거롭지 않게), `Focus Hold Seconds`, `Activated Sfx`(비어 있음). 불꽃이 누를 때, 대상이 없거나 꺼져 있을 때, 다른 연출이 돌고 있을 때는 연출 없이 바로 신호를 보낸다.
- **엘리베이터 깔림**: 3-40장에 적었다.
- 확인하지 않은 것: 플레이(카메라가 옮겨 가고 돌아오는 모습, 클로즈업 크기, 별, 블렌드 중 일시정지), 대상이 방 경계 가장자리에 있을 때, 여러 대상을 가진 레버, 엘리베이터 깔림 판정.

## 3-48. 허브에 처음 들어올 때: 위에서 내려오는 카메라와 게임 로고 (2026-11-28, 컴파일만 확인, 메뉴 실행과 플레이는 아직)

요청(사용자): 튜토리얼에서 처음 허브로 갈 때 카메라가 허브 위에서 아래로 내려오며 "이상한 나라의 코기" 로고를 띄워, 이제 진짜 게임이 시작된다는 느낌을 준다.
- **로고**: 프로젝트에 로고 그림이 없어서 새로 만들었다(`Tools/sprite_gen/make_title_logo.py`, Pillow 필요 → `Assets/02_Resources/Sprites/UI/TitleLogo.png`, 220x101). 도트 글꼴 Galmuri11(12px에서 또렷하다, 11px은 깨진다)로 "이상한 나라의"(x2, 분홍)와 "코기"(x4, 굵게, 노랑→주황)를 찍고 남색 외곽선과 그림자, 반짝임, 영어 이름을 붙였다(처음 넣었던 Retro 코기 그림은 사용자 요청으로 뺐다). **오버레이는 화면 회색화를 받지 않아서** 채색된 로고가 회색 허브 위에서 어색했다(사용자). 그래서 그림 자체를 셰이더와 같은 계산(선형 공간 밝기 0.299/0.587/0.114, 회색 정도 0.9 = 지역을 되찾기 전 탐험형 방)으로 회색 처리해 저장한다. 채색 로고가 필요하면 `--grey 0`으로 만든다.
- **새 단계(다른 연출에도 쓴다)**: `ShowImageStep`(그림을 화면에 서서히 띄웠다 사라지게 함, `ScreenImageOverlay`: 오버레이 캔버스라 회색화를 받지 않고, 화면 높이의 목표 비율에 가장 가까운 정수 배율로 키워 도트가 번지지 않음, 기본은 기다리지 않음), `CameraPanStep`(시작 지점으로 끊어 옮긴 뒤 코기까지 천천히 내려오고 평소 카메라로 돌아옴. 시작 지점을 비우면 방 카메라 경계 맨 위). 카메라 이동은 `CameraFocusShot.BeginPan`(3-47장의 연출에 이동 방식을 더함: 잠깐 띄운 카메라를 끊어 옮기고 위치를 옮긴다)이 맡는다. `CameraFocusSequenceLock`은 풀지 못한 채 파괴된 소유자를 없는 것으로 보게 했다.
- **허브 이벤트**: 메뉴 `Tools/Corgi/Events/Add Hub Intro`(Hub_Village를 연 채로)가 `HubRoom/HubIntro`를 만든다: `StoryEvent`(방이 시작될 때, 한 번만, 끝나면 숨김, 코기 잠금) + `1_Logo`(로고 0.8초 나타남, 3초, 0.8초 사라짐) + `2_CameraPan`(맨 위에서 코기까지 6초, 0.6초에 걸쳐 평소 카메라로). 로고 임포트 설정(Point, 무압축)도 맞춘다. 이미 있으면 만들지 않는다.
- 알아 둘 것: 한 번 본 기록은 `PersistentId`라 세이브 포인트에서 저장된다(저장 전에 껐다 켜면 다시 나온다). 다시 보려면 새 게임. 방이 시작되고 코기가 생길 때까지 잠깐 평소 화면이 보였다가 맨 위로 끊어 옮길 수 있다(장면 전환 페이드에 가려질 것으로 본다).
- 확인하지 않은 것: 메뉴 실행, 플레이(로고 크기와 위치, 카메라가 경계 안에서 내려오는 모습, 끝나고 평소 카메라로 이어지는 모습).

## 3-49. 거꾸로 발바닥은 반전 표시 위에서 E로 (2026-11-28, 컴파일만 확인, 플레이는 아직)

결정(사용자): 반중력이 이제 상시 능력이 아니라 표시 위에서만 쓰는 것이므로 Q 대신 **표시 위에서 E**로 작동시킨다. 그리고 바뀐 방식과 안 맞는 반중력 요소를 찾아 지우거나 고친다.
- **E로 작동**: `GravityFlipPad`가 실행 중에 자식 `InteractArea`(Interactable 레이어의 트리거, 표시 폭 x 1.2칸, 바닥 표시는 위쪽, 천장 표시는 아래쪽)와 `GravityFlipPadSwitch`(`IInteractable` + `IInteractionGate`)를 만든다. 표시 블록은 Ground 레이어라 E 탐색에 잡히지 않아서다. 실행 중에만 만들므로 이미 커밋한 프리팹은 그대로 쓴다. 능력이 있고 이 표시 위에 서 있으면 `PlayerAbilities.TryUseGravityFlip()`. 능력이 없으면 막혀서 "위(아래)쪽 화살표가 새겨진 블록이다. 지금은 아무 일도 일어나지 않는다."가 대화창에 뜬다. 능력이 있는데 옆에 서서 누르면 "화살표 표시 위에 올라서서 E를 누른다" 알림(1.5초 간격). 표시 면의 위치는 콜라이더 크기와 오프셋으로 직접 계산한다(Awake 시점의 bounds를 믿지 않는다).
- **지운 것**: Q 입력(`Platformer.inputactions`의 `Ability` 액션과 Q 바인딩, 생성 코드 `Platformer.cs`의 같은 부분, `PlayerInput.OnAbility`, `PlayerAbilities.OnInputAbility`와 그 안내 알림 둘), **방 단위 허용 `RoomInfo.allowGravityFlip`**(와 `AllowGravityFlip`, `CurrentAllowsGravityFlip`. 표시를 놓지 않은 방은 원래 못 쓰므로 필요 없다. 허브, 퍼즐 방도 표시를 놓지 않으면 된다. 씬에 남은 값은 쓰이지 않고 다시 저장할 때 사라진다), 이 값을 쓰던 Room Builder의 `RoomInfo` 만들기와 동굴 방 틀(`CaveRoomScaffold`)의 대입(그대로 두면 `FindProperty`가 null이라 메뉴가 예외로 멈춘다), HUD 능력 줄의 `[Q] 거꾸로 발바닥`(줄에는 키로 쓰는 색 번짐만 남는다. 쓸 수 있는 표시는 깜빡임으로 알린다).
- **고친 것**: 획득 안내(`AbilityCatalog`) "화살표 표시 위에 서서 E를 누르면 중력을 뒤집는다", 디버그 도구 문구, Room Builder의 표시 설명, 문서(CLAUDE.md 2장, 7장의 "능력 조작 방식" 미정 항목 삭제, design.md 능력 표와 10장, 이 문서 6장, 가이드의 `RoomInfo` 설명, 조작 목록).
- **그대로 둔 것**: 능력 봉인 구역(`AbilityBlockZone`, 색 번짐과 구역 안의 표시를 막는다), 뒤집은 뒤 착지해야 다시 쓰기, 스위치가 방향을 잠그면 거부, 이동 잠금 중 거부, 봉인 구역에 뒤집힌 채 들어가면 원래대로, 방 경계 안전장치(`RoomBoundsGuard`), 디버그 F7.
- 씬과 프리팹의 문구에 Q 안내는 없었다(확인함). 시험 씬 `Test_Abilities`, `Test_StoryEvent`는 Q로 시험하던 곳이라 표시를 놓아야 다시 시험할 수 있다.
- 확인하지 않은 것: 플레이(표시 위 E, 옆에서 E, 능력 없이 E, 천장 표시), Unity가 입력 에셋을 다시 읽고 `Platformer.cs`를 다시 만들 때 손으로 고친 것과 같은지.

## 3-50. 배경이 장식을 가리지 않게 (2026-11-29, 씬 파일로 계산해 확인, 에디터 화면 확인은 아직)

배경 프리팹(구름, 산맥, 동굴, 숲)이 장식 오브젝트를 가렸다(사용자). 배경은 정렬 순서 0(동굴은 −2, −3)인데 장식은 −1~−4(숲 장식 −2~−4, `Tree1/2` −3, 소품 −1)이고 `RootGrid`의 배경 타일맵도 −1이라 배경 뒤로 들어갔다. 구름, 산맥, 숲의 가장 먼 겹은 완전히 불투명한 하늘(600 x 40칸 사각형)이라 그 뒤는 전혀 보이지 않는다.
- **고친 것**: 네 프리팹의 렌더러를 −100으로 내렸다(구름, 산맥, 숲은 0 → −100, 동굴은 −2 → −102, −3 → −103). 모두 같은 만큼 내려서 시놉시스처럼 배경을 여럿 겹친 씬에서도 배경끼리의 앞뒤는 그대로다. 숲, 구름, 산맥의 네 겹은 같은 순서이고 z(거리)로 앞뒤가 정해진다(예전과 같음). 장식은 −99 이상이면 배경 앞에 그려진다. 허브, `Meadow_Ability`, `Meadow_C01`, `Meadow_Rift`, `PinkMountain_C01`, `Final_C01`에서 −10으로 덮어쓴 값은 그대로 두었다(장식보다 뒤라서 문제없다).
- **기존 맵은 그대로 보이게 했다**: 기존 맵 5곳에는 지금까지 하늘에 가려져 보이지 않던 타일맵이 있어, 배경을 내리면 갑자기 드러난다. `map1-4`, `map1-4Middle`의 `WallTilemap (alpha)`(−1, 땅 타일 1188칸), `map1-S`, `map1-SMiddle`의 `KillTilemap`(−1, 용암), `map3-6`의 `KillTilemap`(−1, 용암)이다. 이 다섯 씬의 배경 인스턴스에만 렌더러 4개의 정렬 순서 0을 덮어써 예전 모습을 유지했다(씬 파일에 덮어쓰기 4줄씩만 더함). 다른 기존 맵, 시놉시스, 엔딩, 메인 메뉴는 −1~−103 사이에 보이는 것이 없어서(투명하게 꺼 둔 타일맵이나 빈 타일맵뿐) 화면이 바뀌지 않는다.
- 확인한 방법: 배경을 쓰는 씬 69개에서 렌더러와 타일맵의 실제 정렬 순서(중첩 프리팹 `RootGrid`와 씬 덮어쓰기 포함), 타일 수, 투명도를 씬 파일로 계산했다.
- 확인하지 않은 것: 에디터와 게임 화면(이번 세션은 UnityMCP가 연결되지 않았다).

## 3-51. 지운 타일의 충돌이 남는 진짜 원인: 타일 충돌 껐다 켜기 (2026-11-29, 별도 시험 프로젝트에서 재현하고 고친 것을 확인, 실제 에디터에서도 확인함)

3-45장 뒤에도 Room Builder로 사각 지우기를 하면 충돌이 그대로 남았다(사용자, `Meadow_C00`). 저장된 `Meadow_C00`에서도 타일이 없는 x 0~3, y 0~7(32칸)과 (5, 10)에 충돌이 있었다. 같은 때 칠한 y=11 줄은 충돌이 맞았다(칠하기는 되고 지우기만 안 됨). `Tools/Corgi/Rebuild Tile Colliders`는 매번 "맞습니다"라고 했다.
- **원인**: `RoomTilePainter.RefreshColliders`가 충돌을 갱신하려고 `TilemapCollider2D`를 껐다 켰다(`enabled` false → true와 `map.RefreshAllTiles()`. 칠하기를 처음 만들 때부터 있던 코드). 타일을 지운 직후, 변경이 처리되기 전에 껐다 켜면 지운 칸의 충돌이 합친 충돌에 **영영 남는다**.
  - 그 뒤로는 다음 어느 것도 풀지 못한다: `ProcessTilemapChanges` + `GenerateGeometry`(3-45장의 다시 만들기와 메뉴), 기다리기, 합친 충돌 껐다 켜기, 타일 충돌 다시 껐다 켜기.
  - 칠할 때는 같은 순서여도 맞게 생긴다.
  - 3-45장의 기록 문제도 있었지만, 지우기가 안 된 것은 이것 때문이었다.
- **확인 방법**: UnityMCP가 없어서, 같은 버전(6000.2.6f2)으로 작은 시험 프로젝트를 따로 만들어 배치 모드(`-batchmode -executeMethod`)로 돌렸다.
  - 구성: 타일맵 + `TilemapCollider2D`(Merge) + `CompositeCollider2D`. 그리드 충돌 타일과 스프라이트 충돌 타일, 일반 오브젝트와 프리팹 인스턴스, 저장 후 다시 열기까지 시험했다.
  - 지우기만 하면 다음 프레임에 맞았다. 껐다 켜기를 넣으면 지운 16칸의 충돌이 저장 후 다시 열어도 남았다.
- **고친 것**
  - `RoomTilePainter.RefreshColliders`: 껐다 켜기와 `RefreshAllTiles`를 지우고 `TilemapColliderWatcher.RebuildAndRecord`만 부른다. `CaveRoomScaffold`(동굴 방 틀)의 같은 껐다 켜기도 `RebuildAndRecord`로 바꿨다.
  - `TilemapColliderRebuild.Rebuild(collider, reattach)`: `reattach`면 변경 처리와 다시 만들기 뒤에, 타일 충돌을 합친 충돌에서 잠깐 뗐다가(`compositeOperation` None → 원래 값) 다시 붙여 한 번 더 만든다. 이미 틀어진 충돌은 이 방법만 풀었다. 에디터(`RebuildAndRecord`, 메뉴 둘)가 쓴다. 플레이 중 방을 불러올 때는 쓰지 않는다(불러온 방은 변경 처리만으로 맞았다).
  - "바뀌었는지"를 변경 처리 **전** 모양과 비교한다. 예전에는 처리 뒤 모양과 비교해서, 변경 처리만으로 고쳐진 방을 "그대로"로 셌다. 그래서 `(All World Rooms)`가 그런 방을 저장하지 않았다.
  - `RebuildAndRecord`가 맞춘 타일맵은 자동 감시의 대기 목록에서 뺀다(다음 프레임에 또 만들지 않는다).
- **시험 결과(모두 맞음)**
  - 같은 프레임 칠하기와 지우기, 한 칸 지우기, Undo/Redo, `ClearAllTiles` 뒤 칠하기
  - 이미 틀어진 상태(일반 오브젝트, 프리팹 인스턴스)
  - 기록 → 저장 → 다시 열기
  - 메뉴 `Rebuild Tile Colliders`가 틀어진 상태를 "다시 만들었습니다"로 고침
  - 떼었다 붙이기는 1,500칸 방에서 약 2ms다. 타일 충돌의 `compositeOperation` 덮어쓰기는 씬에 생기지 않는다.
- **알아 둘 것**: 타일 충돌은 **껐다 켜서 갱신하지 않는다**. 스크립트로 칠한 뒤에는 `RebuildAndRecord`만 부른다. 배치 모드에서는 `EditorApplication.delayCall`이 돌지 않는다. 그래서 자동 감시(`TilemapColliderWatcher`의 다음 프레임 처리)는 아래처럼 실제 에디터에서 확인했다.
- **실제 에디터에서 확인(UnityMCP)**
  - `Meadow_C00`에서 Room Builder와 같은 순서로 확인했다. Undo 기록 → 3×3 칠하기 → `RefreshColliders` 순서로 하면 충돌 9칸이 생기고, 사각 지우기 → `RefreshColliders`를 하면 같은 호출 안에서 0칸이 된다.
  - Undo로 지우기를 되돌리면 자동 감시가 다음 프레임에 9칸을 다시 만든다. 칠하기까지 되돌리면 원래 상태다.
  - 컴파일 오류는 없다.
- **고친 방**: 두 방의 지운 자리 충돌을 실제 에디터에서 없애고 저장했다. 저장된 파일에서 "타일 없는 충돌"이 0칸이다.
  - `Meadow_C00`(33칸: x 0~3, y 0~7과 (5, 10)): 메뉴 `Rebuild Tile Colliders`로 고쳤다. 저장하기 전에는 수정되지 않은(dirty가 아닌) 상태였다.
  - `Meadow_Ability`(3-45장의 12칸): 이 방만 따로 열어 고쳤다. 파일 변경은 합친 충돌 값과, 3-49장에서 없앤 `allowGravityFlip` 한 줄의 삭제뿐이다.
  - `(All World Rooms)`는 문제없는 방도 점 순서만 바꿔 다시 저장할 수 있어 돌리지 않았다.
  - `Hub_Village`, `Meadow_C00`의 "충돌 없는 타일" 3칸씩은 벽 타일맵에 칠한 꽃 타일(원래 충돌 없음)이다.
- 확인하지 않은 것: 마우스로 직접 하는 사각 지우기, 붓, 지우개. 코드 경로는 위에서 시험한 `RefreshColliders`와 같다.

## 3-52. 능력을 가진 채 플레이 시작: `Tools/Corgi/Play Test` (2026-11-29, 실제 에디터에서 확인함)

사용자가 방을 직접 플레이로 시험하는데 슬라임 없이 생성되어 색 번짐 퍼즐을 시험할 수 없었다. `ExplorationDebugTools`는 씬마다 붙여야 해서 불편했다.
- **메뉴** `Tools/Corgi/Play Test/Start With All Abilities`. 체크 표시로 켜고 끈다(`PlayTestStartMenu`, `Editor/`).
  - 값은 이 컴퓨터의 `EditorPrefs`에 남아 끌 때까지 모든 플레이에 적용된다.
  - 플레이 중에 바꾸면 지금 플레이에도 바로 적용된다(끄면 능력을 거둔다).
- **"모든 능력"**: `AbilityIds`의 `public const string` 전부를 리플렉션으로 모은다. **새 능력을 `AbilityIds`에 더하면 메뉴를 고치지 않아도 따라온다**(사용자 결정, 처음 만든 판은 슬라임과 거꾸로 발바닥 두 항목이었다).
  - 색 번짐은 능력 목록이 아니라 슬라임 합류 플래그로 쓰므로 그 플래그를 켠다(어깨 슬라임도 보인다).
  - 나머지는 `PlayerAbilities.Grant`로 준다. `Grant`가 아닌 다른 조건으로 쓰는 능력이 생기면 `PlayTestStartState.SetAbility`에 그 조건을 더한다.
- **적용**(`PlayTestStartState`, `Test/`, 에디터 전용): `GameSession`이 비워진 뒤, 씬의 `Awake`보다 먼저(`BeforeSceneLoad`) 능력을 켠다. 콘솔에 `[PlayTest] 모든 능력(...)을 가진 채 시작합니다`를 남긴다.
  - 첫 씬이 `Assets/00_Scenes/World/` 아래일 때만 적용한다. `Last/` 맵에서는 슬라임이 구멍 연출을 바꾸므로 적용하지 않는다.
  - 메인 메뉴의 새 게임은 `GameSession.Reset()`으로 지우므로 새 게임 흐름도 그대로다.
  - 진행 플래그(챕터 클리어, 동굴 재료, 지름길 문 등)는 켜지 않는다. 필요해지면 시작 플래그를 고르는 기능을 더한다(사용자에게 제안한 2번안).
- **확인**: 메뉴를 켜고 `Meadow_C00`을 플레이했다. 시작 프레임에 슬라임 합류, 색 번짐, 거꾸로 발바닥이 켜졌고 어깨 슬라임이 보였다. 플레이 중에 메뉴를 끄면 셋 다 꺼지고, 다시 켜면 돌아왔다. 컴파일 경고는 기존 것뿐이다.
- 확인하지 않은 것: `Last/` 씬에서 적용되지 않는 것(코드만 확인).

## 3-53. 능력 수치를 플레이 중에 보며 조정: `AbilityTuning` 에셋 (2026-11-29, 실제 에디터에서 확인함)

사용자가 능력 수치를 직접 보면서 맞추고 싶어 했다. 그런데 `PlayerColorBloom`은 프리팹에 없고 `PlayerInput`이 실행 중에 붙여서, 플레이 중에 인스펙터에서 바꿔도 플레이를 끄면 사라졌다(게이지 수치는 시작할 때 한 번만 읽어서 플레이 중에도 반영되지 않았다). 수치를 바꾸려면 코드 기본값을 고쳐야 했다.
- **에셋** `Assets/Resources/AbilityTuning.asset`(`AbilityTuning`, `Entity/Ability/`): 능력 수치를 모은 ScriptableObject. 지금은 **Color Bloom** 묶음(`ColorBloomTuning`: 반경, 가장자리, 퍼지고 줄어드는 곡선, 슬라임으로 모임, 게이지 4개, 띠, 슬라임 빛) 하나다. 값과 뜻은 3-36장의 표와 인스펙터 툴팁에 있다.
  - **플레이 중에 인스펙터에서 바꾸면 다음 프레임부터 반영되고, 플레이를 꺼도 값이 남는다**(씬 오브젝트와 달리 에셋은 되돌아가지 않는다). Ctrl+S(또는 File/Save Project)로 디스크에 쓰고, 에셋을 커밋하면 확정된다.
  - `PlayerColorBloom`은 자기 필드 대신 매 프레임 `AbilityTuning.Current.colorBloom`을 읽는다. 게이지는 `BloomGauge.SetTiming`(새로 추가, 남은 양과 켜짐 상태는 그대로 두고 다음 `Tick`부터 새 값)으로 매 프레임 맞춘다.
  - 에셋이 없으면 코드 기본값(필드 초기값)으로 동작하고 경고를 한 번 남긴다.
- **메뉴** `Tools/Corgi/Play Test/Ability Tuning`: 이 에셋을 선택해 인스펙터에 띄운다(없으면 코드 기본값으로 만든다). 플레이 중에도 된다.
- **새 능력에 조정할 수치가 생기면** `[Serializable]` 묶음 클래스를 하나 만들어 `AbilityTuning`에 필드로 달고, 능력 컴포넌트가 `AbilityTuning.Current`에서 읽게 한다. 거꾸로 발바닥은 지금 조정할 수치가 없다(표시의 깜빡임만 `GravityFlipPad`에 있다).
- **주의**: 판정 반경(`maxRadius`)을 바꾸면 이미 만든 방의 퍼즐 거리(레벨 가이드의 4.9칸, 수정과 벽의 위치)도 달라진다. 띠와 가장자리의 단계 수, 띠 색은 그대로 머티리얼(`InnerWorldColorRestore.mat`)에 있다(플레이가 이 머티리얼에 런타임 값을 써 넣으므로 플레이 중에는 바꾸지 않는다, 10장).
- **확인**: 컴파일 경고는 기존 것뿐. `Meadow_C01`을 플레이하며 에셋 값을 인스펙터와 같은 방식(`SerializedObject`)으로 바꿨다: 판정 반경 3, 게이지 1초 → 번짐을 켜자 반경이 0.39초에 3.000에서 멈췄고 게이지가 1초 기준으로 줄었다(0.50초에 0.499). 플레이를 끈 뒤에도 에셋 값이 3, 1로 남아 있었다(그 뒤 4.9, 3.5로 되돌렸다). `BloomGauge.SetTiming`의 새 EditMode 테스트(`SetTiming_KeepsValueAndState_AndAppliesFromNextTick`)는 컴파일되고 같은 단계를 직접 실행해 맞았고, 3-54장 작업 뒤 Test Runner로 EditMode 182개가 모두 통과했다.

## 3-54. 색 번짐이 꺼지기 전 깜빡임 (2026-11-29, 플레이로 박자와 화면을 확인함)

요청(사용자): 번짐이 꺼지기 전에 깜빡이는 연출. 게이지가 다하는 순간을 미리 알 수 없었다.
- **동작**: 켜져 있는 동안 남은 시간(게이지 × `drainSeconds`)이 `warnSeconds`(1초) 아래로 내려가면, 번짐 원 안의 색이 어두운 박자와 밝은 박자를 번갈아 보인다. 경고에 들어서는 순간 먼저 어두워지고, 한 박자의 길이가 `blinkStartInterval`(0.18초)에서 `blinkEndInterval`(0.06초)로 줄어 끝날수록 빨라진다. 어두운 박자에는 색이 `blinkDimStrength`(0.35)만 남고 가장자리 띠도 같이 어두워진다. 일찍 끄거나 다 써서 꺼진 뒤 줄어드는 동안은 깜빡이지 않는다. 수치는 모두 `AbilityTuning` 에셋의 "꺼지기 전 깜빡임"이다(3-53장).
- **판정은 그대로**: 깜빡임은 그리기만 바꾼다. `GetBloomAmountAt`(사물이 깨어나는 판정)은 실제로 꺼질 때까지 그대로라서, 깜빡이는 동안 색 발판이 사라지거나 수정이 꺼지지 않는다.
- **코드**: 박자 계산은 `Corgi.Core`의 `BloomBlink.IsDim`(상태 없이 남은 시간만으로 정한다. 박자 길이가 직선으로 바뀌므로 1/길이를 적분한 값의 짝홀로 판단. 테스트 `BloomBlinkTests` 5개). `PlayerColorBloom`이 그 결과로 세기를 정해 `WorldColorStateManager.SetBloom(..., visualStrength)`에 넘기고, 매니저가 셰이더의 새 속성 `_BloomStrength`(기본 1)에 쓴다. 셰이더는 번짐 마스크와 띠에 이 값을 곱한다. 번짐이 꺼지면 1로 돌아간다. `_BloomStrength`도 플레이가 머티리얼에 써 넣는 값이라 10장의 정리 목록에 더했다.
- **확인**: 컴파일 경고는 기존 것뿐, 셰이더 오류 없음, EditMode 182개 통과. `Meadow_C01` 플레이(사용자가 바꿔 둔 게이지 5초, 반경 6): 남은 1.000초에 어두워지기 시작해 박자 길이가 0.171 → 0.151 → 0.136 → 0.117 → 0.103 → 0.093 → 0.082 → 0.075 → 0.064초로 줄었고(어두운 박자 5번), 꺼진 뒤 세기 1. 어두운 박자 동안 원 안(코기에서 2칸)의 판정 값은 1 그대로. 같은 프레임을 어두운 박자와 밝은 박자로 찍어 비교했다(어두울 때 원 안의 초록과 문의 주황이 회색 쪽으로 빠지고 띠가 옅어짐).
- 확인하지 않은 것: 실제 키보드로 해 보며 체감(박자, 어두운 정도), 효과음(깜빡일 때 똑딱 소리 등은 없다), 슬라임 빛도 같이 깜빡이게 할지(지금은 번짐 원만), 색 발판 같은 사물도 같이 깜빡여 곧 사라진다고 알릴지.

## 3-55. 색 발판과 회색 벽은 완전히 사라지고, 문은 수정이 빛나는 동안만 (2026-11-29, 플레이로 확인함)

요청(사용자): 회색일 때 반투명하던 발판은 아예 투명하게, 회색 벽은 색이 닿으면 반투명이 아니라 아예 사라지게, 수정으로 여는 문은 수정에 빛이 닿아 있을 때만 열리고 아니면 닫히게.
- **투명도**: 프리팹 `ColorPlatform`, `GrayWall`의 `ColorRestoredObject.dormantAlpha`를 0.3 → 0으로 바꿨다(씬에서 덮어쓴 곳이 없어 모든 방에 적용된다). 꽃 점프대(`ColorBouncePad`)는 0.3 그대로다. 메뉴 `Corgi/Setup Color Props`도 두 프리팹을 0으로 만든다. 그래서 **색 발판은 번짐 밖에서는 보이지 않는다**(위치를 알려 주려면 주변 지형이나 표지판으로).
- **수정과 문**: `ColorCrystal`의 기본 모드를 `Hold`로 바꿨다(코드 기본값과 프리팹). 문(`PoweredGate`)을 여는 수정은 모두 `Hold`라서 빛이 닿아 있는 동안만 열리고, 번짐이 끝나거나 멀어지면 0.3초 뒤 꺼지고 문이 0.6초에 걸쳐 닫힌다(문 아래에 있으면 기다린다). **수정은 문에서 번짐 반경(4.9칸) 안에** 둔다. 켜 두고 타는 장치에만 `Latch`를 쓴다(`Meadow_Ability` E2 승강 발판의 수정은 씬에서 `Latch`로 덮어써 그대로다).
- **옮긴 수정(사용자 결정: 문 옆으로)**: 문에서 15칸 떨어져 있어 깰 수 없게 된 두 곳. `Meadow_C01` S5는 높은 발판 위(150.5, 9.5) → 문 앞(163.5, 6.5). 높은 발판은 여전히 구덩이를 건너는 길이지만, 꽃 점프대에 번짐을 한 번 쓰고 문 앞에서 다시 켜야 하므로 게이지가 찰 때까지 기다릴 수 있다. `Meadow_Rift` R3은 수직 통로 꼭대기(72.5, 14.5) → 터널 앞(77.5, 0.5), 이름 `R3_Crystal`, 표지판 `Sign_3` 문구를 "터널 앞의 수정이 빛나는 동안만 문이 열린다. 번짐(F)을 켠 채로 지나가자."로 바꿨다. 수직 통로는 지금 쓰임이 없다(다시 짤 때 쓴다). S2, S7과 시험 씬 `Test_ColorProps` S1은 수정이 문에서 2~3칸이라 그대로다.
- **확인(플레이, 에디터의 실험 값 반경 6, 게이지 5초)**: `Meadow_C01`에서 회색일 때 발판 투명도 0과 충돌 꺼짐, 번짐이 닿으면 1과 충돌 켜짐. S3 회색 벽은 파동이 닿는 순간 투명도 0과 충돌 꺼짐, 번짐이 빠지면 1과 충돌 켜짐. S5는 문 앞에서 번짐을 켜고 0.52초에 수정이 켜져 1.12초에 문이 다 열림, 걸어서 통과, 번짐을 끄자 0.42초 뒤 수정이 꺼지고 0.6초에 걸쳐 닫힘. `Meadow_Rift` R3은 번짐을 켠 채 터널을 지나 수정에서 6칸 넘게 멀어지자 번짐이 켜져 있어도 수정이 꺼지고 문이 닫힘. 컴파일 경고는 기존 것뿐.
- 확인하지 않은 것: 기본 반경 4.9와 게이지 3.5초로 S5, R3을 처음부터 이어서 해 보기(거리로는 문을 지날 때 수정까지 4칸 안이다), 실제 키보드.

## 3-56. 열쇠 문: 챕터 곳곳의 열쇠를 모아 여는 문 (2026-11-29, 시험 씬 `Test_KeyDoorA`/`B`에서 봇으로 확인함)

요청(사용자): 예전 맵의 `DoorKey`(한 씬의 열쇠를 다 모아 그 씬의 `ClearDoor`를 여는 것)를 챕터 단위로 쓴다. 초원, 동굴, 화산 챕터마다 특별한 문(그림은 셋이 같아도 된다, 한 챕터에 여러 개일 수 있다)을 두고, 그 챕터의 여러 방에 흩어진 열쇠를 모두 모아야 열린다. 열쇠를 먹으면 어느 문이 열리는지 모를 수 있으니 **문이 있는 방에 가서 열쇠가 체크되는 연출**을 넣는다.
- **해석(내가 정함)**: 한 챕터에 문이 여럿이면 **열쇠는 자기 문을 하나 정해서 가리킨다**(문마다 열쇠 묶음). 연출은 실제로 문이 있는 방을 불러와 보여 주고 돌아온다(같은 방이면 카메라만 옮긴다). 문은 열리면 E로 들어가는 방 연결문이다(뒤는 보상 방이나 지름길).
- **정의 에셋 `KeyDoorDefinition`**(`Room/`, `Create/Corgi/Key Door`, 보관 `Doors/KeyDoor/Definitions/`): `Id`(플래그 이름, 영어 소문자, 숫자, 밑줄), `Key Count`, `Display Name`, `Key Name`, `Door Scene`(문이 있는 씬. 문을 씬에 놓으면 `KeyDoor.OnValidate`가 채운다). 문과 열쇠가 같은 에셋을 가리킨다.
- **플래그**: 열쇠마다 `item_{Id}_key{번호}_collected`, 모두 모으면 `door_{Id}_open`(`FlagIds.KeyDoorKeyCollected`, `KeyDoorOpen`, 영구). 번호로 남으므로 열쇠를 다른 방으로 옮겨도 기록이 풀리지 않는다(`PersistentId` 안 씀). 계산은 `Corgi.Core`의 `KeyDoorProgress`(테스트 `KeyDoorProgressTests` 15개).
- **문 `KeyDoor`**(프리팹 `Doors/KeyDoor/KeyDoor`, 2 x 3칸 돌 아치에 파란 이중문, 루트가 문 아래 가운데): `RoomExit`(문, E) + 아치 둘레의 열쇠 구멍(플레이할 때 열쇠 수만큼 만든다, 반지름 1.75칸, 간격 0.9칸, 많으면 반원까지 퍼지고 반지름이 늘어남) + 도착 지점 `Entrance`. 열림 조건은 플레이 중에 `RoomExit.SetRuntimeCondition`으로 넣는다(인스펙터의 `Required Flag Id`는 비워 둔다). 닫힌 문을 조사하면 "열쇠 구멍이 N개 있다. 지금 M개에 열쇠가 꽂혀 있다."(하나도 없으면 "어딘가에 맞는 열쇠가 있을 것 같다."), 문이 흔들린다. 열쇠가 다 모였는데 열림 플래그가 없으면 방에 들어올 때 켠다.
- **열쇠 `KeyDoorKey`**(프리팹 `Doors/KeyDoor/KeyDoorKey`, 그림과 소리는 예전 `DoorKey`): `Door`(정의), `Key Number`, `Show Door`, `Return Point`. 닿으면 머리 위로 떠올라 사라지고 "초원의 열쇠를 얻었다. (2/5)"(마지막이면 "모두 모았다!").
- **연출 `KeyDoorVision`**(씬을 넘어 사는 오브젝트): 코기를 멈추고(이동 잠금, E 가로채기, 물리 끔) 1초 → 문이 같은 방이면 `CameraFocusShot`으로 문을 비춘다. 다른 방이면 `LoadRoom(문 씬, 입구 없음)`으로 불러와 생성된 코기를 문 앞으로 옮겨 **꺼 두고**(보이지도, 닿지도, 입력도 없음) 문을 비춘 뒤 `LoadRoom(원래 방, 입구 없음)`으로 돌아와 코기를 열쇠 자리(`Return Point`가 있으면 그곳)로 옮기고, 얻을 때 중력이 뒤집혀 있었으면 다시 뒤집는다. 문은 `KeyDoor.PlayInsert`: 새 구멍이 부풀며 빛나고(소리), 마지막 열쇠면 문이 흔들리다 열린다(소리, 반짝임). 그동안 **문 둘레만 색이 돌아온다**(`SetDoorRestoreZone` 반경 2.8, 회색 세계에서 금색 구멍이 보이게. 퍼즐 판정과 무관). 새 열쇠의 구멍과 열림은 플래그를 켜기 전에 "잡아 두어"(`IsHeld`) 연출 전 모습으로 그렸다가 채운다. 다른 방에 다녀오는 데 약 6초(나가기 1초 + 페이드 + 문 3~4초 + 페이드).
- **연출 중 막는 것**: 문이 있는 방의 자동 이벤트(`StoryEvent`의 `RoomStart`, `FlagOn`, `Enter`는 `KeyDoorVision.SuppressRoomEvents`일 때 시작 안 함. 실제로 그 방에 들어올 때 다시 판단), R 재시작(`PlayerInput.OnRestart`), 다른 열쇠 줍기. 문 방은 입구 없이 불러오므로 마지막 입구와 방문 기록(`VisitedRooms`)이 바뀌지 않고, 돌아온 방의 부활 지점도 원래 마지막 입구 그대로다(열쇠 자리에서 부활하지 않는다). 메인 메뉴 등 엉뚱한 씬이 불리면 연출만 접는다(열쇠는 이미 얻었다).
- **알아 둘 것**: 다른 방에 다녀오면 **열쇠가 있던 방은 다시 불러온 상태**(상자, 스위치, 무너진 바닥이 처음으로)다. 그래서 열쇠는 퍼즐을 푼 끝에 둔다. 공중이나 천장의 열쇠는 `Return Point`를 바닥 위에 둔다. 진행은 다른 플래그처럼 세이브 포인트에서 저장된다.
- **도구**: 메뉴 `Corgi/Setup Key Door`(그림 임포트, 프리팹 2개, 다시 실행하면 새로 만든다), 그림 생성기 `Tools/sprite_gen/make_key_door.py`(`Sprites/Props/KeyDoor/`: 닫힌 문, 열린 문 32x48, 빈 구멍, 열쇠가 꽂힌 구멍 12x12), Room Builder의 "열쇠 문 (KeyDoor)"(문과 이동), "문 열쇠 (KeyDoorKey)"(아이템과 능력). `Validate All Rooms`가 정의마다 문이 정확히 하나인지, 열쇠 번호 1~N이 빠지거나 겹치지 않는지, 번호가 범위 안인지, 정의끼리 Id가 겹치지 않는지 본다(방 하나 검사에서는 그 방 안의 겹침, 정의 없음, 범위만).
- **확인한 것**(`Test_KeyDoorA`: 큰 문 열쇠 1번, 공중의 2번(`Return Point`), 같은 방 문의 열쇠 둘 / `Test_KeyDoorB`: 큰 문과 3번 열쇠): 다른 방 열쇠를 먹으면 1초 뒤 B를 불러와 꺼진 코기가 문 앞(18, 1.5), 구멍이 연출 전 모습(`...`)이었다가 카메라가 도착하며 1번이 켜지고(`#..`) A의 열쇠 자리(8, 1.0)로 돌아옴. 중력을 뒤집은 채 먹으면 돌아온 뒤 다시 뒤집혀 천장으로 올라감. 공중 열쇠는 `Return Point`(13, 1.6)로 돌아와 바닥에 섬. 같은 방 문은 카메라만 옮겨 1번이 켜지고, 둘째 열쇠에서 흔들리다 열림(`RoomExit` 열림, `door_test_local_open`). B에서 3번(같은 방) → A에서 1, 2번(다른 방, 마지막에 문이 열리는 장면을 화면으로 확인: 문 둘레만 색, 금색 구멍 3개, 열린 문) → 돌아온 뒤 마지막 입구가 그대로(`from_Test_KeyDoorB`), B에 들어가면 `###` + 열린 문, E로 대상 방 이동, 문 둘레 색 원은 0으로 지워짐. 닫힌 문 문구 0개/1개 일 때 확인. 일부러 번호 겹침, 빠짐, 범위 밖, 정의 없음을 메모리에서 만들어 방 검사가 잡는 것 확인(저장 안 함). 컴파일 경고는 기존 것뿐. Test Runner는 열려 있던 씬(사용자의 `Meadow_C04`, 저장 안 됨)을 저장해 버려서 돌리지 않고 `KeyDoorProgressTests`를 직접 불러 15개 통과를 확인했다.
- 확인하지 않은 것: 실제 키보드, 실제 챕터 방에 놓기(아직 어느 방에도 없다), 연출 중 일시정지 메뉴에서 메인 메뉴로 나가기, 효과음 확정(지금은 예전 `DoorKey`의 동전 소리, 구멍 `Retro Weapon Reload Plasma 06`, 열림 `Retro Success Melody 04`), 문 너머 보상 방, HUD에 모은 열쇠 수 표시(없다. 문을 조사하거나 얻을 때 알림으로만 본다).

## 4. 확정한 결정

- 슬라임은 어깨 스프라이트가 아니라 **코기 하위 자식 오브젝트**로 둔다(코기 시트를 다시 그리지 않아도 되고, 구멍으로 떨어져 나가는 연출이 가능).
- 회색 세계에서 슬라임은 **파란색 유지**.
- **(2026-11-24 변경)** 능력은 구멍 앞에서만 쓰는 방식이 아니다. 슬라임의 기본 능력은 **어디서나 쓰는 색 번짐**(토글 + 게이지 소모형)이고, 구멍은 **챕터 최종 목표**다(3-10장). 구멍 없이 쓰는 부유 능력(`ability_float`)은 계속 두지 않는다. 봉인이 필요한 능력은 중력 반전과 색 번짐이다.
- **(2026-11-24) 슬라임의 역할:** 동력원(번짐의 힘, 빛 크기가 게이지) + **챕터 끝 틈을 직접 막는 주인공**. 막은 뒤 슬라임은 **코기에게 돌아온다**(다음 챕터에서도 번짐 사용). 슬라임이 구멍에 남고 새 슬라임이 합류하는 변형은 특별한 장면에서만 쓰는 선택지로 남긴다. 챕터마다 번짐이 강해지는 성장은 아직 정하지 않았다(6장).
- 튜토리얼 씬 2개를 지나 허브에서 슬라임을 만난다. 튜토리얼은 회색으로 진행한다.
- **허브 NPC (2026-11-24 결정, 설계서 6.5장):** 주민은 코기의 장난감과 물건들이다. 챕터 클리어마다 **주민이 한 명씩 돌아온다**(곰돌이 ← 초원, 손전등 ← 동굴, 분홍 담요 ← 분홍 산맥). 안내자 NPC와 상인은 두지 않고 주민의 힌트가 안내를 대신한다. 불의 지기는 그대로 두고 진행도별 대사만 추가한다. 보상은 대사와 힌트, 대화창은 조건부 대사 + 이름표(초상화, 선택지 없음), 돌아온 주민은 다음 방문 때 이미 서 있고 첫 대화에서 "돌아왔구나" 대사를 한다. 구현했다(3-17장).
- 새 씬은 모두 `Assets/00_Scenes/World/` 아래, 씬 이름은 프로젝트 전체에서 중복 금지.
- 사용자에게는 한국어로 답한다(CLAUDE.md에 명시).

- **죽음 정책 (2026-11-23):** 방마다 `RoomInfo.respawnMode`로 고른다. 기본 `Entrance`(그 방 입구, 퍼즐 재시도가 쉬움), 위험 구간만 `SavePoint`(마지막 `RoomSavePoint`의 씬과 입구 ID). `SavePoint` 부활이어도 메모리의 플래그는 되돌리지 않는다(진행을 잃지 않음). 세이브 포인트는 입구의 한 종류라서 이어하기, 사망, 방 이동이 모두 (씬, 입구 ID) 한 쌍으로 처리된다.
- **입구 ID 규칙:** `from_{출발 씬 이름}`. `RoomExit.targetEntranceId`를 비우면 이 규칙으로 도착 입구를 찾는다. 같은 방으로 가는 출구가 둘 이상일 때만 직접 적는다.
- **스폰과 세이브 원칙 (2026-11-23):** 생성 위치는 방 이동 → 예약된 `RoomEntrance`, 방 안 사망 → 그 방에 마지막으로 들어온 입구(`GameSession.LastEntranceId`), 이어하기 → 세이브 포인트, 새 게임/단독 재생 → `PlayerStart`(폴백). 세이브에는 **방 상태(블록, 스위치)를 담지 않고 진행 플래그만** 담는다. 퍼즐 방은 입장 때마다 초기화되므로 "깼는지"는 `puzzle_{scene}_solved` 플래그로만 구분한다. 다른 방에 영향을 주는 보상(문, 아이템)은 반드시 플래그로 남긴다.

## 5. 알려진 문제와 주의

- **스크립트로 칠한 타일맵은 콜라이더가 안 생길 수 있다.** 원인은 합친 충돌이 씬에 기록되지 않은 것(3-45장)과 타일 충돌을 껐다 켠 것(3-51장)이었다. 지금은 `TilemapColliderWatcher`가 타일이 바뀔 때마다 다시 만들고 기록한다. 플레이에서는 `TilemapColliderRebuild`가 방을 불러올 때 다시 만든다. 스크립트로 타일을 칠한 뒤에는 `TilemapColliderWatcher.RebuildAndRecord(tilemap)`만 부르고, `TilemapCollider2D`를 껐다 켜지 않는다.
- **`RootGrid` 프리팹의 타일맵 세 개는 기본으로 (-4, -2) 오프셋**이 있다. 코드로 칠하거나 오브젝트를 배치할 때 이 값을 0으로 돌릴지 정해야 한다. `Meadow_Start`는 오프셋을 그대로 두고 오브젝트를 맞췄고, 카메라 범위(`CameraBoundary`)는 사용자가 맞춘 값이다.
- **`BGMManager`, `GameplayHUD`, `PauseMenuLogic`은 `RoomInfo`가 있는 씬이면 그것을 먼저 쓰고, 없으면 기존 `map숫자-숫자` 이름 규칙으로 폴백한다.** BGM은 `RoomInfo.area`가 초원/동굴/분홍 산맥일 때 챕터 1/2/3 BGM, 허브/최종/지역 없음은 메뉴 BGM(전용 곡이 생기면 `BgmManager.TryGetAreaBgm`에 추가). HUD는 방 이름(`displayName`, 없으면 지역 이름)을 보이고 열쇠 텍스트는 `ClearDoor`/`DoorKey`가 있을 때만 보인다. 일시정지 화면은 숫자 이미지 대신 `stageText`에 방 이름을 쓴다.
- 슬라임은 조명의 영향을 받는 머티리얼이라 어두운 씬(`Meadow_Start`)에서는 코기보다 어둡게 보일 수 있다.
- 에디터 창이 비활성이면 플레이가 멈춘다(`Application.runInBackground=false`). 자동 검증할 때만 문제다.
- 씬 이름 `Meadow_Start`는 CLAUDE.md의 이름 규칙(`{지역}_{종류}{번호}`)에서 벗어난 시작 방 예외다.
- 확인하지 못한 것: 실제 키보드 F6/E/F 입력, 두 번째 튜토리얼 이후의 흐름. (M1 `EditMode` 테스트는 2026-11-24에 Test Runner로 돌려 36개 전부 통과했다.)

## 6. 열린 결정

- 구멍을 "코기의 불안한 기억이 뚫은 것"으로 확정할지(비어 있는 설명 5곳을 메우는 제안: 구멍의 정체, 20초는 슬라임이 버티는 시간, 색과 능력의 연결, 레일 위 상자 예외 한 줄, 능력 이름)
- 슬라임 성장: 틈을 막을 때마다 번짐 반경과 게이지를 늘릴지(넣으면 퍼즐 방 설계가 챕터별 반경에 묶인다)
- 색 번짐의 키(F는 임시). 중력 반전의 조작은 정했다(반전 표시 위에서 E, 3-49장)
- 세이브 슬롯 수, `map1-S`·`map2-0`의 역할, 엔딩 후 세이브 유지 여부
- 슬라임 도트의 최종 모양(지금은 단순한 둥근 모양, 기존 NPC처럼 가장자리가 삐죽한 모양도 가능)과 어깨 위치(`PlayerCompanionSlime`의 Shoulder Offset)

## 7. 다음 할 일 (순서)

0. **색 번짐:** 시험 씬 확인은 끝났고(3-10장) 챕터 끝 틈 연출은 `Meadow_Rift`에 구현했다(3-20장). 남은 것: 실제 키보드로 F를 눌러 보며 반경과 게이지, 연출 수치(3-36장의 표)를 맞추고(키 확정 포함), 틈과 파동의 효과음.
1. 튜토리얼 1, 2, 허브 씬과 문 너머 임시 방 4개는 만들었다(3-12~3-15장). 새 게임 → 시놉시스 → 튜토리얼 1 → 튜토리얼 2 → 허브 전체 흐름을 이어서 플레이로 확인한다(아직 안 함). 초원은 `Meadow_C01` → `Meadow_Ability` → `Meadow_Rift`까지 진짜 방이다(3-18~3-20장). 동굴은 틀이 있다(3-29장: 퍼즐, 함정, 능력, 그림은 채우는 중). 이어서 분홍 산맥의 방과 틈 방(`PinkMountain_C01` 등 임시 방을 교체), 이어하기를 `World/` 씬에 연결, 능력 획득 연출(멈춤, 반짝임, 소리)과 HUD 아이콘.
2. **M2 방 이동** (`design.md` 7.3과 마일스톤 표 참고):
   1. ~~`RoomInfo`로 BGM, HUD, 일시정지 표시~~ (작성함, `map` 접두사는 폴백으로 유지. 플레이 확인은 3-27장)
   2. ~~`GravityManager`의 씬 로드 시 이벤트 구독자 일괄 `null` 초기화 제거, 구독자는 `OnDisable`에서 해제~~ (3-26장. 구독자는 이미 직접 해제하고 있었다)
   3. ~~`RoomEntrance`, `RoomExit`~~ (작성함, `Assets/01_Scripts/Room/`)
   4. ~~`SceneTransitionManager.LoadRoom`~~ (작성함)
   5. ~~`PlayerSpawner`/`StageRestartManager`의 입구 분기~~ (작성함, `RoomEntrance.ResolveSpawnEntrance`). 플레이 검증 완료: 가장자리/문 이동, 입구 부활, 세이브 포인트 부활
   6. ~~`StageValidator`에 `RoomExit` 대상 검사~~ (3-24장)
3. ~~튜토리얼 → 허브 연결과 허브에서 슬라임 합류 연출(M3)~~ (3-14, 3-16장). 허브 NPC도 구현함(3-17장). 남은 것: 합류 장면의 효과음과 동작 다듬기, 주민 대사 문구 확정.
4. 이후 M3~M7은 `design.md` 마일스톤 표를 따른다. 레거시 삭제(M7)는 마지막에 한다.

## 8. 확인 방법

- 컴파일: `powershell -NoProfile -File Tools\compile_check.ps1`(끝에 `exit=0`). 워크트리에서 코드를 고칠 때 쓴다.
- 슬라임: 메인에서 `Test_SlimeCompanion`을 열고 Play. 자동 합류. 게임 뷰를 클릭한 뒤 F6으로 합류 토글, 구멍(원형 아이콘)에 닿고 E.
- 프리팹 갱신: 메뉴 `Corgi/Setup Slime Companion`(여러 번 실행해도 안전).
- EditMode 테스트(M1): Test Runner에서 `Corgi.Core.Tests`.
- 플래그: 메뉴 `Tools/Corgi/Flags/Report`가 `flag-report.md`(켜는 곳 / 읽는 곳 표)를 다시 만든다. 새 플래그나 문, 이벤트를 만든 뒤 돌려서 경고(켜는 곳 없는 조건, 오타)를 본다(3-32장).

## 9. 아직 커밋되지 않은 것

- `World/` 씬 전부와 `EditorBuildSettings`의 등록은 2026-11-25에 커밋했다(위 저장소 상태 참고). 새 방을 만들 때 빌드 설정만 따로 남지 않게, 씬과 같은 커밋에 올린다. 이미 올린 파일은 줄바꿈만 다르게 보일 수 있다(`core.autocrlf=true`).
- 커밋하지 않는 것: `Template.scenetemplate`(Unity가 의존성 순서를 자동으로 바꾼다), `ElectricBarrier.prefab`(줄바꿈만 다르다).
- 테스트 씬 `Test_RoomA/B`에는 `RoomInfo`와 `RoomSavePoint`가 디스크에 저장돼 있지 않다. 세이브 포인트 부활 검증은 사용자가 저장하지 않은 상태의 씬에서 했다. 다시 검증하려면 씬에 직접 배치한다.
- 사용자 작업(`map1-1.unity`, `ppt`, `.gitignore`, `Dontdestroy.cs`, `Packages`, 지운 `Test`/`StarBoundMapsOrigin` 폴더 등)은 이 기록과 무관하다.
- 워크트리를 Unity로 열어서 생긴 변경(`Template.scenetemplate`, `Plugins/AllIn1SpriteShader`, `ProjectSettings`)은 의도한 것이 아니므로 커밋하지 않는다.

## 10. 작업 방법 메모

- 메인에 반영: 메인 폴더에서 `git merge --ff-only exploration`. 사용자 체크아웃을 바꾸는 일이라 매번 사용자에게 확인한다. `git -c core.longpaths=true`를 쓴다(이력에 긴 경로 파일이 있다).
- UnityMCP로 플레이 모드 검증을 할 때: `Application.runInBackground = true`와 `Time.captureDeltaTime = 0.02f`를 임시로 쓰고 끝나면 되돌린다. 플레이를 끈 직후 연결이 잠시 끊기므로 15초쯤 기다린다. 입력은 `OnInputInteract` 같은 메서드를 직접 호출하고, 순간이동은 `transform.position`으로 한다(`rb.position`은 transform에 바로 반영되지 않는다).
- 도구 호출 사이에 게임 시간이 수십 초 흘러 시간에 따른 값을 놓친다. `execute_code`에서 `EditorApplication.update`에 클로저를 등록해 프레임마다 값을 표집하고 `SessionState.SetString`에 쌓아 다음 호출에서 읽으면 정확한 타임라인을 얻는다(`System.Tuple`은 CodeDom 컴파일러에서 충돌하므로 리스트 두 개로 대신한다). 실제 키 입력은 `InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.F))` 뒤에 `InputSystem.Update()`. 화면을 찍으려면 `GameTime.Freeze(new object())`로 멈춘 채 `manage_camera screenshot`(끝나면 `GameTime.ResetToNormal()`). `Time.timeScale`을 직접 쓰면 `GameTime`의 기록과 어긋난다.
- 플레이하면 셰이더가 공유 머티리얼 에셋(`InnerWorldColorRestore.mat`)의 값을 직접 바꿔 `_Spot*`, `_Bloom*`가 에셋에 남는다. 커밋 전에 `_BloomRadius`, `_BloomRing`, `_SpotRadius`를 0으로 되돌린다. 같은 이유로 `ProjectSettings/TimeManager.asset`(고정 시간 간격 서식)도 플레이 뒤에 바뀌어 있을 수 있어서, 둘 다 `git status`로 보고 내 작업이 아니면 `git checkout -- 파일`로 되돌린다.
- **머티리얼은 디스크만 되돌려서는 부족하다.** 메모리의 에셋이 변경됨(dirty)으로 남아 있어 나중에 프로젝트를 저장하면 플레이 중 값(`_GreyscaleBlend` 0.9 등)이 다시 디스크에 써진다. `git checkout` 뒤에 `execute_code`로 런타임이 덮어쓰는 값(`_GreyscaleBlend` 0.5, `_BloomSoftness` 1, `_BloomStrength` 1, `_Bloom*`, `_Spot*`, `_Restore*`)을 저장소의 값으로 `SetFloat`/`SetVector`하고 `EditorUtility.ClearDirty(mat)`를 부른다(`AssetDatabase.ImportAsset`의 `ForceUpdate`로는 메모리 값이 돌아오지 않았다).
- **프레임마다 값을 표집하는 레코더**(`EditorApplication.update`)는 등록 직후 첫 프레임이 0.3초쯤 늦는다(`execute_code`가 컴파일하는 동안 멈춘다). 시간을 재기 전에 짧은 프레임이 5번쯤 연속으로 지나길 기다린 뒤 시작한다. 판정을 재는 프로브는 코기의 `transform.position`이 아니라 **콜라이더 중심** 기준으로 놓는다(3-36장).
- **에디터가 이미 플레이 중이면** 사용자가 직접 해 보는 세션일 수 있으니 멈추기 전에 묻는다. 화면을 찍으면(`manage_camera screenshot`) 프로젝트 안 `Assets/Screenshots/`에 저장되므로 끝나면 폴더째 지운다. 번짐을 켠 장면은 `GameTime.Freeze(new object())`로 멈춘 채 `PlayerColorBloom`의 `_radius`, `_ring`을 리플렉션으로 정하면 고정해서 찍을 수 있고, 가이드 그림은 `ExplorationDebugTools` 컴포넌트를 끄고 찍는다.
- 이 환경에는 PDF를 그림으로 바꾸는 도구(poppler)가 없어서 `Read`로 PDF 쪽을 볼 수 없다. 가이드 PDF는 쪽 수(18쪽)와 중간 HTML(`%TEMP%\corgi_guide_pdf\guide.html`)의 문구로 확인한다. 쪽 사이에서 그림이 잘렸는지는 PDF를 직접 열어 본다.
- **이동 봇**: 키보드 이벤트로 D를 눌러도 코기가 움직이지 않았다(`MoveX`가 0). 이동은 `PlayerLogic.SetMoveInput(±1f / 0f)`, 점프는 `OnInputJump()`, 상호작용은 `OnInputInteract()`를 직접 부르는 봇이 안정적이다(F, Q, Esc 같은 단발 키는 이벤트로도 된다). 발판을 오르는 봇은 "목표 x까지 걷기 → 잠깐 대기 → 점프 → 착지 12프레임 대기"를 반복하는 단계 목록으로 만들면 된다(3-28장 갈림길 시험).
- **화면 구도 잡기**(스크린샷, 문서용 이미지): `GameTime.Freeze`로 멈춘 뒤 `CinemachineBrain.enabled = false`로 시네머신을 끄고 `Camera.main`의 위치와 `orthographicSize`를 직접 정하고 `manage_camera screenshot`(기본 2560x1440, 비동기로 저장된다)을 찍는다. 플레이를 끄면 모두 원래대로 돌아온다. 번짐 원이나 틈의 파동처럼 시간이 짧은 장면은 멈춘 채 값(`WorldColorStateManager.SetDoorRestoreZone` 반경 등)을 직접 넣어 만든다.
- **맵 제작 가이드 PDF**: `level-design-guide.md`를 고친 뒤 `python Tools/guide_pdf/build_guide.py`(패키지 `markdown`)로 `level-design-guide.pdf`를 다시 만든다. 그림(`Tools/guide_pdf/fig/`)을 바꾸거나 더하는 법, 번호 배지 도구(`annotate.py`)는 그 폴더의 `README.md`에 있다. md에서 그림을 붙이는 줄의 문구를 바꾸면 스크립트가 멈추고 알려 준다.
- `execute_code`의 안전 검사가 `AssetDatabase.DeleteAsset` 같은 패턴을 막는다(새로 만든 씬을 다시 만들 때는 지우지 말고 없을 때만 만들고, 있으면 멈추게 짠다).
