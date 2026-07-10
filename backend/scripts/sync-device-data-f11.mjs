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

function toDateF(s) {
  const [d, m, y] = s.split('.');
  return `${y}-${m}-${d}`;
}

function toDateStr(v) {
  if (!v) return null;
  const s = String(v).slice(0, 10);
  if (!s || s.startsWith('0000')) return null;
  return s;
}

function toTimeStr(v) {
  if (!v) return null;
  return String(v).slice(0, 8);
}

function clampInt5(n) {
  if (n === null || Number.isNaN(n)) return 0;
  return Math.max(0, Math.min(65535, Math.trunc(n)));
}

function clampFloat(n, max = 9999.9) {
  if (n === null || Number.isNaN(n)) return 0;
  return Math.max(0, Math.min(max, n));
}

function packetToRow(fields, reg) {
  const num = (i) => {
    const v = fields[i];
    if (v === undefined || v === '') return null;
    const n = Number(v);
    return Number.isNaN(n) ? null : n;
  };
  const str = (i) => fields[i] ?? '';

  return {
    Message_ID: str(0).slice(0, 6),
    IMEI: Number(fields[1]),
    Date_F: toDateF(str(2)),
    Time_F: str(3).slice(0, 8),
    Project_Version: str(4).slice(0, 3),
    ID_Number: str(5).slice(0, 6),
    Panel1_bv: clampFloat(num(6)),
    Panel2_bv: clampFloat(num(7)),
    Bridge1_dcv: clampFloat(num(8)),
    Bridge2_dcv: str(9).slice(0, 10),
    Bridge1_dcc: str(10).slice(0, 8),
    Bridge2_dcc: clampFloat(num(11)),
    Panel_dc1kw: clampFloat(num(12)),
    Panel2_dc1kw: clampFloat(num(13)),
    Status: str(14).slice(0, 50),
    Panel_dctotalkw: clampFloat(num(15)),
    R_vol: num(16),
    Y_vol: num(17),
    B_vol: num(18),
    R_curr: num(19),
    Y_curr: num(20),
    B_curr: num(21),
    Frequency: num(22),
    Phase1_kw: clampFloat(num(23)),
    Phase1_kvar: clampFloat(num(24)),
    Phase1_kva: clampFloat(num(25)),
    Phase2_kw: clampFloat(num(26)),
    Phase2_kvar: clampFloat(num(27)),
    Phase2_kva: clampFloat(num(28)),
    Phase3_kw: clampFloat(num(29)),
    Phase3_kvar: clampFloat(num(30)),
    Phase3_kva: clampFloat(num(31)),
    Bridge11_temp: clampFloat(num(32)),
    Bridge12_temp: clampFloat(num(33)),
    Bridge13_temp: clampFloat(num(34)),
    Bridge21_temp: clampFloat(num(35)),
    Bridge22_temp: clampFloat(num(36)),
    Bridge23_temp: clampFloat(num(37)),
    Cabinet1_temp: clampFloat(num(38)),
    Cabinet2_temp: clampFloat(num(39)),
    Cabinet3_temp: clampFloat(num(40)),
    Inductive1_temp: clampFloat(num(41)),
    Inductive2_temp: clampFloat(num(42)),
    Ambient_temp: clampFloat(num(43)),
    CCU_temp: clampFloat(num(44)),
    Coolingin_temp: clampFloat(num(45)),
    Coolingout_temp: clampFloat(num(46)),
    Active1_energy: clampInt5(num(47)),
    Active2_energy: clampInt5(num(48)),
    Activetotal_energy: clampInt5(num(49)),
    DC1_energy: clampInt5(num(50)),
    DC2_energy: clampInt5(num(51)),
    DCtotal_energy: clampInt5(num(52)),
    Reactive1_energy: clampInt5(num(53)),
    Reactive2_energy: clampInt5(num(54)),
    Reactivetotal_energy: clampInt5(num(55)),
    Capacitive1_energy: clampInt5(num(56)),
    Capacitive2_energy: clampInt5(num(57)),
    Capacitivetotal_energy: clampInt5(num(58)),
    SCB1: clampInt5(num(59)),
    SCB2: clampInt5(num(60)),
    SCB3: clampInt5(num(61)),
    SCB4: clampInt5(num(62)),
    SCB5: clampInt5(num(63)),
    SCB6: clampInt5(num(64)),
    SCB7: clampInt5(num(65)),
    SCB8: clampInt5(num(66)),
    SCB9: clampInt5(num(67)),
    SCB10: clampInt5(num(68)),
    Dummy9: str(69).slice(0, 50),
    Dummy10: str(70).slice(0, 50),
    Dummy11: str(71).slice(0, 50),
    Dummy12: str(72).slice(0, 50),
    Dummy13: str(73).slice(0, 50),
    Dummy14: str(74).slice(0, 50),
    Dummy15: str(75).slice(0, 50),
    Dummy16: str(76).slice(0, 50),
    Dummy17: str(77).slice(0, 50),
    Dummy18: str(78).slice(0, 50),
    Dummy19: str(79).slice(0, 50),
    Dummy20: str(80).slice(0, 50),
    Dummy21: str(81).slice(0, 50),
    Dummy22: str(82).slice(0, 50),
    Dummy23: str(83).slice(0, 50),
    Date_S: toDateStr(reg.date_s),
    Time_S: toTimeStr(reg.time_s),
  };
}

async function runSync(dbCfg) {
  const powerconDb = process.env.SCADA_CUSTOMER_DB || 'va_powercon';
  const master = await mysql.createConnection({ ...dbCfg, database: 'va_master' });
  const powercon = await mysql.createConnection({ ...dbCfg, database: powerconDb });

  const [devices] = await master.query(
    `SELECT IMEI, Device_Name, devicedata,
            CAST(date_f AS CHAR) AS date_f,
            CAST(time_f AS CHAR) AS time_f,
            CAST(date_s AS CHAR) AS date_s,
            CAST(time_s AS CHAR) AS time_s
     FROM device_register
     WHERE Format_Type = 11 AND devicedata LIKE 'WTWMD,%'`
  );

  let inserted = 0;
  let skipped = 0;
  let clamped = 0;

  for (const reg of devices) {
    const fields = reg.devicedata.split(',');
    if (fields.length < 84) {
      skipped++;
      continue;
    }

    const rawCooling = Number(fields[46]);
    if (!Number.isNaN(rawCooling) && rawCooling > 9999.9) clamped++;

    const row = packetToRow(fields, reg);
    const [exists] = await powercon.query(
      'SELECT Record_Index FROM device_data_f11 WHERE IMEI = ? AND Date_F = ? AND Time_F = ? LIMIT 1',
      [row.IMEI, row.Date_F, row.Time_F]
    );
    if (exists.length) {
      skipped++;
      continue;
    }

    if (!row.Date_S || String(row.Date_S).startsWith('0000')) {
      skipped++;
      continue;
    }

    const cols = Object.keys(row);
    const sql = `INSERT INTO device_data_f11 (${cols.map((c) => `\`${c}\``).join(', ')}) VALUES (${cols.map(() => '?').join(', ')})`;
    await powercon.query(sql, cols.map((c) => row[c]));
    console.log(`[sync-f11] INSERT ${reg.Device_Name} ${row.Date_F} ${row.Time_F}`);
    inserted++;
  }

  await master.end();
  await powercon.end();
  return { inserted, skipped, clamped };
}

const env = loadEnv(new URL('../.env', import.meta.url));
const dbCfg = parseMysqlUrl(env.SQL_ROOT_URL);
const watch = process.argv.includes('--watch');
const intervalSec = Number(process.env.SYNC_F11_INTERVAL_SEC || 30);

if (watch) {
  console.log(`[sync-f11] watching every ${intervalSec}s`);
  for (;;) {
    const result = await runSync(dbCfg);
    if (result.inserted || result.clamped) {
      console.log(`[sync-f11] inserted=${result.inserted} skipped=${result.skipped} clamped=${result.clamped}`);
    }
    await new Promise((r) => setTimeout(r, intervalSec * 1000));
  }
} else {
  const result = await runSync(dbCfg);
  console.log(`Done: inserted=${result.inserted} skipped=${result.skipped} devices_with_clamped_cooling=${result.clamped}`);
}
