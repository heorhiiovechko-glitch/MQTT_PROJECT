const fs = require("fs");
const types = JSON.parse(fs.readFileSync("D:/MQTT/docs/type_fields.json", "utf8"));

function toJsonKey(name) {
  if (name === "IMEI") return "device_id";
  return name.replace(/([a-z0-9])([A-Z])/g, "$1_$2").replace(/\s+/g, "_").toLowerCase();
}

const HEADER_KEYS = new Set([
  "message_id",
  "device_id",
  "date_f",
  "time_f",
  "project_version",
  "id_number",
]);

function fieldTable(fields) {
  const rows = [];
  let i = 0;
  for (const f of fields) {
    const jsonKey = toJsonKey(f);
    const inHeader = HEADER_KEYS.has(jsonKey);
    rows.push(`| ${++i} | \`${f}\` | \`${jsonKey}\` | ${inHeader ? "Header (see �4)" : "Telemetry tag"} | string/number | � |`);
  }
  return rows.join("\n");
}

const typeSections = [];
const order = ["type1","type2_M1","type2_M2","type3","type4","type5","type6","type7","type8","type9","type10","type11"];
const titles = {
  type1: "Type 1 � WTV",
  type2_M1: "Type 2 � WTN/WTP/WTC Variant M1 (5 generator temps)",
  type2_M2: "Type 2 � WTN/WTP/WTC Variant M2 (6 generator temps)",
  type3: "Type 3 � WTM",
  type4: "Type 4 � WTN/WTP/WTC",
  type5: "Type 5 � WTE (energy meter � no Status in telemetry)",
  type6: "Type 6 � WTV",
  type7: "Type 7 � WTD",
  type8: "Type 8 � WTD",
  type9: "Type 9 � WTD (WP3000 extended)",
  type10: "Type 10 � WTV",
  type11: "Type 11 � WTS",
};

for (const key of order) {
  const t = types[key];
  typeSections.push(`### 6.${order.indexOf(key)+1} ${titles[key]} (${t.count} tags)

**Legacy TCP prefix:** \`${t.legacy_prefix}\`${t.variant ? ` | **Variant:** \`${t.variant}\` � include \`"model_variant": "${t.variant}"\` in JSON` : ""}

| # | Legacy field | JSON key | Role | Type | Unit |
|---|-------------|----------|------|------|------|
${fieldTable(t.fields)}
`);
}

const doc = `# WindOps MQTT Data Structure Specification

**Document:** MQTT_Specification_Embedded_v1  
**Version:** 1.0  
**Date:** 2026-06-27  
**Audience:** Embedded / firmware engineers  
**Source:** Versatile 166ip Service (.NET TCP parser) � all 11 turbine model types  

---

## 1. Purpose

This document defines how wind-turbine IoT devices publish telemetry and alarm data to the WindOps server over **MQTT**. It replaces the legacy TCP comma-separated protocol (ports 8888/8881) with JSON over MQTT.

Each device is identified by its **IMEI** (15-digit SIM module ID). The server maps IMEI ? customer ? turbine. **Do not send customer name or GPS from the device.**

---

## 2. Connection settings

| Parameter | Value |
|-----------|-------|
| Broker | EMQX (provided at deployment) |
| Port (TLS) | **8883** |
| Protocol | MQTT v3.1.1 or v5 |
| Transport | **TLS 1.2+** (required) |
| Authentication | Username + password (issued per device when registered in admin) |
| Client ID | \`windops-{imei}\` (recommended) |
| Keep-alive | 60 seconds |
| Clean session | true |

Credentials are created in the admin panel when an IMEI is registered. If the IMEI is replaced, a new password is issued for the new module.

---

## 3. Topics

| Message | Topic | Direction | QoS | Retain |
|---------|-------|-----------|-----|--------|
| Telemetry (1 Hz) | \`windops/devices/{imei}/telemetry\` | Device ? Server | 1 | false |
| Alarm / event | \`windops/devices/{imei}/alarm\` | Device ? Server | 1 | false |

**Example IMEI** \`860123456789012\`:
- Telemetry: \`windops/devices/860123456789012/telemetry\`
- Alarm: \`windops/devices/860123456789012/alarm\`

No customer name in the topic. Server resolves customer from admin registration.

---

## 4. Common message header (all types)

These fields appear in **every** telemetry and alarm message:

| Legacy field | JSON key | Required | Description |
|-------------|----------|----------|-------------|
| Message_ID | \`message_id\` | Yes | Protocol message identifier (legacy prefix e.g. WTV, WTM) |
| IMEI | \`device_id\` | Yes | 15-digit device IMEI � primary key |
| Date_F | \`date_f\` | Yes | Device firmware date \`YYYY-MM-DD\` |
| Time_F | \`time_f\` | Yes | Device firmware time \`HH:MM:SS\` (24h) |
| Project_Version | \`project_version\` | Yes | \`00001\` = telemetry; \`00002\`/\`00003\` = alarm (see �5) |
| � | \`model_type\` | Yes | Integer **1�11** (turbine model � set at firmware build time) |
| ID_Number | \`id_number\` | No | Optional turbine display code (server may override from admin) |

**Additional rules:**
- Publish rate: **1 message per second** on telemetry topic when turbine is online.
- Payload format: **UTF-8 JSON object**.
- Max payload size: **8 KB** (typical messages are 1�3 KB).
- Unregistered IMEI: server **rejects** message and writes to temp log only. Register IMEI in admin first.

---

## 5. Alarm / event messages (EType)

Alarms use a **separate topic** (\`.../alarm\`) and a **shorter payload**. In the legacy TCP system these were short packets with \`project_version\` ? \`00001\`.

### 5.1 Project version codes

| project_version | Legacy name | Meaning |
|-----------------|-------------|---------|
| \`00001\` | Normal | Full telemetry � publish to \`/telemetry\` only |
| \`00002\` | ER2 | Status-change / pause alarm |
| \`00003\` | ER3 | Status-change alarm (variant) |
| \`00004\` | VLen | Variable-length diagnostic (future � contact server team) |

### 5.2 Alarm payload schema

Publish to: \`windops/devices/{imei}/alarm\`

\`\`\`json
{
  "message_id": "WTV860123456789012",
  "device_id": "860123456789012",
  "model_type": 1,
  "project_version": "00002",
  "date_f": "2026-06-27",
  "time_f": "10:31:05",
  "status": "FAULT:OVERSPEED",
  "date_s": "2026-06-27",
  "time_s": "10:31:05",
  "phone": ""
}
\`\`\`

| JSON key | Required | Description |
|----------|----------|-------------|
| \`status\` | Yes | Alarm / status text (same field used for SMS alerts in legacy system) |
| \`date_s\` | ER2 only | Status date (when project_version = 00002 with pause data) |
| \`time_s\` | ER2 only | Status time |
| \`phone\` | No | Legacy field � leave empty string; SMS is server-side |

**When to publish alarms:** whenever \`status\` changes to a new fault/state, in addition to normal telemetry. Server deduplicates and triggers notifications.

> **Note:** Client to confirm final status code list and color mapping. Dashboard defaults: online=green, offline=red, standby=amber, maintenance=blue.

---

## 6. Telemetry tag lists by model type

Include \`model_type\` in every message. All tag names below use **snake_case JSON keys** converted from the legacy MySQL column names.

Common telemetry fields \`date_s\` / \`time_s\` = machine/controller date and time (turbine-side timestamps for the reading).

${typeSections.join("\n")}

---

## 7. Model type quick reference

| model_type | Legacy prefix | Tag count | Notes |
|------------|---------------|-----------|-------|
| 1 | WTV | 39 | Standard WTV turbine |
| 2 | WTN / WTP / WTC | 32 or 33 | M1 = 5 temps; M2 adds \`g6_temp\` � set \`model_variant\`: \`"M1"\` or \`"M2"\` |
| 3 | WTM | 58 | Includes Dummy1�Dummy11, CPCM |
| 4 | WTN / WTP / WTC | 35 | Includes Yaw_Angle, Twist_Pulse |
| 5 | WTE | 39 | Energy meter � no Status in telemetry |
| 6 | WTV | 56 | Includes monthly/trip counters |
| 7 | WTD | 68 | Full WTD with Tip_Pressure, transformer temp |
| 8 | WTD | 65 | WTD variant (no Main_Bearing/Transformer temps) |
| 9 | WTD | 58 | WP3000-style extended tags |
| 10 | WTV | 43 | Production_Total, Line_Hours |
| 11 | WTS | 89 | All fields prefixed \`tag_\` |

---

## 8. Date and time formats

| Field | Format | Example |
|-------|--------|---------|
| \`date_f\`, \`date_s\`, \`date\`, \`tag_date\`, \`gen_init_date\` | \`YYYY-MM-DD\` | \`2026-06-27\` |
| \`time_f\`, \`time_s\`, \`time\`, \`tag_time\`, \`gen_init_time\` | \`HH:MM:SS\` | \`14:30:45\` |
| Legacy compact | \`YYYYMMDDHHMMSS\` in date_f | Server accepts and converts |

Legacy TCP used \`DD.MM.YYYY\` in some fields � **MQTT must use ISO dates** as above.

---

## 9. Complete examples

### 9.1 Type 1 telemetry

\`\`\`json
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
  "date": "2026-06-27",
  "time": "14:30:00",
  "power": 850.0,
  "rphase_volt": 400.1,
  "yphase_volt": 399.8,
  "bphase_volt": 400.3,
  "rphase_current": 12.5,
  "yphase_current": 12.3,
  "bphase_current": 12.4,
  "power_factor": 0.95,
  "frequency": 50.0,
  "pat_gen0": 1000,
  "pat_gen1": 500,
  "pat_gen2": 500,
  "ambient_temp": 32.5,
  "nacel_temp": 45.0,
  "gear_temp": 55.0,
  "gen1_temp": 60.0,
  "control_temp": 38.0,
  "bearing_temp": 50.0,
  "total_hours": 12000,
  "line_ok": 1,
  "turbine_ok": 1,
  "run_hours": 8000,
  "gen1_hours": 7500,
  "hydraulic_temp": 42.0,
  "date_s": "2026-06-27",
  "time_s": "14:30:00"
}
\`\`\`

### 9.2 Type 11 telemetry (abbreviated)

\`\`\`json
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
  "tag_warning": "",
  "date_s": "2026-06-27",
  "time_s": "14:30:00"
}
\`\`\`

### 9.3 Type 2 with variant

\`\`\`json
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
\`\`\`

---

## 10. Server-side behaviour (for reference)

| Rule | Behaviour |
|------|-----------|
| Unregistered IMEI | Reject � log to \`unregistered_devices.log\` only |
| Registered IMEI | Insert telemetry to PostgreSQL (TimescaleDB) |
| Status change | Update dashboard map marker color in real time |
| GPS / customer | From admin panel only � not from device |
| IMEI replacement | Admin links new IMEI to same turbine record |

---

## 11. Migration from legacy TCP

| Legacy TCP | MQTT equivalent |
|------------|-----------------|
| Connect to port 8888 | Connect to MQTT broker port 8883 (TLS) |
| Comma-separated string | JSON object |
| Prefix WTV/WTN/� in message | \`message_id\` + \`model_type\` |
| Packet length identifies type | \`model_type\` field (required) |
| IMEI in field [1] | \`device_id\` |
| Short packet on fault | Publish to \`/alarm\` topic |

---

## 12. Checklist for firmware team

- [ ] Use IMEI as \`device_id\` � verify 15 digits
- [ ] Set correct \`model_type\` (1�11) in firmware
- [ ] Publish telemetry at 1 Hz to \`windops/devices/{imei}/telemetry\`
- [ ] Publish status changes to \`windops/devices/{imei}/alarm\`
- [ ] Use TLS + username/password from admin
- [ ] Use ISO date/time formats
- [ ] Do **not** send GPS or customer name
- [ ] Confirm IMEI is registered in admin before field testing

---

## 13. Open items (pending client input)

1. Final **status code list** and dashboard color mapping  
2. Confirm **EType / alarm** status strings for each fault code  
3. Type 5 / Type 11 alarm path validation on hardware  

---

*End of document � MQTT_Specification_Embedded_v1*
`;

fs.writeFileSync("D:/MQTT/docs/MQTT_Specification_Embedded_v1.md", doc, "utf8");
console.log("Wrote MQTT spec:", doc.length, "chars");
