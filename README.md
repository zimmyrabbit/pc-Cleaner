# CleanSlate (pcClean)

C드라이브가 꽉 찬 Windows 10/11 PC를 정리하는 WinForms 도구.
Windows, 드라이버, 런타임, 제조사 필수 유틸은 지워지지 않게 막는 것이 최우선 요구사항이다.

![홈 화면](docs/home.png)

## 다른 PC에서 쓰기

```powershell
dotnet publish src/CleanSlate.UI/CleanSlate.UI.csproj -p:PublishProfile=laptop
```

`publish\CleanSlate.exe` 하나만 복사하면 된다. .NET 설치나 다른 파일은 필요 없다.
관리자 권한을 요청하고, 서명이 없는 exe라 SmartScreen 경고가 뜰 수 있다.
zip으로 옮겼으면 압축을 푼 뒤 실행한다. zip 안에서 바로 실행하면 그때마다 임시 폴더에 사본(약 60 MB)이 쌓인다.

## 화면

| 화면 | 하는 일 |
|---|---|
| 홈 | C드라이브 사용량, 정리하면 비는 공간, 전체 검사 |
| 프로그램 | 설치된 프로그램과 Store 앱을 크기순으로 보여주고 제거. "미리보기만"이 기본으로 켜져 있어 끄기 전에는 아무것도 지우지 않는다 |
| 캐시·임시 파일 | 임시 파일, 업데이트 파일(Windows, Adobe, 앱), 브라우저·개발 도구 캐시, Android 에뮬레이터, 최대 절전 모드, WinSxS(DISM), 휴지통. 지워도 다시 차는 항목은 이유를 함께 보여준다 |
| 큰 파일 | 10 MB 이상 파일. Windows, Program Files, ProgramData, AppData는 검사하지 않는다 |
| 폴더 분석 | 폴더별 용량(목록과 트리맵), 지난 검사와 비교 |
| 실행 기록 | `%LOCALAPPDATA%\CleanSlate\logs`의 기록 |
| 설정 | 밝은 화면, 프로그램 분류 규칙 편집 |

| 캐시·임시 파일 | 프로그램 |
|---|---|
| ![캐시·임시 파일 화면](docs/cleanup.png) | ![프로그램 화면](docs/programs.png) |
| **큰 파일** | **폴더 분석** |
| ![큰 파일 화면](docs/files.png) | ![폴더 분석 화면](docs/folders.png) |

화면 속 프로그램, 파일, 용량은 예시입니다.

## 안전장치

- 파일은 휴지통으로 옮긴다. 휴지통을 비워야 공간이 생기며, 비우기는 확인을 받은 뒤에만 한다. 비우면 되돌릴 수 없다.
- 예외: 다시 받을 수 있는 설치 파일(Windows·Adobe·앱 업데이트, Android 에뮬레이터 이미지)은 휴지통을 거치지 않고 바로 지운다. 확인 창에 그렇게 표시한다.
- 실행 중인 프로그램이 쓰는 파일은 남기고 어떤 프로그램인지 알려준다. 남은 임시 파일은 확인을 받은 뒤 PC를 다시 시작할 때 지우도록 예약할 수 있다.
- 캐시는 일부만 사라지면 깨질 수 있어, 사용 중인 하위 폴더는 통째로 남긴다.
- Windows가 업데이트를 설치하는 동안에는 업데이트 파일과 Windows 임시 폴더를 건너뛴다.
- `PathGuard`가 Windows 폴더, 드라이브 루트, 사용자 폴더 자체, Program Files 자체 등을 삭제 직전에 막는다.
- 프로그램 제거 전에 복원 지점과 선택 목록 CSV를 만들고, 실행 직전에 보호 여부를 다시 확인한다.
- vhdx(Docker/WSL), pagefile.sys, 받다가 멈춘 업데이트 파일은 표시만 한다.

## 개발

```powershell
dotnet test src/CleanSlate.Core.Tests/CleanSlate.Core.Tests.csproj
```

```powershell
dotnet run --project src/CleanSlate.UI/CleanSlate.UI.csproj
```

### 분류 규칙

기본 규칙은 `Data/protected-rules.json`이고 exe 안에 포함된다. 설정 화면에서 저장한 규칙은
`%LOCALAPPDATA%\CleanSlate\protected-rules.json`에 저장되어 기본 규칙 대신 쓰인다.

- `protected`: 선택할 수 없는 보호 목록
- `caution`: 선택할 수 있지만 주의로 표시
- `appxProtected`: Store 앱 보호 목록(Name 기준)
- `patterns`는 이름과 회사 이름에 대소문자 구분 없이 `*` 와일드카드로 맞춘다.
- 판정 순서: 구조적 보호(`SystemComponent=1`, `ParentKeyName`) → `protected` → `caution` → 삭제 가능
- 드라이버 이름은 한글 Windows에서 한글로 등록되므로 한글 패턴도 함께 넣는다.

### 구조

```
src/CleanSlate.Core/        검사, 분류, 제거, 용량 분석
src/CleanSlate.UI/          화면 (Pages/ 화면별, Controls/ 직접 그린 컨트롤, Theming/ 색)
src/CleanSlate.Core.Tests/  xUnit 테스트
Data/protected-rules.json   기본 분류 규칙
```
