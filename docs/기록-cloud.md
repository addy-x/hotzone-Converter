# 작업 기록: 클라우드에서 한 일

## 2026-12-27 설치 파일과 새 아이콘 (0.4.0, 브랜치 `setup-installer`, main 0228d88에서 시작)

Addy: "핫존컨버터도 뭔가 방법 없나 페디가 업데이트 가능하게 그리고 아이콘들도 좀 세련되게", "응, 설치 파일도", 아이콘은 "2안 원판". GitHub에 올릴지와 릴리스할지는 Addy가 정합니다.

**한 일**

- `src/Hotzone.Setup`: 설치 프로그램과 제거 프로그램. 같은 코드를 두 번 만듭니다(앱을 품으면 `Hotzone-Converter-Setup.exe`, 아니면 앱 폴더에 들어가는 `uninstall.exe`).
  - `AppFolder.cs`: 새 파일을 `Hotzone Converter.new`에 다 푼 다음 폴더 이름만 두 번 바꿉니다. 실패하면 되돌립니다. OS와 상관없는 코드라 `SetupTests.cs`가 어디서나 시험합니다.
  - `RunningApps.cs`: 켜져 있는 앱에 끝내 달라고 알리고 기다립니다. 강제로 끄지 않습니다.
  - `Entries.cs`: 설치된 앱 목록, 시작 메뉴, 자동 실행 옮기기.
- `src/Hotzone.Core/RunningApp.cs`: 앱과 설치 프로그램이 주고받는 신호(이름 있는 뮤텍스와 이벤트). **이름을 바꾸면 이미 깔린 앱을 알아보지 못합니다.**
- `src/Hotzone.App/App.xaml.cs`: 하나만 켜지기, 변환이 끝난 뒤 스스로 끝나기. 끝내기 전에 결과 알림을 볼 수 있게 3초 둡니다.
- `scripts/make-setup.ps1`: 앱 폴더로 설치 파일을 만듭니다. `publish.ps1`이 마지막에 부릅니다.
- 아이콘 2안(`icons-wheel` c9fd6af)을 합쳤습니다. 설치 파일은 `src/Hotzone.App/app.ico`를 같이 씁니다.

**정한 것**

- 설치 위치는 `%LOCALAPPDATA%\Programs\Hotzone Converter`. 설정(`%APPDATA%\HotzoneConverter`)과 기록(`%LOCALAPPDATA%\HotzoneConverter`)은 건드리지 않습니다.
- Memos, AI Battery, Peddy는 `install.ps1`을 부르지만 여기서는 C#으로 만들었습니다. .NET SDK는 어차피 필요하고, `Move-Item`이 폴더를 반만 옮기는 문제가 없고, PowerShell 실행 정책에 걸리지 않습니다.
- 변환 중이면 `/S`는 7분까지 기다립니다. Peddy가 설치 프로그램을 10분까지 기다리기 때문입니다. 넘으면 2로 끝나고 앱은 계속 켜져 있습니다.
- 0.3.0 이하는 끝내 달라는 신호를 모르고 변환 중인지도 알 수 없습니다. 그래서 끄지 않고, 트레이에서 종료해 달라고 알립니다(`/S`는 2).
- 켜져 있던 앱만 다시 켜고, 켜진 것을 확인한 다음 끝납니다. Peddy가 하나를 더 켜지 않게 하려는 것입니다.
- 자동 실행이 압축을 풀어 쓰던 곳을 가리키면 설치한 쪽으로 옮깁니다. 꺼 두었으면 켜지 않습니다. 예전 폴더는 지우지 않습니다.
- 앱 폴더에 사용자가 넣은 파일은 옮겨 가고, 바꿔 끼운 DLL이나 FFmpeg는 `replaced-files\<예전 버전>\`에 남깁니다. 설치한 파일의 목록은 `install-files.txt`입니다.
- 터미널이 앱 폴더를 열어 두고 있으면 Windows가 폴더 이름을 바꾸지 못하게 해서 업데이트가 안 됩니다. 이때도 쓰던 버전은 그대로입니다.
- 제거 프로그램은 자기 폴더를 지우려고 `%TEMP%\hotzone-uninstall-…`에 자신을 복사해 거기서 돕니다. 그 복사본(약 12MB)은 남고, Windows의 임시 파일 정리가 지웁니다.

**확인한 것** (리눅스)

- `dotnet test` 89개 통과. 파일이 1.5초·3초 잡힌 때, 끝까지 안 풀리는 때, 복사 중에 끊긴 때, 바꾸다 전원이 꺼진 때를 흉내 냈습니다.
- 앱의 C# 코드 전체가 진짜 WPF 참조로 컴파일됩니다. 클라우드에는 WPF의 XAML 빌드 도구가 없어 **진짜 앱은 만들지 못했습니다.**
- Wine에서 진짜 설치 파일을 돌렸습니다. 앱 자리에는 같은 신호를 쓰는 시험용 앱을 넣었습니다.
  - 처음 설치, 업데이트, 켜져 있을 때, 변환 중, hzc가 도는 중, 닫히지 않을 때(2), 0.3.0이 켜져 있을 때(2), 끊긴 설치 되돌리기, 사용자 파일, 제거, 설치 창과 제거 창 누르기
  - 진짜 `hzc.exe`가 새 위치에서 WebP 변환, PDF 합치기, ZIP, `install-skill`까지 됩니다.
  - Peddy(adf612d)의 `updates.py`와 `installer.py`에 아래 두 줄을 넣어, 받기부터 설치까지 끝까지 돌렸습니다. SHA-256이 다르면 설치하지 않습니다.

**확인한 것** (GitHub Actions의 진짜 Windows, `ci.yml`)

- `build`: 솔루션 전체를 빌드하고 89개 통과. 진짜로 잡은 파일 시험도 여기서 돕니다.
- `setup`: `publish.ps1`로 진짜 앱과 설치 파일(147MB)을 만들고, `--render-preview` 그림을 뽑고, `scripts/test-setup.ps1`을 돌립니다. 모두 통과했습니다.
  - 켜져 있는 진짜 0.3.0은 끄지 않고 2로 끝남. 종료하면 설치되고 자동 실행이 옮겨짐, 예전 폴더와 설정은 그대로
  - 진짜 앱이 하나만 켜짐, 켜진 채로 업데이트하면 스스로 닫혔다가 다시 켜짐
  - 파일이 1.5초·3초 잡히면 기다렸다가 성공, 끝까지 안 풀리면 1로 끝나고 쓰던 앱이 다시 켜짐
  - FFmpeg가 도는 중이면 끝난 다음 바뀜, `hzc` 변환, 제거

**못 본 것**: 사람이 봐야 하는 화면(설치 창, 메뉴, 트레이, 그림), 끌어 놓기, 앱에서 변환하는 중의 업데이트, 백신이나 회사 정책이 있는 PC.

### Peddy에서 바꿀 것

`peddy/updates.py`의 `APPS`에서 Hotzone Converter 항목에 세 가지를 더합니다. `installer.py`는 그대로 됩니다.

```python
        App("Hotzone Converter", "hotzone-converter", "끌어 놓으면 파일 형식을 바꿔요", "HotzoneConverter.exe",
            "HotzoneConverter", "hotzone.png", setup="Hotzone-Converter-Setup",
            mutex=r"Local\HotzoneConverter_SingleInstance", closes_itself=True))
```

- 0.4.0부터 `업데이트` 버튼이 나옵니다. 압축을 풀어 쓰는 0.3.0에는 지금처럼 `다운로드`만 나옵니다(설치된 앱 목록에 없어서).
- `installer.py`의 종료 코드 2 안내 "저장하지 못한 글이나 설정이 있는지 봐 주세요"는 Memos에 맞춘 말입니다. Hotzone Converter에는 "변환이 끝났는지 봐 주세요"가 맞습니다. `bubble.py`의 `hint`도 "저장하고 잠깐 닫아요" 대신 "변환이 끝나면 잠깐 닫아요"가 맞습니다.
- `README.md`의 "압축을 풀어 쓰는 Hotzone Converter는 이 버튼만 나옵니다"와 "Hotzone Converter는 압축을 풀어 쓰는 앱이라…"를 0.3.0 이하의 이야기로 고칩니다. `Finder`의 설명 글도 같습니다.
- 릴리스에 `Hotzone-Converter-Setup.zip`이 있어야 합니다. 없으면 Peddy가 받는 곳만 엽니다.

### Windows에서 할 일

노트북에서 합니다(어느 Windows PC에서 해도 같습니다). 하나씩, 낮은 우선순위로 합니다.

**빌드하지 않고 확인하기.** PR의 Checks → `setup` 실행 화면 아래 Artifacts에서 `hotzone-setup`을 받으면 설치 파일과 그림(`preview`)이 들어 있습니다(GitHub 로그인 필요, 7일 동안). 이때는 .NET SDK가 필요 없습니다. 1과 2를 건너뛰고, 0.3.0만 `C:\Tools\HotzoneConverter`에 풀어 3부터 합니다. 5의 숫자 확인은 GitHub에서 이미 통과했으니 켜져 있을 때와 변환 중일 때만 보면 됩니다. 직접 빌드하려면 1부터 합니다.

1. **준비.** `dotnet --list-sdks`에 8.0이 있어야 합니다(더 새것만 있으면 시험이 안 돕니다). 없으면 설치하기 전에 Addy에게 묻습니다. FFmpeg와 그 라이선스 글은 공개된 0.3.0 zip에 든 것을 씁니다. 그 zip은 4번의 "압축을 풀어 쓰던 0.3.0"으로도 씁니다.
   ```powershell
   (Get-Process -Id $PID).PriorityClass = 'BelowNormal'
   dotnet --list-sdks
   git clone -b setup-installer https://github.com/addy-x/hotzone-converter hotzone-converter     # 이미 있으면 git fetch 다음 git switch setup-installer
   cd hotzone-converter
   $run = (Get-ItemProperty HKCU:\Software\Microsoft\Windows\CurrentVersion\Run).HotzoneConverter
   $before = if ($run) { Split-Path $run.Trim('"') } else { 'C:\Tools\HotzoneConverter' }; $before     # 쓰던 0.3.0이 있는 곳
   if (-not (Test-Path "$before\HotzoneConverter.exe")) {     # 이 PC에 없으면 받아서 푼다
     $ProgressPreference = 'SilentlyContinue'
     Invoke-WebRequest https://github.com/addy-x/hotzone-converter/releases/download/v0.3.0/HotzoneConverter-win-x64.zip -OutFile "$env:TEMP\hz-0.3.0.zip" -UseBasicParsing
     $before = 'C:\Tools\HotzoneConverter'; Expand-Archive "$env:TEMP\hz-0.3.0.zip" $before
   }
   $ff = "$env:TEMP\hz-ffmpeg"; New-Item -ItemType Directory -Force $ff | Out-Null
   Copy-Item "$before\tools\ffmpeg\ffmpeg.exe" $ff; Copy-Item "$before\licenses\FFmpeg-LICENSE.txt" "$ff\LICENSE.txt"
   ```
2. **시험과 빌드.** `publish.ps1`이 시험을 먼저 돌립니다(진짜로 잡은 파일 시험 포함). GPL FFmpeg이거나 라이선스 글이 빠지면 멈춥니다.
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts\publish.ps1 -FfmpegDir $ff
   Get-ChildItem dist\*.zip | Select-Object Name, Length
   dist\HotzoneConverter\HotzoneConverter.exe --render-preview "$env:TEMP\hz-preview"
   ```
   - [ ] 시험이 모두 통과하고 `dist`에 zip 두 개가 생긴다
   - [ ] `hz-preview`의 패널, 알림, 회전 목록, 설정, 그림 표가 시안과 같다
3. **백업.** 쓰던 0.3.0이 있으면 트레이에서 종료한 다음 합니다. 쓴 적이 없는 PC면 설정 폴더가 없으니 건너뜁니다.
   ```powershell
   $b = "$HOME\hotzone-backup"; New-Item -ItemType Directory $b | Out-Null
   Copy-Item "$env:APPDATA\HotzoneConverter" "$b\Roaming" -Recurse
   New-Item -ItemType Directory "$b\Local" | Out-Null; Copy-Item "$env:LOCALAPPDATA\HotzoneConverter\*.json", "$env:LOCALAPPDATA\HotzoneConverter\*.log" "$b\Local"
   reg export "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" "$b\Run.reg" /y
   ```
4. **옮겨 오기.** `$before`의 0.3.0을 켜고(처음이면 설정을 하나 바꾸고 파일도 하나 변환해 두고) `dist\Hotzone-Converter-Setup.exe`를 더블클릭합니다.
   - [ ] 회사에서 관리하는 PC라면 서명 없는 설치 파일을 막지 않는다. 막으면 돌아가지 말고 Addy에게 알린다
   - [ ] 관리자 권한을 묻지 않고, 예전 버전을 트레이에서 종료해 달라는 창이 나온다. 종료하고 [다시 시도]를 누르면 이어서 설치하고 새 버전을 켠다
   - [ ] "설치된 앱"에 `Hotzone Converter 0.4.0`이 새 아이콘으로 나오고, 시작 메뉴에서 찾아진다
   - [ ] 설정과 작업 기록이 그대로다. 자동 실행이 새 위치를 가리킨다. 예전 폴더가 그대로 있다
   - [ ] 시작 메뉴에서 한 번 더 켜면 아이콘이 늘지 않고 환경설정이 열린다
   - [ ] 파일을 끌어 메뉴를 열고 변환이 된다. 영상 변환도 된다
5. **업데이트.** 같은 설치 파일을 `/S`로 다시 설치하면 됩니다.
   ```powershell
   $setup = (Resolve-Path dist\Hotzone-Converter-Setup.exe).Path; $app = "$env:LOCALAPPDATA\Programs\Hotzone Converter"
   # Start-Process -Wait는 다시 켜진 앱까지 기다려서 끝나지 않는다
   function Update { $p = Start-Process $setup /S -PassThru; $null = $p.Handle; $p.WaitForExit(); "종료 코드 $($p.ExitCode)"; Get-Content "$env:LOCALAPPDATA\HotzoneConverter\setup.log" -Encoding UTF8 -Tail 4 }
   function Hold($file, $ms) { Start-Process powershell -WindowStyle Hidden "-Command `"`$f = [IO.File]::Open('$app\$file', 'Open', 'Read', 'Read'); Start-Sleep -Milliseconds $ms; `$f.Close()`""; Start-Sleep 1 }
   Update
   ```
   - [ ] 켜져 있던 앱이 닫혔다가 다시 켜진다(0). 종료해 두고 하면 켜지지 않는다
   - [ ] 긴 영상을 변환하는 중에 `Update`: 트레이에서 안내가 나오고, 변환이 끝난 다음 바뀐다
   - [ ] `Hold tools\ffmpeg\ffmpeg.exe 2500; Update`와 `Hold tools\ffmpeg\ffmpeg.exe 4000; Update`: 잠깐 기다렸다가 0
   - [ ] `Hold tools\ffmpeg\ffmpeg.exe 60000; Update`: 1로 끝나고, 쓰던 앱이 다시 켜지고, `Programs`에 `.new`나 `.old` 폴더가 남지 않는다
6. **hzc와 스킬.**
   ```powershell
   & "$app\hzc.exe" check; & "$app\hzc.exe" install-skill
   ```
   - [ ] 새 Claude Code 세션이 새 위치의 `hzc`를 찾는다
7. **아이콘.**
   - [ ] 트레이: 배율 100·125·150·200%, 밝은 작업 표시줄과 어두운 작업 표시줄
   - [ ] 끌 때 올린 칸이 주황으로 바뀌고, 회전·반전 목록의 그림과 글자 간격이 맞다
   - [ ] 알림 창의 닫기 X는 그림 사이 빈 곳을 눌러도 닫힌다
   - [ ] 고대비 모드를 켜고 앱을 다시 켰을 때 그림이 보인다
   - [ ] 0.3.0 때의 작업 기록에도 그림이 나온다
8. **Peddy의 업데이트 버튼.** 위의 "Peddy에서 바꿀 것"을 넣은 Peddy로, 이 앱의 릴리스가 나온 다음에 봅니다.
9. **제거.** 설정 → 앱에서 제거합니다.
   - [ ] 앱이 닫히고 목록, 시작 메뉴, 자동 실행, 폴더에서 사라진다. 설정과 기록은 남는다
   - [ ] 다시 설치하면 설정이 이어진다

되돌리기: 제거한 다음 `reg import "$b\Run.reg"`를 하고 예전 폴더의 0.3.0을 켭니다. 예전 폴더와 백업은 Addy가 괜찮다고 할 때까지 지우지 않습니다.

**남은 일**

- [ ] 위의 Windows 확인
- [ ] Addy 최종 검토, 그다음 push와 릴리스(태그 `v0.4.0`, zip 두 개)
- [ ] 다른 PC에 아직 올리지 않은 `PROJECT.md`가 있으면 이 기록을 거기에 합치기
