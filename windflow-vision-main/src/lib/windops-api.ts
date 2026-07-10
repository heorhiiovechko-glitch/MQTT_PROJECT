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

async function postJson<T>(path: string, body: unknown): Promise<T> {
  if (!base) throw new Error("WINDOPS API not configured");
  const res = await fetch(`${base}${path}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error((err as { error?: string }).error ?? `WINDOPS API ${path} failed: ${res.status}`);
  }
  return res.json() as Promise<T>;
}

export type TurbineCommand = "start" | "stop" | "reset" | "pause";

export const windopsApi = {
  turbines: () => getJson<unknown[]>("/api/turbines"),
  alarms: () => getJson<unknown[]>("/api/alarms"),
  maintenance: () => getJson<unknown[]>("/api/maintenance"),
  weather: () => getJson<unknown[]>("/api/weather"),
  commandLog: () => getJson<unknown[]>("/api/command-log"),
  sendCommand: (imei: string, command: TurbineCommand, requestedBy?: string) =>
    postJson<Record<string, unknown>>(`/api/turbines/${encodeURIComponent(imei)}/command`, {
      command,
      requestedBy,
    }),
};
