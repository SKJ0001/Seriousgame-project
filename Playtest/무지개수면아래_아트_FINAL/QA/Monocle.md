# 아랫눈 검증 · 아트 v6.8

Unity 6000.6.12f1에서 URP 카메라로 1920×1080 정지 화면을 렌더했다. 기존 장면과 동일한 시점의 v6.7 캡처를 대조했다. 비교 수치는 RGB 중 하나라도 달라진 픽셀 수다.

|장면|왼쪽 변경 픽셀|오른쪽 변경 픽셀|PNG 파일 동일|
|---|---:|---:|---|
|Lens_on|0|1010621|아니요|
|Lens_off|0|0|예|
|L01|0|1010296|아니요|
|L02|0|0|예|
|L03|0|1018073|아니요|
|L04|0|0|예|
|L05|0|0|예|
|L06|0|0|예|
|L07|0|0|예|
|L08|0|0|예|

- L04~L06은 생수병의 명명 후보 선택과 착탈, L07~L08은 독백 중 세척이다. 이 5장의 SHA-256이 이전 버전과 일치했다.
- View0~7은 0°에서 시계 방향으로 45°씩 회전했다. 착용이 끝난 시점에서 촬영했다. Wave는 수면 시간을 1.7초 이동한 장면이다.
- 12종의 1번, 2번, 3번 선택 경로에서 명명과 세척, 배치 직후의 모드를 검사했다. 태동에서는 전용 효과, 회상에서는 일반 아랫눈으로 복귀하는 것도 검사했다. 아래 로그에서 True는 기존 아랫눈, False는 전용 화면을 가리킨다. 렌즈를 벗으면 모드와 무관하게 맨눈만 표시한다.
- 통합 패키지를 다시 읽어 654개 경로와 데이터, 메타데이터를 원본과 대조했다. v6.7의 기존 파일 2개만 바뀌었고 새 폴더 2개와 파일 3개가 추가됐다. LowerEye.asset의 6개 참조가 모두 패키지에 들어 있다.
- 별도 로컬 아트 프로젝트의 에디터 렌더와 상태 전환 검사다. 본편 연동, 새 프로젝트로의 재임포트, 맥 앱 재빌드 및 플레이테스트는 포함하지 않았다.

```text
EYE68 Lens_on Lens True
EYE68 Lens_off Lens True
EYE68 L01 Rise True
EYE68 View0 Rise True
EYE68 View1 Rise True
EYE68 View2 Rise True
EYE68 View3 Rise True
EYE68 View4 Rise True
EYE68 View5 Rise True
EYE68 View6 Rise True
EYE68 View7 Rise True
EYE68 Wave Rise True
EYE68 L02 Rise True
EYE68 L03 Hook True
EYE68 L04 Name False
EYE68 L05 Name False
EYE68 L06 Name False
EYE68 L07 Wash False
EYE68 L08 Wash False
EYE68 Down Down True
EYE68 Again Rise True
EYE68 W Rise True
EYE68 Photo Name False
EYE68 PhotoWash Wash False
EYE68 All Down True
EYE68 Recall Recall True
LOWER PASS 0
LOWER PASS 1
LOWER PASS 2
Exiting batchmode successfully now!
```
