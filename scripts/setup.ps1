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

# ---- 1. config --------------------------------------------------------------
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
Write-Step 'Docker'
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host 'Docker is not installed. Install Docker Desktop, restart, then run setup again:' -ForegroundColor Red
    Write-Host '  https://www.docker.com/products/docker-desktop/'
    Start-Process 'https://www.docker.com/products/docker-desktop/'
    exit 1
}
docker info *> $null
if ($LASTEXITCODE -ne 0) {
    $desktop = Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'
    if (Test-Path $desktop) { Start-Process $desktop }
    Write-Host 'Starting Docker Desktop, waiting for the engine...'
    $deadline = (Get-Date).AddMinutes(3)
    do { Start-Sleep -Seconds 5; docker info *> $null } until ($LASTEXITCODE -eq 0 -or (Get-Date) -gt $deadline)
    if ($LASTEXITCODE -ne 0) { throw 'Docker engine did not start. Open Docker Desktop and run setup again.' }
}
Write-Host 'Docker is running.' -ForegroundColor Green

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
Write-Host 'Tip: Docker Desktop > Settings > General > "Start Docker Desktop when you sign in".'
