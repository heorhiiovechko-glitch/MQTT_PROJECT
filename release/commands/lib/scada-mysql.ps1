# Shared MySQL helpers for ChennaiSCADA client setup scripts.

function Get-ScadaReleaseRoot {
    param([string]$FromDir = $PSScriptRoot)
    $dir = $FromDir
    for ($i = 0; $i -lt 5; $i++) {
        if ((Test-Path (Join-Path $dir "database")) -and (Test-Path (Join-Path $dir "File_8888"))) {
            return (Resolve-Path $dir).Path
        }
        $parent = Split-Path $dir -Parent
        if (-not $parent -or $parent -eq $dir) { break }
        $dir = $parent
    }
    $fallback = Split-Path $FromDir -Parent
    if ($fallback) { return $fallback }
    return $FromDir
}

function Resolve-ScadaPayloadDir {
    param(
        [Parameter(Mandatory)][string]$PackageName,
        [string]$FromDir = $PSScriptRoot
    )
    $root = Get-ScadaReleaseRoot -FromDir $FromDir
    foreach ($c in @(
        (Join-Path $root "$PackageName\payload"),
        (Join-Path $FromDir "payload"),
        (Join-Path (Split-Path $FromDir -Parent) "$PackageName\payload")
    )) {
        if (Test-Path $c) { return (Resolve-Path $c).Path }
    }
    return (Join-Path $root "$PackageName\payload")
}

function Get-ScadaDatabaseDir {
    param([string]$FromDir = $PSScriptRoot)
    $dir = $FromDir
    for ($i = 0; $i -lt 4; $i++) {
        $candidate = Join-Path $dir "database"
        if (Test-Path (Join-Path $candidate "provision-scada-users.sql")) {
            return (Resolve-Path $candidate).Path
        }
        $parent = Split-Path $dir -Parent
        if (-not $parent -or $parent -eq $dir) { break }
        $dir = $parent
    }
    return $null
}

function Get-ScadaSqlFile {
    param(
        [Parameter(Mandatory)][string]$FileName,
        [string]$FromDir = $PSScriptRoot
    )
    $dbDir = Get-ScadaDatabaseDir -FromDir $FromDir
    if ($dbDir) {
        $path = Join-Path $dbDir $FileName
        if (Test-Path $path) { return $path }
    }
    foreach ($p in @(
        (Join-Path $FromDir "sql\$FileName"),
        (Join-Path (Split-Path $FromDir -Parent) "sql\$FileName"),
        (Join-Path (Split-Path $FromDir -Parent) $FileName)
    )) {
        if (Test-Path $p) { return $p }
    }
    return $null
}

function Get-MySqlExe {
    $cmd = Get-Command mysql -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    foreach ($path in @(
        "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe",
        "C:\Program Files\MySQL\MySQL Server 5.7\bin\mysql.exe"
    )) {
        if (Test-Path $path) { return $path }
    }
    return $null
}

function Get-MySqlDumpExe {
    $mysql = Get-MySqlExe
    if ($mysql) {
        $dump = Join-Path (Split-Path $mysql -Parent) "mysqldump.exe"
        if (Test-Path $dump) { return $dump }
    }
    foreach ($path in @(
        "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe",
        "C:\Program Files\MySQL\MySQL Server 5.7\bin\mysqldump.exe"
    )) {
        if (Test-Path $path) { return $path }
    }
    return $null
}

function Get-CustomerDatabaseNames {
    param(
        [string]$SqlMasterDb = "va_master",
        [string]$User = "root",
        [string]$Password = "",
        [switch]$PromptForPassword
    )
    $names = @()
    try {
        $rows = @(Invoke-MySql -Query "SELECT DISTINCT db_name FROM $SqlMasterDb.device_register WHERE db_name IS NOT NULL AND db_name <> '' AND db_name <> '$SqlMasterDb';" `
            -User $User -Password $Password -PromptForPassword:$PromptForPassword)
        foreach ($row in $rows) {
            $n = "$row".Trim()
            if ($n -and $names -notcontains $n) { $names += $n }
        }
    } catch { }

    if ($names.Count -eq 0) {
        try {
            $rows = @(Invoke-MySql -Query "SELECT SCHEMA_NAME FROM information_schema.SCHEMATA WHERE SCHEMA_NAME LIKE 'va\\_%' AND SCHEMA_NAME <> '$SqlMasterDb' ORDER BY SCHEMA_NAME;" `
                -User $User -Password $Password -PromptForPassword:$PromptForPassword)
            foreach ($row in $rows) {
                $n = "$row".Trim()
                if ($n -and $names -notcontains $n) { $names += $n }
            }
        } catch { }
    }
    return $names
}

function Export-MySqlDatabase {
    param(
        [Parameter(Mandatory)][string]$Database,
        [Parameter(Mandatory)][string]$OutFile,
        [string]$User = "root",
        [string]$Password = "",
        [switch]$PromptForPassword
    )
    $dump = Get-MySqlDumpExe
    if (-not $dump) { throw "mysqldump.exe not found. Install MySQL 8.0 first." }

    $outDir = Split-Path $OutFile -Parent
    if ($outDir -and -not (Test-Path $outDir)) {
        New-Item -ItemType Directory -Force -Path $outDir | Out-Null
    }

    $args = @("-u", $User, "--single-transaction", "--routines", "--triggers", "--set-gtid-purged=OFF", "--databases", $Database)
    if ($PromptForPassword) {
        $args += "-p"
    } elseif ($Password) {
        $args += "-p$Password"
    }

    $prev = $env:MYSQL_PWD
    if ($Password -and -not $PromptForPassword) { $env:MYSQL_PWD = $Password }
    try {
        & $dump @args | Set-Content -LiteralPath $OutFile -Encoding UTF8
        if ($LASTEXITCODE -ne 0) { throw "mysqldump failed for $Database (exit $LASTEXITCODE)" }
        if (-not (Test-Path $OutFile) -or (Get-Item -LiteralPath $OutFile).Length -lt 1024) {
            throw "Export of $Database looks empty (< 1 KB). Check MySQL credentials and database name."
        }
    } finally {
        if ($null -ne $prev) { $env:MYSQL_PWD = $prev } else { Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue }
    }
}

function Get-MySqlScalar {
    param([Parameter(Mandatory)][string]$Query, [string]$Database = "", [string]$User = "root", [string]$Password = "", [switch]$PromptForPassword)
    $rows = @(Invoke-MySql -Query $Query -Database $Database -User $User -Password $Password -PromptForPassword:$PromptForPassword)
    if ($rows.Count -eq 0) { return $null }
    return $rows[-1]
}

function Invoke-MySql {
    param(
        [Parameter(Mandatory)][string]$Query,
        [string]$Database = "",
        [string]$User = "root",
        [string]$Password = "",
        [switch]$PromptForPassword
    )
    $mysql = Get-MySqlExe
    if (-not $mysql) { throw "mysql.exe not found. Install MySQL 8.0 first." }

    $args = @("-u", $User, "--batch", "--skip-column-names")
    if ($Database) { $args += $Database }
    if ($PromptForPassword) {
        $args += "-p"
    } elseif ($Password) {
        $args += "-p$Password"
    }

    $prev = $env:MYSQL_PWD
    if ($Password -and -not $PromptForPassword) { $env:MYSQL_PWD = $Password }
    try {
        $output = & $mysql @args -e $Query 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw ($output | Out-String).Trim()
        }
        return $output
    } finally {
        if ($null -ne $prev) { $env:MYSQL_PWD = $prev } else { Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue }
    }
}

function Import-MySqlFile {
    param(
        [Parameter(Mandatory)][string]$SqlFile,
        [string]$Database = "",
        [string]$User = "root",
        [string]$Password = "",
        [switch]$PromptForPassword
    )
    if (-not (Test-Path $SqlFile)) { throw "SQL file not found: $SqlFile" }

    $mysql = Get-MySqlExe
    if (-not $mysql) { throw "mysql.exe not found. Install MySQL 8.0 first." }

    $args = @("-u", $User)
    if ($Database) { $args += $Database }
    if ($PromptForPassword) {
        $args += "-p"
    } elseif ($Password) {
        $args += "-p$Password"
    }

    $prev = $env:MYSQL_PWD
    if ($Password -and -not $PromptForPassword) { $env:MYSQL_PWD = $Password }
    try {
        Get-Content -LiteralPath $SqlFile -Raw | & $mysql @args
        if ($LASTEXITCODE -ne 0) { throw "mysql import failed (exit $LASTEXITCODE)" }
    } finally {
        if ($null -ne $prev) { $env:MYSQL_PWD = $prev } else { Remove-Item Env:MYSQL_PWD -ErrorAction SilentlyContinue }
    }
}

function Get-VaMasterState {
    param(
        [string]$SqlMasterDb = "va_master",
        [string]$RootUser = "root",
        [string]$RootPassword = "",
        [switch]$PromptForPassword
    )
    $dbExists = $false
    $tableCount = 0
    $deviceCount = 0
    $hasDeviceRegister = $false

    try {
        $dbExists = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.SCHEMATA WHERE SCHEMA_NAME='$SqlMasterDb';" `
            -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword) -eq 1
    } catch {
        return @{
            DbExists = $false; TableCount = 0; DeviceCount = 0; HasDeviceRegister = $false
            Recommendation = 'import_required'; Error = $_.Exception.Message
        }
    }

    if ($dbExists) {
        $tableCount = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$SqlMasterDb';" `
            -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
        $hasDeviceRegister = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$SqlMasterDb' AND table_name='device_register';" `
            -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword) -eq 1
        if ($hasDeviceRegister) {
            $deviceCount = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM $SqlMasterDb.device_register;" `
                -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
        }
    }

    $rec = 'import_required'
    if ($dbExists -and $deviceCount -gt 0) { $rec = 'use_existing' }
    elseif ($dbExists -and $tableCount -gt 0) { $rec = 'confirm_with_customer' }

    return @{
        DbExists = $dbExists
        TableCount = $tableCount
        DeviceCount = $deviceCount
        HasDeviceRegister = $hasDeviceRegister
        Recommendation = $rec
    }
}

function Get-ScadaDbConfigPath {
    param([string]$FromDir = $PSScriptRoot)
    Join-Path $FromDir "scada-db.config.json"
}

function Save-ScadaDbConfig {
    param([hashtable]$Config, [string]$FromDir = $PSScriptRoot)
    $path = Get-ScadaDbConfigPath -FromDir $FromDir
    $Config | ConvertTo-Json | Set-Content -Path $path -Encoding UTF8
}

function Read-ScadaDbConfig {
    param([string]$FromDir = $PSScriptRoot)
    $path = Get-ScadaDbConfigPath -FromDir $FromDir
    if (-not (Test-Path $path)) { return $null }
    Get-Content $path -Raw | ConvertFrom-Json
}

function Grant-ScadaDbUser {
    param(
        [string]$SqlUser,
        [string]$SqlPass,
        [string]$SqlMasterDb = "va_master",
        [string]$RootUser = "root",
        [string]$RootPassword = "",
        [switch]$PromptForPassword,
        [switch]$CreateIfMissing
    )
    if ($CreateIfMissing) {
        $exists = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM mysql.user WHERE user='$SqlUser' AND host='localhost';" `
            -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword)
        if ($exists -eq 0) {
            Invoke-MySql -Query "CREATE USER '$SqlUser'@'localhost' IDENTIFIED BY '$SqlPass';" `
                -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
        } else {
            Invoke-MySql -Query "ALTER USER '$SqlUser'@'localhost' IDENTIFIED BY '$SqlPass';" `
                -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
        }
    }
    $sql = @"
GRANT ALL PRIVILEGES ON ${SqlMasterDb}.* TO '$SqlUser'@'localhost';
GRANT ALL PRIVILEGES ON ``va_%``.* TO '$SqlUser'@'localhost';
FLUSH PRIVILEGES;
"@
    Invoke-MySql -Query $sql -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
}

function New-ScadaDbUser {
    param(
        [string]$SqlUser = "chennai_scada_app",
        [string]$SqlPass = "ChennaiSCADA_App_2026",
        [string]$SqlMasterDb = "va_master",
        [string]$RootUser = "root",
        [string]$RootPassword = "",
        [switch]$PromptForPassword
    )
    $sql = @"
CREATE DATABASE IF NOT EXISTS $SqlMasterDb CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
DROP USER IF EXISTS '$SqlUser'@'localhost';
CREATE USER '$SqlUser'@'localhost' IDENTIFIED BY '$SqlPass';
GRANT ALL PRIVILEGES ON ${SqlMasterDb}.* TO '$SqlUser'@'localhost';
GRANT ALL PRIVILEGES ON ``va_%``.* TO '$SqlUser'@'localhost';
FLUSH PRIVILEGES;
"@
    Invoke-MySql -Query $sql -User $RootUser -Password $RootPassword -PromptForPassword:$PromptForPassword
}

function Test-VaMasterReady {
    param(
        [string]$SqlServer = "localhost",
        [string]$SqlPort = "3306",
        [string]$SqlUser = "chennai_scada_app",
        [string]$SqlPass = "ChennaiSCADA_App_2026",
        [string]$SqlMasterDb = "va_master",
        [int]$MinDevices = 1
    )
    $issues = @()

    $mysqlSvc = Get-Service MySQL80 -ErrorAction SilentlyContinue
    if (-not $mysqlSvc -or $mysqlSvc.Status -ne 'Running') {
        $issues += "MySQL80 service is not running"
    }

    if (-not (Get-MySqlExe)) {
        $issues += "mysql.exe not found"
        return @{ Ok = $false; Issues = $issues; TableCount = 0; DeviceCount = 0 }
    }

    try {
        $tableCount = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$SqlMasterDb';" -User $SqlUser -Password $SqlPass)
    } catch {
        $issues += "Cannot connect as $SqlUser : $($_.Exception.Message)"
        return @{ Ok = $false; Issues = $issues; TableCount = 0; DeviceCount = 0 }
    }

    $hasDeviceRegister = $false
    $deviceCount = 0
    try {
        $hasDeviceRegister = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$SqlMasterDb' AND table_name='device_register';" -User $SqlUser -Password $SqlPass) -eq 1
        if ($hasDeviceRegister) {
            $deviceCount = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM device_register;" -Database $SqlMasterDb -User $SqlUser -Password $SqlPass)
        }
    } catch {
        $issues += "device_register check failed: $($_.Exception.Message)"
    }

    if (-not $hasDeviceRegister) {
        $issues += "Table $SqlMasterDb.device_register is missing - import production va_master backup first"
    } elseif ($deviceCount -lt $MinDevices) {
        $issues += "device_register has $deviceCount row(s); expected at least $MinDevices"
    }

    $smsCount = 0
    try {
        $smsCount = [int](Get-MySqlScalar -Query "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema='$SqlMasterDb' AND table_name='sms_alert';" -User $SqlUser -Password $SqlPass)
        if ($smsCount -eq 0) { $issues += "Table $SqlMasterDb.sms_alert is missing" }
    } catch { }

    return @{
        Ok = ($issues.Count -eq 0)
        Issues = $issues
        TableCount = $tableCount
        DeviceCount = $deviceCount
    }
}

function Test-HttpEndpoint {
    param(
        [Parameter(Mandatory)][string]$Url,
        [int]$TimeoutSec = 5
    )
    try {
        $resp = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec $TimeoutSec
        return [string]$resp.StatusCode
    } catch {
        if ($_.Exception.Response) { return [string][int]$_.Exception.Response.StatusCode }
        return "000"
    }
}
