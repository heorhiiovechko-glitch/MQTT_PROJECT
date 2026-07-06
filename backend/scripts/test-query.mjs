import { query, closeDb } from "../dist/db.js";

try {
  const sql = `UPDATE turbines SET
       status = $2,
       raw_status = $3,
       power_mw = $4,
       wind_speed = $5,
       rpm = $6,
       temperature = $7,
       last_seen_at = CURRENT_TIMESTAMP,
       updated_at = CURRENT_TIMESTAMP
     WHERE id = $1`;
  await query(sql, [1, "online", "RUNNING", 0.9, 9, 21, 29]);
  const { rows } = await query("SELECT id, status, power_mw, raw_status FROM turbines WHERE id = 1");
  console.log("after update:", rows);
} catch (e) {
  console.error("query failed:", e);
} finally {
  await closeDb();
}
