// Shared visual language for every chart in the app. The aim is a consistent,
// understated look with tight, balanced margins that read well on mobile and
// scale up cleanly on desktop. Every page imports from here so a single edit
// rolls out everywhere.

import type { LineChartProps, BarChartProps } from "@mui/x-charts";

// SCADA-dashboard palette — bright neon cyan/teal as the headline colour
// (matches the "Power Stability" line + area in the reference shot), then a
// neon purple and acid green for multi-series traces. The bright primaries
// pop against the dark slate-blue chart backdrop.
export const CHART_PALETTE = {
  primary: "#22D3EE",        // neon cyan — headline trend line / area
  primarySoft: "#5EEAD4",    // mint — used as the top stop of the area fill
  reference: "#475569",      // muted slate — capacity / target reference
  series: [
    "#22D3EE",               // cyan
    "#A78BFA",               // purple
    "#34D399",               // green
    "#F472B6",               // pink
    "#FBBF24",               // amber
    "#60A5FA",               // soft blue
  ] as const,
  good: "#34D399",
  warn: "#FBBF24",
  bad: "#F472B6",
  info: "#60A5FA",
};

// Tight, balanced margins per breakpoint. Charts get most of their wasted
// whitespace from defaults intended for desktop dashboards — these values
// keep the plot area generous without leaving large gutters on phones.
export type MarginPreset = "tight" | "default" | "spacious";

const MARGINS: Record<MarginPreset, { left: number; right: number; top: number; bottom: number }> = {
  tight: { left: 6, right: 8, top: 8, bottom: 10 },
  default: { left: 10, right: 12, top: 14, bottom: 10 },
  spacious: { left: 16, right: 20, top: 18, bottom: 16 },
};

export function chartMargin(preset: MarginPreset = "default"): {
  left: number;
  right: number;
  top: number;
  bottom: number;
} {
  return MARGINS[preset];
}

// Dark slate-blue gradient backdrop matching the SCADA wall-display look —
// a brighter cyan-tinted top fading down through teal into a deep navy. Sits
// behind the gridlines but in front of the Card surface, giving every chart
// the same "screen glow" look as the reference.
const CHART_BACKDROP =
  "linear-gradient(180deg, rgba(34,211,238,0.08) 0%, rgba(20,184,166,0.04) 45%, rgba(29, 47, 78, 0.14) 100%)";

// `sx` block applied to every chart. Normalises axis tick / label typography,
// softens the gridlines, pulls the legend in, and lays the SCADA-style
// gradient behind the plot surface. Series strokes are bumped to 2 px and
// area fills carry a soft cyan glow so the look matches the reference shot.
export const chartSx = {
  background: CHART_BACKDROP,
  borderRadius: 2,
  padding: "4px 2px",
  "& .MuiChartsAxis-tickLabel": {
    fontSize: 11,
    fontFamily: "Inter, sans-serif",
    fill: "rgba(148,163,184,0.85)",
    letterSpacing: "0.02em",
  },
  "& .MuiChartsAxis-line, & .MuiChartsAxis-tick": {
    stroke: "rgba(148,163,184,0.25)",
    strokeWidth: 0.7,
  },
  "& .MuiChartsGrid-line": {
    stroke: "rgba(148,163,184,0.18)",
    strokeDasharray: "0",
    strokeWidth: 0.6,
  },
  "& .MuiChartsLegend-mark": { rx: 1 },
  "& .MuiChartsLegend-series text": {
    fontSize: 11.5,
    fontFamily: "Inter, sans-serif",
    fontWeight: 500,
    fill: "rgba(226,232,240,0.9)",
  },
  // Brighter area fill so the headline trend reads at a glance, plus a small
  // glow on the line itself to mimic the reference "screen" look.
  "& .MuiAreaElement-root": { fillOpacity: 0.28 },
  "& .MuiLineElement-root": {
    strokeWidth: 2,
    filter: "drop-shadow(0 0 4px rgba(34,211,238,0.45))",
  },
  // Bars get a soft glow + crisp top corners.
  "& .MuiBarElement-root": {
    rx: 2,
    filter: "drop-shadow(0 0 3px rgba(34,211,238,0.35))",
  },
  // Highlight marks / data points
  "& .MuiMarkElement-root": {
    strokeWidth: 1.5,
  },
} as const;

// Common Line chart props — used as a base for trend charts. Caller supplies
// `series`, `xAxis`, and any one-off overrides.
export type LineChartBase = Pick<LineChartProps, "margin" | "grid" | "sx">;

export function lineChartDefaults(preset: MarginPreset = "default"): LineChartBase {
  return {
    margin: chartMargin(preset),
    grid: { horizontal: true, vertical: false },
    sx: chartSx,
  };
}

export type BarChartBase = Pick<
  BarChartProps,
  "margin" | "grid" | "sx" | "borderRadius"
>;

export function barChartDefaults(preset: MarginPreset = "default"): BarChartBase {
  return {
    margin: chartMargin(preset),
    grid: { horizontal: true, vertical: false },
    sx: chartSx,
    borderRadius: 4,
  };
}
