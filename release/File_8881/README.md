# File_8881

**ChennaiSCADA TCP Listener (port 8881)**

Installs:
- Windows service **VersatileGPRSScada8881** (TCP 8881)
- Firewall rule for inbound TCP 8881
- Device log folders under `C:\inetpub\wwwroot\versatile_log\`

Requires: .NET Framework 4.8, MySQL 8.0 with `va_master` database.
Can run on the same server as File_8888 or on a separate load-test server.

See **INSTALLATION_PROCEDURE.md** in the release root for full prerequisites and verification steps.

## Quick install (Administrator PowerShell)

```powershell
cd $PSScriptRoot
.\Install-File_8881.ps1 -ServerIp <YOUR_SERVER_IP> -Start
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
.\Install-File_8881.ps1 -ServerIp 192.168.1.100 -SqlUser myuser -SqlPass mypass -Start
```
