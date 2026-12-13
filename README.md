# Bounce King · 하늘 원정

왕관을 쓴 공이 발판을 밟으면 자동으로 튀어 오른다. 공중에서 한 번 더 점프해 별을 모으고 체크무늬 발판에 착지하자. 화면 아래로 떨어지거나 빨간 가시에 닿으면 같은 코스에서 즉시 재도전할 수 있다.

<img src="docs/home.png" width="240" alt="시작 화면"> <img src="docs/play.png" width="240" alt="구름 초원"> <img src="docs/night.png" width="240" alt="달빛 탑">

## 실행

- Unity Hub에서 이 폴더를 Unity 2022.3.16f1로 열고 [SkyCampaign](Assets/Scenes/SkyCampaign.unity) 씬에서 Play를 누른다. 새 캠페인이 빌드 첫 씬이다. 원작은 StartGame 씬에서 따로 실행할 수 있다.
- Windows에서는 PowerShell에서 `.\Tools\build.ps1`을 실행하면 검증 후 `Builds\BounceKing.exe`가 만들어진다. .NET Framework 4.x의 C# 컴파일러와 Windows Forms를 사용한다. 그림과 효과음이 실행 파일에 들어 있다.

| 조작 | 모바일 | PC |
| --- | --- | --- |
| 이동 | 왼쪽 또는 오른쪽 버튼을 누르고 있기 | ← → 또는 A D |
| 공중 점프 | 이동 버튼 밖을 한 번 탭 | Space 또는 클릭 |
| 일시 정지와 복귀 | 우측 상단 버튼 또는 뒤로 가기 | Esc |
| 재도전 | 결과 화면의 다시 도전 | R |
| 선택한 동작 실행 | 버튼 탭 | Enter 또는 Space로 시작, 계속, 다음 코스 |

공에 흰 테두리가 있고 점프 버튼이 노란색일 때 공중 점프를 쓸 수 있다. 착지하면 다시 충전된다. 위쪽 화살표 두 개가 붙은 높은 발판은 공이 정점에 닿을 때 점프하면 오르기 쉽다. 좌우 화살표가 있는 파란 발판은 움직인다. 금이 간 주황 발판은 한 번 밟으면 사라진다. 빨간 발판의 가시가 없는 쪽은 안전하다.

## 코스와 기록

구름 초원, 벚꽃 노을, 비취 폭포, 달빛 탑, 오로라 빙하, 별의 왕국에 각각 10개 코스가 있다. 코스당 별은 3개이며, 별을 놓쳐도 완주하면 다음 코스가 열린다. 최고 별 수와 최단 시간은 각각 저장한다. 새 캠페인은 광고나 인터넷 연결을 기다리지 않는다.

Unity는 PlayerPrefs의 `BounceKing.Sky.v1`에, Windows 실행판은 `%LOCALAPPDATA%\BounceKing\sky-v1.txt`에 진행 상황을 저장한다. 두 실행판의 기록은 별개다.

## 수정과 검증

- [Course.cs](Assets/Sky/Course.cs)의 경로에서 숫자 0~6은 왼쪽부터 오른쪽까지의 발판 위치다. 앞에서부터 시작점과 도착점까지 읽는다. 높이와 특수 발판은 코스 번호와 순서에 따라 고정된다.
- [Run.cs](Assets/Sky/Run.cs)는 초당 120번 물리 계산을 진행한다. [Game.cs](Assets/Sky/Game.cs)와 [View.cs](Assets/Sky/View.cs)는 Unity와 Windows에서 함께 사용한다.
- [Check.cs](Tools/Check.cs)는 이동과 점프 입력으로 모든 코스에서 별 3개를 모아 완주하고, 낙사와 가시, 점프 충전, 재시도, 기록을 확인한다. [Smoke.cs](Tools/Smoke.cs)는 Windows에서 화면과 버튼을 검사한다.
- 배경은 생성한 그림 6개를 한 장에 담았다. 공과 발판, 버튼은 [Art.cs](Tools/Art.cs)로 그린다. 그림을 수정한 뒤 맑은 고딕과 Arial Black이 설치된 Windows에서 `.\Tools\build.ps1 -Art`로 다시 만든다.
