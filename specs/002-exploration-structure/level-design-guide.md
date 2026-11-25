# 맵 제작 가이드 (튜토리얼, 챕터 1 보강용)

씬에서 방을 만들고 고칠 때 보는 실무 문서다. "무엇을 만들었는가"는 `progress.md`, "왜 그렇게 정했는가"는 `design.md`에 있고, 이 문서는 **"방을 만들 때 무엇을 어떻게 놓는가"** 만 적는다.
2026-11-25 기준이고, 프리팹과 템플릿 씬은 실제 프로젝트에서 확인한 값이다. 프리팹 값은 바뀔 수 있으니 의심이 가면 프리팹을 직접 연다.

| 장 | 내용 |
|---|---|
| 1 | 방(씬) 만들기: 필수 오브젝트 체크리스트, 좌표, 레이어, 문과 입구, 세이브 |
| 2 | **상호작용으로 대사창 띄우는 법**: 조사 오브젝트, NPC, 표지판, 막힌 문, 순서가 있는 사건(`StoryEvent`) |
| 3 | 프리팹 카탈로그: 새로 만든 것, 기존(레거시) 것 |
| 4 | 설계할 때 쓰는 수치 |
| 5 | 예시 씬 (복사해서 쓰기) |
| 6 | 자주 하는 실수 |

---

## 1. 방(씬) 만들기

### 1-1. 시작하기

1. **`Assets/00_Scenes/template/Template.unity`를 복제**(Ctrl+D)한다. 이미 만든 비슷한 방을 복제해도 된다. 동굴 방은 메뉴 `Tools/Corgi/Cave/New Cave Room...`이 빈 방을 만들어 준다(동굴 구조 전용).
2. 복제한 씬을 `Assets/00_Scenes/World/{00_Hub, 01_Meadow, 02_Cave, 03_PinkMountain, 04_Final, _Test}/` 아래로 옮기고 이름을 바꾼다. **`World/` 밖에 새 씬을 만들지 않는다.**
3. 이름은 `{지역}_{종류}{번호}`(예: `Meadow_P03` 퍼즐 방, `Cave_C02` 통로 방). **프로젝트 전체에서 중복 금지**다(`LoadRoom`이 이름으로 찾는다).
4. **Build Settings에 등록**한다(안 하면 다른 방의 문이 이 방으로 못 온다).
5. 끝나면 메뉴 `Tools/Corgi/Validate Current Room`을 돌린다(1-7).

> 이미 있는 방(`Meadow_Start`, `Meadow_Start 2` 등)의 **이름은 바꾸지 않는다.** 이름이 바뀌면 문의 `targetScene`, 입구 ID(`from_{씬 이름}`), 빌드 설정, 먹은 아이템 기록(`PersistentId`), 새 게임 시작 씬(`IntroCutscene.nextSceneName`, `GameProgressSave.FirstPlayableSceneName`)이 같이 깨진다.

### 1-2. 필수 오브젝트 체크리스트

**Template을 복제하면 이미 들어 있는 것** (지우지 않는다):

| 오브젝트 | 하는 일 |
|---|---|
| `Main Camera` | 카메라(`CinemachineBrain`) |
| `Global Light 2D` | 방 전체 조명. 어두운 방은 값을 낮추고 `Torch` 같은 조명을 둔다(동굴은 0.5) |
| `Init` (프리팹) | 게임 관리자 묶음. `PlayerSpawner`(플레이어 생성), `GameManager`, `GravityManager`, `SceneTransitionManager`, `BgmManager`, `SfxManager`, `StageRestartManager`, `WorldColorStateManager`, `HUDCanvas`가 들어 있다. **빠지면 플레이어가 생성되지 않는다** |
| `cinemachine` (프리팹) | `CinemachineCamera`(크기 7, 따라갈 대상은 `PlayerSpawner`가 연결)와 `CameraBoundary`(`BoxCollider2D`) |
| `EventSystem` | UI 입력 |
| `RootGrid` (프리팹) | 타일맵 3개: `WallTilemap`(Ground 레이어, 충돌), `BackgroundTilemap`(그림만), `KillTilemap`(**닿으면 사망**) |
| `Canvas` (`PauseCanvas` 프리팹) | 일시정지 화면. **켜져 있어야 한다**(꺼져 있으면 Esc를 눌러도 화면이 안 뜬다) |

**Template에 없어서 직접 넣어야 하는 것** (이게 빠지면 문제가 생긴다):

| 오브젝트 | 왜 필요한가 | 어떻게 |
|---|---|---|
| **`RoomInfo`** | 없으면 "기존 맵"으로 취급돼서 **능력과 색 번짐이 금지**되고 방 이름, BGM이 옛 이름 규칙을 따른다 | 빈 오브젝트에 `RoomInfo` 컴포넌트를 붙이고 `Area`(초원/동굴/분홍 산맥/허브/최종)와 `Display Name`(화면에 뜨는 방 이름)을 정한다 |
| **플레이어가 나타날 자리** | 없으면 플레이어가 생성되지 않는다 | `Prefabs/Characters/PlayerStart`(태그 `PlayerStart`)를 놓거나, `RoomEntrance`를 하나 이상 둔다. 문으로 오는 방은 도착 입구가 따로 필요하다(1-5) |
| **카메라 경계 크기** | `cinemachine/CameraBoundary`의 `BoxCollider2D`를 방 크기에 맞추지 않으면 카메라가 방 밖을 비춘다. `RoomBoundsGuard`(방 밖에서 오래 있으면 부활)도 이 경계를 기준으로 한다 | 방의 안쪽 영역과 같은 크기로 맞춘다. **숨겨진 방도 경계 안에** 넣는다 |
| 나가는 문 | 방이 막다른 길이 되면 안 된다 | 1-5 |
| (선택) 세이브 포인트, 체크포인트 | 긴 방에서 죽었을 때 처음부터 다시 하지 않게 | 1-6 |

플레이어가 나타나는 자리는 이 순서로 정해진다: ① 문으로 이동해 왔으면 예약된 입구 ② 이 방에서 죽었으면 마지막으로 들어온 입구 ③ 이어하기면 세이브 포인트 ④ 그 밖(새 게임, 시험 씬 단독 재생)이면 `PlayerStart`.

`RoomInfo` 설정값:

| 항목 | 기본 | 설명 |
|---|---|---|
| `Area` | None | BGM과 HUD 이름과 영구 컬러에 영향. 초원, 동굴, 분홍 산맥은 챕터 곡이 나오고 **허브, 최종, None은 메뉴 곡**이다 |
| `Respawn Mode` | Entrance | `Entrance`: 죽으면 이 방의 마지막 입구에서 부활(퍼즐 재시도가 쉬움). `SavePoint`: 마지막 세이브 포인트에서 부활(긴장감을 주고 싶은 구간용). 어느 쪽이든 진행 플래그는 되돌리지 않는다 |
| `Display Name` | 빈 값 | HUD와 일시정지 화면에 뜨는 방 이름. 비우면 지역 이름 |
| `Allow Gravity Flip` | 켬 | 거꾸로 발바닥(Q)을 이 방에서 쓸 수 있는지. **퍼즐 방은 끈다.** 허브도 끈다(위로 떨어져 꼭대기 바닥을 우회할 수 있어서) |
| `Allow Color Bloom` | 켬 | 색 번짐(F)을 이 방에서 쓸 수 있는지 |
| `Restored Jump Bonus` | 끔 | 색이 돌아왔을 때 점프력 ×1.3. 옛 구멍 퍼즐을 복제한 방만 켠다 |
| `Guard Room Bounds` | 켬 | 카메라 경계에서 3칸 넘게 벗어나 2초 넘게 있으면 입구에서 부활 |

### 1-3. 좌표와 타일

- **타일맵 오프셋을 먼저 확인한다.** 튜토리얼(`Meadow_Start`, `Meadow_Start 2`)은 `WallTilemap`의 위치가 (-4, -2)라서 **타일 칸 (x, y)가 월드 (x-4, y-2)** 다. 새로 만든 방(`Meadow_C00`, 동굴 방들)은 `RootGrid`와 타일맵 위치를 모두 (0, 0)으로 맞춰서 칸 좌표가 곧 월드 좌표다. Template에서 새 방을 만들 때는 이쪽(0, 0)을 권한다(Template의 `RootGrid`는 (5.84, 1.47)이니 0으로 바꾼다).
- 타일은 `Window > 2D > Tile Palette`로 칠한다. 프로젝트의 팔레트: `Assets/02_Resources/Tilemap/RetroPalette.prefab`(동굴풍, 룰 타일 `RetroCave_rules_0`), `Assets/02_Resources/texture/Platformer Tileset - Pixelart Grasslands/Tile Palette/Platformer Palette.prefab`(초원).
- 스크립트로 칠한 타일맵은 콜라이더가 안 생길 수 있다. 팔레트로 칠하면 보통 문제없다. 문제가 생기면 `TilemapCollider2D`를 껐다 켜고 씬을 저장한다.
- **지형 단차는 1칸 이하**로 만든다(일반 점프 최대 높이가 약 1.37칸이다). 2칸 단차는 중간에 1칸 계단이나 발판이 있어야 오른다.
- 배치 기준 높이: 문은 바닥 윗면 + 1.5, 표지판과 세이브 포인트는 바닥 윗면 + 0.45~0.5, 숲 장식(`Forest*`)은 피벗이 바닥 중앙이라 **바닥 윗면 y에 그대로** 놓는다.

### 1-4. 레이어와 태그

| 레이어 | 쓰는 곳 |
|---|---|
| `Ground` | 벽과 바닥(`WallTilemap`), 밟을 수 있는 발판. 코기가 서는 모든 것 |
| `Interactable` | **E로 상호작용하는 것 전부**(문, 조사 오브젝트, NPC, 스위치, 세이브 포인트, 틈) |
| `Pushable` | 상자(Cube), 움직이는 블록 |
| `Platform` | 아래로 내려갈 수 있는 일방향 발판(`platform1~7`) |
| `Player`, `Foot`, `Mirror`, `Portal`, `Fireball`, `CubeWallDetect` | 플레이어와 옛 퍼즐 장치가 쓴다. 건드리지 않는다 |

태그: `Player`(플레이어), `PlayerStart`(시작 지점), `Cube`(상자), `Switch`(스위치), `Mirror`, `Portal`.

**E로 상호작용하는 오브젝트의 공통 조건: `Interactable` 레이어 + 트리거 `Collider2D`.** 컴포넌트를 처음 붙일 때(Reset) 자동으로 맞춰 주고, 프리팹으로 놓으면 이미 맞아 있다. 코기가 E를 누르면 **반경 안에서 가장 가까운 대상 하나**만 반응한다. 상호작용 오브젝트끼리 너무 가깝게 놓으면 원하는 쪽이 아니라 가까운 쪽이 반응한다.

### 1-5. 문과 방 이동

방 이동은 `RoomExit`(나가는 쪽)와 `RoomEntrance`(도착하는 쪽)의 한 쌍이다. **씬 이동은 항상 이 둘로 한다.**

| 프리팹 (`Prefabs/Doors/ClearDoor/`) | 용도 |
|---|---|
| **`OpenDoor`** | 항상 열려 있는 방 연결문. E로 이동 |
| **`GatedDoor`** | 조건(플래그)이 맞아야 열리는 문. 닫혀 있으면 닫힌 그림, E를 누르면 문이 흔들리고 대화창이 뜬다. 조건이 맞는 순간 열린 그림으로 바뀐다 |

**A방의 문으로 B방에 가는 문 한 쌍 만들기:**

1. A방에 `OpenDoor`를 놓는다(바닥 윗면 + 1.5). `RoomExit`의 **`Target Scene` = `B`**.
2. B방에 **도착 지점**이 있어야 한다. 도착 입구의 `Entrance Id`는 **`from_A`** 다(규칙: `from_{출발한 씬 이름}`). B방에 문을 놓았다면 그 문의 자식 `Entrance`가 도착 지점이므로 `Entrance Id`만 `from_A`로 적는다. 문이 아닌 곳에 도착시키려면 `RoomEntrance`를 따로 놓는다.
3. 같은 방으로 가는 출구가 둘 이상일 때만 `RoomExit`의 `Target Entrance Id`를 직접 적는다. 비워 두면 `from_{이 방 이름}`을 찾는다.
4. 돌아오는 길도 같은 방식으로 B방의 문(`Target Scene = A`)과 A방의 `from_B` 입구를 만든다. **왕복이 되려면 문 한 쌍이 아니라 두 쌍이다.**

`GatedDoor`는 같은 설정에 더해: `RoomExit`의 **`Required Flag Id`**(플래그 선택 목록에서 고른다. 예: `area_meadow_restored`, `ability_gravity_flip`)와 **`Locked Message`**. 닫혔을 때 대화창 문구는 같은 오브젝트의 `InteractionDialogue`의 `Blocked Lines`가 있으면 그것이 먼저, 없으면 `Locked Message`, 그것도 비면 "굳게 닫혀 있다."가 뜬다.

**화면 가장자리 통로**(닿으면 바로 이동): 프리팹은 없다. 빈 오브젝트에 트리거 `BoxCollider2D`와 `RoomExit`을 붙이고 `Type = EdgeTrigger`, `Fade Duration` 0.2~0.3으로 둔다. 이때는 E가 아니라 닿으면 이동하므로 `Interactable` 레이어에 두지 않아도 된다.

### 1-6. 세이브 포인트와 체크포인트

| 프리팹 | 용도 |
|---|---|
| **`World/SavePoint/RoomSavePoint`** | E를 누르면 디스크에 저장. 이어하기와 사망 부활 지점이 된다. **`Entrance Id`를 방 안에서 유일하게** 적는다(예: `save_meadow_c01_a`). 입구의 한 종류라서 같은 방식으로 처리된다 |
| `RoomSavePoint`에 **`RoomCheckpoint`** 컴포넌트를 더하면 | 닿기만 해도 이 방의 "마지막 입구"가 그 자리로 바뀌어, 죽으면 방 처음이 아니라 여기서 시작한다. **저장은 안 된다**(저장은 E). 긴 방의 중간 지점에 쓴다 |

세이브 포인트는 **플레이 중 상태가 아니라 진행 플래그와 능력만** 저장한다. 방 상태(상자 위치, 스위치)는 저장하지 않고 방에 들어올 때마다 초기화된다.

### 1-7. 다 만들고 나서 검사

| 메뉴 | 무엇을 보는가 |
|---|---|
| `Tools/Corgi/Validate Current Room` | 열려 있는 방: 문이 가리키는 씬과 입구가 있는지, 입구 ID 중복, 플레이어가 나타날 자리, 빌드 설정, `RoomInfo` 유무 |
| `Tools/Corgi/Validate All Rooms` | World 씬 전체(끝에 플래그 경고도 나온다) |
| `Tools/Corgi/Flags/Report` | 플래그를 누가 켜고 누가 읽는지 표(`flag-report.md`), 오타와 켜는 곳 없는 조건 |

(시험 씬 `Test_*`에서 나오는 기존 오류 4, 경고 9는 알려진 것이다.)

---

## 2. 상호작용으로 대사창 띄우는 법

대화창(`DialogueBox`)은 화면 아래에 뜨고 **E로 즉시 완성, 다음 줄, 닫기** 순서로 넘어간다. 열려 있는 동안 게임이 멈추고 코기는 움직이지 못한다. 코기가 화면 아래쪽에 서 있으면 창이 위로 뜬다. 말하는 사람 이름표(`speaker`)는 선택이다.

### 2-0. 무엇을 쓸까

| 하고 싶은 일 | 쓸 것 | 만드는 법 |
|---|---|---|
| 가까이서 E를 누르면 한 줄(또는 여러 줄) 대사 (물건 조사) | **`ExamineSpot`** 프리팹 | 2-1 |
| NPC가 진행 상황에 따라 다른 말을 한다 (첫 인사, 힌트, 반복) | **`NpcDialogue`** | 2-2 |
| 걸어가면 자동으로 말풍선(안내문)이 뜬다 | **`Sign`** 프리팹 | 2-3 |
| 못 여는 문, 못 누르는 스위치에 E를 누르면 안내 대사 | **`InteractionDialogue`**의 `Blocked Lines` | 2-4 |
| 대사 + 아이템 지급 + 플래그 켜기 + 문 열기 같은 **순서가 있는 사건**, 능력 획득 연출 | **`StoryEvent`** + 단계 | 2-5 |
| 닿으면 그냥 줍는다(재료, 능력) | `KeyItemPickup`, `FlagPickup`, `AbilityPickup_GravityFlip` | 3-A |

### 2-1. 조사 오브젝트 (`ExamineSpot`)

튜토리얼의 항아리, 돌무더기, 상자가 이 방식이다. **그림과 조사 칸을 따로 만든다.**

1. `Assets/04_Prefabs/Prefabs/World/ExamineSpot/ExamineSpot`을 씬에 놓는다(레이어 `Interactable`, 트리거 콜라이더가 이미 있다).
2. 코기가 닿을 위치와 높이에 놓고, `BoxCollider2D`의 크기로 반응 범위를 정한다(씬 뷰에서 하늘색 상자로 보인다).
3. `InteractionDialogue` 컴포넌트의 **`Lines`** 에 대사를 적는다. 줄이 여러 개면 E로 한 줄씩 넘어간다. 비워 두면 "여기엔 아무것도 없다."가 뜬다.
4. 눈에 보이는 그림은 **별도의 `SpriteRenderer` 오브젝트**로 둔다(튜토리얼은 `Prop_Rubble` + `Examine_Rubble`처럼 그림과 조사 칸을 한 쌍으로 만들었다).

예시 씬: `Test_Dialogue`(조사 오브젝트 7가지), `Meadow_Start`, `Meadow_Start 2`(`TutorialRoom` 아래 `Examine_*`).

### 2-2. NPC 대화 (`NpcDialogue`)

**프리팹이 없다.** 직접 만든다.

1. 빈 오브젝트를 만들고 `BoxCollider2D`를 붙인 뒤 **`NpcDialogue`** 컴포넌트를 붙인다(Reset이 트리거와 `Interactable` 레이어를 맞춰 준다).
2. 그림은 **자식 `SpriteRenderer`** 로 둔다(비워 두면 자식에서 찾는다. 통통 튀는 것은 그림만이고 콜라이더는 안 움직인다).
3. `Speaker Name`(이름표)과 **`Stages`** 를 채운다. **위에서부터 조건을 보고 처음 맞는 묶음**이 나온다.
   - `Requires Flags`: 전부 켜져 있어야 이 묶음을 쓴다. `Forbids Flags`: 하나라도 켜져 있으면 쓰지 않는다.
   - `Lines`: E로 넘기는 대사. `Set Flag After`: 대화창이 닫힌 뒤 켤 플래그.
4. 흔한 패턴(허브 주민): ① 첫 인사 묶음(`Forbids = npc_x_greeted`, `Set Flag After = npc_x_greeted`) ② 힌트 묶음(`Requires = npc_x_greeted`, `Forbids = npc_x_hint_given`, `Set Flag After = npc_x_hint_given`) ③ 반복 묶음(조건 없음). **앞 묶음이 켜는 플래그를 다음 묶음의 조건으로 쓴다.** 새 플래그는 `FlagIds`에 const로 추가한다(2-6).
5. NPC가 **특정 시점부터 나타나게** 하려면 `FlagGate`로 오브젝트를 켜고 끈다(예: 챕터 클리어 뒤에 주민이 서 있게). 허브의 `Residents`가 예시다.

예시 씬: `Hub_Village`(주민 3명과 불의 지기), `Cave_C03`(갇힌 이, 빗장).

### 2-3. 표지판 (`Sign`)

`Prefabs/World/Sign/Sign`. **E를 누르지 않아도** 코기가 표지판 칸에 들어가면 말풍선이 서서히 뜨고, 벗어나면 사라진다. 글이 길면 페이지로 나뉘어 **E로 넘긴다**(한 페이지 최대 60자, 줄 안에 `[p]`를 넣으면 거기서 다음 페이지).

- 텍스트는 `Sign/SignCanvas/Image/Text (TMP)`의 텍스트를 고친다(처음 값은 "공백").
- 반응 범위는 `SignSprite`의 `BoxCollider2D`(기본 0.77 × 1.01)다. 넓히려면 이 크기를 키운다.
- 표지판은 **짧은 힌트나 조작 안내**에 쓴다. 이야기 대사는 대화창(2-1, 2-2)이 맞다.

### 2-4. 막힌 문, 막힌 구멍의 안내 대사

못 여는 문과 아직 못 누르는 스위치에 E를 누르면 대화창이 뜬다.

- **문**: `GatedDoor`의 `Required Flag Id`가 안 맞을 때. 문구는 `InteractionDialogue.Blocked Lines` > `RoomExit.Locked Message` > 기본 문구("굳게 닫혀 있다.") 순서다. 여러 줄이 필요하면 문 오브젝트에 `InteractionDialogue`를 더하고 `Blocked Lines`를 적는다.
- **구멍**(`SwitchLogic`): `Required Flag Id`(예: `companion_slime_joined`)가 안 맞을 때 "아직 아무 일도 일어나지 않는다."가 뜬다. 다른 문구를 쓰려면 같은 방식으로 `InteractionDialogue`를 더한다.
- 새로 "막힐 수 있는" 대상을 만든다면 `IInteractionGate`를 구현하고 오브젝트에 `InteractionDialogue`를 붙이면 된다(대화창 호출 코드를 따로 안 짜도 된다).

### 2-5. 순서가 있는 사건 (`StoryEvent`)

"대사 → 플래그 켜기 → 능력 지급 → 안내 문구"처럼 **순서가 있는 일**, 한 번만 일어나는 일, 조건이 맞을 때 시작하는 일은 **전용 스크립트를 새로 짜지 않고 `StoryEvent`로 조립한다.**

**만드는 법:**

1. 빈 오브젝트를 만들고 `BoxCollider2D`(트리거)와 **`StoryEvent`** 를 붙인다.
2. **자식 오브젝트**를 만들고 `Add Component > Corgi/Story/...`에서 단계 컴포넌트를 붙인다. **하이어라키 위에서 아래 순서대로** 실행된다. 단계 오브젝트를 꺼 두면 그 단계는 건너뛴다.
3. `StoryEvent`의 **언제**(`Trigger`), **조건**(`Requires/Forbids Flags`), **몇 번**(`Once`)을 정한다.

```
GetAbilityEvent       ← BoxCollider2D(트리거) + StoryEvent (Trigger=Interact, Once=Persistent)
 ├ Step_Dialogue      ← DialogueStep   (Speaker, Lines)
 ├ Step_Grant         ← GrantAbilityStep (Ability Id, Message, On Granted에 효과음)
 └ Step_Flag          ← SetFlagStep    (Flag Id)
```

**트리거**:

| `Trigger` | 언제 시작하는가 | 레이어 |
|---|---|---|
| `Interact` | 코기가 가까이서 E | **`Interactable`** (그리고 트리거 콜라이더) |
| `Enter` | 코기가 트리거 콜라이더에 들어오면 | `Default` (Interactable에 두면 E 탐색이 가까운 다른 대상을 가린다. 플레이 시작 때 경고가 뜬다) |
| `FlagOn` | 조건이 "안 맞다가 맞게 되는" 순간. 방에 들어올 때 이미 맞아도 한 번 | `Default` |
| `RoomStart` | 방이 시작될 때(플레이어가 생성되기를 기다린 뒤) | `Default` |
| `Manual` | 코드나 `UnityEvent`가 `Play()`를 부를 때만 | `Default` |

**단계**(`Corgi/Story/`):

| 단계 | 하는 일 |
|---|---|
| `DialogueStep` | 대화창을 띄우고 닫힐 때까지 기다린다. `Speaker`(이름표), `Lines` |
| `ToastStep` | 화면 위에 잠깐 뜨는 문구. 기본은 띄우고 바로 다음 단계로 간다 |
| `SetFlagStep` | 진행 플래그를 켠다(이미 켜져 있으면 아무 일도 없다) |
| `GrantAbilityStep` | 능력을 준다. 처음 얻을 때만 안내 문구와 짧은 멈춤이 나오고, `On Granted`에 효과음, 반짝임 등을 연결한다 |
| `WaitStep` | 정해진 초만큼 기다린다 |
| `ActivateStep` | 오브젝트를 켜거나 끈다(문 열기, 장애물 치우기, NPC 등장) |
| `UnityEventStep` | 인스펙터에서 연결한 메서드를 부른다(전용 단계를 만들 만큼은 아닌 일) |

**`Once`**: `None`은 조건이 맞을 때마다 실행하고, `Persistent`는 **끝까지 실행했을 때만** 영구 기록(저장 포함)해서 다시 실행하지 않는다. 도중에 끊기면(방 이동, 오브젝트 꺼짐) 다음에 처음부터 다시 하므로 **단계 안의 플래그 켜기는 여러 번 실행돼도 안전**해야 한다. **씬 이름을 바꾸면 이 기록이 풀린다.**

`StoryEvent`가 알아서 해 주는 것: 시퀀스 동안 코기 이동 잠금(끝나거나 오브젝트가 꺼지거나 방을 떠나도 풀림), 같은 이벤트의 이중 시작 방지, 한 단계에서 예외가 나도 다음 단계로 진행, 대화창이 안 열려도 멈추지 않기. **이동 잠금이나 대화창 코드를 이벤트마다 새로 짜지 않는다.**

> 기존 `SlimeMeeting`, `RiftPlug`, `AbilityPickup`, `NpcDialogue`는 이 틀로 옮기지 않고 그대로 둔다. 새 이벤트(동굴 능력 획득, 챕터 3 연출 등)부터 `StoryEvent`를 쓴다.

예시 씬: `Test_StoryEvent`(S1 E로 시작 / S2 조건 / S3 지나가면 능력과 한 번만 / S4 플래그가 켜지면 / S5 3초 대기 / S6 예외 단계 / S7 방 시작).

### 2-6. 플래그(진행 상태)를 다루는 규칙

- **진행 상태는 `GameFlags` 하나**로 관리한다. ID는 `{분류}_{대상}_{상태}`(예: `door_cave_shortcut_open`, `npc_bear_greeted`, `area_meadow_restored`).
- **문자열을 인스펙터에 직접 타이핑하지 않는다.** 플래그 입력칸 오른쪽의 목록 버튼에서 `FlagIds`, `AbilityIds` 상수를 고른다(목록에 없는 값은 노란 경고가 뜬다).
- **새 플래그**는 `Assets/01_Scripts/Core/FlagIds.cs`에 `public const string`으로 먼저 추가한다. 그러면 목록과 보고서에 자동으로 따라온다.
- **영구**: 키 아이템, 능력, 보상 문, 지름길 문, 퍼즐 방 "해결됨". **방에 다시 들어오면 초기화**: 퍼즐 방의 상자 위치, 스위치 상태, 퍼즐용 `DoorKey`.
- 플래그를 쓴 뒤 `Tools/Corgi/Flags/Report`로 켜는 곳과 읽는 곳을 확인한다.

---

## 3. 프리팹 카탈로그

경로는 모두 `Assets/04_Prefabs/Prefabs/` 아래다.

### 3-A. 탐험형에서 새로 만든 것

| 프리팹 | 용도와 쓰는 법 |
|---|---|
| `Doors/ClearDoor/OpenDoor`, `GatedDoor` | 방 연결문(1-5) |
| `World/SavePoint/RoomSavePoint` | 세이브 포인트(1-6) |
| `World/ExamineSpot/ExamineSpot` | 조사 오브젝트(2-1) |
| `World/Sign/Sign` | 표지판(2-3). 옛 프리팹이지만 탐험형에서도 그대로 쓴다 |
| `Abilities/Ability/AbilityPickup_GravityFlip` | 능력 획득 오브젝트. 닿으면 능력을 주고 영구히 사라진다(`PersistentId`). `Ability Id`를 고른다. **씬 이름을 정한 뒤에 쓴다**(바꾸면 먹은 기록이 풀린다) |
| `World/Rift/RiftPlug` | **챕터 끝 심상의 틈**. 대사 → 슬라임이 날아가 막음 → 색 파동 → 지역 플래그 켜짐. `Restored Flag Id`를 지역에 맞게 바꾼다(초원 `area_meadow_restored`, 동굴 `area_cave_restored`). 슬라임 합류 전에는 막혀 있다. 2 × 4칸 크기, 챕터 끝 방에 하나 |
| `Characters/PlayerStart` | 플레이어 시작 지점(태그 `PlayerStart`) |
| `World/Torch/Torch` | 횃불(`Light2D`). 어두운 방에서 밝힌다 |
| `World/Decor/Forest*` (5개) | 배경 장식: `ForestAncientTree`(고목), `ForestSmallTree`, `ForestStump`, `ForestLeafPile_A/B`. **바닥 윗면 y에 그대로** 놓는다(피벗이 바닥 중앙). 충돌 없음, 뒤에 그려진다, 조명을 받는다. **초원 전용 색**(초록)이라 동굴에는 맞지 않는다 |
| `World/Backgrounds/*` | 방 배경. `RetroForestBackground`(초원), `CaveBackground`(동굴, 어둡다), `RetroMountainsBackground`(분홍 산맥), `RetroCloudsBackground`(최종/퍼즐) |

`KeyItemPickup`, `FlagPickup`, `AbilityBlockZone`, `FlagGate`는 **프리팹이 없고 컴포넌트만** 있다. 모두 "빈 오브젝트 + 트리거 `Collider2D` + 컴포넌트"로 만든다.

| 컴포넌트 | 쓰는 법 |
|---|---|
| `KeyItemPickup` | 재료, 열쇠 조각. 닿으면 `Grant Flag`를 켜고 영구히 사라지며 "~을 얻었다" 문구가 뜬다. `Item Name`, `Message` |
| `FlagPickup` | 닿으면 영구히 사라지고 플래그를 켠다(`Grant Flag`, 문구 없음) |
| `AbilityBlockZone` | **트리거 안에서는 능력(중력 반전, 색 번짐)을 못 쓴다.** 능력 없이 풀도록 설계된 퍼즐 방 보호용. 방 전체를 덮으려면 방 크기의 박스 하나. 능력으로 뒤집힌 채 들어오면 중력을 원래대로 돌린다 |
| `FlagGate` | 플래그 여러 개가 **모두** 켜져야 열리는 봉인(가지가 자라는 등). `Required Flag Ids`. 오브젝트를 켜고 끄는 용도로도 쓴다(NPC 등장) |
| `PuzzleRoomLink` | 옛 퍼즐 방의 `ClearDoor`에 붙여 방 연결로 바꾼다(아래 3-B) |

**위험물과 장애물** (`Hazards/`, `Puzzle/`):

| 프리팹 | 쓰는 법과 주의 |
|---|---|
| `Hazards/ElectricWall/ElectricBarrier` | 신형 전기벽. 인스펙터 `Length`(기둥 중심 간 거리)로 길이를 정한다. 세로 벽은 90도 회전. **상자의 가까운 가장자리에서 정확히 끊겨서** 상자로 막으면 뒤가 안전하다. 닿으면 사망. `PowerSwitch`로 켜고 끈다 |
| `Hazards/ElectricWall/ElectricBarrierPath` | 꺾이는 전기벽(ㄱ자, ㅁ자). 점(`Points`)을 씬에서 끌어 옮긴다(0.5칸 단위). 한 구간은 2칸 이상. 구간마다 따로 상자로 막힌다 |
| `Hazards/ElectricWall/PowerSwitch` | E로 켜고 끄는 레버. `Targets`에 전기벽, 톱날 등(`IPowerable`)을 끌어다 놓는다. `Start On`, `Invert Signal`. **불꽃(`VolcanoFlame`)이 닿아도 눌린다** |
| `Hazards/RailSaw/RailSaw_Meadow/_Cave/_Mountain` | 레일 위를 왕복하는 톱날(지역별 그림). `Length`, `Speed`, `End Pause`, `Start Phase`(여러 개를 엇갈리게). 닿으면 사망. **상자가 앞을 막으면 멈춘다.** 톱날 반지름이 0.75라서 바닥에 올리려면 중심을 바닥 윗면 + 0.75에 둔다. `PowerSwitch`로 끌 수 있다 |
| `Hazards/RailSaw/path/RailSawPath_*` | 꺾이는 경로 톱날(ㅁ자 예시). 닫힌 경로(ㅁ자)는 **건널 수 있는 틈이 생기는 경우가 있어서** 막는 용도로 쓰지 않는다. 짧은 직선 레일을 촘촘히 놓는 편이 확실하다 |
| `Puzzle/CrumblingFloor/CrumblingFloor` | 올라서면 `Crumble Delay`(기본 0.5초) 뒤 무너지는 발판. `Width`(칸 수, 기본 3)를 정한다. **홀수 폭은 칸 중심(x.5), 짝수 폭은 칸 경계**에 놓고 윗면이 옆 바닥과 같은 높이가 되게 y를 맞춘다. 아래에 바닥이 없으면 `RoomBoundsGuard`가 약 2초 뒤 부활시킨다(즉사 함정은 `KillTilemap`). 달려서 건너는 3칸은 0.7초 이상이면 건너 버린다 |

**색 번짐에 반응하는 사물** (`Puzzle/ColorProps/`): 모두 **번짐이 닿았는지를 위치로 판단**한다(사물의 중심 위치 하나만 본다. 긴 다리는 여러 개로 나눈다).

| 프리팹 | 번짐이 닿으면 |
|---|---|
| `ColorPlatform` | 평소엔 흐릿하고 지나갈 수 있다. 닿으면 또렷해지고 밟을 수 있다 |
| `GrayWall` | 평소엔 단단한 벽. 닿으면 사라진다 |
| `ColorCrystal` | 0.4초 이상 받으면 켜져서 `Targets`에 신호를 보낸다. `Latch`(방을 나갈 때까지 유지), `Hold`(번짐이 닿아 있는 동안만), `Invert Signal`(켜지면 꺼짐) |
| `PoweredGate` | 수정이 켜면 열리는 문(0.6초). 아래에 코기가 있으면 닫기를 멈춘다. **`Start Powered`를 끈다** |
| `PoweredMover` | 수정이 켠 동안 왕복하는 이동 발판(위에 탄 코기, 상자를 같이 옮긴다). **`Start Powered`를 끈다** |
| `ColorBouncePad` | 피어난 꽃. **위에 점프로 올라서면** 튕긴다(옆으로 들이받으면 막힌다). 약 3.3칸 높이 |
| `ColorLamp` | 서서히 켜지고 꺼지는 조명 |

수정이 켜지면 꺼져야 하는 대상(전기벽 등)은 수정의 `Invert Signal`을 켠다. 전기벽을 끄고 지나가는 구간은 수정이 번짐 반경 안에 있어야 하니 수정을 벽 가까이 둔다. **위험물(전기벽, 쿵쿵이, 불꽃)은 색과 무관하게 항상 작동한다.**

### 3-B. 기존(레거시) 프리팹

원래 `Last/` 맵(스테이지 선택 방식)을 위해 만든 것이다. **탐험형 방에서도 쓸 수 있지만**, 옛 규칙이 남아 있는 것은 표시했다. 옛 맵 씬(`Last/`)은 원본이라 고치지 않고 복제해서 쓴다.

| 프리팹 | 쓰는 법과 주의 |
|---|---|
| `Puzzle/platform/platform1~7` | **일방향 발판**(`Platform` 레이어). 이름의 숫자가 폭(칸)이다. 위에서 착지하고 아래에서는 통과하며, **S로 내려간다**. 시작할 때 콜라이더가 루트 위로 올라가서 `platform3`은 **윗면 = 루트 y + 0.23, 가로 = 루트 x − 0.5 ~ x + 2.5**다(다른 폭은 놓고 확인한다). 윗면이 정수가 되게 루트 y를 (윗면 − 0.23)에 둔다. 한 칸씩 위로, 가로로 1칸 겹치게 놓으면 점프로 오를 수 있다 |
| `Puzzle/Cube/inverseOnCube`, `InverseOffcube` | **밀 수 있는 상자**(`Cube` 태그, `Pushable` 레이어). `On`은 중력 반전의 영향을 받고, `Off`는 반전 중에도 안 뒤집힌다(`Ignore Inverse Gravity`). **상자는 평소에 X축이 고정**이고, 구멍(Floating)이 켜져 있거나 **(탐험형 방에서) 색 번짐 반경 안**일 때만 밀 수 있다 |
| `Puzzle/Switch/InverseSwitch`, `Inverted Inverse Switch` | **중력 방향 스위치**. 현재 중력 방향에서 누를 수 있는 쪽이 밝게 보인다. `Inverted`는 천장 쪽용 |
| `Puzzle/Switch/FloatingSwitch` | **구멍(Floating)**. 켜면 제한시간(`Floating Duration`) 동안 상자를 밀 수 있고 색이 돌아온다. **이 프리팹은 40초이고 `Last/` 맵 20개 이상이 쓰므로 값을 바꾸지 않는다.** 퍼즐 방(옛 맵 복제)에서 쓰고, 이때 **`Required Flag Id`에 `companion_slime_joined`** 를 넣어 합류 전에는 눌리지 않게 한다. **챕터 끝의 틈은 `RiftPlug`** 이고 구멍을 능력 발동 조건으로 쓰지 않는다 |
| `Puzzle/Switch/Legacy/Inverted Floating Switch` | 20초짜리 옛 구멍 |
| `Puzzle/Belt/Belt` | **컨베이어**(3 × 1칸). 위에 있는 코기와 상자를 옮기고 여러 개를 이어 붙인다(이음새 보정이 있다). 윗면과 아랫면의 방향이 반대다. 방향을 바꿀 때는 회전이나 스케일을 바꾸고 **플레이로 확인한다** |
| `Puzzle/MovingBlock/MovingBlockSet` | 가운데 블록(3칸)이 `StartPoint` ~ `EndPoint` 사이를 **계속 왕복**한다(`Speed`). 두 점 자식 오브젝트를 옮겨 구간을 정한다. 스위치로 켜고 끌 수는 없다(그게 필요하면 신형 `PoweredMover`). 스크립트 `MovingBlock.cs`는 UTF-8이 아니라 다시 저장하지 않는다 |
| `Puzzle/Teleport/이걸사용/PortalGroup` | **포탈 쌍**(파랑 ↔ 주황이 서로 `Linked Portal`). 한쪽에 들어가면 다른 쪽에서 나온다. 쌍을 이루는 프리팹이라 둘을 따로 쓰지 않는다 |
| `Hazards/PowerSupply/Lazer/이걸 사용/LaserGroup` | **레이저와 바닥 스위치**. 스위치를 밟으면 레이저가 켜지고 발을 떼면 `Off Delay` 뒤에 꺼진다. 거울에 최대 5번 반사한다. 레이저가 중력 스위치와 구멍을 켠다 |
| `Hazards/PowerSupply/Mirror/MirrorGroup` | **거울과 바닥 버튼**. 버튼(`MirrorFloorButton`)을 밟으면 `Target Mirror`가 회전한다 |
| `Hazards/GravityCrusher/Crusher` | **쿵쿵이**. 코기를 감지하면 중력 방향(반전이면 위)으로 내리찍는다. `Smash Speed` 20, `Return Speed` 3. 닿으면 사망 |
| `Hazards/Rock/RockSpawner`, `Rock` | **굴러오는 바위**. 스포너의 트리거에 들어가면 가동해서 `Spawn Interval`(3초)마다 `Roll Speed`(8)로 바위를 굴린다. `Roll To Right`로 방향 |
| `Hazards/FireBall/VolcanoFlame` | **벽을 따라 도는 불꽃**(`Speed` 5, `Move Clockwise`). 닿으면 사망. **`InverseSwitch`와 `PowerSwitch`를 눌러 준다**(구멍은 안 누른다) |
| `Hazards/ElectricWall/ElectricWall` | 구형 전기벽(칸 단위 조각). 새 방은 `ElectricBarrier`를 쓴다 |
| `Doors/ClearDoor/ClearDoor`, `Doors/Key/DoorKey` | **열쇠 3개를 모으면 열리는 옛 클리어 문.** 문은 씬의 `DoorKey` 개수를 세고, 열쇠가 하나도 없으면 연출 없이 처음부터 열려 있다. **탐험형에서는 `nextSceneName`(일방통행)을 쓰지 않는다.** 대신 `ClearDoor`와 같은 오브젝트에 **`PuzzleRoomLink`** 를 붙이고 돌아갈 방(`Return Scene`)을 정한다. 열린 문에 들어가면 `puzzle_{씬 이름}_solved`가 켜지고 돌아간다. 이미 푼 방은 문이 처음부터 열려 있다 |
| `Doors/ClearDoor/CaveDoor` | 엔딩 연출 전용 문(`EndingSceneDoor`) |
| `World/SavePoint/SavePoint` | 구형 세이브 포인트(`Middle` 씬 방식). **새 방은 `RoomSavePoint`를 쓴다** |
| `Characters/NPC/SlimeGuideNPC`, `Guide` | 구형 안내 슬라임과 안내 글. **탐험형에서는 쓰지 않는다**(이 세계에서 슬라임은 동료라 대사가 겹친다. 퍼즐 방으로 변환할 때 지운다) |
| `World/MineralLight/Mineral` | 광물 조명(비주얼 스크립팅). 동굴 분위기용 |

**옛 퍼즐 방(`Last/` 맵)을 탐험형 가지로 변환하는 절차** (`Meadow_P01`이 예시, 실제 순서는 `progress.md` 3-28장):

1. 씬을 `World/{지역}/`로 **복제**(원본은 그대로). 설계서의 "새 방 ↔ 원본 맵" 표에 기록한다.
2. 안내 슬라임(`NPCGuideLogic`)을 지운다. 이야기가 맞는 표지판(힌트)은 남긴다. 안내판의 옛 조작 안내(예: Y 키 리셋)는 **R**로 고친다.
3. `RoomInfo`: 지역, 방 이름, **점프 보너스 켬**(옛 구멍 퍼즐은 ×1.3 전제), **중력 반전과 번짐은 끔**.
4. 시작 지점 쪽에 `OpenDoor`(갈림길로 돌아가는 문)를 둔다.
5. `ClearDoor`에 `PuzzleRoomLink`를 붙인다.
6. 구멍(Floating)의 `Required Flag Id`에 `companion_slime_joined`를 넣는다.
7. 빌드 설정에 등록하고 `Validate Current Room`을 돌린다.

---

## 4. 설계할 때 쓰는 수치

| 항목 | 값 |
|---|---|
| 일반 점프 최대 높이 | 약 1.37칸. **지형 단차는 1칸 이하** |
| 걷는 속도 | 초당 약 5칸(3칸 폭을 멈추지 않고 건너면 약 0.65초) |
| 화면 크기 | 카메라 크기 7 → 세로 14칸, 가로 약 25칸(16:9) |
| 색 번짐 | 반경 4.5칸, 퍼지는 데 0.35초, 게이지 3.5초분(다하면 저절로 꺼짐), 꺼진 0.35초 뒤부터 6초에 걸쳐 충전, 다시 켜려면 25% 이상 |
| 색 수정 | 번짐을 0.4초 받아야 켜진다. 반경 가장자리에 두면 코기가 가까이 서 있어야 한다 |
| 꽃 점프대 | 정점이 발판 윗면보다 약 3.3칸 위(일반 점프로는 못 닿는 높이를 만들 수 있다) |
| 거꾸로 발바닥(Q) | 중력을 뒤집는다. **뒤집은 뒤 착지해야 다시 쓴다.** 스위치가 방향을 잠그고 있으면 거부된다 |
| 균열 바닥 | 올라선 뒤 0.5초 뒤 무너진다(달리는 코기도 3칸이면 떨어진다) |
| 구멍(Floating) | `FloatingSwitch` 40초, 그 밖의 구멍 프리팹 20초 |

조작: **E** 상호작용(가장 가까운 대상 하나), **S** 일방향 발판에서 내려가기, **Q** 거꾸로 발바닥, **F** 색 번짐(키는 임시), **R** 방 재시작, **Esc** 일시정지.

---

## 5. 예시 씬 (복사해서 쓰기)

**시험 씬** (`World/_Test/`): 기능 하나를 확인하려고 만든 작은 방이다. 설정을 따라 하려면 이 방의 오브젝트를 복사해 붙인다.

| 씬 | 볼 수 있는 것 |
|---|---|
| `Test_Dialogue` | 조사 오브젝트, 막힌 문 2종, 막힌 구멍 2종, 높은 발판 위 조사(창 위치) |
| `Test_StoryEvent` | `StoryEvent`의 트리거 5종, 조건, 영구, 능력 지급 |
| `Test_Abilities` | 능력 획득, 조건부 문, 봉인 구역 |
| `Test_ColorBloom`, `Test_ColorRestored`, `Test_ColorProps` | 색 번짐과 `ColorPlatform`, `GrayWall`, 수정, 문, 이동 발판, 점프대, 조명 |
| `Test_ElectricBarrier`, `Test_RailSaw`, `Test_PathHazards` | 신형 전기벽, 톱날, 꺾이는 경로 |
| `Test_CrumblingFloor` | 균열 바닥 |
| `Test_SlimeCompanion` | 슬라임 동료, 구멍 |
| `Test_RoomA`, `Test_RoomB` | 방 이동 |

시험 씬에는 **`ExplorationDebugTools`** 오브젝트가 있어서, 튜토리얼처럼 슬라임이나 능력이 없는 방에서도 키로 상태를 바꿀 수 있다: **F6** 슬라임 합류 토글, **F7** 거꾸로 발바닥 토글, **F3** 초원 클리어 플래그 토글, **F5** 저장, **F9** 불러오기, **F8** 초기화. 내 방을 시험하려면 이 오브젝트를 복사해 넣는다(출시 전에는 뺀다).

**실제 방** (구성을 보고 따라 할 만한 것):

| 씬 | 볼 수 있는 것 |
|---|---|
| `Meadow_Start`, `Meadow_Start 2` | 튜토리얼 방(`TutorialRoom` 아래에 `RoomInfo`, 문, 조사 오브젝트, 세이브 포인트, 위험물). 능력으로 올라가는 숨겨진 방 |
| `Hub_Village` | 층 구조, 일방향 발판 오르기, `FlagGate` 봉인, `NpcDialogue` 주민, 슬라임 합류 연출 |
| `Meadow_C00` | **새 방의 기준**(RootGrid 0 오프셋, 장식, 갈림길 문 2개, 세이브 포인트) |
| `Meadow_C01` | 긴 방(체크포인트 8곳, 톱날 지대, 색 번짐 퍼즐 7구간) |
| `Meadow_Ability` | 능력 획득 방, 천장 출구 |
| `Meadow_Rift` | 챕터 끝 틈(`RiftPlug`), 영구 컬러, 지름길 문 |
| `Meadow_P01` | 옛 퍼즐 맵을 변환한 방(`PuzzleRoomLink`) |
| `Cave_C01` ~ `Cave_Rift` | 동굴 틀(재료 3개 → 오두막 → 갇힌 이 → 능력 방 → 틈). `SLOT_*` 빈 오브젝트가 채울 자리 |

---

## 6. 자주 하는 실수

1. **`RoomInfo`를 안 넣었다** → 능력(Q)과 색 번짐(F)이 안 나가고 "이곳에서는 쓸 수 없다"가 뜬다. 방 이름과 BGM도 옛 규칙을 따른다.
2. **E를 눌러도 반응이 없다** → `Interactable` 레이어인지, 콜라이더가 트리거인지, 다른 상호작용 오브젝트가 더 가까이 있지 않은지 본다.
3. **`StoryEvent`가 E 대신 다른 대상을 가린다** → `Interact`가 아닌 트리거는 `Interactable`에 두지 않는다.
4. **문으로 갔는데 엉뚱한 곳에 나타난다** → 도착 방에 `from_{출발 씬 이름}` 입구가 없다(`PlayerStart`로 대체된다). `Validate Current Room`이 잡는다.
5. **씬 이름을 바꿨다** → 1-1의 목록이 같이 깨진다. 이름을 정한 뒤에 아이템과 이벤트(`Once = Persistent`)를 놓는다.
6. **숨겨진 방이 카메라 경계 밖이다** → `RoomBoundsGuard`가 2초 뒤 부활시킨다. 경계를 키우거나 숨겨진 방을 경계 안으로 옮긴다.
7. **일시정지가 안 뜬다** → 맵을 고치다가 `Canvas`(PauseCanvas)를 꺼 두고 안 켰다. 커밋 전에 켠다.
8. **타일 좌표와 월드 좌표가 어긋난다** → `WallTilemap`의 오프셋 (-4, -2)(튜토리얼) 확인(1-3).
9. **방 이름이 길어서 잘린다** → HUD 이름 칸은 왼쪽 정렬로 고쳐서 긴 이름도 보이지만, 가능하면 짧게 쓴다.
10. **숲 장식이 배경에 가려진다** → 배경 프리팹의 메시 정렬 순서가 0이다. 장식을 음수 정렬 순서로 두면 가려지므로 배경(4겹)의 `MeshRenderer` 정렬 순서를 −10으로 바꾼다. 숲과 산맥 배경에는 "referenced script is missing" 경고가 항상 뜨는데 알려진 것이다.
11. **`ClearDoor`의 `Next Scene Name`(일방통행)으로 방을 이으려 했다** → 새 방에서는 쓰지 않는다. 퍼즐 방의 보상 문은 `PuzzleRoomLink`, 일반 이동은 `OpenDoor`/`GatedDoor`를 쓴다.
12. **구멍을 능력 발동 조건으로 썼다** → 구멍은 옛 퍼즐 방과 챕터 끝 틈(`RiftPlug`)에만 쓴다. 새 맵의 능력은 번짐과 중력 반전으로 푼다.
13. **플레이한 뒤 커밋할 때** → 플레이하면 `InnerWorldColorRestore.mat`(`_BloomRadius`, `_BloomRing`, `_SpotRadius`)과 `ProjectSettings/TimeManager.asset`이 바뀌어 있을 수 있다. `git status`로 보고 내 작업이 아니면 되돌린다(`_Bloom*`, `_Spot*`는 0으로).
14. **여러 방을 만든 뒤** → `Validate All Rooms`와 `Flags/Report`를 한 번 돌려서 문, 입구, 플래그 오타를 확인한다.
