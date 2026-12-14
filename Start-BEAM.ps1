param([switch]$NoBrowser, [switch]$Redeploy)

$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
        throw 'Docker Desktop is required. Install and start it, then run this script again.'
    }
    if (-not (Test-Path -LiteralPath '.env')) {
        throw 'Create .env from .env.example and set POSTGRES_PASSWORD before starting BEAM.'
    }
    docker info --format '{{.ServerVersion}}' *> $null
    if ($LASTEXITCODE -ne 0) {
        throw 'Start Docker Desktop, wait until its engine is running, then run this script again.'
    }
    if ($Redeploy) {
        # Build before replacing the running web container; keep persistent volumes.
        docker compose build web
        if ($LASTEXITCODE -ne 0) { throw 'BEAM build failed. The running deployment has not been replaced.' }
        docker compose up -d --force-recreate web
    } else {
        docker compose up --build -d
    }
    if ($LASTEXITCODE -ne 0) { throw 'Docker Compose could not start BEAM.' }

    $port = '8080'
    foreach ($line in Get-Content -LiteralPath '.env') {
        if ($line -match '^\s*BEAM_WEB_PORT\s*=\s*(\d+)\s*$') { $port = $Matches[1] }
    }
    if ($env:BEAM_WEB_PORT) { $port = $env:BEAM_WEB_PORT }
    $url = "http://localhost:$port"
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri "$url/health" -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        } catch { }
        Start-Sleep -Seconds 2
    }
    if (-not $ready) { throw 'BEAM did not become ready. Check docker compose logs web.' }
    Write-Host "Frontend: $url"
    Write-Host "GameSlider: $url/GameSlider"
    if (-not $NoBrowser) { Start-Process "$url/GameSlider" }
} finally {
    Pop-Location
}
