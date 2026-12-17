# 에셋 자리표 (임시 → 진짜로 갈아끼우기)

> 코드는 그림·소리·애니메이션을 **"자리(slot)"** 로만 참조한다. 진짜 파일이 오면 자리에 꽂기만 하면 된다.
> 팀원은 파일을 `Playtest/incoming/art/` 또는 `incoming/sound/`에 넣고, 파일 이름을 아래 **"받을 파일 이름"** 에 맞춘다(안 맞아도 됨, Codex가 물어봄).
> Codex는 임시 그림·소리를 만들 때마다 이 표에 한 줄 추가한다.

## 받는 형식 (팀원 전달용)

- 소리: `.wav` (44.1k 또는 48kHz), 앞뒤 무음 잘라서. 짧은 효과음은 1초 이내.
- 2D 그림/UI: `.png` 투명 배경, 원본 크기 그대로. 프레임 애니메이션이면 `이름_00.png, 이름_01.png …` 또는 한 장짜리 시트 + 칸 수 메모.
- 3D 애니메이션(손 등): `.fbx` (모델 + 애니메이션 클립 포함), 클립 이름 메모. 1인칭이라 **카메라 기준 어디에 보이는지** 참고 그림/영상 한 장 같이.

## 자리표

| 자리 이름 | 쓰는 곳 | 지금 상태 | 받을 파일 이름 | 길이·크기 맞춤 | 상태 |
|---|---|---|---|---|---|
| `Lens.ClickSound` | M2 렌즈 교체 "딸깍" | 빈 자리 | `sfx_lens_click.wav` | 교체 연출 0.8초 중 렌즈 들어가는 순간 | 대기 |
| `Lens.FrameGraphic` | M2 시험테 테두리 | Texture2D 슬롯 있음; 비어 있으면 임시 흰 링 | `ui_trial_frame.png` (3D 테는 추후 연결) | 오른쪽 반 화면 중심 | 대기 |
| `Lens.SwapHandAction` | M2 손으로 렌즈 바꾸는 동작 | AnimationClip 슬롯 있음; 비어 있으면 테만 움직임 | `hand_lens_swap.fbx`의 클립 | 교체 연출 길이를 **애니메이션 길이에 맞춰 자동 조정** | 대기 |
| `Hint.Controls` | M1 조작 힌트 HUD | 임시 영문 상자 | `ui_hint_*.png` | — | 대기 |
| `Hook.ThrowAction` | M3 갈고리 던지기 | AnimationClip 빈 슬롯 + LineRenderer 임시 갈고리 | `hook_throw.fbx` | 유효 클립 길이 우선; 없으면 소리 길이/기본 1.3초 | 대기 |
| `Hook.Sound` | M3 갈고리 던짐·걸림 | `Data/HookPull.wav` 합성 임시음 | `sfx_hook_*.wav` | 현재 1.3초; 더 긴 소리로 교체하면 연출 길이도 맞춤 | 대기 |
| `Bottle.SurfaceSound` | M3 페트병 떠오름 | `Data/BottleSurface.wav` 합성 임시음 | `sfx_bottle_surface.wav` | 기호 등장 순간 재생, 현재 0.6초 | 대기 |
| `Hand.SlotIcon` | M3 손 인벤토리 칸 | `Data/HandBottle.asset` 임시 48×48 병 아이콘 | `ui_hand_slot.png` | 64×64 기준 칸에 맞춤 | 대기 |
| `Ambience.Sea` | 전체 바다 배경음 | 없음 | `amb_sea_loop.wav` (끊김 없는 반복) | — | 대기 |

### M2 슬롯 연결

`LensController` Inspector의 `Lens.FrameGraphic`에 투명 PNG(Texture2D), `Lens.SwapHandAction`에 AnimationClip을 연결한다. 빈 슬롯/빈 클립이면 기존 0.8초 연출을 유지한다. 유효한 손동작 클립은 교체 시작 시 길이를 읽어 전체 교체 시간에 반영한다. 손 모델·리그의 실제 재생 연결은 아트 수령 후 진행하며, 이번에는 요청대로 클립 참조 자리만 마련했다. 프레임 이미지가 비어 있을 때 쓰는 임시 링은 런타임에 생성한다.

### M3 슬롯 연결

`Playtest/Build M3 Bottle Flow`가 `Assets/Playtest/` 안에만 임시 에셋을 생성한다. 씬 `M3 Bottle Flow/M3 Bottle`의 `BottleFlow`에 소리·아이콘 슬롯이 있다. 빈 소리는 무음, 빈 아이콘은 Bottle 글자로 동작한다. `hook`은 `Temporary Hook`의 LineRenderer이며 재질은 `Materials/Hook.mat`. `Hook.ThrowAction`은 현재 길이 참조용으로, 최종 모델·리그 클립 재생은 아트 수령 때 연결한다. 생성 메뉴 재실행 시 M3 연결과 슬롯은 임시 기본값으로 재설정되므로 최종 에셋 연결은 생성 후 진행한다.

### M4 가방·도감·글자판

- `M4 Journal Bag`: 뒤쪽 임시 큐브 가방/덮개, `Materials/JournalBag.mat`. 최종 모델·도감 그림으로 교체 예정. `flap` Transform이 덮개 자리이며 `Bag.OpenAction`(AnimationClip), `Bag.OpenSound`(AudioClip)은 빈 슬롯. 빈 클립은 0.3초, 유효 클립은 해당 길이에 맞춰 임시 덮개를 움직임. 실제 리그 재생은 최종 모델 수령 후 연결. 빈 소리는 무음.
- 도감 UI: 기존 IMGUI + 새 Input System 직접 클릭 처리. 한글 UI는 macOS Apple SD Gothic Neo를 런타임 참조(설치·복사 없음). UI 전면 교체 때 폰트·배치도 교체.
- `Data/M4/hangul_atlas.png`, `_chars.txt`, `word_map.json`: 원본에서 분리한 글자판·후보 3개. `씨·숨·통·치` 추가. 월드/살펴보기 두 눈의 단어표 4개도 같은 폴더에 Linear R8_UNorm으로 생성. 선택 이름은 런타임 복제 단어표에만 기록하여 다음 Play에 남지 않음.
- 출처: [네이버 D2Coding 공식 1.3.2 릴리스](https://github.com/naver/d2-coding-font/releases/tag/VER1.3.2), D2Coding Bold(TTC index 1), OFL. `tools/fonts/D2Coding-Ver1.3.2-20180524.ttc`는 생성 전용이며 git 제외. Pillow 11.3.0은 `tools/.venv`에만 설치. 재생성 절차는 PROGRESS M4 항목.

- M4 피드백: 도감의 빈 이름/명명 완료 항목에 `BottleFlow.SlotIcon`(기존 `Hand.SlotIcon`)을 그대로 재사용. 별도 썸네일 에셋 없음. 뒤쪽 갑판 연장은 Playtest 씬의 Raft/Raft_Text Transform만 변경하며 원본 FBX/재질은 보존.

### M-OPS 시작 문구

- `Assets/Playtest/Data/OpeningText.txt`: 한국어 세계관 임시 문구 두 줄. `Exhibition Session.openingText`에 연결. 파일 수정 후 맥 빌드 재생성; 오른눈 글자판 재생성 불필요(OS 한글 폰트 UI).
- 빌드 커서는 `ExhibitionSession`의 임시 화살표와 기존 `WorldPointer` 호버 화살표를 사용한다. 별도 아트 파일 없음.

### POLISH P1 눈 분리

- `Materials/Text_Utility.mat`: 가방/덮개와 임시 갈고리의 기계 눈용 TextSurface 재질. 실물 재질은 유지하며 교체 시 글자 복사본도 함께 유지한다. `TextHook.source`로 현재 줄의 위치를 동기화. 최종 생성 모델 교체는 P7.

### POLISH P2 저사양 복사본

- `Data/Budget/`: 바다 flipbook/배경 PNG와 대응 재질은 원본 복사본이며 최대 512px import. 소스 PNG 자체 해상도는 보존되어 재import 값으로 교체 가능. 한글 D2Coding 글자판은 그대로.
- `OilSeaTile_Low.asset`(858삼각형), `BottleInspect_Low.asset`(1000삼각형): 원본 위치 양자화 후 퇴화면 제거, UV/서브메시 유지. 세상 실제/글자 및 살펴보기 세 벌이 각각 같은 복사본을 참조. 최종 소품 교체 시 같은 예산 검사 적용.
- 기존 BottleSurface/HookPull 임시 WAV는 Vorbis quality 0.5. 소리 내용은 P9에서 교체 예정.

### POLISH P3 수집 슬롯

- `SalvageItem.realModel / textModel / inspectModel / slotIcon`: 5개 물건의 세상·글자·살펴보기·손 아이콘 교체 슬롯. 병은 기존 상세 모델, 부표/상자는 원본 로우폴리 소품을 씬 복사하여 사용.
- `Data/Salvage/`: 행별 TextSurface 재질·테두리 공용 재질과 48px 손 아이콘. 사진(액자+가족 형태)·팔(손가락 포함)은 기본 큐브 합성 임시 모델이며 P7 최종 아트로 교체. 각각 132/84삼각형(실물 기준), 물체당 1000 이하.
- `WorldTextSurface`의 테두리 폭/숨쉬기와 잠김 깊이 투명도·작은 글자·흐림으로 표시. 별도 후처리·추가 RT 없음. 사진/팔 단어 행13/14는 P6까지 빈 행 유지.

### POLISH P4 수면 효과

- `Data/Salvage/SurfaceSplash.wav`: 필터 노이즈+짧은 기포음으로 합성한 0.45초 모노 물소리(22050Hz, Vorbis quality0.5). 기존 `BottleFlow.surfaceSound` 슬롯에 연결, P9에서 함께 청감 조정.
- `SalvageItem.surfaceRings`: 양쪽 레이어별 32절점 LineRenderer, `SurfaceRipple.mat`(TextSurface 계열). `rippleSeconds / rippleRadius`로 1.3초/0.7m 조정, 새 RT·후처리 없음.

### P6 확정 이름 글자판 (2026-12-02)
- `Data/M4/word_map.json`: 물건5개×이름3개, FamilyPhoto/Arm 아랫눈 행13/14 추가. `hangul_atlas.png` D2Coding 1024px/119자, 기존90자 모양 동일. 원본 RightEye 미수정. `SalvageItem.namingCandidates/wordRow`를 `PolishNaming.Apply`에서 연결. UI 글꼴은 P8 별도 교체.

### P7 생성 아트 (2026-12-02)
- `Data/PolishArt/FamilyPhoto.png`: 내장 imagegen 원본,128px import. Frame/Picture62tri, WaterloggedArm340tri, Hook72tri, Rope20tri×4. `LowPolyProp.shader` 단순 면 명암·정점 스냅, 그림자 없음. 실물30/글자31 복사본 연결.
- `LensHand.asset`340tri→`LensHandGraphic.asset`256px 베이크, 렌즈 `frameGraphic` 슬롯 연결. `ArmIcon.asset`256px·사진 아이콘 연결. `PolishArt.Apply` 반복 생성, 외부 아트 원본 미수정. 전체 프롬프트/경로/슬롯은 GENERATED_ART.md.

### P8 종이 UI (2026-12-02)
- `Data/PaperUI/NeoDunggeunmoPro-Regular.ttf`: Neo둥근모 Pro v1.020, [공식 배포](https://github.com/neodgm/neodgm-pro/releases/tag/v1.020). SIL OFL1.1 원문 `NeoDunggeunmoPro-LICENSE.txt` 포함, 폰트 파일 미수정. Unity6.6 IMGUI Controls/Customization 공식 문서 기준 기존 UI 유지.
- `CrumpledPaper.asset`:256×128 절차 생성, 삼각 면 명암·접힌 선·결·불규칙 테두리. `Cursor/CursorHover.asset`:36×36 크림/분홍·남색 테두리. PaperUI 직렬화 슬롯으로 교체, `PolishUI.Apply` 반복 연결. 기계 눈 글자판은 P6 이후 변경 없음.

### P9 합성 소리 (2026-12-02)
- `Tools/make_polish_audio.py`: 고정 seed의 자체 합성, 외부 음원/패키지 없음. `Data/Audio/Sea.wav`23.65초 stereo 필터 노이즈·6/8초 파도·교차 혼합 루프, SeaAmbience.volume0.4/1.5초 fade.
- Lens0.12초, Throw0.58초, Catch0.22초, Paper0.28초, Surface0.55초. 기존 렌즈/갈고리/부상/도감 슬롯과 새 catchSound 연결. 효과음 source0.45~0.55. 전부 Vorbis0.6; 파도 CompressedInMemory, 효과음 DecompressOnLoad. P9 Sea Audio 한 곳에 활성 Listener1개, 살펴보기에서도 유지.

### 12/9 물건과 제목

- `Data/Story`의 ArmFound와 ArmRegrown은 보관 전후의 팔 메시다. StoryDetailArt가 빗의 감긴 머리카락, 지도에 팬 네 줄, 알 안 아기의 눈꺼풀과 아가미도 생성한다. TideTitle은 앨리스 디지털코딩체의 글자에 깊이와 유막색 옆면을 준 입체 메시다. 첫 화면과 엔딩에서 같은 메시를 사용한다.

- `Data/Audio/SurfacePlop.wav` — 기존 SurfaceSplash 물소리에 짧은 물방울 소리를 섞은 0.45초 부상음. FirstPlay.emergenceSound에 연결.

### 12월 16일 Unity 원본 폴리싱

- `Data/Audio/EyeSeat.wav`는 오른눈이 다른 몸에 끼워지는 순간의 0.48초짜리 전용 효과음이다.
- V3의 `WebbedHandGrown`은 다섯 손톱을 연장했고, `DrownedHead`는 왼눈 앞의 끈과 눈·목 단면 텍스처를 수정했다. `PlayerBodyDrag`에는 오른손으로 눈을 짚은 채 왼팔을 바닥에 대는 `CrawlBrace` 변형을 추가했다.

- 12월 16일 후속 수정에서 `PlayerBodyDrag.fbx`의 전신 변형 `CrawlBrace`와 `CrawlReach`를 만들었다. `SubmergedCity.shader`는 입수 장면에서 건물 텍스처의 대비·채도·선명도를 거리에 따라 낮춘다.

- `Resources/KnifeScrape.wav`는 손을 자르는 순간에 작게 재생하는 0.54초 합성 마찰음이다. FirstPlay의 Cut Sound 슬롯에서 교체할 수 있다.
