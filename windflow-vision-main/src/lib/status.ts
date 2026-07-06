// Single source of truth for status / severity colours used across the app.
// Eight components were defining their own copies of these maps — small drift
// between them was already creeping in (different teal hex, different chip
// colour for "maintenance"). Funnel everyone through here so a single edit
// changes the look everywhere.

import type { Turbine } from "@/lib/data";

export type TurbineStatus = Turbine["status"];
export type AlarmSeverity = "critical" | "warning" | "info";

// MUI Chip's `color` prop accepts these literal strings.
type ChipColor = "success" | "warning" | "info" | "error" | "default";

// ---- Turbine status -------------------------------------------------------

export const TURBINE_STATUS_HEX: Record<TurbineStatus, string> = {
  online: "#16A34A",
  standby: "#D97706",
  maintenance: "#0284C7",
  offline: "#DC2626",
};

export const TURBINE_CHIP_COLOR: Record<TurbineStatus, ChipColor> = {
  online: "success",
  standby: "warning",
  maintenance: "info",
  offline: "error",
};

export function turbineColor(status: TurbineStatus | string): string {
  return TURBINE_STATUS_HEX[status as TurbineStatus] ?? "#64748B";
}

export function turbineChipColor(status: TurbineStatus | string): ChipColor {
  return TURBINE_CHIP_COLOR[status as TurbineStatus] ?? "default";
}

// ---- Alarm severity -------------------------------------------------------

export const ALARM_SEVERITY_HEX: Record<AlarmSeverity, string> = {
  critical: "#DC2626",
  warning: "#D97706",
  info: "#0284C7",
};

export const ALARM_CHIP_COLOR: Record<AlarmSeverity, ChipColor> = {
  critical: "error",
  warning: "warning",
  info: "info",
};

export function alarmColor(severity: AlarmSeverity | string): string {
  return ALARM_SEVERITY_HEX[severity as AlarmSeverity] ?? "#64748B";
}

export function alarmChipColor(severity: AlarmSeverity | string): ChipColor {
  return ALARM_CHIP_COLOR[severity as AlarmSeverity] ?? "default";
}
