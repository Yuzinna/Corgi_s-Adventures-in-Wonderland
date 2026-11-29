"""맵 제작 가이드(level-design-guide.md)를 그림이 들어간 HTML로 바꾸고 Edge(없으면 Chrome) 헤드리스로 PDF를 찍는다.

저장소 루트에서:
    python Tools/guide_pdf/build_guide.py                  # specs/002-exploration-structure/level-design-guide.pdf 갱신
    python Tools/guide_pdf/build_guide.py --out 확인.pdf   # 다른 곳에 찍기
    python Tools/guide_pdf/build_guide.py --html-only      # HTML만 만들기(브라우저로 열어 본다)
필요한 패키지: markdown (python -m pip install markdown). 자세한 것은 같은 폴더의 README.md.
"""
import argparse
import html
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import markdown

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
FIG = HERE / "fig"
SRC = ROOT / "specs" / "002-exploration-structure" / "level-design-guide.md"
DEFAULT_PDF = SRC.with_suffix(".pdf")
WORK = Path(tempfile.gettempdir()) / "corgi_guide_pdf"
OUT_HTML = WORK / "guide.html"

BROWSERS = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
]

ap = argparse.ArgumentParser(description="level-design-guide.md -> PDF")
ap.add_argument("--out", help="PDF 경로(기본: md 옆의 level-design-guide.pdf)")
ap.add_argument("--html-only", action="store_true", help="HTML만 만들고 PDF는 찍지 않는다")
args = ap.parse_args()


def fig_uri(name):
    p = FIG / (name + ".png")
    if not p.exists():
        sys.exit("그림이 없다: %s" % p)
    return p.as_uri()


def img(name, cls=""):
    return '<img class="%s" src="%s">' % (cls, fig_uri(name))


def fig(inner, caption, cls=""):
    return '<figure class="%s">%s<figcaption>%s</figcaption></figure>' % (cls, inner, caption)


def num(n):
    return '<span class="nb">%s</span>' % n


# ---------------------------------------------------------------- 그림 정의
FIGS = {}

FIGS["roombuilder"] = (
    '<figure class="rb"><div class="rbwrap">'
    + img("roombuilder")
    + '<div class="rbtext"><div class="rbhead">Room Builder 창</div>'
    '<p class="small">메뉴 <code>Tools/Corgi/Room Builder</code></p>'
    '<ol class="legend">'
    "<li>안내와 <b>활성 씬 / 지역</b> 표시. 지역은 씬 폴더로 자동 판정한다.</li>"
    "<li><b>선택한 오브젝트 아래에 만들기</b>: 켜면 선택한 오브젝트의 자식으로 만든다.</li>"
    "<li><b>방 필수 오브젝트 채우기</b>: <code>Init</code>, <code>cinemachine</code>, <code>RootGrid</code>, 일시정지 캔버스, <code>RoomInfo</code>, 시작 지점 중 <b>빠진 것만</b> 넣는다.</li>"
    "<li><b>찾기</b>: 이름, 분류, 설명으로 버튼을 찾는다.</li>"
    "<li><b>타일 칠하기</b>: 타일 섬네일을 고르고(초원, 분홍 산맥, 용암, 동굴, 돌, 기존), 층(벽 / 배경 / 죽음 / 장식)을 고르고, 도구(사각형, 사각 지우기, 붓, 지우개)를 켠 뒤 <b>Scene 뷰에서 마우스로 칠한다</b>. Alt+드래그는 카메라 이동, Esc는 취소 또는 도구 끄기.</li>"
    "<li><b>방 테두리 칠하기</b>: Scene 뷰 가운데를 방 안쪽 왼쪽 아래 칸으로 삼아 바닥, 벽, 천장을 한 번에 칠하고 <code>CameraBoundary</code>도 안쪽 크기에 맞춘다.</li>"
    "</ol>"
    '<p class="small">그 아래에 분류별 버튼이 이어진다(방 기본, 문과 이동, 대사와 이벤트가 처음에 펼쳐지고, 아이템과 능력, 위험물, 색 번짐 사물, 퍼즐 장치(새로 만든 것, 기존을 고쳐 쓰는 것, 기존 그대로), 꾸미기). 버튼 하나가 <b>Scene 뷰 가운데(0.5칸 단위)</b>에 기본값이 채워진 오브젝트를 만들고 선택한다. 버튼은 모두 71개이고, 모든 변경은 Ctrl+Z로 되돌릴 수 있다.</p>'
    "</div></div>"
    '<figcaption>그림 @@. Room Builder 창(실제 화면)</figcaption></figure>'
)

FIGS["required"] = (
    '<figure class="plainfig"><div class="two">'
    '<div class="box green"><div class="boxh">Template에 이미 있음 — 지우지 않는다</div><ul>'
    "<li><code>Init</code> — <b>빠지면 플레이어가 생성되지 않는다</b></li>"
    "<li><code>cinemachine</code> (+ <code>CameraBoundary</code>)</li>"
    "<li><code>RootGrid</code> — <code>WallTilemap</code>(충돌), <code>BackgroundTilemap</code>, <code>KillTilemap</code>(닿으면 사망)</li>"
    "<li><code>Canvas</code> (PauseCanvas) — <b>켜 둔다</b></li>"
    "<li><code>Main Camera</code>, <code>Global Light 2D</code>, <code>EventSystem</code></li>"
    "</ul></div>"
    '<div class="box orange"><div class="boxh">Template에 없음 — 직접 넣는다</div><ul>'
    "<li><code>RoomInfo</code> — 없으면 능력(Q)과 색 번짐(F)이 금지된다</li>"
    "<li><code>PlayerStart</code> 또는 <code>RoomEntrance</code> 1개 이상</li>"
    "<li><code>CameraBoundary</code> <b>크기</b>를 방 크기에 맞춘다</li>"
    "</ul><p class=\"small\">Room Builder의 <b>방 필수 오브젝트 채우기</b>가 <code>Init</code>, <code>cinemachine</code>, <code>RootGrid</code>(오프셋 0), 일시정지 캔버스, <code>RoomInfo</code>, 시작 지점을 빠진 것만 넣는다. Main Camera, Global Light 2D, EventSystem은 프리팹이 없어 알려만 준다(Template 복제 권장).</p></div>"
    "</div><figcaption>그림 @@. 새 방에 필요한 오브젝트</figcaption></figure>"
)

FIGS["doorsdiagram"] = '''
<figure class="diagram">
<svg viewBox="0 0 760 300" xmlns="http://www.w3.org/2000/svg" font-family="Malgun Gothic, sans-serif">
  <defs>
    <marker id="ar" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#c2410c"/></marker>
    <marker id="ar2" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#1d4ed8"/></marker>
  </defs>
  <rect x="10" y="34" width="290" height="250" rx="10" fill="#f1f5f9" stroke="#64748b" stroke-width="2"/>
  <rect x="460" y="34" width="290" height="250" rx="10" fill="#f1f5f9" stroke="#64748b" stroke-width="2"/>
  <text x="155" y="24" text-anchor="middle" font-size="15" font-weight="bold" fill="#0f172a">A 방 (씬 A)</text>
  <text x="605" y="24" text-anchor="middle" font-size="15" font-weight="bold" fill="#0f172a">B 방 (씬 B)</text>
  <!-- 윗줄: A에서 B로 -->
  <rect x="262" y="65" width="38" height="60" rx="3" fill="#fed7aa" stroke="#c2410c" stroke-width="2.5"/>
  <rect x="460" y="65" width="38" height="60" rx="3" fill="#bfdbfe" stroke="#1d4ed8" stroke-width="2.5" stroke-dasharray="5 3"/>
  <text x="135" y="90" text-anchor="middle" font-size="13" font-weight="bold" fill="#9a3412">RoomExit (문)</text>
  <text x="135" y="109" text-anchor="middle" font-size="12" fill="#9a3412">Target Scene = B</text>
  <text x="615" y="90" text-anchor="middle" font-size="13" font-weight="bold" fill="#1e3a8a">RoomEntrance (도착 지점)</text>
  <text x="615" y="109" text-anchor="middle" font-size="12" fill="#1e3a8a">Entrance Id = from_A</text>
  <path d="M302,95 L456,95" stroke="#c2410c" stroke-width="3" fill="none" marker-end="url(#ar)"/>
  <text x="380" y="84" text-anchor="middle" font-size="12" font-weight="bold" fill="#9a3412">A → B 이동</text>
  <!-- 아랫줄: B에서 A로 -->
  <rect x="460" y="185" width="38" height="60" rx="3" fill="#fed7aa" stroke="#c2410c" stroke-width="2.5"/>
  <rect x="262" y="185" width="38" height="60" rx="3" fill="#bfdbfe" stroke="#1d4ed8" stroke-width="2.5" stroke-dasharray="5 3"/>
  <text x="615" y="210" text-anchor="middle" font-size="13" font-weight="bold" fill="#9a3412">RoomExit (문)</text>
  <text x="615" y="229" text-anchor="middle" font-size="12" fill="#9a3412">Target Scene = A</text>
  <text x="135" y="210" text-anchor="middle" font-size="13" font-weight="bold" fill="#1e3a8a">RoomEntrance (도착 지점)</text>
  <text x="135" y="229" text-anchor="middle" font-size="12" fill="#1e3a8a">Entrance Id = from_B</text>
  <path d="M456,215 L304,215" stroke="#1d4ed8" stroke-width="3" fill="none" stroke-dasharray="8 5" marker-end="url(#ar2)"/>
  <text x="380" y="204" text-anchor="middle" font-size="12" font-weight="bold" fill="#1e3a8a">B → A 이동 (문이 한 쌍 더)</text>
  <text x="380" y="272" text-anchor="middle" font-size="11.5" fill="#475569">진한 상자 = 문(출구), 점선 상자 = 도착 지점 (한 문 오브젝트 안에 둘이 같이 들어 있다)</text>
</svg>
<figcaption>그림 @@. 방 이동은 출구(<code>RoomExit</code>)와 도착 입구(<code>RoomEntrance</code>)의 한 쌍이다. 입구 ID 규칙은 <code>from_{출발한 씬 이름}</code>이고, 왕복하려면 문이 두 쌍 필요하다.</figcaption>
</figure>
'''

FIGS["doors"] = fig(
    img("abilities"),
    "그림 @@. 문과 획득물 프리팹이 실제 방에서 어떻게 보이는지(<code>Test_Abilities</code>). "
    + num(1) + " <code>AbilityPickup_GravityFlip</code> " + num(2) + " <code>OpenDoor</code>(항상 열림, 빛이 새어 나온다) "
    + num(3) + " <code>GatedDoor</code>(조건이 맞기 전에는 닫힌 그림). 왼쪽 끝의 초록 발바닥 상자는 시작 지점 프리팹(<code>PlayerStart</code>)의 표식이다. 지금은 <code>RoomInfo</code>가 있는 방에서 플레이 중 숨긴다(이 그림은 숨기기 전에 찍었다).",
)

FIGS["gated"] = fig(
    img("gated_locked"),
    "그림 @@. 닫힌 <code>GatedDoor</code>에서 E를 누르면 문이 흔들리고(주황색 번쩍임) <code>Locked Message</code> 문구가 대화창으로 뜬다(문구는 문마다 직접 적는다).",
    "small-fig",
)

FIGS["savepoint"] = fig(
    img("savepoint"),
    "그림 @@. " + num(1) + " 세이브 포인트(파란 발바닥 상자, <code>RoomSavePoint</code>). E로 저장한다. 여기에 <code>RoomCheckpoint</code>를 더하면 닿기만 해도 죽었을 때 그 자리에서 시작한다. 같은 방 안의 나무 레버(<code>WoodLever</code>)와 가시덩굴 벽(<code>ThornBarrier</code>)도 보인다.",
)

FIGS["examine"] = fig(
    img("examine"),
    "그림 @@. 조사 오브젝트(<code>ExamineSpot</code>). " + num(1) + " 코기가 가까이 가서 E를 누르면 " + num(2)
    + " 하단 대화창이 뜬다(예: 튜토리얼 1의 항아리. 글자가 한 글자씩 나오고, E로 즉시 완성 → 다음 줄 → 닫기. 열려 있는 동안 게임이 멈춘다). 이 문구는 <code>InteractionDialogue</code>의 <code>Lines</code>에서 온다.",
)

FIGS["npc"] = fig(
    img("npc"),
    "그림 @@. <code>NpcDialogue</code>를 붙인 NPC(허브의 불의 지기). " + num(1) + " 이름표(<code>Speaker Name</code>) " + num(2)
    + " 대화창 " + num(3) + " NPC. 진행에 따라 <code>Stages</code> 중 <b>위에서부터 조건이 맞는 첫 묶음</b>이 나온다.",
)

FIGS["sign"] = fig(
    img("sign"),
    "그림 @@. 표지판(<code>Sign</code>). " + num(1) + " E를 안 눌러도 가까이 가면 말풍선이 뜬다. <code>(1/3)</code>은 쪽 수이고 E로 다음 쪽으로 넘긴다. 짧은 힌트용이다.",
)

FIGS["blocked"] = fig(
    img("blocked"),
    "그림 @@. 막힌 문(<code>GatedDoor</code>의 <code>Locked Message</code>). " + num(1) + " 닫힌 문에서 E를 누르면 문이 흔들리고 " + num(2)
    + " 대화창에 문구가 뜬다. 허브의 챕터 문도 같은 방식이다.",
)

FIGS["storytree"] = '''
<div class="tree">
<div class="trow root"><span class="tn">GetAbilityEvent</span><span class="ta">← <b>StoryEvent</b> (Trigger=Interact, Once=Persistent) + 트리거 콜라이더</span></div>
<div class="trow"><span class="tbar">├</span><span class="tn">Step_Dialogue</span><span class="ta">← <b>DialogueStep</b> (Speaker, Lines)</span></div>
<div class="trow"><span class="tbar">├</span><span class="tn">Step_Grant</span><span class="ta">← <b>GrantAbilityStep</b> (Ability Id, On Granted에 효과음)</span></div>
<div class="trow"><span class="tbar">└</span><span class="tn">Step_Flag</span><span class="ta">← <b>SetFlagStep</b> (Flag Id)</span></div>
<div class="flow"><span>1 대화</span><i>→</i><span>2 능력 지급</span><i>→</i><span>3 플래그 켜기</span><em>하이어라키 위에서 아래 순서로 실행</em></div>
<div class="treecap">그림 @@. <code>StoryEvent</code> 한 개의 구성(하이어라키). 빈 오브젝트에 <code>StoryEvent</code>를 붙이고 자식에 단계 컴포넌트를 순서대로 붙인다.</div>
</div>
'''

FIGS["story"] = (
    '<div class="stack">'
    + fig(img("story_dialogue"), "그림 @@. <code>DialogueStep</code>. " + num(1) + " 대화창 " + num(2) + " 이름표(<code>Speaker</code>). 대사가 끝나야 다음 단계로 넘어간다.", "")
    + fig(img("story_ability"), "그림 @@. <code>GrantAbilityStep</code>. " + num(1) + " 처음 얻을 때 안내 문구(토스트) " + num(2) + " 얻은 뒤 화면 왼쪽 아래의 능력 줄(아래쪽 줄은 같은 화면의 왼쪽 아래를 잘라 붙인 것).", "")
    + "</div>"
)

# 카탈로그 설명
NEW_ITEMS = [
    ("AbilityPickup_GravityFlip", "Abilities/Ability/AbilityPickup_GravityFlip", "닿으면 능력을 주고 영구히 사라진다. Ability Id를 고른다"),
    ("RiftPlug", "World/Rift/RiftPlug", "챕터 끝 심상의 틈. Restored Flag Id를 지역에 맞게 바꾼다"),
    ("Torch", "World/Torch/Torch", "횃불"),
    ("RoomSavePoint", "World/SavePoint/RoomSavePoint", "세이브 포인트. Entrance Id만 채운다(+ RoomCheckpoint)"),
    ("OpenDoor", "Doors/ClearDoor/OpenDoor", "항상 열린 방 연결 문. RoomExit와 Entrance가 들어 있다"),
    ("GatedDoor", "Doors/ClearDoor/GatedDoor", "플래그가 맞아야 열리는 문. Required Flag Id, Locked Message"),
    ("Sign", "World/Sign/Sign", "표지판. 가까이 가면 말풍선이 뜬다"),
    ("ForestAncientTree", "World/Decor/ForestAncientTree", "숲 장식(고목). 바닥 윗면 y에 그대로 놓는다. 초원 전용 색"),
    ("ForestSmallTree", "World/Decor/ForestSmallTree", "숲 장식(작은 나무)"),
    ("ForestStump", "World/Decor/ForestStump", "숲 장식(그루터기)"),
    ("ForestLeafPile_A", "World/Decor/ForestLeafPile_A", "숲 장식(잎 더미, 작은 B도 있다)"),
    ("ThornBarrier", "Hazards/ThornBarrier/ThornBarrier", "초원용 가시덩굴 벽(전기벽과 동작이 같다). Length로 길이"),
    ("WoodLever", "Hazards/ThornBarrier/WoodLever", "초원용 나무 레버(PowerSwitch와 같다). Targets에 대상"),
    ("ElectricBarrier", "Hazards/ElectricWall/ElectricBarrier", "전기벽(동굴, 산맥용). Length로 길이. 상자로 막으면 뒤가 안전"),
    ("ElectricBarrierPath", "Hazards/ElectricWall/ElectricBarrierPath", "꺾이는 전기벽(ㄱ자, ㅁ자). 점으로 모양을 정한다"),
    ("PowerSwitch", "Hazards/ElectricWall/PowerSwitch", "E로 켜고 끄는 레버. Targets에 대상을 끌어 놓는다"),
    ("RailSaw_Meadow", "Hazards/RailSaw/RailSaw_Meadow", "레일 톱날(초원, 가시 열매). 상자가 막으면 멈춘다"),
    ("RailSaw_Cave", "Hazards/RailSaw/RailSaw_Cave", "레일 톱날(동굴)"),
    ("RailSaw_Mountain", "Hazards/RailSaw/RailSaw_Mountain", "레일 톱날(분홍 산맥). 이 그림은 세로가 아닌 가로 배치"),
    ("RailSawPath_Meadow", "Hazards/RailSaw/path/RailSawPath_Meadow", "경로형 가시 열매(ㅁ자 예시)"),
    ("CrumblingFloor", "Puzzle/CrumblingFloor/CrumblingFloor", "올라서면 0.5초 뒤 무너지는 발판. Width로 폭"),
    ("ColorPlatform", "Puzzle/ColorProps/ColorPlatform", "번짐이 닿으면 밟을 수 있다"),
    ("GrayWall", "Puzzle/ColorProps/GrayWall", "번짐이 닿으면 사라지는 회색 벽"),
    ("ColorCrystal", "Puzzle/ColorProps/ColorCrystal", "번짐을 받으면 Targets에 신호. Latch / Hold / Invert Signal"),
    ("PoweredGate", "Puzzle/ColorProps/PoweredGate", "전원 문. Start Powered 끔"),
    ("PoweredMover", "Puzzle/ColorProps/PoweredMover", "전원 이동 발판. Start Powered 끔"),
    ("ColorBouncePad", "Puzzle/ColorProps/ColorBouncePad", "꽃 점프대. 위에 점프로 올라서야 튕긴다"),
    ("ColorLamp", "Puzzle/ColorProps/ColorLamp", "색 조명"),
]

LEGACY_ITEMS = [
    ("platform3", "Puzzle/platform/platform3", "일방향 발판(숫자가 폭). S로 내려간다"),
    ("inverseOnCube", "Puzzle/Cube/inverseOnCube", "밀 수 있는 상자(평소엔 X 고정)"),
    ("InverseOffcube", "Puzzle/Cube/InverseOffcube", "밀 수 있는 상자(다른 종류)"),
    ("InverseSwitch", "Puzzle/Switch/InverseSwitch", "중력 방향 스위치"),
    ("FloatingSwitch", "Puzzle/Switch/FloatingSwitch", "구멍. 40초. 퍼즐 방에서만, Required Flag Id = companion_slime_joined"),
    ("Belt", "Puzzle/Belt/Belt", "컨베이어. 방향과 구간은 놓고 플레이로 확인"),
    ("MovingBlockSet", "Puzzle/MovingBlock/MovingBlockSet", "계속 왕복하는 블록(스위치로 못 끈다)"),
    ("Crusher", "Hazards/GravityCrusher/Crusher", "쿵쿵이"),
    ("VolcanoFlame", "Hazards/FireBall/VolcanoFlame", "벽을 도는 불꽃"),
    ("ElectricWall", "Hazards/ElectricWall/ElectricWall", "구형 전기벽. 새 방은 ElectricBarrier"),
    ("ClearDoor", "Doors/ClearDoor/ClearDoor", "열쇠 문. Next Scene Name은 쓰지 않고 PuzzleRoomLink를 붙인다"),
    ("DoorKey", "Doors/Key/DoorKey", "열쇠"),
    ("SavePoint", "World/SavePoint/SavePoint", "구형 세이브. 새 방은 RoomSavePoint"),
    ("SlimeGuideNPC", "Characters/NPC/SlimeGuideNPC", "안내 슬라임. 새 방에서는 지운다"),
]


def catalog(items, title):
    cells = []
    for nm, path, desc in items:
        cells.append(
            '<div class="tile"><img src="%s"><div class="tn2">%s</div><div class="tp">%s</div><div class="td">%s</div></div>'
            % (fig_uri("cat_" + nm), nm, html.escape(path), html.escape(desc))
        )
    return '<div class="cat"><div class="cath">%s</div><div class="grid">%s</div></div>' % (title, "".join(cells))


FIGS["catalog_new"] = catalog(NEW_ITEMS, "탐험형 프리팹 카탈로그 (경로는 Assets/04_Prefabs/Prefabs/ 아래)")
FIGS["catalog_legacy"] = catalog(LEGACY_ITEMS, "기존(레거시) 프리팹 카탈로그 — LaserGroup, MirrorGroup, PortalGroup, RockSpawner는 그림을 싣지 않았다. 직접 놓아 확인한다")

FIGS["behaviors"] = (
    '<div class="subh">번짐에 반응하는 사물이 실제로 움직이는 모습</div>'
    + '<div class="two">'
    + fig(img("bloom_off"), "그림 @@. 번짐을 켜기 전. " + num(1) + " <code>GrayWall</code>(회색 벽) " + num(2) + " 낮은 <code>ColorPlatform</code> " + num(3) + " 높은 <code>ColorPlatform</code>. 지금은 회색 윤곽뿐이라 발판을 밟을 수 없다.", "half")
    + fig(img("bloom_on"), "그림 @@. F로 번짐을 켠 모습(원 = 판정 반경 4.9칸, 가장자리의 가는 띠는 파동의 앞머리). 원 안의 낮은 발판은 초록색으로 단단해지고 회색 벽은 사라진다. 높은 발판은 원 밖이라 그대로다. 코기의 색도 돌아온다.", "half")
    + "</div>"
    + '<div class="two">'
    + fig(img("colorprops_off"), "그림 @@. " + num(1) + " <code>ColorCrystal</code> " + num(2) + " <code>PoweredGate</code> " + num(3) + " <code>ColorLamp</code> " + num(4) + " <code>GrayWall</code> " + num(5) + " <code>ElectricBarrier</code> " + num(6) + " <code>PoweredMover</code>. 번짐을 켜기 전.", "half")
    + fig(img("colorprops_on"), "그림 @@. 번짐을 켜면 수정(" + num(1) + ")이 켜지고(0.4초 걸린다) " + num(2) + " 문이 위로 열린다. 조명(" + num(3) + ")도 서서히 켜진다.", "half")
    + "</div>"
)

FIGS["hazards"] = (
    '<div class="subh">위험물, 발판의 모습</div>'
    + '<div class="two wrap">'
    + fig(img("powerswitch"), "그림 @@. 나무 레버(<code>WoodLever</code>)와 세로 가시덩굴 벽(<code>ThornBarrier</code>). 터널 안에 놓은 예(<code>Meadow_Start 2</code>). 초원 방의 전기벽, 전원 스위치 자리에 쓴다.", "half")
    + fig(img("thorn_c01"), "그림 @@. 번짐 수정이 켜져 있는 동안만 시드는 가시덩굴 벽(<code>Meadow_C01</code>). 수정의 <code>Targets</code>에 벽을 넣는다.", "half")
    + fig(img("railsaw"), "그림 @@. 레일 톱날(<code>RailSaw_*</code>). 왼쪽 초원(가시 열매, 나무 가지 레일), 오른쪽 동굴 팔레트. 가운데 레버가 오른쪽 톱날을 끈다(시험 씬).", "half")
    + fig(img("burr_lane"), "그림 @@. 초원 회랑(<code>Meadow_C01</code>)의 아래 길. 가시 열매가 레일을 따라 오간다. 바닥으로는 지나갈 수 없다.", "half")
    + fig(img("barrier"), "그림 @@. 전기벽(<code>ElectricBarrier</code>, 동굴, 산맥, 시험용). 왼쪽은 상자가 빔을 막은 모습(상자 뒤는 안전), 오른쪽은 레버로 켜고 끈다.", "half")
    + fig(img("pathhazards"), "그림 @@. 경로형 톱날(ㅁ자, 가시 열매)과 경로형 전기벽(ㄱ자, ㅁ자).", "half")
    + fig(img("crumble_idle"), "그림 @@. <code>CrumblingFloor</code>(바닥 틈을 이은 어두운 조각). 올라서기 전.", "half")
    + fig(img("crumble_active"), "그림 @@. 올라서면 균열과 먼지가 일고 0.5초 뒤 무너진다.", "half")
    + "</div>"
)

FIGS["terrain"] = (
    fig(img("terrain_a"), "그림 @@. 지형 타일 (1/2). 한 종류의 타일로 칠하면 평지, 모서리, 안쪽 모서리, 기둥, 천장이 이웃을 보고 자동으로 이어진다. 위 왼쪽부터 <code>MeadowGrass</code>(풀 덮인 흙), <code>MeadowStone</code>(이끼 낀 돌벽돌), <code>PinkRock</code>(분홍 돌), <code>MagmaRock</code>(용암빛 현무암). 도트를 타일 규칙대로 이어 붙인 미리보기다.", "")
    + fig(img("terrain_b"), "그림 @@. 지형 타일 (2/2). 위: <code>MeadowSoil</code>, <code>BasaltBrick</code>. 가운데 왼쪽: 풀, 꽃 4색, 덩굴(<code>MeadowVine</code>, 4프레임 흔들림). 가운데: 얇은 풀 발판 <code>MeadowLedge</code>와 용암 폭포 <code>LavaFall</code>(8프레임). 아래: 애니메이션 용암 <code>LavaPool</code>(8프레임 중 4장).", "")
)

FIGS["numbers"] = '''
<figure class="diagram">
<svg viewBox="0 0 760 330" xmlns="http://www.w3.org/2000/svg" font-family="Malgun Gothic, sans-serif">
  <!-- 바닥 -->
  <line x1="20" y1="290" x2="740" y2="290" stroke="#334155" stroke-width="3"/>
  <!-- 눈금: 1칸 = 55px -->
  <g stroke="#cbd5e1" stroke-width="1">
    <line x1="20" y1="235" x2="740" y2="235"/><line x1="20" y1="180" x2="740" y2="180"/>
    <line x1="20" y1="125" x2="740" y2="125"/><line x1="20" y1="70" x2="740" y2="70"/><line x1="20" y1="15" x2="740" y2="15"/>
  </g>
  <g font-size="11" fill="#64748b" text-anchor="end">
    <text x="14" y="294">0</text><text x="14" y="239">1</text><text x="14" y="184">2</text><text x="14" y="129">3</text><text x="14" y="74">4</text><text x="14" y="19">5칸</text>
  </g>
  <!-- 단차 한계 1칸 -->
  <rect x="60" y="235" width="70" height="55" fill="#bbf7d0" stroke="#15803d" stroke-width="2"/>
  <text x="95" y="262" text-anchor="middle" font-size="12" fill="#14532d" font-weight="bold">1칸</text>
  <text x="95" y="312" text-anchor="middle" font-size="12" fill="#0f172a">지형 단차 한계</text>
  <!-- 일반 점프 1.37 -->
  <rect x="190" y="214.65" width="70" height="75.35" fill="#bfdbfe" stroke="#1d4ed8" stroke-width="2"/>
  <text x="225" y="258" text-anchor="middle" font-size="12" fill="#1e3a8a" font-weight="bold">1.37칸</text>
  <text x="225" y="312" text-anchor="middle" font-size="12" fill="#0f172a">일반 점프 최대</text>
  <!-- 꽃 점프대 3.3 -->
  <rect x="320" y="108.5" width="70" height="181.5" fill="#fbcfe8" stroke="#be185d" stroke-width="2"/>
  <text x="355" y="205" text-anchor="middle" font-size="12" fill="#831843" font-weight="bold">약 3.3칸</text>
  <text x="355" y="312" text-anchor="middle" font-size="12" fill="#0f172a">꽃 점프대 높이</text>
  <!-- 번짐 판정 반경 4.9(원은 도식 영역에 맞춰 줄여 그렸다) -->
  <circle cx="600" cy="200" r="90" fill="#fef9c3" stroke="#a16207" stroke-width="2" stroke-dasharray="6 4"/>
  <circle cx="600" cy="263" r="12" fill="#f97316" stroke="#7c2d12" stroke-width="2"/>
  <text x="600" y="267" text-anchor="middle" font-size="11" fill="#fff" font-weight="bold">코기</text>
  <line x1="600" y1="263" x2="690" y2="263" stroke="#a16207" stroke-width="2.5"/>
  <text x="648" y="256" text-anchor="middle" font-size="12" fill="#713f12" font-weight="bold">반경 4.9칸</text>
  <text x="600" y="312" text-anchor="middle" font-size="12" fill="#0f172a">색 번짐 판정 반경(원은 줄여서 그렸다)</text>
  <text x="440" y="60" text-anchor="middle" font-size="12" fill="#475569">걷는 속도 약 초당 5칸 · 화면은 세로 14칸, 가로 약 25칸</text>
</svg>
<figcaption>그림 @@. 방을 설계할 때 쓰는 기준 길이(1칸 = 타일 1개). 점프로 닿는 높이는 단차 1칸 이하로 짠다.</figcaption>
</figure>
'''

FIGS["hub_"] = fig(
    img("hub_village"),
    "그림 @@. 실제 방 예시: <code>Hub_Village</code>의 마을(문, 세이브 포인트, NPC, <code>FlagGate</code>로 나타나는 주민). 튜토리얼과 초원을 만들 때 이런 방을 열어 오브젝트를 복사해 오면 된다.",
)
FIGS["rift_"] = fig(
    img("rift"),
    "그림 @@. <code>RiftPlug</code>(심상의 틈)가 놓인 <code>Meadow_Rift</code>의 끝 방. 틈 오른쪽은 막은 뒤 열리는 지름길 문(<code>GatedDoor</code>)이다.",
)

FIGS["hub_"] = FIGS["hub_"].replace('<figure class="">','<figure class="half">')
FIGS["hub"] = '<div class="two">' + FIGS["hub_"] + FIGS["rift_"] + '</div>'
FIGS["rift"] = ""
# ---------------------------------------------------------------- 본문 변환
lines = open(SRC, encoding="utf-8").read().split("\n")

AFTER = [
    ("> **직접 놓지 않아도 된다.**", ["roombuilder"]),
    ("`RoomInfo`: `Area`", ["required"]),
    ("- 문은 바닥 윗면 + 1.5에 놓는다.", ["doorsdiagram", "doors", "gated"]),
    ("- 여기에 **`RoomCheckpoint`**", ["savepoint"]),
    ("**2-1. 조사 오브젝트**", ["examine"]),
    ("**2-2. NPC**", ["npc"]),
    ("**2-3. 표지판**", ["sign"]),
    ("**2-4. 막힌 문, 구멍**", ["blocked"]),
    ("- 이동 잠금, 이중 시작 방지, 단계 예외 처리는", ["story"]),
    ("컴포넌트만 있고 프리팹이 없는 것", ["catalog_new", "behaviors", "hazards"]),
    ("옛 퍼즐 맵을 탐험형 방으로 변환하는 절차는", ["catalog_legacy"]),
    ("- 조작: **E** 상호작용", ["numbers"]),
    ("- **실제 방**:", ["hub", "rift"]),
    ("- **지형 타일**:", ["terrain"]),
]

out = []
i = 0
in_code = False
code_buf = []
code_blocks = 0
matched = set()
while i < len(lines):
    ln = lines[i]
    if ln.startswith("```"):
        if not in_code:
            in_code = True
            code_buf = []
        else:
            in_code = False
            code_blocks += 1
            # 2-5의 하이어라키 예시는 한글 정렬이 깨지므로 그림으로 대체한다.
            out.append("")
            out.append("[[FIG:storytree]]")
            out.append("")
        i += 1
        continue
    if in_code:
        code_buf.append(ln)
        i += 1
        continue
    out.append(ln)
    for key, figs in AFTER:
        if ln.startswith(key):
            matched.add(key)
            out.append("")
            for f in figs:
                out.append("[[FIG:%s]]" % f)
                out.append("")
    i += 1

# md 문장을 고치면 그림을 붙일 줄을 못 찾아 그림이 조용히 빠진다. 그 경우 멈춘다.
missing = [k for k, _ in AFTER if k not in matched]
if missing:
    sys.exit("md에서 다음 줄을 찾지 못했다. build_guide.py의 AFTER 표를 고친다:\n  " + "\n  ".join(missing))
# 코드 블록은 2-5의 하이어라키 예시 하나뿐이라는 가정이다(그림 storytree로 바뀐다).
if code_blocks != 1:
    sys.exit("md의 코드 블록이 %d개다. 1개(2-5 하이어라키 예시)라는 가정을 고친다." % code_blocks)

md_text = "\n".join(out)
body = markdown.markdown(md_text, extensions=["tables", "sane_lists"])


def repl(m):
    k = m.group(1)
    return FIGS[k]


body = re.sub(r"<table>(\s*<thead>\s*<tr>\s*<th>프리팹</th>)", lambda m: '<table class="prefab">' + m.group(1), body)
body = re.sub(r"<p>\[\[FIG:(\w+)\]\]</p>", repl, body)
_c = [0]
def _n(m):
    _c[0] += 1
    return "그림 %d." % _c[0]
body = re.sub(r"그림 @@\.", _n, body)
assert "[[FIG:" not in body, re.findall(r"\[\[FIG:\w+\]\]", body)

# 첫 h1 제거(표지에서 쓴다), 문서 소개 문단은 남긴다
body = re.sub(r"<h1>.*?</h1>", "", body, count=1, flags=re.S)

CSS = (HERE / "guide.css").read_text(encoding="utf-8")
cover = (HERE / "cover.html").read_text(encoding="utf-8").replace("{{FIG}}", FIG.as_uri())

doc = """<!doctype html><html lang="ko"><head><meta charset="utf-8"><title>맵 제작 가이드</title><style>%s</style></head><body>
%s
<main>%s</main></body></html>""" % (CSS, cover, body)
WORK.mkdir(parents=True, exist_ok=True)
OUT_HTML.write_text(doc, encoding="utf-8")
print("html:", OUT_HTML)
if args.html_only:
    sys.exit(0)


# ---------------------------------------------------------------- PDF
def find_browser():
    for b in BROWSERS:
        if os.path.exists(b):
            return b
    for n in ("msedge", "chrome", "google-chrome", "chromium"):
        p = shutil.which(n)
        if p:
            return p
    sys.exit("Edge나 Chrome을 찾지 못했다. --html-only로 HTML을 만들어 브라우저에서 PDF로 인쇄한다.")


pdf = Path(args.out).resolve() if args.out else DEFAULT_PDF
tmp_pdf = WORK / "guide.pdf"
if tmp_pdf.exists():
    tmp_pdf.unlink()
cmd = [
    find_browser(),
    "--headless",
    "--disable-gpu",
    "--no-pdf-header-footer",
    "--run-all-compositor-stages-before-draw",
    "--virtual-time-budget=20000",
    "--user-data-dir=" + str(WORK / "profile"),  # 켜져 있는 브라우저와 섞이지 않게
    "--print-to-pdf=" + str(tmp_pdf),
    OUT_HTML.as_uri(),
]
subprocess.run(cmd, capture_output=True, timeout=300)
if not tmp_pdf.exists() or tmp_pdf.stat().st_size == 0:
    sys.exit("PDF를 만들지 못했다: " + " ".join(cmd))
pdf.parent.mkdir(parents=True, exist_ok=True)
shutil.move(str(tmp_pdf), str(pdf))
print("pdf:", pdf, "(%.2f MB)" % (pdf.stat().st_size / 1e6))
