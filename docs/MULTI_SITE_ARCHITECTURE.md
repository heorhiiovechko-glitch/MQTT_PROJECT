# Multi-Site Architecture — Cloud + 3 Site Servers + SLDC

**Project:** Chennai WindOps / MQTT SCADA  
**Date:** 2026-07-13  
**Fleet:** 300 turbines total — 100 per site × 3 sites  
**Servers:** 1 Cloud Main Server + 3 Site Sub-Servers

---

## 1. Confirmed architecture (client diagram)

```
                         ┌─────────────────────────┐
                         │   CLOUD SERVER (Linux)  │
                         │   Main Server           │
                         │   Fleet: 300 turbines   │
                         │   Central dashboard     │
                         └───────────┬─────────────┘
                                     │
              Site sync (internet / VPN / leased line)
                                     │
         ┌───────────────────────────┼───────────────────────────┐
         │                           │                           │
         ▼                           ▼                           ▼
┌─────────────────┐       ┌─────────────────┐       ┌─────────────────┐
│ Site 1          │       │ Site 2          │       │ Site 3          │
│ Sub-Server      │       │ Sub-Server      │       │ Sub-Server      │
│ 100 turbines    │       │ 100 turbines    │       │ 100 turbines    │
│ Broker+DB+SLDC  │       │ Broker+DB+SLDC  │       │ Broker+DB+SLDC  │
└────────┬────────┘       └────────┬────────┘       └────────┬────────┘
         │ VSAT/Lease              │ VSAT/Lease              │ VSAT/Lease
         └─────────────────────────┼─────────────────────────┘
                                   ▼
                         ┌─────────────────────────┐
                         │   SLDC Data Center      │
                         │   (Government)          │
                         └─────────────────────────┘
```

### Role of each server

| Server | Count | Turbines | Primary role |
|--------|-------|----------|--------------|
| **Cloud Main Server** | 1 | 300 (all sites) | Central fleet dashboard, aggregation, remote ops, scaling for more sites |
| **Site Sub-Server** | 3 | 100 each | Local MQTT ingest, local DB, site dashboard, **SLDC push via VSAT** |

### Data flow

```
Per site:
  100 IoT gateways ──MQTT :8883──► Site Sub-Server (broker + DB)
                                        │
                                        ├──► VSAT / Leased Line ──► SLDC (govt compliance)
                                        │
                                        └──► Cloud Main Server (fleet sync)

Cloud:
  Receives data from Site 1 + Site 2 + Site 3
  Shows all 300 turbines on one central dashboard
```

> **SLDC rule:** Each **site sub-server** pushes to SLDC via VSAT — not the cloud server.  
> Govt requires data to originate from the plant site.

---

## 2. Load per server

### Site sub-server (100 turbines, 2 sec interval)

| Metric | Value |
|--------|-------|
| Message rate | 50 messages/second |
| Daily volume | ~4.3 million messages/day |
| Raw storage | ~4–5 GB/day |
| 90-day retention | ~120–200 GB (with compression) |
| SLDC push bandwidth | ~30–100 Kbps (aggregated site data) |

### Cloud main server (300 turbines aggregate)

| Metric | Value |
|--------|-------|
| Receives from | 3 site servers (sync uplink) |
| Sync bandwidth | ~1–3 Mbps total (summary + selected telemetry) |
| Storage | Full fleet history or summary (configurable) |
| Dashboard users | Remote operators, management, customer |

---

## 3. Hardware specifications

### 3.1 Cloud Main Server (1 unit — you arrange)

| Item | Specification |
|------|---------------|
| **Role** | Central fleet server for 300 turbines + future expansion |
| **Deployment** | Cloud VM or data center (Linux) |
| **CPU** | **8 vCPU** minimum (12 vCPU preferred) |
| **RAM** | **32 GB** |
| **Storage** | **500 GB – 1 TB SSD** |
| **Network** | Public IP or VPN; **100 Mbps** minimum |
| **OS** | Ubuntu Server 24.04 LTS |
| **Software** | EMQX (optional relay), TimescaleDB, Node backend, React dashboard |
| **Backup** | Daily automated DB backup |

**Example:** AWS EC2 `m6i.2xlarge`, Azure `Standard_D8s_v5`, or on-prem VM with same specs.

---

### 3.2 Site Sub-Server (3 units — one per site, you arrange)

| Item | Specification |
|------|---------------|
| **Role** | Local collector for 100 turbines + SLDC push |
| **Deployment** | On-site at each wind farm (control room / substation) |
| **CPU** | **4–8 cores** (Intel Xeon or equivalent) |
| **RAM** | **16 GB** minimum (**32 GB** recommended) |
| **OS disk** | 2 × 240 GB SSD (RAID 1) |
| **Data disk** | **1 TB NVMe SSD** (500 GB minimum) |
| **Network** | **Dual Gigabit NIC** — NIC1: turbine LAN, NIC2: VSAT router |
| **UPS** | **1–2 KVA** online UPS (30 min minimum) |
| **OS** | Ubuntu Server 24.04 LTS |
| **Remote management** | iDRAC / iLO / IPMI |
| **Form factor** | Rack 1U–2U or industrial tower |

**Example:** Dell PowerEdge R360, HPE DL20 Gen11, or equivalent.

---

### 3.3 VSAT / leased line (per site — client arranges with ISP/SLDC)

| Item | Requirement |
|------|-------------|
| Quantity | **1 link per site** (3 total) |
| Minimum bandwidth | **2 Mbps** upstream (4 Mbps preferred) |
| Static IP | Required for SLDC whitelisting |
| VPN/MPLS | Per SLDC state utility requirement |
| Router | Connect to site sub-server NIC2 |

---

## 4. Software on each server

### Site sub-server (×3)

| Component | Purpose |
|-----------|---------|
| EMQX Broker | Receive MQTT from 100 local turbines |
| TimescaleDB | Store local telemetry (buffer if VSAT drops) |
| Node.js Backend | Ingestion + local API |
| Local Dashboard | Site operators view their 100 turbines |
| **SLDC Push Agent** | Aggregate + send site data to SLDC via VSAT |
| **Site Sync Agent** | Push/sync data to cloud main server |

### Cloud main server (×1)

| Component | Purpose |
|-----------|---------|
| TimescaleDB | Fleet-wide data store |
| Node.js Backend | Aggregate API from 3 sites |
| Central Dashboard | All 300 turbines — map, fleet view, alarms |
| (Optional) EMQX | Bridge/relay if needed |

---

## 5. Network diagram

```
SITE 1                          SITE 2                          SITE 3
────────                        ────────                        ────────
100 turbines                    100 turbines                    100 turbines
    │                               │                               │
    ▼                               ▼                               ▼
Sub-Server 1                    Sub-Server 2                    Sub-Server 3
:8883 MQTT                      :8883 MQTT                      :8883 MQTT
:4173 Dashboard                 :4173 Dashboard                 :4173 Dashboard
    │                               │                               │
    ├── VSAT ───────────────────────┼───────────────────────────────┤
    │         (each site own link)  │                               │
    ▼                               ▼                               ▼
                              SLDC Data Center

    │                               │                               │
    └──────────── Internet/VPN/Leased Line ───────────────────────┘
                                    │
                                    ▼
                          Cloud Main Server
                          :4173 Central Dashboard
                          All 300 turbines
```

---

## 6. Server procurement summary

| # | Server | Qty | Turbines | Location | Connects to |
|---|--------|-----|----------|----------|-------------|
| 1 | **Cloud Main Server** | 1 | 300 (fleet) | Cloud / data center | 3 site servers |
| 2 | **Site 1 Sub-Server** | 1 | 100 | Wind farm Site 1 | SLDC via VSAT + Cloud |
| 3 | **Site 2 Sub-Server** | 1 | 100 | Wind farm Site 2 | SLDC via VSAT + Cloud |
| 4 | **Site 3 Sub-Server** | 1 | 100 | Wind farm Site 3 | SLDC via VSAT + Cloud |

**Total servers: 4** (1 cloud + 3 site)

---

## 7. What client must provide

| # | Item | For |
|---|------|-----|
| 1 | Cloud server per spec §3.1 | Central fleet |
| 2 | 3 × site sub-servers per spec §3.2 | One per wind farm |
| 3 | 3 × VSAT or leased line connections | SLDC push per site |
| 4 | SLDC endpoint (IP, port, protocol) per state utility | SLDC agent config |
| 5 | Static IPs for all 4 servers | Firewall / whitelisting |
| 6 | VPN between sites and cloud (if no public internet) | Site → cloud sync |
| 7 | 300 turbine IMEI CSV (100 per site) | Device registration |
| 8 | SSH access to all 4 servers | Our installation team |

---

## 8. Installation order

| Step | Action |
|------|--------|
| 1 | Install **Site Sub-Server 1** — pilot 100 turbines, verify SLDC push |
| 2 | Install **Cloud Main Server** — connect Site 1, verify central dashboard |
| 3 | Roll out **Site 2** and **Site 3** sub-servers |
| 4 | Connect all 3 sites to cloud — full 300-turbine fleet view |
| 5 | SLDC go-live per site (after SLDC protocol confirmed) |

---

## 9. Related documents

| Document | Purpose |
|----------|---------|
| `docs/LINUX_DEPLOYMENT_RUNBOOK.md` | Linux install steps (applies to all 4 servers) |
| `docs/SITE_SERVER_SPECIFICATION.md` | Single-site spec (reference; superseded by this doc for multi-site) |
| `Attachment/MQTT_Connection_Sheet.md` | Turbine firmware — point to **site sub-server IP** |
| `Attachment/Phase_D_Server_HMI_Roadmap.md` | 300-turbine rollout |
