export type DashboardStatus = "online" | "offline" | "standby" | "maintenance";

export function mapRawStatus(raw: string | undefined | null): DashboardStatus {
  if (!raw) return "offline";
  const s = raw.trim().toUpperCase();
  if (s.includes("MAINT") || s.includes("SERVICE") || s.includes("REPAIR")) return "maintenance";
  if (s.includes("STANDBY") || s.includes("PAUSE") || s.includes("IDLE") || s.includes("READY")) return "standby";
  if (s.includes("RUN") || s.includes("OK") || s.includes("GRID") || s.includes("GENERAT") || s.includes("PRODUC")) return "online";
  if (s.includes("FAULT") || s.includes("ERROR") || s.includes("TRIP") || s.includes("STOP") || s.includes("OFF") || s.includes("FAIL")) return "offline";
  return "offline";
}

export function alarmSeverity(raw: string): "critical" | "warning" | "info" {
  const s = raw.toUpperCase();
  if (s.includes("CRIT") || s.includes("FAULT") || s.includes("TRIP") || s.includes("EMERG")) return "critical";
  if (s.includes("WARN") || s.includes("HIGH") || s.includes("LOW")) return "warning";
  return "info";
}
