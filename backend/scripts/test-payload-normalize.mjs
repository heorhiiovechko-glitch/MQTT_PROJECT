/**
 * Quick check: normalize Attachment nested envelopes vs flat legacy payloads.
 * Run: node scripts/test-payload-normalize.mjs
 */
import { normalizeMqttPayload, alarmStatusFromPayload } from "../dist/payload-normalize.js";
import { extractMetrics } from "../dist/telemetry-extract.js";

const attachmentTelemetry = {
  schema_version: 1,
  message_type: "telemetry",
  model_type: 11,
  project_version: "WTS",
  device_id: "869988016655389",
  turbine_id: "SAN 01",
  timestamp: {
    utc: "2026-07-07T08:00:55Z",
    device_date: "07.07.2026",
    device_time: "13:30:55",
  },
  tags: {
    Message_ID: "WTWMD",
    IMEI: "869988016655389",
    tag_power: 850,
    tag_windspd: 8.2,
    tag_status: "Run",
    tag_rrpm: 18,
    tag_grpm: 16,
  },
};

const attachmentEvent = {
  schema_version: 1,
  message_type: "event",
  model_type: 11,
  project_version: "WTS",
  device_id: "869988016655389",
  turbine_id: "SAN 01",
  timestamp: { utc: "2026-07-07T08:01:00Z" },
  event: {
    Status: "Grid Drop",
    IMEI: "869988016655389",
  },
};

const flatLegacy = {
  device_id: "869988016655389",
  model_type: 11,
  tag_power: 700,
  tag_status: "RUNNING",
  tag_windspd: 7,
};

for (const [label, payload, topic] of [
  ["attachment telemetry", attachmentTelemetry, "windops/devices/869988016655389/telemetry"],
  ["attachment event", attachmentEvent, "windops/devices/869988016655389/events"],
  ["flat legacy", flatLegacy, "windops/devices/869988016655389/telemetry"],
]) {
  const normalized = normalizeMqttPayload(payload, topic);
  const metrics = extractMetrics(normalized.flat);
  console.log(`\n${label}`);
  console.log("  kind:", normalized.kind);
  console.log("  eventTime:", normalized.eventTime.toISOString());
  console.log("  metrics:", metrics);
  if (normalized.kind === "alarm") {
    console.log("  alarm status:", alarmStatusFromPayload(normalized.flat));
  }
}

console.log("\nOK");
