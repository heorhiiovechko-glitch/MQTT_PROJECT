# WindOps Backend (Phase 1)

MQTT ingestion + PostgreSQL/TimescaleDB + REST API for the WindFlow Vision dashboard.

## Quick start

```powershell
cd backend
docker compose up -d
copy .env.example .env
npm install
npm run migrate
npm run dev
```

Sample publisher: `npm run publish:sample`

Dashboard: set `VITE_WINDOPS_API_URL=http://127.0.0.1:3001` in windflow-vision-main/.env

See docs/STEP_B_ARCHITECTURE.md for full architecture.
