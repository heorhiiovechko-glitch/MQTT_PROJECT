# MQTT Service — Project Status & Requirements

**Source:** `MQTT_Requirements.pdf`

---

## Client deliverables checklist

| # | Item | Exactly what to provide |
|---|------|-------------------------|
| 1 | **MQTT broker** | **CRITICAL.** Broker hostname, port (8883?), MQTT version, and the TLS certificate file |
| 2 | **Device credentials** | **CRITICAL.** How each device's MQTT username/password is issued, plus one working test device's credentials |
| 3 | **Database access** | PostgreSQL connection details (host, port, db, user, password), or permission for me to provision one |
| 4 | **Device registry** | Master list (Excel/CSV): IMEI (15 digits), Turbine ID, Model type (1–11), Project version, Customer, GPS lat/lng, Alert phone(s) |
| 5 | **SMS gateway** | Provider name, API URL, credentials/API key, sender ID, any message limits |
| 6 | **Alert recipients & rules** | **CRITICAL.** Which status values trigger an SMS, phone number(s) per turbine/customer, and any throttling/escalation rules |
| 7 | **Timezone & format** | **CRITICAL.** Does the device send time in UTC or IST, and in what exact format? |
| 8 | **Sample real messages** | A few real packets per type — especially Type 11 — or read access to the existing data, to validate parsing |
| 9 | **Deployment target** | Windows Server version (or Linux), the machine it runs on, access method, log location and retention |
| 10 | **Licensing / migration** | Keep the old license-key protection? Migrate old MySQL/SQLite history, or start fresh? |
| 11 | **Test access & sign-off** | A test broker/device to trial against, and how you will confirm the work is complete |

---

## Critical items (summary)

The following items are marked **CRITICAL** in the source document:

1. MQTT broker (hostname, port, version, TLS cert)
2. Device credentials (issuance process + one test device)
3. Alert recipients & rules (status triggers, phone numbers, throttling)
4. Timezone & format (UTC vs IST, exact timestamp format)
