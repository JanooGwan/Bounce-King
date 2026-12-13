# Bounce King · 하늘 원정

새벽 성채에서 일식의 제단까지 오르는 2.5D 플랫폼 게임이다. 공이 발판에 닿으면 자동으로 튀어 오른다. 공중에서 한 번 더 점프해 별을 모으고 깃발이 있는 발판에 착지하자. 화면 아래로 떨어지거나 빨간 가시에 닿으면 같은 코스에서 즉시 재도전할 수 있다.

<img src="docs/home.png" width="240" alt="시작 화면"> <img src="docs/play.png" width="240" alt="새벽 성채"> <img src="docs/night.png" width="240" alt="달빛 탑">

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

공과 점프 버튼이 빨간색일 때 공중 점프를 쓸 수 있다. 한 번 쓰면 공이 푸른색으로 바뀌고, 착지하면 다시 빨간색으로 돌아온다.

| 표시 | 통과 방법 |
| --- | --- |
| 청록색으로 나뉜 발판 | 아래에서 위로 통과한 뒤 내려오면서 착지한다. |
| 금테가 있는 짙은 남색 발판 | 아랫면과 옆면이 막혀 있다. 옆으로 빠져서 발판보다 높이 올라간 뒤 안쪽으로 이동한다. 머리를 부딪혀도 점프가 충전되지 않는다. |
| 위쪽 화살표 두 개 | 정점 근처에서 공중 점프를 쓴다. |
| 좌우 화살표 | 움직이는 발판의 위치를 보고 착지한다. |
| 주황색 점선 | 한 번 밟으면 무너진다. |
| 빨간 가시 | 가시를 피해 반대쪽에 착지한다. |

## 코스와 기록

새벽 성채, 벚꽃 노을, 비취 폭포, 달빛 탑, 오로라 빙하, 일식의 제단에 각각 10개 코스가 있다. 코스당 별은 3개이며, 별을 놓쳐도 완주하면 다음 코스가 열린다. 최고 별 수와 최단 시간은 각각 저장한다. 새 캠페인은 광고나 인터넷 연결을 기다리지 않는다.

Unity는 PlayerPrefs의 `BounceKing.Sky.v1`에, Windows 실행판은 `%LOCALAPPDATA%\BounceKing\sky-v1.txt`에 진행 상황을 저장한다. 두 실행판의 기록은 별개다.

## 3D 화면과 모바일 렌더링

이동과 충돌은 한 평면에서 계산한다. [TempleModels.cs](Assets/Sky/TempleModels.cs)에서 공, 발판, 별, 가시와 천구의 고리을 입체 메시로 만든다. [Temple.cs](Assets/Sky/Temple.cs)는 시선을 아래로 14도 기울인 직교 투영에 맞춰 물체를 배치한다. 지역마다 세로 파노라마를 따라 시점이 올라간다. 안개와 불씨는 원경과 다른 속도로 흐른다.

- Unity에서는 [UnityTemple.cs](Assets/Sky/UnityTemple.cs)가 원경, 3D 물체, 조작 화면을 메시 3개로 묶는다. 공 표면의 방향에 따라 지역별 반사 텍스처를 읽고 가까운 발판의 정점에만 공의 붉은빛과 푸른빛을 더한다. 실시간 그림자, HDR, MSAA는 사용하지 않는다. 화면에서 멀어진 발판은 그리지 않는다.
- 모바일에서는 Unity가 보고한 메모리가 3,000MB 미만이면 30 FPS, 그 외에는 60 FPS를 목표로 한다. 실제 기기에서 검증할 때는 가시가 많은 후반 코스, 장시간 발열, 화면 안전 영역과 이동 중 동시 터치를 확인한다.
- Windows 실행판의 [TempleRaster.cs](Tools/TempleRaster.cs)는 같은 삼각형을 CPU에서 깊이 검사하며 그린다. 월드가 바뀔 때 현재 지역의 원경만 화면 폭에 맞춰 저장하고, 공과 발판에 Unity와 같은 재질 좌표를 적용한다. Windows에서 측정한 시간은 휴대폰의 GPU 성능과 별개다.

## 수정과 검증

- [Course.cs](Assets/Sky/Course.cs)의 경로에서 0~6은 왼쪽부터 오른쪽까지 점선 발판의 위치다. A~G는 같은 위치의 실선 발판이다. 예를 들어 `3D`에서는 중앙 점선 발판을 밟고 바로 위의 실선 발판을 옆으로 돌아 올라간다.
- [Run.cs](Assets/Sky/Run.cs)는 초당 120번 물리 계산을 진행한다. [Game.cs](Assets/Sky/Game.cs)와 [View.cs](Assets/Sky/View.cs)는 Unity와 Windows에서 함께 사용한다.
- [Check.cs](Tools/Check.cs)는 이동과 점프 입력으로 모든 코스에서 별 3개를 모아 완주하고, 낙사와 가시, 점프 충전, 재시도, 기록을 확인한다. [Smoke.cs](Tools/Smoke.cs)는 Windows에서 화면과 버튼을 검사한다.
- [Art.cs](Tools/Art.cs)로 제목과 한글 조작 화면을 그린다. 수정한 뒤 맑은 고딕, Arial, Times New Roman이 설치된 Windows에서 `.\Tools\build.ps1 -Art`로 다시 만든다. 이때 [Materials.cs](Tools/Materials.cs)가 [첫 세 지역](Assets/Resources/Sky/TempleSkies.png)과 [뒤 세 지역](Assets/Resources/Sky/TempleDusk.png)의 풍경을 이용해 [공과 금속의 재질](Assets/Resources/Sky/Relics.png)도 다시 굽는다. [원경 생성 기록](docs/landscapes.md)을 참고한다.
- `.\Tools\build.ps1 -ProfileFrames`로 540×960 화면을 180회 그려 프레임 간격과 갱신·그리기 시간을 측정한다. 실제 모니터 출력과 오디오 시간은 포함하지 않는다.
