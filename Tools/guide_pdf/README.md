# 맵 제작 가이드 PDF 생성기

`specs/002-exploration-structure/level-design-guide.md`를 그림이 들어간 PDF(`level-design-guide.pdf`, 표지 포함 18쪽)로 만든다.

## 다시 만들기

저장소 루트에서:

```
python -m pip install markdown pillow
python Tools/guide_pdf/build_guide.py
```

- 결과는 md 옆의 `level-design-guide.pdf`를 덮어쓴다. 다른 곳에 찍으려면 `--out 경로.pdf`, HTML만 보려면 `--html-only`.
- 중간 HTML은 `%TEMP%\corgi_guide_pdf\guide.html`에 생긴다(저장소에는 남지 않는다).
- PDF는 Edge(없으면 Chrome)의 헤드리스 인쇄로 찍는다. 글꼴은 Windows의 맑은 고딕이다.

## 파일

| 파일 | 내용 |
|---|---|
| `build_guide.py` | md → HTML → PDF. 그림 정의(`FIGS`), 그림을 붙일 위치(`AFTER`: md의 어떤 줄 다음에 어떤 그림), 프리팹 카탈로그 목록(`NEW_ITEMS`, `LEGACY_ITEMS`), 도식(SVG) |
| `cover.html` | 표지(한눈에 보는 새 방 순서, 기준일). `{{FIG}}`는 `fig/` 폴더로 바뀐다 |
| `guide.css` | A4 인쇄 스타일 |
| `fig/` | 그림 68장. 게임 화면(2560x1440에서 잘라 배지를 찍은 것), 카탈로그 타일 `cat_*`(640x480), Room Builder 창, 지형 타일 미리보기 |
| `annotate.py` | 스크린샷에 노란 번호 배지를 찍고 자르는 도구 |

## 고칠 때

- **글만 고칠 때**: md만 고치고 `build_guide.py`를 돌린다. 단, `AFTER` 표의 줄(예: `- **지형 타일**:`)을 고치거나 지우면 그림을 붙일 자리를 못 찾아 스크립트가 멈추고 그 줄을 알려 준다. 표의 문구를 md에 맞춘다.
- **그림을 바꿀 때**: `fig/`에 같은 이름의 PNG를 덮어쓴다. 게임 화면은 `progress.md` 10장의 "화면 구도 잡기"대로 플레이 중에 멈춰서 찍는다(2560x1440). 번호는 `annotate.py`로 찍고, 그림 설명의 번호(`num(1)` 등)와 맞춘다.
- **그림을 더할 때**: `fig/`에 넣고 `FIGS["이름"] = fig(img("파일 이름"), "그림 @@. 설명")`을 더한 뒤 `AFTER`에 붙일 줄을 적는다. `그림 @@.`은 순서대로 번호가 매겨진다.
- **프리팹을 카탈로그에 더할 때**: `NEW_ITEMS`에 `(이름, 프리팹 경로, 설명)`을 더하고 `fig/cat_이름.png`(640x480)를 넣는다.
- md의 코드 블록은 2-5장의 하이어라키 예시 하나뿐이라는 가정이다(그 자리를 그림 `storytree`로 바꾼다). 코드 블록을 더하면 스크립트가 멈춘다.
- 다 만들면 페이지를 넘겨 보며 그림이 페이지 사이에서 잘리지 않았는지 본다.
