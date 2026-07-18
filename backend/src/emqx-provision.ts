import { config } from "./config.js";

const AUTH_ID = encodeURIComponent("password_based:built_in_database");

async function emqxLogin(): Promise<string | null> {
  if (!config.emqxApiUrl || !config.emqxAdminUser || !config.emqxAdminPass) return null;

  const res = await fetch(`${config.emqxApiUrl}/api/v5/login`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify({
      username: config.emqxAdminUser,
      password: config.emqxAdminPass,
    }),
  });
  if (!res.ok) {
    console.warn("[emqx] login failed", res.status, await res.text().catch(() => ""));
    return null;
  }
  const data = (await res.json()) as { token?: string };
  return data.token ?? null;
}

async function emqxApi(
  token: string,
  method: string,
  path: string,
  body?: Record<string, unknown>,
): Promise<Response> {
  return fetch(`${config.emqxApiUrl}${path}`, {
    method,
    headers: {
      authorization: `Bearer ${token}`,
      "content-type": "application/json",
    },
    body: body ? JSON.stringify(body) : undefined,
  });
}

export function deviceMqttUsername(imei: string): string {
  return `device_${imei}`;
}

export function defaultDevicePassword(name: string): string {
  const slug = name.replace(/[^a-zA-Z0-9]/g, "").toUpperCase().slice(0, 12) || "DEVICE";
  return `WindOps_${slug}_2026!`;
}

export async function provisionEmqxDeviceUser(
  imei: string,
  password: string,
): Promise<{ ok: boolean; error?: string }> {
  const token = await emqxLogin();
  if (!token) {
    return { ok: false, error: "EMQX admin API not configured or login failed" };
  }

  const userId = deviceMqttUsername(imei);
  const createRes = await emqxApi(token, "POST", `/api/v5/authentication/${AUTH_ID}/users`, {
    user_id: userId,
    password,
  });

  if (createRes.ok) {
    console.log(`[emqx] created user ${userId}`);
    return { ok: true };
  }

  const createBody = await createRes.text();
  if (createRes.status === 409 || createBody.includes("ALREADY_EXISTS")) {
    const updateRes = await emqxApi(
      token,
      "PUT",
      `/api/v5/authentication/${AUTH_ID}/users/${encodeURIComponent(userId)}`,
      { password },
    );
    if (updateRes.ok) {
      console.log(`[emqx] updated password for ${userId}`);
      return { ok: true };
    }
    return { ok: false, error: `EMQX update failed: ${updateRes.status} ${await updateRes.text()}` };
  }

  return { ok: false, error: `EMQX create failed: ${createRes.status} ${createBody}` };
}

export async function deleteEmqxDeviceUser(imei: string): Promise<{ ok: boolean; error?: string }> {
  const token = await emqxLogin();
  if (!token) {
    return { ok: false, error: "EMQX admin API not configured or login failed" };
  }

  const userId = deviceMqttUsername(imei);
  const res = await emqxApi(
    token,
    "DELETE",
    `/api/v5/authentication/${AUTH_ID}/users/${encodeURIComponent(userId)}`,
  );

  if (res.ok || res.status === 404) return { ok: true };
  return { ok: false, error: `EMQX delete failed: ${res.status} ${await res.text()}` };
}

export async function isEmqxUserRegistered(imei: string): Promise<boolean> {
  const token = await emqxLogin();
  if (!token) return false;

  const userId = encodeURIComponent(deviceMqttUsername(imei));
  const res = await emqxApi(token, "GET", `/api/v5/authentication/${AUTH_ID}/users/${userId}`);
  return res.ok;
}

/** MQTT usernames with an active session on the broker. */
export async function listEmqxConnectedUsernames(): Promise<Set<string>> {
  const connected = new Set<string>();
  const token = await emqxLogin();
  if (!token) return connected;

  let page = 1;
  const limit = 100;
  for (;;) {
    const res = await emqxApi(token, "GET", `/api/v5/clients?page=${page}&limit=${limit}`);
    if (!res.ok) break;

    const body = (await res.json()) as { data?: Array<{ username?: string }>; meta?: { hasnext?: boolean } };
    for (const client of body.data ?? []) {
      if (client.username) connected.add(client.username);
    }
    if (!body.meta?.hasnext) break;
    page += 1;
  }

  return connected;
}

export async function getEmqxRegistryForImeis(
  imeis: string[],
): Promise<{ registered: Set<string>; connected: Set<string> }> {
  const connected = await listEmqxConnectedUsernames();
  const registered = new Set<string>();

  const token = await emqxLogin();
  if (token) {
    await Promise.all(
      imeis.map(async (imei) => {
        if (await isEmqxUserRegistered(imei)) registered.add(imei);
      }),
    );
  }

  return { registered, connected };
}
