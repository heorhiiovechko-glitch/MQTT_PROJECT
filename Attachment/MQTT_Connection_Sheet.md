# MQTT Connection Sheet — Chennai WindOps (Firmware Handover)

**Server:** `103.38.50.83` (Versatile-SRV1)  
**Date:** 2026-07-08  
**Stage:** Phase 1 pilot — **ready for device push testing**  
**Spec:** `Attachment/MQTT_Type11_Specification.md` (model_type=11, project_version=WTS)

---

## 1. Broker endpoints

| Environment | Host | Port | TLS | Use |
|-------------|------|------|-----|-----|
| **Production (preferred)** | `103.38.50.83` | **8883** | **Yes** | Field devices |
| **Lab / pilot only** | `103.38.50.83` | **1883** | No | Internal testing only |

| Setting | Value |
|---------|-------|
| Protocol | MQTT 3.1.1 or 5.0 |
| Client ID | `{imei}` — 15-digit IMEI string |
| QoS | **1** (telemetry and events) |
| Keep alive | **60** seconds |
| Clean session | `true` |

---

## 2. TLS (port 8883)

| Item | Value |
|------|-------|
| TLS versions | TLS 1.2, TLS 1.3 |
| Server certificate | EMQX pilot certificate (self-signed) |
| CA file for device | `Attachment/mqtt-ca-cacert.pem` |
| Certificate verify | Devices must trust the supplied CA, **or** disable verify for lab only |

> **Note:** A commercial/Let's Encrypt certificate for production hostname will replace the pilot self-signed cert before full fleet rollout.

---

## 3. Authentication

Authentication is **enabled** on both 1883 and 8883.

| Role | Username format | Password |
|------|-----------------|----------|
| Device | `device_{imei}` | Issued per device at registration (see §4) |
| Backend ingest | `windops_ingest` | Server-side only — not for devices |

**Example:** IMEI `869988016655389` → username `device_869988016655389`

---

## 4. Registered test devices (pilot)

### SAN 01 (primary test device)

| Field | Value |
|-------|-------|
| Turbine name | SAN 01 |
| IMEI | `869988016655389` |
| Model type | 11 (WTS) |
| Client ID | `869988016655389` |
| Username | `device_869988016655389` |
| Password | `WindOps_SAN01_2026!` |
| Telemetry topic | `windops/devices/869988016655389/telemetry` |
| Events topic | `windops/devices/869988016655389/events` |

### SAN 07 (secondary test device)

| Field | Value |
|-------|-------|
| Turbine name | SAN 07 |
| IMEI | `862265073105450` |
| Model type | 11 (WTS) |
| Client ID | `862265073105450` |
| Username | `device_862265073105450` |
| Password | `WindOps_SAN07_2026!` |
| Telemetry topic | `windops/devices/862265073105450/telemetry` |
| Events topic | `windops/devices/862265073105450/events` |

> Share passwords through a secure channel in production. Rotate before fleet rollout.

---

## 5. Topics & publish rate

| Purpose | Topic pattern | Rate |
|---------|---------------|------|
| Telemetry | `windops/devices/{imei}/telemetry` | **1 message per second** |
| Events / alarms | `windops/devices/{imei}/events` | On status change or fault only |

### Do NOT send from device
- Customer name or tenant ID
- GPS latitude / longitude
- Subscribe requests (device is publisher only)

---

## 6. Payload (Type 11 summary)

Every telemetry message must include:

```json
{
  "schema_version": 1,
  "message_type": "telemetry",
  "model_type": 11,
  "project_version": "WTS",
  "device_id": "869988016655389",
  "turbine_id": "SAN 01",
  "timestamp": {
    "utc": "2026-07-08T02:30:00Z",
    "device_date": "08.07.2026",
    "device_time": "08:00:00"
  },
  "tags": { }
}
```

Full field list: see `Attachment/MQTT_Type11_Specification.md`.

---

## 7. Verification after first push

Within **10 seconds** of publishing, the server should show updated data:

```http
GET http://103.38.50.83:3001/api/turbines
```

Check `last_seen_at` and `status` for your IMEI.

Dashboard: `http://103.38.50.83:8080/` (login: `operator.demo`)

---

## 8. Support contacts

| Role | Action |
|------|--------|
| **Firmware** | Implement per `MQTT_Type11_Specification.md`; test with SAN 01 credentials above |
| **Ops** | EMQX dashboard: `http://103.38.50.83:18083` (admin: `windopsadmin`) |
| **Dev** | Re-run `node backend/scripts/setup-emqx-auth.mjs` to add more device users |

---

## 9. Legacy TCP (existing fleet — do not change yet)

Most installed devices still use **TCP 8888/8881**, not MQTT. MQTT cutover is per-device after firmware update.
