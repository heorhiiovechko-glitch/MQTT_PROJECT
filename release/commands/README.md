# ChennaiSCADA Commands

All install commands for File_8888, File_8881, and File_5000.

**Open Administrator PowerShell, then:**

```powershell
cd C:\Versatile_App\commands
```

Read **`..\INSTALLATION_GUIDE.md`** for the full step-by-step guide.

---

## Start here (every deployment)

```powershell
.\Test-DatabaseState.ps1 -PromptForPassword
```

| Result | Next command |
|--------|--------------|
| Existing database with data | `.\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass>` |
| Empty / no database | `.\Configure-Database.ps1 -ImportFrom "C:\path\va_master.sql" -RecreateUser -PromptForPassword` |

Then install:

```powershell
.\Install-All.ps1 -ServerIp <IP> -UseExistingDatabase -SqlUser <user> -SqlPass <pass> -Start
```

---

## All scripts

| Script | Purpose |
|--------|---------|
| `Test-DatabaseState.ps1` | Check if DB exists (read-only, safe) |
| `Configure-Database.ps1` | Use existing DB or import backup |
| `Test-ScadaPrereqs.ps1` | Pre-flight before installing services |
| `Install-All.ps1` | Install everything |
| `Install-File_8888.ps1` | TCP 8888 + watchdog |
| `Install-File_8881.ps1` | TCP 8881 |
| `Install-File_5000.ps1` | Web dashboard |
| `Import-VaMaster.ps1` | Advanced: import va_master directly |
| `Import-CustomerDb.ps1` | Import va_muthu etc. |
| `Create-ScadaDbUser.ps1` | Create/reset MySQL user |
| `Export-ScadaDeployment.ps1` | **Old server:** export DB package for migration |
| `Deploy-FromExport.ps1` | **New server:** import package + install |

**Migrating old server → new server?** See **`..\MIGRATION_GUIDE.md`**.

Payloads: `..\File_8888\payload`, `..\File_8881\payload`, `..\File_5000\payload`  
SQL scripts: `..\database\`
