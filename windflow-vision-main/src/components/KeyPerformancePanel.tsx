import { useMemo } from "react";
import { Box, Stack, Typography } from "@mui/material";
import { LineChart } from "@mui/x-charts";
import { gaugeClasses, Gauge } from "@mui/x-charts/Gauge";
import type { Turbine } from "@/lib/data";
import { CHART_PALETTE, lineChartDefaults } from "@/lib/chartTheme";

// Compact performance panel for the overview side card. Uses the system's
// default Card / theme tokens — no glass, no neon.
// Two ring gauges (load + uptime), a 24 h power sparkline, three metric rows.
export function KeyPerformancePanel({
  turbines,
  series,
  rangeLabel = "24 h",
}: {
  turbines: Turbine[];
  /** Power series (MW), labelled by time-bucket. */
  series: { hour: string; mw: number }[];
  /** Display label for the time range powering the series (e.g. "24 h"). */
  rangeLabel?: string;
}) {
  const { loadPct, uptimePct, peak, avg } = useMemo(() => {
    const onlineCount = turbines.filter((t) => t.status === "online").length;
    const totalCount = turbines.length || 1;
    const totalPower = turbines.reduce((s, t) => s + t.power_mw, 0);
    const totalCap = turbines.reduce((s, t) => s + t.capacity_mw, 0);
    const peak = series.reduce((m, s) => (s.mw > m ? s.mw : m), 0);
    const avg = series.length
      ? series.reduce((s, p) => s + p.mw, 0) / series.length
      : 0;
    return {
      loadPct: totalCap ? Math.round((totalPower / totalCap) * 100) : 0,
      uptimePct: Math.round((onlineCount / totalCount) * 100),
      peak,
      avg,
    };
  }, [turbines, series]);

  return (
    <Box
      sx={{
        height: "100%",
        display: "flex",
        flexDirection: "column",
        gap: 1.5,
      }}
    >
      {/* Header */}
      <Stack
        direction="row"
        sx={{
          alignItems: "center",
          justifyContent: "space-between",
        }}
      >
        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
            Key performance
          </Typography>
          <Typography variant="caption" sx={{ color: "text.secondary" }}>
            Fleet telemetry
          </Typography>
        </Box>
        <Stack direction="row" spacing={0.5} sx={{ alignItems: "center" }}>
          <Box
            sx={{
              width: 6,
              height: 6,
              borderRadius: "50%",
              bgcolor: "success.main",
              animation: "kpp-pulse 1.6s ease-in-out infinite",
              "@keyframes kpp-pulse": {
                "0%, 100%": { opacity: 0.45 },
                "50%": { opacity: 1 },
              },
            }}
          />
          <Typography
            variant="caption"
            sx={{
              color: "text.secondary",
              fontFamily: "monospace",
              fontSize: 11,
              letterSpacing: "0.12em",
            }}
          >
            LIVE
          </Typography>
        </Stack>
      </Stack>

      {/* Two ring gauges */}
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: "1fr 1fr",
          gap: 1.25,
        }}
      >
        <RingGauge label="Load" value={loadPct} />
        <RingGauge label="Uptime" value={uptimePct} />
      </Box>

      {/* Range line chart */}
      <Box sx={{ flex: 1, minHeight: 0 }}>
        <Typography
          variant="caption"
          sx={{ color: "text.secondary", display: "block", mb: 0.25 }}
        >
          {rangeLabel} power · MW
        </Typography>
        <LineChart
          height={140}
          series={[
            {
              data: series.map((s) => s.mw),
              area: true,
              color: CHART_PALETTE.primary,
              showMark: false,
              curve: "monotoneX",
            },
          ]}
          xAxis={[
            {
              scaleType: "point",
              data: series.map((s) => s.hour),
              tickLabelInterval: (_v: unknown, idx: number) =>
                idx % Math.max(1, Math.ceil(series.length / 4)) === 0,
            },
          ]}
          hideLegend
          {...lineChartDefaults("tight")}
        />
      </Box>

      {/* Metric rows */}
      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: "repeat(3, minmax(0, 1fr))",
          gap: 1,
        }}
      >
        <MetricRow label="Peak" value={peak.toFixed(1)} unit="MW" />
        <MetricRow label="Avg" value={avg.toFixed(1)} unit="MW" />
        <MetricRow label="Online" value={`${uptimePct}`} unit="%" />
      </Box>
    </Box>
  );
}

function RingGauge({ value, label }: { value: number; label: string }) {
  return (
    <Box
      sx={{
        p: 1.25,
        borderRadius: "8px",
        border: "1px solid",
        borderColor: "divider",
        display: "flex",
        flexDirection: "column",
        alignItems: "center",
        gap: 0.25,
      }}
    >
      <Box sx={{ width: "100%", height: 96 }}>
        <Gauge
          value={value}
          valueMin={0}
          valueMax={100}
          startAngle={-110}
          endAngle={110}
          innerRadius="72%"
          outerRadius="100%"
          text={() => `${value}%`}
          sx={{
            [`& .${gaugeClasses.valueText}`]: {
              fontSize: 18,
              fontWeight: 700,
            },
            [`& .${gaugeClasses.valueArc}`]: {
              fill: "#0D9488",
            },
            [`& .${gaugeClasses.referenceArc}`]: {
              fill: (t) =>
                t.palette.mode === "dark"
                  ? "rgba(226,232,240,0.08)"
                  : "rgba(15,23,42,0.06)",
            },
          }}
        />
      </Box>
      <Typography
        variant="caption"
        sx={{
          color: "text.secondary",
          fontSize: 11,
          fontWeight: 600,
          mt: 0.25,
        }}
      >
        {label}
      </Typography>
    </Box>
  );
}

function MetricRow({
  label,
  value,
  unit,
}: {
  label: string;
  value: string | number;
  unit?: string;
}) {
  return (
    <Box
      sx={{
        p: 1,
        borderRadius: "6px",
        border: "1px solid",
        borderColor: "divider",
      }}
    >
      <Typography
        variant="caption"
        sx={{
          color: "text.secondary",
          fontSize: 10.5,
          textTransform: "uppercase",
          letterSpacing: "0.06em",
          fontWeight: 600,
          display: "block",
          lineHeight: 1.2,
        }}
      >
        {label}
      </Typography>
      <Stack
        direction="row"
        spacing={0.4}
        sx={{ alignItems: "baseline", mt: 0.25 }}
      >
        <Typography
          sx={{
            fontWeight: 700,
            fontSize: 14,
            color: "text.primary",
            lineHeight: 1,
          }}
        >
          {value}
        </Typography>
        {unit && (
          <Typography
            variant="caption"
            sx={{ color: "text.secondary", fontSize: 10.5, fontWeight: 500 }}
          >
            {unit}
          </Typography>
        )}
      </Stack>
    </Box>
  );
}
