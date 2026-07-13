<#
  install-chennaiscada.ps1
  Installer/setup for the legacy Versatile / ChennaiSCADA TCP stack (Stage 1 image).

  Consumes the build payload produced by build-chennaiscada.ps1 and, for each port:
    - copies binaries to <InstallRoot>\<port>
    - provisions VersatileApp.exe.config with AES-encrypted IP / port / MySQL creds
    - provisions License.vlic (copied from a validated source)
  then registers + (optionally) starts the three Windows services:
    VersatileGPRSScadaTest  -> <InstallRoot>\8888\VersatileGPRSScada.exe   (listener 8888)
    VersatileGPRSScada8881  -> <InstallRoot>\8881\VersatileGPRSScada.exe   (listener 8881)
    VersatileWD             -> <InstallRoot>\8888\VersatileWD2.exe          (watchdog)

  Idempotent: existing same-named services are stopped + deleted before re-creation.
  Run elevated (Administrator).
#>
[CmdletBinding()]
param(
    [string]$PayloadRoot = "C:\WindOps\build\ChennaiSCADA",
    [string]$InstallRoot = "C:\Program Files\ChennaiSCADA",
    [string]$ServerIp    = "103.38.50.83",
    [int]   $Port8888    = 8888,
    [int]   $Port8881    = 8881,
    [string]$SqlServer   = "localhost",
    [string]$SqlPort     = "3306",
    [string]$SqlUser     = "chennai_scada_app",
    [string]$SqlPass     = "ChennaiSCADA_App_2026",
    [string]$SqlMasterDb = "va_master",
    [string]$LicenseSource = "C:\WindOps\staging\ChennaiSCADA\8888\License.vlic",
    [switch]$Start
)
$ErrorActionPreference = "Stop"

function Encrypt-VS([string]$plain) {
    $key  = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ"
    $salt = [byte[]](0x49,0x76,0x61,0x6e,0x20,0x4d,0x65,0x64,0x76,0x65,0x64,0x65,0x76)
    $bytes = [System.Text.Encoding]::Unicode.GetBytes($plain)
    $pdb = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($key,$salt)
    $aes = [System.Security.Cryptography.Aes]::Create()
    $aes.Key = $pdb.GetBytes(32); $aes.IV = $pdb.GetBytes(16)
    $ms = New-Object System.IO.MemoryStream
    $cs = New-Object System.Security.Cryptography.CryptoStream($ms,$aes.CreateEncryptor(),[System.Security.Cryptography.CryptoStreamMode]::Write)
    $cs.Write($bytes,0,$bytes.Length); $cs.Close()
    [Convert]::ToBase64String($ms.ToArray())
}

function New-VersatileAppConfig([int]$port) {
@"
<?xml version="1.0"?>
<configuration>
  <configSections>
    <sectionGroup name="userSettings" type="System.Configuration.UserSettingsGroup, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089">
      <section name="VersatileApp.Properties.Settings" type="System.Configuration.ClientSettingsSection, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" allowExeDefinition="MachineToLocalUser" requirePermission="false" />
      <section name="VersatileGPRSScada.Properties.Settings" type="System.Configuration.ClientSettingsSection, System, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" allowExeDefinition="MachineToLocalUser" requirePermission="false" />
    </sectionGroup>
  </configSections>
  <connectionStrings />
  <startup>
    <supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" />
  </startup>
  <userSettings>
    <VersatileApp.Properties.Settings>
      <setting name="DatabaseName" serializeAs="String"><value>`$MysqlDbName`$</value></setting>
      <setting name="DB_UN" serializeAs="String"><value>`$UN`$</value></setting>
      <setting name="DB_PWD" serializeAs="String"><value>`$PWD`$</value></setting>
      <setting name="smsservername" serializeAs="String"><value>nettyfish</value></setting>
      <setting name="smshttplink" serializeAs="String"><value>https://sms.nettyfish.com/vendorsms/pushsms.aspx?</value></setting>
      <setting name="smsapikey" serializeAs="String"><value>apikey=3e069060-d35e-4366-9360-33181d78f7cd</value></setting>
      <setting name="smsclientid" serializeAs="String"><value>&amp;clientId=4efd4bb7-7195-4cf7-ac0e-7fb6a2608193</value></setting>
      <setting name="smsmsg" serializeAs="String"><value>&amp;msg=</value></setting>
      <setting name="smssid" serializeAs="String"><value>&amp;sid=VSCADA</value></setting>
      <setting name="smspass" serializeAs="String"><value /></setting>
      <setting name="smsfkey" serializeAs="String"><value>&amp;fl=0&amp;gwid=2</value></setting>
      <setting name="smsmsgkey" serializeAs="String"><value>&amp;msg=</value></setting>
      <setting name="smsmobilekey" serializeAs="String"><value>&amp;msisdn=</value></setting>
      <setting name="instialSetup" serializeAs="String"><value>`$0`$</value></setting>
      <setting name="sqlserver" serializeAs="String"><value>$(Encrypt-VS $SqlServer)</value></setting>
      <setting name="sqluser" serializeAs="String"><value>$(Encrypt-VS $SqlUser)</value></setting>
      <setting name="sqlpass" serializeAs="String"><value>$(Encrypt-VS $SqlPass)</value></setting>
      <setting name="sqldb" serializeAs="String"><value>$(Encrypt-VS $SqlMasterDb)</value></setting>
      <setting name="PortNum" serializeAs="String"><value>$(Encrypt-VS ([string]$port))</value></setting>
      <setting name="sqlport" serializeAs="String"><value>$(Encrypt-VS $SqlPort)</value></setting>
      <setting name="IpAddress" serializeAs="String"><value>$(Encrypt-VS $ServerIp)</value></setting>
      <setting name="macid" serializeAs="String"><value>$(Encrypt-VS "2965-DB26-3AB1-3741")</value></setting>
    </VersatileApp.Properties.Settings>
  </userSettings>
</configuration>
"@
}

function Remove-SvcIfPresent([string]$name) {
    $svc = Get-Service $name -ErrorAction SilentlyContinue
    if ($svc) {
        if ($svc.Status -ne 'Stopped') { sc.exe stop $name | Out-Null; Start-Sleep 3 }
        sc.exe delete $name | Out-Null; Start-Sleep 2
        Write-Host "  removed existing service $name"
    }
}

if (-not (Test-Path $LicenseSource)) { throw "License source not found: $LicenseSource" }

# ---- 0) stop + remove any existing services first (they lock the binaries) -----------------
Write-Host "stopping/removing any existing services..." -ForegroundColor Cyan
Remove-SvcIfPresent "VersatileGPRSScadaTest"
Remove-SvcIfPresent "VersatileGPRSScada8881"
Remove-SvcIfPresent "VersatileWD"
Get-Process -Name VersatileGPRSScada,VersatileWD2 -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep 2

# ---- 1) install per-port payload -----------------------------------------------------------
$map = @{ "8888" = $Port8888; "8881" = $Port8881 }
foreach ($portName in @("8888","8881")) {
    $srcDir = Join-Path $PayloadRoot $portName
    if (-not (Test-Path $srcDir)) { throw "payload missing: $srcDir" }
    $dstDir = Join-Path $InstallRoot $portName
    New-Item -ItemType Directory -Force -Path $dstDir | Out-Null
    Copy-Item (Join-Path $srcDir "*") $dstDir -Recurse -Force
    # The config MUST be (a) BOM-less and (b) indented/multi-line: ConfigurationManager's
    # ClientSettingsSection reader returns a null section for a UTF-8 BOM or for single-line
    # <setting><value>..</value></setting>, which yields empty IP -> TCPServer..cctor
    # IPAddress.Parse("") FormatException. We normalise via XmlDocument + indented writer.
    $doc = New-Object System.Xml.XmlDocument
    $doc.LoadXml((New-VersatileAppConfig $map[$portName]))
    $cfgPath = Join-Path $dstDir "VersatileApp.exe.config"
    $sw = New-Object System.IO.StreamWriter($cfgPath, $false, (New-Object System.Text.UTF8Encoding($false)))
    $xw = New-Object System.Xml.XmlTextWriter($sw); $xw.Formatting = [System.Xml.Formatting]::Indented
    $doc.Save($xw); $xw.Close(); $sw.Close()
    Copy-Item $LicenseSource (Join-Path $dstDir "License.vlic") -Force
    Write-Host "installed $portName -> $dstDir (port $($map[$portName]))" -ForegroundColor Green
}

# ---- 2) register services -------------------------------------------------------------------
Write-Host "registering services..." -ForegroundColor Cyan
$exe8888 = Join-Path $InstallRoot "8888\VersatileGPRSScada.exe"
$exe8881 = Join-Path $InstallRoot "8881\VersatileGPRSScada.exe"
$exeWd   = Join-Path $InstallRoot "8888\VersatileWD2.exe"

sc.exe create VersatileGPRSScadaTest binPath= "$exe8888" start= auto DisplayName= "VersatileGPRSScadaService (8888)" | Out-Null
sc.exe create VersatileGPRSScada8881 binPath= "$exe8881" start= auto DisplayName= "VersatileGPRSScadaService (8881)" | Out-Null
sc.exe create VersatileWD            binPath= "$exeWd"   start= auto DisplayName= "Versatile WatchDog"               | Out-Null
# VersatileGPRSScada.exe Main() starts VersatileWD before reporting Running; an SCM
# dependency on VersatileGPRSScadaTest deadlocks startup (180s timeout).
sc.exe config VersatileWD depend=/ | Out-Null
sc.exe failure VersatileGPRSScadaTest reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
sc.exe failure VersatileGPRSScada8881 reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
sc.exe failure VersatileWD            reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
Write-Host "services registered (auto-start + auto-recovery)." -ForegroundColor Green

if ($Start) {
    foreach ($n in @("VersatileGPRSScadaTest","VersatileGPRSScada8881","VersatileWD")) {
        sc.exe start $n | Out-Null; Start-Sleep 3
        Write-Host ("  {0} -> {1}" -f $n, (Get-Service $n).Status)
    }
}
Write-Host "`nINSTALL COMPLETE -> $InstallRoot" -ForegroundColor Green
