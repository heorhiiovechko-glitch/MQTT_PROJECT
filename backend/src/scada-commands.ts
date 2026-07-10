import mysql from "mysql2/promise";
import { config } from "./config.js";
import { parseMysqlUrl } from "./mysql-url.js";

export type TurbineCommand = "start" | "stop" | "reset" | "pause";

const MACHINE_STATE: Record<TurbineCommand, number> = {
  start: 0,
  stop: 1,
  reset: 2,
  pause: 3,
};

const CFG_PAYLOAD: Record<TurbineCommand, string> = {
  start: "$CFG<Start>",
  stop: "$CFG<Pause>",
  reset: "$CFG<Quick>",
  pause: "$CFG<Brake>",
};

function scadaMysqlEnabled(): boolean {
  return Boolean(config.sqlRootUrl);
}

async function resolveCustomerDb(
  master: mysql.Connection,
  imei: string,
): Promise<string> {
  const [rows] = await master.query(
    "SELECT db_name FROM device_register WHERE IMEI = ? LIMIT 1",
    [imei],
  );
  const fromRegistry = (rows as { db_name?: string }[])[0]?.db_name?.trim();
  return fromRegistry || config.scadaCustomerDb;
}

export async function queueTcpCommand(
  imei: string,
  command: TurbineCommand,
): Promise<{ channel: "tcp"; machineState: number; customerDb: string }> {
  if (!scadaMysqlEnabled()) {
    throw new Error("SCADA MySQL not configured (set SQL_ROOT_URL in .env)");
  }

  const base = parseMysqlUrl(config.sqlRootUrl);
  const master = await mysql.createConnection({ ...base, database: "va_master" });
  try {
    const customerDb = await resolveCustomerDb(master, imei);
    const machineState = MACHINE_STATE[command];
    const now = new Date();

    const customer = await mysql.createConnection({ ...base, database: customerDb });
    try {
      const [countRows] = await customer.query(
        "SELECT COUNT(*) AS tot FROM device_status WHERE IMEI = ?",
        [imei],
      );
      const exists = Number((countRows as { tot: number }[])[0]?.tot) > 0;
      if (exists) {
        await customer.query(
          "UPDATE device_status SET machine_state = ?, machine_state_Z = ?, Timestamp = ? WHERE IMEI = ?",
          [machineState, machineState, now, imei],
        );
      } else {
        await customer.query(
          "INSERT INTO device_status (IMEI, machine_state, machine_state_Z, Timestamp) VALUES (?, ?, ?, ?)",
          [imei, machineState, machineState, now],
        );
      }
    } finally {
      await customer.end();
    }

    try {
      await master.query(
        `INSERT INTO gateway_command_log (device_id, direction, payload, ack_status, ts)
         VALUES (?, 'OUT', ?, 'Pending', UTC_TIMESTAMP(3))`,
        [imei, `${CFG_PAYLOAD[command]}#`],
      );
    } catch {
      // gateway_command_log may not exist on older installs
    }

    return { channel: "tcp", machineState, customerDb };
  } finally {
    await master.end();
  }
}
