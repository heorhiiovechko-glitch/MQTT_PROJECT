# WindOps MQTT Service - start the live ingestion service.
# It connects to the broker in src/WindOps.MqttService.Ingestion/appsettings.json
# (default: localhost:1883, no TLS) and subscribes to the windops/devices/+/... topics.
# Press Ctrl+C to stop.

$dotnetDir = "$env:LOCALAPPDATA\Microsoft\dotnet"
if (Test-Path "$dotnetDir\dotnet.exe") { $env:PATH = "$dotnetDir;$env:PATH" }

Set-Location $PSScriptRoot
dotnet run --project src/WindOps.MqttService.Ingestion -c Release
