# Linux Deployment Runbook — WindOps MQTT Stack

**Target:** Ubuntu 22.04 / 24.04 LTS (also works on Debian 12)  
**Stack:** EMQX 5.x → Node.js backend → PostgreSQL/TimescaleDB → React dashboard  
**Scale:** Pilot (4–50 turbines) through production (300 turbines @ 2 sec interval)

> **Note:** Legacy ChennaiSCADA (TCP 8888/8881, .NET services, PHP dashboard) remains **Windows-only**. This runbook covers the **new MQTT path only**. During migration, legacy stays on Windows while MQTT runs on Linux.

---

## 1. Architecture options

### Option A — Single server (pilot / small fleet)

```
┌─────────────────────────────────────────────────────────┐
│  Linux server (8 vCPU, 16–32 GB RAM, SSD)               │
│                                                         │
│  EMQX :8883 ──► Node backend :3001 ──► TimescaleDB      │
│                         │                               │
│                         └──► React dashboard :4173      │
└─────────────────────────────────────────────────────────┘
```

Use for: pilot testing, up to ~50 turbines.

### Option B — Split servers (300 turbines, 24/7 production)

```
┌──────────────────────┐         ┌──────────────────────┐
│  Server 1 (App)      │         │  Server 2 (DB)       │
│  EMQX :8883          │────────►│  PostgreSQL/         │
│  Node API :3001      │  :5432  │  TimescaleDB         │
│  Dashboard :4173     │         │  (not public)        │
└──────────────────────┘         └──────────────────────┘
```

Use for: full 300-turbine fleet. Keeps broker fast even when DB is under heavy write load.

### Load estimate (300 turbines, 2 sec interval)

| Metric | Value |
|--------|-------|
| Message rate | 150 messages/second |
| Daily volume | ~13 million messages/day |
| Raw storage | ~13 GB/day (1 KB/msg, before compression) |
| TimescaleDB compression | Enabled after 7 days (built into schema) |

---

## 2. Prerequisites

### Hardware

| Deployment | vCPU | RAM | Disk |
|------------|------|-----|------|
| Single server (pilot) | 4 | 8 GB | 100 GB SSD |
| Single server (300 turbines) | 8 | 32 GB | 500 GB SSD |
| DB-only server | 8 | 32 GB | 500 GB+ NVMe SSD |
| App-only server | 4 | 8 GB | 50 GB SSD |

### Software

| Package | Version | Purpose |
|---------|---------|---------|
| Ubuntu LTS | 22.04 or 24.04 | OS |
| Docker + Compose | Latest | EMQX + TimescaleDB |
| Node.js | 20 LTS | Backend + dashboard build |
| Git | Any | Clone repo |
| UFW | Built-in | Firewall |

### Network ports

| Port | Service | Public? |
|------|---------|---------|
| 8883 | MQTT TLS (field devices) | **Yes** — allow from device IPs |
| 3001 | REST API (dashboard) | Yes (or via nginx :80/:443) |
| 4173 | Dashboard (vite preview) | Yes (or via nginx) |
| 1883 | MQTT plain (lab only) | No — block in production |
| 18083 | EMQX admin dashboard | **No** — localhost only |
| 5432 | PostgreSQL | **No** — internal only |

---

## 3. Quick install (automated)

```bash
# 1. Clone the repo
sudo mkdir -p /opt/windops
sudo chown $USER:$USER /opt/windops
git clone <repo-url> /opt/windops
cd /opt/windops

# 2. Run the setup script
chmod +x backend/scripts/setup-linux.sh
./backend/scripts/setup-linux.sh --all

# 3. Edit secrets before going live
nano backend/.env
```

The script installs Docker, Node 20, starts EMQX + TimescaleDB, builds the backend and dashboard, runs migrations, and configures EMQX auth.

---

## 4. Manual step-by-step install

### 4.1 System packages

```bash
sudo apt update && sudo apt upgrade -y
sudo apt install -y curl git ufw

# Docker
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker $USER
# Log out and back in for docker group

# Node.js 20 LTS
curl -fsSL https://deb.nodesource.com/setup_20.x | sudo -E bash -
sudo apt install -y nodejs
node -v   # expect v20.x
```

### 4.2 Clone project

```bash
sudo mkdir -p /opt/windops
sudo chown $USER:$USER /opt/windops
git clone <repo-url> /opt/windops
cd /opt/windops
```

### 4.3 Start database + broker (Docker)

```bash
cd /opt/windops/backend
docker compose up -d
docker compose ps   # both containers healthy
```

Default credentials (change in production):

| Service | User | Password | Database |
|---------|------|----------|----------|
| TimescaleDB | `windops` | `windops_secret` | `windops` |

To run DB on a **separate server**, edit `docker-compose.yml` on the DB host only. On the app server, point `DATABASE_URL` at the remote host IP.

### 4.4 TLS certificates for EMQX (port 8883)

Field devices connect on **8883 with TLS**. Generate a self-signed cert for pilot, or use Let's Encrypt for production.

```bash
mkdir -p /opt/windops/deploy/linux/certs
cd /opt/windops/deploy/linux/certs

# Self-signed (pilot)
openssl req -x509 -newkey rsa:4096 -keyout key.pem -out cert.pem \
  -days 3650 -nodes -subj "/CN=windops-mqtt"

cp cert.pem cacert.pem   # CA = same cert for self-signed pilot

# Copy CA for firmware: Attachment/mqtt-ca-cacert.pem should match cacert.pem
cp cacert.pem /opt/windops/Attachment/mqtt-ca-cacert.pem
```

Mount certs into EMQX. Add to `backend/docker-compose.yml` under the `emqx` service:

```yaml
    volumes:
      - windops_emqx:/opt/emqx/data
      - ../deploy/linux/certs:/opt/emqx/etc/certs:ro
```

Then restart EMQX:

```bash
cd /opt/windops/backend
docker compose restart emqx
```

### 4.5 Backend configuration

```bash
cd /opt/windops/backend
cp .env.example .env
```

Edit `.env` for Linux production:

```env
# Database — TimescaleDB (NOT SQLite for production)
DATABASE_URL=postgresql://windops:windops_secret@127.0.0.1:5432/windops

EMBEDDED_MQTT=false
MQTT_URL=mqtt://127.0.0.1:1883
MQTT_USERNAME=windops_ingest
MQTT_PASSWORD=<strong-password>
MQTT_TOPIC_TELEMETRY=windops/devices/+/telemetry
MQTT_TOPIC_ALARM=windops/devices/+/alarm
MQTT_TOPIC_EVENT=windops/devices/+/events
MQTT_TOPIC_COMMAND=windops/devices/{imei}/command

API_HOST=0.0.0.0
API_PORT=3001
UNREGISTERED_LOG_PATH=./logs/unregistered_devices.log
TELEMETRY_FLUSH_MS=1000

# Phase C — TCP commands via legacy Windows MySQL (if bridging)
# Point at the Windows server's MySQL IP, not localhost
SQL_ROOT_URL=mysql://chennai_scada_app:PASSWORD@<windows-server-ip>:3306/va_master
SCADA_CUSTOMER_DB=va_sangeeth
COMMAND_MODE=both

SMS_ENABLED=false
```

Build and migrate:

```bash
npm install
npm run migrate        # applies migrations/001_init.sql to TimescaleDB
npm run build
npm start              # verify: curl http://127.0.0.1:3001/health
```

### 4.6 EMQX authentication

Create the EMQX admin user first (default `admin` / `public` on fresh install — change immediately):

1. Open `http://127.0.0.1:18083` (SSH tunnel or localhost only)
2. Change default admin password
3. Create dashboard user `windopsadmin`

Then run the auth setup script:

```bash
cd /opt/windops/backend

EMQX_API_URL=http://127.0.0.1:18083 \
EMQX_ADMIN_USER=windopsadmin \
EMQX_ADMIN_PASS='<your-admin-password>' \
MQTT_INGEST_PASSWORD='<same-as-.env>' \
node scripts/setup-emqx-auth.mjs
```

This creates:
- `windops_ingest` — backend subscriber
- `device_{imei}` — per-device credentials (pilot devices seeded)

### 4.7 Dashboard

```bash
cd /opt/windops/windflow-vision-main
cp .env.example .env
```

Set the API URL to your server IP:

```env
VITE_WINDOPS_API_URL=http://<server-ip>:3001
```

Build and preview:

```bash
npm install
npm run build
npm run preview -- --port 4173 --host 0.0.0.0
```

Dashboard: `http://<server-ip>:4173/`  
Login: `operator.demo` → Sign in with security key (demo auth).

### 4.8 Firewall

```bash
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw allow OpenSSH
sudo ufw allow 8883/tcp comment 'MQTT TLS'
sudo ufw allow 3001/tcp comment 'WindOps API'
sudo ufw allow 4173/tcp comment 'WindOps Dashboard'
# Do NOT open 5432, 1883, or 18083
sudo ufw enable
```

For production, restrict 8883 to known device source IP ranges:

```bash
sudo ufw allow from <device-subnet> to any port 8883 proto tcp
```

---

## 5. Production services (systemd)

Install systemd units for reboot survival:

```bash
sudo cp /opt/windops/deploy/linux/systemd/windops-backend.service /etc/systemd/system/
sudo cp /opt/windops/deploy/linux/systemd/windops-dashboard.service /etc/systemd/system/

# Edit paths if repo is not at /opt/windops
sudo systemctl daemon-reload
sudo systemctl enable windops-backend windops-dashboard
sudo systemctl start windops-backend windops-dashboard
sudo systemctl status windops-backend windops-dashboard
```

Docker containers (EMQX + TimescaleDB) restart automatically via Docker's `restart: unless-stopped` policy. Add to `docker-compose.yml`:

```yaml
    restart: unless-stopped
```

on both services if not already present.

---

## 6. Verification checklist

Run after install:

```bash
# Ports
ss -tlnp | grep -E '8883|3001|4173|5432'

# EMQX health
docker exec windops-emqx emqx ctl status

# Database
docker exec windops-timescaledb pg_isready -U windops -d windops

# API
curl -s http://127.0.0.1:3001/health
curl -s http://127.0.0.1:3001/api/turbines | jq .

# Publish test telemetry
cd /opt/windops/backend
npm run publish:sample

# Dashboard
curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:4173/
```

| Check | Expected |
|-------|----------|
| EMQX status | `running` |
| Backend `/health` | `{"status":"ok"}` |
| `/api/turbines` | JSON array with turbine rows |
| MQTT 8883 TLS | Device can connect with `device_{imei}` credentials |
| Dashboard | HTTP 200 |
| `unregistered_devices.log` | Empty (or only unknown IMEIs) |

---

## 7. Registering turbines (300 fleet)

For each turbine, add a row to `turbines` and an EMQX user:

```sql
-- In TimescaleDB
INSERT INTO turbines (imei, id_number, name, model_type, lat, lng, mqtt_username, is_active)
VALUES ('869988016655389', 'SAN-01', 'SAN 01', 11, 8.40000, 77.65000, 'device_869988016655389', true)
ON CONFLICT (imei) DO NOTHING;
```

```bash
# EMQX device user (repeat per IMEI)
EMQX_API_URL=http://127.0.0.1:18083 \
EMQX_ADMIN_USER=windopsadmin \
EMQX_ADMIN_PASS='<password>' \
node -e "
  // Or use setup-emqx-auth.mjs as template; bulk import script TBD
"
```

For bulk import, prepare a CSV with columns: `imei,name,model_type,lat,lng,password` and import via a script (Phase D deliverable D3).

---

## 8. Split-server configuration

### DB server

```bash
# On DB server: run only TimescaleDB
cd /opt/windops/backend
# Edit docker-compose.yml — comment out emqx service, or use a DB-only compose
docker compose up -d timescaledb

# Allow port 5432 from app server IP only
sudo ufw allow from <app-server-ip> to any port 5432 proto tcp
```

Edit `postgresql.conf` / Docker env for remote connections if needed. Default Docker port mapping exposes 5432 on `0.0.0.0` — restrict via firewall.

### App server

```env
# backend/.env on app server
DATABASE_URL=postgresql://windops:windops_secret@<db-server-ip>:5432/windops
MQTT_URL=mqtt://127.0.0.1:1883
```

EMQX and backend run on the app server. DB is remote.

---

## 9. Monitoring and logs

| What | Path |
|------|------|
| Backend stdout/stderr | `/opt/windops/backend/logs/backend.out.log`, `backend.err.log` |
| Unregistered IMEI attempts | `/opt/windops/backend/logs/unregistered_devices.log` |
| EMQX logs | `docker logs windops-emqx` |
| TimescaleDB logs | `docker logs windops-timescaledb` |
| systemd journal | `journalctl -u windops-backend -f` |

### Key metrics to watch at 300 turbines

| Metric | Warning threshold |
|--------|-------------------|
| MQTT messages/sec | > 200 sustained |
| Backend ingest lag | > 5 sec behind real time |
| DB disk usage | > 70% |
| `telemetry_events` row count | Monitor via `node scripts/db-stats.mjs` |
| Unregistered log growth | Any entry = unknown device connecting |

---

## 10. Migration from Windows pilot

If moving from the existing Windows server (`103.38.50.83`):

1. **Export turbine registry** from SQLite `windops.db` or re-seed from client CSV.
2. **Deploy Linux stack** per this runbook.
3. **Update firmware connection sheet** — change broker host IP to new Linux server.
4. **Keep Windows running** for legacy TCP devices until all 300 are on MQTT firmware.
5. **Point `SQL_ROOT_URL`** at Windows MySQL IP if TCP command bridge is still needed.
6. **DNS cutover** — assign production hostname to Linux server; update TLS cert.

---

## 11. Troubleshooting

| Symptom | Fix |
|---------|-----|
| `[ingestion] MQTT connection refused` | Check EMQX running: `docker compose ps`; verify `MQTT_URL` |
| Devices cannot connect on 8883 | Check TLS cert mounted; verify firewall allows 8883; test with `mosquitto_pub --cafile cacert.pem` |
| `/api/turbines` empty | Run `npm run migrate`; check `turbines` table has rows |
| Telemetry not updating | Check IMEI registered; check `unregistered_devices.log` |
| DB connection error | Verify `DATABASE_URL`; check TimescaleDB container healthy |
| EMQX auth fails | Re-run `setup-emqx-auth.mjs`; check username format `device_{imei}` |
| High CPU on DB server | Enable/verify TimescaleDB compression policy; add retention policy |

---

## 12. Related docs

| Document | Purpose |
|----------|---------|
| `DEPLOYMENT_RUNBOOK.md` | Windows deployment (legacy + MQTT) |
| `Attachment/WindOps_Deployment_Package.md` | Component overview |
| `Attachment/MQTT_Connection_Sheet.md` | Firmware handover (update IP for Linux) |
| `Attachment/Phase_D_Server_HMI_Roadmap.md` | 300-turbine rollout plan |
| `docs/STEP_B_ARCHITECTURE.md` | Data pipeline architecture |
| `backend/docker-compose.yml` | EMQX + TimescaleDB containers |
| `backend/scripts/setup-emqx-auth.mjs` | EMQX user provisioning |

---

## 13. Security checklist (production)

- [ ] Change all default passwords (EMQX admin, DB, MQTT ingest, device passwords)
- [ ] Block ports 1883, 18083, 5432 from public internet
- [ ] Restrict 8883 to device IP ranges where possible
- [ ] Replace self-signed TLS cert with CA-signed or Let's Encrypt before fleet rollout
- [ ] Use strong unique passwords per device (`device_{imei}`)
- [ ] Set up automated DB backups (pg_dump cron)
- [ ] Configure log rotation for `backend/logs/`
- [ ] Do not commit `.env` to git
