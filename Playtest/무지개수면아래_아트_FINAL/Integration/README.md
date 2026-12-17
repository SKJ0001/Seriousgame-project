# FirstPlay 아트 연결 가이드

[전달본으로 돌아가기](../README.md) · [개발팀 장례 시스템 인계](../../docs/FUNERAL_SYSTEMS.md) · [개발팀 작업 규칙](../../AGENTS.md)

이 문서는 본편 연동 전 `a22bcab` 시점의 시연 자료다. 현재 본편은 [FirstPlay 아트 연동 가이드](../../docs/ART_INTEGRATION.md)를 따른다.

## 연결 전 확인

본편은 Unity 6000.6.8f1의 [FirstPlay](../../RainbowPlaytest/Assets/Playtest/Scenes/FirstPlay.unity)에서 시작한다. 아트는 Unity 6000.6.12f1의 SurfaceV2 단독 시연이다. 두 프로젝트의 URP 버전은 17.6.0이다.

- 패키지의 `Assets/ColbyO` 115개와 `Assets/RainbowArt` 79개 파일은 본편에 동일한 경로가 있다. 기존 파일과 GUID를 보존한다. 별도 프로젝트에서 필요한 모델·재질·텍스처와 의존 관계를 먼저 확인한다.
- 본편 코드와 씬의 기준 폴더는 `Assets/Playtest/`다. 실제 아트 참조는 [ArtSlots.asset](../../RainbowPlaytest/Assets/Playtest/Data/Funeral/ArtSlots.asset)에서 관리한다. 현행 12종은 existingModel을 이용하고 shell, interior, named는 비어 있다.
- 시연용 SurfaceV2 프리팹은 카메라, 입력, HUD, 월드를 포함한다. 본편에서는 FirstPlay의 상태 진행과 입력을 유지한다. 시연의 코드로 본편 씬이나 설정을 일괄 교체하지 않는다.

## 본편과 전달본 대응표

| 본편 연결 위치 | 전달본에서 볼 곳 | 연결할 내용 |
|---|---|---|
| Data/Funeral/choices.txt | [Choices36.csv](../Data/Choices36.csv) | 선택 ID와 이름·독백은 36개 모두 일치한다. ID는 01-1 같은 문자열로 유지한다. 기존 배치 설명은 아래 예외를 확인한다. |
| Data/Funeral/Placements.asset | [LayoutV2.json](../Data/LayoutV2.json)와 패키지의 Funeral06 프리팹 | 물건의 로컬 좌표와 축을 확인한다. forward·up을 회전으로 변환하고 모델 피벗과 부모 배율을 반영한다. 본편의 클릭 반경과 위치는 별도로 확인한다. |
| ArtSlots의 shell, interior, named | Assets/Funeral06/Items, Assets/Pickup06/Meshes, [OilSkin.shader](../Source/Pickup06/OilSkin.shader) | Oil01~12는 메시다. RainbowOil 재질과 함께 외피로 구성하고, 안쪽 기호와 세척 후 모델은 해당 물건의 프리팹을 기준으로 한다. |
| FirstPlay.Funeral.cs | [SurfaceV2.cs](../Source/SurfaceV2/SurfaceV2.cs)의 Offer66, [LowerEye.cs](../Source/SurfaceV2/LowerEye.cs) | 양손에서 오른손만 바친다. 일반 모노클은 기존 아랫눈의 사전·글꼴·수면을 쓴다. 시연의 일반 수면에는 ‘기름’이 표시되므로 본편의 ‘무지개’ 표기와 구분한다. |
| FirstPlay.Placement.cs와 V3Art/Inspect | [Navy.shader](../Source/SurfaceV2/Navy.shader), [DepthWords.shader](../Source/SurfaceV2/DepthWords.shader) | 일반 시야와 명명 전용 시야를 구분한다. 명명 확정 후 기호가 선택 이름으로 바뀌며 독백과 세척이 시작된다. |
| FirstPlay.Baby.cs | SurfaceV2의 StartKick, Flutter, Take64 | 양막과 아기 메시를 분리한다. 태동은 막 정점 65·67·90을 쓴다. 메시 정점 순서를 변경하면 접점도 다시 맞춘다. 기존 LeaveShell은 깨진 껍데기를 남기므로 목걸이 회상을 별도로 연결해야 한다. |
| FirstPlay.Cords.cs | SurfaceV2의 Anchor, Pick, Ritual | 소품 11개와 빈 탯줄 목걸이 1개를 한 번씩 클릭한다. 12번 이름과 독백 및 별 끈 연결점이 목걸이에 남아야 한다. |
| FirstPlay.SendOff.cs | SurfaceV2의 Below67, Carry64와 [수중 장례 컷](../Preview/Underwater.png) | 공통 손 10개와 수중 전용 손 8개가 서로 다른 시점에 보인다. 맨눈에서는 수면이 닫히고 렌즈에서는 침강을 끝까지 본다. 마지막 인사 후 빈 갑판을 약 2.22초 보여 준다. |

## 배치 예외와 검수

- **01 생수병**은 입가, 수의 안쪽 가로, 병목에서 오른손목으로 줄 연결이다. 병목 줄과 회상 끈은 별개다.
- **11 물갈퀴 손**은 세 이름 모두 오른손 자리에 같은 방향으로 붙는다.
- **12 알**은 세 이름 모두 목깃 중앙이다. 깨지지 않은 알 전체를 가져간 뒤 빈 탯줄 목걸이만 남는다.
- [배치 36개](../QA/v6.7/36.tsv)와 [594쌍](../QA/v6.7/594.tsv)의 기록은 아트 시연의 고정 자세 기준이다. 본편 카메라에서 가림과 클릭 영역을 다시 확인한다. [태동·수중 손 검사](../QA/v6.7/contacts_and_masks.tsv)의 kick 행은 이름·컷·막 정점·강도·접점 거리(m)·화면 간격(px)·화면 좌표 순서다. Sea 행은 컷·단계·경과 시간·수중 전용 손 수·전용 손/공통 손/빈사람의 마스크 화소 수·최대 받침 오차(m) 순서다.
