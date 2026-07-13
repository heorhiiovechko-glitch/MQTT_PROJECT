# ChennaiSCADA Production Server — Installation Procedure

**Target platform:** Windows Server 2016/2019/2022 (64-bit)  
**Package date:** July 2026  
**Components:** Three separate install bundles for full production load testing

| Package | Role | Port | Windows service / task |
|---------|------|------|------------------------|
| **File_8888** | TCP device listener + watchdog | 8888 | `VersatileGPRSScadaTest`, `VersatileWD` |
| **File_8881** | TCP device listener (secondary) | 8881 | `VersatileGPRSScada8881` |
| **File_5000** | PHP web dashboard | 5000 | Scheduled task `ChennaiSCADA-Dashboard-5000` |

All three packages can be installed on **one server** or split across servers for load testing.

---

## 1. Server prerequisites (install once, before any package)

### 1.1 Hardware and OS

- **64-bit Windows Server** with Administrator access
- Minimum **4 GB RAM**, **20 GB free disk** (File_5000 alone needs ~170 MB; MySQL data grows with device count)
- Static IPv4 address configured (note the address — installers need it as `-ServerIp`)

### 1.2 .NET Framework 4.8 (required for File_8888 and File_8881)

Check:

```powershell
(Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full").Release -ge 528040
```

If false, download and install [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48).

### 1.3 MySQL 8.0 (required for all three packages)

1. Install **MySQL Server 8.0** (64-bit) from [MySQL Community Downloads](https://dev.mysql.com/downloads/mysql/).
2. Set root password and ensure the service **MySQL80** starts automatically.
3. Open port **3306** locally (default). Remote MySQL is optional if all components run on the same host.
4. Create the application user and master database:

```sql
CREATE DATABASE IF NOT EXISTS va_master CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'chennai_scada_app'@'localhost' IDENTIFIED BY 'ChennaiSCADA_App_2026';
GRANT ALL PRIVILEGES ON va_master.* TO 'chennai_scada_app'@'localhost';
GRANT ALL PRIVILEGES ON `va_%`.* TO 'chennai_scada_app'@'localhost';
FLUSH PRIVILEGES;
```

5. Import your production **va_master** schema and customer databases (`va_muthu`, etc.) from backup, **or** run the bundled SQL scripts after install:

```powershell
cd D:\path\to\File_8888\sql
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p va_master < fix-scada-schema.sql
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p va_master < provision-scada-users.sql
```

6. Verify login:

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u chennai_scada_app -pChennaiSCADA_App_2026 -e "USE va_master; SHOW TABLES;"
```

### 1.4 Windows Firewall (opened automatically by installers)

| Port | Protocol | Purpose |
|------|----------|---------|
| 8888 | TCP | Device TCP traffic (File_8888) |
| 8881 | TCP | Device TCP traffic (File_8881) |
| 5000 | TCP | Web dashboard (File_5000) |
| 3306 | TCP | MySQL (internal only unless remote DB) |

Ensure your **cloud/network firewall** also allows inbound 8888, 8881, and 5000 from field devices and operators.

### 1.5 Device log folders (created automatically by installers)

The TCP services write per-IMEI logs to:

```
C:\inetpub\wwwroot\versatile_log\EventLog\{dd_MM_yyyy}\Type{N}\{IMEI}.txt
C:\inetpub\wwwroot\versatile_log_8881\ErrorLog\
```

---

## 2. Installation order (recommended)

Install in this order on a **new production test server**:

1. **MySQL** + database restore (Section 1.3)
2. **File_8888** — primary TCP listener + watchdog
3. **File_8881** — secondary TCP listener
4. **File_5000** — web dashboard

---

## 3. Install File_8888 (TCP port 8888 + Watchdog)

### 3.1 Copy package

Copy the `File_8888` folder (or unzip `File_8888.zip`) to the server, e.g.:

```
D:\Setup\File_8888\
```

### 3.2 Run installer

Open **PowerShell as Administrator**:

```powershell
cd D:\Setup\File_8888
.\Install-File_8888.ps1 -ServerIp <YOUR_SERVER_IP> -Start
```

**Parameters:**

| Parameter | Default | Description |
|-----------|---------|-------------|
| `-ServerIp` | 103.38.50.83 | IPv4 address devices connect to |
| `-ListenPort` | 8888 | TCP listen port |
| `-SqlServer` | localhost | MySQL host |
| `-SqlUser` / `-SqlPass` | chennai_scada_app / ChennaiSCADA_App_2026 | DB credentials |
| `-SqlMasterDb` | va_master | Master database name |
| `-InstallRoot` | C:\Program Files\ChennaiSCADA | Install directory |
| `-Start` | (switch) | Start services immediately after install |

### 3.3 What gets installed

- Binaries → `C:\Program Files\ChennaiSCADA\8888\`
- Config → `VersatileApp.exe.config` (AES-encrypted IP, port, MySQL)
- License → `License.vlic` (required; service exits without it)
- Services:
  - **VersatileGPRSScadaTest** — listens on `<ServerIp>:8888`
  - **VersatileWD** — restarts 8888 listener if stopped

### 3.4 Verify File_8888

```powershell
Get-Service VersatileGPRSScadaTest, VersatileWD
Get-NetTCPConnection -State Listen -LocalPort 8888
Test-NetConnection -ComputerName 127.0.0.1 -Port 8888
```

Expected: both services **Running**, port **8888 LISTENING**.

---

## 4. Install File_8881 (TCP port 8881)

### 4.1 Copy and install

```powershell
cd D:\Setup\File_8881
.\Install-File_8881.ps1 -ServerIp <YOUR_SERVER_IP> -Start
```

### 4.2 What gets installed

- Binaries → `C:\Program Files\ChennaiSCADA\8881\`
- Service **VersatileGPRSScada8881** — listens on `<ServerIp>:8881`
- No watchdog (watchdog in File_8888 monitors only the 8888 listener)

### 4.3 Verify File_8881

```powershell
Get-Service VersatileGPRSScada8881
Get-NetTCPConnection -State Listen -LocalPort 8881
```

---

## 5. Install File_5000 (PHP dashboard port 5000)

### 5.1 Copy and install

```powershell
cd D:\Setup\File_5000
.\Install-File_5000.ps1 -SqlServer localhost -Start
```

**Parameters:**

| Parameter | Default | Description |
|-----------|---------|-------------|
| `-Port` | 5000 | HTTP listen port |
| `-PhpRoot` | C:\Program Files\ChennaiSCADA\php | PHP runtime |
| `-ScadaRoot` | D:\Scada | PHP application root |
| `-SqlServer` / `-SqlUser` / `-SqlPass` | (same as above) | MySQL connection for dashboard |

### 5.2 What gets installed

- Portable PHP → `C:\Program Files\ChennaiSCADA\php\`
- SCADA PHP app → `D:\Scada\`
- MySQL config patched in `D:\Scada\Lib\config.php`
- Scheduled task **ChennaiSCADA-Dashboard-5000** — starts PHP built-in server at boot
- Firewall rule for TCP 5000

### 5.3 Provision dashboard users (if not already in DB)

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p va_master < sql\provision-scada-users.sql
```

Default accounts after provision:

| Username | Password | Role |
|----------|----------|------|
| admin | Scada@2026 | System admin |
| operator | Scada@2026 | Fleet operator |
| muthu | Scada@2026 | Customer operator (va_muthu) |

### 5.4 Verify File_5000

```powershell
Get-ScheduledTask -TaskName ChennaiSCADA-Dashboard-5000
Get-NetTCPConnection -State Listen -LocalPort 5000
curl.exe -s -o NUL -w "HTTP %{http_code}`n" http://127.0.0.1:5000/
```

Open in browser:

- Login: `http://<YOUR_SERVER_IP>:5000/index.php`
- Dashboard: `http://<YOUR_SERVER_IP>:5000/channel1.php`
- Database management: `http://<YOUR_SERVER_IP>:5000/database_management.php`

---

## 6. Post-install verification checklist

Run on the server after all three packages are installed:

```powershell
# Services
Get-Service MySQL80, VersatileGPRSScadaTest, VersatileGPRSScada8881, VersatileWD |
  Format-Table Name, Status, StartType

# Listening ports
8888, 8881, 5000, 3306 | ForEach-Object {
  $up = [bool](Get-NetTCPConnection -State Listen -LocalPort $_ -ErrorAction SilentlyContinue)
  Write-Host "Port $_ : $(if ($up) { 'LISTENING' } else { 'DOWN' })"
}

# Dashboard HTTP
curl.exe -s -o NUL -w "Dashboard HTTP %{http_code}`n" http://127.0.0.1:5000/
```

| Check | Expected |
|-------|----------|
| MySQL80 | Running, Automatic |
| VersatileGPRSScadaTest | Running, Automatic |
| VersatileGPRSScada8881 | Running, Automatic |
| VersatileWD | Running, Automatic |
| Port 8888 | LISTENING |
| Port 8881 | LISTENING |
| Port 5000 | LISTENING |
| Dashboard login | HTTP 200 at /index.php |

---

## 7. TCP command reference (dashboard → device)

Commands are queued in MySQL and sent when the device next connects on TCP 8888/8881:

| Dashboard button | DB state | TCP payload |
|------------------|----------|-------------|
| Start | 0 | `$CFG<Start>` |
| Pause (Stop) | 1 | `$CFG<Pause>` |
| Quick | 2 | `$CFG<Quick>` |
| Brake | 3 | `$CFG<Brake>` |
| Reset | 4 | `$CFG<Reset>` |

---

## 8. Uninstall / reinstall

### Stop and remove TCP services (8888 package)

```powershell
sc.exe stop VersatileGPRSScadaTest
sc.exe stop VersatileWD
sc.exe delete VersatileGPRSScadaTest
sc.exe delete VersatileWD
```

### Stop and remove 8881 service

```powershell
sc.exe stop VersatileGPRSScada8881
sc.exe delete VersatileGPRSScada8881
```

### Remove dashboard task

```powershell
Unregister-ScheduledTask -TaskName ChennaiSCADA-Dashboard-5000 -Confirm:$false
```

Re-run the appropriate `Install-File_*.ps1` script to reinstall. Installers are idempotent.

---

## 9. Troubleshooting

| Symptom | Likely cause | Fix |
|---------|--------------|-----|
| Service starts then stops immediately | Missing or expired `License.vlic` | Ensure `License.vlic` is next to `VersatileGPRSScada.exe` |
| Service running but port not listening | Wrong IP in config | Re-run installer with correct `-ServerIp` |
| MySQL connection errors | Wrong credentials or missing DB | Verify user grants; check `VersatileApp.exe.config` via reinstall |
| Dashboard HTTP 000 / connection refused | PHP task not running | Run `Get-ScheduledTask ChennaiSCADA-Dashboard-5000`; start manually with `start-scada-dashboard.cmd` |
| Devices connect but no DB writes | Customer DB missing | Create `va_*` database; register device in `va_master.device_register` |
| Raw Data View empty (File mode) | Log folder missing | Ensure `C:\inetpub\wwwroot\versatile_log\EventLog` exists and TCP services are writing |

### Log locations

| Component | Log path |
|-----------|----------|
| TCP device packets | `C:\inetpub\wwwroot\versatile_log\EventLog\{date}\Type{N}\{IMEI}.txt` |
| TCP errors | `C:\inetpub\wwwroot\versatile_log_8881\ErrorLog\` |
| Dashboard startup | `File_5000\logs\scada-dashboard-startup.log` (after install) |
| MySQL | `C:\ProgramData\MySQL\MySQL Server 8.0\Data\*.err` |

---

## 10. Package contents summary

### File_8888

```
File_8888/
  Install-File_8888.ps1
  README.md
  payload/          (64-bit exes, DLLs, License.vlic)
  sql/              (provision-scada-users.sql, fix-scada-schema.sql)
```

### File_8881

```
File_8881/
  Install-File_8881.ps1
  README.md
  payload/          (64-bit exes, DLLs, License.vlic)
  sql/
```

### File_5000

```
File_5000/
  Install-File_5000.ps1
  README.md
  payload/
    php/            (portable PHP 8.x 64-bit)
    scada/          (full PHP SCADA application)
  sql/
```

---

## 11. Support contacts

For load-test deployment on a new 64-bit server, deliver all three packages plus this document.  
After installation, confirm the checklist in Section 6 before pointing production devices to the new server IP.
