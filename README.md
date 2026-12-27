# Hotzone Converter

Windows용 로컬 파일 변환 유틸리티. 탐색기에서 파일을 끌다가 **스페이스바를 한 번** 누르면 커서 주변에 원형 메뉴가 펼쳐지고, 원하는 형식 위에 놓으면 원본 옆에 새 파일이 생깁니다.

**[⬇ 설치 파일 내려받기 (Hotzone-Converter-Setup.zip)](https://github.com/addy-x/hotzone-converter/releases/latest/download/Hotzone-Converter-Setup.zip)** · [버전 기록](#버전-기록)

![파일을 끌면서 스페이스바를 누르면 나오는 원형 메뉴. 왼쪽은 글라스 라이트, 오른쪽은 글라스 다크이고 커서를 올린 PNG 칸이 주황색](docs/images/menu.png)

- 모든 처리는 내 PC 안에서만 합니다 (네트워크 전송 없음)
- 원본은 절대 수정하지 않습니다 (항상 새 파일)
- 이미지, PDF, 영상, 오디오, Office 문서, ZIP을 다룹니다 ([지원 변환](#지원-변환))

## 목차

1. [설치 · 업데이트 · 제거](#설치--업데이트--제거)
2. [사용법](#사용법)
3. [지원 변환](#지원-변환)
4. [명령줄 (hzc)](#명령줄-hzc)과 [Claude Code에서 쓰기](#claude-code에서-쓰기)
5. [환경설정](#환경설정)
6. [문제가 생기면](#문제가-생기면)
7. [버전 기록](#버전-기록)
8. [라이선스](#라이선스)
9. [개발](#개발)

## 설치 · 업데이트 · 제거

요구 사항: Windows 10/11 64비트. .NET을 따로 설치할 필요가 없습니다.

### 설치

1. [Releases](https://github.com/addy-x/hotzone-converter/releases/latest)에서 `Hotzone-Converter-Setup.zip`을 받아 압축을 풉니다. ([최신 버전 바로 받기](https://github.com/addy-x/hotzone-converter/releases/latest/download/Hotzone-Converter-Setup.zip))
2. `Hotzone-Converter-Setup.exe`를 실행하고 **확인**을 누릅니다. 관리자 권한은 필요 없습니다.
3. 끝나면 **예**를 눌러 켭니다. 트레이에 한 조각만 주황인 파란 원판 아이콘이 뜨면 동작 중입니다. 다음부터는 시작 메뉴에서 `Hotzone Converter`로 찾습니다.

- 처음 실행할 때 "Windows의 PC 보호"(SmartScreen) 창이 뜨면 **추가 정보 → 실행**을 누릅니다. 코드 서명을 하지 않은 앱이라 뜨는 경고입니다.
- 내 계정의 `%LOCALAPPDATA%\Programs\Hotzone Converter`에 설치됩니다.
- 앱을 처음 켜면 **Windows 시작 시 자동 실행**에 등록됩니다. 환경설정 → 일반에서 끌 수 있습니다.
- 영상 MP4·오디오 M4A 변환은 Windows 미디어 기능을 씁니다. Windows N 에디션은 [미디어 기능 팩](https://support.microsoft.com/ko-kr/topic/media-feature-pack-list-for-windows-n-editions-c1c6fffa-d052-8338-7a79-a4bb980a700a)을 설치하세요.

> 설치한 폴더 안의 DLL과 `tools\ffmpeg\ffmpeg.exe`는 풀린 채로 있습니다. 이미지 처리(libvips)와 FFmpeg가 LGPL 라이선스라서, 사용자가 그 부분을 다른 빌드로 바꿔 끼울 수 있게 하나로 묶지 않습니다.

### 업데이트

새 `Hotzone-Converter-Setup.exe`를 실행하면 됩니다. 앱을 먼저 끌 필요가 없습니다.

- 변환하는 중이면 끝날 때까지 기다립니다. 강제로 끄지 않습니다.
- 켜져 있었으면 새 버전으로 다시 켭니다. 설정, 작업 기록, 자동 실행은 쓰던 그대로입니다.
- 바꾸지 못하면 쓰던 버전이 그대로 남습니다. 까닭은 `%LOCALAPPDATA%\HotzoneConverter\setup.log`에 있습니다.
- 앱 폴더에 직접 넣은 파일은 남겨 둡니다. 바꿔 끼운 DLL이나 FFmpeg는 새 버전의 것으로 돌아가고, 쓰던 파일은 앱 폴더의 `replaced-files\`에 옮겨 둡니다.

지금 버전은 환경설정 왼쪽 아래에서 볼 수 있습니다. [Peddy](https://github.com/addy-x/peddy) 0.13.0 이상을 함께 쓰면 새 버전을 알려 주고, 누르면 업데이트까지 합니다.

### 압축을 풀어 쓰던 분 (0.3.0까지)

1. 트레이 아이콘 우클릭 → **종료**
2. 위의 **설치**대로 설치합니다. 설정과 작업 기록이 그대로 이어지고, 자동 실행도 설치한 쪽으로 옮겨집니다.
3. 새 앱이 잘 되면 예전 폴더(예: `C:\Tools\HotzoneConverter`)를 지웁니다. 설치 프로그램은 이 폴더를 지우지 않습니다.

예전 버전과 새 버전을 함께 켜면 메뉴가 두 번 뜹니다. 바탕 화면이나 작업 표시줄의 바로 가기가 예전 폴더를 가리키면 새로 만드세요.

### 설치하지 않고 쓰기

`HotzoneConverter-win-x64.zip`을 `C:\Tools\HotzoneConverter`처럼 **계속 둘 폴더**에 풀고 `HotzoneConverter.exe`를 실행합니다. exe만 따로 꺼내면 동작하지 않습니다. 업데이트할 때는 앱을 종료하고 새 zip을 같은 폴더에 덮어 풉니다.

### 제거

Windows 설정 → 앱 → 설치된 앱에서 **Hotzone Converter**를 제거합니다. 설정과 기록은 남습니다. 그것까지 지우려면 아래 두 폴더를 지웁니다.

- `%APPDATA%\HotzoneConverter` (설정)
- `%LOCALAPPDATA%\HotzoneConverter` (작업 기록, 로그, 개발용 FFmpeg)

설치하지 않고 썼다면 환경설정에서 **Windows 시작 시 자동 실행**을 끄고, 앱을 종료한 뒤 폴더를 지웁니다. 끄지 않고 폴더부터 지웠다면 작업 관리자 → 시작 앱에서 "HotzoneConverter"를 사용 안 함으로 바꾸면 됩니다.

### 조용한 설치

`Hotzone-Converter-Setup.exe /S`는 묻지 않고 설치합니다. [Peddy](https://github.com/addy-x/peddy) 같은 다른 프로그램이 업데이트할 때 씁니다. 종료 코드는 0 성공, 2 앱이 켜져 있어 못 함(변환이 7분 넘게 이어지거나 0.3.0 이하가 켜져 있음), 1 그 밖의 실패입니다. 0이 아니면 쓰던 버전이 그대로 있습니다.

## 사용법

1. 탐색기나 바탕 화면에서 파일(여러 개·폴더도 가능)을 끌기 시작합니다.
2. 끄는 중에 **스페이스바를 한 번** 누르면 커서 주변에 원형 메뉴가 펼쳐집니다. 한 번 더 누르면 닫힙니다.
3. 원하는 칸 위에 놓으면 변환이 시작되고, 화면 구석의 알림 창에서 진행률을 볼 수 있습니다.
4. 끝나면 알림 창의 **파일 열기 / 폴더 열기**로 결과를 바로 엽니다.

![변환 중, 완료, 실패를 보여 주는 알림 창. 왼쪽은 라이트, 오른쪽은 다크](docs/images/toast.png)

회전·반전은 **회전** 칸 위에 잠깐 머물면 메뉴가 목록으로 바뀌고, 그중 하나에 놓습니다. 커서를 가운데 파란 원(뒤로)으로 가져가면 원래 메뉴로 돌아갑니다.

결과 위치: 원본과 같은 폴더. 같은 이름이 있으면 `이름 (1).jpg`처럼 번호를 붙입니다. 여러 페이지 결과(PDF → JPG 등)는 원본 이름 폴더 안에 `이름_01.jpg`, `이름_02.jpg` …로 만듭니다.

## 지원 변환

| 끌어온 파일 | 할 수 있는 것 |
|---|---|
| 아무 파일·폴더 | ZIP 압축 (1개는 `이름.zip`, 여러 개는 `첫이름 외 N개.zip`) |
| ZIP | 압축 풀기 |
| 이미지 (JPG, PNG, WebP, AVIF, TIFF, GIF, BMP, SVG, HEIC*) | JPG, PNG, WebP, AVIF, TIFF, GIF, ICO, PDF, 용량 줄이기 |
| 이미지 (JPG, PNG, WebP, AVIF, TIFF) | 회전(오른쪽·왼쪽 90°, 180°), 좌우·상하 반전 → `이름_rotated.jpg`, `이름_flipped.jpg` |
| 이미지 여러 장, PDF 여러 개 | PDF로 합치기 |
| PDF | JPG, PNG (페이지별), TXT (텍스트 추출), 페이지별 PDF로 나누기 |
| Word·Excel·PowerPoint | PDF (Office 또는 LibreOffice가 설치된 경우), PPTX → JPG·PNG |
| 영상 (MP4, MOV, MKV, WebM, AVI) | MP4, GIF, MP3 |
| 오디오 (WAV, M4A, FLAC, OGG, MP3) | MP3, WAV, M4A |

\* HEIC는 디코더가 없는 환경에서 변환이 실패할 수 있습니다.

## 명령줄 (hzc)

앱 폴더의 `hzc.exe`로 드래그 없이 같은 변환을 할 수 있습니다. 결과 규칙(원본 옆 새 파일, 이름 충돌 시 번호)도 같습니다. 설치했다면 `%LOCALAPPDATA%\Programs\Hotzone Converter\hzc.exe`에 있습니다.

```
hzc actions 사진.heic                 할 수 있는 변환·도구 보기
hzc convert *.png --to webp           형식 변환 (와일드카드는 PowerShell에서 펼쳐서)
hzc merge 1.jpg 2.jpg 3.pdf           PDF 하나로 합치기
hzc rotate 사진.jpg --by right        회전 (right, left, 180)
hzc zip 보고서 폴더                    ZIP 압축
```

`hzc help`로 전체 명령을, `--json`으로 기계가 읽기 쉬운 결과를 볼 수 있습니다. 종료 코드는 0 성공, 1 일부 실패, 2 잘못된 사용법입니다.

### Claude Code에서 쓰기

Claude Code에게 "이 PNG들 WebP로 바꿔줘", "PDF 합쳐줘"처럼 말로 맡길 수 있습니다. PowerShell에서 한 번만 실행하세요.

```powershell
& "$env:LOCALAPPDATA\Programs\Hotzone Converter\hzc.exe" install-skill
```

스킬이 `%USERPROFILE%\.claude\skills\hotzone-convert`에 설치되고, 이후 Claude Code가 파일 변환 요청에 `hzc`를 씁니다. 앱을 업데이트한 뒤 다시 실행하면 스킬도 새 버전으로 바뀝니다.

## 환경설정

트레이 아이콘을 우클릭 → **환경설정…** (또는 아이콘 더블클릭)

| 메뉴 | 설정 |
|---|---|
| 일반 | 열기 방식 (커서 위치에 바로 / 핫존으로 가져가서), Windows 시작 시 자동 실행 |
| 모양 | 테마 (글라스 라이트 / 글라스 다크) |
| 핫존 | 핫존 모드일 때 모니터와 위치 (상하좌우·네 구석 8곳) |
| 알림 | 알림 창 보기, 완료 후 사라지기 (1·3·5·10초 / 안 사라짐), 모니터와 네 구석 위치 |
| 작업 기록 | 진행 중인 작업과 최근 100개 기록, 결과 열기 |

설정은 `%APPDATA%\HotzoneConverter\settings.json`, 작업 기록과 로그는 `%LOCALAPPDATA%\HotzoneConverter\`에 있습니다.

## 문제가 생기면

| 증상 | 확인할 것 |
|---|---|
| 스페이스를 눌러도 메뉴가 안 뜸 | 탐색기·바탕 화면에서 **끄는 중에** 눌렀는지 (다른 앱 위에서는 일부러 반응하지 않음). 관리자 권한으로 연 탐색기에서 끌면 동작하지 않습니다 |
| 메뉴가 두 번 뜸 | 0.3.0 이하가 함께 켜져 있음. 트레이에서 예전 아이콘을 우클릭해 종료하세요 |
| 설치나 업데이트를 못 함 | 앱 폴더를 열어 둔 터미널이 있으면 닫고 다시. 자세한 까닭은 `%LOCALAPPDATA%\HotzoneConverter\setup.log` |
| 영상·오디오 칸이 없음 | 앱 폴더에 `tools\ffmpeg\ffmpeg.exe`가 있는지 |
| MP4·M4A 변환 실패 | Windows N 에디션이면 미디어 기능 팩 설치 |
| 변환이 실패함 | 알림 창이나 환경설정 → 작업 기록의 **로그 보기** |

로그는 트레이 우클릭 → **로그 폴더 열기**(`%LOCALAPPDATA%\HotzoneConverter\hotzone.log`)에서 볼 수 있습니다. 문제를 알려 주실 때 이 파일을 함께 보내 주세요.

## 버전 기록

최신 버전이 위에 있습니다. 버전을 누르면 [변경 기록](CHANGELOG.md)에서 바뀐 점 전체와 올릴 때 할 일을 볼 수 있습니다. 설치 파일은 [Releases](https://github.com/addy-x/hotzone-converter/releases)에 있고, 0.3.0까지는 압축을 풀어 쓰는 zip만 있습니다.

| 버전 | 나온 날 | 바뀐 점 |
|---|---|---|
| [0.4.0](CHANGELOG.md#-040에서-달라진-점) | 2026-12-28 | 설치 파일로 설치·업데이트·제거, 원판 모양의 새 아이콘과 메뉴 그림, 앱이 하나만 켜짐 |
| [0.3.0](CHANGELOG.md#-030에서-달라진-점) | 2026-11-18 | 명령줄 도구 `hzc`, Claude Code에게 말로 맡기는 변환 스킬 |
| [0.2.0](CHANGELOG.md#-020에서-달라진-점) | 2026-11-01 | 이미지 회전·반전, 칸 전체를 고를 수 있는 원형 메뉴 |
| [0.1.1](CHANGELOG.md#-011에서-달라진-점) | 2026-11-01 | 세로로 찍은 JPEG의 변환 실패, 잘못 판별되던 m4a, 깨지던 ZIP 한글 이름을 고침 |
| [0.1.0](CHANGELOG.md#-010에서-달라진-점) | 2026-10-24 | 첫 버전. 원형 메뉴로 이미지·PDF·영상·오디오·ZIP·Office 변환, 알림 창과 작업 기록 |

## 라이선스

- 함께 쓰는 오픈소스와 라이선스 전문: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)
- **FFmpeg는 LGPL 빌드만** 쓰고, 별도 프로그램으로 실행만 합니다 (교체 가능).
- **H.264·AAC 인코딩은 Windows 내장 인코더만** 씁니다 (특허 라이선스가 Windows에 포함). x264·OpenH264 등은 쓰지 않습니다.
- PDFsharp는 6.2.4(MIT)에 고정합니다 (6.3부터 AGPL). Ghostscript(AGPL)는 쓰지 않습니다.
- Hotzone Converter 자체: [MIT 라이선스](LICENSE) © 2026 ADER. 함께 배포하는 FFmpeg·libvips 등은 각자의 라이선스를 따릅니다.

## 개발

필요: Windows 10/11, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

```powershell
dotnet build
dotnet test
dotnet run --project src/Hotzone.App
```

영상·오디오 변환을 개발 중에 쓰려면 FFmpeg LGPL 빌드의 `ffmpeg.exe`를 `%LOCALAPPDATA%\HotzoneConverter\ffmpeg\`에 둡니다. 배포 파일에는 `tools\ffmpeg\`에 함께 들어갑니다. `scripts\publish.ps1`이 시험을 돌리고 설치 파일과 zip을 `dist\`에 만듭니다.

```
src/
  Hotzone.App/          WPF 트레이 앱: 원형 패널, 핫존, 알림 창, 환경설정, 작업 기록
  Hotzone.Cli/          명령줄 도구 hzc
  Hotzone.Interop/      CsWin32: 저수준 마우스·키보드 훅(InputHook), 창 위치·스타일
  Hotzone.Setup/        설치·제거 프로그램 (앱 폴더 바꾸기와 되돌리기는 AppFolder.cs)
  Hotzone.Core/         형식 판별, [Converts] 간선 + 2단계 체인 레지스트리, OutputWriter, ConversionQueue
  Hotzone.Converters/   NetVips(이미지), PDFium(PDF), PDFsharp(PDF 만들기), FFmpeg(영상·오디오), ZIP, Office
tests/
  Hotzone.Tests/        단위 테스트 + 실제 이미지·PDF·영상 변환 테스트
```

변환기 추가는 클래스에 간선만 선언하면 됩니다. 버블 노출과 체인 경로는 레지스트리가 찾습니다.

```csharp
[Converts("pdf -> jpeg, png", Cost = 2)]
public sealed class PdfRenderConverter : IConverter { ... }
```

개발용 명령: `HotzoneConverter.exe --render-preview <폴더>` (테마별 패널·알림·환경설정 화면을 PNG로 저장), `--make-icon <경로>` (앱 아이콘 다시 만들기)

설계 문서는 [docs/design.md](docs/design.md)에 있습니다. 새 버전을 낼 때는 `Directory.Build.props`의 버전, CHANGELOG, 이 README의 버전 기록 표를 같은 버전으로 고칩니다. 이 README의 그림은 앱의 그리기 코드에 예시 값을 넣어 만든 것이라, 글꼴과 그림자가 실제 화면과 조금 다를 수 있습니다.
