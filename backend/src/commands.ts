import { config } from "./config.js";
import { query } from "./db.js";
import { publishMqttCommand } from "./mqtt-commands.js";
import {
  queueTcpCommand,
  type TurbineCommand,
} from "./scada-commands.js";

const VALID: TurbineCommand[] = ["start", "stop", "reset", "pause"];

export function isValidCommand(value: string): value is TurbineCommand {
  return (VALID as string[]).includes(value);
}

export async function dispatchTurbineCommand(
  imei: string,
  command: TurbineCommand,
  requestedBy?: string,
): Promise<Record<string, unknown>> {
  const results: Record<string, unknown> = { ok: true, imei, command };

  if (config.commandMode === "mqtt" || config.commandMode === "both") {
    try {
      results.mqtt = await publishMqttCommand(imei, command);
    } catch (err) {
      results.mqttError = err instanceof Error ? err.message : String(err);
      if (config.commandMode === "mqtt") throw err;
    }
  }

  if (config.commandMode === "tcp" || config.commandMode === "both") {
    results.tcp = await queueTcpCommand(imei, command);
  }

  await query(
    `INSERT INTO command_log (imei, command, channel, requested_by, result)
     VALUES ($1, $2, $3, $4, $5)`,
    [
      imei,
      command,
      config.commandMode,
      requestedBy ?? null,
      JSON.stringify(results),
    ],
  );

  return results;
}
