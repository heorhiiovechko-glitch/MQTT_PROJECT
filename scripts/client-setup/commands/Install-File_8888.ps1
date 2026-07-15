<#
  File_8888 - ChennaiSCADA TCP listener (port 8888) + Watchdog
  Run elevated (Administrator). Idempotent: removes existing services before re-install.
#>
[CmdletBinding()]
param(
    [string]$ReleaseRoot  = "",
    [string]$PayloadDir   = "",
    [string]$InstallRoot  = "C:\Program Files\ChennaiSCADA",
    [string]$ServerIp     = "103.38.50.83",
    [int]   $ListenPort   = 8888,
    [string]$SqlServer    = "localhost",
    [string]$SqlPort      = "3306",
    [string]$SqlUser      = "chennai_scada_app",
    [string]$SqlPass      = "ChennaiSCADA_App_2026",
    [string]$SqlMasterDb  = "va_master",
    [switch]$Start,
    [switch]$SkipDbCheck
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "lib\scada-mysql.ps1")
if (-not $ReleaseRoot) { $ReleaseRoot = Get-ScadaReleaseRoot }
if (-not $PayloadDir) { $PayloadDir = Resolve-ScadaPayloadDir -PackageName "File_8888" }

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
@'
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
      <setting name="DatabaseName" serializeAs="String"><value>$MysqlDbName$</value></setting>
      <setting name="DB_UN" serializeAs="String"><value>$UN$</value></setting>
      <setting name="DB_PWD" serializeAs="String"><value>$PWD$</value></setting>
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
      <setting name="instialSetup" serializeAs="String"><value>$0$</value></setting>
      <setting name="sqlserver" serializeAs="String"><value>SQLSERVER_ENC</value></setting>
      <setting name="sqluser" serializeAs="String"><value>SQLUSER_ENC</value></setting>
      <setting name="sqlpass" serializeAs="String"><value>SQLPASS_ENC</value></setting>
      <setting name="sqldb" serializeAs="String"><value>SQLDB_ENC</value></setting>
      <setting name="PortNum" serializeAs="String"><value>PORT_ENC</value></setting>
      <setting name="sqlport" serializeAs="String"><value>SQLPORT_ENC</value></setting>
      <setting name="IpAddress" serializeAs="String"><value>IP_ENC</value></setting>
      <setting name="macid" serializeAs="String"><value>MAC_ENC</value></setting>
    </VersatileApp.Properties.Settings>
  </userSettings>
</configuration>
'@ -replace 'SQLSERVER_ENC',(Encrypt-VS $SqlServer) `
     -replace 'SQLUSER_ENC',(Encrypt-VS $SqlUser) `
     -replace 'SQLPASS_ENC',(Encrypt-VS $SqlPass) `
     -replace 'SQLDB_ENC',(Encrypt-VS $SqlMasterDb) `
     -replace 'PORT_ENC',(Encrypt-VS ([string]$port)) `
     -replace 'SQLPORT_ENC',(Encrypt-VS $SqlPort) `
     -replace 'IP_ENC',(Encrypt-VS $ServerIp) `
     -replace 'MAC_ENC',(Encrypt-VS "2965-DB26-3AB1-3741")
}

function Remove-SvcIfPresent([string]$name) {
    $svc = Get-Service $name -ErrorAction SilentlyContinue
    if ($svc) {
        if ($svc.Status -ne 'Stopped') { sc.exe stop $name | Out-Null; Start-Sleep 3 }
        sc.exe delete $name | Out-Null; Start-Sleep 2
        Write-Host "  removed existing service $name"
    }
}

if (-not (Test-Path $PayloadDir)) { throw "Payload not found: $PayloadDir" }
$license = Join-Path $PayloadDir "License.vlic"
if (-not (Test-Path $license)) { throw "License.vlic missing in payload" }

Write-Host "=== File_8888 install (TCP $ListenPort + Watchdog) ===" -ForegroundColor Cyan

if (-not $SkipDbCheck) {
    $dbCheck = Test-VaMasterReady -SqlUser $SqlUser -SqlPass $SqlPass -SqlMasterDb $SqlMasterDb
    if (-not $dbCheck.Ok) {
        foreach ($issue in $dbCheck.Issues) { Write-Warning $issue }
        throw @"
va_master is not ready. Before installing File_8888:
  1. Import production backup:  .\Import-VaMaster.ps1 -SqlFile <path\to\va_master.sql> -RecreateUser
  2. Or run pre-flight:          .\Test-ScadaPrereqs.ps1 -ServerIp $ServerIp
Use -SkipDbCheck to bypass this guard (not recommended).
Run all commands from the ``commands\`` folder.
"@
    }
    Write-Host "Database OK: $($dbCheck.DeviceCount) device(s) in device_register" -ForegroundColor Green
}

Remove-SvcIfPresent "VersatileGPRSScadaTest"
Remove-SvcIfPresent "VersatileWD"
Get-Process -Name VersatileGPRSScada,VersatileWD2 -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep 2

$dstDir = Join-Path $InstallRoot "8888"
New-Item -ItemType Directory -Force -Path $dstDir | Out-Null
Copy-Item (Join-Path $PayloadDir "*") $dstDir -Recurse -Force

$doc = New-Object System.Xml.XmlDocument
$doc.LoadXml((New-VersatileAppConfig $ListenPort))
$cfgPath = Join-Path $dstDir "VersatileApp.exe.config"
$sw = New-Object System.IO.StreamWriter($cfgPath, $false, (New-Object System.Text.UTF8Encoding($false)))
$xw = New-Object System.Xml.XmlTextWriter($sw); $xw.Formatting = [System.Xml.Formatting]::Indented
$doc.Save($xw); $xw.Close(); $sw.Close()
Copy-Item $license (Join-Path $dstDir "License.vlic") -Force
Write-Host "Installed binaries -> $dstDir" -ForegroundColor Green

foreach ($logDir in @(
    "C:\inetpub\wwwroot\versatile_log\EventLog",
    "C:\inetpub\wwwroot\versatile_log_8881\ErrorLog"
)) {
    New-Item -ItemType Directory -Force -Path $logDir | Out-Null
}

$ruleName = "ChennaiSCADA TCP 8888"
if (-not (Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $ListenPort -Action Allow | Out-Null
    Write-Host "Firewall rule created: TCP $ListenPort" -ForegroundColor Green
}

$exeListener = Join-Path $dstDir "VersatileGPRSScada.exe"
$exeWd       = Join-Path $dstDir "VersatileWD2.exe"
sc.exe create VersatileGPRSScadaTest binPath= "$exeListener" start= auto DisplayName= "VersatileGPRSScadaService (8888)" | Out-Null
sc.exe create VersatileWD            binPath= "$exeWd"       start= auto DisplayName= "Versatile WatchDog"               | Out-Null
# VersatileGPRSScada.exe Main() starts VersatileWD before reporting Running; an SCM
# dependency on VersatileGPRSScadaTest deadlocks startup (180s timeout).
sc.exe config VersatileWD depend=/ | Out-Null
sc.exe failure VersatileGPRSScadaTest reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
sc.exe failure VersatileWD            reset= 86400 actions= restart/5000/restart/5000/restart/5000 | Out-Null
Write-Host "Services registered (auto-start + recovery)." -ForegroundColor Green

if ($Start) {
    foreach ($n in @("VersatileGPRSScadaTest","VersatileWD")) {
        sc.exe start $n | Out-Null; Start-Sleep 3
        Write-Host ("  {0} -> {1}" -f $n, (Get-Service $n).Status)
    }
}

Write-Host "`nFile_8888 INSTALL COMPLETE" -ForegroundColor Green
Write-Host "Listener: ${ServerIp}:$ListenPort" -ForegroundColor Cyan
Write-Host "Verify:   Test-NetConnection -ComputerName $ServerIp -Port $ListenPort" -ForegroundColor DarkGray
Write-Host "Note:     127.0.0.1 will fail if listener binds to server IP only (expected)." -ForegroundColor DarkGray
