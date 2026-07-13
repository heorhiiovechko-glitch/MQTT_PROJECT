# File_5000

**ChennaiSCADA PHP Web Dashboard (port 5000)**

Installs:
- Portable PHP 8.x runtime to `C:\Program Files\ChennaiSCADA\php`
- SCADA PHP application to `D:\Scada` (configurable)
- Scheduled task **ChennaiSCADA-Dashboard-5000** (auto-start at boot)
- Firewall rule for inbound TCP 5000

Requires: MySQL 8.0 with `va_master` + customer databases (`va_*`).
Default login after SQL provision: `admin` / `Scada@2026`

See **INSTALLATION_PROCEDURE.md** in the release root for full prerequisites and verification steps.

## Quick install (Administrator PowerShell)

```powershell
cd $PSScriptRoot
.\Install-File_5000.ps1 -ServerIp <YOUR_SERVER_IP> -Start
```

Replace <YOUR_SERVER_IP> with the server's public or LAN IPv4 address that field devices will connect to.

## Default MySQL settings (change if needed)

| Setting | Default |
|---------|---------|
| Server | localhost |
| Port | 3306 |
| User | chennai_scada_app |
| Password | ChennaiSCADA_App_2026 |
| Master DB | va_master |

Example with custom credentials:

```powershell
.\Install-File_5000.ps1 -ServerIp 192.168.1.100 -SqlUser myuser -SqlPass mypass -Start
```
