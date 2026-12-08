param([switch]$NoBrowser)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Start-BEAM.ps1') -Redeploy -NoBrowser:$NoBrowser
