#Requires -Version 5.1
<#
.SYNOPSIS
    Guided one-shot setup: asks for e-mail and bot token, finds the Telegram chat id,
    writes config\config.json, starts the container and installs the link watcher.
.DESCRIPTION
    Run it again at any time; an existing config.json is kept.
    Non-interactive use (or testing): pass -Email, -Token and -ChatId, and -ConfigOnly to
    only write the config file.
#>
param(
    [string]$Email,
    [string]$Token,
    [string]$ChatId,
    [string]$ConfigPath,
    [switch]$ConfigOnly
)
$ErrorActionPreference = 'Stop'
$root   = Split-Path -Parent $PSScriptRoot
$sample = Join-Path $root 'config\config.example.json'
if (-not $ConfigPath) { $ConfigPath = Join-Path $root 'config\config.json' }

function Write-Step([string]$text) { Write-Host "`n>> $text" -ForegroundColor Cyan }

function Get-TelegramChatId([string]$botToken) {
    $base = "https://api.telegram.org/bot$botToken"
    try { $me = Invoke-RestMethod "$base/getMe" }
    catch { throw 'Telegram token is invalid. Copy it again from @BotFather.' }
    $bot = $me.result.username
    Write-Host "Bot found: @$bot"
    Write-Host "Open https://t.me/$bot in Telegram, press START (or send any message)." -ForegroundColor Yellow
    Start-Process "https://t.me/$bot"
    Write-Host 'Waiting for your message (up to 3 minutes)...'
    $deadline = (Get-Date).AddMinutes(3)
    while ((Get-Date) -lt $deadline) {
        $updates = Invoke-RestMethod "$base/getUpdates"
        $id = $updates.result | ForEach-Object { $_.message.chat.id } | Where-Object { $_ } | Select-Object -Last 1
        if ($id) { return "$id" }
        Start-Sleep -Seconds 3
    }
    throw 'No message reached the bot. Send it a message and run setup again.'
}

function Write-Config([string]$mail, [string]$botToken, [string]$chat, [string]$path) {
    $cfg = Get-Content $sample -Raw | ConvertFrom-Json
    $cfg.accounts[0].email   = $mail
    $cfg.notifiers[0].token  = $botToken
    $cfg.notifiers[0].chatId = $chat
    $json = $cfg | ConvertTo-Json -Depth 10
    # UTF-8 without BOM: Node's JSON parser rejects a BOM.
    [IO.File]::WriteAllText($path, $json, (New-Object System.Text.UTF8Encoding($false)))
}

function Get-PreviousConfigDir {
    # If an older copy of this project is installed elsewhere (e.g. an earlier ZIP),
    # its container still points at that copy's config folder.
    foreach ($h in @((Join-Path $env:ProgramFiles 'Docker\Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'))) {
        $bin = Join-Path $h 'resources\bin'
        if ((Test-Path $bin) -and ($env:Path -notlike "*$bin*")) { $env:Path += ";$bin" }
    }
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { return $null }
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $src = docker inspect epic-free-games --format '{{range .Mounts}}{{.Source}}{{end}}' 2>$null }
    catch { $src = $null }
    finally { $ErrorActionPreference = $previous }
    if ($LASTEXITCODE -ne 0 -or -not $src) { return $null }
    $src = "$src".Trim()
    $here = Split-Path -Parent $ConfigPath
    if ((Test-Path (Join-Path $src 'config.json')) -and ($src -ne $here)) { return $src }
    return $null
}

# ---- 1. config --------------------------------------------------------------
$oldConfig = if (-not (Test-Path $ConfigPath) -and -not $ConfigOnly) { Get-PreviousConfigDir }
if ($oldConfig) {
    Write-Step 'Previous install found'
    Write-Host "Settings and Epic session found in: $oldConfig"
    if ((Read-Host 'Copy them here so you do not need to set up or log in again? (y/n)') -match '^(y|e)') {
        $here = Split-Path -Parent $ConfigPath
        robocopy $oldConfig $here /E /XF config.example.json .gitkeep /NFL /NDL /NJH /NJS /NP | Out-Null
        Write-Host 'Copied.' -ForegroundColor Green
    }
}

if (Test-Path $ConfigPath) {
    Write-Step 'config.json already exists, keeping it.'
} else {
    Write-Step 'Settings'
    if (-not $Email)  { $Email  = Read-Host 'Epic Games e-mail' }
    if (-not $Token)  { $Token  = Read-Host 'Telegram bot token (from @BotFather)' }
    if (-not $ChatId) { $ChatId = Get-TelegramChatId $Token.Trim() }
    Write-Config $Email.Trim() $Token.Trim() $ChatId $ConfigPath
    Write-Host "Saved $ConfigPath" -ForegroundColor Green
    if (-not $ConfigOnly) {
        try {
            Invoke-RestMethod "https://api.telegram.org/bot$($Token.Trim())/sendMessage" -Method Post `
                -Body @{ chat_id = $ChatId; text = "Don't Forget to Take Free Epic Games: Telegram OK" } | Out-Null
            Write-Host 'Test message sent to Telegram.' -ForegroundColor Green
        } catch { Write-Warning 'Could not send the Telegram test message.' }
    }
}
if ($ConfigOnly) { return }

# ---- 2. docker --------------------------------------------------------------
$resumeKey  = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce'
$resumeName = 'DontForgetFreeEpicGamesSetup'
# Docker Desktop installs either for all users (Program Files) or per user (LocalAppData).
$dockerHomes = @((Join-Path $env:ProgramFiles 'Docker\Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'))

function Update-SessionPath {
    $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
                [Environment]::GetEnvironmentVariable('Path', 'User')
    foreach ($h in $dockerHomes) {
        $bin = Join-Path $h 'resources\bin'
        if ((Test-Path $bin) -and ($env:Path -notlike "*$bin*")) { $env:Path += ";$bin" }
    }
}

function Request-RestartAndResume([string]$why) {
    # RunOnce: Windows runs this once at the next sign-in, then deletes the entry itself.
    $cmd = Join-Path $root 'setup.cmd'
    New-Item -Path $resumeKey -Force | Out-Null
    Set-ItemProperty -Path $resumeKey -Name $resumeName -Value "`"$cmd`""
    Write-Host "`n$why" -ForegroundColor Yellow
    Write-Host 'Setup continues by itself after you restart and sign in.' -ForegroundColor Yellow
    $answer = Read-Host 'Restart now? (y/n)'
    if ($answer -match '^(y|e)') { Restart-Computer -Force }
    exit 0
}

function Invoke-Elevated([string]$script) {
    # Runs a script block as administrator (Windows shows a UAC prompt).
    $file = Join-Path $env:TEMP 'dffeg-elevated.ps1'
    Set-Content -Path $file -Value $script -Encoding UTF8
    $p = Start-Process powershell -Verb RunAs -Wait -PassThru `
        -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$file`""
    Remove-Item $file -ErrorAction SilentlyContinue
    return $p.ExitCode
}

function Test-NativeSuccess([string]$exe, [string[]]$arguments) {
    # Runs a program silently and returns $true if it exits with 0.
    # Windows PowerShell 5.1 turns redirected stderr into a terminating error when
    # $ErrorActionPreference is 'Stop', so relax it just for this call.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $exe @arguments *> $null; return ($LASTEXITCODE -eq 0) }
    catch { return $false }
    finally { $ErrorActionPreference = $previous }
}

function Test-DockerEngine { return (Test-NativeSuccess 'docker' @('info')) }

function Test-WslReady {
    $wsl = Join-Path $env:WINDIR 'System32\wsl.exe'
    if (-not (Test-Path $wsl)) { return $false }
    return (Test-NativeSuccess $wsl @('--status'))
}

Write-Step 'Docker'
Update-SessionPath
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host 'Docker Desktop is not installed. Installing it now.'

    # With a hypervisor already running, Windows reports VirtualizationFirmwareEnabled = False,
    # so only trust that flag when no hypervisor is present.
    $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
    $hv  = (Get-CimInstance Win32_ComputerSystem).HypervisorPresent
    if (-not $hv -and $cpu.VirtualizationFirmwareEnabled -eq $false) {
        throw 'CPU virtualization is turned off in BIOS/UEFI (Intel VT-x / AMD SVM). Turn it on, then run setup again.'
    }
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
        Start-Process 'https://www.docker.com/products/docker-desktop/'
        throw 'winget is missing. Install "App Installer" from Microsoft Store, or install Docker Desktop from the page that just opened.'
    }

    if (-not (Test-WslReady)) {
        Write-Step 'WSL 2 (needs administrator: accept the Windows prompt)'
        $code = Invoke-Elevated @'
dism.exe /online /enable-feature /featurename:VirtualMachinePlatform /all /norestart
dism.exe /online /enable-feature /featurename:Microsoft-Windows-Subsystem-Linux /all /norestart
winget install --id Microsoft.WSL --source winget --exact
exit 0
'@
        if ($code -ne 0) { throw 'WSL setup was cancelled or failed.' }
        Request-RestartAndResume 'WSL 2 is installed. Windows needs a restart to turn it on.'
    }

    Write-Step 'Docker Desktop (winget shows its license; Windows may ask for administrator)'
    winget install --id Docker.DockerDesktop --source winget --exact
    if ($LASTEXITCODE -ne 0) { throw "Docker Desktop install failed (winget exit $LASTEXITCODE)." }
    Update-SessionPath
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        Request-RestartAndResume 'Docker Desktop is installed. A restart finishes the setup.'
    }
}
if (-not (Test-DockerEngine)) {
    $desktop = $dockerHomes | ForEach-Object { Join-Path $_ 'Docker Desktop.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($desktop) { Start-Process $desktop }
    Write-Host 'Starting Docker Desktop, waiting for the engine...'
    Write-Host 'First start: accept the Docker window that opens (sign-in is optional, you can skip it).' -ForegroundColor Yellow
    $deadline = (Get-Date).AddMinutes(5)
    do { Start-Sleep -Seconds 5; $ready = Test-DockerEngine } until ($ready -or (Get-Date) -gt $deadline)
    if (-not $ready) {
        Request-RestartAndResume 'Docker engine did not start yet. A fresh install usually needs one restart.'
    }
}
Write-Host 'Docker is running.' -ForegroundColor Green

# The automation only works while Docker runs, so start Docker Desktop at sign-in.
# Same effect as Docker Desktop > Settings > General > "Start Docker Desktop when you sign in".
$desktopExe = $dockerHomes | ForEach-Object { Join-Path $_ 'Docker Desktop.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($desktopExe) {
    Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Docker Desktop' -Value $desktopExe
    $store = Join-Path $env:APPDATA 'Docker\settings-store.json'
    if (Test-Path $store) {
        try {
            $s = Get-Content $store -Raw | ConvertFrom-Json
            # AutoStart: start at sign-in. OpenUIOnStartupDisabled: stay in the tray, no dashboard window.
            foreach ($key in 'AutoStart', 'OpenUIOnStartupDisabled') {
                if ($s.PSObject.Properties.Name -contains $key) { $s.$key = $true }
                else { $s | Add-Member -NotePropertyName $key -NotePropertyValue $true }
            }
            [IO.File]::WriteAllText($store, ($s | ConvertTo-Json -Depth 20), (New-Object System.Text.UTF8Encoding($false)))
        } catch { Write-Warning 'Could not update Docker settings; turn on "Start Docker Desktop when you sign in" yourself.' }
    }
    Write-Host 'Docker Desktop will start quietly in the tray when you sign in to Windows.' -ForegroundColor Green
}

# A container left over from an older copy of this project would block the new one.
$oldMount = Get-PreviousConfigDir
if ($oldMount) {
    Write-Host "Replacing the container of the previous install ($oldMount)."
    [void](Test-NativeSuccess 'docker' @('rm', '-f', 'epic-free-games'))
}

Push-Location $root
try {
    docker compose up -d
    if ($LASTEXITCODE -ne 0) { throw "docker compose up failed (exit $LASTEXITCODE). See the error above." }
} finally { Pop-Location }

# ---- 3. watcher -------------------------------------------------------------
Write-Step 'Link watcher'
& (Join-Path $PSScriptRoot 'install-watcher.ps1')

Write-Host "`nDone." -ForegroundColor Green
Write-Host 'In a few seconds an Epic login page opens in your browser. Log in once.'
Write-Host 'From then on, a checkout page opens whenever a new free game appears: press "Place Order".'
Write-Host 'Keep Docker Desktop running: if you quit it, nothing is checked until it runs again.' -ForegroundColor Yellow
Write-Host 'To remove everything later, double-click uninstall.cmd.'
