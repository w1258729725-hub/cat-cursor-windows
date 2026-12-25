[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$testsDir = $PSScriptRoot
$wrapper = Split-Path -Parent $testsDir
$src = Join-Path $wrapper 'src'
$work = Join-Path $wrapper 'build\core-tests'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$report = Join-Path $wrapper '..\docs\typing-core-selftest.txt'

$csc = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe' }
$wpfDir = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\WPF'
$uiaClient = Join-Path $wpfDir 'UIAutomationClient.dll'
$uiaTypes = Join-Path $wpfDir 'UIAutomationTypes.dll'
$windowsBase = Join-Path $wpfDir 'WindowsBase.dll'
$outExe = Join-Path $work 'TypingCoreTests.exe'

& $csc /nologo /codepage:65001 /target:exe /platform:x64 /out:$outExe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$uiaClient" "/r:$uiaTypes" "/r:$windowsBase" `
    (Join-Path $testsDir 'TypingCoreTests.cs') (Join-Path $src 'TypingMonitor.cs') (Join-Path $src 'InputRegion.cs')
if ($LASTEXITCODE -ne 0) { throw 'Core test compilation failed.' }

& $outExe 2>&1 | Out-File -FilePath $report -Encoding utf8
$code = $LASTEXITCODE
Get-Content -LiteralPath $report -Encoding UTF8 | ForEach-Object { Write-Output $_ }
if ($code -ne 0) { throw "Core tests failed with exit code $code. See $report" }
