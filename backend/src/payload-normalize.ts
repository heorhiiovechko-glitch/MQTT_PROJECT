type JsonMap = Record<string, unknown>;

export type MessageKind = "telemetry" | "alarm";

export type NormalizedMqttPayload = {
  kind: MessageKind;
  /** Merged flat view for metrics and status mapping */
  flat: JsonMap;
  /** Original parsed JSON (full Attachment envelope kept for storage) */
  raw: JsonMap;
  eventTime: Date;
};

function isRecord(value: unknown): value is JsonMap {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function parseUtcTimestamp(value: unknown): Date | null {
  if (typeof value !== "string" || !value.trim()) return null;
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
}

/** Best-effort device time from Attachment `timestamp` or flat date/time fields. */
export function parseDeviceEventTime(payload: JsonMap): Date | null {
  const nested = payload.timestamp;
  if (isRecord(nested)) {
    const utc = parseUtcTimestamp(nested.utc);
    if (utc) return utc;
  }

  const date =
    payload.date_f ??
    payload.date_F ??
    payload.Date_F ??
    payload.device_date ??
    (isRecord(nested) ? nested.device_date : undefined);
  const time =
    payload.time_f ??
    payload.time_F ??
    payload.Time_F ??
    payload.device_time ??
    (isRecord(nested) ? nested.device_time : undefined);

  if (typeof date === "string" && typeof time === "string" && date && time) {
    const isoLike = date.includes(".")
      ? null
      : parseUtcTimestamp(`${date}T${time}${time.includes("Z") ? "" : "Z"}`);
    if (isoLike) return isoLike;
  }

  return null;
}

function isAttachmentEnvelope(payload: JsonMap): boolean {
  return (
    payload.schema_version !== undefined ||
    isRecord(payload.tags) ||
    isRecord(payload.event) ||
    payload.message_type === "telemetry" ||
    payload.message_type === "event"
  );
}

function kindFromTopic(topic: string): MessageKind | null {
  if (topic.endsWith("/events") || topic.endsWith("/alarm")) return "alarm";
  if (topic.endsWith("/telemetry")) return "telemetry";
  return null;
}

function kindFromPayload(payload: JsonMap): MessageKind {
  if (payload.message_type === "event") return "alarm";
  return "telemetry";
}

function flattenAttachmentTelemetry(payload: JsonMap): JsonMap {
  const tags = isRecord(payload.tags) ? payload.tags : {};
  const flat: JsonMap = {
    schema_version: payload.schema_version,
    message_type: payload.message_type,
    model_type: payload.model_type,
    project_version: payload.project_version,
    device_id: payload.device_id,
    turbine_id: payload.turbine_id,
    id_number: payload.turbine_id ?? tags.ID_Number ?? payload.id_number,
    timestamp: payload.timestamp,
    ...tags,
  };

  if (flat.device_id === undefined && typeof tags.IMEI === "string") {
    flat.device_id = tags.IMEI;
  }

  return flat;
}

function flattenAttachmentEvent(payload: JsonMap): JsonMap {
  const event = isRecord(payload.event) ? payload.event : {};
  const flat: JsonMap = {
    schema_version: payload.schema_version,
    message_type: payload.message_type,
    model_type: payload.model_type,
    project_version: payload.project_version,
    device_id: payload.device_id,
    turbine_id: payload.turbine_id,
    id_number: payload.turbine_id ?? event.ID_Number ?? payload.id_number,
    timestamp: payload.timestamp,
    ...event,
    status: event.Status ?? event.status ?? payload.status,
  };

  if (flat.device_id === undefined && typeof event.IMEI === "string") {
    flat.device_id = event.IMEI;
  }

  return flat;
}

/**
 * Normalize Attachment nested envelopes and legacy flat Phase-1 payloads
 * into one shape the ingestion pipeline can use.
 */
export function normalizeMqttPayload(parsed: JsonMap, topic: string): NormalizedMqttPayload {
  const topicKind = kindFromTopic(topic);

  if (isAttachmentEnvelope(parsed)) {
    const kind = topicKind ?? kindFromPayload(parsed);
    const flat =
      kind === "alarm" || parsed.message_type === "event"
        ? flattenAttachmentEvent(parsed)
        : flattenAttachmentTelemetry(parsed);

    return {
      kind: kind === "alarm" || parsed.message_type === "event" ? "alarm" : "telemetry",
      flat,
      raw: parsed,
      eventTime: parseDeviceEventTime(flat) ?? parseDeviceEventTime(parsed) ?? new Date(),
    };
  }

  const kind = topicKind ?? kindFromPayload(parsed);
  return {
    kind,
    flat: parsed,
    raw: parsed,
    eventTime: parseDeviceEventTime(parsed) ?? new Date(),
  };
}

export function alarmStatusFromPayload(flat: JsonMap): string {
  const value = flat.status ?? flat.Status ?? flat.tag_status ?? flat.raw_status;
  if (value === undefined || value === null || value === "") return "Alarm";
  return String(value);
}
