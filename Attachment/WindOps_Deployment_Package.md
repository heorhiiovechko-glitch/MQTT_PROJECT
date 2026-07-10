# WindOps Deployment Package — Single Server

**Server:** `103.38.50.83` (Versatile-SRV1)  
**Date:** 2026-07-09  
**Stack:** EMQX broker → Node.js ingestion → SQLite DB → React dashboard

---

## 1. Overall flow (confirmed)

```
Remote IoT device (IMEI)
    │  MQTT TLS :8883
    │  publish: windops/devices/{imei}/telemetry  (1/sec)
    ▼
EMQX broker (103.38.50.83:8883)
    │  subscribe (windops_ingest)
    ▼
WindOps backend (port 3001)
    │  parse JSON → SQLite
    ▼
React dashboard (Chennai WindOps)
    │  poll GET /api/turbines every 8 sec
    ▼
Operator sees live turbines
```

**Yes — this flow is built and tested.** Pilot push on 8883 verified (SAN 01 `last_seen_at` updated).

---

## 2. What is NOT the same as legacy ChennaiSCADA

| Item | Legacy ChennaiSCADA | New WindOps MQTT stack |
|------|---------------------|------------------------|
| Dashboard | Old web/SCADA UI | **React app** `windflow-vision-main` |
| Protocol | TCP **8888/8881** | MQTT **8883** (TLS) |
| Data direction today | TCP + server commands | **Telemetry in + commands out** (Phase C) |
| Stop/Start commands | `$CFG<Start>` via TCP 8888 | **API + dashboard** queues TCP and publishes MQTT `windops/devices/{imei}/command` |

> **Phase C (live):** `POST /api/turbines/{imei}/command` with `start|stop|pause|reset`. Dashboard turbine page has **Remote control** buttons. TCP path uses ChennaiSCADA `device_status`; MQTT path uses command topic for firmware that supports downlink.

---

## 3. Package components

| # | Component | Technology | Port | Status |
|---|-----------|------------|------|--------|
| 1 | **MQTT broker** | EMQX 5.1 | 8883 (TLS), 1883 (lab) | Ready |
| 2 | **Database** | SQLite `windops.db` | — | Ready (pilot) |
| 3 | **Ingestion + API** | Node.js `backend/` | 3001 | Ready |
| 4 | **Dashboard** | React `windflow-vision-main` | 4173 (hosted) | Ready — needs `npm run build` + preview |
| 5 | **Device auth** | EMQX `device_{imei}` | — | Ready (SAN 01/07) |
| 6 | **2-way commands** | — | — | **Not started** |
| 7 | **SMS alerts** | — | — | **Not started** (needs client SMS gateway) |
| 8 | **Full device registry** | — | — | **Waiting on client CSV** |

---

## 4. URLs after install

| Service | URL |
|---------|-----|
| **Dashboard (production)** | http://103.38.50.83:4173/ |
| **API (live data)** | http://103.38.50.83:3001/api/turbines |
| **MQTT (devices)** | `mqtts://103.38.50.83:8883` |
| **EMQX admin** | http://127.0.0.1:18083 (localhost only) |
| **Dev dashboard** | http://103.38.50.83:8080/ (development only) |

Login: `operator.demo` → Sign in with security key (demo auth).

---

## 5. Where logs and IMEI data are stored

### New MQTT stack

| What | Path |
|------|------|
| Backend stdout/stderr | `D:\MQTT\backend\logs\backend.out.log`, `backend.err.log` |
| **Unregistered IMEI attempts** | `D:\MQTT\backend\logs\unregistered_devices.log` |
| **Registered device registry** | `D:\MQTT\backend\data\windops.db` → table `turbines` |
| **Raw telemetry JSON (per IMEI)** | `D:\MQTT\backend\data\windops.db` → table `telemetry_events` |
| EMQX broker logs | `C:\WindOps\tools\emqx\log\` |
| MQTT connection sheet | `D:\MQTT\Attachment\MQTT_Connection_Sheet.md` |
| TLS CA for firmware | `D:\MQTT\Attachment\mqtt-ca-cacert.pem` |

### Legacy ChennaiSCADA (still running)

| What | Path |
|------|------|
| Per-IMEI packet log files | `C:\inetpub\wwwroot\versatile_log\EventLog\...\Type11_{IMEI}.txt` |
| Device registry (MySQL) | `va_master.device_register` |
| Connection IP tracking | `va_master.ip_table` |

**IMEI is not stored in a separate generated file** in the new stack — it is the primary key in the database (`turbines.imei`, `telemetry_events.imei`). Unknown IMEIs append one JSON line per attempt to `unregistered_devices.log`.

---

## 6. Single setup installation (Phase B — unified package)

**One config file** drives logs, MySQL, SMS, IP/ports, ChennaiSCADA + MQTT stack:

```powershell
copy D:\MQTT\scripts\windops.config.json.example D:\MQTT\scripts\windops.config.json
# Edit: mysql.password, sms.apiKey, server.ip

powershell -ExecutionPolicy Bypass -File D:\MQTT\scripts\install-windops.ps1 -InstallStartup
```

### Client 5-point checklist (all in Phase B package)

| # | Requirement | How package delivers it |
|---|-------------|-------------------------|
| 1 | Log stored paths | `windops.config.json` → `logs` section; dirs created at install |
| 2 | 2-way command to TCP client | ChennaiSCADA_8888 on :8888; queue via `queue-turbine-command.mjs` |
| 3 | Single install + MySQL override | `patch-scada-config.ps1` patches `ChennaiSCADA_*.exe.config`; optional `patch-versatile-config.ps1` for legacy `VersatileApp.exe.config` |
| 4 | SMS vendor configuration | `patch-sms-config.ps1` → `va_master.sms_provider_config` + legacy `sms_alert` |
| 5 | IP and port configuration | `windops.config.json` → `server.ip` + `ports` (8888, 8881, 8883, 3001, 4173, MySQL) |

Verify after install:

```powershell
powershell -File D:\MQTT\scripts\verify-package.ps1
powershell -File D:\MQTT\backend\scripts\audit-startup.ps1 -RepoRoot D:\MQTT
```

### 2-way commands (stop/start today)

```powershell
cd D:\MQTT\backend
node scripts/queue-turbine-command.mjs 869988016655389 start
node scripts/queue-turbine-command.mjs 869988016655389 stop
```

ChennaiSCADA_8888 sends `$CFG<Start>`, `$CFG<Pause>`, etc. on the device's next TCP packet when `device_status.machine_state` is queued.

---

## 6a. Legacy single-setup (MQTT only — superseded by Phase B)

Run once on the server (Administrator PowerShell):

```powershell
powershell -ExecutionPolicy Bypass -File D:\MQTT\scripts\install-windops.ps1 -ServerIp 103.38.50.83
```

Then start three services (or register as Windows Scheduled Tasks):

```powershell
# Terminal 1 — EMQX (if not already a service)
cd C:\WindOps\tools\emqx\bin
.\emqx.cmd start

# Terminal 2 — Backend
cd D:\MQTT\backend
npm start

# Terminal 3 — Dashboard (production host)
cd D:\MQTT\windflow-vision-main
npx vite preview --host 0.0.0.0 --port 4173
```

---

## 7. Handoff to embedded / firmware team

When client says *"ask embedded person to push data"* — share:

1. `Attachment/MQTT_Connection_Sheet.md`
2. `Attachment/mqtt-ca-cacert.pem`
3. Test device: SAN 01, IMEI `869988016655389`

Verify after push:

```powershell
cd C:\WindOps\tools\emqx\bin
.\emqx ctl clients list

Invoke-RestMethod http://103.38.50.83:3001/api/turbines
```

---

## 8. What client must still provide

| Item | Why |
|------|-----|
| Full device registry CSV | Show entire fleet, not 4 pilot devices |
| Assign MQTT test device | First real field push |
| Stop/start command spec for MQTT | Phase 2 two-way |
| SMS gateway + alert rules | Replace legacy SMS |
| Timezone confirmation | IST vs UTC |
| Production TLS hostname | Replace pilot self-signed cert |

---

## 9. Sign-off checklist (ready for client)

- [x] Broker listening 8883 with TLS
- [x] Device authentication enabled
- [x] Backend ingests Type 11 JSON
- [x] API returns live turbine data
- [x] Dashboard reads API (not 999 demo devices when `.env` set)
- [x] Test publish on 8883 updates `last_seen_at`
- [x] Phase C: API + dashboard 2-way commands (TCP + MQTT)
- [x] Phase C: SMS alert hook on critical alarms (configure mobiles in .env)
- [ ] Real device connected from field
- [ ] Full device registry imported
- [ ] 2-way stop/start commands
- [ ] SMS alerts
- [ ] Client written approval

---

## 10. File bundle (package contents)

```
D:\MQTT\
  backend\              ← API + ingestion + SQLite
  windflow-vision-main\ ← React dashboard
  Attachment\
    MQTT_Connection_Sheet.md
    MQTT_Type11_Specification.md
    mqtt-ca-cacert.pem
    WindOps_Deployment_Package.md  (this file)
  scripts\
    install-windops.ps1              ← Phase B unified installer
    windops.config.json.example      ← master config (copy to windops.config.json)
    verify-package.ps1               ← client 5-point sign-off
    patch-scada-config.ps1
    patch-versatile-config.ps1
    patch-sms-config.ps1
    lib\windops-config.ps1
    lib\versatile-crypto.ps1
  backend\scripts\
    install-startup.ps1              ← reboot survival tasks
    start-backend.cmd / start-emqx.cmd / start-dashboard.cmd
    queue-turbine-command.mjs        ← 2-way command queue
```
