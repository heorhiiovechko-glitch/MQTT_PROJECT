# ChennaiSCADA — Server Migration Guide

Move ChennaiSCADA from an **old production server** to a **new server** without losing data.

This guide has two parts:

| Part | Where | What |
|------|-------|------|
| **A** | Old server | Export database + create deployment package |
| **B** | New server | Import package + install services |

---

## Before you start

You need:

- Administrator access on both servers
- MySQL 8.0 on both servers (running on the old server; installed on the new server)
- The ChennaiSCADA **release package** (`commands`, `database`, `File_8888`, `File_8881`, `File_5000`)
- A USB drive, network share, or remote copy method to move files between servers

> **Warning:** Run the export on the **old** server only. Run the deploy on the **new** server only.  
> Never run `Export-ScadaDeployment.ps1` on a server where you are trying to install — it is read-only but the deploy step imports data.

---

# Part A — Export from the OLD server

### Step A1 — Copy the commands folder to the old server

You only need the `commands` folder on the old server to run the export. Copy it anywhere convenient:

```
C:\ScadaExport\commands\
```

Or use the full release at `C:\Versatile_App\commands\`.

### Step A2 — Open Administrator PowerShell

1. Start → type **PowerShell**
2. Right-click → **Run as administrator**

### Step A3 — Run the export

```powershell
cd C:\ScadaExport\commands

.\Export-ScadaDeployment.ps1 -OutputDir "D:\ChennaiSCADA_Export" -Zip -PromptForPassword
```

Enter the MySQL **root** password when prompted.

**What this does:**
- Exports `va_master` (all devices, SMS settings, users)
- Exports customer databases (`va_muthu`, `va_aalayam`, etc.) referenced in `device_register`
- Creates `deployment.manifest.json` describing the package
- Optionally creates a ZIP file for easy copying

**Expected output:**

```
[OK] va_master (63.2 MB)
[OK] va_muthu (12.1 MB)
[OK] Deployment package created
  Folder:   D:\ChennaiSCADA_Export
  ZIP:      D:\ChennaiSCADA_Export.zip
```

A real `va_master` export is typically **100 KB to 100+ MB**. If the file is only a few KB, the export failed or the database is empty.

### Step A4 — Copy the package to the new server

Copy **both** of these to the new server:

| What | Copy to (on new server) |
|------|-------------------------|
| Full release package | `C:\Versatile_App\` |
| Export folder or ZIP | `C:\Versatile_App\deployment\` |

Example layout on the new server:

```
C:\Versatile_App\
  INSTALLATION_GUIDE.md
  MIGRATION_GUIDE.md
  commands\
  database\
  File_8888\payload\
  File_8881\payload\
  File_5000\payload\
  deployment\
    deployment.manifest.json
    database\
      va_master.sql
      va_muthu.sql
    README_DEPLOY.txt
```

---

# Part B — Deploy on the NEW server

### Step B1 — Install prerequisites on the new server

1. **Windows Server** with Administrator access
2. **.NET Framework 4.8** — verify:

   ```powershell
   (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full").Release -ge 528040
   ```

   Must return `True`.

3. **MySQL 8.0** — install and start:

   ```powershell
   Get-Service MySQL80
   ```

   Status must be **Running**. The new server should have an **empty** database (no existing `va_master` with devices).

### Step B2 — Verify the new server has no existing data

```powershell
cd C:\Versatile_App\commands
.\Test-DatabaseState.ps1 -PromptForPassword
```

**Expected on a fresh server:**

```
[RECOMMEND] Database missing or empty - import a production backup.
```

If it says **EXISTING DATABASE WITH DATA**, stop — you may be on the wrong server or MySQL already has customer data.

### Step B3 — Deploy from the export package

```powershell
cd C:\Versatile_App\commands

.\Deploy-FromExport.ps1 -DeploymentPath "C:\Versatile_App\deployment" `
  -ServerIp <NEW_SERVER_IP> -RecreateUser -PromptForPassword -Start
```

Replace `<NEW_SERVER_IP>` with the new server's real IPv4 address (e.g. `64.202.189.237`).

**What this does (3 steps automatically):**

1. Imports `va_master` from the export
2. Imports all customer databases from the export
3. Installs TCP 8888, watchdog, dashboard (and 8881 if the old server had it)

**Expected result:**

```
=== DEPLOYMENT COMPLETE ===
Migrated from 103.38.50.83 -> 64.202.189.237
Dashboard: http://64.202.189.237:5000/index.php
```

### Step B4 — Verify the new server

```powershell
Get-Service VersatileGPRSScadaTest, VersatileWD
Test-NetConnection -ComputerName <NEW_SERVER_IP> -Port 8888
(Invoke-WebRequest http://127.0.0.1:5000/ -UseBasicParsing).StatusCode
```

Open a browser: `http://<NEW_SERVER_IP>:5000/index.php`

| Check | Expected |
|-------|----------|
| Services | VersatileGPRSScadaTest, VersatileWD = Running |
| Port 8888 | TcpTestSucceeded = True (use server IP, not 127.0.0.1) |
| Dashboard | Login page loads |
| Devices | Same count as old server |

Default dashboard login after fresh import: `admin` / `Scada@2026`

---

## Alternative: step-by-step (manual)

If you prefer not to use `Deploy-FromExport.ps1`:

```powershell
cd C:\Versatile_App\commands

# 1. Import va_master
.\Configure-Database.ps1 -ImportFrom "C:\Versatile_App\deployment\database\va_master.sql" `
  -RecreateUser -PromptForPassword -SaveConfig

# 2. Import each customer DB
.\Import-CustomerDb.ps1 -SqlFile "C:\Versatile_App\deployment\database\va_muthu.sql" -Database va_muthu -PromptForPassword

# 3. Install
.\Install-All.ps1 -ServerIp <NEW_IP> -UseExistingDatabase -Start
```

---

## If the new server already has a database

**Do not run `Deploy-FromExport.ps1`.** That script is for **empty** new servers only.

If the new server already has the correct database (e.g. customer restored it themselves), use Path A from `INSTALLATION_GUIDE.md`:

```powershell
.\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass> -SaveConfig
.\Install-All.ps1 -ServerIp <IP> -UseExistingDatabase -SqlUser <user> -SqlPass <pass> -Start
```

---

## Troubleshooting

### Export file is very small (< 10 KB)

- Wrong MySQL password
- `va_master` is empty on the old server
- Export was run on a fresh PC, not the production server

### Deploy stops: "already has va_master with N devices"

The new server is not empty. Either:
- Use `-UseExisting` and install only (if data is already correct), or
- Use `-FreshImport -ConfirmWipe` to deliberately replace all data

### Devices missing on dashboard after deploy

- Customer DB not exported — re-run export on old server with customer DBs present
- Import skipped — check `deployment\database\` for all `va_*.sql` files

### Port 8888 test fails on 127.0.0.1

Normal. Test with the server IP:

```powershell
Test-NetConnection -ComputerName <NEW_SERVER_IP> -Port 8888
```

---

## Quick reference

**Old server:**

```powershell
cd C:\ScadaExport\commands
.\Export-ScadaDeployment.ps1 -OutputDir "D:\ChennaiSCADA_Export" -Zip -PromptForPassword
```

**New server:**

```powershell
cd C:\Versatile_App\commands
.\Deploy-FromExport.ps1 -DeploymentPath "C:\Versatile_App\deployment" -ServerIp <NEW_IP> -RecreateUser -PromptForPassword -Start
```
