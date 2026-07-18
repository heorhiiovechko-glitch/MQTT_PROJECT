import { query, activeFilter, isMysql, isSqlite } from "./db.js";
import { reloadTurbineRegistry } from "./ingestion.js";
import {
  defaultDevicePassword,
  deleteEmqxDeviceUser,
  deviceMqttUsername,
  getEmqxRegistryForImeis,
  provisionEmqxDeviceUser,
} from "./emqx-provision.js";

type TurbineRow = {
  id: number;
  imei: string | null;
  name: string;
  model_type: number;
  status: string;
  last_seen_at: string | Date | null;
  mqtt_username: string | null;
  lat?: number;
  lng?: number;
  id_number?: string | null;
};

function parseImei(raw: string): string | null {
  const imei = raw.trim();
  return /^\d{15}$/.test(imei) ? imei : null;
}

function parseLastSeen(value: string | Date | null): Date | null {
  if (!value) return null;
  const d = value instanceof Date ? value : new Date(value);
  return Number.isNaN(d.getTime()) ? null : d;
}

export function computeLiveStatus(
  imei: string | null,
  mqttConnected: boolean,
): "online" | "offline" {
  if (!imei) return "offline";
  return mqttConnected ? "online" : "offline";
}

export async function enrichTurbinesForApi(rows: TurbineRow[]) {
  const imeis = rows.map((r) => r.imei).filter((i): i is string => Boolean(i));

  let registered = new Set<string>();
  let connected = new Set<string>();
  try {
    const emqx = await getEmqxRegistryForImeis(imeis);
    registered = emqx.registered;
    connected = emqx.connected;
  } catch (err) {
    console.warn("[emqx] enrich turbines failed", err instanceof Error ? err.message : err);
  }

  return rows.map((row) => {
    const imei = row.imei ?? "";
    const mqttUsername = row.mqtt_username ?? (imei ? deviceMqttUsername(imei) : null);
    const mqttConnected = mqttUsername ? connected.has(mqttUsername) : false;
    const emqxRegistered = imei ? registered.has(imei) : false;
    const lastSeen = parseLastSeen(row.last_seen_at);

    return {
      ...row,
      mqtt_username: mqttUsername,
      emqx_registered: emqxRegistered,
      mqtt_connected: mqttConnected,
      live_status: computeLiveStatus(imei, mqttConnected),
      last_seen_at: lastSeen ? lastSeen.toISOString() : null,
    };
  });
}

async function ensureCustomer(customerName: string): Promise<string> {
  if (isMysql) {
    await query(`INSERT INTO customers (name) VALUES ($1) ON DUPLICATE KEY UPDATE name = VALUES(name)`, [
      customerName,
    ]);
  } else if (isSqlite) {
    await query(`INSERT OR IGNORE INTO customers (name) VALUES ($1)`, [customerName]);
  } else {
    await query(`INSERT INTO customers (name) VALUES ($1) ON CONFLICT (name) DO NOTHING`, [customerName]);
  }

  const { rows } = await query<{ id: string }>(`SELECT id FROM customers WHERE name = $1`, [customerName]);
  const customerId = rows[0]?.id;
  if (!customerId) throw new Error("customer create failed");
  return customerId;
}

export async function registerTurbineDevice(input: {
  customerName: string;
  imei: string;
  name: string;
  modelType: number;
  lat: number;
  lng: number;
  idNumber?: string;
  mqttPassword?: string;
  provisionMqtt?: boolean;
}) {
  const imei = parseImei(input.imei);
  if (!imei) throw new Error("imei must be a 15-digit number");

  const modelType = Number(input.modelType);
  if (!Number.isInteger(modelType) || modelType < 1 || modelType > 11) {
    throw new Error("modelType must be between 1 and 11");
  }

  const customerId = await ensureCustomer(input.customerName);
  const mqttUsername = deviceMqttUsername(imei);
  const mqttPassword = input.mqttPassword?.trim() || defaultDevicePassword(input.name);

  if (isMysql) {
    await query(
      `INSERT INTO turbines (customer_id, imei, id_number, name, model_type, lat, lng, mqtt_username, is_active, status)
       VALUES ($1,$2,$3,$4,$5,$6,$7,$8,1,'offline')
       ON DUPLICATE KEY UPDATE customer_id=VALUES(customer_id), name=VALUES(name), model_type=VALUES(model_type),
         lat=VALUES(lat), lng=VALUES(lng), is_active=1, updated_at=CURRENT_TIMESTAMP`,
      [customerId, imei, input.idNumber ?? null, input.name, modelType, input.lat, input.lng, mqttUsername],
    );
  } else if (isSqlite) {
    await query(
      `INSERT INTO turbines (customer_id, imei, id_number, name, model_type, lat, lng, mqtt_username, is_active, status)
       VALUES ($1,$2,$3,$4,$5,$6,$7,$8,1,'offline')
       ON CONFLICT(imei) DO UPDATE SET customer_id=excluded.customer_id, name=excluded.name,
         model_type=excluded.model_type, lat=excluded.lat, lng=excluded.lng, is_active=1, updated_at=datetime('now')`,
      [customerId, imei, input.idNumber ?? null, input.name, modelType, input.lat, input.lng, mqttUsername],
    );
  } else {
    await query(
      `INSERT INTO turbines (customer_id, imei, id_number, name, model_type, lat, lng, mqtt_username, is_active, status)
       VALUES ($1,$2,$3,$4,$5,$6,$7,$8,true,'offline')
       ON CONFLICT (imei) DO UPDATE SET customer_id = EXCLUDED.customer_id, name = EXCLUDED.name,
         model_type = EXCLUDED.model_type, lat = EXCLUDED.lat, lng = EXCLUDED.lng, is_active = true, updated_at = now()`,
      [customerId, imei, input.idNumber ?? null, input.name, modelType, input.lat, input.lng, mqttUsername],
    );
  }

  let emqxProvisioned = false;
  let emqxError: string | undefined;
  if (input.provisionMqtt !== false) {
    const emqx = await provisionEmqxDeviceUser(imei, mqttPassword);
    emqxProvisioned = emqx.ok;
    emqxError = emqx.error;
  }

  await reloadTurbineRegistry();

  return {
    ok: true,
    imei,
    mqttUsername,
    mqttPassword,
    mqttTopicTelemetry: `windops/devices/${imei}/telemetry`,
    mqttTopicEvents: `windops/devices/${imei}/events`,
    emqxProvisioned,
    emqxError,
  };
}

export async function updateTurbineDevice(
  id: number,
  input: {
    customerName?: string;
    imei?: string;
    name?: string;
    modelType?: number;
    lat?: number;
    lng?: number;
    idNumber?: string;
    mqttPassword?: string;
    provisionMqtt?: boolean;
  },
) {
  const { rows } = await query<TurbineRow>(
    `SELECT id, imei, name, model_type, status, last_seen_at, mqtt_username, lat, lng, id_number
     FROM turbines WHERE id = $1 AND ${activeFilter()}`,
    [id],
  );
  const existing = rows[0];
  if (!existing?.imei) throw new Error("turbine not found");

  const oldImei = existing.imei;
  const newImei = input.imei ? parseImei(input.imei) : oldImei;
  if (!newImei) throw new Error("imei must be a 15-digit number");

  const name = input.name?.trim() || existing.name;
  const modelType = input.modelType ?? existing.model_type;
  const lat = input.lat ?? Number(existing.lat) ?? 0;
  const lng = input.lng ?? Number(existing.lng) ?? 0;
  const mqttUsername = deviceMqttUsername(newImei);
  const mqttPassword = input.mqttPassword?.trim() || defaultDevicePassword(name);

  let customerId: string | undefined;
  if (input.customerName) {
    customerId = await ensureCustomer(input.customerName);
  }

  const updatedAt = isSqlite ? "datetime('now')" : isMysql ? "CURRENT_TIMESTAMP" : "now()";
  const sets = [
    "imei = $2",
    "name = $3",
    "model_type = $4",
    "lat = $5",
    "lng = $6",
    "mqtt_username = $7",
    `updated_at = ${updatedAt}`,
  ];
  const params: unknown[] = [id, newImei, name, modelType, lat, lng, mqttUsername];
  if (input.idNumber !== undefined) {
    sets.push(`id_number = $${params.length + 1}`);
    params.push(input.idNumber || null);
  } else if (existing.id_number !== undefined) {
    sets.push(`id_number = $${params.length + 1}`);
    params.push(existing.id_number);
  }
  if (customerId) {
    sets.push(`customer_id = $${params.length + 1}`);
    params.push(customerId);
  }

  await query(`UPDATE turbines SET ${sets.join(", ")} WHERE id = $1`, params);

  if (oldImei !== newImei) {
    await deleteEmqxDeviceUser(oldImei);
  }

  let emqxProvisioned = false;
  let emqxError: string | undefined;
  if (input.provisionMqtt !== false) {
    const emqx = await provisionEmqxDeviceUser(newImei, mqttPassword);
    emqxProvisioned = emqx.ok;
    emqxError = emqx.error;
  }

  await reloadTurbineRegistry();

  return {
    ok: true,
    id,
    imei: newImei,
    mqttUsername,
    mqttPassword: input.mqttPassword || input.provisionMqtt !== false ? mqttPassword : undefined,
    emqxProvisioned,
    emqxError,
  };
}

export async function deleteTurbineDevice(id: number) {
  const { rows } = await query<{ imei: string | null }>(
    `SELECT imei FROM turbines WHERE id = $1 AND ${activeFilter()}`,
    [id],
  );
  const imei = rows[0]?.imei;
  if (!imei) throw new Error("turbine not found");

  const emqx = await deleteEmqxDeviceUser(imei);

  if (isMysql) {
    await query(`UPDATE turbines SET is_active = 0, updated_at = CURRENT_TIMESTAMP WHERE id = $1`, [id]);
  } else if (isSqlite) {
    await query(`UPDATE turbines SET is_active = 0, updated_at = datetime('now') WHERE id = $1`, [id]);
  } else {
    await query(`UPDATE turbines SET is_active = false, updated_at = now() WHERE id = $1`, [id]);
  }

  await reloadTurbineRegistry();

  return {
    ok: true,
    id,
    imei,
    emqxDeleted: emqx.ok,
    emqxError: emqx.error,
  };
}
