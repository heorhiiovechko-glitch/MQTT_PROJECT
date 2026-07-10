import { query, closeDb } from "../dist/db.js";

const total = await query("SELECT COUNT(*) AS n FROM telemetry_events");
console.log("total telemetry_events:", total.rows[0].n);

const perImei = await query(
  "SELECT imei, COUNT(*) AS c, MAX(time) AS last_ms FROM telemetry_events GROUP BY imei",
);
for (const r of perImei.rows) {
  const last = r.last_ms ? new Date(Number(r.last_ms)).toISOString() : "-";
  console.log(`  ${r.imei}: ${r.c} rows, last ${last}`);
}

const alarms = await query("SELECT COUNT(*) AS n FROM alarms");
console.log("alarms:", alarms.rows[0].n);

await closeDb();
