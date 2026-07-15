# Site Server Specification — 300 Turbines + SLDC Integration

**Project:** Chennai WindOps / MQTT SCADA  
**Date:** 2026-07-13  
**Deployment:** Single server at wind farm site (government SLDC requirement)  
**Fleet:** 300 turbines, telemetry every 2 seconds, 24/7 operation

> **Multi-site deployment (confirmed):** 1 Cloud Main Server + 3 Site Sub-Servers (100 turbines each).  
> See **`docs/MULTI_SITE_ARCHITECTURE.md`** for the full 4-server layout and updated specs.

---

## 1. Architecture overview

```
┌─────────────────────────────────────────────────────────────────────────┐
│  WIND FARM SITE (on-premises server — you arrange this)                 │
│                                                                         │
│  300 IoT Gateways ──MQTT TLS :8883──► EMQX Broker                       │
│                                           │                             │
│                                           ▼                             │
│                                    Node.js Backend                      │
│                                           │                             │
│                          ┌────────────────┼────────────────┐            │
│                          ▼                ▼                ▼            │
│                    TimescaleDB      Dashboard         SLDC Push Agent   │
│                    (local store)    (operator UI)    (aggregated data)  │
│                          │                │                │            │
└──────────────────────────┼────────────────┼────────────────┼────────────┘
                           │                │                │
              Local LAN    │         Customer browser        │
              (operators)  │         at site/control room     │
                           │                                  │
                           │                    VSAT or Leased Line
                           │                                  │
                           │                                  ▼
                           │                    ┌─────────────────────────┐
                           │                    │  SLDC Data Center       │
                           │                    │  (Government server)    │
                           │                    │  Receives plant data    │
                           │                    └─────────────────────────┘
                           │
              (Optional) Internet/cloud for remote support — not required
              for SLDC compliance if site server handles local collection.
```

### What runs on the single site server

| Component | Role |
|-----------|------|
| **EMQX Broker** | Receives MQTT from 300 turbine IoT gateways |
| **TimescaleDB** | Stores all telemetry locally (buffer if VSAT drops) |
| **Node.js Backend** | Ingestion, REST API, command dispatch |
| **React Dashboard** | Live view for operators at site / control room |
| **SLDC Push Service** | Sends aggregated plant data to SLDC (not raw 300-turbine stream) |

> **Important:** Turbines connect to the **site server**, not the cloud. SLDC receives **aggregated/summary data** via VSAT or leased line — not 300 individual raw messages every 2 seconds. This keeps VSAT bandwidth feasible.

---

## 2. Load estimate (300 turbines)

| Metric | Value |
|--------|-------|
| Turbine count | 300 |
| Telemetry interval | 2 seconds |
| Ingest rate | 150 messages/second |
| Daily message count | ~13 million/day |
| Raw storage | ~13 GB/day (before TimescaleDB compression) |
| Compressed storage (after 7 days) | ~2–4 GB/day (approximate) |
| **90-day local retention** | ~200–400 GB (with compression + retention policy) |
| SLDC push bandwidth | ~50–200 Kbps (aggregated plant data only) |

---

## 3. Hardware specification (procure this)

### 3.1 Recommended — Production site server

| Item | Specification |
|------|---------------|
| **Form factor** | Rack server 2U (install in site control room / substation building) |
| **CPU** | Intel Xeon Silver 4310 (12 cores) or equivalent — **minimum 8 cores / 16 threads** |
| **RAM** | **32 GB DDR4 ECC** (expandable to 64 GB) |
| **OS disk** | 2 × 480 GB SSD (RAID 1 mirror) |
| **Data disk** | **2 × 1 TB NVMe SSD (RAID 1)** for database + logs |
| **Network** | **Dual Gigabit Ethernet** (LAN-1: turbine/IoT network, LAN-2: SLDC uplink/VSAT router) |
| **Remote management** | iDRAC / iLO / IPMI (for remote support without site visit) |
| **Power supply** | Dual redundant PSU |
| **UPS** | Online UPS, **minimum 2 KVA**, 30–60 min battery backup |
| **Operating system** | **Ubuntu Server 24.04 LTS** (64-bit) |

### 3.2 Minimum — Budget site server

| Item | Specification |
|------|---------------|
| **CPU** | 8 cores (Intel Xeon E or AMD Ryzen Pro) |
| **RAM** | **16 GB** (works but 32 GB strongly recommended) |
| **Storage** | **1 TB NVMe SSD** (single disk — no RAID) |
| **Network** | 1 × Gigabit (add USB/PCIe second NIC if possible) |
| **UPS** | 1 KVA minimum |

> Use minimum only for pilot (50 turbines). For full 300 turbines 24/7, use **recommended** spec.

### 3.3 Example vendor configurations

| Tier | Example | Indicative class |
|------|---------|------------------|
| Recommended | Dell PowerEdge R360 / HPE ProLiant DL360 Gen11 | Enterprise rack |
| Budget | Dell PowerEdge T360 tower (control room) | Tower server |
| Industrial edge | Advantech / Axiomtek industrial PC | Harsh environment |

---

## 4. Software stack (we install)

| Software | Version | Port |
|----------|---------|------|
| Ubuntu Server LTS | 24.04 | — |
| Docker + Compose | Latest | — |
| EMQX | 5.8.x | 8883 (MQTT TLS), 1883 (lab only) |
| PostgreSQL + TimescaleDB | PG 16 | 5432 (internal only) |
| Node.js | 20 LTS | 3001 (API) |
| React Dashboard | WindOps | 4173 (web UI) |
| SLDC Push Agent | Custom (Phase D) | Outbound to SLDC |

Install guide: `docs/LINUX_DEPLOYMENT_RUNBOOK.md`

---

## 5. Network requirements at site

### 5.1 Internal LAN (turbine network)

| Item | Requirement |
|------|-------------|
| Site server IP | Static IP on turbine IoT VLAN |
| Inbound from turbines | TCP **8883** (MQTT TLS) |
| Firewall | Allow 8883 only from turbine gateway subnet |
| DNS | Not required (devices use static IP) |

### 5.2 SLDC uplink (VSAT or leased line)

| Item | Requirement |
|------|-------------|
| Connection type | **VSAT** or **leased line** (as per SLDC / state utility agreement) |
| Minimum bandwidth | **2 Mbps dedicated** upstream (4 Mbps preferred) |
| Latency tolerance | Site server buffers data locally if link drops |
| Outbound | SLDC protocol endpoint (IP/port — **client to confirm with SLDC**) |
| Static IP | Usually required by SLDC for whitelisting |
| VPN | Some SLDCs require MPLS/VPN — confirm with utility |

### 5.3 Operator access (dashboard)

| Item | Requirement |
|------|-------------|
| Access | Browser on site LAN: `http://<site-server-ip>:4173` |
| HTTPS | Recommended for production (nginx + certificate) |
| Remote access | Optional VPN to site LAN (not public internet exposure) |

---

## 6. SLDC data transfer design

### What we send to SLDC (not raw turbine stream)

| Data | Typical SLDC requirement |
|------|--------------------------|
| Total plant active power (MW) | Real-time or 1–10 sec interval |
| Reactive power (MVAR) | Real-time |
| Plant availability / capacity | Periodic |
| Individual turbine contribution | Optional (aggregated) |
| Alarms / trip events | Event-driven |

### How site server handles VSAT limitations

```
Turbines (300) ──► Site Server DB (full data, always stored locally)
                         │
                         ▼
                   SLDC Agent aggregates:
                   - Sum power across 300 turbines
                   - Format per SLDC protocol (XML/CSV/IEC 61850 — TBD)
                   - Queue + retry if VSAT link down
                         │
                         ▼
                   VSAT / Leased Line ──► SLDC Data Center
```

| Feature | Purpose |
|---------|---------|
| Local DB buffer | If VSAT drops, no data loss — sync when link returns |
| Aggregation | Reduces bandwidth from ~1 Mbps raw to ~50 Kbps SLDC payload |
| Retry queue | Automatic resend of missed SLDC intervals |
| Audit log | Proof of transmission for government compliance |

> **Client input needed:** SLDC data format, endpoint IP/port, required fields, and update interval (confirm with state load dispatch center).

---

## 7. Optional — Cloud / remote monitoring server

If you also want a **cloud server** for remote team access (separate from SLDC):

| Item | Specification |
|------|---------------|
| Type | Cloud VM (AWS / Azure / on-prem DC) |
| CPU | 4 vCPU |
| RAM | 8 GB |
| Disk | 100 GB SSD |
| Role | Read-only mirror or API relay from site server |

This is **optional**. SLDC compliance is met by the **site server** alone.

---

## 8. Pre-install checklist (client to arrange)

| # | Item | Status |
|---|------|--------|
| 1 | Site server hardware per Section 3 | Client arranges |
| 2 | Ubuntu 24.04 installed, static IP set | Client / we configure |
| 3 | UPS connected and tested | Client arranges |
| 4 | LAN cable from server to turbine IoT network switch | Client arranges |
| 5 | VSAT or leased line router connected to server LAN-2 | Client arranges |
| 6 | SLDC endpoint details (IP, port, protocol, data format) | **Client to obtain from SLDC** |
| 7 | SLDC static IP / VPN credentials | Client arranges |
| 8 | 300 turbine IMEI list (CSV) | Client provides |
| 9 | Site access (RDP/SSH) for our team | Client arranges |
| 10 | TLS certificate for MQTT (or we use pilot self-signed) | Joint decision |

---

## 9. Ports summary

| Port | Service | Open to |
|------|---------|---------|
| 8883 | MQTT TLS (turbines) | Turbine IoT subnet only |
| 3001 | REST API | Site LAN (+ VPN if remote) |
| 4173 | Dashboard | Site LAN (+ VPN if remote) |
| 5432 | PostgreSQL | **Localhost only** |
| 18083 | EMQX admin | **Localhost only** |
| Outbound | SLDC push | VSAT/leased line to SLDC IP |

---

## 10. Related documents

| Document | Purpose |
|----------|---------|
| `docs/LINUX_DEPLOYMENT_RUNBOOK.md` | Install steps after server is ready |
| `Attachment/MQTT_Connection_Sheet.md` | Turbine firmware connection details |
| `Attachment/Phase_D_Server_HMI_Roadmap.md` | 300-turbine rollout plan |
