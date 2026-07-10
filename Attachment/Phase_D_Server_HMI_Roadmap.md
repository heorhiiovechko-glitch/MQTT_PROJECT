# Phase D — Central Server HMI (300 Turbines)

**Project:** Chennai WindOps / Way 2 extension  
**Server:** `103.38.50.83` (Versatile-SRV1)  
**Date:** 2026-07-10  
**Status:** Ready to start after client inputs (see Section 5)

---

## 1. Goal

Build a **central web HMI** on the server so operators can **view and control the full fleet** (target **300 turbines**) from one dashboard — without replacing the **local HMI** at each remote site.

**Confirmed client topology:**

```
Remote site (each turbine)
  Local HMI ←── RS232/RS485 ──→ Main controller
                                      ↑
  IP IoT gateway (1 IMEI/turbine) ────┘
                                      │
                                      ▼
Central server — WindOps dashboard (view + control)
```

- HMI stays on-site; server does **not** connect to HMI over RS485.  
- Server talks to the **IoT gateway**, which talks to the **controller**.  
- **One IMEI per turbine.**  
- **New protocol** (not Type 11 only).

---

## 2. Where we are today (Way 2 + Phase B/C)

| Capability | Status | Success rate |
|------------|--------|--------------|
| MQTT broker + device auth (8883) | Live | ~90% |
| Telemetry ingest → API → dashboard | Live (pilot) | ~90% |
| Unified install package (logs, MySQL, SMS config, ports) | Live | ~85% |
| Remote commands (TCP + MQTT API) | Live (Phase C) | ~70% |
| **300 turbines + new protocol + server HMI parity** | Not started | ~20% |
| **Overall vs full client vision** | In progress | **~45–50%** |

**Pilot devices today:** 4 registered in WindOps DB (SAN 01/07 + test seeds).  
**Legacy TCP (8888/8881)** continues in parallel during migration.

---

## 3. Phase D deliverables

| # | Deliverable | Outcome for client |
|---|-------------|-------------------|
| D1 | **New protocol parser** | IoT payloads decoded into standard tags |
| D2 | **Tag & command master** | Same parameters/controls as local HMI (data dictionary) |
| D3 | **300-turbine registry** | Full fleet visible on dashboard (IMEI, site, IP, model) |
| D4 | **Per-turbine HMI page** | Web screen: live parameters, trends, alarms, control buttons |
| D5 | **Fleet overview** | Map/list of 300 turbines — status, power, faults |
| D6 | **Command governance** | Audit log, optional approval, local vs remote priority rules |
| D7 | **Field pilot sign-off** | 1 real turbine: server view + Start/Stop proven end-to-end |
| D8 | **Rollout waves** | 10 → 50 → 300 turbines with monitoring and support runbook |

---

## 4. Proposed timeline (after client inputs received)

| Wave | Duration (indicative) | Scope |
|------|------------------------|--------|
| **D0 — Inputs** | 1–2 weeks | Protocol doc, HMI tag list, 300 CSV, pilot device assigned |
| **D1 — Parser + registry** | 2–3 weeks | New protocol in backend; import 300 devices |
| **D2 — Server HMI (1 turbine)** | 2–3 weeks | HMI-style web page matches parameter list for one pilot |
| **D3 — Commands + pilot** | 1–2 weeks | Server control verified on field IoT + controller |
| **D4 — Fleet scale** | 3–4 weeks | Fleet UI, performance, alarms, SMS rules |
| **D5 — Rollout** | Ongoing | 10 → 50 → 300 with client/OEM support |

*Dates depend on protocol complexity and firmware readiness.*

---

## 5. What client must provide (blocking)

| Priority | Item |
|----------|------|
| **P1** | New **protocol specification** + sample packets/JSON |
| **P1** | **HMI parameter list** (all monitored values, units, ranges) |
| **P1** | **HMI command list** (Start, Stop, Reset, etc. + controller codes) |
| **P1** | **300-turbine registry** CSV: IMEI, name, site/farm, IP (if known), controller model |
| **P1** | **One pilot turbine** (IoT gateway + controller) for lab/field test |
| P2 | Alarm/fault code list + SMS numbers for critical alerts |
| P2 | Rule when **local HMI** and **server** both command (priority / interlock) |
| P2 | Timezone (IST vs UTC) for logs and trends |

**Development cannot start D1 without P1 items.**

---

## 6. Technical approach (no platform change)

Extend existing stack — **no rip-and-replace:**

```
IP IoT device → EMQX (8883) / ChennaiSCADA (8888) → WindOps backend
                                                      → Tag DB + history
                                                      → React Server HMI
Dashboard control → API → MQTT command topic + TCP queue (Phase C)
```

Local HMI remains on RS232/RS485 to controller; server HMI is **functional parity** (same data + controls), not a pixel copy of vendor screens unless requested.

---

## 7. Success criteria (Phase D sign-off)

- [ ] 300 turbines listed on central dashboard  
- [ ] Pilot turbine: all agreed parameters updating live  
- [ ] Pilot turbine: Start/Stop (and agreed commands) from server → controller  
- [ ] Command audit log visible  
- [ ] Alarms + agreed SMS on critical faults  
- [ ] Client written acceptance on pilot → rollout plan approved  

---

## 8. URLs (current pilot server)

| Service | URL |
|---------|-----|
| Dashboard | http://103.38.50.83:4173/ |
| API | http://103.38.50.83:3001/api/turbines |
| MQTT (devices) | `mqtts://103.38.50.83:8883` |
| TCP (legacy) | `103.38.50.83:8888` |

Connection sheet: `Attachment/MQTT_Connection_Sheet.md`  
Deployment package: `Attachment/WindOps_Deployment_Package.md`

---

## 9. Next step

1. Client sends **P1 items** (Section 5).  
2. Joint review call — confirm command priority and pilot turbine.  
3. Kick off **D1** (parser + registry import).

**Contact for technical handoff:** share protocol + HMI lists to embedded/server team via agreed channel.

---

*Document version: 1.0 — Phase D roadmap for client approval*
