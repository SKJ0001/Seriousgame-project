# M1 Play verification

These `.cs.txt` sources run through Pipeline without becoming game components or entering builds.
From the Unity project root, enter a fresh Play session with auto tick and run in background enabled, then:

```sh
cp Assets/Playtest/Editor/Checks/M1Verify.cs.txt Temp/M1Verify.cs
unity command script run --file Temp/M1Verify.cs --entry Rainbow.Playtest.Checks.M1Verify.Run
```

Checks: both camera transforms/projections, Linear world word table, W/W and W/S restoration, ignored inputs during turns, eight turns without drift, A wraparound, hover/click/exit using a temporary target, two-second Editor FPS sample. The target is destroyed in `finally`. Starts and ends facing front. `M1Input.cs.txt` can similarly be copied to Temp and run with `script eval --file` to press D once for screenshots.

Observed result (2026-12-02): PASS, 253.2 fps at 2560×1440 Game view; capture PNGs are 1280×720. This is an Editor sample, not a standalone build benchmark. Final Play console errors/warnings: 0/0. Existing RainbowArt obsolete API compile warnings remain unchanged.
