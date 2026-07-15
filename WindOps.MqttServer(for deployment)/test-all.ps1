# WindOps MQTT Service - one-shot test script.
# Builds, runs all tests, and validates all 11 turbine types.
# Usage:  right-click > Run with PowerShell   (or)   ./test-all.ps1

$ErrorActionPreference = "Stop"

# Put the local .NET SDK on PATH for this session (it is not on the system PATH).
$dotnetDir = "$env:LOCALAPPDATA\Microsoft\dotnet"
if (Test-Path "$dotnetDir\dotnet.exe") { $env:PATH = "$dotnetDir;$env:PATH" }

Set-Location $PSScriptRoot

Write-Host "`n=== 1/3  Building (Release) ===" -ForegroundColor Cyan
dotnet build -c Release

Write-Host "`n=== 2/3  Running test suite ===" -ForegroundColor Cyan
dotnet test -c Release --no-build

Write-Host "`n=== 3/3  Validating all 11 turbine types ===" -ForegroundColor Cyan
dotnet run --project src/WindOps.MqttService.Simulator -c Release --no-build -- --all

Write-Host "`nAll checks finished." -ForegroundColor Green
