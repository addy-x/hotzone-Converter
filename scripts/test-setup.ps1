<#
진짜 Windows에서 설치 파일을 시험한다: 0.3.0에서 옮겨 오기, 업데이트, 잡힌 파일, 변환 중, 제거. CI가 돌린다.
이 계정에 진짜로 설치하고 지운다. 쓰던 Hotzone Converter가 있는 PC에서는 먼저 백업하고, -Force를 붙여야 돈다.
사용: powershell -ExecutionPolicy Bypass -File scripts\test-setup.ps1 -Old <0.3.0을 푼 폴더> [-Setup dist\Hotzone-Converter-Setup.exe] [-Force]
#>
param([Parameter(Mandatory)][string]$Old, [string]$Setup = "dist\Hotzone-Converter-Setup.exe", [switch]$Force)
$ErrorActionPreference = "Stop"
if (-not $env:CI -and -not $Force) { throw "이 계정에 설치했다가 지웁니다. 그래도 하려면 -Force를 붙이세요." }

$Setup = (Resolve-Path $Setup).Path
$programs = "$env:LOCALAPPDATA\Programs"
$app = "$programs\Hotzone Converter"
$exe = "$app\HotzoneConverter.exe"
$oldExe = Join-Path (Resolve-Path $Old).Path "HotzoneConverter.exe"
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$entryKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Hotzone Converter"
$link = Join-Path ([Environment]::GetFolderPath("Programs")) "Hotzone Converter.lnk"
$log = "$env:LOCALAPPDATA\HotzoneConverter\setup.log"
$settings = "$env:APPDATA\HotzoneConverter\settings.json"
$version = ([xml](Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot "..\Directory.Build.props"))).SelectSingleNode("//Version").InnerText
$script:bad = 0

function Check([string]$what, [bool]$ok) {
    if ($ok) { Write-Host "  통과  $what" } else { $script:bad++; Write-Host "  실패  $what" -ForegroundColor Red }
}
function Step([string]$name) { Write-Host "`n== $name" }
# Start-Process -Wait는 설치 프로그램이 다시 켠 앱까지 기다리므로 쓰지 않는다
function Start-Setup { $p = Start-Process $Setup "/S" -PassThru; $null = $p.Handle; $p }
function Wait-Setup($p) { if (-not $p.WaitForExit(180000)) { throw "설치 프로그램이 3분 안에 끝나지 않음" }; $p.ExitCode }
function Get-Apps { @(Get-Process HotzoneConverter -ErrorAction SilentlyContinue) }
function Test-On {
    $m = $null
    if ([Threading.Mutex]::TryOpenExisting("Local\HotzoneConverter_SingleInstance", [ref]$m)) { $m.Dispose(); return $true }
    $false
}
function Wait-Until([scriptblock]$what, [int]$seconds = 30) {
    $until = (Get-Date).AddSeconds($seconds)
    while (-not (& $what)) { if ((Get-Date) -gt $until) { return $false }; Start-Sleep -Milliseconds 200 }
    $true
}
function Test-Leftover { [bool](Get-ChildItem $programs -Directory | Where-Object Name -like "Hotzone Converter.*") }
function Get-Startup { (Get-ItemProperty $runKey -ErrorAction SilentlyContinue).HotzoneConverter }

Step "0.3.0에서 옮겨 오기"
Start-Process $oldExe
Check "0.3.0이 켜지고 자동 실행에 등록됨" (Wait-Until { (Get-Startup) -eq "`"$oldExe`"" })
New-Item -ItemType Directory -Force (Split-Path $settings) | Out-Null
'{ "Theme": "GlassDark", "LaunchAtStartup": true, "ToastDismissSeconds": 10 }' | Set-Content $settings -Encoding UTF8
$before = Get-Content -Raw $settings
Check "켜져 있으면 2로 끝남" ((Wait-Setup (Start-Setup)) -eq 2)
Check "0.3.0이 그대로 켜져 있고 아무것도 설치되지 않음" ((Get-Apps).Count -eq 1 -and -not (Test-Path $app) -and -not (Test-Leftover))
Get-Apps | Stop-Process -Force     # 사람이 트레이에서 종료한 셈
Wait-Until { (Get-Apps).Count -eq 0 } | Out-Null
Check "종료하면 설치됨" ((Wait-Setup (Start-Setup)) -eq 0)
$entry = Get-ItemProperty $entryKey
Check "설치된 앱에 $version, 위치가 맞음" ($entry.DisplayVersion -eq $version -and $entry.InstallLocation -eq $app -and (Test-Path $exe))
Check "exe의 버전도 $version" ((Get-Item $exe).VersionInfo.ProductVersion.Split("+")[0] -eq $version)
Check "시작 메뉴에 있음" ((New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -eq $exe)
Check "자동 실행이 새 위치로 옮겨짐" ((Get-Startup) -eq "`"$exe`"")
Check "예전 폴더와 설정이 그대로임" ((Test-Path $oldExe) -and (Get-Content -Raw $settings) -eq $before)
Check "FFmpeg와 라이선스가 풀려 있음" ((Test-Path "$app\tools\ffmpeg\ffmpeg.exe") -and (Test-Path "$app\licenses\FFmpeg-LICENSE.txt") -and (Test-Path "$app\libvips-42.dll"))
Check "꺼져 있었으니 켜지 않음" ((Get-Apps).Count -eq 0)

Step "하나만 켜지기"
Start-Process $exe
Check "진짜 앱이 켜짐" (Wait-Until { Test-On })
Start-Sleep 3
Start-Process $exe
Start-Sleep 5
Check "한 번 더 켜도 하나" ((Get-Apps).Count -eq 1)

Step "켜진 채로 업데이트"
"mine" | Set-Content "$app\my-note.txt"
$id = (Get-Apps)[0].Id
Check "성공" ((Wait-Setup (Start-Setup)) -eq 0)
Check "닫혔다가 새로 켜짐, 하나" ((Test-On) -and (Get-Apps).Count -eq 1 -and (Get-Apps)[0].Id -ne $id)
Check "사용자 파일이 남음" ((Get-Content "$app\my-note.txt") -eq "mine")
Check "남은 폴더 없음" (-not (Test-Leftover))

foreach ($ms in 1500, 3000) {
    Step "파일이 $ms ms 잡힘"
    $p = Start-Setup
    # 앱이 닫힌 순간부터 잡는다: 설치 프로그램이 폴더를 바꾸려는 때
    Wait-Until { -not (Test-On) } 60 | Out-Null
    $f = [IO.File]::Open("$app\tools\ffmpeg\ffmpeg.exe", "Open", "Read", "Read")
    Start-Sleep -Milliseconds $ms
    $f.Close()
    Check "기다렸다가 성공" ((Wait-Setup $p) -eq 0)
    Check "다시 켜졌고 남은 폴더 없음" ((Test-On) -and -not (Test-Leftover))
}

Step "끝까지 안 풀림"
$f = [IO.File]::Open("$app\tools\ffmpeg\ffmpeg.exe", "Open", "Read", "Read")
$code = Wait-Setup (Start-Setup)
Check "1로 끝남 (실제 $code)" ($code -eq 1)
Check "쓰던 앱이 다시 켜짐" ((Test-On) -and (Get-Apps).Count -eq 1)
Check "파일이 그대로이고 남은 폴더 없음" ((Test-Path "$app\install-files.txt") -and (Test-Path "$app\my-note.txt") -and -not (Test-Leftover))
$f.Close()

Step "변환 중"
$job = Start-Process "$app\tools\ffmpeg\ffmpeg.exe" "-hide_banner -re -f lavfi -i anullsrc -t 12 -f null NUL" -PassThru -WindowStyle Hidden
$null = $job.Handle
$start = Get-Date
$code = Wait-Setup (Start-Setup)
Check "변환이 끝난 다음 바뀜 ($([int]((Get-Date) - $start).TotalSeconds)초)" ($code -eq 0 -and $job.HasExited -and $job.ExitCode -eq 0)

Step "hzc"
Add-Type -AssemblyName System.Drawing
$work = Join-Path $env:TEMP "hz-test"; New-Item -ItemType Directory -Force $work | Out-Null
$bitmap = New-Object Drawing.Bitmap 64, 64; $bitmap.Save("$work\a.png"); $bitmap.Dispose()
& "$app\hzc.exe" convert "$work\a.png" --to webp | Out-Host
Check "새 위치에서 변환됨" ($LASTEXITCODE -eq 0 -and (Test-Path "$work\a.webp"))
Remove-Item $work -Recurse

Step "제거"
$quiet = (Get-ItemProperty $entryKey).QuietUninstallString
Check "조용한 제거 명령" ($quiet -eq "`"$app\uninstall.exe`" /S")
Start-Process "$app\uninstall.exe" "/S"
Check "설치된 앱에서 사라짐" (Wait-Until { -not (Test-Path $entryKey) } 60)
Start-Sleep 1
Check "앱이 닫히고 사용자 파일만 남음" ((Get-Apps).Count -eq 0 -and (@(Get-ChildItem $app -Recurse -File).Name -join ",") -eq "my-note.txt")
Check "시작 메뉴와 자동 실행도 지워짐" (-not (Test-Path $link) -and -not (Get-Startup))
Check "설정은 남음" (Test-Path $settings)
Remove-Item $app -Recurse

Write-Host "`n== setup.log"
Get-Content $log -Encoding UTF8 | Out-Host
if ($script:bad) { throw "실패 $($script:bad)개" }
Write-Host "`n모두 통과"
