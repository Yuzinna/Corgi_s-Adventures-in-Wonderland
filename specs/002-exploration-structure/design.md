# 설계 문서: 탐험형 구조 전환

**Status**: Draft
**Created**: 2026-11-12
**레퍼런스**: 동굴이야기(Cave Story)

---

## 1. 목표

현재는 `스테이지 선택 → 맵 클리어 → 다음 맵`이 반복되는 **선형 스테이지 구조**다.
이것을 **서로 연결된 방들을 자유롭게 오가며 탐험하는 구조**로 바꾼다.

| | 현재 | 목표 |
|---|---|---|
| 맵 이동 | `ClearDoor.nextSceneName`으로 다음 맵으로만 이동 | 방마다 출구가 여러 개, **되돌아갈 수 있음** |
| 진행 조건 | 맵 안의 열쇠를 전부 모으기 | **능력 획득 + 아이템/NPC 퀘스트** |
| 거점 | 없음 (스테이지 선택 UI) | 허브 마을 |
| 세계 상태 | 씬을 나가면 초기화 | 연 문, 얻은 아이템, 대화 진행이 **영구 유지** |
| 세이브 | 마지막 씬 이름 + `Middle` 씬 복제본 | 세이브 포인트에서 **전체 상태를 JSON으로 저장** |
| 메인 메뉴 | 새 게임 / 이어하기 / 스테이지 선택 | 새 게임 / 이어하기 |

**하지 않는 것**: 전투, 무기, 경험치/레벨 시스템. 위협 요소는 기존 함정(바위, 전기벽, 레이저, 킬 타일맵)만 사용한다.

---

## 2. 레퍼런스 분석: 동굴이야기에서 가져올 것

| 동굴이야기 요소 | 가져오는 방식 |
|---|---|
| 방(Room) 단위 맵이 문/가장자리로 연결 | 씬 1개 = 방 1개. `RoomExit` → 다른 씬의 `RoomEntrance` |
| 미미가 마을(허브) | **원더랜드 마을** 허브 씬 신설 |
| 플래그 기반 진행 (TSC 스크립트의 `<FL+`, `<FLJ`) | `GameFlags` 시스템 + 조건부 대사/이벤트 |
| 무기 획득이 새 길을 엶 | **중력 능력** 획득이 새 길을 엶 |
| 열쇠 아이템, NPC 심부름 | 인벤토리 + 키 아이템 + NPC 퀘스트 |
| 세이브 디스크, 텔레포터 | 기존 `SavePointLogic` 확장 + 텔레포터 신설 |
| 지역마다 다른 분위기와 BGM | 기존 챕터 3개의 비주얼과 BGM을 지역으로 승격 |

가져오지 않는 것: 무기 레벨업, 체력/경험치, 보스 전투.

---

## 3. 세계관 연결

기존 스토리를 그대로 살린다.

- 현실의 코기가 슬라임공을 쫓다 땅이 무너져 **내면세계**로 떨어진다. (Synopsis)
- 내면세계는 **색을 잃은 상태**다. (`WorldColorStateManager`의 회색화)
- **심상의 틈**을 막으면 잠시 색이 돌아온다. (Floating Switch)
- 마지막에 현실로 돌아온다. (`EndingReality`)

**탐험 구조에서의 의미 부여**

- **슬라임 동료**: 허브 이전의 튜토리얼 구간은 슬라임 없이 회색 세계로 진행한다. 허브에서 슬라임 공을 만나면 슬라임이 코기 어깨 위에 올라타 동료가 되고(`companion_slime_joined`), 그때부터 슬라임의 힘(**색 번짐**, 5.1장)을 어디서나 쓸 수 있다. 챕터 끝의 심상의 틈에서는 슬라임이 직접 날아가 틈을 막는다. 회색 세계에서도 슬라임은 파란색을 유지한다.
- 각 지역의 최종 목표 = **그 지역의 색을 되찾는 것**.
- 지역을 정화하면 그 지역은 **영구적으로 컬러 상태**가 된다. 플래그로 저장하고, `WorldColorStateManager`가 씬 로드 시 플래그를 보고 회색화 수치를 결정한다.
- 플레이어가 허브에 돌아올 때마다 마을에도 색이 조금씩 돌아오며 진행도가 눈에 보인다.
- 세 지역의 색을 모두 되찾으면 최종 지역(현실로 가는 길)이 열린다.

---

## 4. 핵심 게임 루프

```
허브에서 NPC에게 단서/의뢰를 받음
        ↓
지역으로 나가 방들을 탐험 (통로 방 + 퍼즐 방)
        ↓
퍼즐 방을 풀어 보상 획득 (키 아이템 / 능력 조각 / 지름길)
        ↓
능력 획득 → 예전에 못 가던 길이 열림 (되돌아가기)
        ↓
지역의 심상의 틈을 막음 → 지역 색 복원 → 허브에 변화
        ↓
다음 지역으로
```

---

## 5. 진행 구조: 능력 + 아이템/퀘스트 혼합

**원칙**: *지역 사이의 큰 이동*은 **능력**으로 막고, *지역 안의 세부 진행*은 **아이템/NPC 퀘스트**로 막는다.

### 5.1 능력 (영구 획득)

| ID | 이름(가칭) | 효과 | 획득 위치 | 여는 길 |
|---|---|---|---|---|
| `ability_gravity_flip` | 거꾸로 발바닥 | **반전 표시 위에 서서 E**로 중력 반전(바닥 표시 → 천장, 천장 표시 → 바닥). 표시가 없는 곳에서는 못 쓴다. 착지한 뒤에만 다시 사용 가능(2026-11-28 결정, progress.md 3-46, 3-49장) | 초원 지역 끝 | 동굴 지역 입구(천장 통로) |
| `ability_color_bloom` (슬라임 합류 `companion_slime_joined`로 얻음) | 색 번짐 | **어디서나** 쓰는 슬라임의 힘. 한 번 누르면 켜져서(토글) 코기 주변 반경에 색이 파동처럼 번져 돌아오고, 그 안의 사물이 깨어난다(`ColorRestoredObject`: 색이 닿아야 단단한 발판·다리, 회색일 때만 단단한 벽 `GrayOnly`). 반경 안의 상자는 밀 수 있다. **게이지 소모형**(한 번에 5초)이라 게이지가 다하면 저절로 꺼지고, 다시 누르면 일찍 끈다. 충전은 없고 방마다 켤 수 있는 횟수가 정해져 있다(progress 3-59장). 남은 양은 슬라임 빛 크기로 보인다. 점프력 ×1.3은 주지 않는다(`RoomInfo.restoredJumpBonus`로 방마다 켤 수 있다). 위험물은 색과 무관하게 항상 작동한다. 방(`RoomInfo.allowColorBloom`)과 봉인 구역이 막을 수 있다. 키는 임시로 F. | 허브(첫 방문 때 슬라임을 만남) | 회색 세계의 발판·벽 퍼즐 방 전반 |
| (구멍) 심상의 틈 | — | 능력의 발동 조건이 아니라 **챕터 최종 목표**: 지역의 색이 빠져나가는 틈 앞에서 **슬라임이 직접 날아가 틈을 막는다**. 막는 순간 지역 전체가 파동으로 컬러가 되고 `area_*_restored` 영구 플래그가 켜진다(2차 구현, 시간 제한 없는 새 구멍). 막은 뒤 슬라임은 코기에게 돌아온다(다음 챕터에서도 번짐을 쓴다). 기존 `Last/` 맵의 구멍(Floating Switch 20초) 퍼즐은 그대로 둔다. | 각 지역 마지막 방 | 지역 색 복원, 다음 지역 |

**슬라임의 역할(세 겹)**: ① 동력원: 번짐은 슬라임의 힘이고, 쓰는 동안 슬라임이 빛나며 게이지가 줄수록 빛이 작아지고 처진다(빛 크기 연동은 구현됨, 동작 연출은 아직). ② 챕터의 클라이맥스: 각 챕터 마지막 방은 "그 챕터의 번짐 퍼즐 종합 시험 → 슬라임이 틈을 막는 연출" 구조로 만든다. ③ 성장(미정): 틈을 막을 때마다 번짐 반경과 게이지가 늘어나는 안을 검토 중이다. 슬라임이 구멍에 남고 새 슬라임이 합류하는 변형(구멍에 남는 쪽)은 특별한 장면(예: 마지막 지역)에서만 쓸 수 있는 선택지로 남겨 둔다.

**색 번짐에 반응하는 사물** (모두 `ColorWorld.AmountAt(위치)`로 "그 자리에 색이 닿았는지"를 본다. 위험물은 반응하지 않고 항상 작동한다)

| 사물 | 컴포넌트 | 번짐이 닿으면 | 퍼즐에서의 쓰임 |
|---|---|---|---|
| 색 발판 | `ColorRestoredObject` (ColorOnly) | 보이지 않던 발판이 나타나 단단해져 밟을 수 있다 | 번짐 시간 안에 건너야 하는 발판, 게이지 계산 |
| 회색 벽 | `ColorRestoredObject` (GrayOnly) | 완전히 사라지고 지나갈 수 있다 | 번짐 동안만 뚫리는 길(끝나면 다시 막힘) |
| 상자 | `GravityObjectLogic` | 반경 안에서 밀 수 있다 | 번짐 안에서만 옮길 수 있는 블록 |
| 색 수정 | `ColorCrystal` | 색이 차오르며 켜져 연결된 `IPowerable`에 전원 신호. Hold(닿는 동안만, 기본) / Latch(한 번 켜면 유지), 신호 뒤집기 | 번짐을 "스위치"로 쓴다: 문 열기, 발판 움직이기, 전기벽·톱날 끄기 |
| 전원 문 | `PoweredGate` | (수정이 켜지면) 위로 올라가 열린다. 닫힐 때 코기·상자를 끼우지 않는다 | 수정에 빛이 닿아 있는 동안만 열리는 문(Hold 수정과 함께, 수정은 문에서 4칸 안에. progress 3-55장) |
| 이동 발판 | `PoweredMover` | (수정이 켜진 동안) 왕복한다. 위에 탄 코기·상자를 함께 옮긴다 | Hold 수정과 함께 "번짐이 닿아 있는 동안만 움직이는 발판" |
| 꽃 점프대 | `ColorRestoredObject` + `ColorBouncePad` | 피어나 단단해지고 위에서 밟으면 튕겨 올린다 | 높은 곳으로 가는 길을 색으로 연다 |
| 색 조명 | `ColorLight` | 불이 서서히 켜진다 | 분위기와 "닿은 곳"을 눈에 띄게 하는 표시 |
| 코기, 슬라임 | `PlayerInnerWorldColor`, `PlayerCompanionSlime` | 코기의 색이 돌아온다. 슬라임 빛이 게이지를 보여 준다 | 상태 표시 |

기존 전원 장치(`ElectricBarrier`, `ElectricBarrierPath`, `RailSaw`)는 이미 `IPowerable`이라서 색 수정에 그대로 연결된다(`invertSignal`을 켜면 "수정이 켜지면 위험물이 꺼진다"). 위험물이 색 때문에 약해지는 것이 아니라, 퍼즐 설계자가 전원 신호를 연결해 둘 때만 번짐이 영향을 준다.
| (선택) `ability_heavy` | 묵직한 발 | 공중에서 빠르게 낙하해 약한 바닥 파괴 | 분홍 산맥 중간 | 숨겨진 방, 수집 요소 |

**기존 퍼즐과의 충돌 방지**: 기존 맵은 "스위치로만 중력을 바꾼다"는 전제로 설계되어 있다. 플레이어가 능력을 마음대로 쓰면 퍼즐이 깨지므로 **능력 봉인 구역(`AbilityBlockZone`)**을 둔다.

- 퍼즐 방 전체 또는 일부를 봉인 구역으로 지정하면 그 안에서는 능력을 쓸 수 없다.
- 기존 퍼즐 방은 기본적으로 봉인 구역이다. 통로 방과 새로 만드는 방에서 능력을 적극적으로 쓰게 한다.
- 봉인 구역에 들어가면 HUD 능력 아이콘이 회색이 되어 플레이어에게 알려 준다.
- 봉인 구역은 중력 반전과 색 번짐처럼 어디서나 쓰는 능력에 적용한다. 구멍(Floating Switch)에 슬라임을 보내는 기존 동작은 능력이 아니라서 봉인 대상이 아니다.

### 5.2 아이템 / 퀘스트

| 종류 | 예시 | 용도 |
|---|---|---|
| 키 아이템 | 녹슨 열쇠, 슬라임공 조각, 등불 | 특정 문 열기, NPC에게 전달 |
| 퀘스트 | "잃어버린 슬라임공 조각 3개 찾아줘" | 완료하면 능력/지름길/정보 |
| 수집 요소 | 잃어버린 주민 10명 | 숨겨진 길에서 찾아 말을 걸면 허브 마을로 돌아온다(마을이 채워진다). 100% 클리어 동기 부여. 모았을 때의 보상은 미정(progress.md 3-44장) |

기존 `DoorKey` + `ClearDoor`(맵 안 열쇠를 다 모으면 열림)는 **퍼즐 방 단위의 보상 문**으로 의미를 바꿔 그대로 쓴다.

---

## 6. 월드 구조

### 6.1 전체 지도

```
                          [최종 지역: 현실로 가는 길]
                                     │ (세 지역 색 복원 필요)
                                     │
   [분홍 산맥] ──(부유 필요)── [원더랜드 마을: 허브] ──(중력 반전 필요)── [동굴]
   (기존 3-x)                  (신규: NPC, 세이브,            (기존 2-x)
                                텔레포터)
                                     │
                                 [초원] (처음부터 갈 수 있음)
                                 (기존 1-x)
```

- 게임 시작: Synopsis → **초원 입구**로 떨어진다 → 초원을 지나 허브를 발견한다.
- 초원 끝에서 `중력 반전`을 얻으면 허브 동쪽 천장 통로로 동굴에 갈 수 있다.
- 동굴 끝에서 `부유`를 얻으면 허브 서쪽 낭떠러지를 건너 분홍 산맥에 갈 수 있다.
- 각 지역에서 능력을 얻은 뒤 **이전 지역으로 돌아가면** 숨겨진 방과 지름길이 열린다.

### 6.2 지역별 방 구성 (기존 맵 재활용)

방 종류는 세 가지다.

- **퍼즐 방**: 기존 맵. 들어올 때마다 퍼즐이 초기화되고, 한 번 풀면 보상 문이 계속 열려 있다.
- **통로 방**: 신규. 짧은 플랫포밍과 능력 사용 구간. 방과 방을 연결한다.
- **특수 방**: 신규. 허브, 능력 획득 방, 세이브 방, 심상의 틈 방(지역 최종).

| 지역 | 재활용 퍼즐 방 | 신규로 필요한 방 |
|---|---|---|
| 초원 | map1-1 ~ map1-8 (8개) | 입구 방, 통로 2~3개, `중력 반전` 획득 방, 심상의 틈 방 |
| 동굴 | map2-1 ~ map2-10 (10개) | 통로 3~4개, `부유` 획득 방, 심상의 틈 방 |
| 분홍 산맥 | map3-1 ~ map3-6 (6개) | 통로 2~3개, 심상의 틈 방 |
| 허브 | — | 원더랜드 마을 (1~2개 방) |
| 최종 | — | 현실로 가는 길 → 기존 `Ending1`, `EndingReality` |

미정: `map1-S`, `map2-0`의 역할. 숨겨진 방이나 특수 방 후보로 검토한다.

**선형 연결을 피하는 법**: 퍼즐 방을 일렬로 잇지 않는다. 통로 방을 중심으로 퍼즐 방이 가지처럼 붙게 하고, 퍼즐 방 일부는 **선택 사항(수집 요소 보상)**으로 둔다. 지역마다 적어도 하나는 "능력을 얻은 뒤에 돌아와야 들어갈 수 있는 방"을 둔다.

### 6.3 씬 폴더 구조와 이름 규칙

새 탐험형 씬은 전부 `Assets/00_Scenes/World/` 아래에 둔다. 기존 폴더(`Last/`, `Corgi_s Adventures in WonderlandMapComplete/` 등)는 M7 정리 단계 전까지 **건드리지 않는다**. 그래야 기존 스테이지 버전이 계속 플레이 가능한 상태로 남는다.

```
Assets/00_Scenes/World/
├── 00_Hub/            허브: 원더랜드 마을
├── 01_Meadow/         초원 지역 (기존 1-x)
├── 02_Cave/           동굴 지역 (기존 2-x)
├── 03_PinkMountain/   분홍 산맥 지역 (기존 3-x)
├── 04_Final/          최종 지역 (현실로 가는 길)
└── _Test/             시스템 테스트용 방 (M1, M2 검증용. 빌드에 넣지 않음)
```

**씬 이름 규칙**: `{지역}_{종류}{번호}`

| 종류 | 접두 | 예시 |
|---|---|---|
| 퍼즐 방 | `P` | `Meadow_P01`, `Cave_P07` |
| 통로 방 | `C` | `Meadow_C01`, `Cave_C02` |
| 특수 방 (능력 획득, 심상의 틈, 세이브 등) | 의미를 그대로 | `Meadow_Ability`, `Meadow_Rift`, `Cave_Save` |
| 허브 | | `Hub_Village`, `Hub_Teleporter` |

- 지역 이름: `Hub`, `Meadow`, `Cave`, `PinkMountain`, `Final`
- **씬 이름은 프로젝트 전체에서 겹치면 안 된다.** `SceneManager.LoadScene`과 `RoomExit.targetScene`이 이름으로 씬을 찾기 때문이다. (지금도 `map1-4`가 `Last/`, `MapComplete/`, `ppt/`에 중복으로 있다.)
- 기존 맵을 퍼즐 방으로 쓸 때는 원본을 옮기지 않는다. Unity에서 **복제(Ctrl+D)한 뒤 새 폴더로 옮기고 이름을 바꾼다.** 예: `Last/.../map1-3.unity` 복제 → `World/01_Meadow/Meadow_P03.unity`
- 어떤 기존 맵을 어떤 방으로 바꿨는지는 아래 표에 기록해서 추적한다.

| 새 방 | 원본 맵 |
|---|---|
| `World/01_Meadow/Meadow_Start` | 신규 (`template/Template.unity` 기반, 원본 맵 없음). 동굴이야기 오프닝식 첫 방(튜토리얼 1). 오른쪽 끝 `OpenDoor`가 `Meadow_Start 2`로 이어진다. 천장에 중력 반전 능력으로만 닿는 비밀 방이 있다(progress.md 3-12장). |
| `World/01_Meadow/Meadow_Start 2` | 신규 (`template/Template.unity` 기반). 튜토리얼 2: 전기벽 터널, 튜토리얼 1로 돌아가는 문, 허브 문, 초원 클리어 전까지 잠긴 동굴 문(progress.md 3-13장). |
| `World/00_Hub/Hub_Village` | 신규 (`template/Template.unity` 기반). 허브: 가운데 큰 나무를 가지 발판으로 오르는 세로로 긴 방. 중턱 광장 왼쪽에 초원, 오른쪽에 분홍 산맥 문, 세 지역을 모두 깨면 자라는 가지를 타고 꼭대기(최종 지역 문)로 간다. 동굴은 튜토리얼 2의 문으로 간다(progress.md 3-14장). |
| `World/03_PinkMountain/PinkMountain_C01`, `World/04_Final/Final_C01` | 신규 (`template/Template.unity` 기반). 허브의 문이 가리키는 **임시 방**(빈 방 + 돌아가는 문). 진짜 방이 생기면 교체한다(progress.md 3-15장). `Cave_C01`도 처음에는 임시 방이었으나 동굴 틀로 교체했다(아래). |
| `World/02_Cave/Cave_C01`~`C05`, `Cave_P01`~`P03`, `Cave_Ability`, `Cave_Rift` | 신규 (`template/Template.unity` 기반, `Tools/Corgi/Cave/Build Chapter Frame`이 만든 **동굴 틀**). 수직 우물형: 입구에서 균열 바닥으로 떨어져 들어가 거리 → 광장 → 갱도 → 우물 바닥으로 내려가고, 광장 빗장과 우물 승강기가 입구로 돌아오는 지름길이다. 다크소울 3 불사자의 거리(위/아래 두 길, 화톳불, 지름길)와 동굴이야기 카즈마(열쇠 3개로 갇힌 이가 있는 오두막을 연다)를 섞었다. `Cave_P01~P03`은 지금 열쇠 방이고, 기존 `map2-x` 퍼즐 방을 복제해 넣을 때 같은 자리에 쓴다. 능력 방은 빈 슬롯(progress.md 3-29, 3-64장). |
| `World/01_Meadow/Meadow_Ability` | 신규 (`template/Template.unity` 기반). **초원 끝 방(중력 반전 획득 방)**: 번짐 종합 시험(색 계단, 승강 발판, 톱날 터널)을 지나 `거꾸로 발바닥`을 얻고, 천장에 매달린 출구로 나가려면 그 능력을 써야 한다(progress.md 3-19장). |
| `World/01_Meadow/Meadow_Rift` | 신규 (`template/Template.unity` 기반). **초원 끝 틈 방(챕터 최종 목표)**: 천장 걷기(중력 반전)와 번짐을 함께 쓰는 구간 3개를 지나 틈 `RiftPlug` 앞에서 E로 슬라임이 틈을 막으면 `area_meadow_restored`가 켜지고 초원 모든 방이 영구 컬러가 된다(progress.md 3-20장). 임시 방에서 교체. |
| `World/01_Meadow/Meadow_C01` | 신규 (`template/Template.unity` 기반). **초원 본 방(알의 방 모티브)**: 약 226칸 가로로 긴 회랑. 아래 길은 건널 수 없는 톱날 지대, 위 길은 색 번짐 퍼즐 7구간(progress.md 3-18장). 처음에는 임시 방이었던 것을 교체했다. |
| `World/01_Meadow/Meadow_C00` | 신규 (`template/Template.unity` 기반). **초원 갈림길(허브 쪽 입구 방)**: 왼쪽 문은 허브, 오른쪽 문은 긴 회랑 `Meadow_C01`, 높은 발판 위의 문은 퍼즐 방 `Meadow_P01`. 아래 길(바닥)은 회랑으로 곧장 이어지고 퍼즐 방은 발판을 올라가야 있는 가지다. 퍼즐 방이 늘면 문을 더 단다(progress.md 3-28장). |
| `World/01_Meadow/Meadow_P01` | 기존 `Last/.../map1-2` **복제**. 상자 밀기와 구멍 2개, 열쇠 3개. 안내 슬라임 NPC만 지우고 퍼즐은 그대로 둔다. `RoomInfo`는 점프력 보너스 켬, 중력 반전 금지, 번짐 금지(기존 구멍 퍼즐 전제). 보상 문(`ClearDoor`)에 `PuzzleRoomLink`를 붙여 풀면 `puzzle_Meadow_P01_solved`를 켜고 갈림길로 돌아간다. 처음 구상의 map1-1은 기존 튜토리얼(이동, 점프, E 안내판)이라 튜토리얼 1, 2와 겹쳐 map1-2부터 쓴다(progress.md 3-28장). |
| (작업하면서 채움) | |

### 6.4 방 설계 규칙

- 방마다 출구가 최소 1개, 가능하면 2개 이상.
- 출구는 화면 가장자리(좌/우/위/아래) 또는 문 오브젝트 두 가지다.
- 방마다 `CinemachineConfiner2D` 경계를 설정한다. (기존 방식 유지)
- 방에 들어올 때는 출발한 출구에 대응하는 입구에서 등장한다.
- 죽으면 **그 방에 마지막으로 들어온 입구**에서 부활하고, 방 상태는 초기화된다. 영구 상태(먹은 키 아이템 등)는 유지된다.

### 6.5 허브 마을 주민 (2026-11-24 결정, 문구는 초안)

- **정체**: 주민은 **코기의 장난감과 물건들**이다(슬라임 공과 같은 세계관. 현실로 돌아오는 엔딩과 감정적으로 이어진다). 전투와 화폐가 없으므로 상인은 두지 않고, **안내자 NPC도 따로 두지 않는다**(주민의 힌트가 안내를 대신한다).
- **마을이 채워지는 방식**: 처음에는 불의 지기와 슬라임 공만 있고, 챕터를 클리어할 때마다 **주민이 한 명씩 돌아온다**(진행도가 눈에 보이고 허브에 돌아올 이유가 생긴다). 돌아온 주민은 **다음에 허브에 들어올 때 이미 거처 앞에 서 있고**, 처음 말을 걸면 "돌아왔구나" 대사를 한다(`npc_{이름}_greeted` 플래그로 한 번만). 그 뒤 대사는 힌트 → 반복 순이다. 도착 장면은 따로 만들지 않는다.
- **보상**은 대사와 힌트다(새 시스템이 필요 없다). 마을 변화(등불 점등 등)와 수집품 교환, 심부름 퀘스트는 이번 범위가 아니다.
- **대화창**: 조건부 대사(진행 플래그에 따라 줄이 바뀜) + **이름표**. 초상화와 선택지는 없다. 구현은 `DialogueBox`에 이름표 표시, 플래그 조건을 가진 대사 목록 컴포넌트(`NPCGuideLogic` 일반화는 7.7장)로 한다.

| 주민 | 돌아오는 조건 | 거처 | 성격 | 첫 대화(초안) | 힌트(초안) |
|---|---|---|---|---|---|
| **곰돌이**(낡은 곰 인형) | `area_meadow_restored` | 왼쪽 오두막(x=−13.5) | 느긋하고 다정한, 코기와 가장 오래된 친구 | "코기! 나 돌아왔어. 초원이 다시 초록빛이야." | "참, 처음 지나온 동굴 복도 말이야. 천장에 구멍이 있었지? 거꾸로 발바닥이 있으면 올라갈 수 있을지도 몰라."(튜토리얼 1의 비밀 방) |
| **손전등** | `area_cave_restored` | 도착 문 옆 새 가로등 집(소품 신규) | 겁이 많고 말이 빠르다 | "어, 어둠이 물러난 거야? …다행이다. 고마워, 코기." | "동굴엔 막힌 벽처럼 보여도 색이 닿으면 열리는 곳이 있어. 잘 비춰 봐."(색 번짐) |
| **분홍 담요** | `area_pinkmountain_restored` | 오른쪽 오두막(x=13.5) | 졸린 말투의 포근한 주민 | "…으음… 아, 코기. 포근한 산이 돌아왔네…" | "큰 나무 위… 세 곳의 색이 모이면 가지가 자라… 거기가 마지막이야…"(허브 봉인) |

- **불의 지기**(화톳불 곁, 현재 위치 유지)는 저장과 휴식의 자리 주인이고 진행도별로 한마디가 바뀐다. 초안: 시작 "…꺼지지 않는 불이다. 쉬어 가도 좋다." / 주민 1명 "곰돌이가 돌아왔군. 마을이 조금 따뜻해졌어." / 2명 "불빛이 한결 밝아졌어. 이제 하나 남았다." / 3명 "…모두 모였군. 큰 나무 위쪽이 열렸을 거야. 가 보렴, 코기."
- 주민이 아직 돌아오지 않은 거처는 지금처럼 닫힌 오두막이다(조사하면 "인기척이 없다" 계열 대사).
- 필요한 도트: 곰돌이, 손전등, 분홍 담요(마을에서 서 있는 모습) + 손전등 집(가로등) 소품.

---

## 7. 시스템 설계

### 7.1 세이브 데이터 (`SaveData`, `SaveSystem`)

PlayerPrefs를 **JSON 세이브 파일**로 대체한다.

- 경로: `Application.persistentDataPath/save_{slot}.json`
- 슬롯: 1개로 시작하고 나중에 3개로 늘린다.

```csharp
[Serializable]
public class SaveData
{
    public int version = 1;
    public string sceneName;           // 세이브 포인트가 있는 방
    public string savePointId;         // 세이브 포인트 ID (부활 위치)
    public List<string> flags;         // 켜진 bool 플래그
    public List<IntFlag> counters;     // 정수 값 (퀘스트 진행도 등)
    public List<string> abilities;     // 획득한 능력 ID
    public List<ItemStack> inventory;  // 아이템 ID + 개수
    public List<string> visitedRooms;  // 지도 UI용
    public float playTime;
}
```

- **저장 시점**: 세이브 포인트에서만 저장한다. (동굴이야기 방식)
- **세션 상태와 저장 상태 분리**: 플레이 중 바뀐 플래그는 메모리(`GameSession`)에만 있다. 세이브 포인트에 닿으면 디스크에 쓴다. 게임을 끄면 마지막 세이브 시점으로 돌아간다.

### 7.2 플래그 시스템 (`GameFlags`)

모든 진행 상태의 기반이다.

```csharp
GameFlags.Set("npc_elder_met");
GameFlags.Has("ability_gravity_flip");
GameFlags.SetInt("quest_slime_pieces", 2);
GameFlags.OnChanged += (id) => { ... };
```

- 플래그 ID 이름 규칙: `{분류}_{대상}_{상태}`
  예: `door_cave_gate_open`, `puzzle_map2-3_solved`, `area_meadow_restored`, `npc_elder_talk2`
- 플래그 ID를 문자열로 직접 쓰면 오타가 나기 쉽다. 그래서 **`FlagId` ScriptableObject** 또는 `const string` 모음 클래스로 관리하고, 인스펙터에서 드롭다운으로 선택하게 한다.

### 7.3 방 이동 (`RoomExit`, `RoomEntrance`)

`ClearDoor`의 일방통행 대신 쓴다.

```csharp
public class RoomExit : MonoBehaviour
{
    [SerializeField] string targetScene;
    [SerializeField] string targetEntranceId;
    [SerializeField] ExitType type;              // EdgeTrigger(닿으면 이동) / Door(E키)
    [SerializeField] FlagCondition requirement;  // 조건 (예: 능력 보유)
    [SerializeField] string lockedMessage;       // 조건 미달 시 메시지
}

public class RoomEntrance : MonoBehaviour
{
    [SerializeField] string entranceId;
    [SerializeField] Vector2 spawnVelocity;  // 가장자리로 들어올 때 걷던 방향 유지
}
```

- `SceneTransitionManager.LoadRoom(sceneName, entranceId)`를 추가한다.
- `PlayerSpawner`는 씬이 로드되면 `entranceId`와 일치하는 `RoomEntrance`를 찾아 그 위치에 플레이어를 생성한다.
- 가장자리 출구는 페이드 시간을 짧게(0.2~0.3초) 해서 끊김 없이 이어지는 느낌을 준다. 지금처럼 로딩 씬을 거치지 않는다.
- 에디터 도구: `StageValidator`를 확장해서, 모든 `RoomExit`의 대상 씬과 입구 ID가 실제로 존재하는지 검사한다.

### 7.4 영구 오브젝트 (`PersistentId`, `PersistentState`)

"이미 먹은 아이템", "이미 연 문"이 다시 나타나지 않게 한다.

- `PersistentId` 컴포넌트: 에디터에서 자동으로 고유 GUID를 부여한다. 프리팹 복제 시 중복을 감지한다.
- 오브젝트가 상태를 바꾸면 `GameFlags.Set("{sceneName}:{guid}")`로 기록한다.
- `Start()`에서 플래그를 확인해 이미 처리된 상태로 시작한다. 예: 열쇠 아이템 비활성, 문 열림.

| 대상 | 영구 저장 여부 |
|---|---|
| 키 아이템, 능력, 수집 요소 | 영구 |
| 보상 문(`ClearDoor`), 지름길 문 | 영구 |
| 방 장치(레버, 엘리베이터 위치, 래치 수정) | **방 기억** (문으로 나갔다 와도 그대로, 죽거나 R이면 들어올 때로. 2026-11-30 결정, progress.md 3-65장) |
| 블록(상자) 위치, 위험물, 무너지는 바닥, Hold 수정, 퍼즐용 `DoorKey` | **초기화** (방에 다시 들어오면 리셋) |
| 퍼즐 방 "해결됨" 여부 | 영구 (`puzzle_{scene}_solved`) |

### 7.5 능력 (`PlayerAbilities`)

```csharp
public class PlayerAbilities : MonoBehaviour
{
    public bool Has(AbilityId id);
    public void Grant(AbilityId id);   // 획득 연출 + 플래그 저장
    public bool CanUse(AbilityId id);  // 보유 + 봉인 구역 아님 + 쿨다운
}
```

- **입력**: `Platformer.inputactions`에 `GravityFlip` 액션을 추가한다. (슬라임 동료는 기존 상호작용 E를 쓰므로 별도 액션이 필요 없다.)
- **`GravityManager`와 통합**: 지금은 스위치가 `SetDirectionAndLock`을 호출한다. 능력도 같은 API를 쓰되, 스위치가 잠금을 걸고 있으면(`IsDirectionLocked`) 능력 사용을 막는다.
- **`AbilityBlockZone`**: 트리거 콜라이더. 안에 있는 동안 능력을 쓸 수 없다.
- **HUD**: `GameplayHUD`에 능력 아이콘(보유/사용 가능/봉인 상태)을 추가한다.

### 7.6 인벤토리 (`ItemData`, `Inventory`)

- `ItemData` ScriptableObject: ID, 이름, 아이콘, 설명, 키 아이템 여부.
- 획득용 `ItemPickup`(`PersistentId` 포함), 사용은 NPC 대화나 `RoomExit` 조건으로 소비한다.
- 일시정지 메뉴에 인벤토리 탭을 추가한다. (`PauseMenuLogic` 확장)

### 7.7 대화 / 이벤트 (`DialogueData`)

지금 `NPCGuideLogic`은 대사 슬롯이 고정이다. (기본 / 반복 / 부유 복원 / 부유 만료 / 문 열림) 이것을 **플래그 조건부 대화**로 일반화한다.

```
DialogueData (ScriptableObject)
 └─ entries (위에서부터 조건을 검사해서 처음 맞는 것 사용)
     ├─ condition: area_meadow_restored 있음
     │   lines: ["초원에 색이 돌아왔구나!", ...]
     │   actions: [SetFlag(npc_elder_talk3)]
     ├─ condition: ability_gravity_flip 있음
     │   lines: [...]
     └─ condition: (없음 = 기본)
         lines: ["처음 보는 얼굴이네..."]
         actions: [SetFlag(npc_elder_met)]
```

- **액션 종류**: `SetFlag`, `ClearFlag`, `GiveItem`, `TakeItem`, `GrantAbility`, `PlayCutscene`, `OpenDoor`
- 말풍선, 타이핑 효과, E 프롬프트 같은 기존 `NPCGuideLogic` UI 코드는 그대로 재사용하고, "어떤 대사를 고를지"만 바꾼다.
- 표지판(`TutorialSign`)도 같은 방식으로 조건을 붙일 수 있게 한다.
- **구현 상태(2026-11-25)**: 조건부 대사는 `NpcDialogue`로 구현했다. 액션 목록은 `DialogueData`가 아니라 **`StoryEvent` + `StoryStep`**(`Assets/01_Scripts/Story/`)으로 일반화했다. `SetFlag`, `GrantAbility`는 단계(`SetFlagStep`, `GrantAbilityStep`)로 있고, 새 액션은 `StoryStep`을 상속해 더한다. `PlayCutscene`(카메라 이동 같은 연출)은 보류했다. 플래그 오타와 켜는 곳 없는 조건은 메뉴 `Tools/Corgi/Flags/Report`가 찾는다(`progress.md` 3-32장).

### 7.8 세이브 포인트 / 텔레포터

- **세이브 포인트**: 기존 `SavePointLogic`을 `SaveSystem.Save()`와 연결한다. `Middle` 씬 방식은 폐기한다.
- **텔레포터**: 허브와 각 지역 입구에 하나씩 둔다. 한 번 방문한 텔레포터(`teleporter_{id}_found` 플래그)끼리 이동할 수 있고, 선택 UI로 목적지를 고른다.

### 7.9 지도 UI (후순위)

- 방마다 `RoomInfo`(지역, 지도상 격자 좌표, 크기)를 둔다.
- 방문한 방을 격자 지도로 표시하고 현재 위치를 깜빡이게 한다.
- 일시정지 메뉴 탭으로 넣는다.

### 7.10 지역 색 복원

- `WorldColorStateManager`의 씬별 회색화 결정 로직에 플래그 검사를 추가한다.
  예: 씬이 `RoomInfo.area == Meadow`이고 `area_meadow_restored`가 켜져 있으면 회색화 0.
- 기존의 "부유 중 일시적 색 복원" 연출은 유지한다.

---

## 8. 기존 코드 영향

| 파일 / 기능 | 처리 |
|---|---|
| `GameProgressSave` | `SaveSystem`으로 대체. 스테이지 선택 세션 관련 코드 삭제 |
| `SavePointProgress`, `Middle` 씬 17개(빌드 등록 기준) | 삭제. 세이브 포인트는 JSON 세이브로 |
| `GameSceneSaver` | 검토 후 `SaveSystem`에 통합 또는 삭제 |
| `StageSelectController`, 챕터 UI | 삭제 |
| `MainMenuController` | 새 게임 / 이어하기만 남김 |
| `ClearDoor` | 퍼즐 방 보상 문으로 역할 변경. `nextSceneName` 대신 `RoomExit` 연결 또는 "해결됨" 플래그 기록 |
| `DoorKey` | 퍼즐 방 내부용으로 유지 (방 재진입 시 리셋) |
| `StageRestartManager` | "스테이지 재시작" → "방 입구에서 부활"로 변경 |
| `PlayerSpawner` | 입구 ID 기반 생성 추가 |
| `SceneTransitionManager` | `LoadRoom(scene, entranceId)` 추가, 짧은 페이드 옵션 |
| `GravityManager` | 능력 사용 API 추가. 씬 로드 시 이벤트 일괄 초기화 → 구독자가 직접 해제하도록 정리 |
| `NPCGuideLogic` | `DialogueData` 기반으로 대사 선택 로직 교체 |
| `WorldColorStateManager` | 지역 복원 플래그 반영 |
| `GameplayHUD`, `PauseMenuLogic` | 능력 아이콘, 인벤토리/지도 탭 |
| `StageValidator` | 방 연결 검증 추가 |
| `EditorBuildSettings` | 방 씬 목록으로 재구성. 없는 씬(`123123.unity`) 제거 |

---

## 9. 마일스톤

각 단계는 **플레이해서 확인 가능한 상태**로 끝낸다.

| 단계 | 내용 | 완료 기준 |
|---|---|---|
| **M1. 기반 시스템** | `SaveData`/`SaveSystem`, `GameFlags`, `PersistentId` | 테스트 씬에서 아이템을 먹고 저장 → 재시작해도 아이템이 없음 |
| **M2. 방 이동** | `RoomExit`/`RoomEntrance`, `LoadRoom`, 입구 기반 생성, 방 단위 부활 | 기존 맵 3개를 양방향으로 연결해 왔다 갔다 가능 |
| **M3. 수직 슬라이스: 초원** | 허브(임시) + 초원 지역 연결, 세이브 포인트, 조건부 NPC 대화, 허브에서 슬라임 동료 합류 | 새 게임 → 초원 탐험 → 허브 도착 → 세이브/로드까지 한 흐름 완성 |
| **M4. 능력** | `PlayerAbilities`, `중력 반전`, `AbilityBlockZone`, HUD | 초원 끝에서 능력 획득 → 허브의 막힌 길이 열림 |
| **M5. 동굴 + 분홍 산맥** | 지역 연결, 인벤토리, 퀘스트, 텔레포터 (슬라임 동료는 M3 허브에서 합류) | 세 지역 모두 탐험 가능 |
| **M6. 색 복원 + 엔딩** | 지역 색 복원, 최종 지역, 기존 엔딩 연결 | 처음부터 엔딩까지 플레이 가능 |
| **M7. 정리 / 부가 기능** | 스테이지 선택/`Middle` 씬 삭제, 지도 UI, 수집 요소 | 레거시 코드 제거, 빌드 정상 |

M1~M3이 끝나면 "스테이지 게임 → 탐험 게임" 전환이 체감되는 최소 버전이 된다.

---

## 10. 미정 사항

- [x] 허브 마을의 NPC 구성과 각 NPC의 역할 → 6.5장에서 결정(챕터 주민 3명 + 불의 지기, 안내자와 상인 없음)
- [x] 중력 반전의 조작 → 반전 표시 위에서 E로 한 번 뒤집는다(2026-11-28, progress.md 3-49장). 능력 이름은 거꾸로 발바닥
- [ ] `map1-S`, `map2-0`의 역할
- [ ] 지역별 퍼즐 방 중 필수 / 선택 구분
- [ ] 수집 요소(잃어버린 주민 10명, 2026-11-28 결정)를 모았을 때의 보상
- [ ] 세이브 슬롯 개수
- [ ] 엔딩 분기 (수집률에 따라 `Ending1` / `EndingReality`를 나눌지)
