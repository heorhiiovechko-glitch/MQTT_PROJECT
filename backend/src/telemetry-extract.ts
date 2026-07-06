type JsonMap = Record<string, unknown>;

function pickNumber(payload: JsonMap, keys: string[]): number | null {
  for (const key of keys) {
    const value = payload[key];
    if (value === undefined || value === null || value === "") continue;
    const n = Number(value);
    if (!Number.isNaN(n)) return n;
  }
  return null;
}

function pickString(payload: JsonMap, keys: string[]): string | null {
  for (const key of keys) {
    const value = payload[key];
    if (typeof value === "string" && value.trim()) return value.trim();
  }
  return null;
}

function toMw(power: number | null): number {
  if (power === null) return 0;
  if (Math.abs(power) > 50) return +(power / 1000).toFixed(3);
  return +power.toFixed(3);
}

export function extractMetrics(payload: JsonMap) {
  const rawStatus = pickString(payload, ["status", "tag_status", "Status"]) ?? "";
  const power = pickNumber(payload, ["power", "tag_power", "Power"]);
  const wind = pickNumber(payload, ["wind_speed", "windspeed", "WindSpeed", "tag_windspd"]);
  const rpm = pickNumber(payload, ["rrpm", "RRPM", "grpm", "GRPM", "tag_rrpm", "tag_grpm"]);
  const temperature = pickNumber(payload, ["ambient_temp", "Ambient_Temp", "nacel_temp", "gen1_temp", "tag_amb_temp"]);
  return { rawStatus, powerMw: toMw(power), windSpeed: wind ?? 0, rpm: rpm ? Math.round(rpm) : 0, temperature: temperature ?? 0 };
}

export function deviceIdFromTopic(topic: string): string | null {
  const parts = topic.split("/");
  if (parts.length >= 3 && parts[0] === "windops" && parts[1] === "devices") return parts[2];
  return null;
}
