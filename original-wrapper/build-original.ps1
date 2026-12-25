[CmdletBinding()]
param(
    [string]$EnginePath = '',
    [string]$OutputPath = '',
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if ([string]::IsNullOrEmpty($EnginePath)) { $EnginePath = Join-Path $root '..\research\site\app.js' }
$src = Join-Path $root 'src'
$build = Join-Path $root 'build'
$dist = Join-Path $root '..\dist'
$expectedHash = '3305BF0F2995F1D3FEE572DC7F1DFE07731255032FF63A42FE1A642073837DCF'
$sdkVersion = '1.0.2903.40'
$sdkHash = 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'

$engine = (Resolve-Path -LiteralPath $EnginePath).Path
$engineHash = (Get-FileHash -LiteralPath $engine -Algorithm SHA256).Hash
if ($engineHash -ne $expectedHash) {
    throw "This app.js is not the version this wrapper was verified against.`nExpected $expectedHash`nActual   $engineHash"
}

New-Item -ItemType Directory -Force -Path $build, $dist | Out-Null
$sdkZip = Join-Path $build 'sdk.zip'
$sdkDir = Join-Path $build 'sdk'
if (!(Test-Path -LiteralPath $sdkZip)) {
    Write-Host 'Downloading WebView2 SDK 1.0.2903.40...'
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $url = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$sdkVersion/microsoft.web.webview2.$sdkVersion.nupkg"
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $sdkZip
}
$zipHash = (Get-FileHash -LiteralPath $sdkZip -Algorithm SHA256).Hash
if ($zipHash -ne $sdkHash) { throw "Unexpected WebView2 SDK archive hash: $zipHash" }
if (!(Test-Path -LiteralPath (Join-Path $sdkDir 'lib\net462\Microsoft.Web.WebView2.Core.dll'))) {
    Expand-Archive -LiteralPath $sdkZip -DestinationPath $sdkDir -Force
}

$core = Join-Path $sdkDir 'lib\net462\Microsoft.Web.WebView2.Core.dll'
$loader = Join-Path $sdkDir 'runtimes\win-x64\native\WebView2Loader.dll'
$license = Join-Path $sdkDir 'LICENSE.txt'
$notice = Join-Path $sdkDir 'NOTICE.txt'
foreach ($file in $core, $loader, $license, $notice) {
    if (!(Test-Path -LiteralPath $file)) { throw "Missing WebView2 SDK file: $file" }
}

$work = Join-Path $build 'work'
if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force }
New-Item -ItemType Directory -Force -Path $work | Out-Null
Copy-Item -LiteralPath (Join-Path $src 'Pet.cs'), (Join-Path $src 'Volume.cs'), (Join-Path $src 'Portable.cs'), (Join-Path $src 'TypingMonitor.cs'), (Join-Path $src 'InputRegion.cs'), (Join-Path $src 'cat.ico'), (Join-Path $src 'view.html') -Destination $work
Copy-Item -LiteralPath $core -Destination (Join-Path $work 'Microsoft.Web.WebView2.Core.dll')
Copy-Item -LiteralPath $loader -Destination (Join-Path $work 'WebView2Loader.dll')
Copy-Item -LiteralPath $license -Destination (Join-Path $work 'LICENSE.txt')
Copy-Item -LiteralPath $notice -Destination (Join-Path $work 'NOTICE.txt')

# Isolate the original rig, clips, coat data, yarn simulation, audio and skin
# data from the pinned engine. The browser playground/UI is intentionally left out.
$text = [IO.File]::ReadAllText($engine, [Text.Encoding]::UTF8)
$end = $text.IndexOf('{let $A=function(A,e,a,c,h)', [StringComparison]::Ordinal)
$ball = $text.IndexOf('const oA=(()=>', [StringComparison]::Ordinal)
$stop = $text.IndexOf(',GA=[];cA.on(', $ball, [StringComparison]::Ordinal)
if ($end -lt 0 -or $ball -le $end -or $stop -le $ball) { throw 'Local app.js layout mismatch.' }
$runtime = $text.Substring(0, $end) +
    '{const VA=Math.sin(CatRig.ELEVATION),z=Math.cos(CatRig.ELEVATION),B=2*Math.PI,aq=(x,a,b)=>Math.max(a,Math.min(x,b));' +
    $text.Substring($ball, $stop - $ball) +
    ';window.petAssets={ball:oA,audio:JV,depth:VA,lift:z};}})();'
$page = [IO.File]::ReadAllText((Join-Path $work 'view.html'), [Text.Encoding]::UTF8)
$page = $page.Replace('<!-- ENGINE -->', '<script>' + $runtime + '</script>')
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText((Join-Path $work 'view.html'), $page, $utf8NoBom)
Write-Host "Extracted original engine runtime: $($runtime.Length) chars"

$csc = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe' }
if (!(Test-Path -LiteralPath $csc)) { throw '.NET Framework 4.x C# compiler not found.' }
$wpfDir = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\WPF'
$uiaClient = Join-Path $wpfDir 'UIAutomationClient.dll'
$uiaTypes = Join-Path $wpfDir 'UIAutomationTypes.dll'
$windowsBase = Join-Path $wpfDir 'WindowsBase.dll'
foreach ($assembly in $uiaClient, $uiaTypes, $windowsBase) {
    if (!(Test-Path -LiteralPath $assembly)) { throw "Missing .NET Framework UI Automation assembly: $assembly" }
}

Push-Location -LiteralPath $work
try {
    Write-Host 'Compiling inner WebView2 host...'
    & $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:cat.ico `
        /out:CatCursor.exe /r:Microsoft.Web.WebView2.Core.dll "/r:$uiaClient" "/r:$uiaTypes" "/r:$windowsBase" `
        /resource:view.html,view.html /resource:cat.ico,cat.ico Pet.cs Volume.cs TypingMonitor.cs InputRegion.cs
    if ($LASTEXITCODE -ne 0) { throw 'Inner host compilation failed.' }

    Write-Host 'Compiling single-file launcher...'
    & $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:cat.ico `
        /out:CatCursor-Offline.exe /resource:CatCursor.exe /resource:Microsoft.Web.WebView2.Core.dll `
        /resource:WebView2Loader.dll /resource:LICENSE.txt /resource:NOTICE.txt Portable.cs
    if ($LASTEXITCODE -ne 0) { throw 'Launcher compilation failed.' }
} finally {
    Pop-Location
}

$built = Join-Path $work 'CatCursor-Offline.exe'
if (![string]::IsNullOrEmpty($OutputPath)) {
    $output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
    Copy-Item -LiteralPath $built -Destination $output -Force
} else {
    $output = Join-Path $dist 'CatCursor-Original.exe'
    try {
        Copy-Item -LiteralPath $built -Destination $output -Force -ErrorAction Stop
    } catch {
        $alternate = Join-Path $dist 'CatCursor-Original-New.exe'
        Copy-Item -LiteralPath $built -Destination $alternate -Force -ErrorAction Stop
        Write-Warning "The existing CatCursor-Original.exe is running and cannot be replaced; the new build was written to $alternate. Exit the old pet from its tray menu first, then launch the new file."
        $output = $alternate
    }
}
Write-Host "Built $output ($([math]::Round((Get-Item -LiteralPath $output).Length / 1MB, 2)) MB)"

if ($Test) {
    Write-Host 'Running typing/avoidance core tests...'
    & (Join-Path $root 'tests\run-core-tests.ps1')
    $testDir = Join-Path $build 'test-run'
    if (Test-Path -LiteralPath $testDir) { Remove-Item -LiteralPath $testDir -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $testDir | Out-Null
    Copy-Item -LiteralPath $output -Destination (Join-Path $testDir 'CatCursor-Original.exe')
    Push-Location -LiteralPath $testDir
    try {
        Write-Host 'Running the original engine offline test (about 35 seconds)...'
        & .\CatCursor-Original.exe --test | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Offline engine test failed with exit code $LASTEXITCODE. See $testDir\test.log" }
    } finally {
        Pop-Location
    }
    $log = Get-Content -LiteralPath (Join-Path $testDir 'test.log') -Encoding UTF8
    if (!($log -match 'done$')) { throw 'Offline engine test finished without the done marker.' }
    Write-Host 'Offline engine test passed (both coats, all 16 states, original sounds, yarn/desktop grip, typing FX and special-key FX).'
}
