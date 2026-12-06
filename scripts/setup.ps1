#Requires -Version 5.1
<#
.SYNOPSIS  First-time setup: creates config.json from the template and starts the container.
#>
$ErrorActionPreference = 'Stop'
$root   = Split-Path -Parent $PSScriptRoot
$config = Join-Path $root 'config\config.json'
$sample = Join-Path $root 'config\config.example.json'

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker not found. Install Docker Desktop first: https://www.docker.com/products/docker-desktop/'
}
docker info *> $null
if ($LASTEXITCODE -ne 0) { throw 'Docker Desktop is not running. Start it and retry.' }

if (-not (Test-Path $config)) {
    Copy-Item $sample $config
    Write-Host "Created $config" -ForegroundColor Green
    Write-Host 'Fill in your Epic e-mail and Telegram token/chatId, then run this script again.' -ForegroundColor Yellow
    notepad $config
    return
}

$raw = Get-Content $config -Raw
if ($raw -match 'REPLACE_WITH|you@example\.com') {
    throw 'config.json still contains placeholder values. Edit it first.'
}
$null = $raw | ConvertFrom-Json   # validate JSON

Push-Location $root
try {
    docker compose up -d
    if ($LASTEXITCODE -ne 0) { throw "docker compose up failed (exit $LASTEXITCODE). See the error above." }
} finally { Pop-Location }
Write-Host 'Container started. Watch Telegram for the first login link.' -ForegroundColor Green
