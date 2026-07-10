function Resolve-WindOpsConfig {
    param(
        [string]$ConfigFile,
        [hashtable]$Overrides = @{}
    )

    $cfg = @{
        server = @{ ip = "127.0.0.1" }
        ports = @{
            tcp8888 = 8888; tcp8881 = 8881; mqttTls = 8883; mqttPlain = 1883
            api = 3001; dashboard = 4173; mysql = 3306
        }
        paths = @{
            repoRoot = "D:\MQTT"
            chennaiScadaDir = "C:\Program Files\ChennaiSCADA"
            versatileAppConfig = ""
            emqxBin = "C:\WindOps\tools\emqx\bin"
            legacyDeviceLogDir = "C:\inetpub\wwwroot\versatile_log\EventLog"
        }
        logs = @{}
        mysql = @{
            host = "localhost"; port = 3306; database = "va_master"
            user = "chennai_scada_app"; password = ""
            versatileDbUser = ""; versatileDbPassword = ""
        }
        sms = @{
            enabled = $true; provider = "nettyfish"
            apiUrl = ""; apiKey = ""; clientId = ""
            senderId = "VSCADA"; password = ""; extra = "&fl=0&gwid=2"
        }
        twoWay = @{ mode = "tcp" }
    }

    if ($ConfigFile -and (Test-Path $ConfigFile)) {
        $fromFile = Get-Content $ConfigFile -Raw | ConvertFrom-Json
        foreach ($section in @("server", "ports", "paths", "logs", "mysql", "sms", "twoWay")) {
            if ($fromFile.PSObject.Properties.Name -contains $section) {
                $fromFile.$section.PSObject.Properties | ForEach-Object {
                    $cfg[$section][$_.Name] = $_.Value
                }
            }
        }
    }

    foreach ($key in $Overrides.Keys) {
        $parts = $key -split '\.'
        if ($parts.Count -eq 2) {
            $cfg[$parts[0]][$parts[1]] = $Overrides[$key]
        }
    }

    $root = $cfg.paths.repoRoot
    if (-not $cfg.logs.windopsBackend) { $cfg.logs.windopsBackend = Join-Path $root "backend\logs" }
    if (-not $cfg.logs.windopsUnregistered) { $cfg.logs.windopsUnregistered = Join-Path $root "backend\logs\unregistered_devices.log" }
    if (-not $cfg.logs.windopsDatabase) { $cfg.logs.windopsDatabase = Join-Path $root "backend\data\windops.db" }

    return $cfg
}

function Get-MySqlConnectionString {
    param($MysqlCfg)
    $pwd = $MysqlCfg.password
    return "Server=$($MysqlCfg.host);Port=$($MysqlCfg.port);Database=$($MysqlCfg.database);CharSet=utf8;Uid=$($MysqlCfg.user);Pwd=$pwd;"
}

function Set-AppSetting {
    param(
        [Parameter(Mandatory)][xml]$XmlDoc,
        [Parameter(Mandatory)][string]$Key,
        [Parameter(Mandatory)][string]$Value
    )
    $node = $XmlDoc.SelectSingleNode("//appSettings/add[@key='$Key']")
    if ($node) {
        $node.SetAttribute("value", $Value)
        return $true
    }
    return $false
}

function Set-VersatileUserSetting {
    param(
        [Parameter(Mandatory)][xml]$XmlDoc,
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][string]$Value
    )
    $node = $XmlDoc.SelectSingleNode("//setting[@name='$Name']/value")
    if ($node) {
        $node.InnerText = $Value
        return $true
    }
    return $false
}
