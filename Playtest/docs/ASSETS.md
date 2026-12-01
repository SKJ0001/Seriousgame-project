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
