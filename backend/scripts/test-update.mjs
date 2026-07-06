import { createClient } from "@libsql/client";

const c = createClient({ url: "file:./data/windops.db" });
try {
  await c.execute({
    sql: "UPDATE turbines SET status = ?, raw_status = ?, power_mw = ?, wind_speed = ?, rpm = ?, temperature = ?, last_seen_at = CURRENT_TIMESTAMP, updated_at = CURRENT_TIMESTAMP WHERE id = ?",
    args: ["online", "RUNNING", 0.85, 8.5, 20, 28, 1],
  });
  const tw = await c.execute("SELECT status, power_mw, raw_status FROM turbines WHERE id = 1");
  console.log("updated", tw.rows);
} catch (e) {
  console.error("update failed", e);
}
c.close();
