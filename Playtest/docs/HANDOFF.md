# 최종 플레이테스트 진행 상태

같은 프로젝트의 새 채팅이 읽는 인수인계 문서다. 기획은 FINAL_PLAYTEST.md, 상세 이력은 PROGRESS.md에서 확인한다.

## 현재 상태

- 갱신일 2026-12-15
- 다음 작업 B — 첫 병의 확정·장식 판정 경로를 나머지 11개로 확장한다. 표시 순서 섞기와 재명명, 완성 연출과 잠금까지 검증한다.
- 상태 A 완료 / B 대기 / C 대기 / D 대기 / E 대기
- 기준 브랜치 codex/v2-first-play. 시작 시 실제 브랜치와 변경 내역을 다시 확인한다.
- 실행은 Unity 6000.6.8f1에서 RainbowPlaytest/Assets/Playtest/Scenes/FirstPlay.unity로 한다. 재생성은 Playtest/V3/Build first play 메뉴를 쓴다. Builds/FirstPlay-A-Web은 A 검증용이고 기존 ZIP은 구버전이다.
- 미검증 범위는 B~E다. 2단계 진입 뒤에는 이전 이야기 코드가 남아 있다. 5단계 자란 손 조건과 마지막 건짐·결말은 C에서 연결한다. D에서 URP의 FSR 업스케일링 경고와 웹 화면·소리를 다시 확인한다.
- 남은 외부 정보 기존 itch.io 게임 주소는 배포 전에 확인한다. A~D를 시작하는 데 필요하지 않다.

## 단계별 전달 기록

각 단계의 종료 또는 중단 시 해당 줄을 실제 결과와 다음 시작점으로 바꾼다. 다른 단계의 기록은 보존한다.

- A — 완료(2026-12-15). Unity와 웹에서 S0~B8 검증. 변경 경로는 RainbowPlaytest/Assets/Playtest 아래 V3Art, Editor/FirstPlaySetup.cs, Scenes/FirstPlay.unity, Scripts/FirstPlay.cs와 FirstPlay.Story.cs, docs/DESIGN.md. Unity에서 ‘숨주머니’는 입에 병과 끈이 붙고 ‘부레’는 도감에만 남았다. 둘 다 도감을 닫으면 상자·가족사진·부표가 함께 떴다. 웹에서는 정답 경로를 확인했다. 근거는 docs/screens/A_Dress.png, A_NoDress.png, A_Review.png와 docs/PROGRESS.md.
  - B 시작점은 V3Art/Inspect/InspectView.cs의 NameStep → OnPicked(Preview) → Finish(Name·Collect) → FirstPlay.Stored → CorpseDress.Dress다. 지금은 병에서만 Dress를 부른다. RightEyeWords.Candidates가 반환하는 원본 배열의 첫 원소가 정답이다. 화면용 사본만 섞고 미리보기와 재열람에서 같은 순서를 쓴다. V3Art/Corpse/CorpseDress.cs는 오답일 때 기존 장식을 끄지 않으므로 재명명 때 Show로 해제하는 경로가 필요하다. 도감은 FirstPlay.ToggleBook과 book.Selected, 손 그림은 NotebookView.Replace, 완성 컷은 StarReveal.follow를 참고한다.
- B — 대기
- C — 대기
- D — 대기
- E — 대기

## E에 전달할 피드백

- 6단계 D6·E1 — 갈고리와 머리의 세 선택지 글자에 소름 끼치는 색을 시도하고 싶다는 경섭님 의견. 색과 강도는 플레이 후 조정한다. 다른 단계의 UI는 유지한다.
