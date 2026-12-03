# CLAUDE.md

Corgi's Adventures in Wonderland 작업 규칙. 세션 시작 때 자동으로 로드된다. 길게 늘리지 말고 요약과 규칙만 둔다.

## 1. 프로젝트와 방향

- Unity 6000.2.6f2, URP 17.2, Cinemachine 3.1.5, Input System 1.14.2 기반의 2D 퍼즐 플랫포머다.
- **방향:** 선형 스테이지 선택 구조에서 **동굴이야기(Cave Story)식 탐험형(메트로배니아)** 으로 전환 중이다.
  방들이 서로 연결되고, 능력과 아이템으로 진행하며, 허브 마을이 있고, 세계 상태가 영구 유지된다.
- 기준 설계: `specs/002-exploration-structure/design.md`. 이 문서가 전환의 기준이다.
- 하지 않는 것: 전투, 무기, 경험치/레벨. 위협 요소는 기존 함정(바위, 전기벽, 레이저, 킬 타일맵 등)만 쓴다.

## 2. 핵심 개념 (코드를 읽기 전에 알아야 할 것)

- **"Floating"은 저중력이 아니다.** 큐브를 밀 수 있게 하는 모드다. 스위치로 켜면 제한시간 타이머가 돈다(`SwitchLogic.floatingDuration`: `FloatingSwitch.prefab`은 40초, 다른 구멍 프리팹은 20초. 40초는 `Last/` 맵이 쓰는 값이라 바꾸기 전에 영향을 확인한다).
  OFF일 때 큐브는 X축이 고정된다(`Last/`와 퍼즐 방. 탐험형 방은 `RoomInfo.cubesAlwaysPushable`(기본 켬)로 언제나 밀린다, `progress.md` 3-62장). 켜져 있으면 월드 색 복원이 함께 일어나고, 색이 필요한 사물(`ColorRestoredObject`)이 깨어난다.
  점프력 ×1.3은 `RoomInfo`가 없는 기존 맵(`Last/`)에만 남아 있다. 탐험형 방은 `RoomInfo.restoredJumpBonus`(기본 꺼짐)로 정한다.
  위험물(전기벽, 쿵쿵이, 불꽃)은 색과 무관하게 항상 작동한다. 단 단단한 색 사물(회색 벽, 색 발판)은 상자처럼 전기벽과 가시덩굴의 빔, 빛줄기를 막는다(`progress.md` 3-61, 3-77장).
- 중력은 **방향(Normal/Inverse)과 Floating의 독립된 두 축**이다.
  레이저 입력은 `GravityManager`의 락 카운트(방향용, 부유용 각각)로 관리한다.
  락이 걸려 있으면 수동 스위치가 거부된다. 능력도 같은 규칙을 따라야 한다.
- **거꾸로 발바닥(중력 반전)은 반전 표시(`GravityFlipPad`) 안에 서서 E를 눌러 쓴다**(능력을 얻었어야 한다, 전용 키 없음). 표시는 발판이 아니라 부딪히지 않는 구역이라 바닥이나 천장 타일 위(같은 칸)에 겹쳐 놓는다(타일을 지우면 구멍, `progress.md` 3-91장). 바닥 표시(파란 위쪽 화살표)는 평소 중력, 천장 표시(주황 아래쪽 화살표)는 뒤집혀 천장에 서 있을 때 듣는다. 천장으로 올려 보내는 곳에는 내려올 천장 표시를 함께 둔다. 표시를 놓지 않은 방(허브, 퍼즐 방)에서는 쓸 수 없으므로 방 단위 허용 설정은 없다(`progress.md` 3-46, 3-49장).
- **슬라임 동료**: 허브에서 합류하면(`FlagIds.CompanionSlimeJoined`) 코기 어깨 위(`PlayerCompanionSlime`)에 붙어 다닌다. 튜토리얼에는 슬라임도 구멍도 없다. 허브에 슬라임 없이 들어오면 첫 입장 연출 뒤 슬라임이 다가와 반드시 합류한다(`HubEvents/SlimeMeeting_Forced`, `progress.md` 3-101장).
  합류하면 **색 번짐**(`AbilityIds.ColorBloom`, `PlayerColorBloom`)을 쓴다: 한 번 누르면 켜져서(토글) 코기 주변 반경에 색이 번지고 그 안의 사물이 깨어난다.
  켤 때마다 가득 찬 게이지(`BloomGauge`)가 다하면 저절로 꺼지고(다시 누르면 일찍 끔) 충전은 없다. **방마다 켤 수 있는 횟수가 정해져 있다**(`BloomCharges`, `RoomInfo.colorBloomUses`, 기본은 `AbilityTuning`의 3회): 다 쓰면 R이나 죽음으로 방을 다시 시작해야 차고, 세이브 포인트에서 E로 저장할 때마다 찬다(`progress.md` 3-59, 3-102장). 어디서나 쓰는 기본 능력이다(구멍 앞에서만 쓰는 게 아니다).
  `RoomInfo`가 없는 기존 맵(`Last/`)에서는 번짐이 금지이고, 구멍(Floating Switch) 20초 복원과 슬라임이 구멍을 막는 연출이 그대로 동작한다.
  **새 맵의 구멍은 챕터 최종 목표(색이 빠져나가는 틈)로만 쓴다.** 구멍을 능력 발동 조건으로 쓰지 않는다.
  구멍에 `SwitchLogic.requiredFlagId`를 쓸 때는 이 플래그를 넣어 합류 전에는 눌리지 않게 한다.
- **색이 닿았는지는 위치로 판단한다**: `WorldColorStateManager.GetRestoreAmountAt(worldPos)`. 번짐 원과 화면 전체 복원(구멍, 엔딩) 중 큰 값이다.
  새 "색에 반응하는 사물"은 전역 값(`ColorRestoreAmount`) 대신 이 위치 조회를 쓴다.
  불꽃과 타오르는 봉화 둘레, 빛 대포의 빛줄기를 따라가는 원래 색(`ColorGlow`, 원 또는 선)과 슬라임의 파란 원은 보이는 색일 뿐 판정에 들어가지 않는다(`progress.md` 3-78, 3-81장).
  번짐 판정선은 `AbilityTuning` 에셋의 색 번짐 `maxRadius`(4칸)이고 가장자리 부드러움은 그 선의 양쪽에 걸린다(부드러움을 바꿔도 판정선은 움직이지 않는다). 거리는 코기의 콜라이더 중심 기준이다. 탐험형 방의 회색 정도는 0.9, `Last/`는 0.5다(`progress.md` 3-36장).
- **지역 영구 컬러**: 챕터 끝 틈(`RiftPlug`)을 막아 `area_*_restored`가 켜지면 그 지역의 방은 영구적으로 컬러로 보이고(`RoomInfo.GreyscaleFactorFor`), 허브는 되찾은 지역의 문 둘레만 원래 색이 되고(초원·동굴은 그 직후 불의 지기가 먼저 말을 걸어 다음 목적지를 알려 준다, 3-92장) 세 곳을 모두 되찾으면 전체가 컬러가 된 뒤 마을 사람들과 마지막 인사를 한다. 허브 꼭대기 문은 엔딩(흐려지며 검게 → 엔딩 컷씬 `MainMenu/Menu_Epilogue` → "Thank you for Playing!" → 메인 메뉴)이다(`progress.md` 3-84, 3-95장).
  보이는 색일 뿐이라 퍼즐 판정은 그대로 번짐과 `GetRestoreAmountAt` 기준이다.
- 위험물은 전부 `PlayerDeath.Die()`로, 씬 리로드는 `StageRestartManager`로 모인다.
- 월드 회색화는 URP RendererFeature(`InnerWorldColorRendererFeature`)와 `WorldColorStateManager`가 맡는다.

## 3. 신규 구현 규칙 (설계 7장에서 확정된 것)

- 진행 상태는 **`GameFlags` 하나**로 관리한다.
  - ID 규칙은 `{분류}_{대상}_{상태}`다. 예: `door_cave_gate_open`, `puzzle_map2-3_solved`, `area_meadow_restored`.
  - 문자열 리터럴을 직접 쓰지 않는다. `FlagId` 또는 `const` 모음으로 관리한다.
- **영구 / 초기화 구분**
  - 영구: 키 아이템, 능력, 보상 문(`ClearDoor`), 지름길 문, 퍼즐 방의 "해결됨" 플래그.
  - **방 기억(장치만, 모든 탐험형 방 자동)**: 레버, 엘리베이터 위치, 래치 수정, 래치 빛 받이, 회전 거울, 플래그 없는 봉화는 문으로 나갔다 와도 그대로다(`RoomDeviceMemory`, progress.md 3-65, 3-86장). 상자 위치는 기억하지 않는다(사용자 결정, 퍼즐이 영영 막히지 않게). 문으로 나갈 때와 세이브 포인트에서 기록하고, 죽거나 R을 누르면 기록한 상태(보통 들어올 때)로 돌아간다. 새 "상태가 있는 장치"는 `IRememberedDevice`를 구현한다.
  - 방에 다시 들어오면 초기화: 상자 위치, 위험물, 무너지는 바닥, Hold 수정, 퍼즐용 `DoorKey`.
- 저장은 **세이브 포인트에서만** 한다(JSON). 플레이 중 상태는 메모리(`GameSession`)에만 두고, 세이브 포인트에서 디스크에 쓴다. 유일한 예외는 엔딩이다: 허브 꼭대기 문이 화면을 덮은 뒤 허브 화톳불 세이브 포인트에 저장한다(`SaveGameStep`, `progress.md` 3-96장). 다른 곳에 저장 단계를 더 쓰지 않는다.
  세이브 포인트(`RoomSavePoint`, 파란 네모)는 **E를 눌러야만** 저장하고, 언제나 반짝임(`InteractSparkle`)과 저장 대화창이 뜬다. 저장하면 그 방의 부활 위치가 되고 색 번짐 횟수가 찬다. 닿으면 켜지던 체크포인트(`RoomCheckpoint`)는 쓰지 않는다(`progress.md` 3-89장).
- 방 이동은 `RoomExit` / `RoomEntrance`와 `SceneTransitionManager.LoadRoom(scene, entranceId)`로 한다.
  죽으면 그 방에 마지막으로 들어온 입구에서 부활하고 방 상태는 들어올 때로 돌아간다(장치는 방 기억대로).
  기존 퍼즐 맵을 복제한 방은 보상 문(`ClearDoor`)에 `PuzzleRoomLink`를 붙이고(`nextSceneName` 대신), 해결은 영구 플래그 `FlagIds.PuzzleSolved(씬 이름)`로 남긴다(progress.md 3-28장).
- 능력은 `PlayerAbilities`로 처리한다. 기존 퍼즐 방은 `AbilityBlockZone`(봉인 구역)으로 보호해서 퍼즐이 깨지지 않게 한다.
- **공통 코드를 먼저 쓴다(복사하지 않는다):** 플레이어를 죽이는 위험물은 `PlayerKill.TryKill`, `IPowerable` 대상 목록은 `PowerTargets`,
  능력 이름과 안내는 `AbilityCatalog`(`Corgi.Core`), "마지막 입구" 기록은 `GameSession.SetLastEntrance` 계열, 상호작용 오브젝트의 `Reset()`은 `InteractableDefaults.Apply`,
  컨베이어 접촉은 `ConveyorContact`, 움직이는 발판에 탄 코기와 상자 싣기는 `PlatformRiders`, 시네머신 줌 클램프는 `CameraConfinerUtility`, 스크립트로 타일을 칠한 뒤의 타일 충돌 갱신은 `TilemapColliderWatcher.RebuildAndRecord`(합친 충돌을 씬에 기록한다. `TilemapCollider2D`를 껐다 켜서 갱신하지 않는다: 지운 칸의 충돌이 남는다, `progress.md` 3-45, 3-51장), 카메라를 잠깐 다른 곳으로 옮겨 보여 주는 연출은 `CameraFocusShot.Begin`(`progress.md` 3-47장)을 쓰고, 스스로 바뀌는 장치(발판 스위치, 빛 받이)는 `DeviceFocus` 칸을 둔다(3-94장). 신호를 받아 움직이는 새 장치는 방에 들어온 직후(`RoomStartGrace`, 0.3초)의 신호에는 움직이지 않고 그 상태로 놓이고 소리를 내지 않게 한다(빛줄기는 거울마다 한 프레임 늦게 닿는다, 3-105장). 불꽃이 누르는 대상은 `IFireActivatable`, 빛줄기(레이저)가 켜는 대상은 `ILaserTarget`, 빛을 꺾는 거울은 `LaserMirror`를 쓴다(`progress.md` 3-76, 3-77장). 능력 수치는 코드 기본값이 아니라 `AbilityTuning` 에셋(`Assets/Resources/AbilityTuning.asset`)에 둔다(`progress.md` 3-53장). 어디서나 같은 효과음(능력, 세이브, 문, 대화창, 능력 획득, 색 장치, 틈과 허브의 색 연출 등)은 `GameSounds` 에셋(`Assets/Resources/GameSounds.asset`, `GameSounds.Play(s => s.save)`)에 칸을 더해 쓰고, 장치마다 다른 소리는 그 프리팹의 칸에 둔다(`progress.md` 3-97장). 설정(소리, 키)은 `GameSettings`(`settings.json`, 세이브와 따로)에 두고, 화면에 키 이름을 쓸 때는 글자 대신 `InputBindings.KeyLabel` / `FormatKeys`(글 속 `{Interact}` 표시, 대화창과 알림은 저절로 바꾼다)를 쓴다(`progress.md` 3-85장). 플레이어 이동 잠금은 `bool`이 아니라 호출자별로 `PlayerLogic.LockMovement(this)` / `UnlockMovement(this)`를, E 입력을 가로채는 대상은 `AddForcedInteractable(this)` / `RemoveForcedInteractable(this)`를 짝으로 쓴다(겹쳐도 서로의 것을 지우지 않는다). `Time.timeScale`은 직접 쓰지 않고 `GameTime.Freeze(this)` / `Unfreeze(this)`(화면 전환은 `ResetToNormal()`)를 쓴다. 일시정지는 `GameManager.SetPaused` / `TogglePause`이고 Esc는 입력 시스템의 Pause 액션 하나로만 처리한다. 보류한 큰 분할과 이유는 `progress.md` 3-21장.
- **이벤트(능력 획득 연출, 컷신, 한 번만 일어나는 사건)는 `StoryEvent`로 조립한다:** 전용 스크립트를 새로 만들지 않고, 오브젝트에 `StoryEvent`를 붙이고 자식에 `StoryStep`(`DialogueStep`, `SetFlagStep`, `GrantAbilityStep` 등)을 순서대로 붙인다(`progress.md` 3-32장). 플래그 ID를 담는 string 필드에는 `[FlagId(FlagRole.X)]`를 붙이고, 새 플래그는 `FlagIds`에 const로 추가한 뒤 메뉴 `Tools/Corgi/Flags/Report`로 켜는 곳과 읽는 곳을 확인한다.

## 4. 씬과 폴더 규칙

- **탐험형(동굴이야기식) 게임에 쓰는 씬은 모두 `Assets/00_Scenes/World/` 아래에 저장한다.**
  하위 폴더는 `{00_Hub, 01_Meadow, 02_Cave, 03_PinkMountain, 04_Final, _Test, MainMenu}`다. 게임을 켜면 `MainMenu/Menu_Title`(빌드 0번, 방이 아니라 방 검사에서 빠진다)이 나오고, 처음부터는 프롤로그 `MainMenu/Menu_Prologue`를 거쳐 튜토리얼 1로 간다(옛 `Synopsis`는 쓰지 않음). 엔딩 컷씬 `MainMenu/Menu_Epilogue`(꿈에서 깨어 프롤로그의 방에서 아침을 맞음)는 프롤로그의 짝이고, 둘은 공통 부모 `StorybookDirector`를 쓴다(3-95장). 옛 `MainMenu` 씬은 기존 맵(`map*`)에서 메뉴로 갈 때만 쓴다(`progress.md` 3-85, 3-87장).
  새 방, 허브, 통로, 테스트 씬을 다른 폴더에 만들지 않는다.
  `World/` 밖의 씬(`Last/`, `MainMenu`, `Loading`, `Synopsis`, `Ending` 등)은 기존 것이며 M7 전까지 건드리지 않는다.
- 씬 이름은 `{지역}_{종류}{번호}`다. 예: `Meadow_P03`(퍼즐 방), `Cave_C02`(통로 방), `Hub_Village`.
  **씬 이름은 프로젝트 전체에서 중복 금지**다. `LoadScene`과 `RoomExit.targetScene`이 이름으로 찾는다.
- 기존 맵은 원본을 옮기지 않는다. **복제(Ctrl+D) 후 새 폴더로 옮기고 이름을 바꾼다.**
  원본(`Last/` 등)은 탐험형 M7 정리 전까지 수정하지 않는다. 그래야 기존 스테이지 버전이 계속 플레이 가능하다(다만 빌드 목록에서는 뺐다).
  복제할 때마다 설계서의 "새 방 ↔ 원본 맵" 표에 기록한다.
- 스크립트는 `Assets/01_Scripts/`에 둔다. 단 `Assets/04_Prefabs/Prefabs/` 아래에도 스크립트가 있다
  (`ClearDoor`, `SavePointLogic`, `NPCGuideLogic`, `DoorKey`, 함정류). 수정 전에 양쪽을 모두 확인한다.
  프리팹은 쓰임새별 폴더 `Hazards`(장애물), `Abilities`(능력), `Puzzle`(퍼즐 장치), `Doors`(문, 열쇠), `World`(월드 구성), `Characters`(캐릭터) 아래에 두고, 새 프리팹도 여기에 맞춰 넣는다.
- **어셈블리 규칙:** 순수 로직(`GameFlags`, `FlagStore`, `SaveSystem`, `GameSession`, `PersistentId`)은 `Assets/01_Scripts/Core/`
  (어셈블리 `Corgi.Core`)에 둔다. 기본 어셈블리(Assembly-CSharp)는 `Corgi.Core`를 쓸 수 있지만 **반대는 안 된다.**
  따라서 `Corgi.Core`는 `PlayerLogic`, `GravityManager`, `SceneTransitionManager` 같은 기존 클래스를 참조할 수 없다.
  기존 클래스에 의존하는 신규 코드(`RoomExit`, `PlayerAbilities` 등)는 `Corgi.Core` 밖에 둔다.
  EditMode 테스트는 `Assets/Tests/EditMode/`(어셈블리 `Corgi.Core.Tests`)에 있고, `Corgi.Core`만 테스트할 수 있다.

## 5. 레거시 처리 방침

M7에서 삭제할 것들이다. **새로 늘리지 않는다.**

- 삭제 예정: `StageSelectController`, `SavePointProgress`, `GameProgressSave`의 스테이지 선택 세션 코드, `Middle` 씬 18개.
- 확장 금지: `ClearDoor.nextSceneName`(일방통행 이동), `GameplayHUD`의 `map\d+-\d+` 정규식, `PlayerPrefs` 저장.
  새 기능은 `GameFlags` / `SaveSystem` 위에 만든다.
- 죽은 코드 정리는 끝냈다(`progress.md` 3-21, 3-23장). 새로 죽은 공개 멤버나 컴포넌트를 지울 때는 코드 참조뿐 아니라
  씬, 프리팹의 GUID와 `UnityEvent`의 메서드 이름(`m_MethodName`)도 먼저 검색한다.

## 6. 작업 습관

- **사용자에게 하는 답변은 항상 한국어로 쓴다.** 코드 식별자, 파일 경로, 로그와 에러 원문은 원문 그대로 둔다.
  커밋 메시지는 기존처럼 영어를 쓴다.
- 스크립트를 만들거나 고친 뒤에는 컴파일 에러를 확인한다(UnityMCP `read_console`). 확인 전에는 새 컴포넌트를 쓰지 않는다.
  단 워크트리의 변경은 main을 열어 둔 Unity 에디터가 컴파일하지 않는다. 워크트리를 에디터로 열거나 병합한 뒤 확인한다.
- 방이나 문을 만들고 고친 뒤에는 메뉴 `Tools/Corgi/Validate Current Room`(World 씬 전체는 `Validate All Rooms`)으로 `RoomExit`가 가리키는 씬과 입구, 입구 ID 중복, 빌드 설정 등록을 확인한다(`progress.md` 3-24장). 빌드 목록에는 게임에 쓰는 방만 있다: 새 방은 넣고, 시험 씬과 쓰지 않는 방의 "빌드 설정에 없다" 경고는 그래서 나온다(3-98장).
- 일부 `.cs`가 CP949라 한글 주석이 깨져 보인다. 수정할 때 인코딩을 확인하고, 새 파일은 UTF-8로 쓴다.
- 입력은 InputAction 기준이다. 레거시 `Input.GetKeyDown`과 `Keyboard.current` 직접 폴링은 새로 늘리지 않는다.
- 각 마일스톤(M1~M7)은 **플레이해서 확인 가능한 상태**로 끝낸다.
- 이력에 Windows 경로 길이를 넘는 파일명이 있어 워크트리 생성이 `Filename too long`으로 실패한다.
  설정을 바꾸지 않고 `git -c core.longpaths=true worktree add ...`로 만들면 된다.

## 7. 미정 사항 (설계 10장, 결정되면 지운다)

- `map1-S`, `map2-0`의 역할
- 지역별 퍼즐 방의 필수 / 선택 구분
- 수집 요소를 모았을 때의 보상(수집 요소 자체는 맵 곳곳의 방에 놓은 "잃어버린 주민" 10명으로 정했다: `progress.md` 3-44장)
- 세이브 슬롯 개수
- 엔딩 분기 (수집률에 따른 `Ending1` / `EndingReality` 분리)

## 8. 관련 문서

- `specs/002-exploration-structure/progress.md` — **진행 현황, 확정한 결정, 알려진 문제, 다음 할 일. 작업을 시작하기 전에 먼저 읽는다.**
  아래 줄이 이 파일을 세션 시작 때 자동으로 가져온다. 내용이 보이지 않으면 직접 읽는다.

@specs/002-exploration-structure/progress.md

- `specs/002-exploration-structure/progress-archive.md` — 2026-11-29까지의 `progress.md` 원문(같은 장 번호). 측정값, 확인 과정, 시행착오를 찾아볼 때만 직접 읽는다. 자동으로 불러오지 않는다.

- `specs/002-exploration-structure/design.md` — 기준 설계. 마일스톤 M1~M7이 있다.
  "기존 코드 영향" 표에 빠진 점: 씬에서 `ClearDoor`를 직접 찾아 쓰는 호출처 6곳
  (`SwitchLogic:553`, `StageRestartManager:157`, `GameplayHUD:77`, `NPCGuideLogic:260`, `DoorKey:19`, `StageValidator:18`)과
  저장 호출처(`PlayerSpawner:99,252`, `GameManager:96`). 줄 번호는 2026-11-22 기준이다. M1·M2 전에 반영한다.
- `specs/002-exploration-structure/level-design-guide.md` — 방을 만들고 고칠 때 보는 실무 가이드(방 필수 오브젝트, 문과 입구, 대사창 만드는 법, 프리팹 카탈로그, 설계 수치). 방이나 상호작용 오브젝트를 만들 때 읽는다. 자동으로 불러오지 않으니 필요할 때 직접 읽는다.
- `specs/001-player-movement-interaction/*` — DOTween 기반의 옛 설계다. 실제 코드(`PlayerLogic.cs`)와 다르다. 참고용으로만 본다.
