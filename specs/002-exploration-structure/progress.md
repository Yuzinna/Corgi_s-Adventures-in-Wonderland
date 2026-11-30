# 탐험형 전환 — 진행 현황

기준 설계는 `design.md`(무엇을 만들 것인가)이고, 이 문서는 **어디까지 왔는가**를 적는다. 작업을 이어갈 때 먼저 읽는다. 마지막 갱신: 2026-11-30.
`CLAUDE.md`가 이 파일을 매 세션 가져오므로 **짧게 유지한다**: 장마다 "무엇이 있고, 어떻게 쓰고, 무엇이 남았나"만 5줄 안쪽으로 적는다.
측정값, 확인 과정, 시행착오는 **`progress-archive.md`(같은 장 번호, 2026-11-29까지의 원문)** 에 있다. 새 장의 자세한 기록은 커밋 메시지나 그 파일 끝에 남긴다. 다른 문서와 코드 주석의 "progress.md 3-NN장"은 두 파일에서 같은 번호다.

## 1. 한눈에 보기

| 마일스톤 | 상태 |
|---|---|
| Phase 0 (CLAUDE.md, 설계서, 죽은 코드 정리) | 완료 |
| M1 기반 시스템 (`GameFlags`, `SaveSystem`, `GameSession` 등) | 완료. EditMode `Corgi.Core.Tests` 182개 통과(3-54장 시점) |
| M2 방 이동 | 완료. 입구/출구/`LoadRoom`, 입구·세이브 포인트 부활, `RoomInfo`의 BGM/HUD/일시정지 연결, 방 검사 |
| M4 능력 (최소판) | 거꾸로 발바닥(반전 표시 위 E), 색 번짐, 봉인 구역, 조건부 문. **HUD 아이콘, 획득 연출, 효과음은 아직** |
| 이벤트 관리 | `StoryEvent`와 플래그 보고서 완료(3-32장). 새 이벤트는 이것으로 조립 |
| 방 | 모든 챕터의 방과 문, 퍼즐이 있다. 초원은 고리형(캠프 3-57장, 방 안쪽은 사용자가 설계 중), 동굴 10방(3-64, 3-66, 3-67장), 분홍 산맥 9방(두 길과 가로대, 봉화 둘, 3-68장. 3-77장에서 불꽃과 빛 중심으로 다시 지음: 윗길은 빛과 거울, 아랫길은 불꽃), 최종 5방(되짚기, 3-69장). 사용자가 직접 플레이해 보고 난이도를 맞출 차례 |
| M3 초원 수직 슬라이스, M5~M7 | 미착수 |

**초원 반전 표시**: 중력 반전은 반전 표시 위에서만 되는데(3-46, 3-49장) 초원에 표시가 없어 끝까지 깰 수 없었다. 2026-11-30 기준 사용자가 `Meadow_Ability`, `Meadow_Rift`에 표시(`GravityFlipPad`)를 놓았다(끝까지 지나가 보는 확인은 아직, `Meadow_Start` 비밀 방은 아직 없음). 놓을 자리는 3-46장.

**저장소**: 메인 체크아웃의 `try-exploration`에서 직접 작업하고 커밋한다(Unity 에디터와 UnityMCP가 여기에 연결돼 있다). 아무것도 push하지 않았고 `main`은 `7786b26` 그대로다. `World/` 씬, 시험 씬, 빌드 설정 등록은 모두 커밋돼 있다.

## 2. 초기 커밋

`1b2ed5b`·`204635f` CLAUDE.md와 설계서, `b7455ee` 죽은 코드 삭제, `796863d` M1(`Assets/01_Scripts/Core/`, EditMode 테스트), `3628305` 이후 슬라임 동료. 그 뒤는 `git log`.

## 3. 핵심 시스템

**3 슬라임 동료** — 세계관: 이 세계는 코기의 심상, 슬라임은 장난감 "슬라임 공", 구멍은 심상의 틈. 허브에서 합류하면(3-16장, `companion_slime_joined`) `PlayerOrigin` 아래 `SlimeCompanion`(`PlayerCompanionSlime`)이 어깨에 붙는다. 회색 세계에서도 파란색(셰이더의 두 번째 복원 원 `_Spot*`, `WorldColorStateManager.SetColorSpot`). `Last/` 맵의 구멍(`SwitchLogic` Floating) 앞 E: 눌린 구멍(`TimedFloatingOwner`)으로 날아가 막고 20초 뒤 돌아온다. 메뉴 `Corgi/Setup Slime Companion`, 디버그 `ExplorationDebugTools`(F6 합류, F7 능력, F3 초원 클리어).

**3-7 능력, 조건부 문, 새 게임**
- `PlayerAbilities`: 보유는 `GameSession.Abilities`(세이브 포함)이고 얻으면 같은 ID의 플래그도 켜진다(문 조건에 `ability_gravity_flip`을 그대로 쓴다). ID는 `AbilityIds`, 이름과 안내는 `AbilityCatalog`.
- `RoomBoundsGuard`(`RoomInfo.guardRoomBounds`, 기본 켬): 카메라 경계에서 3칸 넘게 2초 벗어나면 입구 부활. **숨겨진 방은 카메라 경계 안에 둔다.**
- `AbilityBlockZone`(봉인 구역), `AbilityPickup`(`PersistentId`가 씬 이름을 키로 쓰므로 이름을 정한 뒤 놓는다), `HudOverlay`(토스트, 능력 줄), `GatedDoor` + `DoorGate`(`RoomExit.requiredFlagId`, 닫힌 문은 흔들리고 `lockedMessage`).
- 새 게임은 `Meadow_Start`로 간다(`IntroCutscene.nextSceneName`, `GameProgressSave.FirstPlayableSceneName`. 씬 이름을 바꾸면 둘 다). 새 게임은 `GameSession.Reset()`. **이어하기는 아직 옛 흐름이라 `World/` 씬을 이어서 시작하지 못한다.**

**3-9 대화창** — `DialogueBox.Show(lines, onClose, player, speaker)`: 시간 정지, 이동 잠금, E로 진행, 코기가 화면 아래쪽이면 창이 위로. 문구는 `InteractionDialogue`, 막힘 판단은 `IInteractionGate`(처리는 `PlayerInteractor` 한 곳), 조사 전용은 `ExamineObject`(프리팹 `World/ExamineSpot`). 그림은 Ninja Adventure(CC0), 글꼴 Galmuri. 시험 씬 `Test_Dialogue`. 재시작 키는 R. 남음: 얼굴, 선택지.

**3-10 색 번짐** — 슬라임 합류 후 F(임시 키)로 토글, 켤 때마다 가득 찬 게이지(`BloomGauge`)가 다하면 꺼진다. 방마다 횟수 제한(3-59장). 위치 조회 `WorldColorStateManager.GetRestoreAmountAt`, 사물 `ColorRestoredObject`(`ColorOnly` 발판 / `GrayOnly` 벽), 번짐 안의 상자도 밀린다(탐험형 방은 3-62장부터 상자가 언제나 밀리므로 퍼즐 방에서만 의미가 있다). `RoomInfo.allowColorBloom`이 꺼진 방, 봉인 구역, `RoomInfo` 없는 방(`Last/`)에서는 못 쓴다. 구멍은 능력 조건이 아니라 챕터 최종 목표(3-20장). 시험 씬 `Test_ColorBloom`. 수치는 3-36장. 남음: 실제 맵에서 밸런스와 키 확정, 효과음, HUD 게이지 그림.

**3-11 번짐에 반응하는 사물** — `ColorCrystal`(기본 Hold, 켜 두고 타는 장치만 Latch), `PoweredGate`, `PoweredMover`, `ColorBouncePad`(점프로 올라서야 튕김, 정점 약 3.3칸), `ColorLight`. 프리팹 `Puzzle/ColorProps/`(메뉴 `Corgi/Setup Color Props`). 수정의 `Targets`에 대상을 넣고, 문과 이동 발판은 `Start Powered`를 끄고, 수정이 켜지면 꺼져야 하는 대상(전기벽)은 `Invert Signal`. 수정은 0.4초 받아야 켜지고 0.3초 뒤 꺼진다. 일반 점프 정점은 약 2.3칸이라(점프력 12, 3-70장) **2칸 단차까지** 오른다. 시험 씬 `Test_ColorProps`.

**3-32 이벤트 관리** — 플래그 필드에 `[FlagId(FlagRole.Requires/Forbids/Sets)]`(인스펙터 드롭다운, 목록에 없으면 경고), 메뉴 `Tools/Corgi/Flags/Report` → `flag-report.md`(켜는 곳/읽는 곳, 오타 추천). `StoryEvent` + 자식 `StoryStep`(하이어라키 순서): `DialogueStep`, `ToastStep`, `SetFlagStep`, `GrantAbilityStep`, `WaitStep`, `ActivateStep`, `UnityEventStep`, `VanishStep`, `VillagerCountToastStep`, `ShowImageStep`, `CameraPanStep`. 트리거 Interact/Enter/FlagOn/RoomStart/Manual, `once = Persistent`. **끝까지 실행했을 때만 기록**하므로 단계는 여러 번 실행돼도 안전해야 한다. Interact가 아닌 이벤트는 Interactable 레이어에 두지 않는다. 시험 씬 `Test_StoryEvent`. 알려진 경고: `area_pinkmountain_restored`는 켜는 곳이 없다(분홍 산맥 틈 방이 아직 없어서). 기존 `SlimeMeeting`, `RiftPlug`, `AbilityPickup`, `NpcDialogue`는 그대로 둔다.

**3-36 색 번짐 연출과 회색 정도** — 번짐 수치는 `AbilityTuning` 에셋(3-53장)에 있다.

| 항목 | 값 | 어디서 |
|---|---|---|
| 회색 정도 | 탐험형 방 0.9, `RoomInfo` 없는 `Last/` 0.5 | `Init.prefab`의 `WorldColorStateManager.worldGreyscaleBlendInExplorationRoom` |
| 판정 반경 | 4칸(사물이 깨어나는 선. 가장자리 0.3칸은 이 선의 양쪽에 반씩이라 바꿔도 판정선은 그대로) | `maxRadius`, `edgeSoftness` |
| 퍼짐 / 줄어듦 | 0.4초 ease-out 2.5 / 0.25초 2.0, 줄어들며 슬라임으로 모임 | `expandSeconds`, `collapseSeconds`, `gatherToSlime` |
| 띠, 가장자리 단계 | 폭 0.45칸. 단계 수와 색은 머티리얼 `_BloomRingSteps`, `_BloomEdgeSteps`, `_BloomRingColor` | `ringWidth` |
| 횟수, 한 번의 길이 | 방마다 3회(기본), 한 번에 5초, 충전 없음(3-59장) | `usesPerRoom`(방은 `RoomInfo.colorBloomUses`), `drainSeconds` |

- 판정 거리는 코기의 **콜라이더 중심** 기준이다(`transform.position`과 (−0.045, −0.242) 차이). 계산은 `Corgi.Core`의 `BloomExpansion`.
- 씬뷰에는 회색화를 걸지 않는다(필요하면 `Renderer2D.asset`의 `InnerWorldColorRendererFeature` → `Apply In Scene View`). 코기 스프라이트 자체의 회색화는 탐험형 방에서 0이고(후처리만, 3-43장) `Last/`는 0.8.

**3-46 / 3-49 반전 표시(거꾸로 발바닥)** — `GravityFlipPad`: 1칸 단단한 블록(Ground). `Floor`(파란 위 화살표)는 평소 중력, `Ceiling`(주황 아래 화살표)은 천장에 서 있을 때. 능력이 있고 표시 위에 서서 E → `PlayerAbilities.TryUseGravityFlip()`(표시가 실행 중에 자식 `InteractArea`와 `GravityFlipPadSwitch`를 만든다). 착지해야 다시 쓰기, 스위치 잠금, 봉인 구역 규칙은 그대로. Q 입력, `RoomInfo.allowGravityFlip`, HUD의 거꾸로 발바닥 줄은 지웠다. 프리팹 `Abilities/GravityFlipPad/`(메뉴 `Corgi/Setup Gravity Flip Pads`, Room Builder).
- **놓아야 할 자리(진행 필수)**: `Meadow_Ability` 알코브 바닥(윗면 y=12)의 천장 문(x=94) 아래, `Meadow_Rift` R1 구덩이(x 16~27)와 R2 구덩이(x 40~57) 앞 바닥 + 건너편 천장. 그 밖에 `Meadow_Start` 비밀 방(천장 구멍 x 2~4 아래 바닥, 비밀 방 천장), 시험 씬 `Test_Abilities`, `Test_StoryEvent`.
- 미확인: 플레이 전부(표시 위 E, 옆에서 E, 능력 없이 E, 천장 표시). `Cave_Ability`(3-66장)에서 표시 위 E와 천장 표시는 봇으로 확인했다.
- **주의(3-66장)**: 타일을 비우고 표시 블록으로 대신하면 경계 모서리에 코기가 걸려 멈출 수 있다. 타일을 그대로 두고 표시를 겹친 뒤 표시의 `BoxCollider2D`를 끄면 안 걸리고 표시도 그대로 동작한다.

**3-54 번짐이 꺼지기 전 깜빡임** — 남은 시간이 1.75초(`warnSeconds`) 아래면 번짐 원 안의 색이 깜빡인다(박자 0.18 → 0.06초, 어두운 박자에 35%). 그리기만 바꾸고 판정은 꺼질 때까지 그대로. `BloomBlink.IsDim`, 셰이더 `_BloomStrength`.

**3-55 색 발판과 수정 문** — `ColorPlatform`, `GrayWall`의 `dormantAlpha`는 0(번짐 밖의 색 발판은 보이지 않으니 주변 지형이나 표지판으로 알린다). `ColorCrystal` 기본 Hold: 문은 빛이 닿는 동안만 열리므로 **수정은 문에서 4칸 안에** 둔다. `Meadow_C01` S5와 `Meadow_Rift` R3의 수정을 문 옆으로 옮겼다. `Meadow_Ability` E2 승강 발판 수정은 Latch.

**3-59 색 번짐 횟수 제한** (2026-11-29, 컴파일 확인. 플레이와 EditMode 테스트는 아직) — 신중하게 쓰도록 게이지 충전 대신 **방마다 켤 수 있는 횟수**를 둔다.
- 켤 때마다 가득 찬 채로 5초(`drainSeconds`), 일찍 꺼도 1회. 충전, 충전 지연, 재시작 임계(`rechargeSeconds`, `rechargeDelay`, `restartThreshold`)는 지웠다.
- 횟수는 `RoomInfo.colorBloomUses`(-1 = `AbilityTuning.usesPerRoom` 기본 3, 0 = 무제한). 계산은 `Corgi.Core`의 `BloomCharges`(테스트 `BloomChargesTests`), 방을 불러올 때마다(`sceneLoaded`) 새로 찬다: R, 죽음, 다시 들어오기.
- 체크포인트(`RoomCheckpoint`): 이 방에서 처음 닿은 체크포인트마다 한 번 다시 찬다("체크포인트 (색 번짐 3회 다시 참)"). 부활한 체크포인트는 닿음만 기록해 되돌아가도 차지 않는다.
- 표시: HUD 능력 줄 `[F] 색 번짐 2/3 [||||....]`(무제한 방은 횟수 없음), 다 쓰면 줄이 흐려지고 슬라임 빛이 `minGlowScale`로 남는다. 다 쓴 뒤 F → "이 방에서는 색 번짐을 다 썼다. R로 다시 시작하면 다시 찬다".
- 남은 것: 기존 번짐 방(`Meadow_C01` 회랑, `Meadow_Ability`, `Meadow_Rift`, 시험 씬 `Test_ColorBloom`·`Test_ColorProps`)은 모두 기본 3회라 퍼즐에 필요한 횟수를 세어 맞춘다.

**3-61 색 사물이 덩굴과 전기벽을 막는다** (2026-11-30, 봇으로 확인함) — 단단한 `ColorRestoredObject`(회색 벽, 색 발판, 꽃 점프대)도 상자처럼 `ElectricBarrier` 빔을 끊는다(`ElectricBarrier.IsBlocker`). 사라진 색 사물은 콜라이더가 꺼져 있어 빔이 저절로 다시 뻗는다. 덩굴, 전기벽, 경로형 모두 같다. 위험물 자체는 그대로 항상 작동한다.
- 회색 벽: 평소에 막다가 번짐이 닿으면 사라져 빔이 뻗는다(번짐이 위험을 부른다). 색 발판: 번짐이 닿는 동안만 막는다(번짐이 방패).
- 확인(실행 중 임시 배치): 회색 벽 앞 4.05 → 번짐 중 9.0 → 꺼지면 4.05, 색 발판 9.0 → 번짐 중 3.02(발판 가장자리) → 9.0, 회색 벽 뒤 빔 줄에 서서 번짐 → 0.16초 뒤 죽음. 회색 벽 바로 뒤에서 켜면 거의 즉사하니 처음 보여 줄 때는 코기가 빔 줄 밖에 있게 배치한다.
- 바꾸기 전 `World/` 씬 전체에서 겹침을 찾았고 `Meadow_C05`의 가운데 덩굴과 회색 다리 한 곳뿐이었다(3-60장).

**3-62 탐험형 방의 상자는 언제나 밀린다** (2026-11-30, 봇으로 확인함) — 번짐 횟수 제한(3-59장) 때문에 상자를 밀 때마다 번짐을 쓰는 것이 부담이라, 탐험형 방에서는 색 없이도 상자를 민다. 번짐은 색 사물(발판, 회색 벽, 수정, 점프대)에 쓴다.
- `RoomInfo.cubesAlwaysPushable`(기본 켬) → `GravityObjectLogic`의 "밀 수 있음"(`RoomInfo.CurrentCubesAlwaysPushable`). 반중력을 따르는 `inverseOnCube`와 따르지 않는 `InverseOffcube` 모두 같다. 밀지 않으면 그 자리에 있다.
- 옛 구멍 퍼즐을 복제한 퍼즐 방(`Meadow_P01`)은 껐다(구멍을 누른 동안만 밀리는 원래 규칙). `Last/`는 `RoomInfo`가 없어 그대로. 방 검사는 `PuzzleRoomLink`가 있는 방에서 켜져 있으면 경고한다.
- 확인: 두 상자 모두 번짐 없이 4칸쯤 밀리고 떨어지면 따라오지 않음, `Meadow_C05` 상자를 번짐 0회로 회색 다리 위까지, `Meadow_P01` 상자는 `IsPushable=false`로 꿈쩍 않음.

## 4. 방

**3-12 `Meadow_Start`(튜토리얼 1)** — 동굴 복도, 조사 오브젝트 5개, 세이브 지점, 문 → `Meadow_Start 2`. 천장 구멍(x 2~4) 위의 비밀 방은 능력으로만 간다(보상 없음, 반전 표시 필요). 씬 이름의 공백(`Meadow_Start 2`, 입구 `from_Meadow_Start 2`)은 나중에 바꾸길 권한다(문의 `targetScene`, 입구 ID, 빌드 설정을 같이). `PauseCanvas`를 맵 편집하려고 끄면 커밋 전에 켠다(3-27장).

**3-13 `Meadow_Start 2`(튜토리얼 2)** — 가시덩굴 벽과 나무 레버 터널(위험물 학습), 세이브 지점, 문 셋: 튜토리얼 1, 허브, 동굴(`GatedDoor`, `area_meadow_restored`).

**3-14 `Hub_Village`** — 세로로 긴 방, 가운데 큰 나무를 가지 발판(`platform3`)으로 오른다. 마을(y=0: 튜토리얼 2 문, 화톳불 세이브, 불의 지기, 오두막), 중턱(y=10: 초원 문 → `Meadow_C00`, 분홍 산맥 문은 `area_cave_restored`), 꼭대기(y=26: 최종 문). 꼭대기 사다리는 `FlagGate`가 세 지역 클리어 플래그로 연다(석비 보석). `RoomInfo` 허브(반전 표시 없음). 남음: 텔레포터(사다리가 길다), 봉인이 풀리는 연출, 허브 BGM.

**3-15 임시 방** — 문 하나짜리 임시 방은 이제 없다(`PinkMountain_C01`, `Final_C01`도 3-58장에서 교체했다. 허브에서 오는 도착 입구 `from_Hub_Village`는 그대로). 숲, 산맥 배경 프리팹에 깨진 스크롤 스크립트가 붙어 씬을 불러올 때 "referenced script is missing" 경고가 뜬다(프리팹 원본에서 지워야 없어진다, 시놉시스도 같은 프리팹).

**3-16 슬라임 합류** — 허브 `Slime_Meeting`(`SlimeMeeting`): E → 대사 → 어깨로 날아감 → 플래그와 색 번짐 → 토스트 → 안내. 이미 합류했으면 숨는다. 대사는 임시, 효과음 없음.

**3-17 허브 NPC** — `NpcDialogue`: 대사 묶음(`requiresFlags`, `forbidsFlags`, `lines`, `setFlagAfter`) 중 위에서 처음 맞는 것. 주민 곰돌이(초원), 손전등(동굴), 분홍 담요(분홍 산맥)가 챕터 플래그로 나타나고(`FlagGate`) 인사 → 힌트 → 반복. 불의 지기는 진행도별 대사(챕터 순서 초원 → 동굴 → 분홍 산맥 가정). 대사는 초안. 화톳불(x=3)과 불의 지기(x=4.5)가 가까워 E는 가까운 쪽으로 간다.

**3-18 `Meadow_C01` 긴 회랑** — 226 x 16칸. 아래 길은 가시 열매(`RailSaw_Meadow`) 56개로 즉사, 위 길은 번짐 퍼즐 S1~S7. `RoomCheckpoint` 8곳(`save_meadow_c01_a`~`h`). 왼쪽 문 → `Meadow_C00`, x=34 문 → `Meadow_C02`(고리 1). 오른쪽 끝 문은 3-58장에서 지웠다(사용자가 안쪽을 다시 설계한다).

**3-19 `Meadow_Ability`** — 왼쪽 문은 캠프의 열쇠 문으로 이어진다(3-58장). 번짐 시험 E1(색 계단) → E2(Latch 수정의 승강 발판) → E3(톱날 터널, Hold 수정) → `AbilityPickup_GravityFlip`(x=88.5) → 천장에 매달린 출구(x=94, y=24.5) → `Meadow_Rift`. 반전 표시가 없어 지금은 출구에 못 간다.

**3-20 `Meadow_Rift`와 지역 영구 컬러** — 구간 R1, R2(천장 걷기), R3(터널 앞 수정 + 문) 뒤 틈 방. `RiftPlug`: E → 대사 → 슬라임이 틈을 막음 → 파동 → `restoredFlagId`(`area_meadow_restored`) → 슬라임 복귀. 막으면 그 지역 방이 영구 컬러(`RoomInfo.GreyscaleFactorFor`, 초원 지역인 튜토리얼 포함)이고 허브는 되찾은 지역 수만큼 밝아진다. **퍼즐 판정은 그대로 번짐 기준.** 지름길 문 → 허브 `from_Meadow_C00`. 동굴, 분홍 산맥은 프리팹 `World/Rift/RiftPlug`의 `restoredFlagId`만 바꿔 쓴다. 틈 그림은 초안.

**3-28 갈림길과 퍼즐 방** — `Meadow_C00`(허브 ↔ 회랑, 높은 발판 위에 퍼즐 방 문), `Meadow_P01`(`map1-2` 복제).
- 기존 퍼즐 맵을 방으로 바꾸는 절차: `World/`로 복제 → 안내 슬라임 NPC(`NPCGuideLogic`) 삭제 → `RoomInfo`(점프 보너스 켬, 번짐 금지, 반전 표시 없음, `Cubes Always Pushable` 끔) → 돌아가는 `OpenDoor` → `ClearDoor`에 `PuzzleRoomLink`(해결은 `FlagIds.PuzzleSolved(씬)`, 푼 방은 문이 열린 채) → 구멍 `requiredFlagId`에 슬라임 합류 → 원본 타일을 02_Resources 사본으로(3-33장) → 빌드 설정과 방 검사.
- 함정: `platform3`의 윗면은 루트 y + 0.23(가로 x−0.5 ~ x+2.5), 장식 프리팹(`Tree1/2`, `Bush`, `Rock`, `TreeStump`)은 중심 피벗이다.
- 남음: `P02`~`P04`(`map1-3`~`1-5`), 두 번째 갈림길, 비밀 길, `P01`을 사람이 직접 풀어 보기.

**3-29 동굴(챕터 2) 방 틀** — (지금 구조는 3-64장: 10방을 수직 우물로 다시 지었고 재료는 오두막 열쇠 문이 됐다. 아래는 처음 틀.) `Cave_C01` 야영지, `C02` 거리(윗길/아랫길), `C03` 광장(잠긴 오두막, 지름길 빗장), `P01`~`P03`(재료 `KeyItemPickup`), `Cave_Ability`(빈 능력 슬롯), `Cave_Rift`. 흐름: 재료 3개 → 오두막 `FlagGate` → 갇힌 이 구출(`npc_cave_captive_freed`) → 능력 방 → 틈(`area_cave_restored`) → 허브 지름길. 채울 자리는 `Slots/SLOT_*`. 도구 `Tools/Corgi/Cave/Build Chapter Frame`(있는 씬은 건너뜀), `New Cave Room...`. 남음: 퍼즐, 함정, 그림, 대사.

**3-57 캠프 `Meadow_C00`(고목 쉼터)** (2026-11-29, 봇으로 확인함) — 초원 고리형의 중심 방. 화면 3칸을 구역으로 나눴다.
- 왼쪽(현관): 허브 문(x=10.5, 바닥으로 내림), 표지판. 왼쪽 위 굴(바닥 y=12)에 고리 1 귀환 문(→ `C03`)과 레버, 굴과 바닥을 잇는 `Loop1_Elevator`(x=5.5, 높이 12, 아래에서 대기, `door_meadow_loop1_open`). 고리 1을 마치기 전에는 엘리베이터가 꺼져 있어 굴에 못 간다.
- 가운데(중심): 계단 위 선반에 고리 1 출발 문(→ `C01`)과 열쇠 문 `KeyDoor_MeadowGate`(정의 `KeyDoor_MeadowGate`, Id `meadow_gate`, 열쇠 2개, 뒤에 고목). 선반 아래 굴에 세이브 포인트(x=33.5)와 `P01` 문.
- 오른쪽(고리 2): 출발 문(→ `C05`), 쇠창살(`Loop2_IronGate`, x=54.5) 안쪽에 레버와 귀환 문(→ `C04`)(`door_meadow_loop2_open`). 레버는 둘 다 `One Way` + `On Flag Id`.
- 비밀: 선반의 바닥 반전 표시(x=30.5) → 천장을 걸어 기둥 위를 지나 천장 표시(x=60.5) → 오른쪽 높은 턱(y=11)의 꼬마 우주인. 첫 방문에 열쇠 문에서 코기까지 카메라가 움직이는 `CampIntro`(StoryEvent RoomStart, 한 번만).
- 확인: 방 검사 통과, 플래그 보고서에 두 플래그의 켜는 곳/읽는 곳이 이어짐. 봇으로 전원 전 엘리베이터 정지, 굴 레버(카메라 연출 2.4초), 호출 발판(4.3초에 올라옴), 타고 내려오기(4.7초), 창살 레버(2.4초에 열림)와 통과, 반전 표시 왕복을 확인했다. 미확인: 실제 키보드, 첫 방문 연출 화면, 엘리베이터 깔림.
- 남은 것: 열쇠는 `C03`, `C04` 끝에 `KeyDoorKey` 1, 2번(`C04`의 옛 `DoorKey`는 바꾼다. 방 검사가 "열쇠 1, 2번이 아직 어느 방에도 없다"고 경고한다). 캠프 밖 연결은 3-58장에서 맞췄다.

**3-58 챕터 뼈대: 모든 챕터의 방과 문 연결** (2026-11-29, 방 검사와 플래그 보고서로 확인함) — 사용자가 방 안쪽을 설계하기로 하고, 방(씬)과 방을 잇는 문만 만들었다. 새 방은 평지와 벽, 시작 위치, 문, 역할을 적은 표지판만 있다(캠프의 세이브 포인트, 틈, 지름길 레버는 진행에 필요해서 둠).
- 메뉴 `Tools/Corgi/Rooms/Build Chapter Skeletons`(`ChapterSkeletons.cs`)가 아래 새 방을 만든다. 있는 씬은 건너뛰고 문 하나짜리 임시 방은 교체한다(GUID 유지). 방 만들기는 `CaveRoomScaffold`를 지역별(폴더, 타일, 배경, 조명, `RoomInfo` 지역)로 넓힌 `CaveRoomScaffold.BuildRoom(RoomArea, 씬, 내용)`을 쓴다. 지형 타일: 분홍 산맥 `PinkRock`, 최종 `MeadowStone`(임시 선택).
- **초원**(고리형, 방은 그대로): `C01` 오른쪽 끝(Meadow_Ability로 가던) 문을 지웠다. `C01`↔`C02`↔`C03`→캠프 굴, 캠프→`C05`↔`C04`→창살, `Meadow_Ability` 왼쪽 문 → 캠프 열쇠 문. `C02`~`C05`의 이름 없던 문을 이었다(방 안쪽과 `RoomInfo` 이름, 체크포인트 ID는 그대로).
- **동굴**(수직 우물형): 3-64장에서 지형과 장치까지 다시 지었다.
- **분홍 산맥**(두 길 + 가로대): `C01` 산기슭(세이브) → 윗길 `C02`-`C03`-`C04`, 아랫길 `C05`-`C06`, 가로대 `C02`↔`C05`, `C03`↔`C06`(지금은 양방향, 일방통행은 방 안쪽에서) → `C07` 정상 → `PinkMountain_Ability`(SLOT만) → `PinkMountain_Rift`(틈, `area_pinkmountain_restored`) → 허브 지름길(`from_PinkMountain_C01`).
- **최종**(되짚기): 허브 꼭대기 → `Final_C01` 입구(세이브) → `C02`(초원 장치) → `C03`(동굴) → `C04`(산맥) → `C05` 마지막 방(엔딩 연결은 아직, `SLOT_Ending`).
- 확인: `Validate All Rooms`에서 World 씬 53개 중 시험 씬 밖의 문제는 열쇠 미배치 경고 1건뿐, 플래그 보고서 경고 0건(`area_pinkmountain_restored`의 켜는 곳이 생김). 새 방 두 곳을 찍어 지형, 배경, 문 위치를 확인했다. 미확인: 실제로 문을 지나가 보기(검사는 대상 씬과 도착 입구만 본다).

**3-60 `Meadow_C05` 위층 가시 우리** (2026-11-29, 봇으로 끝까지 확인함) — 오른쪽 문 앞 쇠창살 둘을 위층 레버와 아래층 레버가 하나씩 연다. 두 층은 방 안에서 이어지지 않으므로 두 레버는 `One Way` + 플래그(`door_meadow_c05_upper_gate_open` / `_lower_`)이고 창살은 `Opened By Flag`다. 위층 출구 창살 `IronGate (3)`도 위층 플래그로 열린다.
- 위층(`UpperCage` 묶음): 입구 턱 → 높은 통로(y=18). 래치 수정(→ 가로 덩굴 끔, 이번 방문 동안) + 상자를 가운데 덩굴의 틈으로 밀어 뿌리를 막음(덩굴 전체가 사라짐) → 틈으로 내려가 우리 안 레버 → 일방향 발판 사다리(6칸)로 올라옴 → 회색 다리(번짐 중에만 사라짐)로 틈 건너기 → 홀드 수정으로 오른쪽 덩굴을 끄고 지나감 → 출구 창살 → `Checkpoint_A`.
- 번짐: 상자 옆에서 한 번(수정과 상자를 같이)이면 2회, 따로 하면 3회. 가운데 덩굴은 상자가 틈 바닥 어디에 떨어져도 막히게 틈 가운데(x=−11)로 옮겼고, 틈 바닥 양옆 1칸 턱과 오른쪽 돌벽이 상자를 뿌리 위에 붙잡는다.
- 3-61장 이후 회색 다리가 가운데 덩굴을 막아, 번짐 밖에서는 덩굴이 다리 밑(y=17)까지만 자란다(전에는 통로 위 y=21까지 뻗어 상자를 넣기 전에는 다리를 못 건넜다). 지금은 먼저 건너가도 출구 창살이 닫혀 있어 얻는 게 없다. 번짐 중(다리가 사라짐)과 상자로 뿌리를 막은 뒤는 전과 같다.
- 3-62장 이후 상자는 번짐 없이 다리 위까지 밀어 둘 수 있다. 다리가 번짐 중에만 사라지므로 뿌리에 떨어뜨리는 데는 여전히 번짐이 필요하다(봇으로 확인: 번짐 0회로 다리 위 → 번짐 1회로 뿌리, 덩굴 0).

**3-63 초원 `C00`~`C05` 문 입구 ID** (2026-11-30, 방 검사로 확인함) — 캠프처럼 문이 많은 방은 비워 두는 `from_{씬}` 규칙이 헷갈려서 모두 직접 적었다. 규칙은 `level-design-guide.md` "문과 입구": 입구 ID `{방 코드}_{번호}`(왼쪽 → 오른쪽, 같은 세로줄은 위 → 아래, 옮겨도 그대로), 문에는 짝 문의 ID. 사용자가 먼저 쓴 `C00_1/2`, `C03_1/2`, `C05_1/2`가 이 순서와 맞아 그대로 뒀다.
- 연결: `C00_1`↔`C05_1`, `C00_2`↔`C05_2`, `C00_4`↔`C03_2`, `C00_6`↔`C01_1`, `C01_2`↔`C02_2`, `C02_1`↔`C03_3`, `C03_4`↔`C04_1`, 허브 → `C00_5`(→ 허브는 `from_`), 능력 방 → `C00_7`(열쇠 문). 바뀐 도착: `C00_2`는 `C05` 오른쪽 문 → `C05_2`, `C03_2`는 `C00_3` → `C00_4`(둘 다 반대쪽 문이 이미 그 짝을 가리키고 있었다).
- 짝이 없어 정하지 못한 것(방 검사 오류): `C00_3`(→ `C03_4`로 둠, `C03_4`의 짝은 `C04_1`), `C03_1`(대상 씬 없음), `C04_2`(→ `C00`, `C00`에 `C04` 문이 없다), `C05_3`(→ `C03`, `C03`에 `C05` 문이 없다), `P01`의 두 문(→ `C00`, `C00`에 `P01` 문이 없다).
- `C01`~`C05`의 `Checkpoint_A` ID는 모두 `C01`에서 복사한 `save_meadow_c01_a`다(방마다 따로라 동작은 한다).
- Room Builder의 열린 문, 조건부 문, 열쇠 문은 놓을 때 자식 `Entrance`에 다음 번호(`RoomBuilder.NextDoorId`, 쓴 번호 중 가장 큰 값 + 1)를 넣고 콘솔에 알린다. 확인: `C05`에서 차례로 `C05_4`, `C05_5`, `C05_6`.

**3-64 동굴(챕터 2) 전체 구조: 수직 우물** (2026-11-30, 방 검사, 플래그 보고서, 봇으로 문과 낙하를 모두 지나 봄) — `map-structure-ideas.pdf`의 동굴 추천(C 수직 우물 + D 수집 광장, 양념 H 떨어져 들어감)대로 10방의 지형과 진행 장치를 다시 지었다. 퍼즐과 위험물은 처음에 `Slots/SLOT_*` 자리만 두었다가 3-67장에서 채웠다. 방은 모두 왼쪽 위에서 들어와 오른쪽 아래로 나가 "내려가는 곳"으로 기억되게 했고, 아래로 떨어지는 길은 모두 한쪽 방향이다.
```
[튜토리얼 2] ─ C01 입구 위층 ── 빗장 문(→C03) · 승강기 문(→C05 꼭대기)   ← 둘 다 처음엔 반대편에서 잠김
                 │ 균열 바닥(낙하, 못 돌아감)
               C01 아래 굴(화톳불) → C02 망자의 거리(지붕 윗길 / 거리 아랫길)
                                       ├ 지붕 끝 → 거리 → C03 광장(화톳불, 빗장, 오두막 열쇠 문)
                                       └ 거리 끝 균열 바닥 → 구덩이 문 → P03 꼭대기 ─┐
               C03 회랑: P01(열쇠1) ─뒷문→ P02 높은 턱, P02(열쇠2), P03 문(안쪽 레버로 열림) ←┘(열쇠3)
               C03 오두막 열쇠 문(열쇠 3개) → C04 오두막 안(갇힌 이 대화 → 뒷문 창살) → 갱도 지그재그 낙하
               → C05 우물 바닥: 레버 → 승강기 28칸 → 꼭대기 문 → C01 위층 / 오른쪽 문 → 능력 방 → 틈 → 허브
```
- 재료 3개(`KeyItemPickup` + 오두막 `FlagGate`)를 열쇠 문으로 바꿨다: 정의 `KeyDoor_CaveHut`(Id `cave_hut`, 열쇠 3개, "오두막 열쇠"), 문은 광장 오두막(→ `C04`), 열쇠는 `P01`~`P03` 끝. 열쇠를 얻으면 광장의 문을 보여 준다. 갇힌 이는 `C04`의 오두막 안으로 옮겼고, 말을 걸면 `npc_cave_captive_freed`가 뒷문 쇠창살(`Opened By Flag`)을 연다. `FlagIds.ItemCavePartA/B/C`는 지웠고 `DoorCaveP03GateOpen`(`door_cave_p03_gate_open`)을 더했다.
- 지름길 둘: 광장 빗장(`door_cave_shortcut_open`) → `C01` 위층, 우물 바닥 레버(`door_cave_well_shortcut_open`, 엘리베이터 `Powered By Flag`) → 승강기 → `C01` 위층. `C01`에 떨어진 뒤에는 이 둘 중 하나를 열어야 동굴 밖(튜토리얼 2, 허브)으로 나간다. 승강기 문으로 내려오면 바닥판은 아래에 있으니 위층 호출 발판으로 부른다.
- 문 입구 ID는 3-63장 규칙(`C01_1`~`C01_4`, `C02_1`~`3`, `C03_1`~`6`, `C04_1/2`, `C05_1`~`3`, `P01_1/2`, `P02_1/2`, `P03_1/2`, `Ability_1/2`, `Rift_1/2`)이고 문마다 짝 문의 ID를 적었다. 튜토리얼 2의 동굴 문은 `C01_1`로 고쳤다. 틈 방의 허브 지름길은 그대로 `from_Meadow_Start 2`. 동굴 방 전역 조명은 튜토리얼 2와 같은 0.4.
- 도구: `CaveRoomScaffold`가 10방을 만든다(`Build Chapter Frame`은 있는 씬을 건너뜀). 이 틀로 덮어쓰는 `CaveRoomScaffold.RebuildRoom(씬)`/`RebuildChapterFrame()`은 손으로 고친 방이 사라져서 메뉴에 두지 않았다. `ChapterSkeletons`에서 동굴 항목은 뺐다.
- 봇 확인: 균열 바닥 낙하(→ 굴 y=0), `C02` 지붕 틈 2칸·균열 지붕·틈을 점프로 건너 출구, 거리 균열 → 구덩이 → `P03` → 선반 2번 낙하 → 레버 → 창살 통과 → 광장 회랑, 빗장 → `C01_2` ↔ `C03_2`, 열쇠 문 → `C04_1`, 갇힌 이 대화 → 창살 열림 → 낙하 4번 → `C05_1`, 레버 → 승강기 상승 → `C01_3`, 튜토리얼 2 왕복(`C01_1`), 승강기 문으로 내려와 호출 발판 → 하강, `P01` 계단 → 뒷문 → `P02` 턱 → 열쇠 자리. 미확인: 열쇠를 실제로 주워 문을 보여 주는 연출(열쇠 플래그를 미리 켜고 봤다), 틈 방(배치는 그대로). 능력 방은 3-66장에서 시험장으로 다시 지었다.

**3-65 방 기억: 장치는 문으로 나갔다 와도 그대로** (2026-11-30, 봇과 EditMode 테스트로 확인함) — `Meadow_C03` 가운데 가시덩굴(y=2.5, 방 전체 폭)은 아래층 왼쪽(캠프 문 `C03_2`, 열쇠)과 왼쪽 굴(`C05` 문 `C03_1`)을 막는데, 방에 다시 들어오면 레버가 처음 상태라 덩굴이 되살아나 챕터가 막혔다. 사용자 결정으로 **장치만, 모든 탐험형 방에 자동으로** 기억한다(상자는 퍼즐이 영영 막힐 수 있어 기억하지 않는다).
- `RoomDeviceMemory`(`Room/`): 문으로 나갈 때(`LoadRoomRoutine`, 씬을 바꾸기 직전)와 세이브 포인트에서 저장할 때 방의 `IRememberedDevice`를 기록하고, 방을 불러올 때(`sceneLoaded`, Awake 뒤 Start 전) 되돌린다. 죽음, R은 기록하지 않으므로 마지막 기록(보통 들어올 때)으로 돌아간다. `RoomInfo` 없는 씬(`Last/`)은 하지 않는다.
- 기억하는 것: `PowerSwitch`(켜짐/꺼짐, 따르는 덩굴·창살·톱날도 Start 신호로 따라온다), `Elevator`(어느 끝, 움직이는 중이면 가는 끝, 바로 그 끝에 놓는다), `ColorCrystal` Latch(켜짐). 꺼진 채 Awake 전인 장치는 값을 받아 두었다가 Awake에서 반영한다.
- 저장: `Corgi.Core`의 `RoomDeviceStates`가 GameFlags에 `room:{씬}/{이름 경로}#{종류}` 플래그(처음 상태와 다를 때만, 같아지면 지움)로 남겨 세이브 파일에 함께 들어간다. 경로는 같은 이름 형제를 `[n]`으로 구분한다. **장치나 부모 이름을 바꾸거나 옮기면 그 기억이 풀린다.** 테스트 `RoomDeviceStatesTests`.
- 다른 방에 영향을 주는 것(지름길 문, 다른 방 창살·엘리베이터)은 그대로 레버의 `On Flag Id`. 그 김에 `One Way`를 "처음 상태에서 한 번만 당기는"으로 넓혔다(켜진 채 시작하는 레버도 잠긴다, 기존 `One Way` 레버는 모두 꺼진 채 시작이라 동작이 같다). 처음에 C03 레버에 넣었던 플래그(`door_meadow_c03_vine_off`)는 방 기억으로 바꾸며 지웠다.
- 퍼즐 영향: `Meadow_C05` 위층의 래치 수정(가로 덩굴 끔)과 `Meadow_Ability` E2 래치 수정은 이제 나갔다 와도 켜져 있다. `KeyDoorVision`으로 문 방에 다녀와도 열쇠 방의 장치는 그대로다(상자는 처음으로).
- 확인(봇): C03 레버 당김 → C00으로 나감 → C03에 다시 들어와 덩굴 꺼짐, 레버를 되돌린 뒤 방 다시 불러오기(죽음과 같음) → 덩굴 꺼짐(들어올 때 상태), 캠프 `Loop1_Elevator`를 위로 보낸 뒤 나갔다 오면 위 끝(바닥판 y=12, 전원 없이도), `Meadow_Ability` 래치 수정 켜고 나갔다 오면 켜짐. EditMode 207개 통과, 플래그 보고서 경고 0. 미확인: 세이브 포인트 저장 후 이어하기, 실제 키보드.

**3-66 `Cave_Ability` 시험장** (2026-11-30, 봇으로 세 시험을 끝까지 지나 봄) — 사용자가 "튜토리얼 급"이라 해서 다시 지었다(116 x 14, 천장 y=10). 앞으로만 가는 방이고(돌아가는 길은 틈 방의 허브 지름길) 시험마다 체크포인트(번짐 다시 참)가 있다. 만드는 코드는 `CaveRoomScaffold.BuildAbility`(설명은 그 주석), 장치 도우미 `FlipPad`, `Cube`, `Barrier`, `Saw`, `ColorPlatform`, `GrayWall`, `PoweredGate`, `Crystal`을 더했다.
- 시험 1 "상자는 함께 떨어진다"(반전 + 상자 두 종류 + 천장에서 내려오는 전기 x=24): 천장에 붙은 상자만 전기를 끝까지 막는데 반전을 따르는 상자가 안 따르는 상자 뒤에 있다. 천장에서 따르는 상자를 앞으로 옮기고(돌아오는 천장 표시 x=12) 둘을 x=25 턱까지 민 뒤 다시 뒤집는다. 천장 홈(x 21..22)이 천장에서 바로 미는 지름길을 막는다. 순서를 틀리면 R.
- 시험 2 "빛은 세 번"(번짐 3회): 보이지 않는 발판 구덩이(바닥 전기) → 수정 문(Hold) → 천장 전기를 막고 있는 회색 벽(x=62, 번짐이 닿으면 사라져 전기가 쏟아짐: 문을 지나 멈추거나 번짐을 끈다) → 세로 색 발판이 갱도 위 전기를 끊는 동안 떨어진다. 구덩이와 문을 번짐 하나로 하면 1회 남는다.
- 시험 3 "상자를 천장 홈까지"(반전 + 번짐 + 상자 + 톱날): 뒤집어 천장에서 상자를 밀고, 번짐 발판으로 천장 구멍(위에 전기)을 건너 홈(x=87, 뒤 천장 턱 x=88)에 끼우면 천장~바닥 전기가 끊긴다. 천장 톱날은 움푹한 곳(x 94..95)에 숨어 보낸다. 바닥 턱(x=79)이 바닥으로 나르는 것을 막는다. 끝에 틈 문(챕터 2는 능력을 주지 않는다, 8장. 능력 자리 SLOT과 임시 표지판은 지웠다).
- 봇으로 찾아 고친 것: 1칸 홈은 민 상자가 미끄러져 건넌다(시험 1은 2칸 홈, 시험 3은 홈 뒤에 턱). **반전 표시가 타일을 대신하면(타일을 비우고 표시 블록) 경계 모서리에 코기가 걸려 멈춘다**: 이 방은 타일을 두고 표시를 겹친 뒤 표시의 콜라이더를 껐다(서 있는지는 크기로 계산해 그대로 동작). 다른 방의 표시도 걸리면 같은 방법으로 고친다. 회색 벽은 번짐 반경 4~4.9 어느 값에서도 바닥에서 닿게 낮췄다(2026-11-30에 4칸으로 확정).
- 확인: 실제 입력으로 시험 1(순서 바꾸기 → 턱 → 천장 건너기), 시험 2(번짐 3회, 구덩이, 문, 회색 벽 앞에서 멈춤, 방패 낙하), 시험 3(상자 나르기 → 홈 → 톱날 피하기 → 천장 표시) → 알코브. 지름길 막힘(천장에서 민 상자는 홈에 빠짐), 순서를 틀리면 전기가 안 끊김, 번짐을 켠 채 회색 벽 밑으로 달리면 죽음. 방 검사 문제 0. 미확인: 사람 손으로 하는 난이도, 시험 2 구덩이의 1칸 틈은 봇이 한 번 떨어졌다(점프 타이밍).

**3-67 동굴 나머지 방의 퍼즐** (2026-11-30, 봇으로 방마다 새 구간을 지나 봄) — 사용자가 "전체 맵을 다 만들어 보고 나중에 직접 플레이"하기로 해서 `SLOT_*` 자리를 채웠다. 방마다 시험장(3-66장)의 기술 하나를 먼저 배우게 했다. C03(광장), C05(승강기)는 그대로.
- C01 아래 굴: 상자를 턱(x=37)까지 밀어 천장 기둥 전기(x=36) 자리에 두고 뒤집는다. C02: 윗길은 지붕 톱날을 지붕 홈(x 37..38)에 숨어 피하고, 아랫길은 회색 벽 문(x=34) 뒤 매달린 회색 벽(x=40) 함정. C04 갱도: 선반 2는 선반 1 밑면을 거꾸로 걸으며 밑면 톱날을 움푹한 곳에서 피하고, 선반 3은 번짐 다리 + 수정 문, 선반 4는 톱날 홈, 바닥은 상자를 밑면으로 날라 홈(x=24)에 끼운다.
- P01: 바닥에서 솟는 전기(x=24)는 바닥에 남는 상자(반전 무시)만 막는다. 앞의 따르는 상자를 천장에서 뒤로 옮겨 순서를 바꾼다(시험 1의 반대). P02: 번짐 다리 + 수정 문 + 턱 밑 회색 벽 함정. P03: 번짐 방패로 갱도(x 16..19) 낙하 + 바닥 톱날 홈 둘. 틈: R1 천장 톱날 달리기, R2 다리와 함정, R3 무너지는 디딤돌(3칸, 틈 2칸 이하).
- 봇으로 찾아 고친 것: 2칸 디딤돌은 가장자리에 걸려 너무 가혹해 3칸으로, R3의 마지막 틈이 3칸이던 것을 2칸으로. 열쇠를 주우면 문 방(광장)을 다녀오는 연출이 실제로 동작함(P01·P02·P03).

**3-68 분홍 산맥 9방** (2026-11-30, 봇으로 확인함) — `CaveRoomScaffold.Mountain.cs`(`RebuildChapterRoom`, 메뉴 없음). 윗길은 오르기, 아랫길은 용암 굴. 두 길 끝의 봉화(`door_pinkmountain_upper/lower_beacon_lit`)가 정상(C07)의 쇠창살 둘을 열고, 정상의 레버(`door_pinkmountain_summit_shortcut_open`)가 산기슭(C01)으로 가는 지름길을 연다(한 길을 마치고 다른 길로). 봉화는 손으로 켤 수 없고 그 방의 상자를 끝까지 가져와야 켜져서(3-76장) 정상에서 거꾸로 들어와도 못 켠다. **C02~C07, 시험장, 틈은 3-77장에서 불꽃과 빛 중심으로 다시 지었다**(아래 설명 중 C01 밖은 옛 모습).
- 새 장치: 용암(`Ctx.Lava`, KillTilemap에 LavaPool), 쿵쿵이(`Ctx.Crusher`. **중력 방향으로 찍는다**: 뒤집히면 천장의 것은 그대로, 바닥의 것은 위로 찍는다. 그 줄에 코기가 보일 때만 찍고(사이에 지형, 상자가 있으면 감지 안 함, 3-74장) 단단한 것(상자)에 막힌다. 3-75장부터 상자 없이는 못 지나간다), 꽃 점프대(`Ctx.BouncePad`, 꽃 윗면 + 3.3).
- C01 맛보기(용암, 쿵쿵이 밑에 놓인 상자, 꽃), C02 꽃 셋으로 오르기, C03 낮은 굴 쿵쿵이를 상자를 앞세워 지나기 + 레버 승강기, C04 거꾸로 천장에서 반전 상자를 밀며 바닥 쿵쿵이 지나기(번짐 다리로 상자째) → 윗길 봉화, C05 용암 굴(쿵쿵이마다 밑에 상자, 구덩이 넷), C06 상자 방패 + 용암 위 번짐 다리로 상자 나르기 → 상자를 디딤돌로 아랫길 봉화, C07 정상.
- 시험장: 시험 1 거꾸로 상자 방패(천장까지 2칸뿐인 바닥 쿵쿵이), 시험 2 꽃 위를 오가는 톱날을 피해 튕겨 오르기(3-75장, 처음에는 쿵쿵이를 꾀는 시험), 시험 3 상자를 천장으로 날라 쿵쿵이 둘을 막고 번짐 다리를 건너 홈에 끼우기. 틈: 상자를 밀며 쿵쿵이 둘(R1), 톱날을 피해 꽃 오르기(R2), 상자 방패 굴(R3).
- 봇으로 찾아 고친 것: 꽃은 기둥 끝에 두면 지나쳐 용암에 빠진다(꽃 뒤로 2칸 이상 발판), 턱은 꽃 윗면 + 2 이하, 꽃에서 턱까지 2.5칸. **내려오는 천장 표시 바로 뒤에서 천장이 끊기면 지나친 코기가 더 높은 천장으로 떨어져 갇힌다**(여유를 두었다). 확인 못 한 것: 틈 방(구간 모양은 다른 방에서 확인), C01.

**3-69 최종 지역 5방(되짚기)** (2026-11-30, C02·C05를 봇으로 지나 봄) — 같은 파일. 입구(C01, 상자를 밀며 쿵쿵이 둘 + 회색 벽 문, "돌아올 수 없다") → C02 초원(번짐 다리, 수정 문, 회색 벽 함정, 꽃 둘과 번짐 발판) → C03 동굴(동굴 시험장 시험 1·3과 같은 모양) → C04 산맥(산맥 시험장 시험 1·2와 같은 모양 + 상자를 밀며 쿵쿵이 둘) → C05 마지막 방(다리와 함정 → 거꾸로 상자 방패 + 홈, 끝에 `SLOT_Ending`). 앞으로만 간다. `ChapterSkeletons`의 산맥·최종 정의는 지웠다(지금 만들 방 없음).

**3-70 점프력 12와 큰 톱날** (2026-11-30, 봇으로 확인함) — 사용자가 `PlayerOrigin`의 `_baseJumpForce`를 9 → 12로 올렸다(정점 1.29 → 2.33칸, 가로 3.0 → 약 4.1칸). 톱날을 점프로 넘지 않게 `RailSaw.bladeScale`(그림, 죽는 반경, 상자 감지, 레일 끝 여유를 함께 키움)을 더해 동굴·산맥 프리팹을 2(지름 3칸, 죽는 범위가 면에서 0.26~2.74칸)로 했다. 초원 가시 열매는 1 그대로(점프로 넘는다. 키울지는 사용자가 정한다).
- 동굴 계열 톱날 7개(`Cave_C02`, `C04` 둘, `P03`, `Ability`, `Rift`, `Final_C03`)는 칼날 중심을 면 ± 1.5로 옮기고 레일을 양끝 0.5칸씩 줄였다(죽는 범위 끝은 전과 0.12칸 차이). 봇: 제자리·달려들며 26가지 타이밍 모두 닿음(바꾸기 전 크기는 9가지에서 넘었다), 홈 8곳은 한 왕복 내내 안전.
- 점프가 높아져 뚫린 곳 셋을 고쳤다(`RebuildChapterRoom`으로 다시 짓고 나머지 오브젝트·타일이 그대로인지 비교, 봇으로 확인): `PinkMountain_C06` 봉화 턱 2 → 3칸(상자 자리 x=45 위의 굴 천장을 비움. 상자 없이는 못 올라 정상에서 들어와도 못 켠다), `PinkMountain_C04` 천장 구멍 3 → 6칸(발판 둘, 뒤 쿵쿵이 둘을 3칸씩 밂), `Final_C02` 끝 틈 3 → 6칸(발판 둘). 새 기준(가이드 4장): 코기를 막는 턱 3칸 이상(상자가 닿으면 4칸), 다리 없이 못 건너야 하는 틈 5칸 이상.
- 남은 것: 산맥 시험장 시험 2와 `Final_C04` B는 시험 1의 상자를 끌고 오면 상자 + 점프로 첫 턱(3칸)을 꽃 없이 오를 수 있다(확인 안 함). 초원 방과 허브는 점검하지 않았다. 경로형 `RailSaw/path/RailSawPath_Cave/_Mountain`도 2로 맞췄다(산맥 것은 `Test_PathHazards`에만 있고 그 자리는 다시 보지 않았다).

**3-71 발판 스위치** (2026-11-30, 봇으로 확인함) — `PressurePlate`(`Entity/Power/`): 상자("Cube" 태그, 기본은 코기도)가 올라가 있는 동안만 눌려 `Targets`(`PowerTargets`)에 신호를 보낸다. 기본은 눌린 동안 전원 끔(톱날·전기벽·쿵쿵이 멈춤), `Power While Pressed`면 눌린 동안 전원 켬(문, 쇠창살), `Player Can Press`를 끄면 상자만. 폭 2칸, 바닥에 묻힌 판이라 충돌체가 없고(판 위 0.4칸 영역을 센다, 뗄 때 0.1초 여유) 천장은 180도. 방 기억은 하지 않는다. 쿵쿵이(`GravityCrusher`)를 `IPowerable`로 만들었다(꺼지면 어둡고 새로 찍지 않음, 기본 켬이라 `Last/`는 그대로).
- 그림 `make_pressure_plate.py`(32x6, 피벗은 바닥 윗면 선), 프리팹 메뉴 `Corgi/Setup Pressure Plate`(`Puzzle/PressurePlate/`), Room Builder "퍼즐 장치 (새로 만든 것)"(놓으면 x를 정수로, y를 Scene 뷰 가운데 아래 지형 타일 윗면으로 맞춘다. 바닥 타일 속이면 3칸 안의 윗면), 시험 씬 `Test_PressurePlate`(빌드 등록, 방 검사 통과).
- 봇: 상자를 밀어 올리면 톱날 정지(칼날 이동 0)·전기벽 꺼짐·쿵쿵이 꺼짐(제자리 그대로) 후 지나가도 죽지 않음, 코기만 올라서도 눌리고 내려오면 되돌아옴, 상자 전용 발판은 코기로 안 눌리고 상자로 쇠창살이 4칸 다 열림, 천장 발판(180도)은 뒤집힌 코기와 따르는 상자로 눌림. 미확인: 실제 키보드, 실제 방에는 아직 없음.

**3-72 포탈은 색이 닿아야 작동** (2026-11-30, 봇으로 확인함) — `Portal`(`Puzzle/Teleport/Portal.cs`, 기존 코드는 그대로 두고 덧붙임): 탐험형 방(`RoomInfo` 있음)에서는 들어가는 포탈 자리의 `ColorWorld.AmountAt`이 `colorThreshold`(0.5, 번짐 판정선)를 넘을 때만 보낸다. 회색 포탈에 들어온 것은 기다리게 두고(나가면 뺀다) 색이 닿으면 `FixedUpdate`에서 보낸다(가만히 서 있으면 물리 몸이 잠들어 `OnTriggerStay2D`가 오지 않는다). 반대편에서 막 넘어온 것(쿨타임 중)은 기다리게 두지 않아 되돌아가지 않는다. 나오는 포탈은 색이 없어도 된다. `requireColor`(기본 켬)로 끈다, `RoomInfo` 없는 `Last/`(map2-3~2-10, map3-6)는 그대로.
- 봇(`Cave_C02` 거리에 실행 중 임시 배치): 회색 포탈 안 0.8초 그대로 → 그 자리에서 번짐을 켜면 이동 → 도착 뒤 1.5초 되돌아가지 않음, 번짐 켜고 걸어 들어가면 이동, 번짐 없이는 지나감, `RoomInfo`를 끄면 색 없이 이동. 탐험형 방에는 아직 놓은 포탈이 없다(사용자가 `Cave_C02`에 놓는 중).

**3-73 동굴 색 발판** (2026-11-30) — `Puzzle/ColorProps/ColorPlatform_Cave`: 청록 광석이 박힌 푸른 암반 그림의 색 발판. `ColorPlatform` 프리팹을 복사해 그림만 바꿔서(`ColorPropsSetup.BuildCaveColorPlatform`, `Setup Color Props`도 이어서 만든다) 레이어, 충돌(2.95 x 0.65), 번짐 반응, 회색일 때 투명도 0이 같다. 그림은 `make_color_props.py`의 `make_color_platform_cave`(윗면·몸통 줄이 초원 것과 같다). Room Builder "색 번짐 사물"에 있다. 동굴 방의 색 발판 15개(`Cave_Ability` 5, `C04` 2, `P02` 3, `P03` 1, `Rift` 3, `Final_C03` 1)를 모두 바꿨다(`ReplacePrefabAssetOfPrefabInstance`. 위치, 회전, 부모, 순서는 그대로이고 이 함수가 바꿔 버린 이름은 되돌렸다). `CaveRoomScaffold`도 동굴 방(`Ctx.UseCaveColorPlatform`, 기본은 동굴 지역)과 `Final_C03`에는 동굴 발판을 놓는다.

**3-74 쿵쿵이는 벽 너머를 보지 않고 상자가 막아 준다** (2026-11-30, 봇으로 확인함) — `GravityCrusher`(`Hazards/GravityCrusher/`). ① 감지 광선(쿵쿵이 가운데 줄, 면에서 0.02칸 띄워 시작)에 코기보다 먼저 단단한 것(트리거가 아닌 충돌체: 지형, 상자, 벽, 색 사물)이 닿으면 감지하지 않는다. 전에는 `detectLayer`(Player)만 봐서 `Cave_P01`처럼 벽 아래층 통로의 코기에게도 찍어 벽만 때렸다. ② 찍는 걸음(초당 20칸, 물리 한 번에 0.4칸)에 상자와 코기가 함께 걸리면 전에는 코기부터 죽였다(상자 0.98 - 코기 0.73 = 0.25칸 차이라 시작 높이에 따라 약 3번에 1번). 이제 막는 것보다 먼저 닿는 코기만 찍힌다. 코기 몸에 붙은 다른 충돌체(어깨 슬라임 등)는 막는 것으로 치지 않는다. `Last/` 맵에도 적용되지만 바뀌는 것은 "찍어도 막는 것에 막혀 코기에 닿지 않는" 경우뿐이다. 봇(`Cave_P01` 사용자의 쿵쿵이): 벽 아래 통로 1.8초 찍지 않음, 위층 바로 밑 0.02초에 감지, 상자 옆 10가지 시작 높이 모두 상자 위에서 멈추고 생존, 상자 없으면 죽음. 같은 자리에서 시작 높이 40가지를 계산하면 옛 코드 13번 죽음, 새 코드 0번.

**3-75 쿵쿵이는 상자 없이는 못 지나간다** (2026-11-30, 봇으로 확인함) — 사용자 결정: 쿵쿵이를 넣은 곳은 언제나 상자를 걸림물로 써야 지나간다(달리기, 꾀기 금지). `GravityCrusher.requireBlocker`(기본 켬, 탐험형 방에서만): ① 찍는 폭 전체(1.53칸)를 광선 5줄로 감지(줄마다 벽 너머는 안 봄) ② 감지한 코기까지 `maxReachTime`(0.2초) 안에 닿게 속도를 올린다(코기가 밑을 달려서 빠져나가는 데 약 0.37초) ③ 빈 바닥을 찍었으면 올라가는 중에도 다시 찍는다 ④ 코기가 밑에 있는데 걸림물이 막아 살아남았으면 코기가 밑을 벗어날 때까지 다시 찍지 않는다(상자를 밀며 지나가는 동안 상자가 먼저 빠져나가도 안전). `Last/`는 예전 동작(가운데 줄, 돌아가는 동안 안 찍음). 봇(`Cave_P02`에 실행 중 임시 배치): 상자를 밀어 높은(바닥 위 6.7칸)·낮은(2칸) 쿵쿵이 밑을 지남 → 한 번 찍고 생존, 상자 없이 달리기 → 6.7칸(속도 30)·12칸(속도 56) 모두 죽음, 발만 넣었다 빼서 빈 바닥을 찍게 한 뒤 올라가는 동안 달림 → 다시 찍혀 죽음, 판 밑의 코기 → 찍지 않음. **방 고침(사용자 결정, `RebuildChapterRoom`으로 다시 짓고 그 밖의 오브젝트와 타일이 그대로인지 비교함)**: 달리기 구간은 상자 구간으로 — `PinkMountain_C01`과 `C05`는 문이 양쪽에 있어 쿵쿵이마다 **바로 밑에 상자를 놓아** 어느 쪽에서 와도 밀고 지나간다(`C05` 구덩이는 쿵쿵이 밑을 벗어날 만큼 민 상자가 빠지지 않게 쿵쿵이 밑 가장자리에서 2칸 이상 떨어뜨림). `C04`는 반전 표시 옆에 반전 상자를 두고 매달린 쿵쿵이 둘(상자를 못 넘기는 턱)을 뺐다. 틈 R1, `Final_C01`, `Final_C04` C는 앞으로만 가는 방이라 시작에 상자 하나(상자가 지나는 길의 구덩이는 지움). 꾀기 구간 셋(시험장 시험 2, 틈 R2, `Final_C04` B)은 쿵쿵이를 빼고 **꽃 위를 가로로 오가는 톱날**(`FlowerSaws`: 칼날 중심 = 꽃이 놓인 면 + 4, 레일 5칸, 오른쪽 끝은 내려설 턱에서 1.5칸 앞)로 바꿨다: 서 있으면 안 닿고 튕겨 오르는 길에만 걸린다. 산맥 톱날 그림(`Ctx.UseMountainSaw`). 봇: 새 구간 모두(C01 양방향, C05 양방향, C04 천장 → 봉화 턱, 틈 R1, `Final_C01`, `Final_C04` C, 꽃 셋은 톱날이 왼쪽 끝일 때 튕겨 두 턱 모두 내려섬, 번짐 2회 사용) 죽지 않고 지나감, 쿵쿵이는 모두 상자 위에 한 번씩만 찍음. 톱날이 꽃 위에 있을 때 튕기면 죽음. 기존 상자 구간(`C03`, `C06`, 시험장 시험 1·3, 틈 R3, `Final_C04` A, `Final_C05` B)도 새 규칙에서 지나감. 방 검사: 산맥·최종 방 문제 0.

**3-76 불꽃과 빛 장치: 옛 반중력 스위치 대신 전원 장치를 켠다** (2026-11-30, 시험 씬과 봇으로 확인함) — `Last/` 3챕터의 불꽃(`VolcanoFlame`)과 레이저(`LaserGroup`)는 반중력 스위치를 코기 대신 멀리서 켜는 장치였다. 반중력 스위치가 없어진 탐험형 방에서는 같은 역할로 **전원 장치(레버 → 문, 쇠창살, 승강기, 빛 대포)와 봉화**를 켠다. 분홍 산맥 윗길은 빛, 아랫길은 불꽃이다.
- 불꽃(`SurfaceCrawler`): 지형과 상자 겉면을 돌며 닿을 때마다 레버를 켜고 끈다(박자 장치, 원래 코드 그대로 `PowerSwitch`도 눌렀다). 떠 있는 바위(다른 지형에서 2칸 이상)에 놓고, 띠가 겉면에서 1칸이라 바위 밑면을 바닥 + 2 이상에 두면 걸어서 지나고 뛰면 닿는다. 탐험형 방에서는 타던 면이 사라져 0.4초 길을 잃으면 처음 자리에서 다시 돈다(`lostRespawnSeconds`).
- 빛: 빛 대포(`LaserEmitter`, `IPowerable`)가 금색 빛줄기(`Puzzle/LightBeam/LightBeam`, 옛 `laser.prefab`의 변형으로 그림만 바꿈. 전기벽의 하늘색과 구별)를 쏘고, 빛 받이(`LaserReceiver`, Hold/Latch, Latch는 방 기억)가 Targets를 켠다. 빛을 받는 대상은 `ILaserTarget`(옛 `SwitchLogic`도). 탐험형 방의 빔은 표지판·레버 같은 트리거를 지나가고, 색이 닿지 않은 포탈은 넘지 않는다(`Portal.IsColorReady`). 코기는 다치지 않는다. `Last/`는 예전 그대로.
- 봉화(`Beacon`): 불꽃이나 빛이 닿으면 타오르고 플래그를 켠다. 코기는 E로 못 켠다(안내 문구). 매달린 봉화는 전원(발판)이 들어오면 사슬로 내려온다. 프리팹 `Puzzle/LightBeam/`(메뉴 `Corgi/Setup Light Beam Devices`, 그림 `make_light_beam.py`), Room Builder, 방 생성 도우미 `Ctx.Fireball`/`FireLever`/`LightEmitter`/`LightReceiver`/`Beacon`/`HangingBeacon`/`PressurePlate`, 시험 씬 `Test_LightAndFire`(`CaveRoomScaffold.BuildLightFireTestRoom`).
- 산맥: C03 상자 → 발판 → 빛 대포 → 받이(래치) → 승강기(가로대로 들어오면 받이를 켜기 전에는 못 올라간다), C04 반전 상자를 천장 발판에 → 빛 대포 → 윗길 봉화, C05 끝(방 60칸) 불꽃 박자 쇠창살(약 2.4초마다), C06 끝(60칸, 봉화 턱은 지움) 상자 → 발판 → 매달린 봉화가 내려와 불꽃에 닿음, 시험장 시험 4(127칸) 상자를 구덩이에 떨어뜨려 빛을 잇고 불꽃이 켜고 끄는 빛 대포의 박자에 쇠창살 통과, 틈 R4(100칸) 선반 위 상자를 떨어뜨려 빛을 가리면 전기벽이 꺼짐(선반 위에 불꽃). 방 바깥으로 이어진 문과 입구 ID는 그대로다.
- 봇 확인: 시험 씬 네 구간, C03(승강기로 위층), C04(봉화와 플래그, 천장 표시로 턱), C05(창살이 열리자 0.8초에 통과, 바위 밑 걷기 안전), C06(봉화가 1.5칸 내려와 불꽃에 닿음, 플래그), 시험 4·R4(사망 0). 다시 지은 방은 그 밖의 오브젝트와 타일이 그대로인지 비교했다. 방 검사·플래그 보고서 문제 없음. 미확인: 사람 손 난이도, 실제 키보드, 옛 `map3-*`의 불꽃과 레이저(코드상 동작은 같다), 회색 벽이 빔을 막다가 번짐에 사라지는 것.

**3-77 분홍 산맥 다시 짓기: 불꽃과 빛이 주인공** (2026-11-30, 방마다 봇으로 끝까지 지나 봄) — 사용자 결정으로 쿵쿵이와 꽃은 조연(C01, C02 꽃 둘, C04 쿵쿵이 둘, 시험장 시험 1 쿵쿵이 셋)으로 줄이고 방 뼈대(문, 입구 ID, 봉화 플래그)는 그대로 둔 채 C02~C07, 시험장, 틈의 안쪽을 다시 지었다. 만드는 코드는 `CaveRoomScaffold.Mountain.cs`(방마다 주석).
- 새 장치 거울: `LaserMirror`(양면 대각선 거울, 빛이 거울 칸 대각선까지 들어가 직각으로 꺾인다. 탐험형 방만, `Laser`가 계산), `RotatingMirror`(1칸 트리거, E·불꽃·전원으로 90도씩, 손으로 돌린 것은 방 기억), 거울 상자 `MirrorCube_Follow/_Fixed`(상자 변형). 메뉴 `Corgi/Setup Light Mirrors`, 그림 `make_light_beam.py`, Room Builder, `Ctx.RotatingMirror`/`MirrorCube`/`BeaconTargets`.
- 고친 것: 불꽃이 떨어진 상자에 덮여 지형·상자 속에 묻히면 처음 자리에서 다시 돈다(`SurfaceCrawler.IsEmbedded`, 지형은 합친 충돌이 속 빈 외곽선이라 칸의 타일로 본다). 회색 벽은 처음부터 단단하게 시작한다(`ColorRestoredObject`: 첫 Update 전에 도는 빛줄기가 벽을 지나 래치 받이를 켜던 것).
- 방: C02 상자를 선반에서 떨어뜨려 빛 잇기 → 이동 발판(떨어진 상자가 디딤돌), C03 회전 거울 셋(높은 것은 레버) → 받이(래치) → 승강기, C04 천장의 거울 상자를 턱까지 밀어 빛을 봉화로 꺾기, C05 불꽃 배우기(밑으로 걷기, 불꽃이 밑면에 없을 때 구덩이 뛰기, 박자 쇠창살 둘), C06 다리 구멍으로 상자를 떨어뜨려 불꽃 길 높이기 → 화로 → 쇠창살, 반전으로 천장에서 상자를 용암 위 바위에 떨어뜨려 아랫길 봉화, C07 불꽃이 거울을 돌리는 박자 쇠창살, 시험장 4시험(거울 상자와 반전, 불꽃 길과 빛, 번짐과 빛, 박자와 빛), 틈 3구간(불꽃 박자, 거울 상자, 상자로 빛 가리기). 방 크기: C06 70칸, C07 52칸, 시험장 130칸, 틈 92칸.
- 봇 확인: 시험 씬 E~H, C02(받이 → 발판 → 가운데 턱), C03(거울 셋 → 승강기 → 꼭대기), C04(거울 상자로 쿵쿵이 막고 봉화·플래그 → 봉화 턱), C05 양방향(사망 0, 불꽃이 밑면일 때 뛰면 죽음), C06(화로·봉화·플래그 → 출구), C07, 시험장 4시험, 틈. 방 검사(분홍 산맥 문제 0), 플래그 보고서 경고 0.
- 알아 둘 것: 상자를 다리 구멍에 밀어 넣을 때(C06, 시험 2) 상자가 떨어지는 순간 멈추지 않으면 같이 떨어져 죽는다(봇은 늦게 멈춰 한 번 죽음). C06 오른쪽(정상 쪽 문)은 용암 때문에 막다른 곳이다. 미확인: 사람 손 난이도, 실제 키보드, 번짐 다리(C04)·꽃(C02)은 이번에 다시 지나 보지 않았다(배치는 그대로).

## 5. 장치, 장애물, 그림

**3-2 전기벽과 전원 스위치** — `ElectricBarrier`(빔 길이 자유, 상자의 가까운 가장자리에서 정확히 끊김)와 `PowerSwitch`(E 레버, `targets`에 `IPowerable`). 옛 `ElectricWall`은 `Last/`용으로 남긴다. **위험물(전기벽, 쿵쿵이, 불꽃)은 색과 무관하게 항상 작동.** 메뉴 `Corgi/Setup Electric Barrier`, 시험 씬 `Test_ElectricBarrier`. `targets` 칸에 오브젝트를 끌어 놓으면 Unity가 첫 컴포넌트(쇠창살은 `CinemachineImpulseSource`)를 넣어 연결이 안 되던 것을, 같은 오브젝트의 `IPowerable` 컴포넌트로 바꿔 넣고 프리팹 인스턴스 덮어쓰기에 기록하게 고쳤다(`PowerTargets.Validate`, 2026-11-29).

**3-3 문 두 종류** — `ClearDoor`(열쇠로 여는 잠긴 문, 레거시)와 `OpenDoor`(열린 그림 + `RoomExit` + 발밑 `RoomEntrance`, 메뉴 `Corgi/Setup Open Door`).

**3-4 색 복원의 효과** — 색은 "세계의 도움이 되는 것이 깨어나는 것". 점프 보너스는 `RoomInfo.restoredJumpBonus`(탐험형 기본 꺼짐, `RoomInfo` 없는 `Last/`는 x1.3).

**3-5 / 3-6 톱날과 경로형 장애물** — `RailSaw`: 왕복, 상자가 막으면 멈춤(멈춰도 위험), `PowerSwitch`로 끔. 프리팹 `RailSaw_Meadow/_Cave/_Mountain`(크기는 `bladeScale`: 초원 1은 반지름 0.75라 바닥 + 0.75, 동굴·산맥 2는 반지름 1.5라 바닥 + 1.5, 3-70장), `points`/`closed`로 ㄱ자, ㅁ자. `ElectricBarrierPath`는 구간마다 따로 막힌다. 경로 그림은 저장되지 않는 자식(`DontSave`)이라 에디터에서 늦게 나타날 수 있다. 시험 씬 `Test_RailSaw`, `Test_PathHazards`.

**3-30 균열 바닥** — `CrumblingFloor`: 올라서면 0.5초 뒤 무너짐(`Width`, `Cancel If Left`, `Respawn Seconds`, `Trigger By Cube`). 홀수 폭은 x.5에 놓는다. 아래에 바닥이나 `KillTilemap`을 둔다(없으면 `RoomBoundsGuard`가 부활). 시험 씬 `Test_CrumblingFloor`. 동굴에서는 `C01` 입구(낙하), `C02` 지붕과 거리 끝에 있다(3-64장).

**3-31 숲 장식** — `World/Decor/ForestAncientTree`, `ForestSmallTree`, `ForestStump`, `ForestLeafPile_A/_B`. 8 PPU, **바닥 중앙 피벗**(바닥 윗면 y에 놓는다), 초원 전용 색. 생성 `make_forest_decor.py` + `Corgi/Setup Forest Decor`.

**3-34 지형 타일** — 초원(`MeadowGrass/Soil/Stone/Ledge`, 풀과 꽃, 덩굴)과 용암 산(`PinkRock`, `MagmaRock`, `BasaltBrick`, `LavaPool`, `LavaFall`), `RetroPalette.prefab` 아래쪽 세 줄. 다른 종류의 타일끼리는 이어지지 않는다. 생성 `make_terrain_tiles.py` + `Corgi/Setup Terrain Tiles`(다시 실행해도 스프라이트 ID 유지). 실제 방에는 아직 쓰지 않았다.

**3-35 초원 가시덩굴 세트** — `RailSaw_Meadow` 그림은 가시 열매, `ThornBarrier`/`WoodLever`(`Hazards/ThornBarrier/`)는 `ElectricBarrier`/`PowerSwitch`의 프리팹 변형이다. **새 초원 방은 이것을 쓴다.** 메뉴 `Corgi/Setup Thorn Barrier`. 코드와 문서의 이름은 그대로 `RailSaw`, `ElectricBarrier`.

**3-37 조사 반짝임** — `InteractSparkle`가 `ExamineObject`와 `NpcDialogue`에 자동으로 붙는다(`showSparkle`로 끈다). 그림은 `Resources/Effects/InteractSparkle/`, 메뉴 `Corgi/Setup Interact Sparkle`.

**3-40 엘리베이터** — `Puzzle/Elevator/Elevator` + `ElevatorLever`(메뉴 `Corgi/Setup Elevator`). 레버(또는 `Powered By Flag`)가 켜진 뒤 바닥판에 올라서서 멈춰 있으면 반대쪽 끝으로 간다. 호출 발판, 운행 중에는 양끝의 보이지 않는 벽으로 못 내림, 끼일 것 같으면 기다림, **내려가는 바닥판 밑의 코기는 깔려 죽는다.** `PowerSwitch`에 `One Way`, `On Flag Id`를 더했다. 공통 `PlatformRiders`(`PoweredMover`와 같이 씀, 위로 가는 발판에서 통통 튀던 버그 수정). 계산 `ElevatorRide`. 시험 씬 `Test_Elevator`. 어느 방에도 아직 없다. 미확인: 깔림, 운행 중 벽.

**3-42 쇠창살 문** — `Puzzle/IronGate/IronGate` + `IronGateLever`(메뉴 `Corgi/Setup Iron Gate`). 레버로 열고(1.2초) 닫는다(쾅). 닫히면 코기, 상자, 레이저를 막고, 아래에 무엇이 있으면 기다린다. `Opened By Flag`. 계산 `IronGateMotion`. 시험 씬 `Test_IronGate`.

**3-43 횃불과 광석 빛** — 빛을 흰색 x 세기 1, 겹침 `AlphaBlend`, 혼합 방식 0번으로 바꿔 원래 색을 넘지 않게 했다(안쪽 반경 3칸 안은 원래 색). `RevealLight`가 실행 중에 1을 넘는 값을 낮춘다. **새 빛도 이 규칙으로 만든다.** 미확인: 에디터와 게임 화면.

**3-44 잃어버린 주민(수집 요소)** — 원래 허브 마을 주민 10명. 숨겨진 길의 `LostVillager_{이름}`(StoryEvent: 대사 → 사라짐 → `npc_{이름}_rescued` → "(n/10)" 알림)과 허브의 `HubVillager_{이름}`(`FlagGate`). 허브에는 세웠고 **숨겨진 길에는 아직 아무도 없다**(첫 후보는 `Meadow_Start` 비밀 방). Room Builder "수집" 칸. 주민을 더하면 `FlagIds`, `LostVillagers.RescuedFlags`, `LostVillagerSetup.Villagers` 세 곳을 고친다. 메뉴 `Corgi/Setup Lost Villagers`는 다시 실행하면 프리팹을 새로 만든다(손으로 고친 대사가 사라진다). 미확인: 플레이.

**3-47 레버 카메라 연출** — `PowerSwitch`를 E로 당기면 `CameraFocusShot.Begin`이 작동한 대상을 비추고, 카메라가 도착한 순간 신호를 보낸다(`Focus Camera`, `Focus Only First Time` 기본 켬). 엘리베이터는 `ICameraFocusTarget`. 미확인: 플레이.

**3-48 허브 첫 입장 연출** — `HubRoom/HubIntro`(StoryEvent RoomStart, 한 번만): 로고(`ShowImageStep`) + 위에서 코기까지 내려오는 카메라(`CameraPanStep`, `CameraFocusShot.BeginPan`). 로고 `Sprites/UI/TitleLogo.png`는 회색 0.9로 구운 그림이다(`make_title_logo.py --grey 0`이면 채색). 메뉴 `Tools/Corgi/Events/Add Hub Intro`. 미확인: 플레이.

**3-50 배경 정렬 순서** — 배경 프리팹 4종(구름, 산맥, 동굴, 숲)을 −100(동굴 −102, −103)으로 내렸다. 장식은 −99 이상이면 배경 앞이다. `Last/` 5곳은 씬에서 0으로 덮어써 예전 모습을 유지한다. 미확인: 화면.

**3-56 챕터 열쇠 문** — `KeyDoorDefinition` 에셋(`Id`, `Key Count`, 문 씬, 보관 `Doors/KeyDoor/Definitions/`) + `KeyDoor`(아치 둘레에 열쇠 구멍) + `KeyDoorKey`(`Key Number`, `Return Point`). 플래그 `item_{Id}_key{n}_collected`, `door_{Id}_open`(계산 `KeyDoorProgress`). 열쇠를 얻으면 `KeyDoorVision`이 문 방을 불러와 구멍이 채워지는 것을 보여 주고 돌아온다. **열쇠 방은 다시 불러온 상태가 되므로(장치는 방 기억으로 그대로, 3-65장) 열쇠는 퍼즐을 푼 끝에 둔다.** 메뉴 `Corgi/Setup Key Door`, 방 검사가 번호 겹침과 빠짐을 잡는다. 시험 씬 `Test_KeyDoorA/B`. 실제 방에는 아직 없다(HUD 열쇠 수 표시 없음).

## 6. 도구

**3-8 프리팹 폴더** — 쓰임새별 폴더는 CLAUDE.md 4장. 방 만들기 체크리스트는 `level-design-guide.md`.

**3-24 방 검사** — `Tools/Corgi/Validate Current Room` / `Validate All Rooms`: `RoomExit`, `PuzzleRoomLink`의 대상 씬, 빌드 등록, 도착 입구(꺼진 오브젝트 포함), 입구 ID 중복, 시작점, `RoomInfo`, 씬 이름 중복, 열쇠 문 번호, 끝에 플래그 요약. 다른 씬을 잠깐 열 때의 `More than one global light` 로그는 정상. 시험 씬의 오류 4, 경고 9는 알려진 것이라 고치지 않았다.

**3-33 Room Builder** — `Tools/Corgi/Room Builder`: 버튼이 기본값을 채운 오브젝트를 Scene 뷰 가운데에 놓는다(항목 추가는 `RoomBuilder.BuildItems()`), "방 필수 오브젝트 채우기"(빠진 것만). 퍼즐 장치 칸은 출처별 셋(새로 만든 것 / 기존을 고쳐 쓰는 것(설명 끝에 바뀐 점) / 기존 그대로)으로 나눴다. 타일 칠하기(`RoomTilePainter`): 사각형, 사각 지우기, 붓, 지우개, 방 테두리(카메라 경계도 맞춤). 오브젝트 버튼이나 Hierarchy 선택으로 도구가 저절로 꺼진다.
- **같은 이름의 타일 사본**: 룰 타일 16종이 ThirdParty와 02_Resources에 사본으로 있고, 룰 타일은 같은 에셋끼리만 이어진다. `World/` 씬과 `RetroPalette.prefab`은 모두 02_Resources 사본으로 바꿨다. 기존 맵을 복제하면 원본 타일이 딸려 오니 바꾼다. ThirdParty `Tilemaps`는 `Last/`, 엔딩, 시놉시스가 써서 M7 전에는 못 지운다.
- `PlayerStart`의 초록 상자는 `PlayerStartMarker`가 `RoomInfo` 있는 방에서만 플레이 중에 숨긴다. 미확인: 마우스로 직접 칠하기.

**3-52 Play Test 메뉴** — `Tools/Corgi/Play Test/Start With All Abilities`(체크 표시, `EditorPrefs`): `World/` 씬에서 시작할 때 `AbilityIds` 전부와 슬라임 합류를 켠다. 진행 플래그는 켜지 않는다.

**3-53 `AbilityTuning` 에셋** — `Assets/Resources/AbilityTuning.asset`(메뉴 `Tools/Corgi/Play Test/Ability Tuning`). 플레이 중 인스펙터에서 바꾸면 바로 반영되고 플레이를 꺼도 남는다(Ctrl+S로 저장, 커밋하면 확정). 새 능력의 수치는 `[Serializable]` 묶음을 필드로 더한다. **판정 반경을 바꾸면 이미 만든 방의 퍼즐 거리가 달라진다.**

## 7. 코드 구조와 버그 수정

**3-21 공통 코드 정리** — 공통 코드 목록은 CLAUDE.md 3장. 보류한 큰 분할(이유는 원문):
- `PushableStepCorrection`(턱 보정만 3-39장에서 바꿈), `RailSaw`의 경로/화면 분리와 `JamFx`.
- `SwitchLogic`은 쪼개지 않는다(`Last/` 직렬화, 외부 호출). **`SlimeRiftLink`의 폴링을 `GravityManager` 이벤트로 바꾸지 않는다**(소유자를 정하기 전에 이벤트가 와서 슬라임이 모든 틈으로 간다).
- `ClearDoor` 카메라 연출 공용화, `StageRestartManager` 분할과 `ProgressService`는 M7 레거시 삭제와 함께. `DoorKey`, `TutorialSign`, `NPCGuideLogic`, 태그 문자열 상수화.
- **인코딩 주의**: `DoorKey.cs`, `ElectricBeamTrigger.cs`, `MirrorLogic.cs`, `IInteractable.cs`, `MovingBlock.cs`, `SinglePlatformDectect.cs`는 UTF-8이 아니고 `SinglePlatformLogic.cs`는 섞여 있다. 다시 저장하지 말고 바이트를 보존해 고친다.

**3-22 `PlayerLogic` 분할과 소유권** — `PlayerLogic`(436줄)이 인스펙터 필드와 판단을 갖고, 순수 C# 협력 객체 `PlayerPushSensor`, `PlayerGroundSensor`, `PlayerFeedback`, `PlayerVisuals`, `PlayerPhysics`, `PlayerInteractor`가 나머지를 맡는다(직렬화 안 됨). 이동 잠금(`LockMovement`), 강제 상호작용 대상(`TargetStack`), 시간(`GameTime`, `OwnerLock`), 일시정지(`GameManager.SetPaused`/`TogglePause`, Esc는 Pause 액션 하나) 규칙은 CLAUDE.md 3장. 프리팹의 `walkSound`가 비어 있어 걷기음은 나지 않는다.

**3-23** — `IFireActivatable`(불꽃이 `PowerSwitch`도 누름), 죽은 코드 삭제(`BaseInput`, `VFXManager`, `GameState` 등. 읽기 전용 접근자와 짝이 되는 공개 메서드는 남김).

**3-25** — 구멍 부유 락 누수 수정(스위치마다 락 최대 1개, `AcquireFloatingLock`/`ReleaseFloatingLock`). `FloatingSwitch.prefab`의 40초는 `Last/` 맵용이라 유지.

**3-26** — `GravityManager`가 씬 로드 때 구독자를 지우지 않는다. 파괴된 오브젝트의 구독이 남으면 에디터에서 경고한다.

**3-27** — `RoomInfo.area` → BGM(초원/동굴/분홍 산맥 = 챕터 1/2/3 곡, 허브/최종/없음 = 메뉴 곡, 전용 곡은 `BgmManager.TryGetAreaBgm`), HUD 방 이름(왼쪽 정렬), 일시정지 화면 방 이름. `BgmManager` 크로스페이드 중 원래 곡으로 돌아올 때의 버그 수정.

**3-38 / 3-39 낮은 턱 보정** — 공통 `StepUpSolver`(`Entity/Common/`): 앞쪽 띠를 훑어 디딤면을 찾고 한 번에 들어 올린다. 코기 최대 0.4칸, 상자 0.3칸(쌓인 상자는 함께, X 고정 상자는 안 올림). 설정은 `enableStepCorrection`, `maxStepCorrectionHeight`. **걸어서 못 넘게 할 낮은 물체는 0.45칸 이상, 상자를 막을 물체는 0.35칸 이상**으로 만든다. 미확인: `Last/` 상자 퍼즐 맵.

**3-41 돌 타일 충돌** — 02_Resources의 `RetroRocks_rules_0`, `RetroGroundDark`, 돌 낱장의 충돌을 `Sprite`(칸 전체)로 고쳤다. ThirdParty 원본은 `Last/map2-0`, `Synopsis` 때문에 그대로.

**3-45 / 3-51 지운 타일에 남는 충돌** — 원인은 ① 합친 충돌이 프리팹 인스턴스 값으로 기록되지 않음 ② `TilemapCollider2D`를 껐다 켬(지운 칸의 충돌이 영영 남는다). 지금은 `TilemapColliderWatcher`(타일이 바뀌면 다시 만들고 기록, `RebuildAndRecord`)와 `TilemapColliderRebuild`(플레이 중 방을 불러올 때)가 맞춘다. 어긋난 방은 메뉴 `Tools/Corgi/Rebuild Tile Colliders`로 고친다(`Meadow_C00`, `Meadow_Ability`는 고쳐서 저장함). `(All World Rooms)`는 멀쩡한 방도 다시 저장할 수 있어 돌리지 않았다.

## 8. 확정한 결정

- 슬라임은 **코기 하위 자식 오브젝트**, 회색 세계에서도 **파란색**. 튜토리얼 2개를 지나 허브에서 만난다. 튜토리얼은 회색으로 진행한다.
- 슬라임의 기본 능력은 **어디서나 쓰는 색 번짐**(토글, 한 번에 5초, **방마다 횟수 제한**, 2026-11-29 3-59장)이고 구멍은 **챕터 최종 목표**다. 슬라임은 틈을 막은 뒤 **코기에게 돌아온다**. 부유 능력(`ability_float`)은 두지 않는다.
- **번짐 수치(2026-11-30)**: 사용자가 플레이하며 고른 판정 반경 4칸, 한 번 5초, 깜빡임 1.75초로 확정했다(`AbilityTuning.asset`, 전에는 4.9칸, 3.5초, 1초). 동굴, 분홍 산맥, 최종 방은 4칸으로 봇 확인을 했다. 그 전에 4.9칸으로 만든 초원 방(`Meadow_C01` 회랑, `Meadow_Ability`, `Meadow_Rift`)은 수정과 문, 사물 거리를 다시 본다.
- 거꾸로 발바닥은 **반전 표시 위에서 E**(3-49장). 방 단위 허용 설정은 없다.
- **불꽃과 레이저의 쓰임(2026-11-30, 3-76장)**: 반중력 스위치가 없어진 뒤 둘은 "코기 대신 멀리서 전원 장치를 켜는" 장치다. 분홍 산맥 윗길은 빛(빛 대포와 받이), 아랫길은 불꽃(박자 장치), 두 봉화는 손으로 켤 수 없고 빛이나 불꽃으로 켠다. 쿵쿵이는 불꽃 레버로 끄지 않는다(상자 규칙, 3-75장). 레이저는 해가 없는 금색 빛줄기로 그려 전기벽과 구별한다. 불꽃과 빛으로 중력을 뒤집지 않는다(반전은 코기가 표시 위에서 고른다).
- **분홍 산맥은 불꽃과 빛이 주인공(2026-11-30, 3-77장)**: 쿵쿵이와 꽃은 조연으로 줄이고, 윗길은 빛과 거울(회전 거울, 거울 상자), 아랫길은 불꽃(박자, 상자로 불꽃 길 높이기), 정상·시험장·틈은 둘을 섞는다. 방 뼈대와 문은 그대로.
- **능력은 둘뿐(2026-11-30)**: 거꾸로 발바닥(초원 끝)과 색 번짐(허브). 동굴과 분홍 산맥은 능력을 주지 않는다. 지역 사이 이동은 틈 플래그(`area_*_restored`)가 막고, 챕터의 새로움은 장치(동굴: 상자·전기·톱날·균열 바닥·승강기, 산맥: 용암·쿵쿵이·꽃)가, 보상은 지역 컬러·주민·다음 지역 문이 맡는다. `Cave_Ability`, `PinkMountain_Ability`는 이름만 남은 챕터 마지막 시험장이다(능력 자리 `SLOT_AbilityPickup`, 틈 방의 `SLOT_AbilityUse`, 임시 표지판은 지웠다). 되돌아가 여는 숨겨진 길은 거꾸로 발바닥, 번짐, 지역 복원 플래그(`FlagGate`)로 연다.
- **허브 NPC**: 주민은 코기의 장난감이고 챕터 클리어마다 한 명씩 돌아온다(곰돌이, 손전등, 분홍 담요). 안내자 NPC와 상인은 두지 않는다. 불의 지기는 진행도별 대사. 수집 요소는 숨겨진 길의 잃어버린 주민 10명(3-44장).
- **죽음**: 방마다 `RoomInfo.respawnMode`(기본 `Entrance`, 위험 구간만 `SavePoint`). `SavePoint` 부활이어도 플래그는 되돌리지 않는다. 문의 입구 ID는 `{방 코드}_{번호}`로 직접 적고 문에는 짝 문의 ID를 적는다(2026-11-30, 초원 `C00`~`C05`부터, 3-63장). 비워 두면 `from_{출발 씬}`으로 찾는 옛 규칙도 그대로 동작한다(다른 챕터의 뼈대 방). 체크포인트(`RoomCheckpoint`)는 그 방의 마지막 입구만 바꾼다.
- **생성 위치**: 방 이동 → 예약된 `RoomEntrance`, 사망 → 마지막 입구, 이어하기 → 세이브 포인트, 새 게임/단독 재생 → `PlayerStart`. 세이브에는 진행 플래그와 방 기억(장치 상태)을 담고 상자 위치는 담지 않는다. 다른 방에 영향을 주는 보상은 반드시 플래그로 남긴다.
- **방 기억(2026-11-30, 3-65장)**: 레버, 엘리베이터, 래치 수정은 모든 탐험형 방에서 문으로 나갔다 와도 그대로다(설정 없음). 상자, 위험물, 무너지는 바닥은 들어올 때마다 처음으로. 죽거나 R이면 들어올 때의 장치 상태로.
- **초원은 꽃잎 고리형(2026-11-29)**: 캠프 방 `Meadow_C00`에서 고리 2개가 나가고, 고리 끝마다 열쇠와 캠프로 돌아오는 지름길이 있다. 열쇠 2개로 여는 열쇠 문 → `Meadow_Ability` → `Meadow_Rift`(`map-structure-ideas.pdf` A안). 고리 1 = `C01` → `C02` → `C03`(귀환은 엘리베이터), 고리 2 = `C05` → `C04`(귀환은 쇠창살, `C05` 출발은 임시), `P01`은 캠프로 돌아오는 곁방. 캠프 배치는 3-57장.
- **챕터 뼈대(2026-11-29)**: 동굴은 수직 우물형, 분홍 산맥은 두 길 + 가로대, 최종은 되짚기(3-58장). 챕터마다 뼈대가 달라야 지도 없이도 기억된다. 방 안쪽은 사용자가 설계한다.
- **방 안쪽(2026-11-30)**: 동굴, 분홍 산맥, 최종 지역은 Claude가 퍼즐까지 만들고 사용자가 직접 플레이해 보고 고친다(3-67~3-69장). 초원은 사용자가 설계한다. 분홍 산맥은 두 길 끝의 봉화를 모두 켜야 정상 너머로 간다.
- **동굴 구조(2026-11-30, 3-64장)**: 입구에서 균열 바닥으로 떨어져 들어가면 지름길(광장 빗장, 우물 승강기)을 열기 전에는 동굴 밖으로 못 나간다. 재료 3개는 챕터 열쇠 문(오두막, 열쇠 3개)으로 했다. 재료 방 C는 거리 구덩이로만 처음 들어간다.
- 챕터 순서는 초원 → 동굴(튜토리얼 2의 문) → 분홍 산맥(허브 중턱, `area_cave_restored`) → 최종(허브 꼭대기, 세 지역). 설계서 6.1의 "허브 동쪽 동굴"과 다르다.

## 9. 알려진 문제와 주의

- `RootGrid` 프리팹의 타일맵 세 개는 기본으로 (−4, −2) 오프셋이 있다. 코드로 칠하거나 배치할 때 고려한다(`Tilemap.WorldToCell`은 알아서 반영).
- `BGMManager`, `GameplayHUD`, `PauseMenuLogic`은 `RoomInfo`가 없으면 `map숫자-숫자` 이름 규칙으로 폴백한다.
- 슬라임은 조명을 받는 머티리얼이라 어두운 방에서 코기보다 어둡게 보일 수 있다.
- 에디터 창이 비활성이면 플레이가 멈춘다(`Application.runInBackground=false`). 자동 검증할 때만 문제다.
- 씬 이름 `Meadow_Start`는 이름 규칙(`{지역}_{종류}{번호}`)의 예외다.
- EditMode 테스트를 MCP로 돌리면 Test Runner가 **저장 안 된 열린 씬을 저장한다**. 테스트 전에 열린 씬이 수정됨(*)인지 본다.
- 일부 방(`Cave_Ability`, `Cave_C04`)은 저장할 때마다 아무도 참조하지 않는 빈 `Mesh`가 씬 파일에 하나씩 늘어난다(원인 미확인, 동작에는 무해). 3-70장에서 새로 늘어난 것만 지웠다.
- 플레이하면 셰이더가 `InnerWorldColorRestore.mat`의 값을 바꿔 둔다(14장).

## 10. 열린 결정

- 구멍을 "코기의 불안한 기억이 뚫은 것"으로 확정할지(구멍의 정체, 20초의 의미, 색과 능력의 연결, 능력 이름)
- 슬라임 성장: 틈을 막을 때마다 번짐 반경과 게이지를 늘릴지(넣으면 퍼즐 방 설계가 챕터별 반경에 묶인다)
- 색 번짐의 키(F는 임시)
- 세이브 슬롯 수, `map1-S`·`map2-0`의 역할, 엔딩 후 세이브 유지 여부, 수집 보상
- 슬라임 도트의 최종 모양과 어깨 위치(`PlayerCompanionSlime`의 Shoulder Offset)

## 11. 다음 할 일

1. **반전 표시를 놓아 초원을 다시 끝까지 이어지게 한다**(3-46장의 자리) → 플레이로 확인.
2. 플레이 확인이 밀린 것: 반전 표시(3-49), 엘리베이터 깔림과 운행 중 벽(3-40), 레버 카메라 연출(3-47), 허브 첫 입장(3-48), 잃어버린 주민(3-44), 횃불과 광석 빛(3-43), 배경 정렬(3-50), 가시덩굴 켜고 끄기(3-35).
3. 실제 키보드로 해 보며 맞추기: 색 번짐 수치와 키(3-36), 회랑과 능력 방, 틈 방의 난이도, 새 게임 → 시놉시스 → 튜토리얼 → 허브 전체 흐름.
4. 사용자가 동굴, 분홍 산맥, 최종 지역을 직접 플레이하고 난이도를 맞춘다(3-66~3-69장). 초원 고리 방(`C01`~`C05`)과 열쇠 2개는 사용자가 설계 중. 비밀 길과 잃어버린 주민 배치.
5. 최종 방의 엔딩 연결, 이어하기를 `World/` 씬에 연결.
6. 능력 획득 연출(멈춤, 반짝임, 소리), HUD 아이콘과 게이지 그림, 효과음 전반(틈, 파동, 수정, 문, 점프대, 주민).
7. 이후 M3~M7은 `design.md` 마일스톤 표를 따른다. 레거시 삭제(M7)는 마지막에 한다.

## 12. 확인 방법

- 컴파일: `powershell -NoProfile -File Tools\compile_check.ps1`(끝에 `exit=0`). 에디터가 연결돼 있으면 UnityMCP `read_console`.
- EditMode 테스트: Test Runner에서 `Corgi.Core.Tests`(열린 씬이 저장될 수 있다, 9장).
- 방과 문: `Tools/Corgi/Validate Current Room` / `Validate All Rooms`. 플래그: `Tools/Corgi/Flags/Report`.
- 능력을 가진 채 시작: `Tools/Corgi/Play Test/Start With All Abilities`.

## 13. 아직 커밋되지 않은 것 (2026-11-30)

3-57장부터 3-76장까지(챕터 2·3 능력 정리 포함)와 사용자의 초원 작업은 2026-11-30에 커밋했다. 초원은 설계 중인 상태 그대로 따로 "WIP" 커밋으로 올렸다(사용자 씬과 Claude 작업이 섞인 `Meadow_C00`, `Meadow_Start 2`, `Meadow_Ability`도 여기). 남은 것:
- 사용자가 만들고 있는 동굴 방: `Cave_C01`~`C05`, `Cave_P01`~`P03`, `Cave_Rift`. **`Cave_P03`에는 동굴 색 발판 교체(3-73장, `Upper_Shield`)도 들어 있다**(교체 뒤 사용자가 그 씬을 고쳐 저장해서 따로 떼지 않았다). 사용자가 이 방을 커밋할 때 함께 올라간다. `Cave_Rift`의 `SLOT_AbilityUse` 삭제(8장)는 커밋한 판에 그것만 따로 넣었다(작업 폴더의 사용자 판에도 이미 지워져 있다).
- `Test_PressurePlate.unity`: 씬을 바꿀 때 저장된 카메라 위치, 타일 캐시 차이뿐이다.
- 원인을 모르는 것: `Assets/Resources.meta`의 폴더 GUID 변경(폴더를 GUID로 참조하는 곳이 없으면 무해), `UniversalRenderPipelineGlobalSettings.asset`(Unity가 다시 쓴 것으로 보임), `ProjectSettings.asset`(줄바꿈만).
- **사용자가 지운 것으로 보이는 파일**(Claude가 지운 기록이 없다. 올릴지는 사용자가 정한다): `02_Resources/texture/UITexture/`, `texture/synopsis/`(시놉시스 씬이 쓰는지 확인 필요), `_Recovery/`, `GameMain.zip`, `TextMesh Pro/Lato-Black SDF`, `PlatformLogic.cs`, `PressureButton/`, `Entry/GameInit.cs`, `SimpleInteractable.cs`, `ppt`의 맵 둘.
- 커밋하지 않는 것: `Template.scenetemplate`(Unity가 의존성 순서를 바꾼다), `ElectricBarrier.prefab`(줄바꿈만 다름), 사용자의 기존 작업(`map1-1.unity`, `ppt`, `.gitignore`, `Dontdestroy.cs`, `Packages`, 지운 `Test`/`StarBoundMapsOrigin` 폴더), `.claude/`, `.vscode/`, 발표 자료 `.pptx`, `Unity.VisualScripting.Generated/`, `.slnx`.
- `InnerWorldColorRestore.mat`은 올리지 않았다: 커밋된 파일이 맞는 값(테두리 색 (1, 0.93, 0.7), 단계 수는 셰이더 기본 4·3)이고, 작업 폴더의 차이는 플레이 중 저장된 실행 값(회색 0.9, 슬라임 빛 자리)이다. 테두리 값만 0이 아니면 무해하다(14장).
- 시험 씬 `Test_RoomA/B`에는 `RoomInfo`와 `RoomSavePoint`가 저장돼 있지 않다(세이브 포인트 부활을 다시 검증하려면 직접 배치).

## 14. 작업 방법 메모

- 메인 반영(워크트리를 쓸 때): `git -c core.longpaths=true merge --ff-only exploration`, 매번 사용자에게 확인한다.
- **UnityMCP 플레이 검증**: `Application.runInBackground = true`, `Time.captureDeltaTime = 0.02f`를 임시로 쓰고 되돌린다. 플레이를 끈 직후 연결이 15초쯤 끊긴다. 에디터가 이미 플레이 중이면 사용자가 직접 해 보는 중일 수 있으니 멈추기 전에 묻는다.
- **입력**: 이동은 `PlayerLogic.SetMoveInput(±1f/0f)`, 점프 `OnInputJump()`, 상호작용 `OnInputInteract()`를 직접 부른다(키보드 이벤트 D는 안 움직였다). 단발 키(F, Esc)는 `InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.F))` + `InputSystem.Update()`. 순간이동은 `transform.position`.
- **시간에 따른 값**: `execute_code`에서 `EditorApplication.update`에 클로저를 등록해 프레임마다 표집하고 `SessionState.SetString`에 쌓아 다음 호출에서 읽는다(`System.Tuple`은 충돌하니 리스트 두 개로). 등록 직후 첫 프레임이 0.3초쯤 늦으니 짧은 프레임이 몇 번 지난 뒤 잰다. 판정 프로브는 콜라이더 중심 기준.
- **화면 찍기**: `GameTime.Freeze(new object())`로 멈추고(끝나면 `GameTime.ResetToNormal()`, `Time.timeScale` 직접 금지), 구도가 필요하면 `CinemachineBrain.enabled = false` 후 `Camera.main` 위치와 크기를 직접 정하고 `manage_camera screenshot`. 저장되는 `Assets/Screenshots/`는 끝나면 지운다.
- **플레이 뒤 정리**: 셰이더가 공유 머티리얼 `InnerWorldColorRestore.mat`의 값을 바꿔 둔다. `git checkout`만으로는 메모리 값이 남으니 `execute_code`로 **`WorldColorStateManager`가 쓰는 값만** 커밋된 값으로 `SetFloat`/`SetVector`하고 `EditorUtility.ClearDirty(mat)`: `_GreyscaleBlend` 0.5, `_BloomSoftness` 1, `_BloomStrength` 1, `_RestoreSoftness`·`_SpotSoftness` 0.0001, `_BloomRingWidth` 0.03, `_BloomRadius`·`_BloomRing`·`_RestoreRadius`·`_SpotRadius`·`_GlobalColorRestore`와 중심 셋(`_BloomCenter`, `_RestoreCenter`, `_SpotCenter`) 0. **`_Bloom*` 같은 접두어로 한꺼번에 0을 넣지 않는다**: 번짐 테두리 모양(`_BloomRingColor` (1, 0.93, 0.7, 1), `_BloomRingSteps` 4, `_BloomEdgeSteps` 3)은 스크립트가 쓰지 않는 머티리얼 전용 값이라 0이 되면 테두리가 사라진 채 저장된다(2026-11-30에 실제로 사라져 되돌렸다). `ProjectSettings/TimeManager.asset`도 `git status`로 보고 되돌린다.
- **맵 제작 가이드 PDF**: `level-design-guide.md`를 고친 뒤 `python Tools/guide_pdf/build_guide.py`(그림 추가법은 그 폴더 `README.md`). 이 환경에는 poppler가 없어 PDF 쪽을 그림으로 볼 수 없다.
- `execute_code`의 안전 검사가 `AssetDatabase.DeleteAsset` 같은 패턴을 막는다(지우지 말고 "없을 때만 만들기"로 짠다).
- UnityMCP가 없을 때는 같은 Unity 버전(6000.2.6f2)의 작은 시험 프로젝트를 배치 모드(`-batchmode -executeMethod`)로 돌려 확인할 수 있다(3-51장). 배치 모드에서는 `EditorApplication.delayCall`이 돌지 않는다.
