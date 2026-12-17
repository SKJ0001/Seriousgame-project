# 무지개 수면 아래 · 아트 전달본 v6.8

[Unity 통합 패키지](UnityPackage/RainbowSurface_Art_v6.8.unitypackage) · [본편 연결 가이드](Integration/README.md) · [36개 선택표](Data/Choices36.csv) · [배치 좌표](Data/LayoutV2.json)

이 폴더는 별도 시연용 v6.8 원본이다. 본편은 [FirstPlay 실행 안내](../README.md)에 따라 실행하면 최종 아트가 자동으로 적용된다. 본편의 수정 내역과 확인 방법은 [아트 연동 가이드](../docs/ART_INTEGRATION.md)를 참고한다.

> **시연은 별도 Unity 프로젝트에서 연다.** 통합 패키지에는 본편과 경로가 같은 파일이 194개 있다. `RainbowPlaytest`에 전체 패키지를 임포트하면 기존 파일을 덮어쓸 수 있다.

## 시연 실행

1. 위 패키지 링크에서 **Download raw file**로 파일 하나를 받는다. 구버전 설치는 필요 없다.
2. 별도 Universal 3D 프로젝트를 만든다. 아트 검증 환경은 Unity 6000.6.12f1, URP 17.6.0, Input System 1.20.1, Unity UI 2.6.0, Linear 색 공간이다. Active Input Handling은 Input System Package (New)로 설정한다.
3. Assets → Import Package → Custom Package에서 통합본을 가져온다. 별도 시연 프로젝트에서만 **Rainbow → 0. 프로젝트 설정 (VNTG 연결)** 을 실행한다.
4. `Assets/SurfaceV2/SurfaceV2.unity`를 열고 Game 뷰를 16:9로 맞춘 뒤 Play를 누른다. Space로 모노클을 착탈하고 A·D로 회전한다. W로 내려다보고 S로 돌아온다.

## 화면 확인

| 일반 모노클 | 명명과 세척 |
|---|---|
| [![수면 아래의 도시](Preview/Monocle.png)](Preview/Monocle.png) | [![가족사진 명명](Preview/Naming.png)](Preview/Naming.png) |
| [수중 글자와 수면](Preview/Monocle.png) | [세척 중 독백](Preview/Wash.png) · [배치 완료](Preview/Layout.png) |

- [오프닝 영상](Preview/Opening.mp4)과 [기름막 12종](Preview/Oil12.png)을 확인할 수 있다.
- 알은 [첫 번째](Preview/Kick-1.png), [두 번째](Preview/Kick-2.png), [세 번째](Preview/Kick-3.png) 태동에서 서로 다른 곳이 부푼다. [모노클 화면](Preview/Kick-Lens.png)에서는 막의 이름 아래로 아기의 기호가 움직인다.
- 장례는 같은 시점의 [맨눈](Preview/Surface.png)과 [모노클](Preview/Underwater.png)을 비교한다. [침강 마지막 컷](Preview/Descent.png)에서는 손이 빈사람을 받쳐 내려간다.

## 구성과 검증 범위

- [Source](Source/)에 편집용 Blender 사본과 검토용 코드·셰이더를 담았다. 런타임 파일과 Unity 메타데이터는 통합 패키지에 포함되어 있다. 소스 폴더를 Assets에 다시 복사하면 클래스가 중복된다.
- [v6.8 검증 기록](QA/Monocle.md)은 8방향 렌더와 세 선택 경로의 시야 전환을 다룬다. [패키지 목록](QA/Assets.tsv)은 파일 578개와 폴더 76개의 경로, GUID, 해시를 담고 있다.
- 오프닝 영상, 기름막·태동·장례 참고 컷과 [이전 검증 자료](QA/v6.7/)는 v6.7에서 가져왔다. [Play 완주 기록](QA/v6.7/result.txt)은 v6.7 시연 한 경로의 결과다. v6.8 본편 적용이나 빌드 검증은 포함하지 않는다.
- [라이선스와 출처](Licenses/)를 함께 유지한다. [SHA256SUMS.txt](SHA256SUMS.txt)로 전달 파일을 대조할 수 있다.
