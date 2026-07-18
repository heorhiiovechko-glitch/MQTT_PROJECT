/**
 * Configure EMQX authentication, device credentials, and external TCP listener.
 * Run on the server after EMQX is up: node scripts/setup-emqx-auth.mjs
 */
import "dotenv/config";

const EMQX_HOST = process.env.EMQX_API_URL ?? "http://127.0.0.1:18083";
const EMQX_ADMIN = process.env.EMQX_ADMIN_USER ?? "windopsadmin";
const EMQX_ADMIN_PASS = process.env.EMQX_ADMIN_PASS ?? "WindOps#Admin2026";

const INGEST_USER = "windops_ingest";
const INGEST_PASS = process.env.MQTT_INGEST_PASSWORD ?? "WindOps_Ingest_2026!";

const DEVICES = [
  {
    imei: "869988016655389",
    name: "SAN 01",
    password: process.env.MQTT_DEVICE_SAN01_PASSWORD ?? "WindOps_SAN01_2026!",
  },
  {
    imei: "862265073105450",
    name: "SAN 07",
    password: process.env.MQTT_DEVICE_SAN07_PASSWORD ?? "WindOps_SAN07_2026!",
  },
  {
    imei: "864524073880308",
    name: "PRA01",
    password: process.env.MQTT_DEVICE_PRA01_PASSWORD ?? "WindOps_PRA01_2026!",
  },
];

async function login() {
  const res = await fetch(`${EMQX_HOST}/api/v5/login`, {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify({ username: EMQX_ADMIN, password: EMQX_ADMIN_PASS }),
  });
  if (!res.ok) throw new Error(`EMQX login failed: ${res.status} ${await res.text()}`);
  const data = await res.json();
  return data.token;
}

async function api(token, method, path, body) {
  const res = await fetch(`${EMQX_HOST}${path}`, {
    method,
    headers: {
      authorization: `Bearer ${token}`,
      "content-type": "application/json",
    },
    body: body ? JSON.stringify(body) : undefined,
  });
  const text = await res.text();
  if (!res.ok) {
    throw new Error(`EMQX ${method} ${path} failed: ${res.status} ${text}`);
  }
  return text ? JSON.parse(text) : null;
}

async function ensureAuthenticator(token) {
  const existing = await api(token, "GET", "/api/v5/authentication");
  const chain = Array.isArray(existing) ? existing : [];
  const hasBuiltIn = chain.some(
    (a) => a.backend === "built_in_database" && a.mechanism === "password_based",
  );
  if (!hasBuiltIn) {
    await api(token, "POST", "/api/v5/authentication", {
      mechanism: "password_based",
      backend: "built_in_database",
      enable: true,
      user_id_type: "username",
      password_hash_algorithm: {
        name: "sha256",
        salt_position: "suffix",
      },
    });
    console.log("[emqx] created built_in_database authenticator");
  } else {
    console.log("[emqx] built_in_database authenticator already present");
  }
}

async function ensureUser(token, userId, password) {
  const authId = encodeURIComponent("password_based:built_in_database");
  try {
    await api(token, "POST", `/api/v5/authentication/${authId}/users`, {
      user_id: userId,
      password,
    });
    console.log(`[emqx] created user ${userId}`);
  } catch (err) {
    const msg = String(err);
    if (msg.includes("ALREADY_EXISTS") || msg.includes("409")) {
      await api(token, "PUT", `/api/v5/authentication/${authId}/users/${encodeURIComponent(userId)}`, {
        password,
      });
      console.log(`[emqx] updated password for ${userId}`);
    } else {
      throw err;
    }
  }
}

async function configureListeners(token) {
  await api(token, "PUT", "/api/v5/listeners/tcp:default", {
    id: "tcp:default",
    type: "tcp",
    bind: "0.0.0.0:1883",
    enable_authn: true,
    max_connections: 1024000,
  });
  console.log("[emqx] tcp listener -> 0.0.0.0:1883 with auth enabled");

  await api(token, "PUT", "/api/v5/listeners/ssl:default", {
    id: "ssl:default",
    type: "ssl",
    bind: "0.0.0.0:8883",
    enable_authn: true,
    max_connections: 1024000,
    ssl_options: {
      cacertfile: "etc/certs/cacert.pem",
      certfile: "etc/certs/cert.pem",
      keyfile: "etc/certs/key.pem",
      verify: "verify_none",
      versions: ["tlsv1.3", "tlsv1.2"],
    },
  });
  console.log("[emqx] ssl listener -> 0.0.0.0:8883 with auth enabled");
}

async function main() {
  const token = await login();
  await ensureAuthenticator(token);
  await ensureUser(token, INGEST_USER, INGEST_PASS);
  for (const d of DEVICES) {
    await ensureUser(token, `device_${d.imei}`, d.password);
  }
  await configureListeners(token);

  console.log("\n=== MQTT credentials configured ===");
  console.log(`Ingest user: ${INGEST_USER} / ${INGEST_PASS}`);
  for (const d of DEVICES) {
    console.log(`${d.name} (${d.imei}): device_${d.imei} / ${d.password}`);
  }
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
