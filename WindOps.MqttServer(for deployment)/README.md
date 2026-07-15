# WindOps MQTT Service

New MQTT ingestion service for Chennai WindOps / Versatile SCADA, replacing the legacy
Versatile 166ip TCP service. Built to the **MQTT Embedded v1** and **Type 11** specifications.

Everything here is the **decision-independent** part of the system — determined by the two
specs, not by any client choice. It compiles, runs end-to-end against a broker, and is
covered by **52 automated tests**. The pieces that need the client's real broker, database,
registry and SMS gateway are isolated behind interfaces so they drop in without rework.

## What is implemented

### Message understanding (Domain)

| Area | Where | Status |
|------|-------|--------|
| Telemetry / Event / Timestamp envelope models | `src/…Domain/Envelopes` | ✅ |
| Full tag catalog for all 11 model types (verbatim from spec) | `src/…Domain/Model/ModelTypeCatalog.cs` | ✅ |
| Type 2 M1/M2 hardware variants | same | ✅ |
| Tag value-kind rules (number vs string, null allowed, no-omit) | `src/…Domain/Model/TagClassifier.cs` | ✅ |
| Message parser + validator (envelope, model_type, project_version, tags) | `src/…Domain/Parsing` | ✅ |

### Live ingestion pipeline (Ingestion)

| Area | Where | Status |
|------|-------|--------|
| MQTT subscriber — TLS-capable, auto-reconnect, QoS 1 | `src/…Ingestion/Mqtt` | ✅ |
| Partitioned bounded queue — per-IMEI ordering, parallel across devices, backpressure | `src/…Ingestion/Pipeline/PartitionedMessageQueue.cs` | ✅ |
| Shard workers decoupling receive from processing | `src/…Ingestion/Pipeline/IngestionWorker.cs` | ✅ |
| Message dispatcher — routing per the spec's server-side behaviour table | `src/…Ingestion/Pipeline/MessageDispatcher.cs` | ✅ |
| Registered → store · unregistered → temp log only | same | ✅ |
| Invalid payload → dead-letter (nothing dropped silently) | same | ✅ |
| Status-change detection → event + alert | `StatusChangeDetector`, `AlertService` | ✅ |
| Swappable sinks (JSONL file sinks today) | `src/…Ingestion/Sinks` | ✅ |
| **Dual-server forwarding** — republish to N independent servers at once (customer cloud full + SLDC 10 tags), per-target rate limit + tag projection | `src/…Ingestion/Forwarding` | ✅ |
| JSON device registry (stand-in for admin panel) | `src/…Ingestion/Registry` | ✅ |
| SMS alerting mechanism (logging stub) | `src/…Ingestion/Sms` | ✅ |
| Worker host, `appsettings.json`, DI wiring | `src/…Ingestion` | ✅ |

**Scaling model:** the MQTT callback only copies + enqueues; processing happens on one worker
loop per shard. Messages are sharded by IMEI, so each device's stream is strictly ordered
(required for status-change detection) while devices process in parallel. `Pipeline:Shards`
and `Pipeline:QueueCapacityPerShard` in `appsettings.json` scale this without code changes.
Production MQTT defaults follow the spec (8883/TLS); `appsettings.json` carries the local
dev overrides. Build enforces warnings-as-errors via `Directory.Build.props`.

### Tooling & tests

| Area | Where | Status |
|------|-------|--------|
| PostgreSQL backend — auto-schema, retention, config-selectable | `src/…Ingestion/Sinks/Postgres` | ✅ |
| Config-driven HTTP SMS gateway | `src/…Ingestion/Sms` | ✅ |
| Optional startup license-key gate | `src/…Ingestion/Licensing` | ✅ |
| Device simulator + self-check harness (all 11 types) | `src/…Simulator` | ✅ |
| Unit + integration tests (**52**, incl. broker end-to-end, per-device ordering, SMS, license, forwarding projection) | `tests/…Tests` | ✅ |

**Verified facts:** all 11 types round-trip simulator → parser; **Type 11 has exactly 89 tags**;
malformed messages (bad JSON, wrong schema_version, unknown model_type, missing tag,
numeric-as-string) are rejected; a telemetry message published to a broker is received,
parsed and stored end-to-end; registered/unregistered/dead-letter/status-change routing all
behave per spec.

## Build & run

> New here? The fastest way to see the whole pipeline is the **Test Console** — run
> `publish/TestConsole/WindOps.TestConsole.exe`, click **Start service**, and publish a test
> message. It has a built-in broker (no setup) and a built-in **User guide** tab. For deploying
> the service on a server, see `docs/INSTALLATION_GUIDE.docx`.

```bash
# build everything
dotnet build

# run the full test suite (52 tests, incl. embedded-broker end-to-end)
dotnet test

# emit + self-validate a sample payload
dotnet run --project src/WindOps.MqttService.Simulator -- --type 1
dotnet run --project src/WindOps.MqttService.Simulator -- --type 11 --event
dotnet run --project src/WindOps.MqttService.Simulator -- --all

# run the ingestion service (expects a broker at localhost:1883 by default)
dotnet run --project src/WindOps.MqttService.Ingestion
```

The service writes to `data/telemetry`, `data/events`, `data/dead-letter` and
`data/unregistered` as JSON Lines until the real PostgreSQL sink is wired in. The default
registry (`config/devices.json`) contains one sample device so the registered path is
demonstrable out of the box.

## Configuration-driven — no code changes to go live

Confirmed scope: **ingestion service only**, **license protection kept**, **no historical
migration**, sized for **~300 turbines at 1 msg/s**. Everything the client supplies is set in
`appsettings.json` / `appsettings.Production.json` or data files (the config files carry inline
comments for every field):

- **Broker** — `Mqtt` section (TLS + auth already coded; supply host/cert/credentials).
- **PostgreSQL** — set `Storage:Backend` to `Postgres`; schema auto-creates; retention built in.
- **Device registry + alert numbers** — `config/devices.json`.
- **SMS gateway** — set `Sms:Provider` to `Http`; generic URL/body/auth templates.
- **Downstream forwarding** — `Forwarding` section (see `appsettings.Production.json` for the
  worked example): push telemetry to two (or more) independent servers at once, e.g. the customer
  cloud (full payload) and SLDC (10 tags), each with its own IP/credentials/topic/rate.
- **Timezone** — the envelope's `timestamp.utc` is parsed as canonical device time; raw local
  fields are preserved in the stored payload.
- **License key** — `License` section (validated at startup when enabled).

Still genuinely outstanding: the client's real broker/DB/gateway **values**, the production
device list, and **real sample packets** to validate parsing against live hardware.

## Project layout

```
WindOps.MqttService.sln
├─ src/
│  ├─ WindOps.MqttService.Domain/      # envelopes, catalog, parser (no external deps)
│  ├─ WindOps.MqttService.Ingestion/   # MQTT subscriber, dispatcher, sinks, host
│  └─ WindOps.MqttService.Simulator/   # sample-data generator + self-check
└─ tests/
   └─ WindOps.MqttService.Tests/       # xunit: catalog, parser, dispatcher, broker e2e
```

Target framework: **.NET 8** (default runtime decision A). The Domain layer is plain C# and
ports to .NET Framework with minimal change if the client mandates it.

## Deployment note

`Program.cs` runs as a console app in development and as a **Windows Service** in production —
`Microsoft.Extensions.Hosting.WindowsServices` is referenced and `AddWindowsService()` is wired
in, so the same published `.exe` covers both. The install package is `publish/Service/` (run
`install-service.ps1`); see `docs/INSTALLATION_GUIDE.docx` for the full install/verify/uninstall
runbook.
