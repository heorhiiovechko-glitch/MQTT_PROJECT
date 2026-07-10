import Fastify from "fastify";
import cors from "@fastify/cors";
import { config } from "./config.js";
import { query, activeFilter, isMysql, isSqlite } from "./db.js";
import { reloadTurbineRegistry } from "./ingestion.js";
import { dispatchTurbineCommand, isValidCommand } from "./commands.js";

export async function startApi() {
  const app = Fastify({ logger: true });
  await app.register(cors, { origin: true });

  app.get("/health", async () => ({ ok: true }));

  app.get("/api/turbines", async () => {
    const { rows } = await query(
      `SELECT id, name, status, power_mw, wind_speed, capacity_mw, rpm, temperature,
              lat, lng, model, installed_at, imei, model_type, raw_status, last_seen_at
       FROM turbines
       WHERE ${activeFilter()}
       ORDER BY id`,
    );
    return rows;
  });

  app.get("/api/alarms", async () => {
    const { rows } = await query(
      `SELECT id, turbine_id, severity, title, message, acknowledged, created_at
       FROM alarms
       ORDER BY created_at DESC
       LIMIT 100`,
    );
    return rows;
  });

  app.get("/api/maintenance", async () => {
    const { rows } = await query(
      `SELECT id, turbine_id, task, status, technician, scheduled_for
       FROM maintenance_tasks
       ORDER BY scheduled_for`,
    );
    return rows;
  });

  app.get("/api/weather", async () => {
    const conditionCol =
      isMysql || isSqlite ? "condition_text AS `condition`" : "condition";
    const { rows } = await query(
      `SELECT id, forecast_date, temperature, wind_speed, wind_direction,
              humidity, pressure, ${conditionCol}, expected_energy_mwh
       FROM weather_forecast
       ORDER BY forecast_date`,
    );
    return rows;
  });

  app.get("/api/command-log", async () => {
    const { rows } = await query(
      `SELECT id, imei, command, channel, requested_by, result, created_at
       FROM command_log
       ORDER BY created_at DESC
       LIMIT 50`,
    );
    return rows;
  });

  app.post<{ Params: { imei: string }; Body: { command?: string; requestedBy?: string } }>(
    "/api/turbines/:imei/command",
    async (req, reply) => {
      const imei = req.params.imei?.trim();
      const command = (req.body?.command ?? "").toLowerCase();
      if (!imei) return reply.code(400).send({ error: "imei required" });
      if (!isValidCommand(command)) {
        return reply.code(400).send({ error: "command must be start|stop|reset|pause" });
      }

      try {
        const result = await dispatchTurbineCommand(imei, command, req.body?.requestedBy);
        return result;
      } catch (err) {
        const message = err instanceof Error ? err.message : String(err);
        return reply.code(502).send({ error: message });
      }
    },
  );

  app.post<{ Body: { customerName: string; imei: string; name: string; modelType: number; lat: number; lng: number; idNumber?: string } }>(
    "/api/admin/turbines",
    async (req, reply) => {
      const b = req.body;
      if (!b?.customerName || !b?.imei || !b?.name || !b?.modelType) {
        return reply.code(400).send({ error: "customerName, imei, name, modelType required" });
      }

      if (isMysql) {
        await query(`INSERT INTO customers (name) VALUES ($1) ON DUPLICATE KEY UPDATE name = VALUES(name)`, [b.customerName]);
      } else if (isSqlite) {
        await query(`INSERT OR IGNORE INTO customers (name) VALUES ($1)`, [b.customerName]);
      } else {
        await query(`INSERT INTO customers (name) VALUES ($1) ON CONFLICT (name) DO NOTHING`, [b.customerName]);
      }

      const { rows } = await query<{ id: string }>(`SELECT id FROM customers WHERE name = $1`, [b.customerName]);
      const customerId = rows[0]?.id;
      if (!customerId) return reply.code(500).send({ error: "customer create failed" });

      const mqttUsername = `device_${b.imei}`;

      if (isMysql) {
        await query(
          `INSERT INTO turbines (customer_id, imei, id_number, name, model_type, lat, lng, mqtt_username, is_active, status)
           VALUES ($1,$2,$3,$4,$5,$6,$7,$8,1,'offline')
           ON DUPLICATE KEY UPDATE customer_id=VALUES(customer_id), name=VALUES(name), model_type=VALUES(model_type),
             lat=VALUES(lat), lng=VALUES(lng), is_active=1, updated_at=CURRENT_TIMESTAMP`,
          [customerId, b.imei, b.idNumber ?? null, b.name, b.modelType, b.lat, b.lng, mqttUsername],
        );
      } else if (isSqlite) {
        await query(
          `INSERT INTO turbines (customer_id, imei, id_number, name, model_type, lat, lng, mqtt_username, is_active, status)
           VALUES ($1,$2,$3,$4,$5,$6,$7,$8,1,'offline')
           ON CONFLICT(imei) DO UPDATE SET customer_id=excluded.customer_id, name=excluded.name,
             model_type=excluded.model_type, lat=excluded.lat, lng=excluded.lng, is_active=1, updated_at=datetime('now')`,
          [customerId, b.imei, b.idNumber ?? null, b.name, b.modelType, b.lat, b.lng, mqttUsername],
        );
      } else {
        await query(
          `INSERT INTO turbines (customer_id, imei, id_number, name, model_type, lat, lng, mqtt_username, is_active, status)
           VALUES ($1,$2,$3,$4,$5,$6,$7,$8,true,'offline')
           ON CONFLICT (imei) DO UPDATE SET customer_id = EXCLUDED.customer_id, name = EXCLUDED.name,
             model_type = EXCLUDED.model_type, lat = EXCLUDED.lat, lng = EXCLUDED.lng, is_active = true, updated_at = now()`,
          [customerId, b.imei, b.idNumber ?? null, b.name, b.modelType, b.lat, b.lng, mqttUsername],
        );
      }

      await reloadTurbineRegistry();
      return { ok: true, imei: b.imei, mqttUsername };
    },
  );

  await app.listen({ host: config.apiHost, port: config.apiPort });
  return app;
}
