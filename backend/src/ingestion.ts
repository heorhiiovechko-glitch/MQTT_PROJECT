import fs from "node:fs";
import path from "node:path";
import mqtt, { MqttClient } from "mqtt";
import { config } from "./config.js";
import { query, activeFilter } from "./db.js";
import { extractMetrics, deviceIdFromTopic } from "./telemetry-extract.js";
import { alarmSeverity, mapRawStatus } from "./status-mapper.js";
import { notifyCriticalAlarm } from "./sms-alerts.js";
import {
  alarmStatusFromPayload,
  normalizeMqttPayload,
  type NormalizedMqttPayload,
} from "./payload-normalize.js";

type TurbineRow = {
  id: number;
  imei: string;
  model_type: number;
};

type BufferedEvent = {
  time: Date;
  imei: string;
  modelType: number;
  messageType: string;
  payload: Record<string, unknown>;
};

let turbineCache = new Map<string, TurbineRow>();
let cacheLoadedAt = 0;
const CACHE_TTL_MS = 30_000;

async function loadTurbineCache() {
  const { rows } = await query<TurbineRow>(
    `SELECT id, imei, model_type FROM turbines WHERE ${activeFilter()} AND imei IS NOT NULL`,
  );
  turbineCache = new Map(rows.map((r) => [r.imei, r]));
  cacheLoadedAt = Date.now();
}

async function getTurbine(imei: string): Promise<TurbineRow | null> {
  if (Date.now() - cacheLoadedAt > CACHE_TTL_MS) {
    await loadTurbineCache();
  }
  return turbineCache.get(imei) ?? null;
}

function logUnregistered(imei: string, topic: string, payload: Record<string, unknown>) {
  const dir = path.dirname(config.unregisteredLogPath);
  fs.mkdirSync(dir, { recursive: true });
  const line = JSON.stringify({
    at: new Date().toISOString(),
    imei,
    topic,
    payload,
  });
  fs.appendFileSync(config.unregisteredLogPath, line + "\n", "utf8");
}

const buffer: BufferedEvent[] = [];
let flushTimer: NodeJS.Timeout | null = null;

async function flushBuffer() {
  if (buffer.length === 0) return;
  const batch = buffer.splice(0, buffer.length);

  const values: unknown[] = [];
  const placeholders: string[] = [];
  let i = 1;
  for (const row of batch) {
    placeholders.push(`($${i++}, $${i++}, $${i++}, $${i++}, $${i++})`);
    values.push(row.time, row.imei, row.modelType, row.messageType, JSON.stringify(row.payload));
  }

  await query(
    `INSERT INTO telemetry_events (time, imei, model_type, message_type, payload)
     VALUES ${placeholders.join(", ")}`,
    values,
  );
}

function scheduleFlush() {
  if (flushTimer) return;
  flushTimer = setTimeout(async () => {
    flushTimer = null;
    try {
      await flushBuffer();
    } catch (err) {
      console.error("[ingestion] flush failed", err);
    }
  }, config.telemetryFlushMs);
}

async function handleTelemetry(imei: string, normalized: NormalizedMqttPayload) {
  const turbine = await getTurbine(imei);
  if (!turbine) {
    logUnregistered(imei, "telemetry", normalized.raw);
    return;
  }

  const { flat, raw, eventTime } = normalized;
  const modelType = Number(flat.model_type ?? turbine.model_type);
  buffer.push({
    time: eventTime,
    imei,
    modelType,
    messageType: "telemetry",
    payload: raw,
  });
  scheduleFlush();

  const metrics = extractMetrics(flat);
  const status = mapRawStatus(metrics.rawStatus);

  await query(
    `UPDATE turbines SET
       status = $2,
       raw_status = $3,
       power_mw = $4,
       wind_speed = $5,
       rpm = $6,
       temperature = $7,
       last_seen_at = CURRENT_TIMESTAMP,
       updated_at = CURRENT_TIMESTAMP
     WHERE id = $1`,
    [
      turbine.id,
      status,
      metrics.rawStatus,
      metrics.powerMw,
      metrics.windSpeed,
      metrics.rpm,
      metrics.temperature,
    ],
  );
}

async function handleAlarm(imei: string, normalized: NormalizedMqttPayload) {
  const turbine = await getTurbine(imei);
  if (!turbine) {
    logUnregistered(imei, "alarm", normalized.raw);
    return;
  }

  const { flat, raw, eventTime } = normalized;
  const rawStatus = alarmStatusFromPayload(flat);
  const severity = alarmSeverity(rawStatus);
  const dashboardStatus = mapRawStatus(rawStatus);

  buffer.push({
    time: eventTime,
    imei,
    modelType: Number(flat.model_type ?? turbine.model_type),
    messageType: "alarm",
    payload: raw,
  });
  scheduleFlush();

  await query(
    `UPDATE turbines SET
       status = $2,
       raw_status = $3,
       last_seen_at = CURRENT_TIMESTAMP,
       updated_at = CURRENT_TIMESTAMP
     WHERE id = $1`,
    [turbine.id, dashboardStatus, rawStatus],
  );

  await query(
    `INSERT INTO alarms (turbine_id, imei, severity, title, message, raw_status)
     VALUES ($1, $2, $3, $4, $5, $6)`,
    [
      turbine.id,
      imei,
      severity,
      "Turbine status change",
      rawStatus,
      rawStatus,
    ],
  );

  if (severity === "critical" && config.smsEnabled) {
    void notifyCriticalAlarm(imei, rawStatus, config.smsAlertMobiles);
  }
}

function parsePayload(raw: Buffer): Record<string, unknown> | null {
  try {
    const parsed = JSON.parse(raw.toString("utf8"));
    if (parsed && typeof parsed === "object" && !Array.isArray(parsed)) {
      return parsed as Record<string, unknown>;
    }
    return null;
  } catch {
    return null;
  }
}

export async function startIngestion(): Promise<MqttClient> {
  await loadTurbineCache();

  const client = mqtt.connect(config.mqttUrl, {
    username: config.mqttUsername || undefined,
    password: config.mqttPassword || undefined,
    reconnectPeriod: 5000,
    keepalive: 60,
  });

  client.on("connect", () => {
    console.log("[ingestion] connected to MQTT broker");
    client.subscribe(
      [config.mqttTopicTelemetry, config.mqttTopicAlarm, config.mqttTopicEvent],
      (err) => {
        if (err) console.error("[ingestion] subscribe failed", err);
        else console.log("[ingestion] subscribed to telemetry, alarm, and events topics");
      },
    );
  });

  client.on("message", async (topic, raw) => {
    try {
      const imei = deviceIdFromTopic(topic);
      if (!imei) return;

      const parsed = parsePayload(raw);
      if (!parsed) {
        console.warn("[ingestion] invalid JSON from", topic);
        return;
      }

      const normalized = normalizeMqttPayload(parsed, topic);
      if (normalized.kind === "alarm") {
        await handleAlarm(imei, normalized);
      } else {
        await handleTelemetry(imei, normalized);
      }
    } catch (err) {
      console.error("[ingestion] message handler error", err);
    }
  });

  client.on("error", (err) => console.error("[ingestion] mqtt error", err));

  process.on("SIGINT", () => {
    void flushBuffer().finally(() => client.end());
  });

  return client;
}

export async function reloadTurbineRegistry() {
  await loadTurbineCache();
}
