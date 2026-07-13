import fs from 'fs';
import mysql from 'mysql2/promise';

function loadEnv(path) {
  const env = {};
  for (const line of fs.readFileSync(path, 'utf8').split(/\r?\n/)) {
    if (!line || line.startsWith('#')) continue;
    const i = line.indexOf('=');
    env[line.slice(0, i)] = line.slice(i + 1);
  }
  return env;
}

function parseMysqlUrl(url) {
  const u = new URL(url.replace('mysql://', 'http://'));
  return {
    host: u.hostname,
    port: Number(u.port || 3306),
    user: decodeURIComponent(u.username),
    password: decodeURIComponent(u.password),
  };
}

const COMMANDS = { start: 0, stop: 1, quick: 2, pause: 3, reset: 4 };

const imei = process.argv[2];
const command = (process.argv[3] || '').toLowerCase();

if (!imei || !(command in COMMANDS)) {
  console.log('Usage: node scripts/queue-turbine-command.mjs <IMEI> <start|stop|quick|reset|pause>');
  process.exit(imei ? 1 : 0);
}

const env = loadEnv(new URL('../.env', import.meta.url));
const rootUrl = env.SQL_ROOT_URL;
if (!rootUrl) {
  console.error('SQL_ROOT_URL not set in backend/.env');
  process.exit(1);
}

const base = parseMysqlUrl(rootUrl);
const fallbackDb = env.SCADA_CUSTOMER_DB || 'va_powercon';
const master = await mysql.createConnection({ ...base, database: 'va_master' });

const [regRows] = await master.query(
  'SELECT db_name FROM device_register WHERE IMEI = ? LIMIT 1',
  [imei],
);
const customerDb = regRows[0]?.db_name?.trim() || fallbackDb;

const conn = await mysql.createConnection({ ...base, database: customerDb });

const machineState = COMMANDS[command];
const now = new Date();
const [countRows] = await conn.query('SELECT COUNT(*) AS tot FROM device_status WHERE IMEI = ?', [imei]);
const tot = Number(countRows[0].tot);

if (tot === 0) {
  await conn.query(
    'INSERT INTO device_status (IMEI, machine_state, machine_state_Z, Timestamp) VALUES (?, ?, ?, ?)',
    [imei, machineState, machineState, now],
  );
} else {
  await conn.query(
    'UPDATE device_status SET machine_state = ?, machine_state_Z = ?, Timestamp = ? WHERE IMEI = ?',
    [machineState, machineState, now, imei],
  );
}

try {
  const payload = { start: '$CFG<Start>', stop: '$CFG<Pause>', quick: '$CFG<Quick>', reset: '$CFG<Reset>', pause: '$CFG<Brake>' }[command];
  await master.query(
    `INSERT INTO gateway_command_log (device_id, direction, payload, ack_status, ts)
     VALUES (?, 'OUT', ?, 'Pending', UTC_TIMESTAMP(3))`,
    [imei, `${payload}#`],
  );
} catch {
  // optional table
}

const [rows] = await conn.query(
  'SELECT IMEI, machine_state, machine_state_Z, Timestamp FROM device_status WHERE IMEI = ?',
  [imei],
);

console.log(JSON.stringify({ ok: true, imei, command, customerDb, machineState, deviceStatus: rows[0] }, null, 2));
await conn.end();
await master.end();
