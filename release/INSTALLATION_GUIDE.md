# ChennaiSCADA — Complete Installation Guide

This guide walks you through installing ChennaiSCADA on a Windows Server, step by step.

**Read this first:** If the server **already has a database** with customer device data, follow **Path A**.  
If the server is **new/empty**, follow **Path B**.

> **Important:** Never import a database backup on a server that already has live data unless you intentionally want to **delete all existing data**. The install scripts now block accidental deletion by default.

**Migrating from an old server to a new server?** See **`MIGRATION_GUIDE.md`** — export on the old server, deploy on the new server.

---

## What you are installing

| Component | Folder | What it does | Port |
|-----------|--------|--------------|------|
| TCP Listener | `File_8888` | Receives data from field devices | 8888 |
| TCP Listener (optional) | `File_8881` | Secondary device channel | 8881 |
| Web Dashboard | `File_5000` | Operator web interface | 5000 |
| Database scripts | `database` | SQL patches (shared) | — |
| Install commands | `commands` | All PowerShell scripts | — |

---

## Step 0 — Copy files to the server

Copy the entire release folder to the server, for example:

```
C:\Versatile_App\
  INSTALLATION_GUIDE.md     ← this file
  commands\                 ← run all scripts from here
  database\                 ← SQL scripts
  File_8888\payload\        ← program files for port 8888
  File_8881\payload\        ← program files for port 8881
  File_5000\payload\        ← PHP dashboard files
```

**Do not** delete or rename the `commands`, `database`, or `File_*` folders.

---

## Step 1 — Open Administrator PowerShell

1. Click **Start**
2. Type **PowerShell**
3. Right-click **Windows PowerShell**
4. Click **Run as administrator**
5. Click **Yes** on the security prompt

All remaining steps run in this window.

---

## Step 2 — Go to the commands folder

```powershell
cd C:\Versatile_App\commands
```

You will run every install command from this folder.

---

## Step 3 — Check prerequisites

### 3.1 Check .NET Framework 4.8

```powershell
(Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full").Release -ge 528040
```

**Expected result:** `True`

If `False`, install [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) and restart.

### 3.2 Check MySQL is installed and running

```powershell
Get-Service MySQL80
```

**Expected result:** `Status : Running`

If MySQL is not installed, install **MySQL 8.0 MSI** (64-bit) from [mysql.com](https://dev.mysql.com/downloads/mysql/).  
During setup, set a **root password** and write it down.

If MySQL80 won't start because port 3306 is busy, another MySQL is already running — use that instance.

---

## Step 4 — Check the database situation (READ ONLY)

**This step does not change anything.** It tells you which path to follow.

```powershell
cd C:\Versatile_App\commands
.\Test-DatabaseState.ps1 -PromptForPassword
```

Enter the MySQL **root** password when prompted.

### How to read the result

| Message | Meaning | What to do next |
|---------|---------|-----------------|
| `EXISTING DATABASE WITH DATA` | Server already has `va_master` with devices | **Path A** (Step 5A) |
| `Database missing or empty` | No production data on this server | **Path B** (Step 5B) |
| `no devices - confirm with customer` | Database exists but empty/partial | Ask customer before importing |

---

# Path A — Server ALREADY has a database (most customer deployments)

Use this when the customer server already runs ChennaiSCADA or has `va_master` with device records.

### Step 5A — Get the existing MySQL username and password

Ask the customer (or check their existing config) for:

| Setting | Example | Notes |
|---------|---------|-------|
| MySQL username | `vscada`, `chennai_scada_app` | Must have access to `va_master` |
| MySQL password | *(their password)* | Do not use a default if they have their own |
| Database name | `va_master` | Usually `va_master` |

### Step 6A — Connect using existing credentials (safe — no import)

```powershell
cd C:\Versatile_App\commands

.\Configure-Database.ps1 -UseExisting -SqlUser <THEIR_USERNAME> -SqlPass <THEIR_PASSWORD> -SaveConfig
```

**Example** (replace with real credentials):

```powershell
.\Configure-Database.ps1 -UseExisting -SqlUser vscada -SqlPass "CustomerPass123" -SaveConfig
```

**What this does:**
- Connects to the **existing** database
- Does **NOT** drop or import anything
- Applies safe schema patches only (skips if already applied)
- Saves settings to `scada-db.config.json` for later install steps

**Expected result:**

```
[OK] Connected to existing va_master (9 devices, 18 tables)
[OK] Database configuration complete
```

If you see `Cannot connect`, the username or password is wrong — verify with the customer.

### Step 7A — Verify database is ready

```powershell
.\Test-ScadaPrereqs.ps1 -ServerIp <YOUR_SERVER_IP> -SqlUser <THEIR_USERNAME> -SqlPass <THEIR_PASSWORD>
```

Replace `<YOUR_SERVER_IP>` with the server's real IPv4 address (e.g. `64.202.189.237`).

**Expected result:**

```
device_register rows: 9   (or any number > 0)
[OK] Ready to install File_8888 / File_5000
```

### Step 8A — Configure SMS (if needed)

SMS settings are stored in the database table `va_master.sms_alert`.

Log into MySQL as root or the app user and update with the customer's SMS vendor details:

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u <THEIR_USERNAME> -p
```

```sql
USE va_master;
SELECT smsservername, smsenable, smssid FROM sms_alert;

-- Update only if customer provides new SMS vendor details:
UPDATE sms_alert SET
  smsservername = 'client_vendor',
  smshttplink     = 'https://their-sms-api.com/push?',
  smsenable       = '1',
  smsapikey       = 'apikey=THEIR_KEY',
  smsclientid     = '&clientId=THEIR_CLIENT_ID',
  smssid          = 'THEIR_SENDER_ID';
EXIT;
```

Skip this if SMS is already configured and working.

### Step 9A — Install ChennaiSCADA services

```powershell
cd C:\Versatile_App\commands

.\Install-All.ps1 -ServerIp <YOUR_SERVER_IP> -UseExistingDatabase `
  -SqlUser <THEIR_USERNAME> -SqlPass <THEIR_PASSWORD> -Start
```

**What this does:**
- Installs TCP listener on port **8888** (+ watchdog)
- Installs web dashboard on port **5000**
- Uses the **existing** database — no import

Add `-Install8881` if you also need port 8881:

```powershell
.\Install-All.ps1 -ServerIp <YOUR_SERVER_IP> -UseExistingDatabase `
  -SqlUser vscada -SqlPass "CustomerPass123" -Install8881 -Start
```

### Step 10A — Verify installation

```powershell
Get-Service VersatileGPRSScadaTest, VersatileWD
Test-NetConnection -ComputerName <YOUR_SERVER_IP> -Port 8888
(Invoke-WebRequest http://127.0.0.1:5000/ -UseBasicParsing).StatusCode
```

Open a browser: `http://<YOUR_SERVER_IP>:5000/index.php`

| Check | Expected |
|-------|----------|
| Services Running | VersatileGPRSScadaTest, VersatileWD |
| Port 8888 | TcpTestSucceeded = True (use **server IP**, not 127.0.0.1) |
| Dashboard | HTTP 200, login page appears |

---

# Path B — NEW server (no existing database)

Use this when installing on a fresh server with no `va_master` data.

### Step 5B — Obtain a database backup

You need a `.sql` backup file from the **old production server**, for example:

```
chennai_va_master 20260617 2024.sql
```

A real backup is typically **100 KB to 100+ MB**. A file of only a few KB is empty and will not work.

### Step 6B — Import the backup (new/empty server only)

```powershell
cd C:\Versatile_App\commands

.\Configure-Database.ps1 -ImportFrom "C:\scada\chennai_va_master 20260617 2024.sql" `
  -RecreateUser -PromptForPassword -SaveConfig
```

Enter MySQL **root** password when prompted.

**What this does:**
- Creates `va_master` if it does not exist
- Imports all device data from the backup
- Creates user `chennai_scada_app` (default password `ChennaiSCADA_App_2026`)
- Provisions dashboard login users

**If the script stops with "EXISTING DATABASE WITH DATA DETECTED"** — the server is not empty.  
Go back to **Path A** instead. Do **not** use `-FreshImport` unless you intend to delete all data.

### Step 7B — Import customer databases (if needed)

Check which extra databases are required:

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u chennai_scada_app -pChennaiSCADA_App_2026 -e "
  USE va_master;
  SELECT DISTINCT db_name FROM device_register WHERE db_name <> '' AND db_name <> 'va_master';
"
```

For each missing database (e.g. `va_muthu`):

```powershell
.\Import-CustomerDb.ps1 -SqlFile "C:\scada\va_muthu.sql" -Database va_muthu -PromptForPassword
```

### Step 8B — Verify and install

```powershell
.\Test-ScadaPrereqs.ps1 -ServerIp <YOUR_SERVER_IP>
.\Install-All.ps1 -ServerIp <YOUR_SERVER_IP> -UseExistingDatabase -Start
```

Then verify as in **Step 10A**.

---

## Installing step-by-step (instead of Install-All)

If you prefer to install one component at a time:

```powershell
cd C:\Versatile_App\commands

# 1. Database (pick one)
.\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass>          # existing DB
.\Configure-Database.ps1 -ImportFrom "C:\scada\va_master.sql" -RecreateUser  # new DB

# 2. Pre-flight
.\Test-ScadaPrereqs.ps1 -ServerIp <YOUR_SERVER_IP> -SqlUser <user> -SqlPass <pass>

# 3. TCP 8888 + watchdog
.\Install-File_8888.ps1 -ServerIp <YOUR_SERVER_IP> -SqlUser <user> -SqlPass <pass> -Start

# 4. TCP 8881 (optional)
.\Install-File_8881.ps1 -ServerIp <YOUR_SERVER_IP> -SqlUser <user> -SqlPass <pass> -Start

# 5. Web dashboard
.\Install-File_5000.ps1 -SqlUser <user> -SqlPass <pass> -Start
```

Always pass `-SqlUser` and `-SqlPass` matching the database you configured.

---

## Command reference

| Script | When to use |
|--------|-------------|
| `Test-DatabaseState.ps1` | **First** — check if DB exists (read-only) |
| `Configure-Database.ps1` | Set up DB: keep existing OR import backup |
| `Test-ScadaPrereqs.ps1` | Check everything before installing services |
| `Install-All.ps1` | Install all components at once |
| `Install-File_8888.ps1` | TCP port 8888 only |
| `Install-File_8881.ps1` | TCP port 8881 only |
| `Install-File_5000.ps1` | Web dashboard only |
| `Import-CustomerDb.ps1` | Import va_muthu etc. (only if missing) |
| `Create-ScadaDbUser.ps1` | Reset MySQL app user password |

---

## Database safety rules

| Situation | Safe command | Never do this |
|-----------|--------------|---------------|
| Server has existing data | `-UseExisting` | Import backup without `-ConfirmWipe` |
| New empty server | `-ImportFrom` on empty DB | — |
| Intentionally replace all data | `-FreshImport -ConfirmWipe` | Without `-ConfirmWipe` |

---

## Troubleshooting

### "EXISTING DATABASE WITH DATA DETECTED"

The server has live data. Use Path A:

```powershell
.\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass>
```

### "Cannot connect as chennai_scada_app"

Wrong password, or user doesn't exist. Use the customer's actual credentials, or:

```powershell
.\Create-ScadaDbUser.ps1 -SqlUser chennai_scada_app -SqlPass NewPass -PromptForPassword
```

### `Test-NetConnection 127.0.0.1 -Port 8888` fails

**Normal.** The listener binds to the server IP, not localhost:

```powershell
Test-NetConnection -ComputerName <YOUR_SERVER_IP> -Port 8888
```

### Dashboard shows no devices

- Check `device_register` has rows: `.\Test-DatabaseState.ps1`
- Check customer DBs exist: see Step 7B
- Check MySQL credentials in install match the configured user

### Service starts then stops

- Check `License.vlic` is in `C:\Program Files\ChennaiSCADA\8888\`
- Check MySQL credentials in `VersatileApp.exe.config` match your `-SqlUser`/`-SqlPass`

---

## Default dashboard login

After `provision-scada-users.sql` runs (new imports only):

| Username | Password |
|----------|----------|
| admin | Scada@2026 |
| operator | Scada@2026 |

Change these after first login on production systems.

---

## Quick reference card

### Existing database on server

```powershell
cd C:\Versatile_App\commands
.\Test-DatabaseState.ps1 -PromptForPassword
.\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass> -SaveConfig
.\Install-All.ps1 -ServerIp <IP> -UseExistingDatabase -SqlUser <user> -SqlPass <pass> -Start
```

### New empty server

```powershell
cd C:\Versatile_App\commands
.\Configure-Database.ps1 -ImportFrom "C:\scada\va_master.sql" -RecreateUser -PromptForPassword -SaveConfig
.\Install-All.ps1 -ServerIp <IP> -UseExistingDatabase -Start
```

---

## Support checklist (hand to installer)

- [ ] Server IPv4 address noted: _______________
- [ ] MySQL root password known: Yes / No
- [ ] Existing database on server: Yes / No
- [ ] If yes — MySQL username: _______________
- [ ] If yes — MySQL password: _______________
- [ ] If no — backup file path: _______________
- [ ] SMS vendor configured: Yes / No
- [ ] Port 8888 reachable from devices: Yes / No
- [ ] Dashboard login tested: Yes / No
