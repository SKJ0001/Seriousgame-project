# 「무지개 수면 아래」 아트 에셋 v1 — 개발자 전달 안내

3D 아트(C)가 만든 것 전부: 유막 바다, 4면 장면 소품, 하늘, PS1 화면 설정, 오른눈(기계 눈) 글자 셰이더, 페트병 살펴보기 화면.
2026-12-01 기준.

---

## 1. 들어 있는 것

```
무지개수면아래_아트_v1/
├─ VNTG_Unity6.3이상_공백수정.unitypackage ← ① 먼저 가져올 것 (PS1 효과, 무료 공개 셰이더 팩)
├─ RainbowArt_v1.unitypackage   ← ② 그다음 가져올 것 (우리 아트 에셋 전부)
├─ README_개발자 전달.md         ← 이 문서
├─ 미리보기/                      ← 완성 모습 (그림·GIF)
└─ Blender원본/                   ← 모델·그림을 다시 만들 때만 필요
   ├─ 유막바다/   (.blend, fbx, glb, 그림, 만드는 스크립트)
   ├─ 장면소품/   (.blend 2개, 소품 fbx/glb, 그림, 만드는 스크립트)
   └─ 오른눈글자판/ (한글 글자판 만드는 스크립트)
```

패키지를 가져오면 `Assets/RainbowArt/` 하나로 들어갑니다.

```
Assets/RainbowArt/
├─ Scenes/    World.unity (4면 세상) · Inspect.unity (페트병 살펴보기)
├─ Sea/       유막 바다 타일 모델 + 그림 + 셰이더(Rainbow/OilFlipbook)
├─ Props/     소품 모델(Models) · 그림(Textures) · PS1 재질(Materials) · 하늘 셰이더(Rainbow/SkyDomeTex)
├─ RightEye/  오른눈 글자 셰이더 3종 · 단어표(word_map.json) · 한글 글자판
├─ Inspect/   살펴보기 조작 스크립트(InspectView.cs) · 페트병 모델·그림·재질 · 배경 그림
├─ Settings/  PS1 화면 설정 2개 (World_PSX · Inspect_PSX)
└─ Editor/    도구 (Unity 메뉴 「Rainbow」)
```

---

## 2. 준비물

| 항목 | 내용 |
|---|---|
| Unity | **6.6 사용 예정**. 이 에셋은 **6000.3.4f1 + URP 17.3**에서 만들고 확인함 (6.6에서는 아직 확인 못 함 → 아래 7번 참고) |
| 렌더 파이프라인 | URP (Universal Render Pipeline) |
| **VNTG** (Colby-O2, Unity 6.3 이상용) | PS1 효과(저해상도·정점 떨림·색 단계·체크무늬)와 PS1 재질 셰이더 담당. **무료 공개 셰이더 팩**(GitHub `Colby-O2/VNTG`, Unlicense = 퍼블릭 도메인 — 복사·수정·재배포 자유)이라 **이 묶음에 함께 넣음** |
| 글꼴 | 오른눈 글자판은 D2Coding Bold(네이버, OFL 무료 글꼴)로 그린 그림 — 글꼴 설치 필요 없음 |

---

## 3. 가져오는 순서

1. **URP 프로젝트**를 새로 만듦 (Unity Hub → Universal 3D 템플릿).
2. **`VNTG_Unity6.3이상_공백수정.unitypackage`**를 먼저 가져옴 (`Assets/ColbyO/`가 생김).
   - GitHub 원본 패키지는 `Editor/ColorPalette/Editors/PaletteEditor.cs` 192줄 들여쓰기에 줄바꿈 없는 공백(U+00A0)이 섞여 있어 **그대로 가져오면 컴파일 에러**가 남. 같이 든 것은 그 한 줄만 일반 공백으로 고친 판(나머지 파일은 원본과 같음).
3. `RainbowArt_v1.unitypackage`를 더블클릭하거나 Assets ▸ Import Package ▸ Custom Package로 가져옴.
4. 위쪽 메뉴 **Rainbow ▸ 0. 프로젝트 설정 (VNTG 연결)** 실행.
   - 그래픽·품질 설정의 렌더 파이프라인을 `VNTG_RPAsset`으로 바꿈.
   - PS1 화면 설정 2개(`Settings/World_PSX`, `Inspect_PSX`)를 값이 들어간 상태로 새로 만듦.
5. `Scenes/World.unity`, `Scenes/Inspect.unity`를 열어 확인.
   - 장면이 이상하면 **Rainbow ▸ 1 / 2**로 다시 만들면 됨.

> 같은 순서(빈 프로젝트 → 같이 든 VNTG 패키지 → 이 패키지 → 메뉴 0~4)를 6000.3.4f1에서 처음부터 돌려 보고, 만든 쪽과 같은 그림이 나오는 것까지 확인함 (그림 22장, 움직이는 바다만 다름).

### Rainbow 메뉴
| 메뉴 | 하는 일 |
|---|---|
| 0. 프로젝트 설정 (VNTG 연결) | 렌더 파이프라인 연결 + PS1 화면 설정 파일 만들기 |
| 1. 세상 장면 다시 만들기 | `World.unity` — 바다 7×7 타일, 4면 소품, 하늘, 해, PS1 카메라 |
| 2. 살펴보기 장면 다시 만들기 | `Inspect.unity` — 페트병 살펴보기(Play로 조작) |
| 3. 오른눈 시험 렌더 (4면) | 프로젝트 폴더 `Renders/RightEye/`에 4면 × 두 눈 × A/B 그림 (미리보기 그림과 같은 것) |
| 4. 살펴보기 턴테이블 렌더 | 프로젝트 폴더 `Renders/Inspect/`에 두 눈 × 3자세 그림 |

---

## 4. 화면 기획 요약 (아트 쪽에서 정한 것)

- **반반 분할:** 한 시야를 가운데에서 반으로 나눔. 왼쪽 반 = 실제 화면(PS1), 오른쪽 반 = 기계 눈(글자). 같은 카메라 자리·화각.
- **4면 돌아보기(러스티 레이크식):** 뗏목 위 한 자리에서 90°씩.
  - 앞: 잠긴 건물·가로등 / 오른쪽: 일터(기름 걷는 바지선, 오일펜스, 멀리 유조선 잔해) / 뒤: 떠다니는 물건만 / 왼쪽: 마을(옥상 섬 판잣집)
  - 마을·일터는 배경으로만 씀.
- **기계 눈 글자 = A 방식(표면 글자):** 글자가 물체 표면에 붙어 물체와 같이 움직임.
  - B 방식(2D 이름표 + 점선 윤곽)도 셰이더·렌더 도구에 남아 있음. 세상 화면에서 A/B 중 무엇을 쓸지는 아직 미정, 살펴보기는 A로 확정.
- **눈 바꿔 끼우기:** 화면 짜임은 그대로, 글자 쪽(오른쪽 반)의 **색과 단어만** 바뀜.
  | | 기본 눈 (처음부터 낀 눈) | 바꿔 끼운 눈 |
  |---|---|---|
  | 단어 | 낯선 말 (예: 기름 → 비단) — **지금은 임시 단어** | 지구인이 아는 말 (기름·건물·병 …) |
  | 모르는 것 | 병·부표·상자·유조선 → `? # % ※ ◇ …` 기호가 뒤섞임 + 분홍 | 다 앎 |
  | 색 (임시) | 크림 종이 + 남색 글자 + 분홍 | 남보라 바탕 + 흰 글자 + 민트 |
- **살펴보기:** 물건을 화면 가운데에 띄우고 360° 돌려 봄. 배경은 어둡게 흐림. 물건 중심이 반반 경계(시선의 중심).

---

## 5. 각 부분 쓰는 법

### 5-1. 유막 바다 (`Sea/`)
- `oil_sea_tile.fbx`: 48m × 48m 로우폴리 타일, 가장자리끼리 맞물림. 바둑판처럼 이어 붙이면 됨 (World.unity는 7×7).
- 재질 `M_OilFlipbook` / 셰이더 `Rainbow/OilFlipbook`: 미리 구운 4×4 연속 그림(16장)을 돌려 기름이 흐르는 것처럼 보임.
  - `_FPS`·`_Scroll`: 흐르는 속도
  - `_WaveAmp`·`_WaveLen`: 출렁임
  - `_SnapRes`: PS1 정점 떨림
  - `_MipSharp`(기본 0.3): 멀리서 색이 회색으로 뭉개지는 것을 줄임
- 시간은 `_Time`으로 감 (그림은 매번 다른 장면이 찍힘 — 정상).

### 5-2. 소품·하늘 (`Props/`)
- 모델은 Blender에서 만든 FBX. **FBX 루트는 Y축 180° 돌려야** Blender와 같은 방향 (World.unity 배치는 이미 반영).
- 재질 `Props/Materials/M_*.mat`: VNTG `PSXMaster_URP` 셰이더(빛 받음, 정점 떨림 48, 텍스처 일그러짐 켬) + 작은 그림(16~64px, 점 필터).
- 하늘: `SkyDome.fbx`(반지름 1 구, 150배) + `Rainbow/SkyDomeTex`(항상 맨 뒤에 그림) + `sky_512x256.png`(보랏빛 하늘·분홍 구름, 무지개 없음). **카메라 위치를 따라다니게** 해야 함.
- Blender 재질 이름 뒤에 `.001` 같은 꼬리가 붙은 경우가 있어, 재질 매칭 시 꼬리를 무시해야 함 (도구에 반영됨).

### 5-3. PS1 화면 설정 (`Settings/`)
| 파일 | 해상도 | 색 단계 | 체크무늬 | 쓰는 곳 |
|---|---|---|---|---|
| `World_PSX` | 426×240 | 64 | 0.08 | 세상 |
| `Inspect_PSX` | 852×480 | 96 | 0.04 | 살펴보기 (디테일 살림) |
- Global Volume에 넣고, 카메라 렌더러를 `PSX_Renderer`로.
- 공통: 주변광 (0.62, 0.58, 0.66), 안개 끔.
- ⚠ 코드로 VolumeProfile을 만들 때 `profile.Add()`만 하면 설정이 파일에 저장되지 않음 → `AssetDatabase.AddObjectToAsset` 필수.

### 5-4. 오른눈 글자 (`RightEye/`)
- **`Rainbow/TextSurface`** (A 방식, 확정): 기계 눈 카메라에서 물체마다 이 재질로 바꿔 그림.
  - 재질 값:
    | 값 | 뜻 |
    |---|---|
    | `_WordId` | 단어 번호. 1 = 바다, 2 = 이름 없는 물체, 3~ = `word_map.json` 항목 순서 (0번째 항목 = 3) |
    | `_GlyphSize` | 글자 크기(m). 지금은 물체 크기에 비례: 작은 물건 4~7cm, 뗏목 10cm, 건물 ~1m, 바다 30cm |
    | `_Seed` | 물체마다 다른 수 (기호 섞임이 물체마다 달라지게) |
    | `_NoSnap` | 1이면 손에 들고 돌리는 물건용 |
  - 전역 값(스크립트에서 `Shader.SetGlobal…`):
    | 값 | 뜻 |
    |---|---|
    | `_TxAtlas` | 글자판 |
    | `_TxWords` | 단어표 (32×32 R8 그림: 줄 = 단어 번호, 칸 0~30 = 글자판 번호, 칸 31 = 글자 수) |
    | `_TxPaper` · `_TxInk` · `_TxAccent` | 바탕 · 글자 · 강조색 |
    | `_TxPoolStart` · `_TxPoolCount` | 기호 묶음의 시작 번호와 개수 |
  - **눈 바꿔 끼우기 = `_TxWords`(단어표)와 색 3개만 바꾸면 됨.** 단어표 줄이 비어 있으면 그 물체는 '모르는 것'(기호 뒤섞임 + 강조색).
- `word_map.json`: 항목마다 `match`(물체 이름 앞부분), `alien`(기본 눈 단어), `earth`(바꿔 끼운 눈 단어). 바다는 `sea`.
  - **단어를 바꾸면 글자판을 다시 만들어야 함** (새 글자가 없으면 빈칸):
    `python3 Blender원본/오른눈글자판/make_hangul_atlas.py <word_map.json> <hangul_atlas.png>` → `hangul_atlas.png` + `hangul_atlas_chars.txt`를 `RightEye/`에 덮어쓰기.
  - 필요: Python 3 + Pillow + D2Coding 글꼴. 스크립트 안의 글꼴 경로는 만든 사람 컴퓨터 기준이라 고쳐야 함.
- B 방식용: `Rainbow/ViewDepthNormal`(물체 번호·거리 그림) + `Rainbow/GlyphCells`(칸 글자 그리기). 칸 글자 정하는 법은 `Editor/RainbowArtTools.cs`의 `RenderRightEye` 안 `Cells()` 참고.

### 5-5. 살펴보기 (`Inspect/`, `Scenes/Inspect.unity`)
- Play 조작:
  | 입력 | 하는 일 |
  |---|---|
  | 마우스 끌기 / Q·E / W·S | 돌리기 |
  | 휠 | 가까이·멀리 |
  | R | 처음 자세 |
  | **Space** | **눈 바꿔 끼우기** |
  | Tab | A ↔ B (비교용) |
- 짜임: 같은 자리 카메라 3대 + 같은 자리 병 3벌.
  | 카메라 | 렌더러 | 보는 레이어 | 병 재질 |
  |---|---|---|---|
  | 실제 | PSX_Renderer | 30 | PS1, 정점 떨림 끔 |
  | 글자 | Default_Renderer | 31 | TextSurface, `_NoSnap` 1 |
  | 마스크 (B용) | Default_Renderer | 28 | 흰색 |
  - 배경판은 레이어 29.
  - 두 카메라의 그림을 UI RawImage 두 장(왼쪽 반·오른쪽 반)으로 붙임.
  - **레이어 28~31을 이 용도로 씀** — 다른 곳에서 쓰면 번호를 바꿔야 함 (`RainbowArtTools.cs`의 `L_*`).
- 배경 그림(`inspect_bg_A/_A_earth/_B.png`)은 지금 **미리 만든 한 장**(앞쪽 시점을 흐리고 어둡게).
- 살펴보기용 페트병(`BottleInspect.fbx`, 1048면)은 세상에 떠 있는 병(124면)과 다른, 자세한 모델.

---

## 6. 아직 안 된 것 (개발에서 이어서 할 일)

| 할 일 | 메모 |
|---|---|
| **세상 화면의 실시간 반반 분할** | 지금은 렌더 도구(메뉴 3)로 그림만 확인함. 살펴보기와 같은 방식 추천: 같은 자리 카메라 2대(실제 = PSX_Renderer / 글자 = Default_Renderer, TextSurface 재질을 쓴 복제본 레이어) → RawImage 두 장으로 반씩 |
| **4면 90° 회전 조작** | 카메라 자리 (0, 1.7, -0.6), 앞 방향은 (0, 0.2, 14)를 봄. 90°씩 부드럽게 돌기 |
| **세상 화면 눈 바꿔 끼우기** | `_TxWords`·색 전역값만 바꾸면 됨 (5-4) |
| **살펴보기 배경을 실시간으로** | 살펴보기를 여는 순간 화면을 찍어 흐리고 어둡게 |
| **단어 매핑 확정** | 기본 눈 낯선 말은 임시 — 기획에서 확정하면 `word_map.json` + 글자판 다시 만들기 |
| A 방식 바다 글자 방향 | 바다의 단어가 앞을 볼 때만 바로 읽힘(옆·뒤에서는 눕거나 거꾸로). 보는 면에 맞춰 돌려야 함 |
| 바꿔 끼운 눈 색 | 임시 안 (남보라 + 흰 글자 + 민트) |

---

## 7. Unity 6.6에서 열 때 주의

- 6.6에서는 확인하지 못함. 열었을 때 먼저 볼 것:
  1. **VNTG가 6.6에서 도는지.** 같이 든 것은 'Unity 6.3 이상용' 판. 6.6에서 깨지면 GitHub(`Colby-O2/VNTG`의 downloads 브랜치)에 새 판이 있는지 확인. 안 되면 PS1 셰이더(`PSXMaster_URP`)와 화면 효과가 깨짐.
  2. 직접 만든 셰이더 6개(`Rainbow/…`)는 URP의 기본 HLSL 함수만 씀 — 보통 그대로 됨. 분홍으로 나오면 콘솔 에러 확인.
  3. 도구의 그림 저장(`RenderPipeline.SubmitRenderRequest`)은 에디터 확인용일 뿐, 게임 실행과는 무관.
- 프로젝트를 만들 때 URP 템플릿이 자동으로 만드는 URP 설정 파일은 그대로 두면 됨. 메뉴 0이 렌더 파이프라인만 VNTG 것으로 바꿈.

---

## 8. 다시 만들기 (Blender 5.3)

| 대상 | 명령 (`Blender원본/` 안에서) |
|---|---|
| 유막 바다 | `Blender -b -P 유막바다/scripts/build_oil_sea_asset.py -- 유막바다 vividB` |
| 소품·하늘 | `Blender -b -P 장면소품/scripts/build_scene_props.py -- 장면소품 유막바다/tex/oil_ramp_16bands.png` |
| 살펴보기 페트병 | `Blender -b -P 장면소품/scripts/build_inspect_bottle.py -- 장면소품 유막바다/tex/oil_ramp_16bands.png` |

- 유막 바다 팔레트:
  - **`vividB`(확정)** = 선명한 기름띠 + 밝은 코발트 물
  - 다른 이름은 지난 시안 (ref2 · vivid · vividC · swirl 등)
- 다시 만든 fbx·그림은 Unity의 `Assets/RainbowArt/…` 같은 자리에 덮어쓰기 (.meta는 그대로 두기 → 연결 유지).

## 9. 버전
- v1 (2026-12-01): 첫 전달. 바다 vividB, 4면 장면, 오른눈 A/B + 두 눈, 살펴보기(페트병). VNTG(공백 수정판) 동봉.
