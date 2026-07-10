# MQTT Requirements Checklist — Owners & Actions

**Source:** `Attachment/MQTT_Requirements.md` (from `MQTT_Requirements.pdf`)  
**Project:** Chennai WindOps — Way 2 colocated on `103.38.50.83`  
**Last updated:** 2026-07-08  

**Status key:** ✅ Done · 🟡 Partial · ❌ Not started · ⏳ Blocked on client  

---

## Summary

| Status | Count |
|--------|------:|
| ✅ Done | 4 |
| 🟡 Partial | 5 |
| ❌ Not started | 2 |
| ⏳ Blocked on client | 4 |

**CRITICAL items (4):** 0 fully done · 2 partial · 2 blocked on client  

---

## Checklist

| # | Item | Critical | Status | Owner | Action |
|---|------|:--------:|--------|-------|--------|
| 1 | **MQTT broker** — hostname, port, MQTT version, TLS certificate | **Yes** | 🟡 Partial | **Ops** | Pilot uses embedded broker on `103.38.50.83:1883` (no TLS). **Action:** Decide production broker (EMQX vs embedded+TLS). Obtain TLS cert. Open cloud + Windows firewall **8883**. Document hostname for firmware (`103.38.50.83` or DNS name). |
| 2 | **Device credentials** — issuance process + one test device | **Yes** | 🟡 Partial | **Dev** + **Ops** | Backend creates `device_{imei}` on `/api/admin/turbines`. **Action:** Document credential workflow. Create EMQX/broker users when TLS broker live. Provide **one test IMEI + password** to firmware team (e.g. SAN 01 `869988016655389`). |
| 3 | **Database access** — PostgreSQL or permission to provision | No | 🟡 Partial | **Ops** + **Dev** | Pilot uses **SQLite** (`D:\MQTT\backend\data\windops.db`). Spec requires PostgreSQL/TimescaleDB. **Action:** Either approve SQLite for Phase 1 pilot sign-off, or install PostgreSQL/Docker on `103.38.50.83` and set `DATABASE_URL`. Run `npm run migrate`. |
| 4 | **Device registry** — CSV: IMEI, Turbine ID, model type, project version, customer, GPS, alert phones | No | 🟡 Partial | **Client** + **Ops** | SAN 01 & SAN 07 registered via API only. **Action:** Client exports master list from `va_master.device_register` + GPS/phones. Ops imports via `/api/admin/turbines` or SQL seed script. Include `model_type=11`, `project_version=WTS` for F11 turbines. |
| 5 | **SMS gateway** — provider, API URL, credentials, sender ID, limits | No | ❌ Not started | **Client** | **Action:** Client provides SMS provider details (same or new vs legacy Versatile). Dev wires gateway in Step C (not in backend today). |
| 6 | **Alert recipients & rules** — status triggers, phones per turbine, throttling | **Yes** | ⏳ Blocked | **Client** | Legacy TCP sends SMS on `tag_status` change (Type 11). **Action:** Client documents: which statuses → SMS, phone numbers per turbine/customer, repeat/throttle rules. Dev maps to MQTT `/events` handler + SMS module. |
| 7 | **Timezone & format** — UTC vs IST, exact timestamp format | **Yes** | ⏳ Blocked | **Client** + **Dev** | Attachment spec uses `timestamp.utc` (ISO-8601) + device local `DD.MM.YYYY`. **Action:** Client confirms IST for display vs UTC for storage. Dev documents in ingest (`payload-normalize.ts`) and dashboard. Align legacy MySQL timestamps if bridging. |
| 8 | **Sample real messages** — real packets per type, especially Type 11 | No | 🟡 Partial | **Ops** + **Dev** | Synthetic Attachment samples in `sample-publisher.mjs`. **Action:** Ops exports real packets from `C:\inetpub\wwwroot\versatile_log\EventLog\...\Type11_{IMEI}.txt` or MySQL `device_data_f11`. Dev validates parser against captures. |
| 9 | **Deployment target** — OS, host, access, logs, retention | No | 🟡 Partial | **Ops** | Target: **Windows Server**, `103.38.50.83`, RDP + Cursor Remote, `D:\MQTT`. Backend scheduled task **WindOps MQTT Backend**. **Action:** Document log paths (`backend/logs/`, `unregistered_devices.log`), retention policy, and ensure single backend instance on port 3001 (stop duplicate `C:\WindOps\...` process if present). |
| 10 | **Licensing / migration** — keep license key? migrate MySQL history? | No | ✅ Done | **Client** + **Ops** | **Decision (pilot):** Legacy license unchanged on 8881/8888; MQTT stack **fresh DB** (SQLite); no MySQL history migration yet. **Action:** Client confirms before production. Step C = optional MySQL read bridge. |
| 11 | **Test access & sign-off** — test broker/device, completion criteria | No | 🟡 Partial | **Client** + **Dev** + **Ops** | Pilot broker live; SAN 01 nested Attachment ingest verified. **Action:** Define sign-off checklist (below). Client assigns one MQTT-capable device or approves sample publisher for lab sign-off. |

---

## CRITICAL items — detail

### 1. MQTT broker (Owner: Ops, support: Dev)

| Step | Action | Done? |
|------|--------|:-----:|
| 1.1 | Confirm broker strategy: EMQX (Docker) vs embedded Aedes + TLS wrapper | ☐ |
| 1.2 | Publish connection sheet: host, port **8883**, MQTT 3.1.1/5.0, TLS version | ☐ |
| 1.3 | Install/provide TLS certificate (Let's Encrypt / commercial) | ☐ |
| 1.4 | Open provider firewall + Windows firewall for 8883 | ☐ |
| 1.5 | Keep 1883 for internal pilot only; disable publicly before production | ☐ |

### 2. Device credentials (Owner: Dev, support: Ops)

| Step | Action | Done? |
|------|--------|:-----:|
| 2.1 | Document: register IMEI in admin → username `device_{imei}` → password in broker | ☐ |
| 2.2 | Create test credentials for SAN 01 (share securely with firmware team) | ☐ |
| 2.3 | Enable broker authentication (disable anonymous) | ☐ |
| 2.4 | Match `MQTT_USERNAME` / `MQTT_PASSWORD` in backend `.env` for ingest user | ☐ |

### 6. Alert recipients & rules (Owner: Client, implement: Dev)

| Step | Action | Done? |
|------|--------|:-----:|
| 6.1 | Client fills alert matrix (status → SMS yes/no, numbers) | ☐ |
| 6.2 | Client defines throttle (e.g. max 1 SMS per status per hour) | ☐ |
| 6.3 | Dev implements `/events` → SMS on `event.Status` change | ☐ |
| 6.4 | Ops tests with pilot turbine status change | ☐ |

### 7. Timezone & format (Owner: Client, document: Dev)

| Step | Action | Done? |
|------|--------|:-----:|
| 7.1 | Client confirms: device sends IST in `device_date`/`device_time`? | ☐ |
| 7.2 | Dev stores `telemetry_events.time` as UTC; dashboard displays IST if required | ☐ |
| 7.3 | Add agreed format to `Attachment/MQTT_Type11_Specification.md` errata if needed | ☐ |

---

## Suggested sign-off criteria (Item 11)

| # | Criterion | Owner | Pass? |
|---|-----------|-------|:-----:|
| S1 | Registered IMEI telemetry appears in `/api/turbines` within 10s | Dev | ☐ |
| S2 | Attachment nested Type 11 envelope ingests correctly | Dev | ✅ |
| S3 | `/events` creates alarm row on status change | Dev | ☐ |
| S4 | Legacy 8881/8888 still running in parallel | Ops | ☐ |
| S5 | Dashboard `http://103.38.50.83:4173` shows live turbine | Ops | ☐ |
| S6 | One real device OR approved lab publisher accepted by client | Client | ☐ |
| S7 | TLS 8883 + device auth enabled for production | Ops | ☐ |
| S8 | Client written approval | Client | ☐ |

---

## Role definitions

| Owner | Responsibility |
|-------|----------------|
| **Client** | Registry data, SMS rules, phones, timezone decision, sign-off |
| **Ops** | Server `103.38.50.83`, firewall, services, legacy SCADA, logs, broker install |
| **Dev** | Backend, ingest adapter, dashboard, sample tools, API registration |
| **Firmware** | Device MQTT client per `Attachment/MQTT_Type11_Specification.md` |

---

## Next 5 actions (recommended order)

1. **Client** — Send alert matrix + timezone confirmation (Items 6, 7).  
2. **Ops** — Stop duplicate backend on `C:\WindOps\...`; keep only `D:\MQTT` on port 3001.  
3. **Client** — Export device registry CSV from MySQL (Item 4).  
4. **Ops** — Export 10+ real Type 11 log lines from EventLog (Item 8).  
5. **Ops + Dev** — Plan TLS 8883 broker cutover (Item 1).  

---

## Related documents

- `Attachment/MQTT_Requirements.md` — original requirements  
- `Attachment/MQTT_Specification_Embedded_v1.md` — firmware spec (all types)  
- `Attachment/MQTT_Type11_Specification.md` — Type 11 / WTS / F11  
- `backend/src/payload-normalize.ts` — Attachment envelope ingest adapter  
