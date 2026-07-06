# Step B Architecture - WindOps Live Data Pipeline

## Components

| Component | Technology | Port | Role |
|-----------|------------|------|------|
| MQTT Broker | EMQX 5.x | 1883 / 8883 | Receives device telemetry |
| Database | PostgreSQL + TimescaleDB | 5432 | Stores time-series + live state |
| Ingestion | Node.js (`backend/src/ingestion.ts`) | - | MQTT subscribe, batch insert, update turbines |
| REST API | Fastify (`backend/src/api.ts`) | 3001 | Dashboard reads live data |
| Dashboard | React (`windflow-vision-main`) | 5173 | Map + operational pages |

## Data flow

1. Device publishes JSON to `windops/devices/{imei}/telemetry` at 1 Hz
2. Ingestion checks IMEI against `turbines` table
3. If registered: insert into `telemetry_events` hypertable + update `turbines` row
4. If not registered: append to `logs/unregistered_devices.log` only
5. Dashboard polls `GET /api/turbines` every 8 seconds via `VITE_WINDOPS_API_URL`

## Database tables

- **customers** - customer registry (admin)
- **turbines** - IMEI, GPS, model_type, live metrics (dashboard source)
- **telemetry_events** - TimescaleDB hypertable (raw JSON payloads)
- **alarms** - status-change events from `/alarm` topic
- **maintenance_tasks**, **weather_forecast** - dashboard-compatible

## Files added in Step B

```
backend/
  migrations/001_init.sql
  src/config.ts, db.ts, ingestion.ts, api.ts, index.ts
  src/status-mapper.ts, telemetry-extract.ts
  scripts/migrate.mjs, sample-publisher.mjs, setup-windows.ps1
  docker-compose.yml
  README.md

windflow-vision-main/
  src/lib/windops-api.ts
  src/lib/data.ts (WindOps API integration)
  .env.example
```

## Next steps (Step C preview)

- EMQX TLS certificates on production VPS
- Wire admin UI for customer/device registration
- Old server: MySQL read bridge + SMS fix
