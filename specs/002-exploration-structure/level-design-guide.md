# 맵 제작 가이드 (요약)

방을 만들고 고칠 때 보는 실무 요약이다. 이력과 이유는 `progress.md`, 설계는 `design.md`에 있다. 프리팹 값은 2026-11-25에 프로젝트에서 확인했다.

> **직접 놓지 않아도 된다.** 메뉴 **`Tools/Corgi/Room Builder`** 창의 버튼이 아래 프리팹과 컴포넌트 묶음(NPC, 이벤트, 아이템, 통로 등)을 **기본값이 채워진 채로** Scene 뷰 가운데에 만들어 준다. **"방 필수 오브젝트 채우기"** 는 1장의 빠진 필수 오브젝트를 한 번에 넣는다. 이 문서는 만든 뒤 무엇을 고쳐야 하는지 볼 때 쓴다.

## 1. 새 방 만들기

1. `Assets/00_Scenes/template/Template.unity`를 **복제**해서 `Assets/00_Scenes/World/{지역 폴더}/`로 옮긴다. 지역 폴더는 `00_Hub, 01_Meadow, 02_Cave, 03_PinkMountain, 04_Final, _Test`다.
2. 이름은 `{지역}_{종류}{번호}`(예: `Meadow_P03`). **프로젝트 전체에서 중복 금지**다.
3. **Build Settings에 등록**한다.
4. 지형은 Room Builder 창의 **타일 칠하기**에서 한다: 타일과 층을 고르고 도구(사각형, 붓, 지우개)를 켠 뒤 Scene 뷰에서 마우스로 칠한다. 칠하다가 창의 오브젝트 버튼을 누르거나 Hierarchy에서 오브젝트를 고르면 도구가 저절로 꺼져 그 오브젝트를 바로 옮길 수 있다(다시 칠하려면 도구나 타일 섬네일을 누른다). **방 테두리 칠하기**는 바닥, 벽, 천장을 한 번에 칠하고 `CameraBoundary`도 맞춘다(`progress.md` 3-33장).
5. 끝나면 메뉴 `Tools/Corgi/Validate Current Room`을 돌린다(문 대상 씬과 입구, 입구 ID 중복, 시작 자리, 빌드 등록을 본다).

> 기존 방의 **이름은 바꾸지 않는다.** 문의 `targetScene`, 입구 ID(`from_{씬 이름}`), 빌드 설정, 먹은 아이템 기록(`PersistentId`), 새 게임 시작 씬이 같이 깨진다.

### 필수 오브젝트

- **Template에 이미 있는 것(지우지 않는다)**: `Init`(**빠지면 플레이어가 생성되지 않는다**), `cinemachine`(+`CameraBoundary`), `RootGrid`(`WallTilemap` 충돌, `BackgroundTilemap`, `KillTilemap` 닿으면 사망), `Canvas`(PauseCanvas, **켜 둔다**), `Main Camera`, `Global Light 2D`, `EventSystem`.
- **Template에 없어서 직접 넣는 것**:

| 오브젝트 | 이유 |
|---|---|
| **`RoomInfo`** (빈 오브젝트에 컴포넌트) | 없으면 "기존 맵"이라 **색 번짐(F)이 금지**되고 방 이름, BGM이 옛 규칙을 따른다 |
| **`Prefabs/Characters/PlayerStart`** 또는 `RoomEntrance` 1개 이상 | 플레이어가 나타날 자리. 없으면 생성되지 않는다 |
| **`CameraBoundary` 크기** | 방 크기에 맞춘다. 안 맞추면 카메라가 방 밖을 비춘다. **숨겨진 방도 경계 안에** 넣는다(밖이면 2초 뒤 부활) |

`RoomInfo`: `Area`(BGM과 영구 컬러. 허브, 최종, None은 메뉴 곡), `Display Name`(HUD 방 이름), `Allow Color Bloom`, `Color Bloom Uses`(이 방에서 색 번짐을 켤 수 있는 횟수. -1이면 기본 3회, 0이면 무제한), `Respawn Mode`(`Entrance` 이 방 입구, `SavePoint` 마지막 세이브), `Restored Jump Bonus`(옛 구멍 퍼즐을 복제한 방만 켠다), `Cubes Always Pushable`(상자를 색 없이도 언제나 밀 수 있다. 기본 켬, 옛 구멍 퍼즐을 복제한 방만 끈다. `PuzzleRoomLink`가 있는 방에서 켜져 있으면 방 검사가 경고한다).

### 좌표, 레이어

- **지형 타일**: 타일 팔레트(`RetroPalette`) 아래쪽 세 줄에 초원(`MeadowGrass`, `MeadowSoil`, `MeadowStone`, 얇은 발판, 풀, 꽃, 덩굴)과 용암 산(`PinkRock`, `MagmaRock`, `BasaltBrick`, `LavaPool`, `LavaFall`) 타일이 있다. 풀 덮인 지형은 `MeadowGrass`로 한 번에 칠하면 윗면에 풀이 알아서 생긴다. 풀, 꽃, 덩굴, 용암 폭포는 소팅 오더가 더 높은 별도 타일맵에 놓는다(`progress.md` 3-34장).
- **같은 이름의 타일 사본 주의**: 동굴(`RetroCave_rules_0`), 돌, Retro 발판 등 룰 타일 16종은 `Assets/ThirdParty/Corgi/Retro/Retro/Tilemaps`와 `Assets/02_Resources/Tilemap`에 모양이 같은 사본이 따로 있다. 룰 타일은 **같은 에셋끼리만 이어지므로** 다른 사본으로 칠한 칸은 바로 옆에 붙여도 경계선이 생긴다. `World/` 씬은 모두 02_Resources 사본이다(`Meadow_Start`, `_Test` 12개, `Meadow_P01`을 2026-11-27~28에 바꿨다). ThirdParty 사본은 `Last/` 맵, 엔딩, 시놉시스만 쓴다. Room Builder의 타일 칠하기는 그 타일맵이 이미 쓰는 사본으로 알아서 칠한다. Unity 타일 팔레트는 `Assets/02_Resources/Tilemap/RetroPalette`를 쓴다(모든 칸이 02_Resources 사본이다. ThirdParty 쪽 `RetroPalette`는 원본으로 칠하므로 탐험형 방에 쓰지 않는다). 기존 맵을 복제해 새 방을 만들면 원본 타일이 딸려 오므로 Room Builder로 칠하거나 참조를 02_Resources 사본으로 바꾼다. **돌(`RetroRocks_rules_0`)과 `RetroGroundDark`는 원본이 맨 윗면에만 충돌이 있어서** 원본으로 칠하면 코기가 벽 속으로 걸어 들어간다. 02_Resources 사본은 칸 전체가 막히게 고쳤다(`progress.md` 3-41장).
- **튜토리얼 두 방**(`Meadow_Start`, `Meadow_Start 2`)은 `WallTilemap` 오프셋이 (-4, -2)라서 타일 칸 (x, y)가 월드 (x-4, y-2)다. 새 방(`Meadow_C00`, 동굴)은 `RootGrid`와 타일맵을 (0, 0)으로 맞춰서 칸이 곧 월드다. Template으로 새 방을 만들 때는 (0, 0)을 권한다.
- **지형 단차는 1칸 이하**(일반 점프 최대 약 1.37칸).
- **E로 상호작용하는 오브젝트 = `Interactable` 레이어 + 트리거 `Collider2D`.** 컴포넌트를 붙일 때 자동으로 맞춰 준다. E는 **가장 가까운 대상 하나**만 반응하니 서로 너무 가깝게 놓지 않는다.
- 레이어: `Ground`(밟는 바닥, 벽), `Interactable`, `Pushable`(상자), `Platform`(일방향 발판).

### 문과 입구

방 이동은 `RoomExit`(나가는 쪽)와 `RoomEntrance`(도착 쪽)의 한 쌍이다. 프리팹은 `Doors/ClearDoor/`의 **`OpenDoor`**(항상 열림)와 **`GatedDoor`**(플래그가 맞아야 열림)다.

- **문의 입구 ID는 `{방 코드}_{번호}`** 다(예: `Meadow_C05`의 `C05_2`. 방 코드는 씬 이름에서 지역 이름을 뺀 부분). 문의 자식 `Entrance`의 `Entrance Id`에 적는다. 번호는 처음 정할 때 방 안에서 **왼쪽 → 오른쪽**(같은 세로줄, 1칸 안이면 위 → 아래)으로 매기고, 문을 옮겨도 바꾸지 않는다. 새 문은 그 방의 다음 번호. **Room Builder로 문(열린 문, 조건부 문, 열쇠 문)을 놓으면 다음 번호가 자동으로 들어간다**(지운 문의 번호는 다시 쓰지 않는다). Ctrl+D로 복제한 문은 ID가 겹치니 고친다(방 검사가 겹침을 잡는다).
- **문은 짝으로 잇는다**: A방의 문 `RoomExit`에 `Target Scene = B`, `Target Entrance Id = B의 짝 문 ID`. B의 짝 문에는 반대로 A와 A 문의 ID를 적는다(A → B로 가면 그 문으로 A에 돌아온다). **왕복은 문이 두 쌍**이다.
- `Target Entrance Id`를 비워 두면 B방의 `from_A` 입구로 간다(옛 규칙. 초원 `C00`~`C05` 밖의 뼈대 방은 아직 이 방식이다).
- `GatedDoor`: `Required Flag Id`를 목록에서 고르고, 닫혔을 때 문구는 `Locked Message`다(2-4).
- **열쇠 문**(`Doors/KeyDoor/KeyDoor`): 챕터 곳곳에 흩어진 열쇠를 모두 모아야 열리는 문. 아래 3장의 "열쇠 문 놓는 법".
- 화면 가장자리 통로: 빈 오브젝트 + 트리거 `BoxCollider2D` + `RoomExit`(`Type = EdgeTrigger`, `Fade Duration` 0.2~0.3).
- 문은 바닥 윗면 + 1.5에 놓는다.

### 세이브 포인트

- **`World/SavePoint/RoomSavePoint`**: E로 저장. `Entrance Id`를 방 안에서 유일하게 적는다(예: `save_meadow_c01_a`).
- 여기에 **`RoomCheckpoint`** 를 더하면 닿기만 해도 죽었을 때 그 자리에서 시작한다(저장은 안 된다). 긴 방에 쓴다.
- **방 기억(설정 없음, 모든 탐험형 방)**: 레버(켜짐/꺼짐), 엘리베이터(위/아래), 래치 수정(켜짐)은 문으로 나갔다 와도 그대로다. 레버를 따르는 대상(덩굴, 쇠창살, 톱날)도 함께 그대로다. 죽거나 R을 누르면 들어올 때의 상태로 돌아가고, 세이브 포인트에서 저장하면 그때의 상태가 함께 저장된다.
- 기억하지 않고 방에 들어올 때마다 처음으로 돌아가는 것: 상자 위치, 위험물, 무너지는 바닥, Hold 수정, 퍼즐용 `DoorKey`.
- 기억은 장치의 이름 경로로 찾는다. **장치나 그 부모의 이름을 바꾸거나 옮기면 그 장치의 기억이 풀린다**(처음 상태로 시작). 개발 중에는 상관없다.
- **다른 방**의 문이나 쇠창살이 레버를 따라야 하면 지금처럼 플래그를 쓴다: 레버 `One Way` + `On Flag Id`, 쇠창살 `Opened By Flag`, 엘리베이터 `Powered By Flag`, 문 `Required Flag Id`.
- 레버로 길을 막는 구조(지나간 뒤 창살을 닫는 등)는 기억 때문에 반대쪽 문으로 들어올 때 막혀 있을 수 있다. 방을 다 만들면 "나갔다가 다른 문으로 들어오면 막히는 곳이 없나"를 한 번 확인한다.

## 2. 상호작용으로 대사창 띄우기

대화창은 E로 한 줄씩 넘기고, 열려 있는 동안 게임이 멈추고 코기는 못 움직인다.

| 하고 싶은 일 | 쓸 것 |
|---|---|
| E로 물건을 조사 | `ExamineSpot` 프리팹 |
| 진행에 따라 말이 바뀌는 NPC | `NpcDialogue` |
| 걸어가면 자동으로 뜨는 안내 | `Sign` 프리팹 |
| 못 여는 문, 못 누르는 스위치의 안내 | `Blocked Lines` / `Locked Message` |
| 대사 + 능력 지급 + 플래그 같은 **순서가 있는 사건** | `StoryEvent` |

**2-1. 조사 오브젝트**: `Prefabs/World/ExamineSpot/ExamineSpot`을 놓고, 콜라이더 크기로 반응 범위를 정하고, `InteractionDialogue`의 `Lines`에 대사를 적는다(여러 줄이면 E로 넘김). 눈에 보이는 그림은 **별도 `SpriteRenderer` 오브젝트**로 둔다(튜토리얼은 `Prop_*` + `Examine_*` 한 쌍). 플레이 중에는 콜라이더 안쪽에서 **작은 별 도트가 반짝여** 조사할 수 있는 물건임을 알린다(콜라이더 중심에서 최대 1.25칸, 크기의 70% 범위). 그림 위에 반짝임이 뜨도록 콜라이더를 그림에 맞추고, 숨겨 두고 싶으면 `ExamineObject`의 `Show Sparkle`을 끈다.

**2-2. NPC**: 프리팹이 없다. 빈 오브젝트 + `BoxCollider2D` + 자식 `SpriteRenderer` + `NpcDialogue`. `Speaker Name`(이름표)과 `Stages`를 채우면 **위에서부터 조건이 맞는 첫 묶음**이 나온다. 묶음마다 `Requires/Forbids Flags`, `Lines`, `Set Flag After`가 있다. 흔한 패턴은 첫 인사 → 힌트 → 반복이고, **앞 묶음이 켜는 플래그를 다음 묶음의 조건**으로 쓴다. 특정 시점부터 나타나게 하려면 `FlagGate`로 오브젝트를 켠다. 조사 오브젝트처럼 콜라이더 안쪽에서 **작은 별 도트가 반짝여** 말을 걸 수 있음을 알린다(`NpcDialogue`의 `Show Sparkle`을 끄면 숨김). 콜라이더가 넓으면 반짝임도 넓게 퍼지므로(최대 중심에서 1.25칸) NPC 그림에 맞춘다.

**2-3. 표지판**: `Prefabs/World/Sign/Sign`. E를 안 눌러도 가까이 가면 말풍선이 뜬다. 텍스트는 `Sign/SignCanvas/Image/Text (TMP)`를 고친다(60자 단위로 쪼개지고 E로 넘김, `[p]`로 강제 쪽 나누기). 짧은 힌트용이다.

**2-4. 막힌 문, 구멍**: 문구 우선순위는 `InteractionDialogue.Blocked Lines` > `RoomExit.Locked Message` > 기본 문구다. 구멍(`SwitchLogic`)의 `Required Flag Id`가 안 맞을 때도 같다.

**2-5. `StoryEvent`**: 순서가 있는 일은 전용 스크립트를 새로 짜지 않고 이것으로 조립한다. 빈 오브젝트에 `BoxCollider2D`(트리거) + `StoryEvent`를 붙이고, **자식 오브젝트에 단계 컴포넌트**(`Add Component > Corgi/Story/`)를 붙이면 **하이어라키 위에서 아래 순서**로 실행된다.

```
GetAbilityEvent    ← StoryEvent (Trigger=Interact, Once=Persistent) + 트리거 콜라이더
 ├ Step_Dialogue   ← DialogueStep     (Speaker, Lines)
 ├ Step_Grant      ← GrantAbilityStep (Ability Id, On Granted에 효과음)
 └ Step_Flag       ← SetFlagStep      (Flag Id)
```

- **`Trigger`**: `Interact`(E, 이때만 `Interactable` 레이어), `Enter`(들어오면), `FlagOn`(조건이 맞게 되는 순간), `RoomStart`(방 시작), `Manual`(`Play()` 호출). `Interact`가 아니면 `Interactable`에 두지 않는다(E가 다른 대상을 가린다).
- **단계**: `DialogueStep`, `ToastStep`, `SetFlagStep`, `GrantAbilityStep`, `WaitStep`, `ActivateStep`(켜기/끄기), `UnityEventStep`(탈출구). 새 단계는 `StoryStep`을 상속해 만든다.
- **`Once = Persistent`**: **끝까지 실행했을 때만** 영구 기록한다. 도중에 끊기면 처음부터 다시 하므로 단계의 플래그 켜기는 여러 번 돼도 안전해야 한다. **씬 이름을 바꾸면 기록이 풀린다.**
- 이동 잠금, 이중 시작 방지, 단계 예외 처리는 `StoryEvent`가 해 주니 이벤트마다 짜지 않는다.

**플래그 규칙**: ID는 `{분류}_{대상}_{상태}`. **인스펙터에 직접 타이핑하지 않고** 입력칸 옆 목록에서 고른다(목록에 없으면 노란 경고). 새 플래그는 `Core/FlagIds.cs`에 `const`로 먼저 추가한다. 만든 뒤 `Tools/Corgi/Flags/Report`로 켜는 곳과 읽는 곳을 확인한다.

## 3. 프리팹 (경로는 `Assets/04_Prefabs/Prefabs/` 아래)

**탐험형(새로 만든 것)**

| 프리팹 | 한 줄 |
|---|---|
| `Abilities/Ability/AbilityPickup_GravityFlip` | 닿으면 능력을 주고 영구히 사라진다. `Ability Id`를 고른다 |
| `Abilities/GravityFlipPad/GravityFlipPad_Floor`, `_Ceiling` | **반전 표시**. 거꾸로 발바닥은 이 위에서만 쓴다. 1칸 블록이라 바닥(또는 천장) 타일 한 칸 자리에 놓는다. 바닥 표시 (x.5, 바닥 윗면 − 0.5), 천장 표시 (x.5, 천장 아랫면 + 0.5). **타일을 지우고 표시로 대신하면 경계에서 코기가 걸려 멈출 수 있다**: 타일을 그대로 두고 겹쳐 놓은 뒤 표시의 `Box Collider 2D`를 끈다(표시는 그대로 동작한다, 예시 `Cave_Ability`) |
| `World/Rift/RiftPlug` | **챕터 끝 심상의 틈**(슬라임이 막고 색 파동). `Restored Flag Id`를 지역에 맞게 바꾼다 |
| `Characters/Villagers/Lost/LostVillager_*` | **잃어버린 주민**(수집 요소 10명). 숨겨진 길의 바닥 윗면에 그대로 놓으면, E로 말을 걸 때 고맙다고 하고 허브 마을로 돌아간다. 주민마다 한 곳에만 놓는다(Room Builder '수집' 칸) |
| `World/Torch/Torch`, `World/Decor/Forest*` | 횃불, 숲 장식. 장식은 **바닥 윗면 y에 그대로**(피벗이 바닥 중앙), 초원 전용 색 |
| `World/Backgrounds/*` | 방 배경(숲, 동굴, 산맥, 구름) |
| `Hazards/ThornBarrier/ThornBarrier`, `WoodLever` | **초원용** 가시덩굴 벽과 나무 레버(전기벽, 전원 스위치와 동작이 같고 그림만 다르다). 초원 방에는 아래 전기벽 대신 이것을 쓴다 |
| `Hazards/ElectricWall/ElectricBarrier`(+`Path`) | 전기벽. `Length`로 길이, **상자로 막으면 뒤가 안전**. `PowerSwitch`로 켜고 끈다. **단단한 색 사물도 상자처럼 막는다**: `GrayWall`은 평소에 막다가 번짐이 닿으면 사라져 빔이 뻗고(그 뒤에 서 있던 코기는 죽는다), `ColorPlatform`은 번짐이 닿는 동안만 막는다. 빔은 시작 기둥에서 가장 가까운 막는 물체에서 끊긴다 |
| `Hazards/ElectricWall/PowerSwitch` | E로 켜고 끄는 레버. `Targets`에 대상을 끌어 놓는다(불꽃이 닿아도 눌린다). `One Way`를 켜면 한 번만 당기는 레버가 되고(처음 상태 `Start On`에서 한 번 당기면 되돌릴 수 없다. 엘리베이터를 켜는 레버도, 덩굴을 끄는 레버도 같다), 레버 상태는 방 기억이 문으로 나갔다 와도 그대로 둔다(1장 "세이브 포인트" 아래). `On Flag Id`는 **다른 방**의 문, 쇠창살, 엘리베이터가 이 레버를 따라야 할 때만 채운다(죽어도 남는 영구 플래그). **당기면 카메라가 대상으로 다가가 작동하는 모습을 보여 주고 돌아온다**(기본은 방에서 처음 당길 때만, `Focus Only First Time`. 끄려면 `Focus Camera`). 나무 레버, 엘리베이터 레버, 쇠창살 문 레버도 같다 |
| `Hazards/RailSaw/RailSaw_{Meadow,Cave,Mountain}` | 레일 톱날(초원은 가시 열매). 상자가 막으면 멈춘다. 바닥에 올리려면 중심을 바닥 윗면 + 0.75에 둔다 |
| `Puzzle/CrumblingFloor/CrumblingFloor` | 올라서면 0.5초 뒤 무너지는 발판. `Width`로 폭. 아래에 바닥이 없으면 부활한다 |
| `Puzzle/Elevator/Elevator`, `ElevatorLever` | **레버로 작동시키는 엘리베이터**(다크소울식 지름길). 레버를 당기기 전에는 움직이지 않고, 당긴 뒤에는 올라서서 멈추면 0.4초 뒤 반대쪽 층으로 간다. 움직이는 동안에는 바닥판 위에서 좌우로 걷거나 뛸 수는 있지만 밖으로 나갈 수 없다(양쪽 끝에 보이지 않는 벽). 내려오는 바닥판 밑에 깔리면 죽는다. 층마다 통로 옆의 호출 발판을 밟으면 불러온다. 놓는 법은 아래 |
| `Doors/KeyDoor/KeyDoor`, `KeyDoorKey` | **열쇠 문과 그 열쇠**. 열쇠를 챕터의 여러 방에 흩어 놓고 모두 모으면 문이 열린다. 열쇠를 얻으면 문이 있는 곳을 잠깐 보여 주며 열쇠 구멍에 불이 들어온다. 놓는 법은 아래 |
| `Puzzle/IronGate/IronGate`, `IronGateLever` | **레버로 여닫는 쇠창살 문**. 레버를 당기면 창살이 천장 덮개 속으로 올라가고(3칸 1.2초), 다시 당기면 쾅 닫힌다(약 0.45초). 닫혀 있으면 코기, 상자, **레이저**를 막는다. 놓는 법은 아래 |
| `Puzzle/ColorProps/*` | **번짐이 닿으면 반응하는 사물**: `ColorPlatform`(회색일 때는 보이지 않고, 닿으면 나타나 밟을 수 있음), `GrayWall`(닿으면 완전히 사라짐), `ColorCrystal`(`Targets`에 신호. 기본 `Hold`는 빛이 닿아 있는 동안만 켜지고, `Latch`는 한 번 켜면 유지. `Invert Signal`), `PoweredGate`(수정이 빛나는 동안만 열린다. **수정은 문에서 4칸 안에** 두어 문을 지나는 동안 빛이 닿게 한다), `PoweredMover`(둘 다 `Start Powered` 끔. 켜 두고 타는 승강 발판은 수정을 `Latch`로), `ColorBouncePad`(위에 점프로 올라서야 튕김), `ColorLamp` |

**엘리베이터 놓는 법** (예시 `World/_Test/Test_Elevator`)
1. 바닥판은 폭 3칸, 두께 1칸이고 윗면이 층 바닥과 같은 높이다. 그래서 **아래층 바닥에 폭 3칸, 깊이 1칸의 홈**을, **위층 바닥에 폭 3칸의 구멍**을 낸다. 통로 옆은 벽이 없어도 된다(타고 가다 걸어 나가면 떨어진다).
2. `Elevator` 루트를 **통로 가운데(x.5), 아래층 바닥 윗면 y**에 놓는다. `Travel Height` = 위층 바닥 윗면 − 아래층 바닥 윗면(정수). `Pulley Height`는 도르래 들보가 천장에 닿도록 맞춘다(들보 윗면 = 위 끝 + `Pulley Height` + 0.5). 위 끝에서 시작하려면 `Start At Top`.
3. 자식 `CallPlate_Bottom`, `CallPlate_Top`(호출 발판)은 **x만** 통로 옆 바닥으로 옮긴다(y는 층 높이에 자동으로 맞는다). 필요 없으면 꺼도 된다.
4. `ElevatorLever`를 바닥 윗면 + 1에 놓고(2칸 높이) `Targets`에 엘리베이터를 끌어 놓는다. 한 번 당기면 다시 끌 수 없다. **지름길로 영구히 남기려면** 레버의 `On Flag Id`에 플래그(예: `door_cave_lift_open`, `FlagIds`에 먼저 추가)를 넣는다. 레버가 다른 방에 있으면 엘리베이터의 `Powered By Flag`에 같은 플래그를 넣는다.
5. 동작: 올라서서 **멈춰 서야** 출발한다(걸어서 지나가기만 하면 안 간다). 도착하면 한 번 내렸다가 다시 올라서야 되돌아간다. 상자도 함께 실린다. 내려가는 자리(홈)에 코기나 상자가 있거나 탄 것이 천장, 구멍 가장자리에 걸리면 그 자리에서 기다렸다가 비키면 다시 간다. 방에 처음 들어오면 처음 끝에서 시작하고, 문으로 나갔다 오면 나갈 때 있던 끝에 있다(방 기억). 다른 문으로 들어오면 반대쪽에 있을 수 있어 호출 발판이 있다.

**쇠창살 문 놓는 법** (예시 `World/_Test/Test_IronGate`)
1. 문은 1칸 폭 통로를 바닥에서 천장까지 막는다. `IronGate` 루트를 **통로 칸 가운데(x.5), 바닥 윗면 y**에 놓고 `Height` = 천장 아랫면 − 바닥 윗면(정수). 위 덮개(쇠 상자, 충돌 없음)는 천장 첫 줄에 반 칸 겹쳐 그려지고, 열린 창살은 그 뒤로 들어가 보이지 않는다. 그래서 **문 위에는 천장(벽 타일)이 있어야 한다**.
2. `IronGateLever`를 바닥 윗면 + 1에 놓고(2칸 높이) `Targets`에 문을 끌어 놓는다. 당길 때마다 열고 닫는다. 한 레버에 문을 여러 개 넣어도 된다. 색 수정(`ColorCrystal`)처럼 신호를 보내는 다른 장치도 된다.
3. **한 번 열면 계속 열려 있게** 하려면 레버의 `One Way`를 켠다. **영구 지름길**로 남기려면 레버의 `On Flag Id`에 플래그(`FlagIds`에 먼저 추가)를 넣고, 같은 플래그를 문의 `Opened By Flag`에도 넣는다(레버가 다른 방에 있어도 된다).
4. **레이저**: 창살은 `Ground` 레이어라서 레이저가 막힌다. 콜라이더가 보이는 창살과 같이 줄어들어서, 열리는 동안 **창끝이 레이저보다 높이 올라간 순간** 레이저가 지나가고, 닫힐 때 창끝이 레이저 높이로 내려오는 순간 다시 막힌다. 레이저를 바닥 가까이 쏘면 문이 조금만 열려도 막히지 않으니, 문을 끝까지 열어야 하는 퍼즐이면 레이저를 천장 쪽에 둔다.
5. 동작: 닫힐 때 창살 아래에 코기나 상자가 있으면 그 위에서 멈춰 기다렸다가 비키면 쾅 닫힌다(끼임 방지, 먼지와 화면 흔들림). 방에 들어올 때는 움직이지 않고 그 상태(레버, 플래그)로 놓인다.

**열쇠 문 놓는 법** (예시 `World/_Test/Test_KeyDoorA`, `Test_KeyDoorB`)
1. **문 정의를 만든다**: Project 창의 `Assets/04_Prefabs/Prefabs/Doors/KeyDoor/Definitions`에서 `Create/Corgi/Key Door`. `Id`(영어 소문자, 숫자, 밑줄. 예: `meadow_gate`), `Key Count`(열쇠 수), `Display Name`(예: 초원의 큰 문), `Key Name`(예: 초원의 열쇠)을 채운다. **문 하나에 정의 하나**다. 한 챕터에 열쇠 문이 셋이면 정의도 셋이고, 열쇠는 자기 문의 정의를 가리킨다. 세이브가 생긴 뒤에는 `Id`를 바꾸지 않는다(모은 열쇠 기록의 이름이다).
2. **문을 놓는다**: `KeyDoor`를 **바닥 윗면 y**(루트가 문 아래 가운데, 2 x 3칸)에 놓고 `Definition`에 정의를 넣는다. 정의의 `Door Scene`은 문을 놓은 씬으로 저절로 채워진다. 문 너머로 가는 곳(보상 방, 지름길)은 `RoomExit`의 `Target Scene`, 그 방에서 돌아올 때 도착하는 자리는 자식 `Entrance`다(`OpenDoor`와 같다). `Required Flag Id`는 비워 둔다(열림 조건은 정의가 정한다). 아치 둘레에 열쇠 수만큼 열쇠 구멍이 생긴다(씬 뷰에서는 노란 원으로 보인다).
3. **열쇠를 흩어 놓는다**: `KeyDoorKey`를 놓고 `Door`에 같은 정의를, `Key Number`에 **번호(1~열쇠 수)를 하나씩** 넣는다. 번호가 겹치면 하나를 먹을 때 다른 하나도 먹은 것으로 사라진다. 얻은 기록이 번호로 남으므로 열쇠를 다른 방으로 옮겨도 된다.
4. **얻으면**: 알림 "초원의 열쇠를 얻었다. (2/5)"가 뜨고, 문이 같은 방이면 카메라가 문으로 가서, 다른 방이면 그 방에 잠깐 다녀오며 새 열쇠 구멍에 불이 들어오는 것을 보여 준다(문 둘레만 잠깐 색이 돌아온다). 마지막 열쇠면 이어서 문이 열린다. 다른 방에 다녀오면 **열쇠가 있던 방은 다시 불러온 상태**(상자, 무너진 바닥이 처음으로. 레버, 엘리베이터, 래치 수정은 방 기억으로 그대로)이고 코기는 열쇠를 얻은 자리에서 이어 간다. 그래서 열쇠는 퍼즐 도중이 아니라 퍼즐을 푼 끝에 둔다. **공중이나 천장에 띄운 열쇠**는 자식으로 빈 오브젝트를 바닥 위에 두고 열쇠의 `Return Point`에 넣는다(돌아온 코기가 구덩이로 떨어지지 않게). 문을 보여 주지 않고 알림만 띄우려면 `Show Door`를 끈다.
5. 닫힌 문을 조사하면 "열쇠 구멍이 5개 있다. 지금 2개에 열쇠가 꽂혀 있다."가 뜬다. `Validate All Rooms`가 정의마다 문이 하나인지, 열쇠 번호가 빠지거나 겹치지 않는지 알려 준다.

컴포넌트만 있고 프리팹이 없는 것(빈 오브젝트 + 트리거 콜라이더 + 컴포넌트): `KeyItemPickup`(재료, 문구 표시), `FlagPickup`, `AbilityBlockZone`(안에서 능력 못 씀, 퍼즐 방 보호), `FlagGate`(플래그 여러 개가 **모두** 켜져야 열림 / 오브젝트 켜고 끄기).

**기존(레거시)** — 탐험형 방에서도 쓰지만 옛 규칙이 남아 있다.

| 프리팹 | 한 줄 / 주의 |
|---|---|
| `Puzzle/platform/platform1~7` | **일방향 발판**(숫자가 폭). S로 내려간다. `platform3`은 윗면 = 루트 y + 0.23 |
| `Puzzle/Cube/inverseOnCube`, `InverseOffcube` | 밀 수 있는 상자(`inverseOn`은 중력 반전을 따르고 `InverseOff`는 따르지 않는다). **1칸 홈이나 틈은 민 상자가 미끄러져 건넌다**: 상자를 빠뜨리려면 2칸으로 하거나 홈 바로 뒤에 1칸 턱을 둬서 홈 위에서 멈추게 한다. **탐험형 방에서는 언제나 민다**(`RoomInfo`의 `Cubes Always Pushable`, 기본 켬). 퍼즐 방과 `Last/` 맵은 **평소엔 X 고정**이고 구멍이 켜졌을 때만(퍼즐 방은 번짐 반경 안에서도) 민다. 실수로 밀어 잃으면 안 되는 상자는 턱이나 벽으로 붙잡는다 |
| `Puzzle/Switch/InverseSwitch` 등 | 중력 방향 스위치 |
| `Puzzle/Switch/FloatingSwitch` | **구멍**. 40초(`Last/` 맵이 쓰는 값이라 **바꾸지 않는다**). 퍼즐 방에서만 쓰고 **`Required Flag Id = companion_slime_joined`**. 챕터 끝 틈은 `RiftPlug` |
| `Puzzle/Belt`, `MovingBlock/MovingBlockSet`, `Teleport/.../PortalGroup` | 컨베이어, 계속 왕복하는 블록(스위치로 못 끔), 포탈 쌍. 방향과 구간은 놓고 플레이로 확인 |
| `Hazards/.../LaserGroup`, `MirrorGroup`, `Crusher`, `RockSpawner`, `VolcanoFlame`, `ElectricWall` | 레이저, 거울, 쿵쿵이, 굴러오는 바위, 벽을 도는 불꽃, 구형 전기벽. 새 방의 전기벽은 `ElectricBarrier`. **쿵쿵이(`Hazards/GravityCrusher/Crusher`, 2 x 1)**: 중력 방향의 줄에 코기가 오면 벽 너머로도 감지해 초당 20칸으로 찍고, 단단한 것(바닥, 상자)에 닿으면 초당 3칸으로 돌아간다. 돌아가는 동안은 다시 찍지 않는다(꾀어서 지나가는 퍼즐). 뒤집히면 위로 찍으므로 천장에 매단 것은 움직이지 않고 바닥에 놓은 것이 위로 찍는다. 찍는 거리가 6칸 이상이면 달려서 피하고, 그보다 낮으면 상자를 앞세워야 지난다(상자가 코기보다 높아 먼저 막는다) |
| `Doors/ClearDoor/ClearDoor`, `Doors/Key/DoorKey` | 열쇠를 다 모으면 열리는 옛 문. **`Next Scene Name`(일방통행)은 쓰지 않고** 같은 오브젝트에 **`PuzzleRoomLink`** 를 붙여 돌아갈 방을 정한다 |
| `World/SavePoint/SavePoint`, `Characters/NPC/SlimeGuideNPC`, `Guide` | 구형 세이브와 안내 슬라임. **새 방에서는 `RoomSavePoint`를 쓰고, 안내 슬라임은 지운다** |

옛 퍼즐 맵을 탐험형 방으로 변환하는 절차는 `progress.md` 3-28장이다(복제 → 안내 슬라임 삭제 → `RoomInfo`(점프 보너스 켬, 번짐 끔, **상자 언제나 밀림 끔**) → 돌아가는 문 → `PuzzleRoomLink` → 구멍에 플래그 조건 → 빌드 등록).

## 4. 설계 수치

- 일반 점프 최대 약 **1.37칸**(단차 1칸 이하). 걷는 속도 초당 약 **5칸**. 화면은 세로 14칸, 가로 약 25칸.
- **낮은 턱은 걸어서 올라선다**: 따로 놓은 바닥(스프라이트 플랫폼, 균열 바닥, 상자 등)과 타일의 윗면 높이가 **0.4칸 이하**로 다르면 코기가 멈추지 않고 그 위로 올라선다(천장을 걸을 때도 같다. 플레이어의 `Max Step Correction Height`). 그래서 윗면을 칸에 딱 맞추지 않아도 걸리지 않는다. 반대로 **걸어서 넘으면 안 되는 낮은 물체는 0.45칸 이상**으로 만든다. 밀리는 상자도 같은 방식으로 **0.3칸 이하**의 턱을 넘고, 위에 쌓인 상자도 함께 올라간다. 상자를 막아야 하는 낮은 물체는 **0.35칸 이상**으로 만든다. 한쪽 방향 발판은 옆면이 원래 막지 않으므로 올라서지 않고 그대로 지나간다.
- **색 번짐**: 사물이 깨어나는 반경(판정선)은 **4칸**이다. 사물의 **중심**이 이 선 안에 들어와야 하고, 가장자리의 흐린 폭(0.3칸)은 이 선의 양쪽에 걸린다. 퍼지는 데 0.4초(처음에 빠르게 터져서 반경 3.5칸 지점에는 약 0.16초면 닿고 끝에서 느려진다), 끄면 0.25초에 걸쳐 줄어든다(끝에서 한꺼번에 슬라임 쪽으로 빨려 들고, 줄어드는 동안 사물은 예전보다 늦게 꺼진다). 한 번 켜면 5초 동안 퍼져 있다(켤 때마다 가득 찬 채로 시작하고 충전은 없다). 남은 시간이 1.75초 아래로 내려가면 번짐의 색이 점점 빠르게 깜빡여 곧 꺼진다고 알린다(화면만 깜빡이고, 사물은 실제로 꺼질 때까지 깨어 있다). 색 수정은 번짐을 **0.4초** 받아야 켜진다.
- **색 번짐 횟수**: 방마다 켤 수 있는 횟수가 정해져 있다(`RoomInfo`의 `Color Bloom Uses`, 기본 3회). 일찍 꺼도 1회가 쓰이고, 다 쓰면 **R(다시 시작)이나 죽어서 방을 다시 시작해야** 다시 찬다. 긴 방은 체크포인트로 구간을 나눈다: 이 방에서 처음 닿은 체크포인트에서 횟수가 다시 찬다. **방(또는 체크포인트 구간)의 퍼즐을 푸는 데 필요한 최소 횟수를 세어 정하고**, 실수할 여유를 줄지는 난이도에 맞춘다. 남은 횟수는 HUD 능력 줄(`[F] 색 번짐 2/3`)에 보이고, 다 쓰면 슬라임 빛이 작아진 채로 남는다.
- **회색 정도**: 탐험형 방(`RoomInfo`)은 거의 회색(90%)으로 보인다. 배경과 소품을 알록달록하게 그려도 번짐 안, 그리고 틈을 막아 되찾은 지역에서만 색이 보인다. 보이는 정도일 뿐이라 퍼즐 판정과는 상관없다. 기존 `Last/` 맵은 50%다.
- **꽃 점프대**: 꽃 윗면에서 약 3.3칸 튕긴다(일반 점프로 못 닿는 높이를 만들 수 있다). 도착할 턱은 꽃 윗면 + 2 이하로, 가로로 2.5칸쯤에 둔다. 꽃은 발판 끝이 아니라 가운데에 두고 뒤로 2칸 이상 발판을 남긴다(올라서다 지나쳐도 떨어지지 않게). 바닥 쪽 용암이나 구덩이 위를 나는 것은 튕긴 뒤뿐이어야 한다.
- **용암**: Room Builder 타일 칠하기의 '죽음(KillTilemap)' 층에 `LavaPool` 타일을 칠한다(닿으면 죽는다). 용암 위에 번짐 발판을 놓을 때는 용암을 한 칸 아래에 둔다(발판 위에 서도 용암 면에 닿으면 죽는다).
- **거꾸로 걷는 구간**: 내려오는 천장 표시 뒤로 천장을 몇 칸 더 이어 둔다. 표시 바로 뒤에서 천장이 끝나면 지나친 코기가 더 높은 천장으로 떨어져 갇힌다. 천장으로 올려 보내는 곳에는 돌아오는 천장 표시도 둔다.
- **거꾸로 발바닥**: **반전 표시 위에 서서 E**로 쓴다(전용 키 없음). 표시를 놓지 않은 방(허브, 퍼즐 방)에서는 쓸 수 없다. 바닥 표시(`GravityFlipPad_Floor`, 파란 위쪽 화살표)에서 천장으로, 천장 표시(`GravityFlipPad_Ceiling`, 주황 아래쪽 화살표)에서 바닥으로 간다. 천장으로 올려 보내는 곳에는 **내려올 천장 표시를 꼭 함께** 놓는다(없으면 천장에 갇힌다). 뒤집은 뒤 **착지해야** 다시 쓰고, 스위치가 방향을 잠그고 있으면 거부된다.
- 조작: **E** 상호작용, **S** 발판에서 내려가기, **E**(반전 표시 위) 거꾸로 발바닥, **F** 색 번짐(임시), **R** 재시작, **Esc** 일시정지.

## 5. 예시 씬

- **`World/_Test/`**: 기능 하나를 보여 주는 작은 방이다. `Test_Dialogue`(조사, 막힌 문), `Test_StoryEvent`(이벤트 트리거 5종), `Test_Abilities`, `Test_ColorProps`/`ColorBloom`, `Test_ElectricBarrier`/`RailSaw`/`PathHazards`, `Test_CrumblingFloor`, `Test_Elevator`(엘리베이터: 오른쪽 끝 발판으로 위층에 올라가 레버를 당긴다), `Test_IronGate`(쇠창살 문: 왼쪽 문은 레버로 열고 닫기, 오른쪽 문은 레이저를 막는다), `Test_KeyDoorA`/`B`(열쇠 문: A에 큰 문의 열쇠 1, 2번(2번은 공중, Return Point)과 같은 방 문의 열쇠 둘, B에 큰 문과 3번 열쇠). 설정을 따라 하려면 오브젝트를 복사해 붙인다. 시험 씬의 **`ExplorationDebugTools`** 로 **F6** 슬라임 합류, **F7** 거꾸로 발바닥, **F3** 초원 클리어를 토글하고 **F5/F9/F8**로 저장/불러오기/초기화한다. 씬에 아무것도 붙이지 않고 어느 World 방이든 능력을 가진 채 바로 시험하려면 메뉴 **`Tools/Corgi/Play Test/Start With All Abilities`** 를 켠다(체크 표시). `AbilityIds`의 능력 전부(색 번짐은 슬라임 합류)를 가진 채 시작하고, 새 능력을 `AbilityIds`에 더하면 자동으로 포함된다. 켠 값은 끌 때까지 모든 플레이에 적용되고, 플레이를 시작할 때 콘솔에 `[PlayTest]`로 알린다. 플레이 중에 바꾸면 바로 적용된다. `World/` 밖의 씬과 메인 메뉴의 새 게임에는 적용되지 않고, 진행 플래그(챕터 클리어, 재료 등)는 켜지 않는다. 능력 수치(색 번짐의 반경, 퍼지는 속도, 게이지 등)를 직접 보며 맞추려면 메뉴 **`Tools/Corgi/Play Test/Ability Tuning`** 으로 `AbilityTuning` 에셋을 열고 플레이 중에 인스펙터에서 바꾼다. 바로 반영되고 플레이를 꺼도 값이 남는다(Ctrl+S로 저장, 에셋을 커밋하면 확정). 판정 반경을 바꾸면 위의 4칸도 달라지니 방의 퍼즐 거리를 다시 본다.
- **실제 방**: `Meadow_C00`(새 방의 기준), `Meadow_Start 2`(튜토리얼 구성), `Hub_Village`(NPC, `FlagGate`), `Meadow_Rift`(`RiftPlug`), `Meadow_P01`(옛 퍼즐 변환), `Cave_*`(동굴 10방의 큰 구조: 균열 바닥 낙하, 우물 승강기, 쇠창살 레버, 오두막 열쇠 문과 열쇠 3개. `SLOT_*` 빈 오브젝트가 퍼즐과 위험물을 채울 자리. 지도는 `progress.md` 3-64장), `Cave_Ability`(시험장: 반전과 두 종류 상자로 상자 순서 바꾸기, 번짐 3회 아끼기와 회색 벽 함정, 천장에서 상자를 날라 홈에 끼우기. 장치를 섞어 어렵게 만드는 예, `progress.md` 3-66장). `PinkMountain_*`(용암, 쿵쿵이, 꽃 점프대, 두 길 끝의 봉화와 정상의 쇠창살 둘, 정상에서 산기슭으로 가는 지름길. `progress.md` 3-68장), `Final_*`(세 챕터를 되짚는 방. 3-69장). 동굴, 산맥, 최종 방은 `CaveRoomScaffold`(동굴)와 `CaveRoomScaffold.Mountain`(산맥, 최종) 코드로 지었다: 손으로 고친 뒤 그 코드로 다시 지으면 고친 내용이 사라진다.

## 6. 자주 하는 실수

1. **`RoomInfo`가 없다** → 능력과 번짐이 안 나간다.
2. **E가 안 눌린다** → `Interactable` 레이어, 트리거 콜라이더, 더 가까운 다른 대상을 확인한다.
3. **문으로 갔는데 엉뚱한 곳에 나타난다** → 문의 `Target Entrance Id`가 도착 방에 없다(비워 뒀으면 `from_{출발 씬}` 입구가 없다). `Validate Current Room`이 잡는다. 엉뚱한 문 앞에 나오면 짝 문 ID를 잘못 적은 것이다.
4. **씬 이름을 바꿨다** → 문, 입구, 빌드 설정, 먹은 아이템과 `Once = Persistent` 기록이 깨진다.
5. **숨겨진 방이 카메라 경계 밖이다** → 2초 뒤 부활한다.
6. **일시정지가 안 뜬다** → 맵을 고치다 `Canvas`(PauseCanvas)를 꺼 두고 안 켰다.
7. **타일 좌표가 어긋난다** → `WallTilemap` 오프셋(튜토리얼 (-4, -2))을 확인한다.
8. **장식이 배경에 가려진다** → 배경 프리팹 4종(숲, 동굴, 산맥, 구름)은 정렬 순서 −100(동굴 −102, −103)이라 그보다 큰 값이면 앞에 그려진다. 그래도 가려지면 장식의 정렬 순서가 −100보다 작은지, 씬에서 배경의 정렬 순서를 덮어쓰지 않았는지 본다(`progress.md` 3-50장).
9. **플레이한 뒤 커밋할 때** → `InnerWorldColorRestore.mat`(`_Bloom*`, `_Spot*`는 0)과 `ProjectSettings/TimeManager.asset`이 바뀌어 있으면 되돌린다.
10. **여러 방을 만든 뒤** → `Validate All Rooms`와 `Flags/Report`를 한 번 돌린다.
11. **타일을 지운 자리에 보이지 않는 벽이 있다** → `Tools/Corgi/Rebuild Tile Colliders`(열린 씬)를 실행하고 저장한다. 지금은 칠하고 지울 때 자동으로 맞춰지고, 플레이에서는 방을 불러올 때 다시 만든다.
12. **열쇠를 먹었는데 문을 보여 주지 않는다** → 문 정의의 `Door Scene`이 비었거나 빌드 설정에 없는 씬이다. 문을 놓은 씬을 열어 문을 한 번 선택하면 채워진다. `Validate All Rooms`로 확인한다.
