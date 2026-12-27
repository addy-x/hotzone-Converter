<#
설치 파일 만들기: 다 만든 앱 폴더를 담아 dist\Hotzone-Converter-Setup.exe 와 .zip 을 만든다. publish.ps1이 마지막에 부른다.
- 릴리스에는 zip을 올린다. Peddy의 "업데이트"가 이 이름(Hotzone-Converter-Setup.zip 안의 Hotzone-Converter-Setup.exe)으로 찾는다.
- 앱은 설치할 때 폴더에 그대로 풀린다 (LGPL DLL과 FFmpeg를 바꿔 끼울 수 있게).
사용: powershell -File scripts\make-setup.ps1 [-App dist\HotzoneConverter] [-Out dist]
#>
param(
    [string]$App = "dist\HotzoneConverter",
    [string]$Out = "dist"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$name = "Hotzone-Converter-Setup"
$version = ([xml](Get-Content -Raw -Encoding UTF8 Directory.Build.props)).SelectSingleNode("//Version").InnerText
$App = (Resolve-Path $App).Path
foreach ($file in "HotzoneConverter.exe", "hzc.exe", "tools/ffmpeg/ffmpeg.exe", "LICENSE", "THIRD_PARTY_NOTICES.md", "licenses/FFmpeg-LICENSE.txt", "licenses/libvips-THIRD-PARTY-NOTICES.md", "skills/hotzone-convert/SKILL.md") {
    if (-not (Test-Path (Join-Path $App $file))) { throw "앱 폴더에 $file 이 없습니다: $App" }
}
$built = (Get-Item (Join-Path $App "HotzoneConverter.exe")).VersionInfo.ProductVersion
if ($built -and $built.Split("+")[0] -ne $version) { throw "앱은 $built, 저장소는 $version 버전입니다. publish.ps1부터 다시 실행하세요." }

$work = Join-Path $root "src/Hotzone.Setup/obj/make-setup"
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory -Force $work, $Out | Out-Null

# 1. 앱 + 제거 프로그램 → payload.zip (압축 풀어 쓰는 zip에는 제거 프로그램을 넣지 않는다)
dotnet publish src/Hotzone.Setup -c Release -r win-x64 -o "$work/uninstall"
if ($LASTEXITCODE -ne 0) { throw "제거 프로그램 publish 실패" }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$payload = "$work/payload.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($App, $payload)
$zip = [IO.Compression.ZipFile]::Open($payload, "Update")
[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$work/uninstall/uninstall.exe", "uninstall.exe") | Out-Null
$zip.Dispose()

# 2. payload.zip을 품은 설치 프로그램
dotnet publish src/Hotzone.Setup -c Release -r win-x64 "-p:Payload=$payload" -o "$work/setup"
if ($LASTEXITCODE -ne 0) { throw "설치 프로그램 publish 실패" }
$exe = Join-Path $Out "$name.exe"
Copy-Item "$work/setup/$name.exe" $exe -Force
$asset = Join-Path $Out "$name.zip"
if (Test-Path $asset) { Remove-Item $asset -Force }
Compress-Archive -Path $exe -DestinationPath $asset
"완료: $asset ({0:N1} MB, $version)" -f ((Get-Item $asset).Length / 1MB)
