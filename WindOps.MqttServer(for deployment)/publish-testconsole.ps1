# Publishes the WindOps Test Console as a single self-contained .exe.
# Output: publish\TestConsole\WindOps.TestConsole.exe  — copy this one file to any
# Windows PC (yours or the client's). No .NET install is required on the target machine.

$dotnetDir = "$env:LOCALAPPDATA\Microsoft\dotnet"
if (Test-Path "$dotnetDir\dotnet.exe") { $env:PATH = "$dotnetDir;$env:PATH" }

Set-Location $PSScriptRoot
$proj = "src/WindOps.MqttService.TestConsole/WindOps.MqttService.TestConsole.csproj"
$out  = "publish/TestConsole"

Write-Host "Publishing single-file self-contained exe..." -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $out

if ($LASTEXITCODE -eq 0) {
    $exe = Join-Path (Resolve-Path $out) "WindOps.TestConsole.exe"
    Write-Host "`nDone. Your exe:" -ForegroundColor Green
    Write-Host "  $exe"
    Write-Host "Copy that single file to any Windows PC and double-click it."
}
