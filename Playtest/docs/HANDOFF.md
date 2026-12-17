# 최종 플레이테스트 진행 상태

같은 프로젝트의 새 채팅이 읽는 인수인계 문서다. 기획은 FINAL_PLAYTEST.md, 상세 이력은 PROGRESS.md에서 확인한다.

## 현재 상태

- 갱신일 2026-12-18
- 최종 검수 뒤 첫 병의 WASD 안내가 1.15초 지나면 명명창이 자동으로 열린다. 수집 중 고래는 작게, 테두리 없이 천천히 나타났다 사라진다. 명명 유막은 배경 건물 앞에, 끈 묶는 리본은 물건 위에 그린다.
- 손플테 수정은 `codex/firstplay-feedback`에서 확인한다. 상자는 제목에만 보인다. 첫 클릭 뒤 짧은 암전과 카메라 이동을 거쳐 시작하고, 손을 잘라 던진 자리를 가까이 본 뒤 모노클 너머로 손이 가라앉는다. 첫 독백은 “일을 시작하자.”다.
- 갈고리를 빗맞히면 자동으로 돌아온다. 적중하면 소리가 나고 스크롤로 당기다가 손잡이가 갑판에 닿으면 1.2초 동안 자동으로 들어 올린다. 회수 중에도 Space로 모노클을 바꿀 수 있다. Shift+3은 보내 줄 준비를 하는 독백부터 시작한다.
- Shift+1로 첫 병의 양방향 드래그와 WASD 안내, 명명창에서 5초 기다린 뒤 나오는 독백을 확인한다. Shift+3으로 회고 물건의 테두리와 하단 자막을 확인한다. 진행 중 60초간 조작이 없으면 처음으로 돌아갈지 묻는다.
- 12월 17일 피드백 ②③⑤⑩⑫를 통합했다. 수면과 명명 화면은 같은 물건 모양의 얇은 유막을 쓴다. 명명 중에는 오른쪽 아랫눈 배경 위에 물건을 아스키로 표시한다. 아기와 시신을 드는 손은 물속에서 솟아오른다. ⑬은 오른눈에서 두 명이 서로 반대로 헤엄치는 연출을 유지했다.
- 최종 손플테 기준은 PR #12의 FirstPlay다. Play 후 제목을 클릭해 시작한다. 첫 병은 누른 채 겨누고 놓아서 던진다. 걸린 뒤 휠·트랙패드를 여러 번 아래로 당겨 회수한다. Inspector의 `Reel Metres Per Unit`은 0.11, 연속 입력 한도 `Max Reel Metres Per Second`는 0.78이다.
- 명명은 모노클에서 후보를 클릭하거나 1·2·3으로 고른 뒤 [명명하기]를 누른다. Shift+1로 첫 병 명명을 바로 확인할 수 있다. 첫 배치에서는 A/D를 누르면 잠시 뒤 W 복귀 안내가 나온다. 이후 W나 S로 내려다보기와 정면 보기를 전환한다. 첫 병 뒤의 11개는 직전 방향을 제외한 45° 간격의 방향으로 뜨고 아기가 마지막이다.
- 12월 16일 후속 폴리싱을 원본 FirstPlay에 반영했다. 경섭님 승인 후 최종 웹 빌드 1/1회와 기존 itch.io 페이지 교체를 완료했다. 공개 HTML 빌드는 21471725다.
- 최종 공개판은 [공개판 플레이](https://knyybsjks.itch.io/underneath-the-rainbow-surface)에서 확인할 수 있다. [로컬 플레이](http://127.0.0.1:19876/)도 가능하다.
- 상태 A 완료 / B 완료 / C 완료 / D 완료 / E 배포 및 공개 검증 완료
- 기준 브랜치 `codex/v2-first-play`. Unity 6000.6.8f1에서 `RainbowPlaytest/Assets/Playtest/Scenes/FirstPlay.unity`를 쓴다. 씬 재생성 메뉴는 `Playtest/V3/Build first play`다.
- 웹 실행은 상위 ‘시리어스 게임’ 폴더에서 `python3 Playtest/scripts/serve_firstplay.py`를 실행한 뒤 위 주소를 연다. 서버가 이미 실행 중이면 주소만 연다.
- 최종 웹 빌드는 `RainbowPlaytest/Builds/FirstPlay-V3-Web/`, 게시한 ZIP은 `RainbowPlaytest/Builds/Rainbow-Underneath-the-Rainbow-Surface-Final.zip`이다. 이전 E판 ZIP은 itch.io에 숨김 보관했다.
- D에서 양쪽 결말과 재시작, 브라우저 음향 출력을 확인했다. 남은 사람 확인은 6단계 색의 강도와 음량 균형이다. 경섭님이 2026-12-15에 [기존 게임](https://knyybsjks.itch.io/underneath-the-rainbow-surface)의 공개 교체를 승인했다.

## 단계별 전달 기록

각 단계의 종료 또는 중단 시 해당 줄을 실제 결과와 다음 시작점으로 바꾼다. 다른 단계의 기록은 보존한다.

- A — 완료(2026-12-15). Unity와 웹에서 S0~B8 검증. 변경 경로는 RainbowPlaytest/Assets/Playtest 아래 V3Art, Editor/FirstPlaySetup.cs, Scenes/FirstPlay.unity, Scripts/FirstPlay.cs와 FirstPlay.Story.cs, docs/DESIGN.md. Unity에서 ‘숨주머니’는 입에 병과 끈이 붙고 ‘부레’는 도감에만 남았다. 둘 다 도감을 닫으면 상자·가족사진·부표가 함께 떴다. 웹에서는 정답 경로를 확인했다. 근거는 docs/screens/A_Dress.png, A_NoDress.png, A_Review.png와 docs/PROGRESS.md.
  - B 시작점은 V3Art/Inspect/InspectView.cs의 NameStep → OnPicked(Preview) → Finish(Name·Collect) → FirstPlay.Stored → CorpseDress.Dress다. 지금은 병에서만 Dress를 부른다. RightEyeWords.Candidates가 반환하는 원본 배열의 첫 원소가 정답이다. 화면용 사본만 섞고 미리보기와 재열람에서 같은 순서를 쓴다. V3Art/Corpse/CorpseDress.cs는 오답일 때 기존 장식을 끄지 않으므로 재명명 때 Show로 해제하는 경로가 필요하다. 도감은 FirstPlay.ToggleBook과 book.Selected, 손 그림은 NotebookView.Replace, 완성 컷은 StarReveal.follow를 참고한다.
- B — 완료(2026-12-15). FirstPlay, InspectView, NamePanel, CorpseDress, StarReveal을 변경했다. Unity Play에서 12개 첫 보관과 재명명, 취소, 모델·끈 부착과 해제, 별 컷과 양안 복귀, 머리를 건지는 순간의 잠금을 확인했다. 상세는 docs/PROGRESS.md의 B 검증에 있다.
  - C에서 손 칸을 처음 열 때 `book.Replace("WebbedHand", "WebbedHandGrown")`를 호출한다. 열린 칸을 바꾸면 Selected가 자란 손 ID로 다시 호출되므로 원래 손 ID의 선택 처리는 거기서 반환한다. 자란 손을 표시한 시점에 확인 여부를 기록한다. book.Has는 교체 후 자란 손 ID로 조회한다. 두 모델은 이름·후보 순서·장식 한 자리를 공유한다.
  - 머리의 hook.onPulledIn에서 inspect.LockRenaming()을 호출한다. inspect.RenamingLocked로 잠금을 조회할 수 있다. C에서 머리가 마지막이도록 건짐 순서를 보장하고, E5에서 Art.CorpseDress.I.AllCorrect로 분기한다. Count는 현재 개수이고 StarReveal은 처음 완성한 순간 한 번 재생한다.
- C — 완료(2026-12-15). Assets/Playtest의 Scripts/FirstPlay.cs, FirstPlay.Story.cs, FirstPlay.Ending.cs, Editor/FirstPlaySetup.cs, Scenes/FirstPlay.unity, V3Art/Sea/Underwater.cs와 V3Art/Tutorial/TurnArrows.cs를 변경했다. Unity Play에서 손 먼저·아기 먼저·손 마지막, 자란 손 확인 전 대기, 갈고리 보관 뒤 마지막 머리 회수와 E2의 S→W 복귀를 확인했다. 머리 직전 도감에서 12→11개로 바꾸면 F, 11→12개로 바꾸면 G였다. E4 오른눈 암전과 E5 교차, 양쪽 결말의 뗏목과 클릭 재시작까지 검사했다. 검증 방법은 docs/PROGRESS.md의 C 기록에 있다.
  - D는 위 씬에서 웹 후보를 빌드한다. 기존 Builds/FirstPlay-Web, Builds/FirstPlay-A-Web과 ZIP은 구버전이다. C에서 새 웹 빌드나 ZIP은 만들지 않았다. G의 빈자리는 A/D와 W/S로 둘러볼 수 있다. 결말의 마지막 원경은 기본 3초다.
- D — 완료(2026-12-15). macOS Chromium에서 처음부터 정답 11개(F)와 12개(G)를 각각 플레이하고 빈 뗏목·생존자와 클릭 재시작을 확인했다. Chromium과 WebKit에서 작은 창 잘림과 전체화면 전환 오류를 수정한 웹 페이지를 재검증했다. 키보드 포커스 복귀와 파도·렌즈 소리 출력도 통과했다. 변경은 `Editor/FirstPlaySetup.cs`, `Editor/FirstPlayWeb.html.txt`(Assets/Playtest 아래), `scripts/serve_firstplay.py`다. 검증 범위, 남은 경고와 ZIP 해시는 PROGRESS의 D 기록을 참고한다.
- E — 완료(2026-12-15). V3Art/Inspect/InspectView.cs와 V3Art/UI/NamePanel.cs에서 갈고리와 머리의 후보색을 연결했다. Unity Play에서 두 물건의 기본·선택 3줄과 병의 원래 색 복귀를 확인했다. D 후보 ZIP은 `RainbowPlaytest/Builds/Rainbow-FirstPlay-V3-D-Web.zip`에 보존했다. itch.io에서 이전 두 ZIP을 숨김 보관하고 최종 ZIP을 브라우저 실행본으로 저장했다. 공개 페이지에서 Run game → 제목 → 클릭 시작 → A/D 회전 → W 확대를 확인했다. 결말 검증은 D 기록을 따른다.

## E에 전달할 피드백

- 6단계 D6·E1 — 갈고리와 머리의 세 선택지 글자에 소름 끼치는 색을 시도하고 싶다는 경섭님 의견. 색과 강도는 플레이 후 조정한다. 다른 단계의 UI는 유지한다.
  - E 시안은 푸른 패널 위의 옅은 살구색(#FFB5A4)과 선택된 흰 줄 위의 핏빛(#762D40)이다. [머리 선택 화면](screens/E_HeadChoices.png)


## 배포 후 Unity 폴리싱 (2026-12-15)

- Play 모드의 Game 창에서 Shift+1~6은 해당 단계의 시작, Shift+7/8은 각각 장식 11개/12개로 마지막 빈사람 확인 직전이다. S로 내려다보고 W로 돌아오면 결말이 시작된다. 각 이동은 현재 플레이를 새로 시작한다.
- 2단계에서 윗눈 수중 윤곽·포인터 강조·참방 소리·물결에 맞춰 뜨는 높이와 반짝임을 본다. 5단계에서 손을 건져 상자 누혈과 썸네일을 보고 도감에서 자란 손을 뒤집어 본다. 6단계에서 갈고리와 머리의 반응 간격·선택지 색을 본다. 후반에는 아랫눈의 사람 형체와 탐색 중 고래가 있다.
- 오프닝 두 줄은 윗눈을 끼기 전 상단 그라데이션에 뜬다. 죽는 결말 뒤 장식을 암시하는 한 줄은 시안이다. 크레딧과 결말 상세 조정은 경섭님의 단계별 플레이 피드백 이후, 2회차 공개 기능은 후순위다.

## 12월 16일 원본 확인

- Shift+5에서 손을 먼저 주워도 상자 메시지와 누혈은 같은 단계의 마지막 물건을 보관할 때 시작한다. 손 칸은 수집 직후부터 핏빛이고, 이벤트 후 클릭하면 그림과 긴 손톱 모델이 바뀐다.
- Shift+7은 사망, Shift+8은 생존이다. S로 빈 사람을 보면 장례 문구를 타이핑하고 마침표 다섯 개가 차례로 붙은 뒤 1.5초 묵념한다. 레터박스가 닫히고 W 안내가 뜬 뒤에 새로 눌러 시작한다. 손이 닿기 직전까지 좌우 회전과 Space 렌즈 교체가 가능하다.
- 두 결말 모두 점수, 눈의 부상, 좌우 시야의 합류와 로고를 거친다. 엔딩 2는 수면 위에서 생존자가 ‘고기’로 보이는 장면을 4초 유지한다. 엔딩 제목은 ‘비워진 자’와 ‘적절한 장례’다. 뗏목을 기어오르는 손은 후순위다.
- 다음은 경섭님의 Unity 플레이 피드백이다. 경섭님 OK 후 최종 웹 빌드 1회. 이번 수정에서 사용한 횟수는 0회다.

## 12월 16일 엔딩 재플레이

- Shift+7에서 오른눈으로 상체를 낮추고 왼손을 뻗어 기는 주인공을 볼 수 있다. 왼눈은 같은 인물의 머리와 소매를 따라가고, 오른눈은 손목을 붙잡아 힘겨루기한 뒤 물로 끌어가는 모습을 지켜본다. 두 눈이 같은 시점일 때는 같은 장면과 투영을 화면 절반씩 잘라 쓴다.
- Shift+8에서는 유막 위 생존자의 ‘고기’를 4초 보여준다. 두 엔딩 모두 뗏목이 분할선을 가로질러 중앙으로 들어오고, 로고 아래 복귀 안내가 1초 늦게 뜬다. 클릭하면 암전과 3.5초짜리 단계 단축키 팁을 거쳐 제목으로 돌아간다.
- 첫 S 안내와 마지막 S 안내는 각각 레터박스 뒤에 W를 표시한다. 페트병 뒤에는 W를 반복하지 않는다. 도감 손그림은 게임 카메라 밖에서 그리고, 도감의 이름 수정은 확정 즉시 빈 사람의 장식과 점수에 반영한다.

- 최신 6단계에서는 머리와 옛 갈고리를 어느 쪽부터든 건질 수 있다. 머리를 건지면 도감 재명명이 잠기며 두 물건을 모두 보관하면 장례로 넘어간다. 엔딩 수면의 글자와 유막은 함께 그리고 왼눈 전환 중에도 오른눈을 매 프레임 그린다.
- 수면 위로 돌아온 엔딩 오른눈은 평소 아랫눈의 남색 바탕과 같은 비율로 유막과 글자를 합성한다.

## 12월 17일 장례 4 · 아기와 엔딩

`codex/funeral-systems`의 `16f8c6d`에서 아기 확인부터 12자리 회고, 단일 장례와 로고 복귀를 연결했다. 실제 씬은 `RainbowPlaytest/Assets/Playtest/Scenes/FirstPlay.unity`다. Play 후 Shift+1은 첫 명명, Shift+2는 아기 확인(W), Shift+3은 끈 묶기(자리 클릭)다. 경섭님의 플레이 피드백과 저녁 아트 수령을 기다린다. [변경 파일·검증 범위·아트 연결점](FUNERAL_SYSTEMS.md#장례-4-연결점)

### 12월 17일 장례 5 · 첫 병과 끈 회고

구현 `f93401c`. 첫 병은 모노클 착용 중 맨눈·모노클 양쪽에서 병을 돌리면 명명이 열린다. 끈 회고의 이름과 독백에는 줄바꿈 높이에 맞는 어두운 바탕을 넣었다. 저장 FirstPlay에서 정상 회수와 Shift+1, 두 번째 물건의 명명, Shift+3의 긴·짧은 회고와 다음 묶기를 확인했다. 컴파일·콘솔 오류 0건. 마스터가 브랜치 푸시를 이어간다. [장례 5 검증 기록](FUNERAL_SYSTEMS.md#장례-5-연결점)

## 12월 17일 ⑬ · 엔딩 수중 상승

- 최종 FirstPlay의 발인 암전(`ArtRecall`의 `Beat.Black`) 뒤 `ReturnToLogo → RaftLogo`에서 오른쪽 모노클로 두 아랫사람이 서로 반대 방향으로 지나간다. 예전 사망 결말의 `DeepHuman` 메시·재질·헤엄 변형을 재사용한다.
- 일반 수중 생물 현황(코드 기준) — 그림자 고래의 간헐 유영과 단계별 아랫사람 실루엣은 이전 수집 경로의 `NextGroup`에서 켜진다. 현재 최종 아트 장례 경로에서는 이 단계를 거치지 않는다.
- Unity 6000.6.8f1 Game 뷰에서 발인 마지막 컷부터 오른눈의 두 형체와 이동, 수면 위 빈 뗏목, 로고와 복귀 안내를 확인했다.
