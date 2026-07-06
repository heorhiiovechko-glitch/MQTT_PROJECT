// Shared formatting helpers. Previously duplicated across data.ts,
// LiveCameraFeed, TurbineHoverCard, weather.tsx, reports.tsx, settings.tsx.

export const pad2 = (n: number): string => String(n).padStart(2, "0");

/** YYYY-MM-DD using local time. */
export function formatYMD(d: Date): string {
  return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
}

/** HH:MM using local time. */
export function formatHM(d: Date): string {
  return `${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
}

/** HH:00 using local time — handy for hourly-bucket labels. */
export function formatHourly(d: Date): string {
  return `${pad2(d.getHours())}:00`;
}

/** YYYY-MM-DD HH:MM:SS UTC — used by SCADA-style HUD overlays. */
export function formatUtcTimestamp(d: Date): string {
  return `${d.getUTCFullYear()}-${pad2(d.getUTCMonth() + 1)}-${pad2(
    d.getUTCDate(),
  )} ${pad2(d.getUTCHours())}:${pad2(d.getUTCMinutes())}:${pad2(d.getUTCSeconds())} UTC`;
}

/** Today as YYYY-MM-DD (local). */
export function isoToday(): string {
  return formatYMD(new Date());
}

/** N days ago as YYYY-MM-DD (local). */
export function isoDaysAgo(n: number): string {
  const d = new Date();
  d.setDate(d.getDate() - n);
  return formatYMD(d);
}

/** Human-readable byte count: 12.4 MB, 1.2 GB, etc. */
export function formatBytes(n: number): string {
  if (n < 1024) return `${n} B`;
  if (n < 1024 * 1024) return `${(n / 1024).toFixed(1)} KB`;
  if (n < 1024 * 1024 * 1024) return `${(n / (1024 * 1024)).toFixed(1)} MB`;
  return `${(n / (1024 * 1024 * 1024)).toFixed(2)} GB`;
}
