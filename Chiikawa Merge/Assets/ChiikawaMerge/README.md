# Chiikawa Merge WebGL MVP

## 최초 설치

1. Unity 6.0.80f1에서 프로젝트를 연다.
2. 스크립트 컴파일이 끝나면 `Tools > Chiikawa Merge > Install or Refresh MVP`를 실행한다.
3. 생성된 `Assets/ChiikawaMerge/Scenes/TitleScene.unity`를 열고 Play로 확인한다.

설치 메뉴는 드롭 아이템 임포트 설정, 11개 드롭 아이템 데이터, 게임 규칙, 물리 프리팹, 두 씬, Build Settings와 WebGL 설정을 생성한다. 같은 메뉴를 다시 실행하면 해당 생성물을 최신 기본값으로 갱신한다.

## 보드 테마

로비에서 `THEMES`를 열고 양쪽 화살표로 배경과 상자를 미리 본다. 사용할 수 있는 테마에서 `APPLY`를 누르면 선택이 저장된다. 잠긴 테마에는 현재 최고 점수와 필요 점수가 표시된다.

새 스킨은 Project 창의 `Create > Chiikawa Merge > Board Theme`로 만든다. 고유한 `Theme Id`, 표시 이름, 배경 및 상자 스프라이트, 상자 불투명도와 해금 점수를 지정한 뒤 `Data/ThemeCatalog.asset`의 Themes 배열에 추가한다. 첫 항목은 처음부터 열려 있다. 저장된 선택은 Theme Id로 찾으므로 출시 후에는 이 값을 유지한다.

## 닉네임과 랭킹

Node.js 24와 npm을 설치한 뒤 Unity에서 `Tools > Chiikawa Merge > Ranking Server`를 연다. Play Mode 서버를 로컬 D1으로 선택하고 **로컬 D1 준비 및 Worker 시작**을 누른다. 연결을 확인한 다음 TitleScene에서 Play한다.

itch.io용 빌드 전에는 같은 메뉴에서 운영 Worker의 HTTPS 주소를 저장한다. D1 생성과 Worker 배포 절차는 [랭킹 서버 안내](../../../leaderboard/README.md)에 있다.

## WebGL 빌드

1. `File > Build Profiles`에서 Web 플랫폼을 선택한다.
2. `Switch Platform` 후 `Build`를 선택한다.
3. 결과 폴더를 Gzip 파일을 제공할 수 있는 HTTP(S) 정적 서버에 업로드한다.
4. Chrome, Edge, Firefox, Safari 및 모바일 브라우저에서 입력, 탭 전환, 새로고침 후 최고 점수를 확인한다.

로컬 빌드 파일을 `file://`로 직접 열면 압축 리소스와 IndexedDB가 정상 동작하지 않을 수 있다. 브라우저 데이터 삭제 또는 시크릿 모드에서는 최고 점수와 설정이 유지되지 않을 수 있다.

## 검수

- `Window > General > Test Runner > EditMode`에서 `UsagiGame.Tests`를 실행한다.
- 9:16, 9:19.5, 9:20 및 넓은 데스크톱 Game View에서 상자 벽과 바닥, HUD가 모두 보이는지 확인한다.
- 같은 단계 3개 동시 접촉, 연쇄 합체, 11단계 두 개 제거, 1초 넘침, UI 위 입력, 멀티터치와 탭 포커스 상실을 수동 확인한다.
