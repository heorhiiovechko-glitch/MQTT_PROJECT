# WindOps MQTT Data Structure Specification

**Document:** MQTT_Specification_Embedded_v1  
**Version:** 1.0  
**Date:** 2026-06-27  
**Audience:** Embedded / firmware engineers  
**Source:** Versatile 166ip Service (.NET TCP parser) - all 11 turbine model types  

---

## 1. Purpose

This document defines how wind-turbine IoT devices publish telemetry and alarm data to the WindOps server over **MQTT**. It replaces the legacy TCP comma-separated protocol (ports 8888/8881) with JSON over MQTT.

Each device is identified by its **IMEI** (15-digit SIM module ID). The server maps IMEI to customer to turbine. **Do not send customer name or GPS from the device** (GPS is configured in the admin panel).

---

## 2. Connection settings

| Parameter | Value |
|-----------|-------|
| Broker | EMQX (provided at deployment) |
| Port (TLS) | **8883** |
| Protocol | MQTT v3.1.1 or v5 |
| Transport | **TLS 1.2+** (required) |
| Authentication | Username + password (issued per device when registered in admin) |
| Client ID | `windops-{imei}` (recommended) |
| Keep-alive | 60 seconds |
| Clean session | true |

Credentials are created in the admin panel when an IMEI is registered. If the IMEI is replaced, a new password is issued for the new module.

---

## 3. Topics

| Message | Topic | Direction | QoS | Retain |
|---------|-------|-----------|-----|--------|
| Telemetry (1 Hz) | `windops/devices/{imei}/telemetry` | Device to Server | 1 | false |
| Alarm / event | `windops/devices/{imei}/alarm` | Device to Server | 1 | false |

**Example IMEI** `860123456789012`:
- Telemetry: `windops/devices/860123456789012/telemetry`
- Alarm: `windops/devices/860123456789012/alarm`

## 4. Common header

| Legacy | JSON | Required |
|--------|------|----------|
| Message_ID | message_id | Yes |
| IMEI | device_id | Yes |
| Date_F | date_f | Yes (YYYY-MM-DD) |
| Time_F | time_f | Yes (HH:MM:SS) |
| Project_Version | project_version | Yes |
| - | model_type | Yes (1-11) |
| ID_Number | id_number | No |

Unregistered IMEI: rejected, temp log only.

## 5. Alarms (EType)

Separate topic /alarm. project_version: 00002=ER2, 00003=ER3.

```json
{"message_id":"WTV860...","device_id":"860123456789012","model_type":1,"project_version":"00002","date_f":"2026-06-27","time_f":"10:31:05","status":"FAULT:OVERSPEED","date_s":"2026-06-27","time_s":"10:31:05","phone":""}
```

## 6. Tag lists by model type

### 6.1 Type 1 - WTV (39 tags)

Legacy prefix: `WTV`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 8 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 9 | `WindSpeed` | `wind_speed` | Telemetry tag | string/number | - |
| 10 | `Pitch` | `pitch` | Telemetry tag | string/number | - |
| 11 | `Status` | `status` | Telemetry tag | string/number | - |
| 12 | `Date` | `date` | Telemetry tag | string/number | - |
| 13 | `Time` | `time` | Telemetry tag | string/number | - |
| 14 | `Power` | `power` | Telemetry tag | string/number | - |
| 15 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 16 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 17 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 18 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 19 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 20 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 21 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 22 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 23 | `PAT_Gen0` | `pat_gen0` | Telemetry tag | string/number | - |
| 24 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 25 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 26 | `Ambient_Temp` | `ambient_temp` | Telemetry tag | string/number | - |
| 27 | `nacel_temp` | `nacel_temp` | Telemetry tag | string/number | - |
| 28 | `Gear_Temp` | `gear_temp` | Telemetry tag | string/number | - |
| 29 | `Gen1_Temp` | `gen1_temp` | Telemetry tag | string/number | - |
| 30 | `Control_Temp` | `control_temp` | Telemetry tag | string/number | - |
| 31 | `Bearing_Temp` | `bearing_temp` | Telemetry tag | string/number | - |
| 32 | `Total_Hours` | `total_hours` | Telemetry tag | string/number | - |
| 33 | `Line_Ok` | `line_ok` | Telemetry tag | string/number | - |
| 34 | `Turbine_Ok` | `turbine_ok` | Telemetry tag | string/number | - |
| 35 | `Run_Hours` | `run_hours` | Telemetry tag | string/number | - |
| 36 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 37 | `Hydraulic_Temp` | `hydraulic_temp` | Telemetry tag | string/number | - |
| 38 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 39 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.2 Type 2 - WTN/WTP/WTC Variant M1 (32 tags)

Legacy prefix: `WTN/WTP/WTC` | Variant: `M1` - set `model_variant` in JSON

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `Power` | `power` | Telemetry tag | string/number | - |
| 8 | `WindSpeed` | `wind_speed` | Telemetry tag | string/number | - |
| 9 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 10 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 11 | `G1_Temp` | `g1_temp` | Telemetry tag | string/number | - |
| 12 | `G2_Temp` | `g2_temp` | Telemetry tag | string/number | - |
| 13 | `G3_Temp` | `g3_temp` | Telemetry tag | string/number | - |
| 14 | `G4_Temp` | `g4_temp` | Telemetry tag | string/number | - |
| 15 | `G5_Temp` | `g5_temp` | Telemetry tag | string/number | - |
| 16 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 17 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 18 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 19 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 20 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 21 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 22 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 23 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 24 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 25 | `Import_Kwh` | `import_kwh` | Telemetry tag | string/number | - |
| 26 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 27 | `Gen2_Hours` | `gen2_hours` | Telemetry tag | string/number | - |
| 28 | `Date` | `date` | Telemetry tag | string/number | - |
| 29 | `Time` | `time` | Telemetry tag | string/number | - |
| 30 | `Status` | `status` | Telemetry tag | string/number | - |
| 31 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 32 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.3 Type 2 - WTN/WTP/WTC Variant M2 (33 tags)

Legacy prefix: `WTN/WTP/WTC` | Variant: `M2` - set `model_variant` in JSON

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `Power` | `power` | Telemetry tag | string/number | - |
| 8 | `WindSpeed` | `wind_speed` | Telemetry tag | string/number | - |
| 9 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 10 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 11 | `G1_Temp` | `g1_temp` | Telemetry tag | string/number | - |
| 12 | `G2_Temp` | `g2_temp` | Telemetry tag | string/number | - |
| 13 | `G3_Temp` | `g3_temp` | Telemetry tag | string/number | - |
| 14 | `G4_Temp` | `g4_temp` | Telemetry tag | string/number | - |
| 15 | `G5_Temp` | `g5_temp` | Telemetry tag | string/number | - |
| 16 | `G6_Temp` | `g6_temp` | Telemetry tag | string/number | - |
| 17 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 18 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 19 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 20 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 21 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 22 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 23 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 24 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 25 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 26 | `Import_Kwh` | `import_kwh` | Telemetry tag | string/number | - |
| 27 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 28 | `Gen2_Hours` | `gen2_hours` | Telemetry tag | string/number | - |
| 29 | `Date` | `date` | Telemetry tag | string/number | - |
| 30 | `Time` | `time` | Telemetry tag | string/number | - |
| 31 | `Status` | `status` | Telemetry tag | string/number | - |
| 32 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 33 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.4 Type 3 - WTM (58 tags)

Legacy prefix: `WTM`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `DATE_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `TIME_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 8 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 9 | `Windspeed` | `windspeed` | Telemetry tag | string/number | - |
| 10 | `Power` | `power` | Telemetry tag | string/number | - |
| 11 | `Reactive_Power` | `reactive_power` | Telemetry tag | string/number | - |
| 12 | `Time` | `time` | Telemetry tag | string/number | - |
| 13 | `Date` | `date` | Telemetry tag | string/number | - |
| 14 | `Hydraulic_Pressure` | `hydraulic_pressure` | Telemetry tag | string/number | - |
| 15 | `Nacelle_Position` | `nacelle_position` | Telemetry tag | string/number | - |
| 16 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 17 | `Power_Factor` | `power_factor` | Telemetry tag | string/number | - |
| 18 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 19 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 20 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 21 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 22 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 23 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 24 | `Thyristor_Temp` | `thyristor_temp` | Telemetry tag | string/number | - |
| 25 | `Main_Panel_Temp` | `main_panel_temp` | Telemetry tag | string/number | - |
| 26 | `Gen1_Temp` | `gen1_temp` | Telemetry tag | string/number | - |
| 27 | `Gen2_Temp` | `gen2_temp` | Telemetry tag | string/number | - |
| 28 | `Bearing_Temp` | `bearing_temp` | Telemetry tag | string/number | - |
| 29 | `Gear_Temp` | `gear_temp` | Telemetry tag | string/number | - |
| 30 | `Ambient_Temp` | `ambient_temp` | Telemetry tag | string/number | - |
| 31 | `Nacel_Temp` | `nacel_temp` | Telemetry tag | string/number | - |
| 32 | `Temp9` | `temp9` | Telemetry tag | string/number | - |
| 33 | `Temp10` | `temp10` | Telemetry tag | string/number | - |
| 34 | `Production_Total` | `production_total` | Telemetry tag | string/number | - |
| 35 | `Total_Hours` | `total_hours` | Telemetry tag | string/number | - |
| 36 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 37 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 38 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 39 | `Gen2_Hours` | `gen2_hours` | Telemetry tag | string/number | - |
| 40 | `Import_Kwh` | `import_kwh` | Telemetry tag | string/number | - |
| 41 | `Import_Kvarh` | `import_kvarh` | Telemetry tag | string/number | - |
| 42 | `Yaw_CW_Counts` | `yaw_cw_counts` | Telemetry tag | string/number | - |
| 43 | `Yaw_CCW_Counts` | `yaw_ccw_counts` | Telemetry tag | string/number | - |
| 44 | `Dummy1` | `dummy1` | Telemetry tag | string/number | - |
| 45 | `Dummy2` | `dummy2` | Telemetry tag | string/number | - |
| 46 | `Dummy3` | `dummy3` | Telemetry tag | string/number | - |
| 47 | `Dummy4` | `dummy4` | Telemetry tag | string/number | - |
| 48 | `Dummy5` | `dummy5` | Telemetry tag | string/number | - |
| 49 | `Dummy6` | `dummy6` | Telemetry tag | string/number | - |
| 50 | `Dummy7` | `dummy7` | Telemetry tag | string/number | - |
| 51 | `Dummy8` | `dummy8` | Telemetry tag | string/number | - |
| 52 | `Dummy9` | `dummy9` | Telemetry tag | string/number | - |
| 53 | `Dummy10` | `dummy10` | Telemetry tag | string/number | - |
| 54 | `Dummy11` | `dummy11` | Telemetry tag | string/number | - |
| 55 | `CPCM` | `cpcm` | Telemetry tag | string/number | - |
| 56 | `Status` | `status` | Telemetry tag | string/number | - |
| 57 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 58 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.5 Type 4 - WTN/WTP/WTC (35 tags)

Legacy prefix: `WTN/WTP/WTC`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `Power` | `power` | Telemetry tag | string/number | - |
| 8 | `Windspeed` | `windspeed` | Telemetry tag | string/number | - |
| 9 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 10 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 11 | `Nacel_Temp` | `nacel_temp` | Telemetry tag | string/number | - |
| 12 | `Gen1_Temp` | `gen1_temp` | Telemetry tag | string/number | - |
| 13 | `Gen2_Temp` | `gen2_temp` | Telemetry tag | string/number | - |
| 14 | `Gen_Bear1_Temp` | `gen_bear1_temp` | Telemetry tag | string/number | - |
| 15 | `Gen_Bear2_Temp` | `gen_bear2_temp` | Telemetry tag | string/number | - |
| 16 | `Gear_Oil_Temp` | `gear_oil_temp` | Telemetry tag | string/number | - |
| 17 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 18 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 19 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 20 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 21 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 22 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 23 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 24 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 25 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 26 | `Import_Kwh` | `import_kwh` | Telemetry tag | string/number | - |
| 27 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 28 | `Gen2_Hours` | `gen2_hours` | Telemetry tag | string/number | - |
| 29 | `Date` | `date` | Telemetry tag | string/number | - |
| 30 | `Time` | `time` | Telemetry tag | string/number | - |
| 31 | `Yaw_Angle` | `yaw_angle` | Telemetry tag | string/number | - |
| 32 | `Twist_Pulse` | `twist_pulse` | Telemetry tag | string/number | - |
| 33 | `Status` | `status` | Telemetry tag | string/number | - |
| 34 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 35 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.6 Type 5 - WTE (39 tags)

Legacy prefix: `WTE`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 8 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 9 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 10 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 11 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 12 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 13 | `Neutral_Current` | `neutral_current` | Telemetry tag | string/number | - |
| 14 | `Resistive_Power_Fundamental_Harmonics` | `resistive_power_fundamental_harmonics` | Telemetry tag | string/number | - |
| 15 | `Resistive_Power_Fundamental` | `resistive_power_fundamental` | Telemetry tag | string/number | - |
| 16 | `Reactive_Power` | `reactive_power` | Telemetry tag | string/number | - |
| 17 | `Apparent_Power` | `apparent_power` | Telemetry tag | string/number | - |
| 18 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 19 | `R_Power_factor` | `r_power_factor` | Telemetry tag | string/number | - |
| 20 | `Y_Power_factor` | `y_power_factor` | Telemetry tag | string/number | - |
| 21 | `B_Power_factor` | `b_power_factor` | Telemetry tag | string/number | - |
| 22 | `Average_Power_factor` | `average_power_factor` | Telemetry tag | string/number | - |
| 23 | `Angle_V1` | `angle_v1` | Telemetry tag | string/number | - |
| 24 | `Angle_V2` | `angle_v2` | Telemetry tag | string/number | - |
| 25 | `Angle_V3` | `angle_v3` | Telemetry tag | string/number | - |
| 26 | `Average_Voltage` | `average_voltage` | Telemetry tag | string/number | - |
| 27 | `Import_Fundamental_Harmonic` | `import_fundamental_harmonic` | Telemetry tag | string/number | - |
| 28 | `Export_Fundamental_Harmonic` | `export_fundamental_harmonic` | Telemetry tag | string/number | - |
| 29 | `Import_Fundamental` | `import_fundamental` | Telemetry tag | string/number | - |
| 30 | `Export_Fundamental` | `export_fundamental` | Telemetry tag | string/number | - |
| 31 | `Reactive_Quadrat_1` | `reactive_quadrat_1` | Telemetry tag | string/number | - |
| 32 | `Reactive_Quadrat_4` | `reactive_quadrat_4` | Telemetry tag | string/number | - |
| 33 | `Reactive_Quadrat_2` | `reactive_quadrat_2` | Telemetry tag | string/number | - |
| 34 | `Reactive_Quadrat_3` | `reactive_quadrat_3` | Telemetry tag | string/number | - |
| 35 | `Apparent` | `apparent` | Telemetry tag | string/number | - |
| 36 | `Apparent_Import` | `apparent_import` | Telemetry tag | string/number | - |
| 37 | `Apparent_Export` | `apparent_export` | Telemetry tag | string/number | - |
| 38 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 39 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.7 Type 6 - WTV (56 tags)

Legacy prefix: `WTV`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 8 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 9 | `WindSpeed` | `wind_speed` | Telemetry tag | string/number | - |
| 10 | `Pitch` | `pitch` | Telemetry tag | string/number | - |
| 11 | `Status_Old` | `status_old` | Telemetry tag | string/number | - |
| 12 | `Date` | `date` | Telemetry tag | string/number | - |
| 13 | `Time` | `time` | Telemetry tag | string/number | - |
| 14 | `Power` | `power` | Telemetry tag | string/number | - |
| 15 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 16 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 17 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 18 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 19 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 20 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 21 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 22 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 23 | `PAT_Gen0` | `pat_gen0` | Telemetry tag | string/number | - |
| 24 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 25 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 26 | `PAM_Gen0` | `pam_gen0` | Telemetry tag | string/number | - |
| 27 | `PAM_Gen1` | `pam_gen1` | Telemetry tag | string/number | - |
| 28 | `PAM_Gen2` | `pam_gen2` | Telemetry tag | string/number | - |
| 29 | `PATP_Gen0` | `patp_gen0` | Telemetry tag | string/number | - |
| 30 | `PATP_Gen1` | `patp_gen1` | Telemetry tag | string/number | - |
| 31 | `PATP_Gen2` | `patp_gen2` | Telemetry tag | string/number | - |
| 32 | `Total_Hours` | `total_hours` | Telemetry tag | string/number | - |
| 33 | `Line_Ok` | `line_ok` | Telemetry tag | string/number | - |
| 34 | `Turbine_Ok` | `turbine_ok` | Telemetry tag | string/number | - |
| 35 | `Run_Hours` | `run_hours` | Telemetry tag | string/number | - |
| 36 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 37 | `Month_Total` | `month_total` | Telemetry tag | string/number | - |
| 38 | `Month_Line_Ok` | `month_line_ok` | Telemetry tag | string/number | - |
| 39 | `Month_Turbine_Ok` | `month_turbine_ok` | Telemetry tag | string/number | - |
| 40 | `Month_Run` | `month_run` | Telemetry tag | string/number | - |
| 41 | `Month_Gen1` | `month_gen1` | Telemetry tag | string/number | - |
| 42 | `Trip_Total` | `trip_total` | Telemetry tag | string/number | - |
| 43 | `Trip_Line_Ok` | `trip_line_ok` | Telemetry tag | string/number | - |
| 44 | `Trip_Turbine_Ok` | `trip_turbine_ok` | Telemetry tag | string/number | - |
| 45 | `Trip_Run` | `trip_run` | Telemetry tag | string/number | - |
| 46 | `Trip_Gen1` | `trip_gen1` | Telemetry tag | string/number | - |
| 47 | `Status` | `status` | Telemetry tag | string/number | - |
| 48 | `Ambient_Temp` | `ambient_temp` | Telemetry tag | string/number | - |
| 49 | `Nacel_Temp` | `nacel_temp` | Telemetry tag | string/number | - |
| 50 | `Gear_Temp` | `gear_temp` | Telemetry tag | string/number | - |
| 51 | `Gen1_Temp` | `gen1_temp` | Telemetry tag | string/number | - |
| 52 | `Control_Temp` | `control_temp` | Telemetry tag | string/number | - |
| 53 | `Bearing_Temp` | `bearing_temp` | Telemetry tag | string/number | - |
| 54 | `Hydraulic_Temp` | `hydraulic_temp` | Telemetry tag | string/number | - |
| 55 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 56 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.8 Type 7 - WTD (68 tags)

Legacy prefix: `WTD`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `DATE_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `TIME_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 8 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 9 | `Windspeed` | `windspeed` | Telemetry tag | string/number | - |
| 10 | `Date` | `date` | Telemetry tag | string/number | - |
| 11 | `Time` | `time` | Telemetry tag | string/number | - |
| 12 | `Power` | `power` | Telemetry tag | string/number | - |
| 13 | `Reactive_Power` | `reactive_power` | Telemetry tag | string/number | - |
| 14 | `L_N_Voltage_R` | `l_n_voltage_r` | Telemetry tag | string/number | - |
| 15 | `L_N_Voltage_Y` | `l_n_voltage_y` | Telemetry tag | string/number | - |
| 16 | `L_N_Voltage_B` | `l_n_voltage_b` | Telemetry tag | string/number | - |
| 17 | `L_L_Voltage_RY` | `l_l_voltage_ry` | Telemetry tag | string/number | - |
| 18 | `L_L_Voltage_YB` | `l_l_voltage_yb` | Telemetry tag | string/number | - |
| 19 | `L_L_Voltage_BR` | `l_l_voltage_br` | Telemetry tag | string/number | - |
| 20 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 21 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 22 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 23 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 24 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 25 | `Active_Total_Gen_Import` | `active_total_gen_import` | Telemetry tag | string/number | - |
| 26 | `Active_Total_Gen_Export` | `active_total_gen_export` | Telemetry tag | string/number | - |
| 27 | `Reactive_Total_Gen_Import` | `reactive_total_gen_import` | Telemetry tag | string/number | - |
| 28 | `Reactive_Total_Gen_Export` | `reactive_total_gen_export` | Telemetry tag | string/number | - |
| 29 | `Active_Gen1_Import` | `active_gen1_import` | Telemetry tag | string/number | - |
| 30 | `Active_Gen1_Export` | `active_gen1_export` | Telemetry tag | string/number | - |
| 31 | `Reactive_Gen1_Import` | `reactive_gen1_import` | Telemetry tag | string/number | - |
| 32 | `Reactive_Gen1_Export` | `reactive_gen1_export` | Telemetry tag | string/number | - |
| 33 | `Active_Gen2_Import` | `active_gen2_import` | Telemetry tag | string/number | - |
| 34 | `Active_Gen2_Export` | `active_gen2_export` | Telemetry tag | string/number | - |
| 35 | `Reactive_Gen2_Import` | `reactive_gen2_import` | Telemetry tag | string/number | - |
| 36 | `Reactive_Gen2_Export` | `reactive_gen2_export` | Telemetry tag | string/number | - |
| 37 | `G1_Connected_Counts` | `g1_connected_counts` | Telemetry tag | string/number | - |
| 38 | `G2_Connected_Counts` | `g2_connected_counts` | Telemetry tag | string/number | - |
| 39 | `Gen_Init_Date` | `gen_init_date` | Telemetry tag | string/number | - |
| 40 | `Gen_Init_Time` | `gen_init_time` | Telemetry tag | string/number | - |
| 41 | `Status` | `status` | Telemetry tag | string/number | - |
| 42 | `Control_Panel_Temp` | `control_panel_temp` | Telemetry tag | string/number | - |
| 43 | `Gear_Bearing1_Temp` | `gear_bearing1_temp` | Telemetry tag | string/number | - |
| 44 | `Gear_Bearing2_Temp` | `gear_bearing2_temp` | Telemetry tag | string/number | - |
| 45 | `Gear_Box_Oil_Temp` | `gear_box_oil_temp` | Telemetry tag | string/number | - |
| 46 | `Gen_Winding1_Temp` | `gen_winding1_temp` | Telemetry tag | string/number | - |
| 47 | `Gen_Winding2_Temp` | `gen_winding2_temp` | Telemetry tag | string/number | - |
| 48 | `Gen_DE_Bearing_Temp` | `gen_de_bearing_temp` | Telemetry tag | string/number | - |
| 49 | `Gen_DE_NDE_Bearing_Temp` | `gen_de_nde_bearing_temp` | Telemetry tag | string/number | - |
| 50 | `Nacelle_Temp` | `nacelle_temp` | Telemetry tag | string/number | - |
| 51 | `Main_Bearing_Temp` | `main_bearing_temp` | Telemetry tag | string/number | - |
| 52 | `Transformer_Oil_Temp` | `transformer_oil_temp` | Telemetry tag | string/number | - |
| 53 | `Nacelle_Position` | `nacelle_position` | Telemetry tag | string/number | - |
| 54 | `Cable_Twist` | `cable_twist` | Telemetry tag | string/number | - |
| 55 | `Tip_Pressure` | `tip_pressure` | Telemetry tag | string/number | - |
| 56 | `Kwh_Positive` | `kwh_positive` | Telemetry tag | string/number | - |
| 57 | `Kwh_Negative` | `kwh_negative` | Telemetry tag | string/number | - |
| 58 | `Kvar_Positive` | `kvar_positive` | Telemetry tag | string/number | - |
| 59 | `Kvar_Negative` | `kvar_negative` | Telemetry tag | string/number | - |
| 60 | `Total_Hours` | `total_hours` | Telemetry tag | string/number | - |
| 61 | `Operate_Hours` | `operate_hours` | Telemetry tag | string/number | - |
| 62 | `Grid_Failure_Hours` | `grid_failure_hours` | Telemetry tag | string/number | - |
| 63 | `Stopped_Hours` | `stopped_hours` | Telemetry tag | string/number | - |
| 64 | `Min3_Wind_Speed` | `min3_wind_speed` | Telemetry tag | string/number | - |
| 65 | `Min3_Wind_Dir` | `min3_wind_dir` | Telemetry tag | string/number | - |
| 66 | `Min3_Active_Power` | `min3_active_power` | Telemetry tag | string/number | - |
| 67 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 68 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.9 Type 8 - WTD (65 tags)

Legacy prefix: `WTD`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `DATE_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `TIME_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 8 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 9 | `Windspeed` | `windspeed` | Telemetry tag | string/number | - |
| 10 | `Date` | `date` | Telemetry tag | string/number | - |
| 11 | `Time` | `time` | Telemetry tag | string/number | - |
| 12 | `Power` | `power` | Telemetry tag | string/number | - |
| 13 | `Reactive_Power` | `reactive_power` | Telemetry tag | string/number | - |
| 14 | `L_N_Voltage_R` | `l_n_voltage_r` | Telemetry tag | string/number | - |
| 15 | `L_N_Voltage_Y` | `l_n_voltage_y` | Telemetry tag | string/number | - |
| 16 | `L_N_Voltage_B` | `l_n_voltage_b` | Telemetry tag | string/number | - |
| 17 | `L_L_Voltage_RY` | `l_l_voltage_ry` | Telemetry tag | string/number | - |
| 18 | `L_L_Voltage_YB` | `l_l_voltage_yb` | Telemetry tag | string/number | - |
| 19 | `L_L_Voltage_BR` | `l_l_voltage_br` | Telemetry tag | string/number | - |
| 20 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 21 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 22 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 23 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 24 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 25 | `Active_Total_Gen_Import` | `active_total_gen_import` | Telemetry tag | string/number | - |
| 26 | `Active_Total_Gen_Export` | `active_total_gen_export` | Telemetry tag | string/number | - |
| 27 | `Reactive_Total_Gen_Import` | `reactive_total_gen_import` | Telemetry tag | string/number | - |
| 28 | `Reactive_Total_Gen_Export` | `reactive_total_gen_export` | Telemetry tag | string/number | - |
| 29 | `Active_Gen1_Import` | `active_gen1_import` | Telemetry tag | string/number | - |
| 30 | `Active_Gen2_Import` | `active_gen2_import` | Telemetry tag | string/number | - |
| 31 | `Active_Gen1_Export` | `active_gen1_export` | Telemetry tag | string/number | - |
| 32 | `Active_Gen2_Export` | `active_gen2_export` | Telemetry tag | string/number | - |
| 33 | `Reactive_Gen1_Import` | `reactive_gen1_import` | Telemetry tag | string/number | - |
| 34 | `Reactive_Gen2_Import` | `reactive_gen2_import` | Telemetry tag | string/number | - |
| 35 | `Reactive_Gen1_Export` | `reactive_gen1_export` | Telemetry tag | string/number | - |
| 36 | `Reactive_Gen2_Export` | `reactive_gen2_export` | Telemetry tag | string/number | - |
| 37 | `G1_Connected_Counts` | `g1_connected_counts` | Telemetry tag | string/number | - |
| 38 | `G2_Connected_Counts` | `g2_connected_counts` | Telemetry tag | string/number | - |
| 39 | `Gen_Init_Date` | `gen_init_date` | Telemetry tag | string/number | - |
| 40 | `Gen_Init_Time` | `gen_init_time` | Telemetry tag | string/number | - |
| 41 | `Status` | `status` | Telemetry tag | string/number | - |
| 42 | `Control_Panel_Temp` | `control_panel_temp` | Telemetry tag | string/number | - |
| 43 | `Gear_Bearing1_Temp` | `gear_bearing1_temp` | Telemetry tag | string/number | - |
| 44 | `Gear_Bearing2_Temp` | `gear_bearing2_temp` | Telemetry tag | string/number | - |
| 45 | `Gear_Box_Oil_Temp` | `gear_box_oil_temp` | Telemetry tag | string/number | - |
| 46 | `Gen_Winding1_Temp` | `gen_winding1_temp` | Telemetry tag | string/number | - |
| 47 | `Gen_Winding2_Temp` | `gen_winding2_temp` | Telemetry tag | string/number | - |
| 48 | `Gen_DE_Bearing_Temp` | `gen_de_bearing_temp` | Telemetry tag | string/number | - |
| 49 | `Gen_DE_NDE_Bearing_Temp` | `gen_de_nde_bearing_temp` | Telemetry tag | string/number | - |
| 50 | `Nacelle_Temp` | `nacelle_temp` | Telemetry tag | string/number | - |
| 51 | `Nacelle_Position` | `nacelle_position` | Telemetry tag | string/number | - |
| 52 | `Cable_Twist` | `cable_twist` | Telemetry tag | string/number | - |
| 53 | `Kwh_Positive` | `kwh_positive` | Telemetry tag | string/number | - |
| 54 | `Kwh_Negative` | `kwh_negative` | Telemetry tag | string/number | - |
| 55 | `Kvar_Positive` | `kvar_positive` | Telemetry tag | string/number | - |
| 56 | `Kvar_Negative` | `kvar_negative` | Telemetry tag | string/number | - |
| 57 | `Total_Hours` | `total_hours` | Telemetry tag | string/number | - |
| 58 | `Operate_Hours` | `operate_hours` | Telemetry tag | string/number | - |
| 59 | `Grid_Failure_Hours` | `grid_failure_hours` | Telemetry tag | string/number | - |
| 60 | `Stopped_Hours` | `stopped_hours` | Telemetry tag | string/number | - |
| 61 | `Min3_Wind_Speed` | `min3_wind_speed` | Telemetry tag | string/number | - |
| 62 | `Min3_Wind_Dir` | `min3_wind_dir` | Telemetry tag | string/number | - |
| 63 | `Min3_Active_Power` | `min3_active_power` | Telemetry tag | string/number | - |
| 64 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 65 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.10 Type 9 - WTD (WP3000) (79 tags)

Legacy prefix: `WTD`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 8 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 9 | `Windspeed` | `windspeed` | Telemetry tag | string/number | - |
| 10 | `Pitch` | `pitch` | Telemetry tag | string/number | - |
| 11 | `Reactive_Power` | `reactive_power` | Telemetry tag | string/number | - |
| 12 | `Date` | `date` | Telemetry tag | string/number | - |
| 13 | `Time` | `time` | Telemetry tag | string/number | - |
| 14 | `Power` | `power` | Telemetry tag | string/number | - |
| 15 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 16 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 17 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 18 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 19 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 20 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 21 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 22 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 23 | `P_Kwh` | `p_kwh` | Telemetry tag | string/number | - |
| 24 | `C_Kwh` | `c_kwh` | Telemetry tag | string/number | - |
| 25 | `P_Kvarh` | `p_kvarh` | Telemetry tag | string/number | - |
| 26 | `C_Kvarh` | `c_kvarh` | Telemetry tag | string/number | - |
| 27 | `Prev_P_Kwh` | `prev_p_kwh` | Telemetry tag | string/number | - |
| 28 | `Prev_C_Kwh` | `prev_c_kwh` | Telemetry tag | string/number | - |
| 29 | `Prev_P_Kvarh` | `prev_p_kvarh` | Telemetry tag | string/number | - |
| 30 | `Prev_C_Kvarh` | `prev_c_kvarh` | Telemetry tag | string/number | - |
| 31 | `G1_P_Kwh` | `g1_p_kwh` | Telemetry tag | string/number | - |
| 32 | `G1_C_Kwh` | `g1_c_kwh` | Telemetry tag | string/number | - |
| 33 | `G1_P_Kvarh` | `g1_p_kvarh` | Telemetry tag | string/number | - |
| 34 | `G1_C_Kvarh` | `g1_c_kvarh` | Telemetry tag | string/number | - |
| 35 | `G2_P_Kwh` | `g2_p_kwh` | Telemetry tag | string/number | - |
| 36 | `G2_C_Kwh` | `g2_c_kwh` | Telemetry tag | string/number | - |
| 37 | `G2_P_Kvarh` | `g2_p_kvarh` | Telemetry tag | string/number | - |
| 38 | `G2_C_Kvarh` | `g2_c_kvarh` | Telemetry tag | string/number | - |
| 39 | `Oil_Pressure` | `oil_pressure` | Telemetry tag | string/number | - |
| 40 | `Oil_Min` | `oil_min` | Telemetry tag | string/number | - |
| 41 | `Twist` | `twist` | Telemetry tag | string/number | - |
| 42 | `Nacelle` | `nacelle` | Telemetry tag | string/number | - |
| 43 | `Wind_Direction` | `wind_direction` | Telemetry tag | string/number | - |
| 44 | `Wind_Vane` | `wind_vane` | Telemetry tag | string/number | - |
| 45 | `G1_L1Temp` | `g1_l1_temp` | Telemetry tag | string/number | - |
| 46 | `G1_L2Temp` | `g1_l2_temp` | Telemetry tag | string/number | - |
| 47 | `G1_L3Temp` | `g1_l3_temp` | Telemetry tag | string/number | - |
| 48 | `G2_L1Temp` | `g2_l1_temp` | Telemetry tag | string/number | - |
| 49 | `Gear_OilSump` | `gear_oil_sump` | Telemetry tag | string/number | - |
| 50 | `Hub_Bearing` | `hub_bearing` | Telemetry tag | string/number | - |
| 51 | `Outdoor` | `outdoor` | Telemetry tag | string/number | - |
| 52 | `G2_L2Temp` | `g2_l2_temp` | Telemetry tag | string/number | - |
| 53 | `Gearbox_HSS` | `gearbox_hss` | Telemetry tag | string/number | - |
| 54 | `Capacit_Panel` | `capacit_panel` | Telemetry tag | string/number | - |
| 55 | `G2L3` | `g2_l3` | Telemetry tag | string/number | - |
| 56 | `Fluid_Coupling` | `fluid_coupling` | Telemetry tag | string/number | - |
| 57 | `GBearing_DE` | `gbearing_de` | Telemetry tag | string/number | - |
| 58 | `GBearing_NDE` | `gbearing_nde` | Telemetry tag | string/number | - |
| 59 | `Nacel` | `nacel` | Telemetry tag | string/number | - |
| 60 | `HSS_Outer` | `hss_outer` | Telemetry tag | string/number | - |
| 61 | `Internal_Main` | `internal_main` | Telemetry tag | string/number | - |
| 62 | `Password_Level` | `password_level` | Telemetry tag | string/number | - |
| 63 | `Access_Rights` | `access_rights` | Telemetry tag | string/number | - |
| 64 | `DataScan_Count` | `data_scan_count` | Telemetry tag | string/number | - |
| 65 | `Status` | `status` | Telemetry tag | string/number | - |
| 66 | `Operate_Timer` | `operate_timer` | Telemetry tag | string/number | - |
| 67 | `Stopped_Timer` | `stopped_timer` | Telemetry tag | string/number | - |
| 68 | `WP3000Ok_Timer` | `wp3000_ok_timer` | Telemetry tag | string/number | - |
| 69 | `GridOk_Timer` | `grid_ok_timer` | Telemetry tag | string/number | - |
| 70 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 71 | `Gen2_Hours` | `gen2_hours` | Telemetry tag | string/number | - |
| 72 | `Prev_Operate_Timer` | `prev_operate_timer` | Telemetry tag | string/number | - |
| 73 | `Prev_Stopped_Timer` | `prev_stopped_timer` | Telemetry tag | string/number | - |
| 74 | `Prev_WP3000Ok_Timer` | `prev_wp3000_ok_timer` | Telemetry tag | string/number | - |
| 75 | `Prev_GridOk_Timer` | `prev_grid_ok_timer` | Telemetry tag | string/number | - |
| 76 | `Eventlog` | `eventlog` | Telemetry tag | string/number | - |
| 77 | `OPC_ID` | `opc_id` | Telemetry tag | string/number | - |
| 78 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 79 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.11 Type 10 - WTV (43 tags)

Legacy prefix: `WTV`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `DATE_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `TIME_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `GRPM` | `grpm` | Telemetry tag | string/number | - |
| 8 | `RRPM` | `rrpm` | Telemetry tag | string/number | - |
| 9 | `Windspeed` | `windspeed` | Telemetry tag | string/number | - |
| 10 | `Pitch` | `pitch` | Telemetry tag | string/number | - |
| 11 | `Status` | `status` | Telemetry tag | string/number | - |
| 12 | `Date` | `date` | Telemetry tag | string/number | - |
| 13 | `Time` | `time` | Telemetry tag | string/number | - |
| 14 | `Power` | `power` | Telemetry tag | string/number | - |
| 15 | `Rphase_Volt` | `rphase_volt` | Telemetry tag | string/number | - |
| 16 | `Yphase_Volt` | `yphase_volt` | Telemetry tag | string/number | - |
| 17 | `Bphase_Volt` | `bphase_volt` | Telemetry tag | string/number | - |
| 18 | `Rphase_Current` | `rphase_current` | Telemetry tag | string/number | - |
| 19 | `Yphase_Current` | `yphase_current` | Telemetry tag | string/number | - |
| 20 | `Bphase_Current` | `bphase_current` | Telemetry tag | string/number | - |
| 21 | `Power_factor` | `power_factor` | Telemetry tag | string/number | - |
| 22 | `Frequency` | `frequency` | Telemetry tag | string/number | - |
| 23 | `PAT_Gen0` | `pat_gen0` | Telemetry tag | string/number | - |
| 24 | `PAT_Gen1` | `pat_gen1` | Telemetry tag | string/number | - |
| 25 | `PAT_Gen2` | `pat_gen2` | Telemetry tag | string/number | - |
| 26 | `Production_Total` | `production_total` | Telemetry tag | string/number | - |
| 27 | `Total_Hours` | `total_hours` | Telemetry tag | string/number | - |
| 28 | `Line_Hours` | `line_hours` | Telemetry tag | string/number | - |
| 29 | `Line_Ok` | `line_ok` | Telemetry tag | string/number | - |
| 30 | `Turbine_Ok` | `turbine_ok` | Telemetry tag | string/number | - |
| 31 | `Run_Hours` | `run_hours` | Telemetry tag | string/number | - |
| 32 | `Gen1_Hours` | `gen1_hours` | Telemetry tag | string/number | - |
| 33 | `Gen2_Hours` | `gen2_hours` | Telemetry tag | string/number | - |
| 34 | `Ambient_Temp` | `ambient_temp` | Telemetry tag | string/number | - |
| 35 | `Gen1_Temp` | `gen1_temp` | Telemetry tag | string/number | - |
| 36 | `Gear_Temp` | `gear_temp` | Telemetry tag | string/number | - |
| 37 | `Gen2_Temp` | `gen2_temp` | Telemetry tag | string/number | - |
| 38 | `Hydraulic_Temp` | `hydraulic_temp` | Telemetry tag | string/number | - |
| 39 | `Nacel_Temp` | `nacel_temp` | Telemetry tag | string/number | - |
| 40 | `Control_Temp` | `control_temp` | Telemetry tag | string/number | - |
| 41 | `Bearing_Temp` | `bearing_temp` | Telemetry tag | string/number | - |
| 42 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 43 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

### 6.12 Type 11 - WTS (89 tags)

Legacy prefix: `WTS`

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
| 1 | `Message_ID` | `message_id` | Header (see Section 4) | string/number | - |
| 2 | `IMEI` | `device_id` | Header (see Section 4) | string/number | - |
| 3 | `Date_F` | `date_f` | Header (see Section 4) | string/number | - |
| 4 | `Time_F` | `time_f` | Header (see Section 4) | string/number | - |
| 5 | `Project_Version` | `project_version` | Header (see Section 4) | string/number | - |
| 6 | `ID_Number` | `id_number` | Header (see Section 4) | string/number | - |
| 7 | `tag_grpm` | `tag_grpm` | Telemetry tag | string/number | - |
| 8 | `tag_rrpm` | `tag_rrpm` | Telemetry tag | string/number | - |
| 9 | `tag_windspd` | `tag_windspd` | Telemetry tag | string/number | - |
| 10 | `tag_pitch` | `tag_pitch` | Telemetry tag | string/number | - |
| 11 | `tag_react` | `tag_react` | Telemetry tag | string/number | - |
| 12 | `tag_date` | `tag_date` | Telemetry tag | string/number | - |
| 13 | `tag_time` | `tag_time` | Telemetry tag | string/number | - |
| 14 | `tag_power` | `tag_power` | Telemetry tag | string/number | - |
| 15 | `tag_status` | `tag_status` | Telemetry tag | string/number | - |
| 16 | `tag_warning` | `tag_warning` | Telemetry tag | string/number | - |
| 17 | `tag_prod_kwh` | `tag_prod_kwh` | Telemetry tag | string/number | - |
| 18 | `tag_cons_kwh` | `tag_cons_kwh` | Telemetry tag | string/number | - |
| 19 | `tag_prod_kvarh` | `tag_prod_kvarh` | Telemetry tag | string/number | - |
| 20 | `tag_cons_kvarh` | `tag_cons_kvarh` | Telemetry tag | string/number | - |
| 21 | `tag_yaw_dir` | `tag_yaw_dir` | Telemetry tag | string/number | - |
| 22 | `tag_yaw_angle` | `tag_yaw_angle` | Telemetry tag | string/number | - |
| 23 | `tag_r_vol` | `tag_r_vol` | Telemetry tag | string/number | - |
| 24 | `tag_y_vol` | `tag_y_vol` | Telemetry tag | string/number | - |
| 25 | `tag_b_vol` | `tag_b_vol` | Telemetry tag | string/number | - |
| 26 | `tag_r_curr` | `tag_r_curr` | Telemetry tag | string/number | - |
| 27 | `tag_y_curr` | `tag_y_curr` | Telemetry tag | string/number | - |
| 28 | `tag_b_curr` | `tag_b_curr` | Telemetry tag | string/number | - |
| 29 | `tag_freq` | `tag_freq` | Telemetry tag | string/number | - |
| 30 | `tag_pow_factor` | `tag_pow_factor` | Telemetry tag | string/number | - |
| 31 | `tag_small_g_kwh` | `tag_small_g_kwh` | Telemetry tag | string/number | - |
| 32 | `tag_big_g_kwh` | `tag_big_g_kwh` | Telemetry tag | string/number | - |
| 33 | `tag_pow_10_mins` | `tag_pow_10_mins` | Telemetry tag | string/number | - |
| 34 | `tag_wind_10_mins` | `tag_wind_10_mins` | Telemetry tag | string/number | - |
| 35 | `tag_gw_temp` | `tag_gw_temp` | Telemetry tag | string/number | - |
| 36 | `tag_gv_temp` | `tag_gv_temp` | Telemetry tag | string/number | - |
| 37 | `tag_gu_temp` | `tag_gu_temp` | Telemetry tag | string/number | - |
| 38 | `tag_thy_temp` | `tag_thy_temp` | Telemetry tag | string/number | - |
| 39 | `tag_amb_temp` | `tag_amb_temp` | Telemetry tag | string/number | - |
| 40 | `tag_gearbox_temp` | `tag_gearbox_temp` | Telemetry tag | string/number | - |
| 41 | `tag_nacl_temp` | `tag_nacl_temp` | Telemetry tag | string/number | - |
| 42 | `tag_gearbox_hss_temp` | `tag_gearbox_hss_temp` | Telemetry tag | string/number | - |
| 43 | `tag_cap_pnl_temp` | `tag_cap_pnl_temp` | Telemetry tag | string/number | - |
| 44 | `tag_small_gw_temp` | `tag_small_gw_temp` | Telemetry tag | string/number | - |
| 45 | `tag_small_gv_temp` | `tag_small_gv_temp` | Telemetry tag | string/number | - |
| 46 | `tag_small_gu_temp` | `tag_small_gu_temp` | Telemetry tag | string/number | - |
| 47 | `tag_hub_bear_temp` | `tag_hub_bear_temp` | Telemetry tag | string/number | - |
| 48 | `tag_fluid_couple_temp` | `tag_fluid_couple_temp` | Telemetry tag | string/number | - |
| 49 | `tag_gen_de_bear_temp` | `tag_gen_de_bear_temp` | Telemetry tag | string/number | - |
| 50 | `tag_gen_nde_bear_temp` | `tag_gen_nde_bear_temp` | Telemetry tag | string/number | - |
| 51 | `tag_hss_otr_temp` | `tag_hss_otr_temp` | Telemetry tag | string/number | - |
| 52 | `tag_intrnl_temp` | `tag_intrnl_temp` | Telemetry tag | string/number | - |
| 53 | `tag_gad_kwh` | `tag_gad_kwh` | Telemetry tag | string/number | - |
| 54 | `tag_gam_kwh` | `tag_gam_kwh` | Telemetry tag | string/number | - |
| 55 | `tag_gay_kwh` | `tag_gay_kwh` | Telemetry tag | string/number | - |
| 56 | `tag_total_hrs` | `tag_total_hrs` | Telemetry tag | string/number | - |
| 57 | `tag_access_hrs` | `tag_access_hrs` | Telemetry tag | string/number | - |
| 58 | `tag_work_hrs` | `tag_work_hrs` | Telemetry tag | string/number | - |
| 59 | `tag_wtg_ok_hrs` | `tag_wtg_ok_hrs` | Telemetry tag | string/number | - |
| 60 | `tag_grid_ok_hrs` | `tag_grid_ok_hrs` | Telemetry tag | string/number | - |
| 61 | `tag_mac_tdy_avblty` | `tag_mac_tdy_avblty` | Telemetry tag | string/number | - |
| 62 | `tag_mac_mth_avblty` | `tag_mac_mth_avblty` | Telemetry tag | string/number | - |
| 63 | `tag_mac_yr_avblty` | `tag_mac_yr_avblty` | Telemetry tag | string/number | - |
| 64 | `tag_grid_tdy_avblty` | `tag_grid_tdy_avblty` | Telemetry tag | string/number | - |
| 65 | `tag_grid_mth_avblty` | `tag_grid_mth_avblty` | Telemetry tag | string/number | - |
| 66 | `tag_grid_yr_avblty` | `tag_grid_yr_avblty` | Telemetry tag | string/number | - |
| 67 | `tag_capcty_tdy_avblty` | `tag_capcty_tdy_avblty` | Telemetry tag | string/number | - |
| 68 | `tag_capcty_mth_avblty` | `tag_capcty_mth_avblty` | Telemetry tag | string/number | - |
| 69 | `tag_capcty_yr_avblty` | `tag_capcty_yr_avblty` | Telemetry tag | string/number | - |
| 70 | `Log_Val` | `log_val` | Telemetry tag | string/number | - |
| 71 | `Acc_Val` | `acc_val` | Telemetry tag | string/number | - |
| 72 | `Dummy1` | `dummy1` | Telemetry tag | string/number | - |
| 73 | `Dummy2` | `dummy2` | Telemetry tag | string/number | - |
| 74 | `Dummy3` | `dummy3` | Telemetry tag | string/number | - |
| 75 | `Dummy4` | `dummy4` | Telemetry tag | string/number | - |
| 76 | `Dummy5` | `dummy5` | Telemetry tag | string/number | - |
| 77 | `Dummy6` | `dummy6` | Telemetry tag | string/number | - |
| 78 | `Dummy7` | `dummy7` | Telemetry tag | string/number | - |
| 79 | `Dummy8` | `dummy8` | Telemetry tag | string/number | - |
| 80 | `Dummy9` | `dummy9` | Telemetry tag | string/number | - |
| 81 | `Dummy10` | `dummy10` | Telemetry tag | string/number | - |
| 82 | `Dummy11` | `dummy11` | Telemetry tag | string/number | - |
| 83 | `Dummy12` | `dummy12` | Telemetry tag | string/number | - |
| 84 | `Dummy13` | `dummy13` | Telemetry tag | string/number | - |
| 85 | `Dummy14` | `dummy14` | Telemetry tag | string/number | - |
| 86 | `Dummy15` | `dummy15` | Telemetry tag | string/number | - |
| 87 | `Dummy16` | `dummy16` | Telemetry tag | string/number | - |
| 88 | `Date_S` | `date_s` | Telemetry tag | string/number | - |
| 89 | `Time_S` | `time_s` | Telemetry tag | string/number | - |

## 7. Quick reference

| model_type | Prefix | Tags |
|------------|--------|------|
| 1 | WTV | 39 |
| 2 | WTN/WTP/WTC | 32 or 33 (M1/M2) |
| 3 | WTM | 58 |
| 4 | WTN/WTP/WTC | 35 |
| 5 | WTE | 39 |
| 6 | WTV | 56 |
| 7 | WTD | 68 |
| 8 | WTD | 65 |
| 9 | WTD | 79 |
| 10 | WTV | 43 |
| 11 | WTS | 89 |

## 8. Complete examples

### 8.1 Type 1 telemetry

```json
{
  "message_id": "WTV860123456789012",
  "device_id": "860123456789012",
  "model_type": 1,
  "project_version": "00001",
  "id_number": "T-001",
  "date_f": "2026-06-27",
  "time_f": "14:30:01",
  "grpm": 18.2,
  "rrpm": 22.1,
  "wind_speed": 8.5,
  "pitch": 12.0,
  "status": "RUNNING",
  "power": 850.0,
  "date_s": "2026-06-27",
  "time_s": "14:30:00"
}
```

Include all tags listed in Section 6.1. Numeric fields may be numbers or strings.

### 8.2 Type 11 telemetry (abbreviated)

```json
{
  "message_id": "WTS860123456789012",
  "device_id": "860123456789012",
  "model_type": 11,
  "project_version": "00001",
  "date_f": "2026-06-27",
  "time_f": "14:30:01",
  "tag_grpm": 18.2,
  "tag_rrpm": 22.1,
  "tag_windspd": 8.5,
  "tag_power": 850.0,
  "tag_status": "RUNNING",
  "date_s": "2026-06-27",
  "time_s": "14:30:00"
}
```

### 8.3 Type 2 with M2 variant

```json
{
  "message_id": "WTN860123456789012",
  "device_id": "860123456789012",
  "model_type": 2,
  "model_variant": "M2",
  "project_version": "00001",
  "date_f": "2026-06-27",
  "time_f": "14:30:01",
  "power": 850.0,
  "wind_speed": 8.5,
  "g6_temp": 48.0,
  "status": "RUNNING",
  "date_s": "2026-06-27",
  "time_s": "14:30:00"
}
```

---

## 9. Migration from legacy TCP

| Legacy TCP | MQTT equivalent |
|------------|-----------------|
| Connect to port 8888 | Connect to MQTT broker port 8883 (TLS) |
| Comma-separated string | JSON object |
| Prefix WTV/WTN/... in message | `message_id` + `model_type` |
| Packet length identifies type | `model_type` field (required) |
| IMEI in field [1] | `device_id` |
| Short packet on fault | Publish to `/alarm` topic |

---

## 10. Checklist for firmware team

- [ ] Use IMEI as `device_id` (15 digits)
- [ ] Set correct `model_type` (1-11) in firmware
- [ ] For Type 2, set `model_variant` to M1 or M2
- [ ] Publish telemetry at 1 Hz to `windops/devices/{imei}/telemetry`
- [ ] Publish status changes to `windops/devices/{imei}/alarm`
- [ ] Use TLS + username/password from admin
- [ ] Use ISO date/time formats (YYYY-MM-DD, HH:MM:SS)
- [ ] Do **not** send GPS or customer name
- [ ] Confirm IMEI is registered in admin before field testing

---

## 11. Open items (pending client input)

1. Final **status code list** and dashboard color mapping
2. Confirm **EType / alarm** status strings for each fault code
3. Type 5 / Type 11 alarm path validation on hardware

---

*End of document - MQTT_Specification_Embedded_v1*
