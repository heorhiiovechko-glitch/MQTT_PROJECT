// WindOps API client - used when VITE_WINDOPS_API_URL is set (Phase 1 live pipeline)
const base = import.meta.env.VITE_WINDOPS_API_URL?.replace(/\/$/, "");

export function hasWindopsApi(): boolean {
  return Boolean(base);
}

async function getJson<T>(path: string): Promise<T> {
  if (!base) throw new Error("WINDOPS API not configured");
  const res = await fetch(`${base}${path}`);
  if (!res.ok) throw new Error(`WINDOPS API ${path} failed: ${res.status}`);
  return res.json() as Promise<T>;
}

export const windopsApi = {
  turbines: () => getJson<unknown[]>("/api/turbines"),
  alarms: () => getJson<unknown[]>("/api/alarms"),
  maintenance: () => getJson<unknown[]>("/api/maintenance"),
  weather: () => getJson<unknown[]>("/api/weather"),
};
