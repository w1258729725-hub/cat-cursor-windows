[CmdletBinding()]
param(
    [switch]$Launch
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$source = Join-Path $root '..\dist\CatCursor-Original.exe'
if (!(Test-Path -LiteralPath $source)) { throw "Missing build output: $source. Run build-original.ps1 first." }
$source = (Resolve-Path -LiteralPath $source).Path

# The workspace can carry a Low Mandatory Level label. Windows blocks
# Shell_NotifyIcon for Low-integrity processes, so the runnable copy must live
# in a normal per-user folder outside the workspace.
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\CatCursorOriginal'
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
$target = Join-Path $installDir 'CatCursor-Original.exe'

$running = Get-CimInstance Win32_Process | Where-Object {
    $_.Name -eq 'CatCursor-Original.exe' -and $_.ExecutablePath -eq $target
}
if ($running) {
    Write-Host 'The installed CatCursor-Original.exe is currently running; keeping the existing file.'
} else {
    Copy-Item -LiteralPath $source -Destination $target -Force
}

$desktop = [Environment]::GetFolderPath('Desktop')
$shortcutPath = Join-Path $desktop 'Cat Cursor Original.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $target
$shortcut.WorkingDirectory = $installDir
$shortcut.IconLocation = "$target,0"
$shortcut.Description = 'Cat Cursor Original for Windows'
$shortcut.Save()

Write-Host "Installed: $target"
Write-Host "Shortcut:  $shortcutPath"
if ($Launch -and -not $running) {
    Start-Process -FilePath $target -WorkingDirectory $installDir
}
