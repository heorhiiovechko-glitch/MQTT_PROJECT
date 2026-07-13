<#
  build-chennaiscada.ps1
  Reproducible csc-based build for the legacy Versatile / ChennaiSCADA TCP stack.
  MSBuild hangs on this host, so we drive the Roslyn C# compiler (csc.exe) directly.

  Produces, under -OutRoot:
    <OutRoot>\8888\      full runtime folder, listener ServiceName = VersatileGPRSScadaTest
    <OutRoot>\8881\      full runtime folder, listener ServiceName = VersatileGPRSScada8881
    <OutRoot>\_bin\      raw compiled artifacts (Versatile.Common.dll, exes, pdbs)

  Each port folder contains: VersatileGPRSScada.exe(+config,+pdb), VersatileWD2.exe(+config,+pdb),
  Versatile.Common.dll, the MySQL 8 connector + runtime deps, and NotificationWindow.dll.
  Config templates (VersatileApp.exe.config) + License.vlic are provisioned by the installer, not here.
#>
[CmdletBinding()]
param(
    [string]$Repo   = "D:\MQTT\Versatile 166ip Service",
    [string]$OutRoot = "C:\WindOps\build\ChennaiSCADA",
    [ValidateSet('x86','x64','anycpu')]
    [string]$Platform = "x64",
    [string]$Csc    = "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe",
    [string]$RefDir = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
)
$ErrorActionPreference = "Stop"
$cscPlatform = switch ($Platform) { 'anycpu' { 'anycpu' } default { $Platform } }
Write-Host "Building for platform: $cscPlatform" -ForegroundColor Cyan

if (-not (Test-Path $Csc))    { throw "csc.exe not found: $Csc" }
if (-not (Test-Path $RefDir)) { throw ".NET 4.8 reference assemblies not found: $RefDir" }

$common   = Join-Path $Repo "Vesratile.Common"
$listener = Join-Path $Repo "VersatileScadaService"
$watchdog = Join-Path $Repo "VService"
$tp       = Join-Path $Repo "ThirdPartyDll"

$bin = Join-Path $OutRoot "_bin"
foreach ($d in @($OutRoot, $bin, (Join-Path $OutRoot "8888"), (Join-Path $OutRoot "8881"))) {
    New-Item -ItemType Directory -Force -Path $d | Out-Null
}

# ---- framework reference assemblies (explicit; we compile with /nostdlib+) -------------------
$fx = @('mscorlib','System','System.Core','System.Data','System.Data.DataSetExtensions',
        'System.Xml','System.Xml.Linq','System.Configuration','System.Configuration.Install',
        'System.ServiceProcess','System.Management','System.Windows.Forms','System.Drawing',
        'Microsoft.CSharp')
$fxRefs = $fx | ForEach-Object { "/r:`"$RefDir\$_.dll`"" }

# ---- third-party references (versioned connector + deps) ------------------------------------
$tpDlls = @('MySql.Data.dll','BouncyCastle.Crypto.dll','System.Buffers.dll','System.Memory.dll',
            'System.Numerics.Vectors.dll','System.Runtime.CompilerServices.Unsafe.dll',
            'NotificationWindow.dll','itextsharp.dll')
$tpRefs = $tpDlls | ForEach-Object { "/r:`"$tp\$_`"" }

function Invoke-Csc([string]$label, [string[]]$cscArgs) {
    Write-Host "---- compiling $label ----" -ForegroundColor Cyan
    $rsp = [System.IO.Path]::GetTempFileName()
    Set-Content -Path $rsp -Value ($cscArgs -join "`r`n") -Encoding ASCII
    $log = [System.IO.Path]::GetTempFileName()
    $p = Start-Process -FilePath $Csc -ArgumentList "/noconfig `"@$rsp`"" -NoNewWindow -PassThru `
                       -RedirectStandardOutput $log -RedirectStandardError "$log.err" -Wait
    Get-Content $log, "$log.err" -ErrorAction SilentlyContinue | Where-Object { $_ -match '\S' } | ForEach-Object { Write-Host "   $_" }
    Remove-Item $rsp, $log, "$log.err" -Force -ErrorAction SilentlyContinue
    if ($p.ExitCode -ne 0) { throw "$label build FAILED (csc exit $($p.ExitCode))" }
    Write-Host "   OK $label" -ForegroundColor Green
}

# =============================================================================================
# 1) Versatile.Common.dll
# =============================================================================================
$commonFiles = @('ActionLog.cs','ActionLog_db.cs','common.cs','Type11.cs','Type1_VLen.cs',
    'Type2_Vlength.cs','Type_Error_2_4.cs','Type_Error_7_8.cs','dbProcess.cs','ErrorLog_db.cs',
    'EventLog_db.cs','TCPListenerClientData.cs','Email.cs','ErrorLog.cs','EventLog.cs',
    'LicenseValidity.cs','Properties\AssemblyInfo.cs','SMSbyAPI.cs','Type1.cs','Type10.cs',
    'Type2.cs','Type3.cs','Type4.cs','Type5.cs','Type6.cs','Type7.cs','Type8.cs','Type9.cs',
    'TypeIdentification.cs','Type_Error_1_6_10.cs','XMLEncryptor.cs') |
    ForEach-Object { Join-Path $common $_ }
foreach ($f in $commonFiles) { if (-not (Test-Path $f)) { throw "missing Common source: $f" } }

$commonDll = Join-Path $bin "Versatile.Common.dll"
Invoke-Csc "Versatile.Common.dll" (@(
    "/nostdlib+","/target:library","/platform:$cscPlatform","/debug:pdbonly","/define:TRACE",
    "/out:`"$commonDll`"") + $fxRefs + $tpRefs + ($commonFiles | ForEach-Object { "`"$_`"" }))

# =============================================================================================
# 2) Listener exe (two ServiceName variants)
# =============================================================================================
$listenerCommon = @('TCPServer.cs','TCPSocketListener.cs','AssemblyInfo.cs','Properties\Settings.Designer.cs') |
    ForEach-Object { Join-Path $listener $_ }

function Build-Listener([string]$serviceName, [string]$displayName, [string]$outExe) {
    $tmp = Join-Path $env:TEMP ("vscada_" + $serviceName)
    New-Item -ItemType Directory -Force -Path $tmp | Out-Null
    foreach ($srcName in @('TCPService.cs','TCPInstaller.cs')) {
        $txt = Get-Content (Join-Path $listener $srcName) -Raw
        $txt = $txt.Replace('"VersatileGPRSScadaServiceTest"', "`"$displayName`"")
        $txt = $txt.Replace('"VersatileGPRSScadaTest"',        "`"$serviceName`"")
        Set-Content -Path (Join-Path $tmp $srcName) -Value $txt -Encoding UTF8
    }
    $files = $listenerCommon + @((Join-Path $tmp 'TCPService.cs'), (Join-Path $tmp 'TCPInstaller.cs'))
    Invoke-Csc "listener ($serviceName)" (@(
        "/nostdlib+","/target:winexe","/platform:$cscPlatform","/debug:pdbonly","/define:TRACE",
        "/out:`"$outExe`"","/r:`"$commonDll`"") + $fxRefs +
        ($files | ForEach-Object { "`"$_`"" }))
    Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}

Build-Listener "VersatileGPRSScadaTest" "VersatileGPRSScadaServiceTest" (Join-Path $bin "VersatileGPRSScada.8888.exe")
Build-Listener "VersatileGPRSScada8881" "VersatileGPRSScadaService8881"  (Join-Path $bin "VersatileGPRSScada.8881.exe")

# =============================================================================================
# 3) Watchdog exe (VersatileWD2.exe, runtime ServiceName = VersatileWD)
# =============================================================================================
$wdFiles = @('ProjectInstaller.cs','ProjectInstaller.Designer.cs','Settings.cs','VService.cs',
             'VService.Designer.cs','Program.cs','Properties\AssemblyInfo.cs') |
    ForEach-Object { Join-Path $watchdog $_ }
foreach ($f in $wdFiles) { if (-not (Test-Path $f)) { throw "missing watchdog source: $f" } }

$wdExe = Join-Path $bin "VersatileWD2.exe"
Invoke-Csc "VersatileWD2.exe" (@(
    "/nostdlib+","/target:winexe","/platform:$cscPlatform","/debug:pdbonly","/define:TRACE",
    "/out:`"$wdExe`"","/r:`"$commonDll`"") + $fxRefs +
    ($wdFiles | ForEach-Object { "`"$_`"" }))

# =============================================================================================
# 4) Assemble per-port runtime folders
# =============================================================================================
function Assemble([string]$port, [string]$listenerExe) {
    $dst = Join-Path $OutRoot $port
    # third-party runtime deps
    foreach ($d in @('MySql.Data.dll','BouncyCastle.Crypto.dll','System.Buffers.dll','System.Memory.dll',
                     'System.Numerics.Vectors.dll','System.Runtime.CompilerServices.Unsafe.dll',
                     'NotificationWindow.dll')) {
        Copy-Item (Join-Path $tp $d) (Join-Path $dst $d) -Force
    }
    Copy-Item $commonDll (Join-Path $dst "Versatile.Common.dll") -Force
    Copy-Item ($commonDll -replace '\.dll$','.pdb') (Join-Path $dst "Versatile.Common.pdb") -Force -ErrorAction SilentlyContinue
    # listener
    Copy-Item $listenerExe (Join-Path $dst "VersatileGPRSScada.exe") -Force
    Copy-Item ($listenerExe -replace '\.exe$','.pdb') (Join-Path $dst "VersatileGPRSScada.pdb") -Force -ErrorAction SilentlyContinue
    Copy-Item (Join-Path $listener "app.config") (Join-Path $dst "VersatileGPRSScada.exe.config") -Force
    # watchdog
    Copy-Item $wdExe (Join-Path $dst "VersatileWD2.exe") -Force
    Copy-Item ($wdExe -replace '\.exe$','.pdb') (Join-Path $dst "VersatileWD2.pdb") -Force -ErrorAction SilentlyContinue
    $wdCfg = Join-Path $watchdog "app.config"
    if (Test-Path $wdCfg) { Copy-Item $wdCfg (Join-Path $dst "VersatileWD2.exe.config") -Force }
    Write-Host "assembled $port -> $dst" -ForegroundColor Green
}

Assemble "8888" (Join-Path $bin "VersatileGPRSScada.8888.exe")
Assemble "8881" (Join-Path $bin "VersatileGPRSScada.8881.exe")

Write-Host "`nBUILD COMPLETE -> $OutRoot" -ForegroundColor Green
