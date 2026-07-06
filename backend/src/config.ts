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
  apiHost: required("API_HOST", "0.0.0.0"),
  apiPort: Number(process.env.API_PORT ?? 3001),
  unregisteredLogPath: required("UNREGISTERED_LOG_PATH", "./logs/unregistered_devices.log"),
  telemetryFlushMs: Number(process.env.TELEMETRY_FLUSH_MS ?? 1000),
};
