# 작업 기록

> 형식: `## YYYY-MM-DD M{n} 제목` → 한 일 / 남은 문제 / 다음. 최신이 아래.

## 2026-12-02 준비

- 기획 초안(`DESIGN.md`), 계획(`PLAN.md`), 작업 규칙(`AGENTS.md`) 작성. 팀 확인 전이라 `[가정]` 항목 많음.
- 다음: M0 세팅.

## 2026-12-02 기획 확정 반영

- 갈림길은 1125 + 아트 README 기준. 렌즈 교체 = Space(시험테 느낌), 페트병 = 클릭 → 갈고리 → 살펴보기 → 손 인벤토리, 세상 글자 = A 방식, 맥 빌드 교실 전시(리셋 키 + 자동 리셋).
- PLAN에 M-OPS(전시용 마무리) 추가. OPERATOR.md 초안.
- 다음: 첫 스레드 점검 → M0.

## 2026-12-02 Codex 점검

- 환경: git 2.51.2, Node v22.18.0, Unity CLI 1.0.0(1.1.0 업데이트는 보류), 에디터 6000.6.8f1. 3D drill에 Pipeline 1.0.0-pre.1 → 같은 방식 재사용 가능, 새 프로젝트에도 Pipeline 설치 필요.
- `unity status` = STATUS_NO_INSTANCES (에디터 꺼져 있었음). 실제 접속은 M0에서 확인.
- 점검 제안 5개 채택 → DESIGN/PLAN/OPEN_QUESTIONS 반영. 리셋은 동기 씬 재로드 우선.
- 다음: M0.

## 2026-12-02 M0 로컬 프로젝트 준비 (미완료)

- Unity CLI로 `RainbowPlaytest/` 생성: 6000.6.8f1, 설치된 Universal 3D 템플릿(urp-blank-17.2.6), URP 17.6.0, 새 Input System. `--no-cloud`로 생성하여 Cloud 조직·프로젝트 연결 없음. 상위 `.gitignore`에 Unity 생성 파일 제외 규칙 추가.
- Pipeline 1.0.0-pre.1은 CLI 최소 버전 제한으로 거절됨. 기본 설치 명령으로 Pipeline 1.0.1 설치 성공. 설치 후 `unity status`는 `STATUS_NO_INSTANCES`: 실제 연결은 아직 미검증.
- 초기 headless 생성 로그에 `Shader Hidden/ChartRasterizerHardware is not supported: GPU does not support conservative rasterization` 출력. 수정하지 않음. VNTG/RainbowArt는 아직 가져오지 않았으며, 화면·콘솔 검증과 스크린샷 및 커밋은 미완료.
- 다음: 사용자가 Unity Hub에서 기존 RainbowPlaytest를 열기 → 실제 Pipeline 연결 확인 → VNTG → RainbowArt → Rainbow 메뉴 0 → M0 검증. 새 프로젝트를 다시 만들지 않음.

## 2026-12-02 M0 연결·아트 설치, Inspect 입력 충돌로 미통과

- `unity status`: RainbowPlaytest / 6000.6.8f1 / port 7800 / ready. Pipeline 1.0.1 실제 연결 확인.
- VNTG → RainbowArt → `Rainbow/0. 프로젝트 설정 (VNTG 연결)` 순서 완료. VNTG 자동 설정 팝업은 Not Now로 닫고 메뉴 0에서 연결. 외부 소스·원본 씬은 수정하지 않음(메뉴 0이 만드는 PSX 설정은 요청된 작업).
- World Play 렌더 확인, Inspect 초기 화면 확인. 분홍 오류 재질은 보이지 않았음. 스크린샷: `docs/screens/M0_World.png`, `M0_Inspect.png`. 초기 설치 경고: VNTG Reflection Probe Node deprecated, USS text-align 등.
- Inspect Play에서 `InvalidOperationException: You are trying to read Input using the UnityEngine.Input class, but you have switched active Input handling to Input System package in Player Settings.` 발생. 위치: `Assets/RainbowArt/Inspect/InspectView.cs:98`. 원문은 `docs/screens/M0_Inspect_error.json`. 원본은 구형 Input API를 사용하여 프로젝트의 새 Input System 전용 규칙과 충돌. Play 종료, 콘솔 유지.
- M0 미통과: Inspect 회전·줌·Space 확인 불가. 커밋하지 않음. 다음 제안: Inspect 씬/스크립트를 Assets/Playtest로 복사한 뒤 입력 부분만 새 Input System으로 변경하여 다시 검증(원본 보존). M1 진행 안 함.

## 2026-12-02 M0 Inspect 복사본 입력 수정, 아랫눈 표시 불일치로 중단

- 사용자 승인에 따라 `Assets/Playtest/Scripts/InspectView.cs`로 복사, Rainbow.Playtest 네임스페이스와 새 Input System 적용. `Editor/M0Setup.cs`의 Playtest/Build M0 Inspect Scene 메뉴가 원본 씬을 복사하고 스크립트 참조만 바꿈. 생성 씬은 `Assets/Playtest/Scenes/M0_Inspect.unity`.
- 컴파일 성공. 실제 Input System 이벤트로 Space 왕복, 드래그 회전, 휠 줌(거리 0.46→0.43), R 자세 초기화 확인. 현재 Unity 콘솔 에러/경고 0. 과거 원본 씬 입력 오류는 Pipeline 기록에 남아 있으며 수동으로 지우지 않음. 아트 Editor 스크립트의 obsolete 컴파일 경고는 별도 존재.
- 시각 비교에서 추가 불일치 발견: 아랫눈은 남보라/민트로 전환되지만 기준 그림의 ‘병’ 대신 기호가 표시됨. `inspect_word_table_earth`는 R8 32×32이고 CPU 읽기에서 행 3의 길이=1/255, 첫 글자=33/255로 데이터 존재. 셰이더 또는 텍스처 해석 문제 의심, 원인 미확정. 관련 콘솔 에러 원문은 없음. 셰이더 수정 금지 요청에 따라 수정하지 않고 Play 종료.
- `docs/screens/M0_Inspect.png` 갱신, `M0_Inspect_Earth.png`에 불일치 증거 저장. M0 합격·커밋·M1 진입 보류. 다음: 현재 6.6 표시 문제의 읽기 전용 원인 조사 또는 아트 검증 버전 6000.3.4f1 비교 여부를 사용자 결정.

## 2026-12-02 M0 완료

- 원인: 단어표의 GPU 형식 R8_SRGB가 숫자 데이터에 색 보정을 적용하여 길이 1을 0으로 읽게 함. 동일 바이트의 Linear R8_UNorm 복사본으로 ‘병’ 표시 정상화 확인. M0Setup이 Assets/Playtest/Data에 두 단어표를 만들고 복사 씬에 연결. 셰이더와 Unity 버전 변경 없음.
- InspectView 복사본은 새 Input System 및 런타임 배경 재질 인스턴스를 사용. 원본 배경 재질에 렌즈 전환이 저장되지 않도록 하고 원본 재질 복원. 원본 코드와 씬 보존. 메뉴 0의 PSX 설정 두 개만 요청된 재생성 결과로 변경.
- 검증: Pipeline ready, 최종 새 코드 컴파일 오류/경고 0, Play 콘솔 현재 오류/경고 0. 생성 메뉴 두 번 실행 성공. Space 왕복, 드래그 회전, 휠 줌(0.46→0.43), R 초기화 확인. 기존 아트 Editor 코드의 obsolete 경고는 보존.
- 사용자 확인: ‘세 가지 모두 됩니다’ — 기호↔병, 회전, 줌 통과. World 및 Inspect 기본눈/아랫눈 스크린샷 확인, 오류 분홍 재질 없음. 증거: docs/screens/M0_World.png, M0_Inspect.png, M0_Inspect_Earth.png. 최종 Play 종료.
- 상위 Git 저장소의 .gitignore와 Playtest만 첫 커밋. Cloud 연결 없음. 다음은 M1이며 아직 시작하지 않음.

## 2026-12-02 M1 구현·자동 검증 완료 (사용자 손맛 확인 대기)

- World 원본을 읽어 `Assets/Playtest/Scenes/Playtest.unity`를 만드는 `Playtest/Build M1 Scene` 메뉴 추가. 원본 생성 메뉴는 호출하지 않으며 RainbowArt/ColbyO 변경 없음. 실제/글자 레이어 30/31, PSX/Default 렌더러 두 카메라와 전체 화면 RT의 절반 UV를 사용. 생성 메뉴 반복 실행 확인. `Camera.CopyFrom`의 변환 이중 적용을 찾아 로컬 위치·회전을 초기화했고, 최종 양쪽 위치·회전·투영 일치를 검증.
- 새 Input System으로 A/D 0.35초 90° 회전, 회전 중 입력 무시, 자유 커서, 호버/클릭 인터페이스와 호버 화살표, 첫 회전 또는 30초까지 임시 조작 힌트 구현. W는 30분 이내에 고정 위치에서 28° 숙이기 구현: W 재입력 또는 S 복귀. W 무반응 처리 불필요. 속도·각도는 WorldView 직렬화 필드로 조정.
- M0 sRGB 문제 재발 방지: `Data/world_word_table.asset`, `world_word_table_earth.asset`를 Linear R8_UNorm/Point/Clamp로 생성. 기존 한글 글자판과 임시 단어 그대로 사용, 글자판 재생성 없음. M0 Inspect 복사본 보존. `Shaders/WorldTextSurface.shader`는 원본 복사본에 바다 글자 좌표의 시선 yaw 회전만 추가하여 4면에서 ‘비단’을 바로 읽게 함. 원본 셰이더 수정 없음.
- 검증 순서: 컴파일 성공(신규 코드 경고 없음) → Play 콘솔 에러/경고 0/0 → 각 방향에 실제 D 입력 후 `docs/screens/M1_Front.png`, `M1_Right.png`, `M1_Back.png`, `M1_Left.png` 저장·육안 확인. 추가 `M1_Close.png`, `M1_Hint.png`. 기본눈 바위/등뼈/고래/둥지/비단 표시, 분홍 오류 재질 없음, 경계의 뗏목·바지선·마을 위치 연결 확인. PSX 고유 픽셀 떨림 및 실제 바다 파동과 글자 바다의 평면 차이는 남음.
- 재현 가능한 자동 검증 원본은 `Assets/Playtest/Editor/Checks/*.cs.txt`와 README에 보관(Temp로 복사 후 Pipeline 실행, 게임 빌드에 미포함). 카메라 정렬/Linear 표/W·S 복귀/회전 중 연타 무시/8회 회전/A 역방향/임시 물체의 호버·클릭·호버 해제 모두 PASS. 2560×1440 Game view에서 2초 표본 약 253.2fps; 빌드 성능 수치는 아님. 기존 RainbowArt Editor obsolete 경고는 보존. 최종 Play 종료, 배경 실행 override·auto tick 해제.
- 사람에게 안내한 확인 3개: A/D 연타와 회전 손맛, 4면 경계 연결, W 숙임 후 W/S 복귀. 아직 사용자 확인을 받았다는 뜻은 아니며 M1 손맛 판정 대기. 실제 상호작용 대상/갈고리·살펴보기 연결은 M3 범위라 미구현; 호버/클릭 경로는 임시 검증 물체로 확인 후 제거. 다음: 사용자 확인 후 M2 렌즈 교체. M2 코드는 작성하지 않음.

## 2026-12-02 M1 사용자 확인

- M1 사용자 확인 완료: 회전 손맛, 4면 경계, W/S 모두 OK
- 다음: M2 렌즈 갈아끼우기.

## 2026-12-02 M2 구현·자동 검증 완료 (사용자 손맛 확인 대기)

- `LensController`에 기본눈/아랫눈 상태·교체 중 잠금·전역 글자판/단어표/색·`ResetLens()`를 모음. Space 하나로 기본 0.8초 시험테 교체: 임시 금속색 테 등장 → 옆으로 빠짐/삽입 → 색·단어 변경 → 오른쪽 RawImage 흐림 후 초점 복귀. 연출 중 연타는 예약하지 않고 무시. `clickSound`는 빈 슬롯. `ShowSpaceHint()`만 제공하며 자동 표시는 없음; 첫 페트병 기호 발견 연결은 M3.
- 세상은 M1의 Linear world 단어표, Inspect 복사본은 Linear inspect 단어표를 사용하며 렌즈 상태를 공유. 카메라 렌더 직전에 해당 표 적용, Inspect 실제 눈 배경은 기본 이미지를 유지. 새 Play는 기본눈으로 시작; 향후 리셋은 `ResetLens()`로 진행 중 연출·힌트·전역 값까지 초기화. M3 오버레이 통합 때 월드의 단일 LensController에 inspect 참조를 연결할 것.
- `Playtest/Build M2 Lens Connections`로 기존 두 씬에 연결만 갱신, 반복 실행 확인. M0/M1 생성기도 렌즈 연결을 포함. M1 전체 재생성에서 재질 번호 순서 차이를 발견해 이번 작업의 재생성 변경은 되돌리고 M2 연결만 보존. 외부 아트/원본 씬/패키지/설정 변경 없음. 생성된 Unity YAML의 빈 m_Name 뒤 공백은 Unity 기본 직렬화 그대로 유지.
- 검증: 최종 컴파일 성공 → Play 콘솔 오류/경고 0/0 → 앞쪽 기본눈/아랫눈/교체 68.6% 화면 저장·육안 확인. `M2Verify.cs.txt` 실제 Input System Space 왕복·연타 무시·힌트 호출/숨김·교체 중 리셋·Linear 전역 값 PASS (세상 0.834초, Inspect 0.815초). 아랫눈 상태로 Inspect 씬 전환 시 상태와 inspect 지구 단어표 유지, 기호↔‘병’ 확인. Inspect 두 이미지 왼쪽 반 픽셀 차이 0. 새 Play의 기본눈 초기화 확인. 과거 Pipeline 오류 버퍼는 지우지 않았으며 현재 콘솔 0/0; 외부 아트 obsolete/UAC0005 컴파일 경고는 기존대로 남음. 씬 외부 변경 재로드 팝업 때문에 한 검증 호출이 연결 전 실행돼 실패했으나 팝업 처리·재컴파일·연결 후 재검증 통과.
- 증거: `docs/screens/M2_Front_Default.png`, `M2_Front_Earth.png`, `M2_Swap_Middle.png`, `M2_Inspect_Default.png`, `M2_Inspect_Earth.png`. 마지막은 Play 종료·Playtest 씬 열림·auto tick 해제·배경 실행 override 복원. 독립 빌드는 이번 범위가 아님.
- 사람 확인 안내: (1) Space 교체의 0.8초 손맛과 오른쪽만 변화 (2) 연타 무시와 재입력 왕복. 사용자 손맛 확인은 아직 대기이며 합격 확인을 받은 것으로 기록하지 않음. 사용자 요청에 따라 구현·검증 결과 커밋. 다음: M2 손맛 확인 후 M3 페트병 흐름 및 Space 힌트 연결.

## 2026-12-02 M2 연출 피드백

- 사용자 피드백: 렌즈 교체할 때 화면을 조금 더 어둡게, 블러도 아주 약간 강화.
- 갱신된 AGENTS.md 5-6에 따라 시각 다듬기 요청을 `docs/POLISH.md` 3번으로 기록. 구현·타이밍은 변경하지 않음. M-OPS 직전 다듬기에서 적용 예정; M2 기능 합격을 확인받은 것으로 간주하지 않음.

## 2026-12-02 M2 사용자 확인 완료·에셋 슬롯 준비

- M2 사용자 확인 완료
- AGENTS.md 6장에 따라 LensController에 `Lens.FrameGraphic`(Texture2D) / `Lens.SwapHandAction`(AnimationClip) 직렬화 슬롯 추가. 프레임 슬롯이 비어 있으면 현재 런타임 링을 사용. 손동작 슬롯이 비어 있거나 빈 클립이면 기존 0.8초 교체 유지; 유효한 클립은 시작 시 길이를 읽어 교체 시간에 자동 반영. 손 모델·리그 재생은 아트 수령 후 연결할 자리만 마련했으며 실제 손동작은 이번에 만들지 않음. 두 씬의 슬롯은 비워 둠. ASSETS.md에 타입·연결법·현재 제한 기록.
- 검증: 컴파일 성공, 최종 Play 콘솔 에러/경고 0/0. M2Verify 실제 Space 왕복·연타 잠금·초기화 통과(0.833초). M2Slots 검증에서 Unity 빈 클립도 length=1을 반환함을 확인하여 empty 검사 추가; 최종 빈 클립 fallback 및 유효 1.2초 클립 길이 반영·잠금·완료 PASS. `docs/screens/M2_EmptySlots.png`에서 기존 링과 오른쪽 연출 유지 육안 확인. Play 종료, auto tick 해제, 배경 실행 override 자동 복원.
- 다음: M3. 어둡기/블러 강화와 테 모양 다듬기는 POLISH.md에 보류한 상태 유지. 슬롯 추가 외 기능 확장 없음.

## 2026-12-02 M3 구현·전체 흐름 검증 완료 (사용자 손맛 확인 대기)

- `Playtest/Build M3 Bottle Flow` 메뉴로 기존 Playtest 씬에만 흐름 추가. 기본 35초 이후 뒤쪽을 실제로 보면 오른쪽 기호 먼저 3초 → 실물 떠오름/경계로 이동 2초 → 클릭하면 1.3초 자동 갈고리 → 살펴보기. 재생성 반복 확인. 원본 아트·M0 씬·외부 셰이더·패키지 변경 없음. 기존 장식 병은 그대로이며 상호작용 대상은 새 병 하나뿐.
- M0 Inspect 복사본을 동일 씬의 분리된 오버레이에 연결하고 M2 LensController 하나를 공유. 살펴보기 직전의 두 눈 화면을 저해상도 캡처·블러·어둡게 처리해 배경으로 사용. 회전/줌, 기본눈 기호↔아랫눈 ‘병’, 첫 기호의 ShowSpaceHint(), 우클릭/ESC 종료, 화면 아래 3칸 중 병 칸 클릭 재열기 구현. 오버레이에서는 Tab 비교 모드 비활성화. 손에 넣은 뒤 세상 자유 관찰 누적 20초(재살펴보기 중 정지) → 1.5초 페이드 → 임시 영문 끝 화면/피드백 2개. 시작 문구·자동 리셋은 M-OPS 범위로 남김.
- 갈고리는 임시 LineRenderer, 소리 2개는 합성 WAV, 손 아이콘은 임시 Texture2D. ASSETS.md에 슬롯과 교체법·길이 연동 기록. 최종 리그 클립은 아직 없으며 Hook.ThrowAction은 길이 참조 자리. 보기·음질·영문 UI 다듬기는 POLISH.md 4~6. 기존 한글 글자판/단어 변경 없음.
- 검증: 컴파일 성공 → Play 콘솔 에러/경고 0/0 → 실제 Input System 키/마우스로 처음부터 끝 화면까지 PASS. `Editor/Checks/M3Verify.cs.txt`에 재현 절차 저장. 기호 선행/클릭 잠금/레이캐스트 건짐/회전·줌/렌즈 공유/우클릭·ESC/손 칸 재열기/관찰 시간/끝 화면 확인. 최종 자유 관찰 20.00038초, 13,096프레임 진행. 첫 검증에서 손 칸 IMGUI 클릭 경로 실패를 발견하여 새 Input System 직접 입력으로 수정 후 전체 재검증 통과. 실제/글자 병 변환값 일치 확인, 파동에 가리는 정도를 줄이기 위해 수면 높이 조정 후 다시 전체 통과.
- 증거: `docs/screens/M3_Symbols.png`, `M3_Floating.png`, `M3_Hook.png`, `M3_Inspect_Default.png`, `M3_Inspect_Earth.png`, `M3_Hand.png`, `M3_End.png`, `M3_Console.json`. 화면 직접 확인: 오른쪽 기호, 경계의 병, 갈고리, 살펴보기 기호/‘병’, 손 3칸, 끝 화면 표시. 기존 외부 RainbowArt obsolete/UAC0005 컴파일 경고는 보존. 과거 Pipeline 버퍼는 지우지 않았으며 최종 현재 콘솔 0/0. Play 종료, auto tick 해제, 배경 실행 override 복원. Unity가 추가한 무관한 URP 설정 직렬화는 복원.
- 사람 확인 안내: (1) Play 후 D 두 번, 약 35초 뒤 병 클릭/갈고리 (2) 드래그·휠·Space 후 우클릭/ESC (3) 손 칸 재열기와 20초 후 끝 화면. 손맛·음질의 사용자 합격은 아직 대기. 독립 맥 빌드·전시 리셋은 미검증/미구현. 다음: 사용자 M3 확인 → POLISH 다듬기 → M-OPS. 사용자 기존 AGENTS.md 수정은 커밋에서 제외하고 M3 작업 경로만 커밋.

## 2026-12-02 M3 피드백 — 등장 조건·부유 표현 수정

- 사용자 피드백에 따라 즉시 수정: 병은 처음부터 씬에 준비하되 숨겨 두고, 완료된 화면 전환 2회 이상 + 시작 후 10초가 모두 충족되면 등장. 뒤를 보는 조건 제거. A/D 및 W/S의 실제 전환 완료를 세고 전환 중 무시된 입력은 제외. 기호 선행 → 실물 떠오름 → 건지기 이후 흐름 유지. 화면 밖에서 등장할 수 있으며 Space 힌트는 실제 기호를 볼 때 표시.
- `SurfaceBob`으로 작은 병·부표·상자를 진폭 3.5cm/주기 8초로 천천히 상하 이동. 실제·글자 복사본 동기화. 주인공 병은 떠오름 완료 후 흔들리고, 건지기 시작 시 멈춰 자동 연출과 충돌하지 않음. M3 생성 메뉴 반복 실행 시 중복 컴포넌트 없이 연결.
- 검증: 컴파일 성공, 최종 Play 콘솔 에러/경고 0/0. `M3Timing.cs.txt`: 10초만 경과/전환 1회는 미등장, 앞쪽에서 W/W 완료 시 등장, 미관측 기호 힌트 숨김, 실제·글자 흔들림 동기화 PASS. 수정한 `M3Verify.cs.txt`: 전환 2회여도 10초 전에는 미등장 확인, 이후 실제 입력으로 건지기·살펴보기·손 칸 재열기·끝 화면 전체 PASS(관찰 20.0001965초). `docs/screens/M3_Adjusted_*.png`와 콘솔 JSON 저장; 떠오름/손 화면 육안 확인. Play 종료, auto tick 해제, 배경 실행 override 복원. 기존 외부 아트 컴파일 경고는 유지.
- 후속으로 모아 둔 것: 다른 물체 건지기는 대상/살펴보기/손 3칸 포화/종료 조건이 함께 바뀌므로 `PLAN.md`의 ‘M3 후속 확장’에 별도 정리. 추천 범위는 작은 부표·상자이며 아직 구현하지 않음. 조작 안내 포함 UI 전면 교체 방침은 `POLISH.md`에 기록. `DESIGN.md`에도 사용자 변경 방향 반영. 새 아트·글자판·단어 변경 없음.
- 사람 확인: (1) W 두 번 후 시작 10초가 지났을 때 병 등장, 뒤를 보는 것은 조건이 아님 (2) 부유물의 느리고 작은 흔들림 손맛. 다음: 마스터 채팅에서 다른 물체 건지기 범위 확정 또는 UI 전면 교체 지시. 사용자 손맛 합격은 아직 대기.

## 2026-12-02 M3 사용자 확인 완료

- M3 사용자 확인 완료(등장 조건·부유 흔들림 포함)
- 사용자 요청에 따라 기존 AGENTS.md 변경과 이 확인 기록을 함께 커밋. 기존 M3 피드백 docs 변경은 이미 커밋된 상태임을 확인.
- 다음: DESIGN.md 8장 기준 M4 명명 + 도감. 후보 이름 3개·글자판·진행 및 종료 조건·M1~M3 충돌을 먼저 제안하고 사용자 OK 후 구현. 다른 물체 건지기와 UI 보기 다듬기는 이번 범위에서 제외.

## 2026-12-02 M4 명명·도감 구현 및 검증 (사용자 손맛 확인 대기)

- 사용자 승인대로 후보 물씨/숨통/고치 확정. `BottleJournal` + `M4Setup`에 뒤쪽 임시 가방/펼침·도감 추가, 기본눈 살펴보기에서만 빈 항목 1회 생성. 아랫눈부터 보면 손 칸 재살펴보기로 유도. 후보는 클릭 선택만 가능하며 선택 이름은 월드 병 행 9/살펴보기 병 행 3의 런타임 복제 단어표에 반영, 아랫눈은 계속 병. Play 재시작 시 이름·항목 초기화. 원본 아트·ColbyO·패키지·프로젝트 설정 변경 없음.
- 가방은 갈고리·손 칸 대상에서 제외. 도감 중 회전/월드 클릭/손 칸/Space 차단, 닫은 직후 입력 전달도 차단. 렌즈 교체 중에는 가방 열기 금지. 등장 조건 2회 전환+10초 유지, 가방 조작은 전환 횟수 제외. 명명+아랫눈 병 확인+손 보관 이후 관찰 20초. 도감에서는 정지, 재살펴보기에서는 누적하되 닫은 뒤 끝 화면. 명명 시 이전 Space 힌트를 숨기고, 병 미확인 상태로 25초가 지나면 1회 재표시(도감 중이면 닫은 뒤).
- 글자판: 네이버 공식 D2Coding 1.3.2 TTC의 Bold(index 1), Pillow 11.3.0 사용. 기존 글자/기호의 셀 픽셀은 원본과 전부 동일, 씨·숨·통·치 추가 후 잉크 영역 존재 확인. `Data/M4/`에 월드/살펴보기 × 두 렌즈의 단어표 4개를 새 글자 목록 기준으로 생성하고 모두 R8_UNorm/Point/Clamp 확인. 기존 R8_SRGB 문제 재발 없음. `Assets/RainbowArt`는 읽기만 함.
- 검증: 컴파일 오류 0, 새 Playtest 코드 경고 없음(기존 외부 아트 obsolete/UAC0005 경고 보존). 생성 메뉴 2회 실행 성공. 실제 입력 전체 흐름 PASS, 관찰 20.0초, 최종 통과 18,285프레임. 숨통/고치도 각각 새 Play에서 선택·단어표·살펴보기 렌더 PASS; 아랫눈 선행 경로와 새 Play 초기화 확인. 현재 콘솔 에러/경고 0/0, 과거 로그를 지우지 않음. M-OPS의 시작 문구·자동 리셋·독립 맥 빌드는 이번 범위가 아님.
- 회귀 증거: `docs/screens/M4_Compare_Front_Default.png`, `M4_Compare_Front_Earth.png`, `M4_Compare_Inspect_Default.png`, `M4_Compare_Inspect_Earth.png`. 왼쪽 M2/오른쪽 M4로 직접 확인하여 비단·바위·등뼈 / 기름·건물·뗏목 / 기호 / 병의 표시·색·글자 형태 유지. 바다 파동/촬영 시점·저장 해상도 차이는 있으나 단어 회귀 없음. 원본 M4 화면은 `M4_Regression_*.png`.
- 기능 증거: `M4_Journal_EmptyEntry.png`, `M4_Journal_Choices.png`, `M4_Journal_Named.png`, `M4_Name_Mulssi.png`, `M4_Sumtong_Name_Sumtong.png`, `M4_Gochi_Name_Gochi.png`, `M4_Named_World.png`, `M4_Named_Earth_Bottle.png`, `M4_Reminder25.png`, `M4_End.png`, `M4_Console.json`. 세 후보·끝 화면 모음은 `M4_Candidates_End_Overview.png`. 재현 코드는 `Editor/Checks/M4*.cs.txt`와 README.
- ASSETS/POLISH 갱신. 가방 형상·부착/배치·펼침 리그, 도감 패널·폰트·버튼 외형은 최종 UI 교체 때 다듬음. 사용자 손맛 합격은 아직 대기. 다음: 사용자 M4 확인 → UI 전면 교체/다듬기 → M-OPS.

### M4 글자판 재생성 방법

작업 위치는 `Playtest/`. 시스템 Python/폰트는 변경하지 않는다. `Playtest/.gitignore`에서 `/tools/fonts/`, `/tools/.venv/` 제외. 글꼴 출처는 https://github.com/naver/d2-coding-font/releases/tag/VER1.3.2 (원본과 같은 버전으로 고정).

```sh
mkdir -p tools/fonts
curl -fL https://github.com/naver/d2-coding-font/releases/download/VER1.3.2/D2Coding-Ver1.3.2-20180524.zip -o tools/fonts/D2Coding-1.3.2.zip
unzip -p tools/fonts/D2Coding-1.3.2.zip D2Coding/D2Coding-Ver1.3.2-20180524.ttc > tools/fonts/D2Coding-Ver1.3.2-20180524.ttc
python3 -m venv tools/.venv
tools/.venv/bin/python -m pip install -r tools/requirements.txt
tools/.venv/bin/python RainbowPlaytest/Assets/Playtest/Tools/make_hangul_atlas.py RainbowPlaytest/Assets/Playtest/Data/M4/word_map.json RainbowPlaytest/Assets/Playtest/Data/M4/hangul_atlas.png
```

- 스크립트 복사본은 자신의 위치에서 `Playtest/tools/fonts/D2Coding-Ver1.3.2-20180524.ttc`를 계산해 사용한다. 원본 스크립트·원본 word_map·원본 글자판은 수정하지 않음.
- `word_map.json`의 `namingCandidates` 세 단어도 수집하지만 Bottle.alien은 빈 값 유지. 기본 상태에 미리 이름을 넣지 않는다.
- 생성 후 Unity 메뉴 `Playtest > Build M4 Journal` 실행(단어표 4개 재생성·두 씬/살펴보기 오버레이 연결 포함). 글자판 연결만 갱신하려면 `Build M4 Atlas Connections`. 재생성 후 M4Regression을 두 씬에서 실행하고 M2 네 화면과 비교. 차이가 있으면 다음 작업 중단.
- UI 확인에 읽은 문서: Unity 6.6 IMGUI Controls / Customize IMGUI controls. UI는 기존 임시 IMGUI 구조를 유지하고 새 Input System으로 입력을 직접 처리한다.

- 최종 M3 회귀: `M3Timing` PASS — 시간만 10초/전환 1회 미등장, 앞쪽 W/W 2회로 등장, 미관측 기호 힌트 숨김, 부유물 9개의 구성 중 실제/글자 쌍 동기화 확인. `M4_M3Timing_Verify.txt` 저장. 최종 Play 종료, auto tick 해제, 배경 실행 override 복원, 콘솔 에러/경고 0/0.

## 2026-12-02 M4 피드백 — 가방 받침·줌 감도·도감 썸네일

- 가방이 뗏목 밖에 있던 배치 오류 수정. Playtest 씬 Raft/Raft_Text의 앞쪽 끝(z=2.2)과 플레이어 위치는 유지하고 뒤쪽을 가방보다 0.35m 여유 있게 연장, 가방 바닥을 갑판 위로 맞춤. 원본 아트 수정 없음. `Playtest/Apply M4 Feedback` 메뉴로 반복 적용 가능, M4 생성 메뉴에도 연결. 두 번 적용해도 추가로 늘어나지 않음.
- InspectView 휠 감도 0.00025 → 0.00075(3배), 기존 최소/최대 거리 유지. Playtest 오버레이와 M0_Inspect 씬 모두 갱신. 도감의 빈 이름/명명 완료 항목에 기존 손 칸 SlotIcon을 그대로 표시하여 대상을 식별하게 함. 새 이미지 에셋 없음.
- 검증: 컴파일 오류 0, 새 코드 경고 없음. `M4Feedback.cs.txt` 실제 입력 검사 PASS: 갑판 안 가방 포함/바닥 접촉, 두 눈 뗏목 bounds 일치, 앞쪽 끝 유지, 휠 120 입력에서 거리 0.09 변화, 손 아이콘 참조, 가방 열기/빈 항목/명명/손 칸 재살펴보기. 화면 `M4_Feedback_Bag_Closed.png`, `M4_Feedback_Journal_Choices.png` 직접 확인. 최종 콘솔 에러/경고 0/0, Play 종료·auto tick 해제·배경 실행 override 복원. 전체 종료 흐름은 직전 M4에서 통과했으며 이번에는 변경한 경로를 집중 검증.
- 사용자 첨부 화면의 `Display 1 / No cameras rendering` 중앙 안내는 확인했으며 POLISH에 후속 제거 작업으로 기록(이번에는 미수정). 다른 물체 건지기도 기존 M3 후속 확장 계획 유지, 아직 미구현. 부표·상자와 손 칸 포화/종료 조건을 함께 정한 뒤 진행.
- 사용자 확인: (1) 뒤로 돌아 W로 내려다보며 가방의 갑판 배치 (2) 병 살펴보기 휠 감도 (3) 도감 썸네일로 명명 대상 식별. 사용자 손맛 합격은 아직 대기.

## 2026-12-02 M4 사용자 확인 완료

- M4 사용자 확인 완료
- 다음: DESIGN.md 10장과 PLAN.md의 M-OPS — 시작/끝 화면, 전시 리셋, 맥 빌드 및 반복 검증.

## 2026-12-02 M-OPS 작업 중단 — 사용자 요청

- 먼저 “M4 사용자 확인 완료” 기록 후 M-OPS 구현. `ExhibitionSession`에 한국어 시작 화면(`Data/OpeningText.txt`), 시작 클릭 전 진행 정지, 끝 화면 30초 리셋, Ctrl+Shift+R, 무입력 120초 동기 씬 재로드 추가. 맥 Confined 미지원 때문에 OS 커서 잠금 + 게임 가상 커서 사용. Inspect 개발용 Q/E/W/S/R/Tab은 UNITY_EDITOR로 제한. 씬 연결 메뉴와 배포 빌드 메뉴 추가. 아직 커밋하지 않음.
- 에디터 전체 M4 흐름(25초 재안내·20초 관찰 포함) 및 단축키 리셋 상태 검사 PASS. 당시 현재 콘솔 에러/경고 0/0. `docs/screens/MOPS_Start.png`, `MOPS_End.png` 및 MOPS 검증 스크립트 저장.
- 맥 QA 앱 `RainbowPlaytest/Builds/QA/RainbowPlaytestQA.app`에서 두 번 완주·끝 화면 단축키 리셋·30초 자동 리셋(약 30.08초)·개발 키 차단 PASS. 10회 연속 검증은 **미완료**. 첫 무입력 검사는 외부 입력으로 타이머가 갱신되어 timeout; 가상 장치 분리 후 재시도는 백그라운드 포커스 입력 처리로 시작 클릭 timeout. `MOPS_Build_Verify.txt`에는 마지막 실패가 남음. 다음에는 Input System `device-background-focus-changes.md`에 따라 QA 가상 장치의 background 설정을 먼저 확인할 것. 진행 상태/타이머는 강제로 넘기지 않음.
- 배포 앱 `RainbowPlaytest/Builds/RainbowPlaytest.app` 생성 성공(약 105MB, 빌드 오류 0, 외부 VNTG Metal 경고 10). 검증 서버는 제외. 배포 앱 자체의 실행/완주 검증은 아직 안 함. QA와 배포 앱 모두 **이전 120초/Ctrl+Shift+R/24px 커서 설정**이므로 전시 준비 완료로 간주하지 않는다. OPERATOR는 구현 기준 초안이며 검증 완료 전 확정 아님.
- **사용자 추가 요청(다음 작업):** (1) 전체화면 해상도가 그래픽에 비해 불필요하게 높고 커서가 너무 작음 — 해상도 낮추기/커서 확대 조정 (2) 무입력 자동 리셋 **60초** (3) 기존 조합키 외 **Cmd+R**도 리셋. 아직 코드·빌드에 반영하지 않음. 후속 수정이 많으므로 현재 빌드·검증을 중단하라는 요청을 우선함.
- 중단 정리: QA 앱 종료, 에디터 Play 정지 상태·컴파일 미진행 확인, auto tick 해제, 배경 실행 override 해제. Unity 에디터는 닫지 않음. 이후 빌드/테스트를 자동 재개하지 않는다.
- 다음 재개 시: 추가 요청부터 반영, 빌드가 자동 직렬화한 무관한 `Assets/ColbyO/VNTG/Renderers/VNTG_RPAsset.asset`, `Assets/Settings/DefaultVolumeProfile.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/ProjectSettings.asset` 변경 점검·원복(작업 시작 시 tracked 파일 깨끗했음). Pipeline 생성 빈 폴더 meta도 정리. 원본 아트 수정은 의도한 것이 아님. 새 검사 helper의 meta는 Unity import 필요. 충분한 검증 후 기록·Playtest 경로만 커밋, Builds는 제외.

## 2026-12-02 M4 사용자 확인 완료 — 다듬기 마스터 시작

- M4 사용자 확인 완료. 이번 채팅은 M-OPS(빌드·리셋) 전 다듬기 마스터로 진행한다.
- 먼저 POLISH의 모든 대기 항목·통합 UI 방침·ASSETS의 임시 에셋과 추가 요청을 분류하고, 3~5개 작업 묶음·통합 UI 시안·기획 질문을 제안한다. 사용자 OK 전에는 구현하지 않는다.
- 시작·끝 화면은 이번에 디자인만 확정하며 구현·리셋 로직·빌드 검증은 다음 M-OPS로 보류한다. 중단된 M-OPS의 기존 미커밋 변경은 보존한다.
- 승인 후 묶음마다 콘솔 에러 0 → 기존 처음~끝 흐름 1회 통과 → 변경 화면 스크린샷 → POLISH 상태 갱신 → PROGRESS 기록 → 해당 작업 커밋 순서로 진행한다. 아트·사운드 미수령 항목은 [아트]로 남기고 슬롯을 유지한다.

## 2026-12-02 POLISH P1 완료 — 최신 명세 적용·눈 재질 분리

- M4 사용자 확인 완료. 사용자 지시로 POLISH_SPEC.md가 DESIGN.md보다 우선하며 이전 UI 제안은 보류. [제안]은 조정 가능 기본값으로 구현, [질문]은 추천값과 이유 기록. P6/P8/P10 STOP 외에는 순서대로 진행, 빌드 금지.
- 원인: M3 갈고리를 양쪽에 보이게 하려고 두 월드 카메라에 layer 0을 추가했고, M4 갈색 가방/덮개도 layer 0이어서 오른쪽에 유입됨. 장식 Crate 3개는 이미 글자 재질 정상. 실물은 30, 글자는 31만 렌더하도록 수정. 가방/덮개 및 갈고리에 TextSurface 복사본 추가, 덮개/줄 움직임 동기화. P1 생성 메뉴 2회 반복 통과.
- 모든 비활성 포함 layer31 Renderer 재질 검사 + 월드 글자 카메라 mask 검사 추가. Play 진입 시 자동 검사. 잘못된 일반 재질/레이어0 mask를 넣은 음성 검증에서 각각 탐지 후 원상복구 PASS. RT 두 눈과 별도로 cullingMask=0 Display Output 카메라 추가; 실제 Game View 창 캡처에서 중앙 No cameras rendering 없음 확인.
- 검증: 컴파일 오류 0(기존 외부 경고 유지), 실제 입력으로 시작→건짐→명명→25초 재안내→아랫눈 확인→관찰 20초→끝 화면 PASS(18,436프레임). 최종 현재 콘솔 에러/경고 0/0. POLISH_P1_*.png, POLISH_P1_Verify.txt, POLISH_P1_Console.json 저장. 참고: 끝 문구/UI는 P8 전 기존 상태.
- 미커밋 M-OPS 원본은 Temp/PolishBaseline에 백업. 기존 변경은 작업트리에 보존하고 씬/문서의 P1 변경만 인덱스에 분리. 리셋·빌드 변경 없음. 다음: P2 저사양 기준.

## 2026-12-02 POLISH P2 완료 — 저사양 기준·에디터 검증

- 출력 목표 1280×720/30fps, 현재 60Hz 디스플레이는 vSyncCount=2로 적용. PerformanceBudget의 출력 크기/목표 fps를 직렬화해 한 곳에서 조정. 에디터 Game View 1280×720 프리셋 설정. 실제 전체화면 Screen.SetResolution 경로는 빌드 금지에 따라 M-OPS에서 검증한다. 60/120Hz 기준 약 30fps이며 다른 주사율은 정수 vSync 분주로 근사됨.
- WorldView 두 눈 RT를 높이 240(16:9에서 427×240)으로 제한. 살펴보기 두 눈은 상세 물체 가독성용 852×480 유지; 사용하지 않는 B/마스크 RT는 B 모드일 때만 할당. 배경은 기존 256×144 일회 캡처/블러 유지. Sun 한 개만 활성, 모든 렌더러 실시간 그림자 꺼짐.
- 원본 아트는 읽기만 함. Data/Budget에 바다/살펴보기 배경 텍스처·재질 복사하고 최대 512px로 import(바다 4×4 각 프레임 128px). 메시 위치 양자화와 퇴화면 제거로 바다 타일 2048→858, 상세 병 1048→1000삼각형; UV/서브메시·양쪽 동일 메시 유지, 실제 이미지에서 형태 확인. 기존 두 효과음은 Vorbis 품질 0.5로 import. M4 재생성 후 P1/P2 적용 연결.
- 검증: 컴파일 오류 0 → 실제 입력 처음~끝 70.35초/2099프레임 전체 PASS(25초 재안내/관찰 20초 포함) → 현재 콘솔 에러·경고 0/0. 720p·두 눈 RT 크기·1000삼각형 이하·B RT 미할당·vSync/프레임 목표 검사 통과. POLISH_P2_*.png 육안 확인, Verify/Console/Profile 저장.
- 프로파일러 최종 표본(각 36~37프레임): 세상 CPU 작업 평균 2.27ms/최대 9.56ms, GPU 평균 15.05ms/최대 23.28ms; 살펴보기 CPU 평균 2.67ms/최대 10.19ms, GPU 평균 16.14ms/최대 20.13ms. 대기 포함 Main Thread 평균 약 33.30ms(30fps). 에디터 측정의 짧은 표본이며 P10에서 완성 콘텐츠로 재측정한다. GPU 최악 표본은 예산의 약 70%여서 후속 효과 추가 후 다시 확인해야 한다.
- 검사 시행착오: 첫 검사의 mesh.triangles 접근이 Read/Write 금지 메시에서 오류 발생 → GetIndexCount 합산으로 수정하고 새 Play 전체 재검증. 재컴파일 직후 CLI 도메인 재로드 연결 실패 1회 → stopped/ready 확인 후 새 Play로 재검증. 과거 로그는 지우지 않았고 최종 Play 에러 0. Unity가 비운 preloadedAssets만 최초 백업 값으로 복원(기존 M-OPS 설정 보존).
- 참고 문서: Unity CLI playmode-verification-loop.md, Pipeline commands/scripts.md·capture.md·editor-lifecycle-and-observability.md, Unity 6000.6 QualitySettings.vSyncCount / ProfilerRecorder / FrameTimingManager 공식 API. 30fps 대기 시간과 CPU 실제 작업 시간을 구분해 기록했다.
- **새 채팅 인계:** 대화 맥락이 길어져 P3의 큰 흐름 변경 전에 검증된 P2까지 커밋하고 멈춘다. P1/P2 체크 완료, **다음은 POLISH_SPEC 12장 P3**. P3 이후 P4→P5→P6 후보 제안 STOP까지 진행. P6/P8/P10 STOP만 사용자 확인. P3의 사진/팔 최종 아트는 P7이므로 단계 흐름 검증용 임시 모델과 교체 슬롯부터 준비할 것. P6 전 이름·글자판은 임의 확정하지 않는다.
- 작업트리에 중단된 M-OPS 변경이 의도적으로 남아 있다. `Temp/PolishBaseline/manifest.json` 및 `tracked.patch`와 파일 복사본이 최초 기준. 이번 P1/P2 커밋은 씬의 Exhibition Session, 기존 입력/리셋·빌드 수정과 문서의 M-OPS 기록을 포함하지 않도록 부분 스테이징했다. 다음도 `git add Playtest` 전체 추가 금지; 기존 변경을 보존하며 해당 작업만 분리할 것. Play 정지, auto tick/배경 실행 override 해제. 빌드하지 않음.

## 2026-12-02 POLISH P3 완료 — 3단계 선택 수집

- 병 → 부표/상자 → 가족사진/팔 순으로 단계마다 하나만 수집. 기존 첫 등장 조건 유지, 손 보관 후 다음 단계 5초. 미선택 물건은 즉시 클릭 차단 후 6초/1.8m 잠김(아랫눈만 수중 글자 표시). 4칸 손 UI와 각 물건 재살펴보기, 단계 완료 전 조기 종료 방지. 기존 병 명명/아랫눈 확인은 P6 전 임시 종료 전제 유지.
- SurfaceBob 진폭9cm·기울기5도·8초, 양쪽 동기화. 두 선택지에 저비용 메시 테두리 숨쉬기. 초기 법선 확장 테두리가 각진 메시에서 약하게 보여 중심 방향 확장으로 보정; 두 시간차 화면에서 켜짐/옅어짐 확인. 사진/팔은 교체 슬롯에 임시 큐브 모델(132/84삼각형), 새 이름·글자판은 아직 확정/재생성하지 않음.
- 검증: 컴파일 성공, 실제 입력 두 경로 모두 처음~끝 PASS(부표/사진 66.33초·1977프레임, 상자/팔 66.16초·1972프레임). 도감 입력 차단·미선택 잠김·손3개 재열기/빈4칸·관찰20초·살펴보기 종료 지연·P1 눈 분리 확인. 테두리 최종 보정은 별도 실제 입력 시각 검사 PASS. 콘솔 에러/경고0/0. `POLISH_P3_*` 화면 직접 확인, FullResults/Verify/Console 저장.
- 기존 M-OPS 변경은 `Temp/PolishP3Baseline`에 추가 백업하고 보존. 씬 Exhibition Session·가상커서 참조·M-OPS 문서 기록은 인덱스에서 분리, 해당 변경은 커밋하지 않음. 빌드 없음. 사용 문서: Unity CLI playmode-verification-loop, Pipeline scripts/capture/editor lifecycle, Unity 6000.6 Renderer.SetPropertyBlock 공식 API(최종 구현은 물건별 재질+테두리 렌더러).
- 다음: P4 수면 아래 떠오름과 정확한 Space 안내. P3 손맛은 P8/P10 STOP에서 함께 사용자 확인.

## 2026-12-02 POLISH P4 완료 — 아랫눈 전용 부상

- 기존 기본눈 기호 선행을 제거하고 1.2m 수중→7초 부상으로 교체. 기본눈/맨눈은 수면까지 숨김, 아랫눈만 깊이에 따라 글자 축소·흐림·투명 표시. 부상 중 렌즈 왕복도 반영. 첫 부상 기본눈 상태에 명세의 두 줄 안내 그대로 표시, 렌즈 교체 후 숨김. 서체/종이는 P8 대상.
- 수면 도달 같은 프레임에 실물·클릭·양쪽 32절점 물결 링을 켜며 합성 물소리(0.45초, Vorbis) 재생. 링1.3초/0.7m, 다음 단계/손 재살펴보기와 함께 동작. 글자 가독성이 너무 낮던 깊은 구간은 최소 투명도/밝기를 보정, Deep/Shallow/Surface 화면 직접 비교.
- 검증: 컴파일 오류0 → 실제 입력 기본눈 숨김/정확한 안내/아랫눈 부상/렌즈 왕복/깊이 변화/수면 동시효과 + 상자/팔 포함 처음~끝 PASS(73.10초,2180프레임) → 최종 셰이더 시각 재검사 PASS. 콘솔 에러/경고0/0, `POLISH_P4_*` 저장. 초기 지역변수 이름 충돌은 수정했고, 검사에서 찾은 링1프레임 지연은 Float 시 즉시 갱신하도록 수정. 과거 콘솔 로그는 지우지 않음.
- 기존 M-OPS는 별도 보존, 빌드하지 않음. 다음: P5 좌우 바다 파동/정점 스냅 동기화 및 시간차 화면3장.

## 2026-12-02 POLISH P5 완료 — 좌우 바다 파동 연결

- Playtest WorldTextSurface에 원본 OilFlipbook의 두 사인파 식·`_Time.y + _OilTime`·동일 정점 스냅을 적용. 바다 행1만 변형하여 부유 물체 글자는 기존 동기화 유지. SeaWaveSync가 실물 예산 재질의 진폭0.07/파장5/스냅160을 글자 재질에 연결, 원본 아트 읽기만 함.
- 검증: 컴파일 성공 → 양쪽49타일 같은 메시/변환·파동식/시계/값 일치 및 임시 재질 튜닝 추종 PASS → 시간차 `POLISH_P5_0_Seam1/2/3.png` 직접 확인(수면 경계 연결) → P4 수중 검사와 부표/사진 포함 처음~끝 PASS(73.14초,2181프레임). 현재 콘솔 에러/경고0/0, Verify/Console 저장. 최종 CPU/GPU 재측정은 계획대로 P10.
- 기존 M-OPS 변경 보존·분리, 빌드 없음. Play 정지, auto tick 및 배경 실행 override 해제.
- 다음: P6 후보5개씩 제안 후 STOP. 3개씩 사용자 선택 전에는 이름/글자판을 바꾸지 않는다.

## 2026-12-02 POLISH P6 STOP — 이름 선택 대기

- `docs/NAMING_CANDIDATES.md`에 5개 물건×후보5개, 각각 한 줄 의도와 추천3개를 작성. 추천: 병 물씨/고치/남은숨, 부표 문지기/늦잠/달빚, 상자 겨울/허물/먼잔치, 사진 머문날/돌아봄/남의봄, 팔 약속/마중/온기빚. 기존 물씨·고치 유지, 숨통→남은숨 교체 의견. 모두 사용자 미확정.
- POLISH_SPEC P6 STOP에 따라 여기서 대기. 새 이름/글자판은 바꾸지 않았으며 현재 명명은 기존 병만 가능, 사진/팔 아랫눈 단어도 P6 재생성 대기. 사진/팔은 P7용 임시 모델, UI는 P8 대기 상태.
- 사용자 선택 뒤 P6 데이터/글자판 재생성→기존4장 회귀→살펴보기 닫기 명명/가방 모아보기/3개 명명 후 종료까지 구현·검증. 이후 P7→P8 STOP. 빌드는 P10 사용자 확인 뒤 M-OPS에서만.
- 최종 보존 점검: 시작 시 미커밋 파일42개 바이트 동일, 공유6파일의 M-OPS 입력 참조/Exhibition Session/문서 기존 내용 유지. 글자판은 P2부터 변경 없음. Unity가 URPProjectSettings에 자동 추가한 폴더 키1줄만 시작값으로 복원. `POLISH_P6_Preservation.json` 저장. 최종 에디터 stopped/컴파일 미진행/콘솔0·0, auto tick·배경 실행 override 해제.

## 2026-12-02 POLISH P6 완료 — 확정 이름·즉시 명명

- 사용자 확정 순서 반영: 병 주머니/고치/열매, 부표 방울/베개/알, 상자 껍데기/집/등딱지, 사진 접시/거울/창문, 팔 뿌리/손잡이/갈퀴. 과도한 의미 설명 제거. D2Coding 글자판119자 재생성, 후보15개 글자 모두 포함·기존 공통90자 픽셀 동일. 사진/팔 아랫눈 단어도 가족사진/팔로 연결.
- 첫 살펴보기 닫기→해당 물건 이름3개 중 선택, 도감은 건진 물건 이름 모아보기. 선택창 중 이동/렌즈/취소/다음 단계 시간 차단, 닫은 클릭 누출 방지. 선택 이름은 기본눈 세상·재살펴보기에 반영하고 아랫눈 사물명은 유지. 세 물건 명명 후 관찰20초→끝, 기존 병만 명명/아랫눈 확인/25초 재안내 전제 제거. 전체4분 상한·최종 UI는 P8.
- 검증: 컴파일 성공, 부표/사진과 상자/팔 두 경로 실제 입력 처음~끝 PASS(상자/팔73.99초·2205프레임). 도감 관찰시간 정지·손3칸 재살펴보기·미선택 미명명·종료 지연·오른눈 재질 검사 통과. 기존 세상/살펴보기×기본/아랫눈4장과 비교, 글자 모양 정상(P2 저해상도·P5 파동 차이는 의도). POLISH_P6_* 화면/Verify/Atlas/Console 저장, 현재 콘솔0/0. 중간 CLI 응답은 실행 완료까지 대기했으며 멈춤/오류 없음.
- 기존 M-OPS42파일 바이트 동일, 공유6파일 기존 변경 유지·부분 스테이징 분리. 빌드 없음. 다음: P7 생성 아트→P8 UI 화면 확인 STOP.

## 2026-12-02 POLISH P7 완료 — 생성 아트·교체 손

- 내장 imagegen으로 얼굴이 물에 번진 가족사진 생성, 128px Point import·62삼각형 액자에 적용. 팔은 창백한 색·굽은 손가락의 340삼각형 닫힌 메시. 고어 없음. 사진/팔 손 아이콘도 갱신. 살펴보기 액자가 화면을 조금 벗어나 최초 크기에서20% 축소, 최종 화면에서 전체 윤곽 확인.
- 갈고리72삼각형+줄20삼각형×4조각, 기존 던짐/끌어오기 경로를 사용. LineRenderer는 렌더하지 않고 경로 데이터만 제공. 실물/글자 복사본을 동일 부모에 두고 눈별 재질 분리. 렌즈는340삼각형 손을256px 그래픽으로 구워 오른쪽 아래→눈 쪽 움직임·오른쪽만 암전·렌즈 전환·밝아짐. 기존 흰 링 제거. 딸깍은 기존 슬롯 유지, 최종 소리는 P9.
- 검증: 컴파일 성공, 두 경로 처음~끝 PASS(각 약74.9초·2231~2232프레임). 새 메시 전부1000삼각형 이하·사진128px·갈고리/줄 데이터·P6 명명·오른눈 재질 검사 통과. LensReach/Covered, HookThrow/Haul, 사진/팔 Inspect 화면 직접 확인. 크기 보정 후 사진 경로도 재검증. 생성 메뉴 반복 적용 정상. POLISH_P7_* 저장, 현재 콘솔 에러/경고0/0.
- 에셋 경로·교체 슬롯·생성 프롬프트는 GENERATED_ART.md와 ASSETS.md 기록. 기존 M-OPS 보존·분리, 빌드 없음. 다음: P8 종이 UI·시작/끝·4분 상한→스크린샷4종 사용자 확인 STOP.

## 2026-12-02 POLISH P8 구현 완료 — 종이 UI·4분 상한, 화면 확인 STOP

- 기존 IMGUI 구조에 PaperUI 연결. Neo둥근모 Pro v1.020/OFL 원문 포함,256px 구겨진 크림 종이·남색 잉크·분홍/민트·글자 미세 오프셋/기울기/번짐·36px 커서. 조작/Space 안내·상황 안내·손4칸·살펴보기·명명/도감·시작/끝 화면 교체. 기계 눈 D2Coding은 P6 이후 바이트 동일. 첫 화면 검토에서 잉크가 옅고 빈 손 칸 경계가 약해 남색과 테두리를 보정, 두 번째 새 캡처에서 가독성/여백/클릭 영역 확인.
- 시작 클릭 전 플레이와 하루 타이머 정지, 명세의 시작2줄·끝2줄 그대로 적용·피드백 질문 삭제. 전체240초 상한은 모달/살펴보기 중에도 진행하며 모달/갈고리/입력을 닫고 종료. 기존3개 명명+관찰20초 조기 종료 유지. M-OPS 시작/리셋 코드는 그대로 보존하고 독립 UI가 표시를 맡음.
- 검증: 컴파일 성공, 두 선택 경로 실제 입력 처음~끝 PASS(각 약75.3초·2229~2230프레임), 폰트/종이·명명 모달 입력/시간·도감·손 재열기·눈 재질 분리 통과. Deadline 검사에서 실제 시간을 기다려239초 미종료·240.0087초 모달 종료/끝 PASS(벽시계241.61초,1개만 수집). 시간/진행 상태 강제 변경 없음.
- 최종 콘솔 점검에서 생성 커서의 alphaIsTransparency 누락 경고 발견. Unity6.6 Cursor.SetCursor/Texture2D 공식 API 확인 후 생성 에셋에 설정 추가. 별도 실제 입력 커서 검사로 RGBA32/readable/alpha/no mip/36px·시작→가방 호버/열기→닫기/기본 복귀 PASS. 최종 현재 콘솔 에러/경고0/0. 기존 로그는 지우지 않음. POLISH_P8_* 화면·Verify·Console·Preservation 저장.
- 기존 M-OPS 전용40파일 바이트 동일. UI가 함께 쓰는 WorldView/WorldPointer 포함 공유8파일은 기존 입력·힌트/Exhibition Session/문서 내용 보존, 인덱스에서 M-OPS 부분 제외. 원본 아트/설정·리셋 값·빌드 건드리지 않음. Play 정지, auto tick·배경 실행 override 해제.
- **P8 STOP: 사용자 화면 확인 대기.** 최종 화면은 POLISH_P8_1_RegressionWorldDefault / Inspect2 / Choices2·Collection / Start·End. 사용자는 종이 UI/글자 크기와 아트 톤 확인. P8 체크박스는 확인 후 처리, 다음은 P9 소리→P10 최종 성능/Play 확인. 최종 성능 재측정·빌드/전시 리셋 검증은 아직 하지 않았다.

## 2026-12-02 POLISH P9 완료 — 파도·효과음

- 사용자가 P8 에디터 Play 확인 완료, 남은 작업 진행 요청. 합성 파도23.65초 스테레오 루프를 source0.4로 연결, 시작/종료1.5초 페이드. 렌즈 딸깍·갈고리 던짐/걸림·부상 물소리·명명/도감 종이 소리 추가. 모두 교체 슬롯 유지, Vorbis0.6·파도 CompressedInMemory/짧은 효과음 DecompressOnLoad. 활성 Listener를 한 곳으로 통합해 살펴보기에서도 유지. 원본 생성 도구/에셋 경로 ASSETS 기록.
- 검증: 컴파일 성공, 부표/사진 실제 입력 처음~끝74.64초·2207프레임 PASS. 활성 Listener1개·효과음5슬롯·파도 loop/volume0.4·종료 fade·기존 이름/모달/도감/재살펴보기/눈 분리 통과. 원본 peak0.65이하·파도 루프 경계0.0143, 콘솔 에러/경고0/0. POLISH_P9 화면/Verify/Input/Audio/Console 저장. 소리 질감·체감 크기는 P10 사용자 Play에서 확인.
- 검사 중 고정80ms 입력이 부표 클릭/마지막 Esc에서 각각 누락되어 timeout. 부표 진단 재검사에서 raycast/좌표/클릭 정상 확인; 게임 코드 변경 없이 검사 입력을 실제 눌림/해제+프레임 진행 확인으로 바꾸고 전체 통과. 병행 상태조회는 실행 중 검사 대기로 시작하지 못해 timeout했으며 종료 후 조회 정상. 게임 시간/상태 강제 변경 없음.
- 기존 M-OPS 전용40파일 바이트 동일, 공유8파일 기존 변경 유지·인덱스 분리. 빌드 없음. 다음: P10 완성 콘텐츠 성능/전체 경로 점검 후 사용자 Play 확인 STOP.

## 2026-12-02 POLISH P10 에디터 검증 완료 — 최종 Play 확인 STOP

- P9 최종 코드로 부표/사진74.64초·2207프레임, P10 상자/팔95.93초·2849프레임(성능 측정 대기 포함) 두 경로 처음~끝 PASS. 세 물건 명명·미선택 미명명·모달 입력/단계시간 차단·가방 관찰시간 정지·손3칸 재살펴보기·20초 후 닫으면 종료·음량/페이드·오른눈 재질 분리 확인. 4분 상한은 P8 실제240.0087초 통과 기록을 유지하며 이후 시간/종료 로직 변경 없음. P10에서는 게임 코드를 변경하지 않았다.
- 저사양 검사: 출력1280×720, 양쪽 세상RT 높이240·살펴보기480·미사용 MaskRT 없음, target30fps/vSync2(현재60Hz), 씬 전체 메시 개당1000삼각형 이하, 활성 조명1개·실시간 그림자 없음, 모든 신규 소리 Vorbis. 에셋 텍스처는32~512px, 명시적으로 보존하는 기존 기계 글자판1024px 예외. 새 사진128px/종이256×128/손256px. 기계 글자판 P6 이후 바이트 동일.
- 프로파일러: 세상 기본/수면3단계/살펴보기3단계/명명8상태, 상태별3초·카운터별90~91프레임. CPU 작업 평균2.628~3.681ms, 최악 p95 4.499ms/단일 최대19.140ms. GPU 평균13.045~13.981ms, 최악 p95 17.367ms/단일 최대20.627ms. 대기 포함 Main Thread 평균33.326~33.345ms(30fps), 단일 최대36.692ms. CPU/GPU 모두33.3ms 예산 이내이며 GPU 최대 표본은 약62%. 에디터의 짧은 정상 상태 표본으로, 배포 앱 성능 보장은 M-OPS 빌드 검증 대상.
- 컴파일 failed=false, 최종 현재 콘솔 에러/경고0/0. POLISH_P10_1_Profile/Verify/Input·Textures/Console/Preservation 및 화면 저장, 팔 살펴보기·명명 화면 직접 확인. 기존 콘솔 로그 삭제 없음. 원본 아트/설정 및 M-OPS 전용40파일 바이트 동일, 공유8파일 보존·부분 스테이징 분리. Play 정지, auto tick·배경 실행 override 해제, 빌드 없음.
- **P10 STOP: 경섭 에디터 Play 확인 대기.** 소리를 켜고 한 판 진행하며 파도 배경음·렌즈/갈고리/물소리/종이 효과음 크기와 질감, 끝 화면에서 소리 감소를 확인한다. P10 체크박스는 사용자 확인 뒤 완료 처리. 다음 M-OPS의60초 무입력·Cmd+R·빌드·10회 검증은 아직 진행하지 않는다.

## 2026-12-09 · v2 구현 전 기획 합의

- 12/2 노션의 ‘시적 단어로 다시 명명’ 표 기준. 한 단계의 물건이 동시에 떠오르고 플레이어가 순서를 골라 전부 건지면 다음 단계로 간다. 튜토리얼 렌즈 → 생수병 → 기존 물건(부표·상자·가족사진) → 시계·84층 표지판·구명조끼 → 인형·기존 팔·칼 → 빗·물갈퀴 손·알 속 아기 → 지도·옛 갈고리. 마지막 두 물건도 순서 자유. 옛 갈고리는 이미 아는 말이다.
- 병은 아랫말 ‘생수’, 윗말 ‘부레·숨주머니·부표’. 기존 물건으로 표시된 항목은 현재 게임의 어휘를 보존한다. 피그마 A8 렌즈 후보는 아랫눈·물밑눈·깊은눈. 건지기·살펴보기는 두 눈 모두, 새 이름 붙이기와 보관은 윗눈에서. 아기 장면은 플레이어가 알아보는 것과 건짐꾼이 읽는 말의 차이를 경험하게 한다. 특정 후보 선택 강제 없음.
- 기본 8방향. 갈고리는 누르는 동안 짧게 준비하는 모션, 놓을 때 투척. 차징 게이지 없음. 도감은 중앙에서 물건을 다시 살펴볼 공간과 왼쪽의 열린 상자가 보이도록 오른쪽에 세로로 가늘게 놓는 팀 제안.
- 보관한 손목이 자란 것을 한 판에서 목격하도록 유도한다. 이상함을 느끼는 짧은 독백, 간헐적인 상자 흔들림과 새어나오는 피가 연출 후보. 기존 사람 팔과 물갈퀴 손이 별도 물건이므로 자라는 대상의 에셋 연결은 확인 필요.
- 이야기로 종료. 오후 테스트용 조건은 전체 수집 및 옛 갈고리 인지 뒤 도감 재열람을 마친 후. 결말 전조에서 뗏목이나 화면이 조금씩 떨리고 렌즈를 바꿔 상황을 살필 시간이 있다. 이후 끌려감 → 암흑과 소리 → 맨눈 원경의 빈 뗏목.

### 오후 플레이테스트에서 지켜볼 것

- 독백·상자 움직임을 알아차리고 수첩을 열어 자란 손목을 직접 발견하는가?
- 결말 전조에서 무언가 다가온다고 느끼고, 스스로 눈을 바꿔보는가? 파악하기 전에 장면이 끝나지는 않는가?
- 후순위 아이디어: 이름 붙일 수 없는 물건을 물로 돌려보내고 아래에서 답이 오는 상호작용. 이번 수업 반응을 보고 구현 여부와 의미를 다시 논의한다.

## 2026-12-09 · v2 첫 플레이 (FirstPlay 씬)

- 전시용 미커밋분을 포함한 복구 지점 739357e. codex/v2-first-play에서 V2Art 복사본에 별도 GUID·셰이더 이름·네임스페이스를 사용. 기존 씬과 v1 원본 보존. Unity 6000.6.8f1.
- 시작 → 윗눈과 고래 → 좌우 45° 회전 및 W/S 확대 → 떠오르는 렌즈를 누르고 겨눠 놓아 던지고 다시 눌러 당기기 → 돌려보고 윗말 선택·보관 → Space로 교체 → 생수병 건지기·명명 → Tab으로 오른쪽 수첩 열고 닫기까지. 수첩 재열람 중 중앙 물건과 왼쪽 상자가 함께 보인다. 이후 단계는 다음 작업.
- 실제 Input System 입력으로 첫 렌즈 ‘물밑눈’과 생수병 ‘부레’ 보관 후 수첩 열기/닫기까지 통과. 화면은 screens/V2_FirstPlay_Notebook.png. 테스트는 FirstPlay.unity에서 Play. 갈고리 차징 동작과 W 시야 회전을 사람이 확인할 차례.

- 첫 플레이 조작 수정: 갈고리는 놓아 던지면 착수 후 자동 회수. 세상에서 A/D와 ←/→는 회전, W/S와 ↑/↓는 확대·복귀. 수첩은 마우스로 칸을 고르고 WASD·방향키로 중앙 물건을 회전한다.

## 2026-12-09 · FirstPlay 이야기 전체 연결

- 튜토리얼 도감을 닫으면 부표·상자·가족사진부터 다섯 묶음이 순서대로 떠오른다. 묶음 내 발견·보관 순서는 자유. 마지막 지도·옛 갈고리는 더 가까이 떠오른다. 이미 아는 갈고리는 후보 선택 없이 윗눈에서 보관한다. 도감은 첫 렌즈 포함 16칸. 기존 네 물건의 실제 모델·아이콘과 기존 후보를 복원하고 양쪽 글자판을 재생성했다.
- 인형·기존 팔·칼을 보관한 뒤 독백과 상자 흔들림·핏자국을 표시한다. 수첩에서 자란 팔을 본 뒤 닫으면 다음 물건들이 떠오른다. 자라는 대상은 기존 팔로 잡았고 다음 단계의 물갈퀴 손은 별도 물건이다. 마지막 보관 뒤 도감 재열람을 마치면 임시 8초 동안 진동이 커진다. E1 팔이 다가오는 동안까지 렌즈 교체가 가능하고, 끌려감 → 암전 → 빈 뗏목으로 끝난다.
- 확인: 실제 입력으로 시작부터 생수병·첫 이야기 물건(부표 ‘알’) 자동 회수·보관·도감 재열람, 같은 단계의 다른 두 물건 잔류 확인. 별도 제한된 에디터 진행 검사에서 각 묶음을 역순 보관, 손목 확인 전 진행 차단, 16칸, 도감 닫기 후 E1~E4 통과. 수첩의 기존 아이콘 참조 누락 수정 후 화면 재확인. 최종 현재 콘솔 에러/경고 0/0. 화면 V2_Story_Wrist.png, V2_Story_End.png.

### 오후 플레이테스트에서 지켜볼 것

- 같은 단계에 아직 건질 물건이 있다는 것을 8방향을 둘러보며 알아차리는가?
- 상자의 진동과 핏자국, 독백으로 수첩 속 손목을 다시 찾아보는가? 변화를 알아보는가?
- 아기의 형상과 플레이어가 붙인 윗말의 차이를 어떻게 받아들이는가?
- 마지막 도감을 닫은 후 진동을 알아차리고, 끌려가기 전에 스스로 렌즈를 교체하는가?
- 물건을 바다에 돌려보내고 싶었던 순간이 있었는가? 수업 피드백 뒤 결정.
