import "dotenv/config";

function required(name: string, fallback?: string): string {
  const value = process.env[name] ?? fallback;
  if (!value) throw new Error(`Missing environment variable: ${name}`);
  return value;
}

export const config = {
  databaseUrl: required("DATABASE_URL"),
  mqttUrl: required("MQTT_URL", "mqtt://127.0.0.1:1883"),
  mqttUsername: process.env.MQTT_USERNAME ?? "",
  mqttPassword: process.env.MQTT_PASSWORD ?? "",
  mqttTopicTelemetry: required("MQTT_TOPIC_TELEMETRY", "windops/devices/+/telemetry"),
  mqttTopicAlarm: required("MQTT_TOPIC_ALARM", "windops/devices/+/alarm"),
  mqttTopicEvent: required("MQTT_TOPIC_EVENT", "windops/devices/+/events"),
  mqttTopicCommand: required("MQTT_TOPIC_COMMAND", "windops/devices/{imei}/command"),
  apiHost: required("API_HOST", "0.0.0.0"),
  apiPort: Number(process.env.API_PORT ?? 3001),
  unregisteredLogPath: required("UNREGISTERED_LOG_PATH", "./logs/unregistered_devices.log"),
  telemetryFlushMs: Number(process.env.TELEMETRY_FLUSH_MS ?? 1000),
  sqlRootUrl: process.env.SQL_ROOT_URL ?? "",
  scadaCustomerDb: process.env.SCADA_CUSTOMER_DB ?? "va_sangeeth",
  commandMode: (process.env.COMMAND_MODE ?? "mqtt") as "tcp" | "mqtt" | "both",
  smsEnabled: process.env.SMS_ENABLED === "true",
  smsApiUrl: process.env.SMS_API_URL ?? "",
  smsApiKey: process.env.SMS_API_KEY ?? "",
  smsClientId: process.env.SMS_CLIENT_ID ?? "",
  smsSenderId: process.env.SMS_SENDER_ID ?? "VSCADA",
  smsAlertMobiles: (process.env.SMS_ALERT_MOBILES ?? "")
    .split(",")
    .map((s) => s.trim())
    .filter(Boolean),
  emqxApiUrl: process.env.EMQX_API_URL ?? "",
  emqxAdminUser: process.env.EMQX_ADMIN_USER ?? "",
  emqxAdminPass: process.env.EMQX_ADMIN_PASS ?? "",
};
