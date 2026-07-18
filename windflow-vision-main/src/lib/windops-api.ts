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

async function putJson<T>(path: string, body: unknown): Promise<T> {
  if (!base) throw new Error("WINDOPS API not configured");
  const res = await fetch(`${base}${path}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error((err as { error?: string }).error ?? `WINDOPS API ${path} failed: ${res.status}`);
  }
  return res.json() as Promise<T>;
}

async function deleteJson<T>(path: string): Promise<T> {
  if (!base) throw new Error("WINDOPS API not configured");
  const res = await fetch(`${base}${path}`, { method: "DELETE" });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error((err as { error?: string }).error ?? `WINDOPS API ${path} failed: ${res.status}`);
  }
  return res.json() as Promise<T>;
}

export type TurbineCommand = "start" | "stop" | "reset" | "pause";

export type RegisterTurbineInput = {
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

export type UpdateTurbineInput = Partial<RegisterTurbineInput>;

export type RegisterTurbineResult = {
  ok: boolean;
  imei: string;
  mqttUsername: string;
  mqttPassword: string;
  mqttTopicTelemetry: string;
  mqttTopicEvents: string;
  emqxProvisioned: boolean;
  emqxError?: string;
};

export type DeleteTurbineResult = {
  ok: boolean;
  id: number;
  imei: string;
  emqxDeleted: boolean;
  emqxError?: string;
};

export const windopsApi = {
  turbines: () => getJson<unknown[]>("/api/turbines"),
  alarms: () => getJson<unknown[]>("/api/alarms"),
  maintenance: () => getJson<unknown[]>("/api/maintenance"),
  weather: () => getJson<unknown[]>("/api/weather"),
  commandLog: () => getJson<unknown[]>("/api/command-log"),
  registerTurbine: (body: RegisterTurbineInput) =>
    postJson<RegisterTurbineResult>("/api/admin/turbines", body),
  updateTurbine: (id: number, body: UpdateTurbineInput) =>
    putJson<RegisterTurbineResult>(`/api/admin/turbines/${id}`, body),
  deleteTurbine: (id: number) => deleteJson<DeleteTurbineResult>(`/api/admin/turbines/${id}`),
  sendCommand: (imei: string, command: TurbineCommand, requestedBy?: string) =>
    postJson<Record<string, unknown>>(`/api/turbines/${encodeURIComponent(imei)}/command`, {
      command,
      requestedBy,
    }),
  turbineHistory: (id: number, period: "hourly" | "daily" | "weekly" | "monthly") =>
    getJson<{ period: string; imei: string | null; rows: unknown[] }>(
      `/api/turbines/${id}/history?period=${period}`,
    ),
  turbineSeries: (id: number, range: "1h" | "24h" | "7d" | "30d") =>
    getJson<{
      range: string;
      imei: string | null;
      points: { label: string; mw: number; ts: number; live: boolean }[];
    }>(`/api/turbines/${id}/series?range=${range}`),
};
