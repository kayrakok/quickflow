# Builds QuickFlow release packages on Windows. Requires the .NET 10 SDK. Usage: pwsh build/build.ps1 [-SkipTests] [-Version 1.2.3]
# QuickFlow is published as ONE self-contained exe that installs itself (src/QuickFlow.App/Infrastructure/Installer.cs):
# Smart App Control judges every unsigned file on its own; with one exe there is no loose DLL or separate setup or
# uninstall program that can be blocked while the rest runs. The bundle is not compressed: compressed bundles look
# like packed executables to malware heuristics.
#   dist/QuickFlow-<v>-win-x64.exe            the app; started from Downloads it offers to install itself
#   dist/QuickFlow-<v>-win-x64-portable.zip   the same exe with portable.txt (data kept next to it) and the docs
#   dist/QuickFlow-<v>-win-x64/QuickFlow.exe  the published exe (used by the CI smoke test)
param([switch]$SkipTests, [string]$Version)
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$root = (Get-Location).Path
if (-not $Version) { $Version = ([xml](Get-Content Directory.Build.props)).Project.PropertyGroup.Version }
$Version = $Version.TrimStart('v')
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid version '$Version'" }
$dist = Join-Path $root 'dist'
$name = "QuickFlow-$Version-win-x64"
$app = Join-Path $dist $name
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
New-Item -ItemType Directory $dist | Out-Null

if (-not $SkipTests) {
  dotnet test --project tests/QuickFlow.Tests -c Release; if ($LASTEXITCODE) { throw 'Tests failed' }
  dotnet test --project tests/QuickFlow.WindowsTests -c Release; if ($LASTEXITCODE) { throw 'Windows tests failed' }
}

dotnet publish src/QuickFlow.App/QuickFlow.App.csproj -c Release -r win-x64 --self-contained true `
  -p:Version=$Version -p:AssemblyVersion="$Version.0" -p:FileVersion="$Version.0" `
  -p:PublishReadyToRun=false -p:DebugType=none `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=false -o $app
if ($LASTEXITCODE) { throw 'Publish failed' }
$loose = @(Get-ChildItem $app -File | Where-Object Name -ne 'QuickFlow.exe')
if ($loose.Count) { throw "Single-file publish left loose files: $($loose.Name -join ', ')" }

# Optional code signing: set CODE_SIGN_PFX_BASE64 and CODE_SIGN_PASSWORD (a certificate from a CA trusted by Windows).
# Signed files are allowed by Smart App Control and build SmartScreen reputation.
if ($env:CODE_SIGN_PFX_BASE64) {
  $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" | Sort-Object FullName | Select-Object -Last 1
  if (-not $signtool) { throw 'signtool.exe not found (Windows SDK)' }
  $pfx = Join-Path ([IO.Path]::GetTempPath()) 'quickflow-sign.pfx'
  [IO.File]::WriteAllBytes($pfx, [Convert]::FromBase64String($env:CODE_SIGN_PFX_BASE64))
  try {
    & $signtool.FullName sign /fd sha256 /tr http://timestamp.digicert.com /td sha256 /f $pfx /p $env:CODE_SIGN_PASSWORD (Join-Path $app 'QuickFlow.exe')
    if ($LASTEXITCODE) { throw 'Signing failed' }
  } finally { Remove-Item $pfx -Force }
}

Copy-Item (Join-Path $app 'QuickFlow.exe') (Join-Path $dist "$name.exe")

# Portable ZIP
$port = Join-Path $dist 'portable\QuickFlow'
New-Item -ItemType Directory $port -Force | Out-Null
Copy-Item (Join-Path $app 'QuickFlow.exe') $port
Copy-Item LICENSE (Join-Path $port 'LICENSE.txt')
New-Item -ItemType Directory (Join-Path $port 'docs') -Force | Out-Null
Copy-Item docs/KULLANIM.md, docs/USER_GUIDE.md (Join-Path $port 'docs')
Copy-Item README.md, README.en.md, CHANGELOG.md $port
@"
Bu dosya varsa QuickFlow taşınabilir modda çalışır: tüm veriler bu klasördeki "Data" klasöründe tutulur.
When this file exists QuickFlow runs in portable mode: all data is kept in the "Data" folder next to it.
"@ | Set-Content (Join-Path $port 'portable.txt') -Encoding utf8
Compress-Archive -Path $port -DestinationPath (Join-Path $dist "$name-portable.zip") -CompressionLevel Optimal
Remove-Item (Join-Path $dist 'portable') -Recurse -Force

Get-ChildItem $dist -File | Where-Object { $_.Extension -in '.zip', '.exe' } | ForEach-Object {
  "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower())  $($_.Name)"
} | Set-Content (Join-Path $dist 'SHA256SUMS.txt') -Encoding ascii
Get-Content (Join-Path $dist 'SHA256SUMS.txt')
"Done: $dist"
