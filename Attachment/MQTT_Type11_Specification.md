# MQTT Specification — Model Type 11 (WTS)

**Project:** Chennai WindOps / Versatile SCADA  
**Version:** 1.0  
**Date:** June 2026  
**Audience:** Embedded / IoT firmware developer  
**Source:** `Vesratile.Common/Type11.cs` (Versatile 166ip Service) + client confirmed requirements  
**Parent document:** `MQTT_Specification_Embedded_v1.md` (shared broker, topic, and envelope rules)

---

## 1. Type 11 summary

| Item | Value |
|------|-------|
| `model_type` | **11** |
| `project_version` | **`WTS`** |
| Legacy TCP identifier | Packet contains `"WTS"` in `Project_Version` field |
| Legacy DB table | `device_data_f11` |
| Publish rate | **1 message per second** (telemetry) |
| Tag naming | All telemetry fields prefixed with `tag_` (except standard header fields) |
| Legacy CSV field count | **88+** positional fields (bracketed `$...#` TCP format) |

Type 11 turbines use a distinct tag namespace (`tag_grpm`, `tag_power`, etc.). Firmware **must** use these exact names — they do not match Type 1–10 field names.

---

## 2. Broker connection & topics

Same as the main MQTT spec. Type 11 devices use the same broker and topic pattern.

| Setting | Value |
|---------|-------|
| Port | **8883** (MQTT over TLS) |
| Client ID | `{imei}` — 15-digit IMEI |
| Username / Password | Provided at device registration |
| QoS | **1** (telemetry and events) |
| Keep alive | 60 seconds |

### Topics

| Purpose | Topic | Rate |
|---------|-------|------|
| Telemetry | `windops/devices/{imei}/telemetry` | Every **1 second** |
| Events / alarms | `windops/devices/{imei}/events` | On status change or fault only |

**Example IMEI:** `865190017532907`  
**Telemetry topic:** `windops/devices/865190017532907/telemetry`

### Do NOT send from device

- Customer name or tenant ID
- GPS latitude / longitude
- Any subscribe requests (device is publisher only)

---

## 3. Telemetry JSON envelope

Every telemetry message **must** set `model_type: 11` and `project_version: "WTS"`.

```json
{
  "schema_version": 1,
  "message_type": "telemetry",
  "model_type": 11,
  "project_version": "WTS",
  "device_id": "865190017532907",
  "turbine_id": "S00001",
  "timestamp": {
    "utc": "2026-06-29T10:15:00Z",
    "device_date": "29.06.2026",
    "device_time": "15:45:00"
  },
  "tags": {
    "Message_ID": "WTWMD",
    "IMEI": "865190017532907",
    "Date_F": "29.06.2026",
    "Time_F": "15:45:00",
    "Project_Version": "WTS",
    "ID_Number": "S00001",
    "tag_grpm": 1320.5,
    "tag_rrpm": 22.4,
    "tag_windspd": 5.2,
    "tag_pitch": 1.8,
    "tag_react": 12.5,
    "tag_date": "29-Jun-26",
    "tag_time": "15:45:00",
    "tag_power": 168.4,
    "tag_status": "Run",
    "tag_warning": "",
    "tag_prod_kwh": 1250000,
    "tag_cons_kwh": 8500,
    "tag_prod_kvarh": 42000,
    "tag_cons_kvarh": 3100,
    "tag_yaw_dir": "CW",
    "tag_yaw_angle": 245,
    "tag_r_vol": 392.5,
    "tag_y_vol": 391.0,
    "tag_b_vol": 393.2,
    "tag_r_curr": 32.1,
    "tag_y_curr": 31.8,
    "tag_b_curr": 32.0,
    "tag_freq": 49.95,
    "tag_pow_factor": 0.92,
    "tag_small_g_kwh": 450000,
    "tag_big_g_kwh": 800000,
    "tag_pow_10_mins": 155.2,
    "tag_wind_10_mins": 4.8,
    "tag_gw_temp": 42.5,
    "tag_gv_temp": 41.0,
    "tag_gu_temp": 40.5,
    "tag_thy_temp": 38.0,
    "tag_amb_temp": 28.5,
    "tag_gearbox_temp": 52.0,
    "tag_nacl_temp": 35.0,
    "tag_gearbox_hss_temp": 48.0,
    "tag_cap_pnl_temp": 36.5,
    "tag_small_gw_temp": 39.0,
    "tag_small_gv_temp": 38.5,
    "tag_small_gu_temp": 38.0,
    "tag_hub_bear_temp": 44.0,
    "tag_fluid_couple_temp": 41.5,
    "tag_gen_de_bear_temp": 43.0,
    "tag_gen_nde_bear_temp": 42.0,
    "tag_hss_otr_temp": 46.0,
    "tag_intrnl_temp": 37.0,
    "tag_gad_kwh": 400000,
    "tag_gam_kwh": 420000,
    "tag_gay_kwh": 430000,
    "tag_total_hrs": 85000,
    "tag_access_hrs": 82000,
    "tag_work_hrs": 78000,
    "tag_wtg_ok_hrs": 76000,
    "tag_grid_ok_hrs": 75500,
    "tag_mac_tdy_avblty": 98.5,
    "tag_mac_mth_avblty": 97.2,
    "tag_mac_yr_avblty": 96.8,
    "tag_grid_tdy_avblty": 99.1,
    "tag_grid_mth_avblty": 98.0,
    "tag_grid_yr_avblty": 97.5,
    "tag_capcty_tdy_avblty": 85.2,
    "tag_capcty_mth_avblty": 82.1,
    "tag_capcty_yr_avblty": 80.5,
    "Log_Val": 0.0,
    "Acc_Val": 0.0,
    "Dummy1": "",
    "Dummy2": "",
    "Dummy3": "",
    "Dummy4": "",
    "Dummy5": "",
    "Dummy6": "",
    "Dummy7": "",
    "Dummy8": "",
    "Dummy9": "",
    "Dummy10": "",
    "Dummy11": "",
    "Dummy12": "",
    "Dummy13": "",
    "Dummy14": "",
    "Dummy15": "",
    "Dummy16": "",
    "Date_S": "29.06.2026",
    "Time_S": "15:45:00"
  }
}
```

### 3.1 Envelope field rules

| Field | Required | Rule |
|-------|----------|------|
| `schema_version` | Yes | Always `1` |
| `message_type` | Yes | Always `"telemetry"` |
| `model_type` | Yes | Always **11** |
| `project_version` | Yes | Always **`"WTS"`** |
| `device_id` | Yes | 15-digit IMEI string |
| `turbine_id` | Yes | `ID_Number` from device (e.g. `S00001`) |
| `timestamp.utc` | Yes | ISO-8601 UTC |
| `timestamp.device_date` | Optional | Device local date as currently sent |
| `timestamp.device_time` | Optional | Device local time as currently sent |
| `tags` | Yes | **All 89 tags** listed in Section 5 |

### 3.2 Tag value rules

1. **Numeric sensors** (RPM, power, voltage, current, frequency, temperatures, counters): send as JSON **numbers** — no units in the value  
   - Correct: `"tag_windspd": 5.2`  
   - Wrong: `"tag_windspd": "5.2 m/s"`  
2. **Status / text fields** (`tag_status`, `tag_warning`, `tag_yaw_dir`, `Dummy1`–`Dummy16`): send as JSON **strings**  
3. **Hour / energy counters** that legacy TCP sent with `"h"` suffix: send as **plain numbers** (strip `"h"` suffix)  
   - Legacy TCP: `"76000h"` → MQTT: `"tag_wtg_ok_hrs": 76000`  
4. **Availability fields** (`tag_*_avblty`): send as numeric percentage e.g. `98.5`  
5. If a sensor is unavailable, send `null` — do **not** omit the tag key  
6. Include **every tag** on every telemetry message, even if unchanged  

---

## 4. Event / alarm JSON envelope

Publish to `windops/devices/{imei}/events` when **`tag_status` changes** or a fault/alarm occurs. Do **not** publish events every second.

The legacy Type 11 server triggers SMS alerts when `tag_status` changes (compared to previous status). MQTT events serve the same purpose.

```json
{
  "schema_version": 1,
  "message_type": "event",
  "model_type": 11,
  "project_version": "WTS",
  "device_id": "865190017532907",
  "turbine_id": "S00001",
  "timestamp": {
    "utc": "2026-06-29T10:20:15Z",
    "device_date": "29.06.2026",
    "device_time": "15:50:15"
  },
  "event": {
    "Message_ID": "WTWMD",
    "IMEI": "865190017532907",
    "Date_F": "29.06.2026",
    "Time_F": "15:50:15",
    "Status": "Grid Drop",
    "Date": "29-Jun-26",
    "Time": "15:50:15",
    "Date_S": "29.06.2026",
    "Time_S": "15:50:15",
    "Project_Version": "WTS",
    "Phone": ""
  }
}
```

### 4.1 Event rules

| Field | Rule |
|-------|------|
| `message_type` | Always `"event"` |
| `event.Status` | New status or alarm text — maps to legacy `tag_status` on change |
| `event.Phone` | Legacy field — send empty string `""` if unused |
| Publish trigger | Immediately on status change or fault — **not** on every telemetry tick |

### 4.2 Legacy error packet variants (reference)

The old TCP socket accepted three error sub-formats identified by `ID_Number`:

| Legacy ID pattern | Error code stored | Notes |
|-------------------|-------------------|-------|
| Contains `00001` | ER1 | Short error packet (7–8 fields) |
| Contains `00002` | ER2 | Includes optional Date/Time fields |
| Contains `00003` | ER3 | Alternate short format |

For MQTT, all variants map to the **same event envelope** above. Set `event.Status` to the alarm/status text regardless of legacy sub-format.

---

## 5. Complete Type 11 tag reference

Include **all tags** in every telemetry message inside the `tags` object. Order does not matter in JSON.

### 5.1 Standard header tags (6 fields)

| Tag | JSON type | Description |
|-----|-----------|-------------|
| `Message_ID` | string | Packet ID, e.g. `WTWMD` |
| `IMEI` | string | 15-digit device modem ID |
| `Date_F` | string | Device date (firmware format) |
| `Time_F` | string | Device time (firmware format) |
| `Project_Version` | string | Always `WTS` |
| `ID_Number` | string | Turbine label, e.g. `S00001` |

### 5.2 Operational tags

| Tag | JSON type | Unit / notes |
|-----|-----------|--------------|
| `tag_grpm` | number | Generator RPM |
| `tag_rrpm` | number | Rotor RPM |
| `tag_windspd` | number | Wind speed (m/s) |
| `tag_pitch` | number | Pitch angle (degrees) |
| `tag_react` | number | Reactive power |
| `tag_date` | string | Device date (display format) |
| `tag_time` | string | Device time (display format) |
| `tag_power` | number | Active power (kW) |
| `tag_status` | string | Turbine status e.g. `Run`, `Grid Drop`, `Fault`, `Stop` |
| `tag_warning` | string | Warning text — empty string if none |

### 5.3 Energy tags

| Tag | JSON type | Unit / notes |
|-----|-----------|--------------|
| `tag_prod_kwh` | number | Production kWh (cumulative) |
| `tag_cons_kwh` | number | Consumption kWh |
| `tag_prod_kvarh` | number | Production kVArh |
| `tag_cons_kvarh` | number | Consumption kVArh |
| `tag_small_g_kwh` | number | Small generator kWh |
| `tag_big_g_kwh` | number | Big generator kWh |
| `tag_gad_kwh` | number | Phase R energy |
| `tag_gam_kwh` | number | Phase Y energy |
| `tag_gay_kwh` | number | Phase B energy |
| `tag_pow_10_mins` | number | 10-minute average power |
| `tag_wind_10_mins` | number | 10-minute average wind speed |

### 5.4 Yaw tags

| Tag | JSON type | Unit / notes |
|-----|-----------|--------------|
| `tag_yaw_dir` | string | Yaw direction e.g. `CW`, `CCW` |
| `tag_yaw_angle` | number | Yaw angle (degrees) |

### 5.5 Electrical tags

| Tag | JSON type | Unit / notes |
|-----|-----------|--------------|
| `tag_r_vol` | number | R-phase voltage (V) |
| `tag_y_vol` | number | Y-phase voltage (V) |
| `tag_b_vol` | number | B-phase voltage (V) |
| `tag_r_curr` | number | R-phase current (A) |
| `tag_y_curr` | number | Y-phase current (A) |
| `tag_b_curr` | number | B-phase current (A) |
| `tag_freq` | number | Grid frequency (Hz) |
| `tag_pow_factor` | number | Power factor |

### 5.6 Temperature tags

| Tag | JSON type | Location |
|-----|-----------|----------|
| `tag_gw_temp` | number | Generator winding |
| `tag_gv_temp` | number | Generator winding |
| `tag_gu_temp` | number | Generator winding |
| `tag_thy_temp` | number | Thyristor |
| `tag_amb_temp` | number | Ambient |
| `tag_gearbox_temp` | number | Gearbox |
| `tag_nacl_temp` | number | Nacelle |
| `tag_gearbox_hss_temp` | number | Gearbox HSS |
| `tag_cap_pnl_temp` | number | Capacitor panel |
| `tag_small_gw_temp` | number | Small generator winding |
| `tag_small_gv_temp` | number | Small generator winding |
| `tag_small_gu_temp` | number | Small generator winding |
| `tag_hub_bear_temp` | number | Hub bearing |
| `tag_fluid_couple_temp` | number | Fluid coupling |
| `tag_gen_de_bear_temp` | number | Generator DE bearing |
| `tag_gen_nde_bear_temp` | number | Generator NDE bearing |
| `tag_hss_otr_temp` | number | HSS outer |
| `tag_intrnl_temp` | number | Internal |

### 5.7 Hour counter tags

Legacy TCP sometimes appended `"h"` to hour values. Send as plain numbers in MQTT.

| Tag | JSON type | Description |
|-----|-----------|-------------|
| `tag_total_hrs` | number | Total operating hours |
| `tag_access_hrs` | number | Access hours |
| `tag_work_hrs` | number | Work hours |
| `tag_wtg_ok_hrs` | number | Turbine OK hours |
| `tag_grid_ok_hrs` | number | Grid OK hours |

### 5.8 Availability tags

| Tag | JSON type | Description |
|-----|-----------|-------------|
| `tag_mac_tdy_avblty` | number | Machine availability today (%) |
| `tag_mac_mth_avblty` | number | Machine availability this month (%) |
| `tag_mac_yr_avblty` | number | Machine availability this year (%) |
| `tag_grid_tdy_avblty` | number | Grid availability today (%) |
| `tag_grid_mth_avblty` | number | Grid availability this month (%) |
| `tag_grid_yr_avblty` | number | Grid availability this year (%) |
| `tag_capcty_tdy_avblty` | number | Capacity availability today (%) |
| `tag_capcty_mth_avblty` | number | Capacity availability this month (%) |
| `tag_capcty_yr_avblty` | number | Capacity availability this year (%) |

### 5.9 Diagnostic & placeholder tags

| Tag | JSON type | Description |
|-----|-----------|-------------|
| `Log_Val` | number | Log value |
| `Acc_Val` | number | Accumulator value |
| `Dummy1` – `Dummy16` | string | Reserved placeholders — send empty string if unused |
| `Date_S` | string | Server-side date stamp (device may send; server may overwrite) |
| `Time_S` | string | Server-side time stamp (device may send; server may overwrite) |

---

## 6. Legacy TCP → MQTT mapping

| Legacy TCP (port 8888) | MQTT Type 11 |
|------------------------|--------------|
| `[$WTWMD,imei,date,time,WTS,S00001,...]` bracketed CSV | JSON `tags` object |
| Positional field index | Named `tag_*` keys |
| `"WTS"` in field 5 → Type 11 | `"project_version": "WTS"`, `"model_type": 11` |
| `tag_status` change → SMS trigger | Publish to `/events` topic |
| EType / error sub-packets (ER1/ER2/ER3) | `/events` topic with `message_type: "event"` |
| `#` packet terminator | Not used in MQTT |
| Customer in MySQL `device_register` | Server-side only — not on device |
| Port 8888 / 8881 | Port **8883** TLS |

### Positional index reference (legacy TCP)

For engineers migrating existing firmware, the legacy CSV field order matches `FieldType` in `Type11.cs`:

```
Index 0:  Message_ID
Index 1:  IMEI
Index 2:  Date_F
Index 3:  Time_F
Index 4:  Project_Version  (WTS)
Index 5:  ID_Number
Index 6:  tag_grpm
Index 7:  tag_rrpm
Index 8:  tag_windspd
Index 9:  tag_pitch
Index 10: tag_react
Index 11: tag_date
Index 12: tag_time
Index 13: tag_power
Index 14: tag_status        ← status change triggers event/SMS
Index 15: tag_warning
... (continues through Dummy16)
```

---

## 7. Server-side behaviour (reference)

| Condition | Server action |
|-----------|---------------|
| IMEI **registered** in admin | Store telemetry in PostgreSQL |
| IMEI **not registered** | **No DB insert** — write to temp log only |
| `tag_status` **changes** | Insert event record; trigger SMS if enabled for customer |
| IMEI **replaced** on hardware | Admin assigns new IMEI — device uses new MQTT credentials |
| GPS location | Admin panel only — never from device |

---

## 8. Firmware checklist — Type 11

- [ ] Set `model_type: 11` and `project_version: "WTS"` on every message  
- [ ] Connect to MQTT broker on port **8883** with TLS  
- [ ] Use IMEI as `device_id` and MQTT client ID  
- [ ] Publish to `windops/devices/{imei}/telemetry` every **1 second**  
- [ ] Include **all 89 tags** (Section 5) in every telemetry message  
- [ ] Use exact `tag_*` field names — do not rename to Type 1-style names  
- [ ] Send numeric values as JSON numbers (strip legacy `"h"` suffix from hour fields)  
- [ ] Publish to `windops/devices/{imei}/events` when `tag_status` changes  
- [ ] Do **not** send customer name or GPS  
- [ ] Reconnect automatically on disconnect  
- [ ] Use QoS **1**  

---

## 9. Document history

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | June 2026 | Initial Type 11 spec from `Type11.cs` + client requirements |

**Related documents:**
- `MQTT_Specification_Embedded_v1.md` — full multi-type spec (Types 1–11)
- `MQTT_Project_Record.md` — project scope and phase plan
