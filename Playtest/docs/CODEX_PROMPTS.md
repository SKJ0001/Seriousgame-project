# Codex(챗 UI)에 붙여넣을 프롬프트

> Codex 프로젝트 폴더 = `시리어스 게임/`. 상위 `AGENTS.md`가 `Playtest/AGENTS.md`로 안내하지만, 프롬프트에서도 한 번 더 짚어준다.
> 순서: (0) 플러그인 설치 → (1) 점검 → (2) M0 → (3) M1, M2, M3, M-OPS
> 마일스톤 하나 = 채팅 하나. 새 채팅은 PROGRESS.md로 이어감.

---

## (0) 플러그인 설치 (한 번만, Codex 밖에서)

1. 터미널에서 `bash "/Users/seob/Documents/ChatGPT/시리어스 게임/Playtest/scripts/setup_codex.sh"`
2. 스크립트 마지막에 나오는 안내대로 `/hooks`에서 ponytail·caveman 승인
3. ChatGPT 앱 완전히 종료(Cmd+Q) 후 다시 열기

## (1) 첫 채팅: 점검만 (코드 안 씀)

```
Playtest 작업 시작. Playtest/AGENTS.md를 먼저 읽고 그 규칙을 따라.
이번엔 코드나 프로젝트를 만들지 말고 점검만 해줘.

1) ponytail, caveman이 켜져 있는지 확인해줘. caveman은 lite로, 나한테는 한국어로 짧게.
2) 환경: git, node, Unity CLI(`unity --version`, `unity status`), 설치된 Unity 에디터(/Applications/Unity/Hub/Editor).
   "3D drill/Packages/manifest.json"에 com.unity.pipeline이 있어. 예전에 Unity CLI로 연결했던 방식을 그대로 쓸 수 있는지 봐줘.
   이 채팅 환경(샌드박스)에서 Unity CLI가 로컬 에디터에 접속 가능한지도 확인. 권한이 필요하면 뭘 허용하면 되는지 알려줘.
3) Playtest/docs/DESIGN.md, PLAN.md, 아트 README(Playtest/무지개수면아래_아트_v1/README_개발자 전달.md)를 읽고:
   - 이해한 플레이 흐름 5줄 요약
   - 기술적으로 위험한 부분 3개와 대비책
   - 더 정해야 할 것이 있으면 번호 붙여서, 추천 기본값과 같이
4) 6000.6.8f1로 가도 되는지 의견.
```

## (2) M0: 세팅

```
Playtest/AGENTS.md 규칙대로 Playtest/docs/PLAN.md의 M0을 진행해줘.
- Unity 6000.6.8f1, 프로젝트 위치 Playtest/RainbowPlaytest (Universal 3D 템플릿)
- 에디터를 열거나 Unity 로그인이 필요하면 그 단계에서 멈추고 내가 뭘 누르면 되는지 정확히 알려줘.
- 패키지는 README 3장 순서대로 (VNTG 먼저 → RainbowArt → 메뉴 Rainbow ▸ 0).
- 깨지는 셰이더가 있으면 고치지 말고 콘솔 에러 원문과 함께 멈춰.
- git은 상위 폴더의 기존 저장소 사용(새로 init 금지), .gitignore 추가 후 Playtest만 커밋.
```

## (3) M1 이후 반복용 (새 채팅마다)

```
Playtest/AGENTS.md 규칙대로, Playtest/docs/PROGRESS.md 마지막 항목부터 이어서 PLAN.md의 [M1 / M2 / M3 / M-OPS]를 진행해줘.
시작 전에 바꿀 파일과 방법을 5줄로 말해줘. DESIGN.md에서 [미정]인 게 걸리면 먼저 물어보고, [가정]은 기본값으로 가되 값 하나로 바꿀 수 있게.
끝나면: 콘솔 에러 0 → Play 스크린샷 → 내가 Play에서 해볼 것 1~3개 → PROGRESS.md 기록 → 커밋.
```

## 손맛 조정 예시

```
회전이 너무 느려. 0.25초로 줄이고 끝에 살짝 감속. 값은 인스펙터에서 바꿀 수 있게.
```
```
렌즈 교체 때 흐림이 너무 길어. 전체 0.7초, 흐림은 0.2초만.
```

## 기획이 바뀌었을 때

```
기획 변경: [내용]. Playtest/docs/DESIGN.md와 OPEN_QUESTIONS.md를 먼저 고치고, 영향받는 코드 목록을 보여준 다음에 고쳐.
```
