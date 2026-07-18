import { useQuery, keepPreviousData } from "@tanstack/react-query";
import { useEffect, useMemo, useState } from "react";
import { supabase } from "@/integrations/supabase/client";
import { pad2 } from "@/lib/format";
import { hasWindopsApi, windopsApi } from "@/lib/windops-api";

// ---- Live heartbeat --------------------------------------------------------
// Every page that reads fleet data shares the SAME React Query cache entry
// (keyed by a stable key), so they are automatically in sync — no per-page
// timers, no key churn. The live drift is a pure function of wall-clock time:
// `currentTick()` advances once every TICK_MS, and a background
// `refetchInterval` re-runs the queryFn on that cadence. Because the key is
// stable and we keep previous data, a refetch never flips the query back into
// a loading state — which is what was causing the whole-page flicker.
const TICK_MS = 8_000;

/** Monotonic integer that advances once per TICK_MS. Same value everywhere. */
function currentTick(): number {
  return Math.floor(Date.now() / TICK_MS);
}

export type Turbine = {
  id: number;
  name: string;
  status: "online" | "offline" | "standby" | "maintenance";
  power_mw: number;
  wind_speed: number;
  capacity_mw: number;
  rpm: number;
  temperature: number;
  lat: number;
  lng: number;
  model: string;
  installed_at: string;
  imei?: string | null;
  model_type?: number;
  raw_status?: string | null;
  last_seen_at?: string | null;
  id_number?: string | null;
  mqtt_username?: string | null;
  emqx_registered?: boolean;
  mqtt_connected?: boolean;
  live_status?: "online" | "offline";
};

export type Alarm = {
  id: string;
  turbine_id: number | null;
  severity: "critical" | "warning" | "info";
  title: string;
  message: string;
  acknowledged: boolean;
  created_at: string;
};

export type MaintenanceTask = {
  id: string;
  turbine_id: number | null;
  task: string;
  status: "scheduled" | "in_progress" | "completed" | "critical";
  technician: string | null;
  scheduled_for: string;
};

export type WeatherDay = {
  id: number;
  forecast_date: string;
  temperature: number;
  wind_speed: number;
  wind_direction: string;
  humidity: number;
  pressure: number;
  condition: string;
  expected_energy_mwh: number;
};

const num = <T extends Record<string, any>>(row: T, keys: (keyof T)[]) => {
  const out: any = { ...row };
  keys.forEach((k) => (out[k] = Number(row[k])));
  return out;
};

export const useTurbines = () =>
  useQuery({
    // STABLE key — every consumer shares one cache entry and stays in sync.
    queryKey: ["turbines"],
    queryFn: async (): Promise<Turbine[]> => {
      const tick = currentTick();
      try {
        if (hasWindopsApi()) {
          const rows = (await windopsApi.turbines()) as any[];
          return rows
            .map((r) =>
              num(r, ["id", "power_mw", "wind_speed", "capacity_mw", "rpm", "temperature", "lat", "lng", "model_type"]),
            )
            .map((t) => ({
              ...t,
              status: t.live_status ?? t.status,
              installed_at: t.installed_at?.slice?.(0, 10) ?? t.installed_at,
            }));
        }

        const { data, error } = await supabase
          .from("turbines" as any)
          .select("*")
          .order("id");
        if (error) throw error;
        const rows = (data as any[]).map((r) =>
          num(r, ["id", "power_mw", "wind_speed", "capacity_mw", "rpm", "temperature", "lat", "lng"]),
        );
        const inIndia = (t: Turbine) =>
          t.lat >= 7 && t.lat <= 10 && t.lng >= 76 && t.lng <= 79;
        const valid = rows.filter(inIndia);
        if (valid.length === 0) return generateDemoTurbines(undefined, tick);
        return valid.map((t) => applyTick(t, tick));
      } catch {
        return generateDemoTurbines(undefined, tick);
      }
    },
    // Poll on the heartbeat — background refetch, so isLoading stays false and
    // the previous data stays on screen until the new data resolves.
    refetchInterval: TICK_MS,
    placeholderData: keepPreviousData,
    staleTime: TICK_MS - 500,
    refetchOnWindowFocus: false,
  });

// Gentle, deterministic perturbation around each turbine's baseline so the
// numbers across pages move together as the tick advances. Status doesn't
// flip on every beat — only every ~10 ticks — so the dashboard counts stay
// visually stable while telemetry numbers breathe.
function applyTick(t: Turbine, tick: number): Turbine {
  if (t.status !== "online") {
    return { ...t, power_mw: 0, rpm: 0 };
  }
  // Two slow sine waves with a turbine-specific phase so neighbouring
  // turbines don't all swing identically.
  const phase = (t.id * 0.137) % (Math.PI * 2);
  const swell = Math.sin(tick * 0.25 + phase) * 0.06; // ±6% load swell
  const gust = Math.sin(tick * 0.9 + phase * 2.1) * 0.04; // ±4% short gust
  const factor = 1 + swell + gust;
  const power_mw = +Math.max(0, Math.min(t.capacity_mw, t.power_mw * factor)).toFixed(2);
  const wind_speed = +Math.max(0, t.wind_speed * (1 + swell * 0.8)).toFixed(1);
  const rpm = Math.max(
    0,
    Math.round(t.rpm * (1 + swell * 0.3)),
  );
  const temperature = +(t.temperature + Math.sin(tick * 0.18 + phase) * 0.5).toFixed(1);
  return { ...t, power_mw, wind_speed, rpm, temperature };
}

export const useAlarms = () =>
  useQuery({
    queryKey: ["alarms"],
    queryFn: async (): Promise<Alarm[]> => {
      try {
        if (hasWindopsApi()) return (await windopsApi.alarms()) as Alarm[];
        const { data, error } = await supabase
          .from("alarms" as any)
          .select("*")
          .order("created_at", { ascending: false });
        if (error) throw error;
        return data as any;
      } catch {
        return [];
      }
    },
    // ~32 s background refresh; previous list stays put until new data lands.
    refetchInterval: TICK_MS * 4,
    placeholderData: keepPreviousData,
    staleTime: TICK_MS * 4,
    refetchOnWindowFocus: false,
  });

export const useMaintenance = () =>
  useQuery({
    queryKey: ["maintenance"],
    queryFn: async (): Promise<MaintenanceTask[]> => {
      try {
        if (hasWindopsApi()) return (await windopsApi.maintenance()) as MaintenanceTask[];
        const { data, error } = await supabase
          .from("maintenance_tasks" as any)
          .select("*")
          .order("scheduled_for");
        if (error) throw error;
        return data as any;
      } catch {
        return [];
      }
    },
    refetchInterval: TICK_MS * 4,
    placeholderData: keepPreviousData,
    staleTime: TICK_MS * 4,
    refetchOnWindowFocus: false,
  });

export const useWeather = () =>
  useQuery({
    queryKey: ["weather"],
    queryFn: async (): Promise<WeatherDay[]> => {
      try {
        if (hasWindopsApi()) {
          return ((await windopsApi.weather()) as any[]).map((r) =>
            num(r, ["temperature", "wind_speed", "humidity", "pressure", "expected_energy_mwh"]),
          );
        }
        const { data, error } = await supabase
          .from("weather_forecast" as any)
          .select("*")
          .order("forecast_date");
        if (error) throw error;
        return (data as any[]).map((r) =>
          num(r, ["temperature", "wind_speed", "humidity", "pressure", "expected_energy_mwh"]),
        );
      } catch {
        return [];
      }
    },
    refetchInterval: 120_000,
    staleTime: 120_000,
  });

// Deterministic pseudo-random 0..1 from an integer seed.
function seededRandom(seed: number): number {
  let t = (seed | 0) ^ 0x9e3779b9;
  t = (t ^ 61) ^ (t >>> 16);
  t = t + (t << 3);
  t = t ^ (t >>> 4);
  t = Math.imul(t, 0x27d4eb2d);
  t = t ^ (t >>> 15);
  return ((t >>> 0) % 10000) / 10000;
}

// ---- Regions ---------------------------------------------------------------
// Tamil Nadu's southern wind corridor hosts several physically separate farm
// clusters. The overview map uses these as preset views; the dropdown filters
// the marker list to the selected region.

export type Region = {
  id: string;
  name: string;
  short: string;
  lat: number;
  lng: number;
  zoom: number;
  /** Brand colour used for the dot in the selector and the map halo. */
  color: string;
  /** Approximate cluster radius in metres — used to draw the halo on the map. */
  radiusM: number;
};

export const REGIONS: Region[] = [
  {
    id: "kannupothai",
    name: "Kannupothai Wind Farm",
    short: "Kannupothai",
    lat: 8.4,
    lng: 77.65,
    zoom: 13,
    color: "#0D9488",
    radiusM: 6000,
  },
  {
    id: "muppandal",
    name: "Muppandal Wind Farm",
    short: "Muppandal",
    lat: 8.25,
    lng: 77.55,
    zoom: 13,
    color: "#7C3AED",
    radiusM: 6000,
  },
  {
    id: "aralvaymozhi",
    name: "Aralvaymozhi Pass",
    short: "Aralvaymozhi",
    lat: 8.35,
    lng: 77.45,
    zoom: 13,
    color: "#0EA5E9",
    radiusM: 6000,
  },
];

export const ALL_REGIONS_ID = "all";

// Lookup a region's brand colour by id; falls back to a neutral grey.
export function regionColor(id: string): string {
  return REGIONS.find((r) => r.id === id)?.color ?? "#64748B";
}

export function regionForCoords(lat: number, lng: number): Region {
  let best = REGIONS[0];
  let bestD = Number.POSITIVE_INFINITY;
  for (const r of REGIONS) {
    const dy = r.lat - lat;
    const dx = r.lng - lng;
    const d = dy * dy + dx * dx;
    if (d < bestD) {
      bestD = d;
      best = r;
    }
  }
  return best;
}

// Fallback demo turbines arranged in realistic wind-farm grids around the
// three regions in the Radhapuram / Panagudi corridor (used when the DB is
// empty). Rotated ~25° so rows are roughly perpendicular to the prevailing
// southwesterly winds.
export const KANNUPOTHAI = { lat: 8.4, lng: 77.65 };

// Production target — ~1 000 generators split evenly across the three
// regions. Rendering all of them as individual markers would tank low-zoom
// performance, so the map uses pixel-grid clustering: a single pin per
// region at the overview level, individual location markers once the user
// zooms in.
export const DEFAULT_DEMO_COUNT = 999;

export function generateDemoTurbines(
  n: number | undefined = DEFAULT_DEMO_COUNT,
  tick = 0,
): Turbine[] {
  n ??= DEFAULT_DEMO_COUNT;
  // Split the fleet across the three regions with deterministic-but-uneven
  // weights so the visualisation looks like a real-world distribution rather
  // than an even round-robin. Weights sum to 1; counts always total n.
  const weights = REGIONS.map((_, i) => 0.55 + seededRandom((i + 1) * 911) * 0.9);
  const wSum = weights.reduce((a, b) => a + b, 0);
  const perRegion = weights.map((w) => Math.floor((w / wSum) * n));
  // Fix rounding drift so the totals match exactly.
  let drift = n - perRegion.reduce((a, b) => a + b, 0);
  for (let i = 0; drift > 0; i = (i + 1) % perRegion.length, drift--) {
    perRegion[i]++;
  }

  const statusPool: Turbine["status"][] = [
    "online", "online", "online", "online", "online",
    "online", "online", "online", "standby", "maintenance",
  ];

  // Convert each region's radius (in metres) to a degree-radius. 1° latitude
  // ≈ 111 km; longitude shrinks with cos(lat). We scatter inside ~0.85 R so
  // turbines stay inside the visual halo.
  const turbines: Turbine[] = [];
  let id = 1;
  for (let regionIdx = 0; regionIdx < REGIONS.length; regionIdx++) {
    const region = REGIONS[regionIdx];
    const count = perRegion[regionIdx];
    const radiusDeg = (region.radiusM * 0.85) / 111_000; // ~degrees
    const lngScale = 1 / Math.cos((region.lat * Math.PI) / 180);

    for (let k = 0; k < count; k++) {
      const seed = id;
      // Uniform sample inside the disc: sqrt(u) makes the radial CDF flat so
      // points don't bunch up at the centre. theta is a uniform angle.
      const u = seededRandom(seed * 17 + regionIdx * 3);
      const v = seededRandom(seed * 53 + regionIdx * 7);
      const radius = Math.sqrt(u) * radiusDeg;
      const theta = v * 2 * Math.PI;
      const lat = +(region.lat + radius * Math.sin(theta)).toFixed(5);
      const lng = +(region.lng + radius * Math.cos(theta) * lngScale).toFixed(5);

      const status = statusPool[Math.floor(seededRandom(seed * 31) * statusPool.length)];
      const isProducing = status === "online";
      const base: Turbine = {
        id,
        name: `Turbine ${String(id).padStart(4, "0")}`,
        status,
        power_mw: isProducing ? +(2.5 + seededRandom(seed * 7) * 1.0).toFixed(2) : 0,
        capacity_mw: 3.5,
        wind_speed: +(14 + seededRandom(seed * 11) * 10).toFixed(1),
        rpm: isProducing ? 12 + Math.floor(seededRandom(seed * 13) * 6) : 0,
        temperature: +(16 + seededRandom(seed * 19) * 6).toFixed(1),
        lat,
        lng,
        model: "Vestas V150",
        installed_at: "2022-03-15",
      };
      turbines.push(tick > 0 ? applyTick(base, tick) : base);
      id++;
    }
  }
  return turbines;
}

// ---- Generator list enrichment ---------------------------------------------
// The on-disk Turbine schema only has raw telemetry. The list view needs a few
// extra fields (HTSC, feeder, location, GAD, performance %) which we derive
// deterministically from the turbine id + current time so the values stay
// stable across renders.

const HTSC_POOL = ["HTSC-A1", "HTSC-A2", "HTSC-B1", "HTSC-B2"];
const LOC_POOL = ["Sector N", "Sector S", "Sector E", "Sector W"];
const FDR_POOL = ["FDR-11", "FDR-12", "FDR-13", "FDR-14", "FDR-15"];

export type EnrichedTurbine = Turbine & {
  device: string;
  htsc: string;
  location: string;
  feeder: string;
  date: string;
  time: string;
  wind_ms: number;
  power_kw: number;
  gad_kwh: number;
  performance_pct: number;
};

export function enrichTurbine(t: Turbine, now: Date = new Date()): EnrichedTurbine {
  const startOfDay = new Date(now.getFullYear(), now.getMonth(), now.getDate());
  const hoursElapsed = (now.getTime() - startOfDay.getTime()) / 3.6e6;
  const idx = t.id - 1;
  const cap_kw = t.capacity_mw * 1000;
  // GAD = generated active daily — power_mw × kW conv × hours so far × ~88% eff
  const gad = Math.max(
    0,
    Math.round(cap_kw * (t.power_mw / Math.max(t.capacity_mw, 0.01)) * hoursElapsed * 0.88),
  );
  return {
    ...t,
    device: t.name,
    htsc: HTSC_POOL[idx % HTSC_POOL.length],
    location: LOC_POOL[idx % LOC_POOL.length],
    feeder: FDR_POOL[idx % FDR_POOL.length],
    date: `${now.getFullYear()}-${pad2(now.getMonth() + 1)}-${pad2(now.getDate())}`,
    time: `${pad2(now.getHours())}:${pad2(now.getMinutes())}`,
    wind_ms: +(t.wind_speed / 3.6).toFixed(1),
    power_kw: Math.round(t.power_mw * 1000),
    gad_kwh: gad,
    performance_pct: Math.round((t.power_mw / Math.max(t.capacity_mw, 0.01)) * 100),
  };
}

// ---- Operational timeline (detail page) -----------------------------------
// 29-column SCADA-style snapshot rows for hourly / daily / weekly / monthly
// views on the turbine detail page. Deterministic per (turbine.id, period, slot).

export type OpsPeriod = "hourly" | "daily" | "weekly" | "monthly";

export type OpsRow = {
  id: string;
  ts: Date | string;
  date: string;
  time: string;
  grpm: number;
  rrpm: number;
  wind_spd: number;
  status: Turbine["status"];
  power: number; // kW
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

const PERIOD_COUNTS: Record<OpsPeriod, number> = {
  hourly: 24,
  daily: 30,
  weekly: 26,
  monthly: 12,
};

function timeForSlot(period: OpsPeriod, slotsBack: number, now: Date): Date {
  const d = new Date(now);
  if (period === "hourly") {
    d.setHours(d.getHours() - slotsBack, 0, 0, 0);
  } else if (period === "daily") {
    d.setDate(d.getDate() - slotsBack);
    d.setHours(23, 59, 0, 0);
  } else if (period === "weekly") {
    d.setDate(d.getDate() - slotsBack * 7);
    d.setHours(23, 59, 0, 0);
  } else {
    d.setMonth(d.getMonth() - slotsBack);
    d.setDate(28);
    d.setHours(23, 59, 0, 0);
  }
  return d;
}

export function generateOpsTimeline(
  turbine: Turbine,
  period: OpsPeriod,
  now: Date = new Date(),
): OpsRow[] {
  const n = PERIOD_COUNTS[period];
  const cap_kw = turbine.capacity_mw * 1000;
  // Lifetime baselines so cumulative columns look credible.
  let totalKwh = 14_500_000 + turbine.id * 12_000;
  let totalHrs = 10_500 + turbine.id * 80;

  const rows: OpsRow[] = [];
  // Iterate oldest -> newest so cumulative totals grow correctly.
  for (let slot = n - 1; slot >= 0; slot--) {
    const r = (k: number) => seededRandom(turbine.id * 1031 + slot * 17 + k * 7);

    let load = 0.32 + r(1) * 0.55;
    let status: Turbine["status"] = "online";
    if (r(2) > 0.96) status = "standby";
    if (turbine.status === "maintenance" && slot < 3) status = "maintenance";
    if (status !== "online") load = 0;

    const power = Math.round(cap_kw * load);
    const wind_spd = +(8 + load * 12 + (r(3) - 0.5) * 1.5).toFixed(1);
    const grpm = status === "online" ? Math.round(1500 + load * 250) : 0;
    const rrpm = status === "online" ? +(11 + load * 6).toFixed(1) : 0;

    const vbase = 690;
    const r_volt = +(vbase + (r(4) - 0.5) * 4).toFixed(1);
    const y_volt = +(vbase + (r(5) - 0.5) * 4).toFixed(1);
    const b_volt = +(vbase + (r(6) - 0.5) * 4).toFixed(1);

    const i_base = status === "online" ? (power / vbase / 1.732) * 1.05 : 0;
    const r_cur = +(i_base + (r(7) - 0.5) * 6).toFixed(1);
    const y_cur = +(i_base + (r(8) - 0.5) * 6).toFixed(1);
    const b_cur = +(i_base + (r(9) - 0.5) * 6).toFixed(1);

    const power_fact = +(0.93 + r(10) * 0.06).toFixed(3);
    const freq = +(50 + (r(11) - 0.5) * 0.18).toFixed(2);

    const ambt = +(22 + r(12) * 12).toFixed(1);
    const nacel = +(ambt + 6 + load * 10).toFixed(1);
    const gear = +(45 + load * 23).toFixed(1);
    const gen1 = +(50 + load * 26).toFixed(1);
    const gen2 = +(50 + load * 26).toFixed(1);
    const bear = +(40 + load * 18).toFixed(1);
    const cntrl = +(28 + load * 7).toFixed(1);
    const hydr = +(40 + load * 12).toFixed(1);

    const hoursContrib =
      status === "online"
        ? period === "hourly"
          ? 1
          : period === "daily"
            ? 22
            : period === "weekly"
              ? 150
              : 640
        : 0;
    const kwhContrib = power * hoursContrib;
    totalKwh += kwhContrib;
    totalHrs += hoursContrib;

    const ts = timeForSlot(period, slot, now);

    rows.push({
      id: `${turbine.id}-${period}-${slot}`,
      ts,
      date: `${ts.getFullYear()}-${pad2(ts.getMonth() + 1)}-${pad2(ts.getDate())}`,
      time:
        period === "hourly"
          ? `${pad2(ts.getHours())}:00`
          : `${pad2(ts.getHours())}:${pad2(ts.getMinutes())}`,
      grpm,
      rrpm,
      wind_spd,
      status,
      power,
      r_volt,
      y_volt,
      b_volt,
      r_cur,
      y_cur,
      b_cur,
      power_fact,
      freq,
      ambt,
      nacel,
      gear,
      gen1,
      gen2,
      bear,
      cntrl,
      hydr,
      gen0_kwh: Math.round(totalKwh * 0.04),
      gen1_kwh: Math.round(totalKwh * 0.48),
      gen2_kwh: Math.round(totalKwh * 0.48),
      total_kwh: Math.round(totalKwh),
      total_hrs: Math.round(totalHrs),
      gen1_hrs: Math.round(totalHrs * 0.49),
      gen2_hrs: Math.round(totalHrs * 0.49),
      run_hrs: Math.round(totalHrs),
    });
  }

  return rows.reverse(); // newest first for the table
}

export function useTurbineHistory(turbineId: number, period: OpsPeriod) {
  return useQuery({
    queryKey: ["turbine-history", turbineId, period],
    queryFn: async (): Promise<OpsRow[]> => {
      if (!hasWindopsApi()) return [];
      const result = await windopsApi.turbineHistory(turbineId, period);
      return (result.rows as OpsRow[]).map((row) => ({
        ...row,
        ts: row.ts,
        status: row.status as Turbine["status"],
      }));
    },
    enabled: hasWindopsApi() && turbineId > 0,
    refetchInterval: TICK_MS,
    placeholderData: keepPreviousData,
  });
}

export function useTurbineSeries(turbineId: number, rangeId: RangeId, currentPowerMw: number) {
  const query = useQuery({
    queryKey: ["turbine-series", turbineId, rangeId],
    queryFn: async (): Promise<FleetSeriesPoint[]> => {
      if (!hasWindopsApi()) return [];
      const result = await windopsApi.turbineSeries(turbineId, rangeId);
      return result.points;
    },
    enabled: hasWindopsApi() && turbineId > 0,
    refetchInterval: TICK_MS,
    placeholderData: keepPreviousData,
  });

  return useMemo(() => {
    const points = query.data ?? [];
    if (points.length === 0) return points;
    const tailIdx = points.length - 1;
    const tail = points[tailIdx];
    const patched = points.slice();
    patched[tailIdx] = {
      ...tail,
      mw: +currentPowerMw.toFixed(3),
      live: true,
    };
    return patched;
  }, [query.data, currentPowerMw]);
}

// Generate a smooth power-output time series for the chart (synthetic but realistic).
// Noise is deterministic (seeded by index + peak) so SSR and client hydration agree.
export function generatePowerSeries(points = 24, peak = 90) {
  const out: { hour: string; mw: number }[] = [];
  for (let i = 0; i < points; i++) {
    const hour = `${i.toString().padStart(2, "0")}:00`;
    const wave = Math.sin((i / points) * Math.PI * 1.4) * peak * 0.7 + peak * 0.35;
    const noise = (Math.sin(i * 12.9898 + peak * 78.233) * 43758.5453 % 1) * 8 - 4;
    out.push({ hour, mw: Math.max(20, +(wave + noise).toFixed(1)) });
  }
  return out;
}

// Sum power output across a turbine list (MW).
export function totalPower(turbines: Turbine[]): number {
  return turbines.reduce((s, t) => s + Number(t.power_mw || 0), 0);
}

// Sum installed capacity across a turbine list (MW).
export function totalCapacity(turbines: Turbine[]): number {
  return turbines.reduce((s, t) => s + Number(t.capacity_mw || 0), 0);
}

// Energy produced so far today (MWh), assuming the current output has been
// roughly stable since midnight scaled by an 88% production efficiency.
// A real backend would store hourly totals; this is the closest stand-in.
export function energyTodayMwh(power: number, now: Date = new Date()): number {
  const hoursElapsed =
    (now.getTime() -
      new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime()) /
    3.6e6;
  return +(power * hoursElapsed * 0.88).toFixed(1);
}

// Average wholesale wind tariff used to estimate revenue (USD per MWh).
// Tweak in one place if pricing assumptions change.
export const TARIFF_USD_PER_MWH = 128;

// ---- Fleet metrics (shared across every page) -----------------------------
// The single canonical place pages get fleet aggregates from. Every page that
// renders summary numbers (overview, energy, performance, alarms, weather)
// calls useFleetMetrics(turbines) — guarantees the same answer.

export type FleetMetrics = {
  total: number;
  online: number;
  standby: number;
  maintenance: number;
  offline: number;
  power: number;
  capacity: number;
  powerStr: string;
  onlinePct: number;
  capFactor: number;
  energyMwh: number;
  revenueUsd: number;
  availability: number;
};

export function computeFleetMetrics(turbines: Turbine[]): FleetMetrics {
  const total = turbines.length;
  let online = 0,
    standby = 0,
    maintenance = 0,
    offline = 0;
  for (const t of turbines) {
    if (t.status === "online") online++;
    else if (t.status === "standby") standby++;
    else if (t.status === "maintenance") maintenance++;
    else if (t.status === "offline") offline++;
  }
  const power = totalPower(turbines);
  const capacity = totalCapacity(turbines);
  const energy = energyTodayMwh(power);
  return {
    total,
    online,
    standby,
    maintenance,
    offline,
    power,
    capacity,
    powerStr: power.toFixed(1),
    onlinePct: total ? Math.round((online / total) * 100) : 0,
    capFactor: capacity ? Math.round((power / capacity) * 100) : 0,
    energyMwh: energy,
    revenueUsd: Math.round(energy * TARIFF_USD_PER_MWH),
    availability:
      total > 0
        ? Math.round(((total - offline) / total) * 100)
        : 0,
  };
}

// ---- Time-range / interval controls ---------------------------------------
// Used by the trend charts so a user can drill from "live" (1 h, 1 min ticks)
// down to "month" (30 d, 1 d ticks). The hook reuses the deterministic
// `generatePowerSeries` curve, scaling its amplitude to the current fleet
// power and re-bucketing into the requested cadence.

export type RangeId = "1h" | "24h" | "7d" | "30d";

export type RangeConfig = {
  id: RangeId;
  label: string;
  points: number;
  intervalMs: number;
  /** Human-readable interval shown next to the chart caption. */
  interval: string;
  /** Formatter for axis labels. */
  formatLabel: (d: Date) => string;
};

export const RANGES: Record<RangeId, RangeConfig> = {
  "1h": {
    id: "1h",
    label: "1 h",
    points: 60,
    intervalMs: 60_000, // 1 minute per tick
    interval: "1-minute",
    formatLabel: (d) => `${pad2(d.getHours())}:${pad2(d.getMinutes())}`,
  },
  "24h": {
    id: "24h",
    label: "24 h",
    points: 96,
    intervalMs: 15 * 60_000, // 15 minutes per tick
    interval: "15-minute",
    formatLabel: (d) => `${pad2(d.getHours())}:${pad2(d.getMinutes())}`,
  },
  "7d": {
    id: "7d",
    label: "7 d",
    points: 168,
    intervalMs: 60 * 60_000, // 1 hour per tick
    interval: "1-hour",
    formatLabel: (d) =>
      `${d.toLocaleDateString("en-US", { weekday: "short" })} ${pad2(d.getHours())}h`,
  },
  "30d": {
    id: "30d",
    label: "30 d",
    points: 30,
    intervalMs: 24 * 60 * 60_000, // 1 day per tick
    interval: "1-day",
    formatLabel: (d) =>
      d.toLocaleDateString("en-US", { month: "short", day: "numeric" }),
  },
};

export type FleetSeriesPoint = {
  label: string;
  mw: number;
  ts: number;
  live: boolean;
};

// Returns a deterministic series for the requested range with the most recent
// point updated live to reflect the current fleet power.
export function useFleetSeries(
  currentPower: number,
  rangeId: RangeId,
): FleetSeriesPoint[] {
  const cfg = RANGES[rangeId];

  // Recompute the historical baseline whenever range or peak shifts. Tail is
  // updated live without rebuilding the whole array.
  const baseline = useMemo(() => {
    const peak = Math.max(currentPower, 40);
    const now = Date.now();
    const out: FleetSeriesPoint[] = [];
    for (let i = 0; i < cfg.points; i++) {
      const slot = cfg.points - 1 - i;
      const ts = now - slot * cfg.intervalMs;
      // Realistic daily diurnal pattern scaled to the current peak.
      const hourOfDay = ((new Date(ts).getHours() + new Date(ts).getMinutes() / 60) / 24) * Math.PI * 2;
      const diurnal = Math.sin(hourOfDay - Math.PI / 2) * 0.25 + 0.75;
      const noise = (seededRandom(i * 991 + cfg.points) - 0.5) * 0.08;
      const mw = Math.max(0, peak * (diurnal + noise));
      out.push({
        label: cfg.formatLabel(new Date(ts)),
        mw: +mw.toFixed(1),
        ts,
        live: false,
      });
    }
    return out;
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [rangeId, Math.round(currentPower)]);

  const [series, setSeries] = useState<FleetSeriesPoint[]>(baseline);
  useEffect(() => {
    setSeries(baseline);
  }, [baseline]);

  // Patch the tail every render so the line tracks live fleet power without
  // waiting for the next bucket boundary.
  return useMemo(() => {
    if (series.length === 0) return series;
    const tailIdx = series.length - 1;
    const tail = series[tailIdx];
    const next: FleetSeriesPoint = {
      ...tail,
      mw: +currentPower.toFixed(1),
      live: true,
    };
    const patched = series.slice();
    patched[tailIdx] = next;
    return patched;
  }, [series, currentPower]);
}
