# M1 Play verification

These `.cs.txt` sources run through Pipeline without becoming game components or entering builds.
From the Unity project root, enter a fresh Play session with auto tick and run in background enabled, then:

```sh
cp Assets/Playtest/Editor/Checks/M1Verify.cs.txt Temp/M1Verify.cs
unity command script run --file Temp/M1Verify.cs --entry Rainbow.Playtest.Checks.M1Verify.Run
```

Checks: both camera transforms/projections, Linear world word table, W/W and W/S restoration, ignored inputs during turns, eight turns without drift, A wraparound, hover/click/exit using a temporary target, two-second Editor FPS sample. The target is destroyed in `finally`. Starts and ends facing front. `M1Input.cs.txt` can similarly be copied to Temp and run with `script eval --file` to press D once for screenshots.

Observed result (2026-12-02): PASS, 253.2 fps at 2560×1440 Game view; capture PNGs are 1280×720. This is an Editor sample, not a standalone build benchmark. Final Play console errors/warnings: 0/0. Existing RainbowArt obsolete API compile warnings remain unchanged.

# M2 Play verification

Open `Playtest.unity` or `M0_Inspect.unity`, enter Play, then run:

```sh
cp Assets/Playtest/Editor/Checks/M2Verify.cs.txt Temp/M2Verify.cs
unity command script eval --file Temp/M2Verify.cs
```

Checks: actual Space input, ignored repeated presses, 0.6–1 second duration, round trip, explicit-only hint and hide on swap, reset during transition, Linear table and shader-global reset. Ends on the earth lens. Both scenes passed (world 0.834s, inspect 0.815s). Scene transition from the earth world to the Inspect copy retained earth and selected `inspect_word_table_earth`; a new Play session began on the default world table. Captured Inspect left halves had zero changed pixels.

`Playtest/Build M2 Lens Connections` updates the two existing scenes without regenerating world geometry/material numbering. Repeated execution is safe. M0/M1 builders also wire the lens when generating their respective scenes. M3 should connect its Inspect overlay to the world's **single** LensController (`world` + `inspect` references); the two standalone scenes currently each have one. Camera callbacks select each view's own Linear table from the shared lens state. Call `ShowSpaceHint()` only at the first bottle-symbol discovery; call `ResetLens()` for the future exhibition reset.

Lens rim is temporary procedural UI; `clickSound` is intentionally empty. `LensBlur.shader` is referenced by the scene component so build stripping cannot discard it. No M3 interaction or standalone build was tested. Final Editor: Play stopped, auto tick off, background override restored.

`M2Slots.cs.txt`를 Temp/M2Slots.cs로 복사해 `script eval --file`로 실행하면 빈 손동작 클립의 0.8초 fallback과 유효한 1.2초 클립 길이 반영·입력 잠금·교체 완료를 검증한다. 임시 클립과 슬롯 변경은 finally에서 정리한다.

## M3 전체 흐름

`M3Verify.cs.txt`를 `Temp/M3Verify.cs`로 복사하고 Playtest 씬에서 새 Play를 시작한 직후 실행:

```sh
unity command script run --file Temp/M3Verify.cs --entry M3Verify.Run --timeout 120 --caller plugin --skill unity-pipeline
```

실제 Input System 이벤트로 D 두 번 → 전환 2회 및 시작 10초 이후 기호/실물 순서 → 레이캐스트 클릭 → 건지기 → 회전/줌 → Space → 우클릭 → 손 칸 재열기 → ESC → 세상 자유 관찰 누적 20초 → 끝 화면을 확인한다. `docs/screens/M3_Adjusted_*.png` 저장. 시간을 줄이거나 내부 상태를 강제로 전환하지 않는다. 손맛·음질 평가는 사람 확인이 필요하다.

`M3Timing.cs.txt` → `Temp/M3Timing.cs`, `script run --entry M3Timing.Run`: 새 Play에서 10초만 경과한 경우와 전환 1회만인 경우 미등장, W/W 두 번이면 앞을 보고 있어도 등장, 보지 않은 기호의 힌트 숨김, 장식 부유물의 실제/글자 상하 동기화를 확인한다.

## M4 명명·도감과 글자판 회귀

- `M4Regression.cs.txt`: Playtest/M0_Inspect에서 각각 새 Play로 실행. 네 단어표의 Linear R8_UNorm, 프레임 진행, 실제 Space 전환, M2 대비 원본 화면 4장 저장. `M4_Compare_*.png`는 왼쪽 M2/오른쪽 M4를 같은 크기로 나란히 배치한 육안 비교 자료.
- `M4Verify.cs.txt` → `Temp/M4Verify.cs`, `script run --entry M4Verify.Run --timeout 120`: 실제 키·마우스로 뒤쪽 가방(기록 없음), 도감 입력 차단, 병 건지기, 기본눈 빈 항목, 물씨 선택, 양쪽 단어표/아랫눈 병 보존, 손 칸 충돌 차단, 25초 재안내, 관찰 누적/도감 정지/살펴보기 중 끝 화면 보류, 종료까지 확인. 시간·게임 상태를 강제로 넘기지 않음.
- `M4Sumtong.cs.txt` / `M4Gochi.cs.txt` → Temp의 `.cs`, 각 새 Play에서 `--entry M4Candidate.Run`: 숨통/고치 선택과 렌더 증거. 숨통은 먼저 아랫눈으로 건진 뒤 기록이 없음을 확인하고, 손 칸에서 기본눈으로 돌아와 항목을 생성하는 추가 경로. 이전 선택이 새 Play에 남지 않는지도 확인.
- 기존 `M3Timing.cs.txt`도 M4 씬에서 재실행하여 등장 조건과 부유 동기화 회귀 확인.
- CLI 호출에 `--caller plugin --skill unity-cli` 사용. Play 시작 전 auto tick/배경 실행을 켜고, 종료 후 둘 다 복원. 생성 메뉴는 `Playtest/Build M4 Journal`; M0~M3를 다시 생성했다면 마지막에 M4 메뉴를 다시 실행해 새 글자판/도감 연결을 복구한다.

`M4Feedback.cs.txt` → `Temp/M4Feedback.cs`, `--entry M4Feedback.Run`: 새 Play에서 뒤쪽/W로 내려다보기, 가방 갑판 범위·바닥 접촉·두 눈 bounds·앞끝 보존, 도감/명명 실제 클릭, 휠 120 입력의 0.09 거리 변화(3배), 손 아이콘 참조를 확인한다. `M4_Feedback_*.png` 저장.

## M-OPS 전시 흐름 / 빌드 반복 리셋

- `MOPSVerify.cs.txt` → `Temp/MOPSVerify.cs`, `script run --entry MOPSVerify.Run --timeout 120`: 새 Play의 검은 시작 화면에서 타이머 정지 → 클릭 → 기존 M4 전체 흐름. 시간을 넘기지 않고 25초 힌트·20초 관찰 포함.
- `MOPSReset.cs.txt` → `Temp/MOPSReset.cs`, `script run --entry MOPSReset.Run`: Ctrl+Shift+R 실제 Input System 이벤트 → 새 씬/기본눈 전역값/빈 손·도감·이름/숨은 병/0 타이머·전환 횟수 확인.
- `MOPSBuild.cs.txt`: 독립 맥 QA 앱에서 두 번 완주 + 혼합 리셋 10회 + 11번째 병 건지기. 끝 화면 30초, 무입력 120초 두 번을 실제 시간으로 기다린다. 중간 렌즈 교체/살펴보기/명명한 도감/갈고리/손/회전 중 리셋 포함. Q/E/W/S/R/Tab 개발 키 차단도 검사한다.
- 백그라운드 자동화는 테스트에서만 `Application.runInBackground=true`로 바꾸고, 게임 가상 커서 좌표를 공급한다. 키/버튼/드래그는 Input System 이벤트를 넣는다. 진행 상태·타이머는 조작하지 않는다. 물리 마우스의 화면 경계·포커스 전환 손맛 검증과 구분한다.

QA 재현 (프로젝트 루트):

1. Pipeline의 `settings.runtime_pipeline set --settings '{"enable-in-development-builds":true}' --confirm true`; 도메인 재로드 후 ready 확인.
2. `build run --target StandaloneOSX --output-path Builds/QA/RainbowPlaytestQA.app --options '["Development"]' --scenes '["Assets/Playtest/Scenes/Playtest.unity"]' --confirm true`. 완료 확인 후 앱 실행.
3. `MOPSCompile.cs.txt`를 `Temp/MOPSCompile.cs`로 복사. 에디터의 `script run --file Temp/MOPSCompile.cs --entry MOPSCompile.Run`. 플레이어 DLL로 임시 검사 DLL과 실행 스크립트를 컴파일한다. 런타임 eval은 Input System 참조/await 지원이 에디터와 달라 검사 DLL을 로드하는 방식이다.
4. `unity command --runtime-path Builds/QA/RainbowPlaytestQA.app script eval --file <Temp/RunQA.cs의 절대 경로>`. 비동기 검사 시작. `../docs/screens/MOPS_Build_Verify.txt`를 읽어 마지막 PASS/FAIL 확인(약 7분). 완료 전 검사 중복 실행 금지.
5. QA 앱 종료. development 토글을 false로 복원하고 배포용 `Playtest > Build Exhibition Mac` 실행. 배포 앱에는 Pipeline 실행 서버 및 검사 DLL이 들어가지 않는다.

모든 CLI 호출에는 `--caller plugin --skill unity-pipeline`을 붙인다. 검증 스크립트는 Editor의 `.cs.txt`로만 보관하며 게임 빌드에 포함하지 않는다.

## POLISH P3

- `PolishP3Verify.cs.txt`를 `Temp/PolishP3Verify.cs`로 복사, 새 Play에서 `script run --file Temp/PolishP3Verify.cs --entry PolishP3Verify.Run --args '[0]' --timeout 150` 실행. `[1]`은 상자/팔 경로. `[0,true]`는 테두리 시간차 화면 확인 후 조기 반환.
- 실제 Input System 이벤트로 시작→병 명명→3단계 중 하나씩 선택→미선택 잠김→손 3개 재살펴보기→관찰→끝. 진행 상태/타이머를 강제로 변경하지 않음. 손 4번째 빈칸·도감 입력 차단·부유 동기화·P1 눈 분리를 함께 검사.

## POLISH P4

- `PolishP4Verify.cs.txt`를 Temp의 `.cs`로 복사한 뒤 `PolishP4Verify.Run` 실행(인수 `[1]`, timeout150). 첫 부상의 기본눈 숨김/정확한 안내/아랫눈 표시/렌즈 왕복/깊이 변화/수면 동시 실물·클릭·링·소리를 검사한 뒤 P3 전체 흐름을 통과한다.

## POLISH P5

- `PolishP5Verify.cs.txt`를 Temp의 `.cs`로 복사, `PolishP5Verify.Run` 인수 `[0]`, timeout150. 양쪽49타일 메시/변환·파도값·원본과 파동식/시간 일치·임시 재질로 런타임 튜닝 추종을 검사하고 경계3장 저장 후 P4/P3 처음~끝 흐름을 통과한다. 원본 아트 재질은 변경하지 않음.

## POLISH P6
- `PolishP6Verify.cs.txt` → `Temp/PolishP6Verify.cs`, `PolishP6Verify.Run(0|1)`: 새 Play에서 실제 입력으로 후보/글자표·즉시명명 모달·도감·재살펴보기·20초 종료·눈 재질 검사. route0 부표/사진, route1 상자/팔. 각 실행 약74초, timeout150초. `POLISH_P6_<route>_*` 저장.

## POLISH P7
- `PolishP7Verify.cs.txt`: P6 실제 입력 전체 흐름에 생성 메시 삼각형/사진128px/갈고리·줄과 렌즈 손·암전·던짐/끌기·모델 화면 확인 추가. `PolishP7Verify.Run(0|1)`, 각 timeout160초. `POLISH_P7_<route>_*` 저장.

## POLISH P8
- `PolishP8Verify.cs.txt`→Temp 복사, `PolishP8Verify.Run(0|1)`: P7 전체 실제 입력 경로+UI 폰트/종이/36px 커서·시작 진행 정지·조기 종료. 각 약75초,timeout160초.
- `PolishP8Deadline.cs.txt`→Temp 복사, `PolishP8Deadline.Run()`: 실제240초 동안 이름 선택창 유지, 단계시간 정지와 하루시간 진행 분리,239초 미종료→240초 모달 종료/끝 검증.15초마다 실제 키 입력으로 기존 M-OPS 무입력 리셋을 피함. timeout290초, 시간/진행 상태를 강제로 넘기지 않는다.

- `PolishP8Cursor.cs.txt`: 생성 커서의 RGBA32/readable/alphaIsTransparency/no mip/36px 조건과 실제 입력으로 시작·가방 호버/열기·닫기 후 기본 복귀 검사. 약4초. 최종 콘솔 경고0 확인.

## POLISH P9
- `PolishP9Verify.cs.txt`: P8 전체 흐름+활성 Listener1개·효과음 슬롯·파도 loop/volume0.4·종료 fade 검사. Run(0|1),timeout160초. 합성 원본 peak/RMS/루프 경계는 POLISH_P9_Audio.json. 실제 청감은 P10 사용자 확인.
- P9 입력 helper는 눌림/해제 상태 및2프레임 진행을 확인한다. 고정80ms press/release가 같은 프레임에 몰리는 누락을 피하며 게임 상태·타이머는 수정하지 않는다.

## POLISH P10
- `PolishP10Verify.cs.txt`→Temp 복사, `PolishP10Verify.Run(1)`/timeout190초. P9 전체 흐름+720p/30fps/RT/메시/조명/그림자/Vorbis/살펴보기 Listener 검사. 상태8개마다 CPU 작업·GPU·대기 포함 Main Thread를 동시3초 측정,30표본 이상·CPU/GPU 평균 및 p95가33.333ms 이내인지 검사. 실제 진행 상태/시간을 강제로 바꾸지 않는다.
- 부표/사진은 같은 최종 게임 코드의 P9 전체 통과, 상자/팔은 P10 전체 통과로 두 경로 충족. 실제4분 상한은 P8 Deadline 기록 참조(이후 시간/종료 코드 변경 없음). 에디터 측정 결과이며 배포 검증/청감은 별도다.
