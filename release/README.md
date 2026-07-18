# ChennaiSCADA Release Package

Client deployment bundle for Windows Server.

## Folder layout

```
C:\Versatile_App\
  README.md                  ← start here
  INSTALLATION_GUIDE.md      ← full install steps (new or existing DB)
  MIGRATION_GUIDE.md         ← old server → new server migration
  commands\                  ← run all PowerShell scripts from here
  database\                  ← shared SQL scripts
  File_8888\payload\         ← TCP 8888 + watchdog binaries
  File_8881\payload\         ← TCP 8881 binaries
  File_5000\payload\         ← PHP + web dashboard
```

## Quick start

**New server (empty database):**

```powershell
cd C:\Versatile_App\commands
.\Test-DatabaseState.ps1 -PromptForPassword
.\Configure-Database.ps1 -ImportFrom "C:\path\va_master.sql" -RecreateUser -PromptForPassword -SaveConfig
.\Install-All.ps1 -ServerIp <SERVER_IP> -UseExistingDatabase -Start
```

**Server already has database:**

```powershell
cd C:\Versatile_App\commands
.\Configure-Database.ps1 -UseExisting -SqlUser <user> -SqlPass <pass> -SaveConfig
.\Install-All.ps1 -ServerIp <SERVER_IP> -UseExistingDatabase -SqlUser <user> -SqlPass <pass> -Start
```

**Migrating from old server:**

See `MIGRATION_GUIDE.md`.

## ZIP archives (optional)

If you received `.zip` files instead of folders, extract all into `C:\Versatile_App\` keeping the same folder names.
