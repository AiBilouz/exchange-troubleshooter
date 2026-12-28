$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host "Invoking build-installer.ps1..." -ForegroundColor Cyan
& "$root\build-installer.ps1"
