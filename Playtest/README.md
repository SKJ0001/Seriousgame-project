# 무지개 수면 아래

## 처음 실행하기

1. GitHub 초대를 받은 계정으로 로그인하고 초대를 수락합니다.
2. [저장소](https://github.com/SKJ0001/Seriousgame-project)에서 **Code → Open with GitHub Desktop → Clone**을 선택합니다. 터미널에서는 `git clone https://github.com/SKJ0001/Seriousgame-project.git`을 실행해도 됩니다.
3. Unity Hub에서 **6000.6.8f1** 에디터를 설치합니다. **Projects → Add → Add project from disk**에서 복제한 저장소 안의 **Playtest/RainbowPlaytest** 폴더를 선택해 엽니다.
4. 첫 임포트가 끝나면 Unity의 Project 창에서 **Assets/Playtest/Scenes/FirstPlay.unity**를 더블클릭하고 상단 **▶ Play**를 누릅니다.

최종 아트는 시작 씬에 연결되어 있습니다. 별도 패키지 임포트나 Inspector 설정은 필요 없습니다. 양철 과자 상자를 건지면 이름을 확정할 때까지 기름막이 보이고, 확정하면 독백과 함께 기름막이 벗겨집니다. [아트 적용과 확인 방법](docs/ART_INTEGRATION.md)

## 함께 수정하기

GitHub Desktop에서 main을 선택하고 **Fetch origin** 후 업데이트가 있으면 **Pull origin**을 누릅니다. **Current Branch → New Branch**로 작업용 브랜치를 만들고 수정합니다. 작업을 커밋한 뒤 **Publish branch**로 올리고 main을 대상으로 Pull Request를 엽니다. 같은 Unity 씬을 수정할 때는 팀원끼리 먼저 담당자를 정해주세요.
