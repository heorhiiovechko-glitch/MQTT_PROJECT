import mysql from 'mysql2/promise';

const cfg = {
  host: '127.0.0.1',
  user: 'vscada',
  password: 'vscada600038',
};

const targetImeis = process.argv.slice(2);
const watch = process.argv.includes('--watch');
const intervalSec = Number(process.env.SYNC_8881_INTERVAL_SEC || 5);

function toDateStr(v) {
  if (!v) return '';
  const s = String(v).slice(0, 10);
  if (!s || s.startsWith('0000')) return '';
  return s;
}

function toTimeStr(v) {
  if (!v) return '';
  return String(v).slice(0, 8);
}

function ts(date, time) {
  const d = toDateStr(date);
  const t = toTimeStr(time);
  if (!d || !t) return 0;
  const ms = new Date(`${d}T${t}`).getTime();
  return Number.isNaN(ms) ? 0 : ms;
}

function isZeroDate(v) {
  if (!v) return true;
  const s = String(v).slice(0, 10);
  return !s || s.startsWith('0000');
}

async function syncOnce() {
  const master = await mysql.createConnection({ ...cfg, database: 'va_master' });
  const powerconDb = process.env.SCADA_CUSTOMER_DB || 'va_powercon';
  const powercon = await mysql.createConnection({ ...cfg, database: powerconDb });

  const imeiFilter = targetImeis.length
    ? `AND IMEI IN (${targetImeis.map(() => '?').join(', ')})`
    : '';
  const params = targetImeis.length ? targetImeis : [];

  const [devices] = await master.query(
    `SELECT Device_Name, IMEI,
            CAST(date_f AS CHAR) AS date_f,
            CAST(time_f AS CHAR) AS time_f,
            CAST(date_s AS CHAR) AS date_s,
            CAST(time_s AS CHAR) AS time_s,
            status
     FROM device_register
     WHERE Format_Type = 11 ${imeiFilter}`,
    params,
  );

  let f11Updated = 0;
  let statusInserted = 0;

  for (const reg of devices) {
    const [latest] = await powercon.query(
      `SELECT Record_Index,
              CAST(Date_S AS CHAR) AS Date_S,
              CAST(Time_S AS CHAR) AS Time_S,
              Status
       FROM device_data_f11
       WHERE IMEI = ?
       ORDER BY Record_Index DESC
       LIMIT 1`,
      [reg.IMEI],
    );
    if (!latest.length) continue;

    const row = latest[0];
    const regTs = ts(reg.date_s, reg.time_s);
    const f11Ts = ts(row.Date_S, row.Time_S);

    if (isZeroDate(row.Date_S) || regTs > f11Ts) {
      const dateS = toDateStr(reg.date_s);
      const timeS = toTimeStr(reg.time_s);
      if (!dateS || !timeS) continue;
      await powercon.query(
        'UPDATE device_data_f11 SET Date_S = ?, Time_S = ? WHERE Record_Index = ?',
        [dateS, timeS, row.Record_Index],
      );
      console.log(
        `[sync-8881] f11 ${reg.Device_Name} ${toDateStr(row.Date_S)} ${toTimeStr(row.Time_S)} -> ${dateS} ${timeS}`,
      );
      f11Updated++;
    }

    const [lastStatus] = await powercon.query(
      `SELECT CAST(date_s AS CHAR) AS date_s,
              CAST(time_s AS CHAR) AS time_s,
              status
       FROM current_status
       WHERE IMEI = ?
       ORDER BY createdon DESC
       LIMIT 1`,
      [reg.IMEI],
    );
    const statusTs = lastStatus.length ? ts(lastStatus[0].date_s, lastStatus[0].time_s) : 0;
    const statusChanged =
      !lastStatus.length ||
      lastStatus[0].status !== reg.status ||
      regTs > statusTs;

    if (regTs > statusTs && statusChanged) {
      const dateF = toDateStr(reg.date_f);
      const timeF = toTimeStr(reg.time_f);
      const dateS = toDateStr(reg.date_s);
      const timeS = toTimeStr(reg.time_s);
      await powercon.query(
        `INSERT INTO current_status
           (IMEI, date_f, time_f, date_s, time_s, date, time, status, type)
         VALUES (?, ?, ?, ?, ?, ?, ?, ?, '11')`,
        [reg.IMEI, dateF, timeF, dateS, timeS, dateF, timeS, reg.status],
      );
      console.log(`[sync-8881] current_status ${reg.Device_Name} ${dateS} ${timeS} ${reg.status}`);
      statusInserted++;
    }
  }

  await master.end();
  await powercon.end();
  return { f11Updated, statusInserted, devices: devices.length };
}

if (watch) {
  console.log(`[sync-8881] watching every ${intervalSec}s`);
  for (;;) {
    const result = await syncOnce();
    if (result.f11Updated || result.statusInserted) {
      console.log(
        `[sync-8881] done f11=${result.f11Updated} current_status=${result.statusInserted} checked=${result.devices}`,
      );
    }
    await new Promise((r) => setTimeout(r, intervalSec * 1000));
  }
} else {
  const result = await syncOnce();
  console.log(
    `Done: f11Updated=${result.f11Updated} statusInserted=${result.statusInserted} checked=${result.devices}`,
  );
}
