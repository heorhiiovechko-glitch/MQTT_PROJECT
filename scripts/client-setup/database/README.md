# ChennaiSCADA Database Scripts

Shared SQL scripts used by **File_8888**, **File_8881**, and **File_5000**.

Place this `database` folder **alongside** the install packages on the server:

```
C:\Versatile_App\
  commands\           <-- run scripts from here
  database\           <-- this folder
  File_8888\
  File_8881\
  File_5000\
  INSTALLATION_GUIDE.md
```

## Files

| File | Purpose | When to run |
|------|---------|-------------|
| `fix-scada-schema.sql` | Patch `device_register` columns after production import | After `Import-VaMaster.ps1` (idempotent) |
| `provision-scada-users.sql` | Dashboard login users (`admin`, `operator`) | After va_master import (auto-run by Import-VaMaster) |
| `provision-scada-admin-tables.sql` | Extra admin tables (`device_type`, `user_type`) | Optional, if missing from backup |

## Production data (not included here)

You must separately obtain and import:

- **va_master** backup from the old ChennaiSCADA server (e.g. `chennai_va_master *.sql`, typically 100 KB+)
- **Customer DB** dumps (`va_muthu`, etc.) referenced in `device_register.db_name`

## Quick usage

```powershell
# Import production backup (recommended helper)
cd C:\Versatile_App\commands
.\Configure-Database.ps1 -ImportFrom "C:\scada\chennai_va_master 20260617 2024.sql" -RecreateUser -PromptForPassword

# Manual schema patch
Get-Content ..\database\fix-scada-schema.sql -Raw |
  & "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p
```

The `database` folder is shared. All install commands are in `commands\`.

See **`INSTALLATION_GUIDE.md`** for the complete installation guide.
