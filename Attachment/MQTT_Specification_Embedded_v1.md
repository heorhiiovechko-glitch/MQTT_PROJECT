# MQTT Data Structure Specification — Embedded Engineer Handover

**Project:** Chennai WindOps / Versatile SCADA  
**Version:** 1.0  
**Date:** June 2026  
**Audience:** Embedded / IoT firmware developer  
**Source:** Versatile 166ip Service (.NET TCP code) + client confirmed requirements  

---

## 1. Overview

Each turbine has a **fixed IMEI** (15-digit device modem ID). The device publishes telemetry to the MQTT broker **once per second**. Customer assignment, GPS coordinates, and turbine registration are handled **server-side in the admin panel** — do **not** send customer name or lat/lng from the device.

| Item | Value |
|------|-------|
| Turbine model types | **11** (Type 1 through Type 11) |
| Publish rate | **1 message per second** per device |
| Primary device key | **IMEI** |
| Secondary label | `ID_Number` (e.g. `V00001`) — display only |
| Payload format | **UTF-8 JSON** |
| Transport | **MQTT over TLS** |

---

## 2. Broker connection

| Setting | Value |
|---------|-------|
| Protocol | MQTT 3.1.1 or 5.0 |
| Port | **8883** (TLS) |
| Client ID | `{imei}` e.g. `865190017532907` |
| Username | `{imei}` or as provided at device registration |
| Password | Provided when IMEI is registered in admin panel |
| QoS (telemetry) | **1** (at least once) |
| QoS (events) | **1** |
| Keep alive | 60 seconds |
| Clean session | true |

**Server hostname and credentials** will be supplied separately at deployment.

---

## 3. MQTT topics

The device publishes using **IMEI only**. Customer is resolved server-side.

### 3.1 Telemetry (every 1 second)

```
windops/devices/{imei}/telemetry
```

Example:
```
windops/devices/865190017532907/telemetry
```

### 3.2 Events / alarms (on status change or fault)

```
windops/devices/{imei}/events
```

Publish **immediately** when status changes or an alarm/fault packet is sent (equivalent to legacy EType / error packet).

### 3.3 Do NOT publish to

- Topics containing customer name
- Wildcard subscribe from device (device is publisher only)

---

## 4. Telemetry JSON envelope

Every telemetry message must use this structure:

```json
{
  "schema_version": 1,
  "message_type": "telemetry",
  "model_type": 1,
  "project_version": "WTV",
  "device_id": "865190017532907",
  "turbine_id": "V00001",
  "timestamp": {
    "utc": "2026-06-26T18:43:08Z",
    "device_date": "06.01.2014",
    "device_time": "15:39:59"
  },
  "tags": {
    "Message_ID": "WTWMD",
    "GRPM": 1323.3,
    "RRPM": 22.8,
    "WindSpeed": 4.5,
    "Power": 154.2,
    "Status": "Run"
  }
}
```

### 4.1 Field rules

| Field | Required | Rule |
|-------|----------|------|
| `schema_version` | Yes | Always `1` for this spec |
| `message_type` | Yes | Always `"telemetry"` |
| `model_type` | Yes | Integer **1–11** (see Section 6) |
| `project_version` | Yes | Legacy code string: `WTV`, `WTN`, `WTD`, etc. |
| `device_id` | Yes | **IMEI** — 15 digits, string |
| `turbine_id` | Yes | `ID_Number` from device (e.g. `V00001`, `D00001`) |
| `timestamp.utc` | Yes | ISO-8601 UTC e.g. `2026-06-26T18:43:08Z` |
| `timestamp.device_date` | Optional | Device local date as currently sent |
| `timestamp.device_time` | Optional | Device local time as currently sent |
| `tags` | Yes | Object containing **all tags** for this model type |

### 4.2 Tag value rules

1. Send **JSON numbers** for numeric values — not strings with units  
   - Correct: `"WindSpeed": 4.5`  
   - Wrong: `"WindSpeed": "4.5m/s"`  
2. Send **strings** for status/text fields e.g. `"Status": "Run"`  
3. If a sensor is unavailable, send `null` — do not omit required tags  
4. Use **exact tag names** from Section 7 for the device's `model_type`  
5. Do **not** include customer name, GPS, or admin fields  

---

## 5. Event / alarm JSON envelope

Legacy system sends shorter **error/event packets** (EType) when status changes or faults occur. Publish these to the **events** topic.

```json
{
  "schema_version": 1,
  "message_type": "event",
  "model_type": 1,
  "project_version": "WTV",
  "device_id": "865190017532907",
  "turbine_id": "V00001",
  "timestamp": {
    "utc": "2026-06-26T15:39:59Z",
    "device_date": "06.01.2014",
    "device_time": "15:39:59"
  },
  "event": {
    "Message_ID": "WTWMD",
    "Status": "Grid Drop",
    "Date": "06.01.2014",
    "Time": "15:39:59",
    "Date_S": "",
    "Time_S": "",
    "Phone": ""
  }
}
```

| Field | Rule |
|-------|------|
| `message_type` | Always `"event"` |
| `event.Status` | Alarm or status text e.g. `Grid Drop`, `Fault`, `Run` |
| Publish trigger | On status change or fault — not every second |

**Event tag names** (all model types):

```
Message_ID, IMEI, Date_F, Time_F, Status, Date, Time, Date_S, Time_S, Project_Version
```

Optional: `Phone` (legacy field, send empty string if unused)

---

## 6. Model type identification

The server uses `model_type` + `project_version` to parse messages. These map from the legacy TCP `TypeIdentification` logic:

| model_type | project_version codes | Legacy CSV field count | Notes |
|------------|----------------------|------------------------|-------|
| **1** | `WTV` | 38–39 | Vestas-style WTV turbines |
| **2** | `WTN`, `WTP`, `WTC` | 31–32 | Type 2 variant M1 (31 tags) / M2 (32 tags, adds G6_Temp) |
| **3** | `WTM` | 57 | Includes Dummy1–Dummy11 |
| **4** | `WTN`, `WTP`, `WTC` | 34 | |
| **5** | `WTE` | 38 | Power meter / electrical focused |
| **6** | `WTV` | 55 | Extended WTV with monthly/trip counters |
| **7** | `WTD` | 67 | Line-to-line voltages, detailed energy |
| **8** | `WTD` | 64 | Similar to Type 7 |
| **9** | `WTD` | 78 | Extended WTD |
| **10** | `WTV` | 42–43 | |
| **11** | `WTS` | 88+ | Tag names prefixed with `tag_` |

**Firmware must set `model_type` correctly** for the turbine hardware. When in doubt, match the legacy `Format_Type` value from device registration.

---

## 7. Tag lists per model type

Tag names below are extracted from production `.NET` service code (`Vesratile.Common/TypeX.cs`). Include **all tags** for the device's model in every telemetry message inside the `tags` object.

### Type 1 — project_version: `WTV`

```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Ambient_Temp, nacel_temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Hydraulic_Temp, Date_S, Time_S
```

### Type 2 — project_version: `WTN` / `WTP` / `WTC`

**Variant M1 (31 data fields after header):**
```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S
```

**Variant M2 (adds G6_Temp):**
```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, WindSpeed, GRPM, RRPM, G1_Temp, G2_Temp, G3_Temp, G4_Temp, G5_Temp, G6_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Status, Date_S, Time_S
```

### Type 3 — project_version: `WTM`

```
Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Power, Reactive_Power, Time, Date, Hydraulic_Pressure, Nacelle_Position, Frequency, Power_Factor, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Thyristor_Temp, Main_Panel_Temp, Gen1_Temp, Gen2_Temp, Bearing_Temp, Gear_Temp, Ambient_Temp, Nacel_Temp, Temp9, Temp10, Production_Total, Total_Hours, PAT_Gen1, Gen1_Hours, PAT_Gen2, Gen2_Hours, Import_Kwh, Import_Kvarh, Yaw_CW_Counts, Yaw_CCW_Counts, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, CPCM, Status, Date_S, Time_S
```

### Type 4 — project_version: `WTN` / `WTP` / `WTC`

```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Power, Windspeed, GRPM, RRPM, Nacel_Temp, Gen1_Temp, Gen2_Temp, Gen_Bear1_Temp, Gen_Bear2_Temp, Gear_Oil_Temp, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, PAT_Gen1, PAT_Gen2, Import_Kwh, Gen1_Hours, Gen2_Hours, Date, Time, Yaw_Angle, Twist_Pulse, Status, Date_S, Time_S
```

### Type 5 — project_version: `WTE`

```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Neutral_Current, Resistive_Power_Fundamental_Harmonics, Resistive_Power_Fundamental, Reactive_Power, Apparent_Power, Frequency, R_Power_factor, Y_Power_factor, B_Power_factor, Average_Power_factor, Angle_V1, Angle_V2, Angle_V3, Average_Voltage, Import_Fundamental_Harmonic, Export_Fundamental_Harmonic, Import_Fundamental, Export_Fundamental, Reactive_Quadrat_1, Reactive_Quadrat_4, Reactive_Quadrat_2, Reactive_Quadrat_3, Apparent, Apparent_Import, Apparent_Export, Date_S, Time_S
```

### Type 6 — project_version: `WTV`

```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, WindSpeed, Pitch, Status_Old, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, PAM_Gen0, PAM_Gen1, PAM_Gen2, PATP_Gen0, PATP_Gen1, PATP_Gen2, Total_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Month_Total, Month_Line_Ok, Month_Turbine_Ok, Month_Run, Month_Gen1, Trip_Total, Trip_Line_Ok, Trip_Turbine_Ok, Trip_Run, Trip_Gen1, Status, Ambient_Temp, Nacel_Temp, Gear_Temp, Gen1_Temp, Control_Temp, Bearing_Temp, Hydraulic_Temp, Date_S, Time_S
```

### Type 7 — project_version: `WTD`

```
Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, RRPM, GRPM, Windspeed, Date, Time, Power, Reactive_Power, L_N_Voltage_R, L_N_Voltage_Y, L_N_Voltage_B, L_L_Voltage_RY, L_L_Voltage_YB, L_L_Voltage_BR, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Active_Total_Gen_Import, Active_Total_Gen_Export, Reactive_Total_Gen_Import, Reactive_Total_Gen_Export, Active_Gen1_Import, Active_Gen1_Export, Reactive_Gen1_Import, Reactive_Gen1_Export, Active_Gen2_Import, Active_Gen2_Export, Reactive_Gen2_Import, Reactive_Gen2_Export, G1_Connected_Counts, G2_Connected_Counts, Gen_Init_Date, Gen_Init_Time, Status, Control_Panel_Temp, Gear_Bearing1_Temp, Gear_Bearing2_Temp, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Gen_DE_Bearing_Temp, Gen_DE_NDE_Bearing_Temp, Nacelle_Temp, Main_Bearing_Temp, Transformer_Oil_Temp, Nacelle_Position, Cable_Twist, Tip_Pressure, Kwh_Positive, Kwh_Negative, Kvar_Positive, Kvar_Negative, Total_Hours, Operate_Hours, Grid_Failure_Hours, Stopped_Hours, Min3_Wind_Speed, Min3_Wind_Dir, Min3_Active_Power, Date_S, Time_S
```

### Type 8 — project_version: `WTD`

```
Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, RRPM, GRPM, Windspeed, Date, Time, Power, Reactive_Power, L_N_Voltage_R, L_N_Voltage_Y, L_N_Voltage_B, L_L_Voltage_RY, L_L_Voltage_YB, L_L_Voltage_BR, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, Active_Total_Gen_Import, Active_Total_Gen_Export, Reactive_Total_Gen_Import, Reactive_Total_Gen_Export, Active_Gen1_Import, Active_Gen2_Import, Active_Gen1_Export, Active_Gen2_Export, Reactive_Gen1_Import, Reactive_Gen2_Import, Reactive_Gen1_Export, Reactive_Gen2_Export, G1_Connected_Counts, G2_Connected_Counts, Gen_Init_Date, Gen_Init_Time, Status, Control_Panel_Temp, Gear_Bearing1_Temp, Gear_Bearing2_Temp, Gear_Box_Oil_Temp, Gen_Winding1_Temp, Gen_Winding2_Temp, Gen_DE_Bearing_Temp, Gen_DE_NDE_Bearing_Temp, Nacelle_Temp, Nacelle_Position, Cable_Twist, Kwh_Positive, Kwh_Negative, Kvar_Positive, Kvar_Negative, Total_Hours, Operate_Hours, Grid_Failure_Hours, Stopped_Hours, Min3_Wind_Speed, Min3_Wind_Dir, Min3_Active_Power, Date_S, Time_S
```

### Type 9 — project_version: `WTD`

```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Reactive_Power, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Frequency, Power_factor, P_Kwh, C_Kwh, P_Kvarh, C_Kvarh, Prev_P_Kwh, Prev_C_Kwh, Prev_P_Kvarh, Prev_C_Kvarh, G1_P_Kwh, G1_C_Kwh, G1_P_Kvarh, G1_C_Kvarh, G2_P_Kwh, G2_C_Kwh, G2_P_Kvarh, G2_C_Kvarh, Oil_Pressure, Oil_Min, Twist, Nacelle, Wind_Direction, Wind_Vane, G1_L1Temp, G1_L2Temp, G1_L3Temp, G2_L1Temp, Gear_OilSump, Hub_Bearing, Outdoor, G2_L2Temp, Gearbox_HSS, Capacit_Panel, G2L3, Fluid_Coupling, GBearing_DE, GBearing_NDE, Nacel, HSS_Outer, Internal_Main, Password_Level, Access_Rights, DataScan_Count, Status, Operate_Timer, Stopped_Timer, WP3000Ok_Timer, GridOk_Timer, Gen1_Hours, Gen2_Hours, Prev_Operate_Timer, Prev_Stopped_Timer, Prev_WP3000Ok_Timer, Prev_GridOk_Timer, Eventlog, OPC_ID, Date_S, Time_S
```

### Type 10 — project_version: `WTV`

```
Message_ID, IMEI, DATE_F, TIME_F, Project_Version, ID_Number, GRPM, RRPM, Windspeed, Pitch, Status, Date, Time, Power, Rphase_Volt, Yphase_Volt, Bphase_Volt, Rphase_Current, Yphase_Current, Bphase_Current, Power_factor, Frequency, PAT_Gen0, PAT_Gen1, PAT_Gen2, Production_Total, Total_Hours, Line_Hours, Line_Ok, Turbine_Ok, Run_Hours, Gen1_Hours, Gen2_Hours, Ambient_Temp, Gen1_Temp, Gear_Temp, Gen2_Temp, Hydraulic_Temp, Nacel_Temp, Control_Temp, Bearing_Temp, Date_S, Time_S
```

### Type 11 — project_version: `WTS`

```
Message_ID, IMEI, Date_F, Time_F, Project_Version, ID_Number, tag_grpm, tag_rrpm, tag_windspd, tag_pitch, tag_react, tag_date, tag_time, tag_power, tag_status, tag_warning, tag_prod_kwh, tag_cons_kwh, tag_prod_kvarh, tag_cons_kvarh, tag_yaw_dir, tag_yaw_angle, tag_r_vol, tag_y_vol, tag_b_vol, tag_r_curr, tag_y_curr, tag_b_curr, tag_freq, tag_pow_factor, tag_small_g_kwh, tag_big_g_kwh, tag_pow_10_mins, tag_wind_10_mins, tag_gw_temp, tag_gv_temp, tag_gu_temp, tag_thy_temp, tag_amb_temp, tag_gearbox_temp, tag_nacl_temp, tag_gearbox_hss_temp, tag_cap_pnl_temp, tag_small_gw_temp, tag_small_gv_temp, tag_small_gu_temp, tag_hub_bear_temp, tag_fluid_couple_temp, tag_gen_de_bear_temp, tag_gen_nde_bear_temp, tag_hss_otr_temp, tag_intrnl_temp, tag_gad_kwh, tag_gam_kwh, tag_gay_kwh, tag_total_hrs, tag_access_hrs, tag_work_hrs, tag_wtg_ok_hrs, tag_grid_ok_hrs, tag_mac_tdy_avblty, tag_mac_mth_avblty, tag_mac_yr_avblty, tag_grid_tdy_avblty, tag_grid_mth_avblty, tag_grid_yr_avblty, tag_capcty_tdy_avblty, tag_capcty_mth_avblty, tag_capcty_yr_avblty, Log_Val, Acc_Val, Dummy1, Dummy2, Dummy3, Dummy4, Dummy5, Dummy6, Dummy7, Dummy8, Dummy9, Dummy10, Dummy11, Dummy12, Dummy13, Dummy14, Dummy15, Dummy16, Date_S, Time_S
```

---

## 8. Example messages

### Type 1 telemetry example

```json
{
  "schema_version": 1,
  "message_type": "telemetry",
  "model_type": 1,
  "project_version": "WTV",
  "device_id": "865190017532907",
  "turbine_id": "V00001",
  "timestamp": {
    "utc": "2026-06-26T18:43:08Z",
    "device_date": "06.01.2014",
    "device_time": "15:39:59"
  },
  "tags": {
    "Message_ID": "WTWMD",
    "GRPM": 1323.3,
    "RRPM": 22.8,
    "WindSpeed": 4.5,
    "Pitch": 2.0,
    "Status": "Run",
    "Power": 154.2,
    "Rphase_Volt": 387,
    "Yphase_Volt": 386,
    "Bphase_Volt": 391,
    "Rphase_Current": 29,
    "Yphase_Current": 28,
    "Bphase_Current": 29,
    "Power_factor": 0.67,
    "Frequency": 49.83,
    "PAT_Gen0": -8563,
    "PAT_Gen1": 3574234,
    "PAT_Gen2": 3565670,
    "Ambient_Temp": 29,
    "nacel_temp": 33,
    "Gear_Temp": 51,
    "Gen1_Temp": 37,
    "Control_Temp": 35,
    "Bearing_Temp": 42,
    "Total_Hours": 80909,
    "Line_Ok": 1,
    "Turbine_Ok": 1,
    "Run_Hours": 45000,
    "Gen1_Hours": 42000,
    "Hydraulic_Temp": 38,
    "Date": "06-Jan-14",
    "Time": "15:10:37",
    "Date_S": "06.01.2014",
    "Time_S": "15:39:59"
  }
}
```

### Event / alarm example

```json
{
  "schema_version": 1,
  "message_type": "event",
  "model_type": 1,
  "project_version": "WTV",
  "device_id": "865190017532907",
  "turbine_id": "V00001",
  "timestamp": {
    "utc": "2026-06-26T15:39:59Z",
    "device_date": "06.01.2014",
    "device_time": "15:39:59"
  },
  "event": {
    "Message_ID": "WTWMD",
    "Status": "Grid Drop",
    "Date": "06.01.2014",
    "Time": "15:39:59",
    "Date_S": "",
    "Time_S": "",
    "Phone": ""
  }
}
```

---

## 9. Legacy TCP vs MQTT mapping

| Legacy TCP | MQTT |
|------------|------|
| `[$WTWMD,imei,...]` bracketed CSV | JSON `tags` object with named fields |
| Positional fields | Named tags — order does not matter |
| Port 8888 / 8881 | Port 8883 TLS |
| Customer in MySQL registry | Server-side only — not on device |
| EType / error packet | `/events` topic |
| `#` packet terminators | Not used in MQTT |

---

## 10. Server-side behaviour (for reference)

| Condition | Server action |
|-----------|---------------|
| IMEI **registered** in admin | Insert telemetry into PostgreSQL |
| IMEI **not registered** | **Reject DB insert** — write to temp log file only |
| IMEI **replaced** | Admin assigns new IMEI to same turbine — device uses new credentials |
| GPS location | Admin panel only — not from device |

---

## 11. Firmware checklist

- [ ] Connect to MQTT broker on port 8883 with TLS  
- [ ] Use IMEI as `device_id` and MQTT client ID  
- [ ] Publish to `windops/devices/{imei}/telemetry` every **1 second**  
- [ ] Set correct `model_type` (1–11) and `project_version`  
- [ ] Include **all tags** for that model type in `tags` object  
- [ ] Send numeric values as JSON numbers (no units in strings)  
- [ ] Publish status/alarm changes to `windops/devices/{imei}/events`  
- [ ] Do **not** send customer name or GPS  
- [ ] Reconnect automatically on disconnect  
- [ ] Use QoS 1  

---

## 12. Document history

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | June 2026 | Initial spec from Versatile 166ip Service code + client requirements. 11 model types confirmed. |

**Contact:** Versatile / Chennai WindOps project team  
