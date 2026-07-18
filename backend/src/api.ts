import Fastify from "fastify";
import cors from "@fastify/cors";
import { config } from "./config.js";
import { query, activeFilter, isMysql, isSqlite } from "./db.js";
import { dispatchTurbineCommand, isValidCommand } from "./commands.js";
import {
  deleteTurbineDevice,
  enrichTurbinesForApi,
  registerTurbineDevice,
  updateTurbineDevice,
} from "./device-admin.js";
import {
  getTurbineHistory,
  getTurbineSeries,
  type HistoryPeriod,
  type SeriesRange,
} from "./telemetry-history.js";

export async function startApi() {
  const app = Fastify({ logger: true });
  await app.register(cors, { origin: true });

  app.get("/health", async () => ({ ok: true }));

  app.get("/api/turbines", async (req, reply) => {
    try {
      const { rows } = await query(
        `SELECT id, name, status, power_mw, wind_speed, capacity_mw, rpm, temperature,
                lat, lng, model, installed_at, imei, model_type, raw_status, last_seen_at,
                mqtt_username, id_number
         FROM turbines
         WHERE ${activeFilter()}
         ORDER BY id`,
      );
      return await enrichTurbinesForApi(rows as Parameters<typeof enrichTurbinesForApi>[0]);
    } catch (err) {
      const message = err instanceof Error ? err.message : String(err);
      req.log.error({ err }, "GET /api/turbines failed");
      return reply.code(500).send({ error: message });
    }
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

  app.get<{ Params: { id: string }; Querystring: { period?: string } }>(
    "/api/turbines/:id/history",
    async (req, reply) => {
      const id = Number(req.params.id);
      const period = (req.query.period ?? "hourly") as HistoryPeriod;
      if (!Number.isInteger(id) || id < 1) {
        return reply.code(400).send({ error: "invalid turbine id" });
      }
      if (!["hourly", "daily", "weekly", "monthly"].includes(period)) {
        return reply.code(400).send({ error: "period must be hourly|daily|weekly|monthly" });
      }

      try {
        const result = await getTurbineHistory(id, period);
        return { period, ...result };
      } catch (err) {
        const message = err instanceof Error ? err.message : String(err);
        req.log.error({ err }, "GET /api/turbines/:id/history failed");
        return reply.code(500).send({ error: message });
      }
    },
  );

  app.get<{ Params: { id: string }; Querystring: { range?: string } }>(
    "/api/turbines/:id/series",
    async (req, reply) => {
      const id = Number(req.params.id);
      const range = (req.query.range ?? "24h") as SeriesRange;
      if (!Number.isInteger(id) || id < 1) {
        return reply.code(400).send({ error: "invalid turbine id" });
      }
      if (!["1h", "24h", "7d", "30d"].includes(range)) {
        return reply.code(400).send({ error: "range must be 1h|24h|7d|30d" });
      }

      try {
        const result = await getTurbineSeries(id, range);
        return { range, ...result };
      } catch (err) {
        const message = err instanceof Error ? err.message : String(err);
        req.log.error({ err }, "GET /api/turbines/:id/series failed");
        return reply.code(500).send({ error: message });
      }
    },
  );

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

  app.post<{
    Body: {
      customerName: string;
      imei: string;
      name: string;
      modelType: number;
      lat: number;
      lng: number;
      idNumber?: string;
      mqttPassword?: string;
      provisionMqtt?: boolean;
    };
  }>("/api/admin/turbines", async (req, reply) => {
    const b = req.body;
    if (!b?.customerName || !b?.imei || !b?.name || !b?.modelType) {
      return reply.code(400).send({ error: "customerName, imei, name, modelType required" });
    }

    try {
      return await registerTurbineDevice({
        customerName: b.customerName,
        imei: b.imei,
        name: b.name,
        modelType: b.modelType,
        lat: Number(b.lat) || 0,
        lng: Number(b.lng) || 0,
        idNumber: b.idNumber,
        mqttPassword: b.mqttPassword,
        provisionMqtt: b.provisionMqtt,
      });
    } catch (err) {
      const message = err instanceof Error ? err.message : String(err);
      return reply.code(400).send({ error: message });
    }
  });

  app.put<{
    Params: { id: string };
    Body: {
      customerName?: string;
      imei?: string;
      name?: string;
      modelType?: number;
      lat?: number;
      lng?: number;
      idNumber?: string;
      mqttPassword?: string;
      provisionMqtt?: boolean;
    };
  }>("/api/admin/turbines/:id", async (req, reply) => {
    const id = Number(req.params.id);
    if (!Number.isInteger(id) || id < 1) {
      return reply.code(400).send({ error: "invalid turbine id" });
    }

    try {
      return await updateTurbineDevice(id, req.body ?? {});
    } catch (err) {
      const message = err instanceof Error ? err.message : String(err);
      const code = message === "turbine not found" ? 404 : 400;
      return reply.code(code).send({ error: message });
    }
  });

  app.delete<{ Params: { id: string } }>("/api/admin/turbines/:id", async (req, reply) => {
    const id = Number(req.params.id);
    if (!Number.isInteger(id) || id < 1) {
      return reply.code(400).send({ error: "invalid turbine id" });
    }

    try {
      return await deleteTurbineDevice(id);
    } catch (err) {
      const message = err instanceof Error ? err.message : String(err);
      const code = message === "turbine not found" ? 404 : 400;
      return reply.code(code).send({ error: message });
    }
  });

  await app.listen({ host: config.apiHost, port: config.apiPort });
  return app;
}
