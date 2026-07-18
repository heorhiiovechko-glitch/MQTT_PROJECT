# Quick admin page audit for SCADA dashboard
$base = 'http://127.0.0.1:8080'
$pass = 'Scada%402026'

function Get-AdminCookie {
    param([string]$LoginPath, [hashtable]$Body, [string]$Base)
    try {
        $r = Invoke-WebRequest -Uri "$Base$LoginPath" -Method POST -Body $Body `
            -ContentType 'application/x-www-form-urlencoded' -UseBasicParsing -MaximumRedirection 0 -ErrorAction Stop
    } catch {
        $r = $_.Exception.Response
    }
    $setCookie = $r.Headers['Set-Cookie']
    if (-not $setCookie) { return $null }
    return ($setCookie -split ';')[0]
}

function Test-Page {
    param([string]$Url, [string]$Cookie, [string]$Label)
    $hdr = @{ Cookie = $Cookie }
    $result = [ordered]@{
        Page = $Label
        Url = $Url
        Status = 'ERR'
        Size = 0
        Issue = ''
    }
    try {
        $r = Invoke-WebRequest -Uri $Url -Headers $hdr -UseBasicParsing -TimeoutSec 25
        $result.Status = [int]$r.StatusCode
        $result.Size = $r.Content.Length
        $c = $r.Content
        if ($c -match 'Fatal error|Parse error|mysqli_sql_exception|Table ''[^'']+'' doesn''t exist|Unknown column') {
            $m = [regex]::Match($c, '(Fatal error[^<\n]{0,120}|Table ''[^'']+'' doesn''t exist|Unknown column[^<\n]{0,80})')
            $result.Issue = $m.Groups[1].Value
        } elseif ($c -match 'Username or Password is incorrect|SCADA - Login' -and $Url -notmatch 'index\.php') {
            $result.Issue = 'Redirected to login or auth failed'
        } elseif ($c -match 'SCADA Dashboard' -and $Label -eq 'channel1 (landing)') {
            $result.Issue = if ($c -match '/ 0</span>|Mysql_Record_Count.*0') { 'OK shell but 0 devices (User_Type 1)' } else { '' }
        } elseif ($result.Size -lt 800 -and $Url -notmatch 'Logout') {
            $result.Issue = 'Very short response'
        }
    } catch {
        $result.Issue = $_.Exception.Message.Substring(0, [Math]::Min(100, $_.Exception.Message.Length))
    }
    return [pscustomobject]$result
}

# Root login (main dashboard)
$rootCookie = Get-AdminCookie -LoginPath '/index.php' -Base $base -Body @{
    signin_submit = 'Sign In'; username = 'admin'; password = 'Scada@2026'
}
Write-Host "Root cookie: $(if ($rootCookie) { $rootCookie.Substring(0, [Math]::Min(50, $rootCookie.Length)) + '...' } else { 'FAILED' })"

# gogreen login (admin panel)
$ggCookie = Get-AdminCookie -LoginPath '/gogreen/index.php' -Base $base -Body @{
    Login_Submit = 'Login'; uname = 'admin'; upass = 'Scada@2026'
}
Write-Host "Gogreen cookie: $(if ($ggCookie) { $ggCookie.Substring(0, [Math]::Min(50, $ggCookie.Length)) + '...' } else { 'FAILED' })"
Write-Host ""

$rootPages = @(
    @{ Label = 'channel1 (landing)'; Path = '/dashboard.php' },
    @{ Label = 'channel1_tableview'; Path = '/channel1_tableview.php' },
    @{ Label = 'Change_Password (root)'; Path = '/Change_Password.php' }
)

$gogreenPages = @(
    @{ Label = 'Home'; Path = '/gogreen/Home.php' },
    @{ Label = 'Add Account'; Path = '/gogreen/Add_Account.php' },
    @{ Label = 'List Accounts'; Path = '/gogreen/List_Owner_Accounts.php' },
    @{ Label = 'Add User Type'; Path = '/gogreen/Add_User_Type.php' },
    @{ Label = 'List User Type'; Path = '/gogreen/List_User_Type.php' },
    @{ Label = 'List All Account'; Path = '/gogreen/List_All_Account.php' },
    @{ Label = 'Add Device Type'; Path = '/gogreen/Add_Device_Type.php' },
    @{ Label = 'List Device Type'; Path = '/gogreen/List_Device_Type.php' },
    @{ Label = 'Add Device'; Path = '/gogreen/Add_Device.php' },
    @{ Label = 'List Device'; Path = '/gogreen/List_Device.php' },
    @{ Label = 'WT Login DATA'; Path = '/gogreen/WTLOGIN_Data.php' },
    @{ Label = 'WT System DATA'; Path = '/gogreen/WTSYS_Data.php' },
    @{ Label = 'Raw DATA'; Path = '/gogreen/Raw_Data.php' },
    @{ Label = 'Invalid DATA'; Path = '/gogreen/Invalid_Data.php' },
    @{ Label = 'List Windmill Status'; Path = '/gogreen/List_Windmill_Status.php' }
)

Write-Host '=== ROOT DASHBOARD (admin via /index.php) ===' -ForegroundColor Cyan
$rootResults = @()
foreach ($p in $rootPages) {
    $rootResults += Test-Page -Url ($base + $p.Path) -Cookie $rootCookie -Label $p.Label
}
$rootResults | Format-Table Page, Status, Size, Issue -AutoSize

Write-Host '=== GOGREEN ADMIN (admin via /gogreen/index.php) ===' -ForegroundColor Cyan
$ggResults = @()
foreach ($p in $gogreenPages) {
    $ggResults += Test-Page -Url ($base + $p.Path) -Cookie $ggCookie -Label $p.Label
}
$ggResults | Format-Table Page, Status, Size, Issue -AutoSize

# Count devices admin should see on channel1
Write-Host '=== DATA ACCURACY CHECKS ===' -ForegroundColor Cyan
$ch = Test-Page -Url ($base + '/dashboard.php') -Cookie $rootCookie -Label 'channel1'
$devCount = if ($ch.Size -gt 0) {
    $r2 = Invoke-WebRequest -Uri ($base + '/dashboard.php') -Headers @{ Cookie = $rootCookie } -UseBasicParsing
    if ($r2.Content -match '/\s*(\d+)\s*</span>\s*$|/(\d+)</span>') { $matches[1] } else { '?' }
} else { 'n/a' }
Write-Host "  channel1 device count shown: $devCount (expected 0 for User_Type_ID=1)"
Write-Host "  Registered devices in DB: $((mysql -u chennai_scada_app -p'ChennaiSCADA_App_2026' -N -e 'SELECT COUNT(*) FROM va_master.device_register' 2>$null))"
Write-Host "  user_master rows: $((mysql -u chennai_scada_app -p'ChennaiSCADA_App_2026' -N -e 'SELECT COUNT(*) FROM va_master.user_master' 2>$null))"
