# Publishes the WindOps MQTT Ingestion Service as a single self-contained .exe.
# Output: publish\Service\WindOps.MqttService.Ingestion.exe  — copy this one file (plus the
# editable *.json config and certs\ folder published beside it) to the server. No .NET install
# is required on the target machine. The same .exe runs from a console or as a Windows Service.

Set-Location $PSScriptRoot
$proj = "src/WindOps.MqttService.Ingestion/WindOps.MqttService.Ingestion.csproj"
$final = "publish/Service"

# Publish to a short local staging path first. The single-file bundler re-opens the finished
# .exe; on-access antivirus scanning a large self-extracting bundle on a long path with spaces
# can hold that handle and fail GenerateBundle. A short local staging dir avoids it; we then
# copy into publish/Service. Compression is left off for the same reliability reason (the exe is
# ~69 MB either way — fine for a single-file deploy). Turn it back on if your machine allows it.
$stage = Join-Path $env:TEMP ("windops-svc-" + [Guid]::NewGuid().ToString("N").Substring(0,8))

Write-Host "Publishing single-file self-contained service exe (staging: $stage)..." -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=false `
    -o $stage

if ($LASTEXITCODE -eq 0) {
    if (Test-Path $final) { Remove-Item $final -Recurse -Force }
    New-Item -ItemType Directory -Path $final | Out-Null
    Copy-Item "$stage\WindOps.MqttService.Ingestion.exe" $final
    Copy-Item "$stage\appsettings.json","$stage\appsettings.Production.json" $final
    Copy-Item "$stage\config","$stage\certs" $final -Recurse
    Remove-Item $stage -Recurse -Force

    $exe = Join-Path (Resolve-Path $final) "WindOps.MqttService.Ingestion.exe"
    Write-Host "`nDone. Service exe:" -ForegroundColor Green
    Write-Host "  $exe"
    Write-Host "The appsettings*.json, config\ and certs\ files are published beside it — edit those,"
    Write-Host "then run the exe directly, or install it as a Windows Service (see docs/INSTALLATION_GUIDE.docx)."
}
