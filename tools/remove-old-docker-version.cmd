<# : ---- batch part: relaunch as administrator, then run the PowerShell part below ----
@echo off
setlocal
set "SELF=%~f0"
net session >nul 2>&1
if errorlevel 1 (
    powershell -NoProfile -Command "Start-Process -FilePath $env:SELF -Verb RunAs"
    exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "iex ((Get-Content -LiteralPath $env:SELF -Raw))"
echo.
pause
exit /b
: ---- PowerShell part ---- #>

# Removes the OLD Docker-based version of "Don't Forget to Take Free Epic Games" completely:
# watcher, startup entries, container, image, Docker Desktop, its WSL data, WSL itself
# (only if nothing else uses it) and the downloaded project folders.

$Host.UI.RawUI.WindowTitle = "Remove old Don't Forget to Take Free Epic Games"
$env:WSL_UTF8 = '1'   # make wsl.exe print readable text

function Step([string]$t) { Write-Host "`n>> $t" -ForegroundColor Cyan }
function Done([string]$t) { Write-Host "   $t" -ForegroundColor Green }
function Quiet([scriptblock]$b) {
    $prev = $ErrorActionPreference; $ErrorActionPreference = 'SilentlyContinue'
    try { & $b *> $null } catch { } finally { $ErrorActionPreference = $prev }
}

Write-Host "This removes the old Docker version of Don't Forget to Take Free Epic Games," -ForegroundColor Yellow
Write-Host "including Docker Desktop and WSL (WSL only if no other Linux is installed)." -ForegroundColor Yellow
if ((Read-Host 'Continue? (y/n)') -notmatch '^(y|e)') { return }

# ---- 1. watcher and startup entries -------------------------------------------
Step 'Link watcher and startup entries'
# Remember where the project folder is (from the shortcut and the running watcher) before removing them.
$composeDirs = @()
$lnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'EpicFreeGamesWatcher.lnk'
if (Test-Path $lnk) {
    $sc = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
    if ($sc.Arguments -match '"([^"]+)\\scripts\\watch\.ps1"') { $composeDirs += $Matches[1] }
}
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
    Where-Object { $_.CommandLine -like '*watch.ps1*' } |
    ForEach-Object {
        if ($_.CommandLine -match '"([^"]+)\\scripts\\watch\.ps1"') { $composeDirs += $Matches[1] }
        Quiet { Stop-Process -Id $_.ProcessId -Force }
    }
Quiet { Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'EpicFreeGamesWatcher.lnk') -Force }
Quiet { Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -Name 'DontForgetFreeEpicGamesSetup' }
Quiet { Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Docker Desktop' }
Done 'done'

# ---- 2. container and image ---------------------------------------------------
Step 'Container and image'
$homes = @((Join-Path $env:ProgramFiles 'Docker\Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'))
$docker = $homes | ForEach-Object { Join-Path $_ 'resources\bin\docker.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($docker) {
    # The container knows which folder it was started from: that is the project folder.
    $wd = & $docker inspect epic-free-games --format '{{ index .Config.Labels "com.docker.compose.project.working_dir" }}' 2>$null
    if ($LASTEXITCODE -eq 0 -and $wd) { $composeDirs += ($wd | Out-String).Trim() }
    Quiet { & $docker rm -f epic-free-games }
    $ids = & $docker images -q ghcr.io/claabs/epicgames-freegames-node 2>$null
    foreach ($id in $ids) { Quiet { & $docker rmi -f $id } }
}
Done 'done'

# ---- 3. Docker Desktop --------------------------------------------------------
Step 'Docker Desktop'
Get-Process 'Docker Desktop', 'com.docker.backend', 'com.docker.build', 'docker' -ErrorAction SilentlyContinue |
    ForEach-Object { Quiet { Stop-Process -Id $_.Id -Force } }
$uninstaller = $homes | ForEach-Object { Join-Path $_ 'Docker Desktop Installer.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($uninstaller) {
    Write-Host '   uninstalling (this can take a minute)...'
    Start-Process -FilePath $uninstaller -ArgumentList 'uninstall' -Wait
} elseif (Get-Command winget -ErrorAction SilentlyContinue) {
    Quiet { winget uninstall --id Docker.DockerDesktop --silent }
}
Quiet { wsl --shutdown }
foreach ($d in 'docker-desktop', 'docker-desktop-data') { Quiet { wsl --unregister $d } }
$leftovers = @(
    (Join-Path $env:APPDATA 'Docker'), (Join-Path $env:APPDATA 'Docker Desktop'),
    (Join-Path $env:LOCALAPPDATA 'Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'),
    (Join-Path $env:ProgramData 'DockerDesktop'), (Join-Path $env:ProgramFiles 'Docker'),
    (Join-Path $env:USERPROFILE '.docker')
)
foreach ($p in $leftovers) { if (Test-Path $p) { Quiet { Remove-Item $p -Recurse -Force } } }
Done 'Docker Desktop removed'

# ---- 4. WSL (only if nothing else uses it) -------------------------------------
Step 'WSL'
$others = @()
if (Get-Command wsl -ErrorAction SilentlyContinue) {
    # Distro names have no spaces; "no installed distributions" help text does.
    $others = @(wsl --list --quiet 2>$null | ForEach-Object { ($_ -replace "`0", '').Trim() } |
        Where-Object { $_ -and $_ -notmatch '\s' -and $_ -notlike 'docker-desktop*' })
}
if ($others.Count -gt 0) {
    Write-Host "   kept: other Linux installs use it ($($others -join ', '))" -ForegroundColor Yellow
} else {
    Quiet { wsl --shutdown }
    # WSL is an MSI package: uninstall it by its product code (winget fails silently as admin).
    $keys = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
    $msi = Get-ItemProperty $keys -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -match '^Windows Subsystem for Linux' -and $_.PSChildName -match '^\{' }
    foreach ($m in $msi) {
        Write-Host "   uninstalling $($m.DisplayName)..."
        Start-Process msiexec.exe -ArgumentList '/x', $m.PSChildName, '/qn', '/norestart' -Wait
    }
    Get-AppxPackage -AllUsers *WindowsSubsystemForLinux* -ErrorAction SilentlyContinue |
        ForEach-Object { Quiet { Remove-AppxPackage -Package $_.PackageFullName -AllUsers } }
    foreach ($f in 'Microsoft-Windows-Subsystem-Linux', 'VirtualMachinePlatform') {
        Quiet { Disable-WindowsOptionalFeature -Online -FeatureName $f -NoRestart }
    }
    Done 'WSL removed (Windows features turn off after a restart)'
}

# ---- 5. downloaded project folders ---------------------------------------------
Step 'Downloaded project folders'
$shell = New-Object -ComObject Shell.Application
$roots = @(
    [Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('MyDocuments'),
    $shell.NameSpace('shell:Downloads').Self.Path,
    (Join-Path $env:USERPROFILE 'Desktop'), (Join-Path $env:USERPROFILE 'Documents'),
    (Join-Path $env:USERPROFILE 'Downloads'), (Join-Path $env:USERPROFILE 'projects'), $env:USERPROFILE,
    $env:OneDrive
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -Unique
# Folder from the startup shortcut / container, wherever it is.
$found = @()
foreach ($d in $composeDirs) { if ($d -and (Test-Path $d)) { $found += Get-Item $d } }
foreach ($r in $roots) {
    $depth = if ($r -eq $env:USERPROFILE) { 1 } else { 4 }
    $found += Get-ChildItem $r -Directory -Recurse -Depth $depth -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -notmatch '\\AppData\\' } |
        Where-Object { $_.Name -like 'dont-forget-to-take-free-epic-games*' -or $_.Name -like 'epic-free-games-auto*' } |
        Where-Object { (Test-Path (Join-Path $_.FullName 'docker-compose.yml')) -or (Test-Path (Join-Path $_.FullName 'setup.cmd')) }
}
$found = $found | Sort-Object FullName -Unique
$removed = 0
Set-Location $env:SystemRoot   # never stand inside a folder we delete
foreach ($f in $found) {
    $target = $f.FullName
    # ZIPs unpack into name-main\name-main: remove the outer folder too.
    if ($f.Parent -and $f.Parent.Name -like 'dont-forget-to-take-free-epic-games*') { $target = $f.Parent.FullName }
    # Never delete a git checkout (someone's working copy of the code): only remove
    # the old Docker files inside it.
    if (Test-Path (Join-Path $target '.git')) {
        foreach ($old in 'docker-compose.yml', 'setup.cmd', 'uninstall.cmd', 'scripts', 'config') {
            $p = Join-Path $target $old
            if (Test-Path $p) { Quiet { Remove-Item $p -Recurse -Force } }
        }
        Done "removed old Docker files from git folder $target (folder kept)"
        continue
    }
    if (-not (Test-Path $target)) { continue }
    Quiet { Remove-Item $target -Recurse -Force }
    if (Test-Path $target) { Write-Host "   could not delete $target (is a file from it open?)" -ForegroundColor Yellow }
    else { Done "deleted $target"; $removed++ }
}
$zips = foreach ($r in $roots) { Get-ChildItem $r -File -Filter 'dont-forget-to-take-free-epic-games*.zip' -ErrorAction SilentlyContinue }
foreach ($z in ($zips | Sort-Object FullName -Unique)) { Quiet { Remove-Item $z.FullName -Force }; Done "deleted $($z.FullName)"; $removed++ }
if (-not $found -and -not $zips) { Done 'none found' }

# ---- 6. check what is left -------------------------------------------------------
Step 'Check'
$left = @()
if ($homes | Where-Object { Test-Path $_ }) { $left += 'Docker Desktop files' }
$keys = 'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*', 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*'
$apps = Get-ItemProperty $keys -ErrorAction SilentlyContinue | Where-Object { $_.DisplayName -match '^Docker Desktop|^Windows Subsystem for Linux' } | ForEach-Object { $_.DisplayName }
if ($others.Count -gt 0) { $apps = $apps | Where-Object { $_ -notmatch 'Subsystem for Linux' } }
$left += $apps
if (Test-Path (Join-Path ([Environment]::GetFolderPath('Startup')) 'EpicFreeGamesWatcher.lnk')) { $left += 'startup shortcut' }
if ($left) { Write-Host "   still there: $($left -join ', ')" -ForegroundColor Yellow } else { Done 'nothing left' }

Write-Host "`nAll done." -ForegroundColor Green
if ((Read-Host 'Restart now to finish removing WSL? (y/n)') -match '^(y|e)') { Restart-Computer -Force }
