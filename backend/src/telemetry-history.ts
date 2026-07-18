import { query, activeFilter } from "./db.js";
import { normalizeMqttPayload } from "./payload-normalize.js";
import { mapRawStatus, type DashboardStatus } from "./status-mapper.js";

type JsonMap = Record<string, unknown>;

export type HistoryPeriod = "hourly" | "daily" | "weekly" | "monthly";
export type SeriesRange = "1h" | "24h" | "7d" | "30d";

export type OpsHistoryRow = {
  id: string;
  ts: string;
  date: string;
  time: string;
  grpm: number;
  rrpm: number;
  wind_spd: number;
  status: DashboardStatus;
  power: number;
  r_volt: number;
  y_volt: number;
  b_volt: number;
  r_cur: number;
  y_cur: number;
  b_cur: number;
  power_fact: number;
  freq: number;
  ambt: number;
  nacel: number;
  gear: number;
  gen1: number;
  gen2: number;
  bear: number;
  cntrl: number;
  hydr: number;
  gen0_kwh: number;
  gen1_kwh: number;
  gen2_kwh: number;
  total_kwh: number;
  total_hrs: number;
  gen1_hrs: number;
  gen2_hrs: number;
  run_hrs: number;
};

export type SeriesPoint = {
  label: string;
  mw: number;
  ts: number;
  live: boolean;
};

const PERIOD_WINDOW_MS: Record<HistoryPeriod, number> = {
  hourly: 24 * 60 * 60 * 1000,
  daily: 30 * 24 * 60 * 60 * 1000,
  weekly: 26 * 7 * 24 * 60 * 60 * 1000,
  monthly: 365 * 24 * 60 * 60 * 1000,
};

const SERIES_CONFIG: Record<
  SeriesRange,
  { windowMs: number; bucketMs: number; formatLabel: (d: Date) => string }
> = {
  "1h": {
    windowMs: 60 * 60 * 1000,
    bucketMs: 60 * 1000,
    formatLabel: (d) =>
      `${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`,
  },
  "24h": {
    windowMs: 24 * 60 * 60 * 1000,
    bucketMs: 15 * 60 * 1000,
    formatLabel: (d) =>
      `${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`,
  },
  "7d": {
    windowMs: 7 * 24 * 60 * 60 * 1000,
    bucketMs: 60 * 60 * 1000,
    formatLabel: (d) =>
      `${d.toLocaleDateString("en-US", { weekday: "short" })} ${String(d.getHours()).padStart(2, "0")}h`,
  },
  "30d": {
    windowMs: 30 * 24 * 60 * 60 * 1000,
    bucketMs: 24 * 60 * 60 * 1000,
    formatLabel: (d) =>
      d.toLocaleDateString("en-US", { month: "short", day: "numeric" }),
  },
};

function pad2(n: number): string {
  return String(n).padStart(2, "0");
}

function pickNumber(flat: JsonMap, keys: string[]): number | null {
  for (const key of keys) {
    const value = flat[key];
    if (value === undefined || value === null || value === "") continue;
    const n = Number(value);
    if (!Number.isNaN(n)) return n;
  }
  return null;
}

function pickString(flat: JsonMap, keys: string[]): string | null {
  for (const key of keys) {
    const value = flat[key];
    if (typeof value === "string" && value.trim()) return value.trim();
  }
  return null;
}

function powerKw(flat: JsonMap): number {
  const raw = pickNumber(flat, ["power", "tag_power", "Power", "power_kw"]);
  if (raw === null) return 0;
  if (Math.abs(raw) > 50) return Math.round(raw);
  return Math.round(raw * 1000);
}

function windMs(flat: JsonMap): number {
  const direct = pickNumber(flat, [
    "WindSpeed",
    "tag_windspd",
    "wind_speed",
    "windspeed",
    "wind_spd",
  ]);
  if (direct !== null) {
    // Values above ~40 are likely km/h from legacy paths.
    return +(direct > 40 ? direct / 3.6 : direct).toFixed(1);
  }
  return 0;
}

function parsePayload(value: unknown): JsonMap | null {
  if (value && typeof value === "object" && !Array.isArray(value)) {
    return value as JsonMap;
  }
  if (typeof value === "string") {
    try {
      const parsed = JSON.parse(value);
      if (parsed && typeof parsed === "object" && !Array.isArray(parsed)) {
        return parsed as JsonMap;
      }
    } catch {
      return null;
    }
  }
  return null;
}

function formatRowTime(ts: Date): { date: string; time: string } {
  return {
    date: `${ts.getFullYear()}-${pad2(ts.getMonth() + 1)}-${pad2(ts.getDate())}`,
    time: `${pad2(ts.getHours())}:${pad2(ts.getMinutes())}`,
  };
}

export function payloadToOpsRow(ts: Date, payload: JsonMap, topic = "telemetry"): OpsHistoryRow {
  const normalized = normalizeMqttPayload(payload, `windops/devices/x/${topic}`);
  const flat = normalized.flat;
  const rawStatus =
    pickString(flat, ["status", "tag_status", "Status", "raw_status"]) ?? "";
  const status = mapRawStatus(rawStatus);
  const { date, time } = formatRowTime(ts);

  return {
    id: ts.toISOString(),
    ts: ts.toISOString(),
    date,
    time,
    grpm: Math.round(pickNumber(flat, ["GRPM", "tag_grpm", "grpm"]) ?? 0),
    rrpm: +(pickNumber(flat, ["RRPM", "tag_rrpm", "rrpm"]) ?? 0).toFixed(1),
    wind_spd: windMs(flat),
    status,
    power: powerKw(flat),
    r_volt: +(pickNumber(flat, ["R_Vlt", "tag_r_volt", "r_volt", "R_VOLT"]) ?? 0).toFixed(1),
    y_volt: +(pickNumber(flat, ["Y_Vlt", "tag_y_volt", "y_volt", "Y_VOLT"]) ?? 0).toFixed(1),
    b_volt: +(pickNumber(flat, ["B_Vlt", "tag_b_volt", "b_volt", "B_VOLT"]) ?? 0).toFixed(1),
    r_cur: +(pickNumber(flat, ["R_Cur", "tag_r_cur", "r_cur", "R_CUR"]) ?? 0).toFixed(1),
    y_cur: +(pickNumber(flat, ["Y_Cur", "tag_y_cur", "y_cur", "Y_CUR"]) ?? 0).toFixed(1),
    b_cur: +(pickNumber(flat, ["B_Cur", "tag_b_cur", "b_cur", "B_CUR"]) ?? 0).toFixed(1),
    power_fact: +(pickNumber(flat, ["PF", "tag_pf", "power_fact", "Power_Fact"]) ?? 0).toFixed(3),
    freq: +(pickNumber(flat, ["Freq", "tag_freq", "freq", "Frequency"]) ?? 0).toFixed(2),
    ambt: +(pickNumber(flat, ["Ambient_Temp", "tag_amb_temp", "ambt", "ambient_temp"]) ?? 0).toFixed(
      1,
    ),
    nacel: +(pickNumber(flat, ["Nacel_Temp", "tag_nacel_temp", "nacel", "nacel_temp"]) ?? 0).toFixed(
      1,
    ),
    gear: +(pickNumber(flat, ["Gear_Temp", "tag_gear_temp", "gear"]) ?? 0).toFixed(1),
    gen1: +(pickNumber(flat, ["Gen1_Temp", "tag_gen1_temp", "gen1"]) ?? 0).toFixed(1),
    gen2: +(pickNumber(flat, ["Gen2_Temp", "tag_gen2_temp", "gen2"]) ?? 0).toFixed(1),
    bear: +(pickNumber(flat, ["Bear_Temp", "tag_bear_temp", "bear"]) ?? 0).toFixed(1),
    cntrl: +(pickNumber(flat, ["Ctrl_Temp", "tag_ctrl_temp", "cntrl"]) ?? 0).toFixed(1),
    hydr: +(pickNumber(flat, ["Hydr", "tag_hydr", "hydr"]) ?? 0).toFixed(1),
    gen0_kwh: Math.round(pickNumber(flat, ["Gen0_kWh", "tag_gen0_kwh", "gen0_kwh"]) ?? 0),
    gen1_kwh: Math.round(pickNumber(flat, ["Gen1_kWh", "tag_gen1_kwh", "gen1_kwh"]) ?? 0),
    gen2_kwh: Math.round(pickNumber(flat, ["Gen2_kWh", "tag_gen2_kwh", "gen2_kwh"]) ?? 0),
    total_kwh: Math.round(pickNumber(flat, ["Total_kWh", "tag_total_kwh", "total_kwh"]) ?? 0),
    total_hrs: Math.round(pickNumber(flat, ["Total_Hrs", "tag_total_hrs", "total_hrs"]) ?? 0),
    gen1_hrs: Math.round(pickNumber(flat, ["Gen1_Hrs", "tag_gen1_hrs", "gen1_hrs"]) ?? 0),
    gen2_hrs: Math.round(pickNumber(flat, ["Gen2_Hrs", "tag_gen2_hrs", "gen2_hrs"]) ?? 0),
    run_hrs: Math.round(pickNumber(flat, ["Run_Hrs", "tag_run_hrs", "run_hrs"]) ?? 0),
  };
}

type TelemetryEventRow = {
  time: Date | string;
  payload: unknown;
};

function parseEventTime(value: Date | string): Date {
  const ts = value instanceof Date ? value : new Date(value);
  return Number.isNaN(ts.getTime()) ? new Date() : ts;
}

function bucketStart(ts: Date, bucketMs: number): number {
  return Math.floor(ts.getTime() / bucketMs) * bucketMs;
}

function periodBucketStart(ts: Date, period: HistoryPeriod): number {
  const d = new Date(ts);
  if (period === "hourly") {
    d.setMinutes(0, 0, 0);
    return d.getTime();
  }
  if (period === "daily") {
    d.setHours(0, 0, 0, 0);
    return d.getTime();
  }
  if (period === "weekly") {
    d.setHours(0, 0, 0, 0);
    const day = d.getDay();
    const diff = day === 0 ? 6 : day - 1;
    d.setDate(d.getDate() - diff);
    return d.getTime();
  }
  d.setDate(1);
  d.setHours(0, 0, 0, 0);
  return d.getTime();
}

async function getTurbineImei(turbineId: number): Promise<string | null> {
  const { rows } = await query<{ imei: string | null }>(
    `SELECT imei FROM turbines WHERE id = $1 AND ${activeFilter()}`,
    [turbineId],
  );
  const imei = rows[0]?.imei?.trim();
  return imei || null;
}

async function fetchTelemetryEvents(
  imei: string,
  since: Date,
  limit = 10_000,
): Promise<TelemetryEventRow[]> {
  const { rows } = await query<TelemetryEventRow>(
    `SELECT time, payload
     FROM telemetry_events
     WHERE imei = $1
       AND message_type = 'telemetry'
       AND time >= $2
     ORDER BY time DESC
     LIMIT ${limit}`,
    [imei, since],
  );
  return rows;
}

function bucketLatestEvents(
  events: TelemetryEventRow[],
  bucketFn: (ts: Date) => number,
): OpsHistoryRow[] {
  const latestByBucket = new Map<number, OpsHistoryRow>();

  for (const event of events) {
    const ts = parseEventTime(event.time);
    const payload = parsePayload(event.payload);
    if (!payload) continue;

    const bucket = bucketFn(ts);
    if (latestByBucket.has(bucket)) continue;

    latestByBucket.set(bucket, payloadToOpsRow(ts, payload));
  }

  return [...latestByBucket.entries()]
    .sort((a, b) => b[0] - a[0])
    .map(([, row]) => row);
}

export async function getTurbineHistory(
  turbineId: number,
  period: HistoryPeriod,
): Promise<{ rows: OpsHistoryRow[]; imei: string | null }> {
  const imei = await getTurbineImei(turbineId);
  if (!imei) return { rows: [], imei: null };

  const since = new Date(Date.now() - PERIOD_WINDOW_MS[period]);
  const events = await fetchTelemetryEvents(imei, since);
  const rows = bucketLatestEvents(events, (ts) => periodBucketStart(ts, period));
  return { rows, imei };
}

export async function getTurbineSeries(
  turbineId: number,
  range: SeriesRange,
): Promise<{ points: SeriesPoint[]; imei: string | null }> {
  const imei = await getTurbineImei(turbineId);
  if (!imei) return { points: [], imei: null };

  const cfg = SERIES_CONFIG[range];
  const since = new Date(Date.now() - cfg.windowMs);
  const events = await fetchTelemetryEvents(imei, since);

  const latestByBucket = new Map<number, { mw: number; ts: number }>();
  for (const event of events) {
    const ts = parseEventTime(event.time);
    const payload = parsePayload(event.payload);
    if (!payload) continue;

    const bucket = bucketStart(ts, cfg.bucketMs);
    if (latestByBucket.has(bucket)) continue;

    const flat = normalizeMqttPayload(payload, "windops/devices/x/telemetry").flat;
    const kw = powerKw(flat);
    latestByBucket.set(bucket, { mw: +(kw / 1000).toFixed(3), ts: ts.getTime() });
  }

  const now = Date.now();
  const start = now - cfg.windowMs;
  const points: SeriesPoint[] = [];

  for (let bucket = bucketStart(new Date(start), cfg.bucketMs); bucket <= now; bucket += cfg.bucketMs) {
    const sample = latestByBucket.get(bucket);
    const ts = sample?.ts ?? bucket;
    points.push({
      label: cfg.formatLabel(new Date(ts)),
      mw: sample?.mw ?? 0,
      ts,
      live: bucket === bucketStart(new Date(now), cfg.bucketMs),
    });
  }

  return { points, imei };
}
