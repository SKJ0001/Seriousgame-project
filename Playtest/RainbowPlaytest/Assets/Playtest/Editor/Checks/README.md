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
