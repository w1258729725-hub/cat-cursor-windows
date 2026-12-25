[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root

$project = Join-Path $root 'src\CatCursorWin\CatCursorWin.csproj'
$dist = Join-Path $root 'dist'
$docs = Join-Path $root 'docs'
$screens = Join-Path $docs 'screenshots'
New-Item -ItemType Directory -Force -Path $dist, $docs, $screens | Out-Null

Write-Host '[1/4] Publishing self-contained single-file Windows x64 executable...'
dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
    -o $dist --nologo
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

$exe = Join-Path $dist 'CatCursorWin.exe'

Write-Host '[2/4] Running headless self-test...'
# Piping through Out-Null makes PowerShell wait for this WinExe and preserves $LASTEXITCODE.
& $exe --selftest (Join-Path $docs 'selftest.txt') | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Self-test failed; see docs\selftest.txt' }

Write-Host '[3/4] Running window lifecycle test...'
& $exe --uitest (Join-Path $docs 'uitest.txt') | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'UI lifecycle test failed; see docs\uitest.txt' }

Write-Host '[4/4] Rendering preview sheet and icon...'
& $exe --render (Join-Path $screens 'contact-sheet.png') | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Preview render failed' }
& $exe --make-icon (Join-Path $screens 'icon.png') | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Icon render failed' }

$sizeMb = [math]::Round((Get-Item -LiteralPath $exe).Length / 1MB, 1)
Write-Host "Build OK: $exe ($sizeMb MB)"
