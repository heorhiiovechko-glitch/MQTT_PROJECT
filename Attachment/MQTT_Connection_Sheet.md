# MQTT Connection Sheet — Chennai WindOps (Firmware Handover)

**MQTT server:** `103.38.50.172` (versatile-lnxsrv1 — Linux)  
**Legacy TCP server:** `103.38.50.83` (Versatile-SRV1 — Windows, 8888/8881 only)  
**Date:** 2026-07-14  
**Stage:** Phase 1 pilot — **ready for secure MQTT device testing**  
**Spec:** `Attachment/MQTT_Type11_Specification.md` (model_type=11, project_version=WTS)

---

## 1. Broker endpoints

| Environment | Host | Port | TLS | Use |
|-------------|------|------|-----|-----|
| **Production (field devices)** | `103.38.50.172` | **8883** | **Yes** | MQTT firmware after TCP upgrade |
| **Lab / internal only** | `103.38.50.172` | **1883** | No | Server-side testing only — not open on public firewall |

| Setting | Value |
|---------|-------|
| Protocol | MQTT 3.1.1 or 5.0 |
| Client ID | `{imei}` — 15-digit IMEI string |
| QoS | **1** (telemetry and events) |
| Keep alive | **60** seconds |
| Clean session | `true` |

> **Note:** Legacy TCP devices on port **8888/8881** remain on `103.38.50.83` until MQTT firmware is deployed. Port 8883 requires MQTT+TLS — not a TCP port replacement.

---

## 2. TLS (port 8883)

| Item | Value |
|------|-------|
| TLS versions | TLS 1.2, TLS 1.3 |
| Server certificate | EMQX pilot certificate (self-signed, CN=`windops-mqtt`) |
| CA file for device | `deploy/linux/certs/cacert.pem` (copy to `Attachment/mqtt-ca-cacert.pem` for handover) |
| Certificate verify | Devices must trust the supplied CA; for pilot, hostname verify may be disabled (cert CN is not the IP) |

> **Note:** Replace with CA-signed or Let's Encrypt certificate before full fleet rollout.

---

## 3. Authentication

Authentication is **enabled** on both 1883 and 8883. Anonymous connections are **disabled**.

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
    "utc": "2026-07-14T10:15:00Z",
    "device_date": "14.07.2026",
    "device_time": "15:45:00"
  },
  "tags": { }
}
```

Full field list (all 89 tags): see `Attachment/MQTT_Type11_Specification.md`.

---

## 7. Verification after first push

Within **10 seconds** of publishing, the server should show updated data:

```http
GET http://103.38.50.172:3001/api/turbines
```

Check `last_seen_at` and `status` for your IMEI.

Dashboard: `http://103.38.50.172:4173`

---

## 8. Support contacts

| Role | Action |
|------|--------|
| **Firmware** | Implement per `MQTT_Type11_Specification.md`; test with SAN 01 credentials above |
| **Ops** | EMQX dashboard: `http://127.0.0.1:18083` on server (localhost only; admin credentials on request) |
| **Dev** | Re-run `node backend/scripts/setup-emqx-auth.mjs` to add more device users |

---

## 9. Legacy TCP (existing fleet — do not change yet)

Most installed devices still use **TCP 8888/8881** on `103.38.50.83`, not MQTT. MQTT cutover is per-device after firmware upgrade to MQTT+TLS on `103.38.50.172:8883`.
