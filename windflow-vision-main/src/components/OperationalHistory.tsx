import { useMemo, useState } from "react";
import {
  Alert,
  Box,
  Card,
  CardContent,
  Chip,
  LinearProgress,
  Stack,
  Tab,
  Tabs,
  Typography,
} from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import { BarChart, LineChart } from "@mui/x-charts";
import { useChartHeight } from "@/lib/useChartHeight";
import { turbineChipColor } from "@/lib/status";
import {
  CHART_PALETTE,
  barChartDefaults,
  lineChartDefaults,
} from "@/lib/chartTheme";
import {
  generateOpsTimeline,
  useTurbineHistory,
  type OpsPeriod,
  type OpsRow,
  type Turbine,
} from "@/lib/data";
import { hasWindopsApi } from "@/lib/windops-api";

const PERIOD_LABELS: Record<OpsPeriod, string> = {
  hourly: "Hourly",
  daily: "Daily",
  weekly: "Weekly",
  monthly: "Monthly",
};

const fmtNum = (v: unknown): string =>
  typeof v === "number" ? v.toLocaleString("en-US") : String(v ?? "");
const fmt1 = (v: unknown): string =>
  typeof v === "number" ? v.toFixed(1) : String(v ?? "");
const fmt3 = (v: unknown): string =>
  typeof v === "number" ? v.toFixed(3) : String(v ?? "");

const cols: GridColDef[] = [
  { field: "date", headerName: "Date", width: 82 },
  { field: "time", headerName: "Time", width: 58 },
  { field: "grpm", headerName: "GRPM", width: 62, type: "number", valueFormatter: fmtNum },
  { field: "rrpm", headerName: "RRPM", width: 60, type: "number", valueFormatter: fmt1 },
  { field: "wind_spd", headerName: "Wind", width: 58, type: "number", valueFormatter: fmt1 },
  {
    field: "status",
    headerName: "Status",
    width: 90,
    renderCell: (p) => (
      <Chip
        size="small"
        label={p.value as string}
        color={turbineChipColor(p.value as string)}
        variant="outlined"
        sx={{ textTransform: "capitalize", fontWeight: 500 }}
      />
    ),
  },
  { field: "power", headerName: "Power", width: 72, type: "number", valueFormatter: fmtNum },
  { field: "r_volt", headerName: "R Vlt", width: 62, type: "number", valueFormatter: fmt1 },
  { field: "y_volt", headerName: "Y Vlt", width: 62, type: "number", valueFormatter: fmt1 },
  { field: "b_volt", headerName: "B Vlt", width: 62, type: "number", valueFormatter: fmt1 },
  { field: "r_cur", headerName: "R Cur", width: 60, type: "number", valueFormatter: fmt1 },
  { field: "y_cur", headerName: "Y Cur", width: 60, type: "number", valueFormatter: fmt1 },
  { field: "b_cur", headerName: "B Cur", width: 60, type: "number", valueFormatter: fmt1 },
  { field: "power_fact", headerName: "PF", width: 58, type: "number", valueFormatter: fmt3 },
  { field: "freq", headerName: "Freq", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "ambt", headerName: "Ambt", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "nacel", headerName: "Nacl", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "gear", headerName: "Gear", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "gen1", headerName: "Gen1", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "gen2", headerName: "Gen2", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "bear", headerName: "Bear", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "cntrl", headerName: "Ctrl", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "hydr", headerName: "Hydr", width: 56, type: "number", valueFormatter: fmt1 },
  { field: "gen0_kwh", headerName: "G0 kWh", width: 76, type: "number", valueFormatter: fmtNum },
  { field: "gen1_kwh", headerName: "G1 kWh", width: 76, type: "number", valueFormatter: fmtNum },
  { field: "gen2_kwh", headerName: "G2 kWh", width: 76, type: "number", valueFormatter: fmtNum },
  { field: "total_kwh", headerName: "Tot kWh", width: 82, type: "number", valueFormatter: fmtNum },
  { field: "total_hrs", headerName: "Tot Hrs", width: 72, type: "number", valueFormatter: fmtNum },
  { field: "gen1_hrs", headerName: "G1 Hrs", width: 68, type: "number", valueFormatter: fmtNum },
  { field: "gen2_hrs", headerName: "G2 Hrs", width: 68, type: "number", valueFormatter: fmtNum },
  { field: "run_hrs", headerName: "Run Hrs", width: 72, type: "number", valueFormatter: fmtNum },
];

export function OperationalHistory({ turbine }: { turbine: Turbine }) {
  const [period, setPeriod] = useState<OpsPeriod>("hourly");
  const chartH = useChartHeight({ xs: 180, sm: 220, md: 240 });
  const liveApi = hasWindopsApi();
  const { data: historyRows, isLoading, isFetching } = useTurbineHistory(turbine.id, period);

  const rows = useMemo((): OpsRow[] => {
    if (liveApi) return historyRows ?? [];
    return generateOpsTimeline(turbine, period);
  }, [liveApi, historyRows, turbine, period]);

  // chart wants oldest→newest left-to-right
  const chartData = useMemo(() => [...rows].reverse(), [rows]);
  const xLabels = useMemo(
    () =>
      chartData.map((r) =>
        period === "hourly" ? r.time : period === "monthly" ? r.date.slice(0, 7) : r.date,
      ),
    [chartData, period],
  );

  const totals = useMemo(() => {
    const power = rows.reduce((s, r) => s + r.power, 0);
    const avgPower = rows.length ? Math.round(power / rows.length) : 0;
    const onlinePct = rows.length
      ? Math.round((rows.filter((r) => r.status === "online").length / rows.length) * 100)
      : 0;
    const maxPower = rows.reduce((m, r) => (r.power > m ? r.power : m), 0);
    const totalKwhWindow = rows.reduce((s, r, i) => {
      if (i === rows.length - 1) return s;
      return s + (rows[i].total_kwh - rows[i + 1].total_kwh);
    }, 0);
    return { avgPower, onlinePct, maxPower, totalKwhWindow };
  }, [rows]);

  const emptyLive = liveApi && !isLoading && rows.length === 0;

  return (
    <Card>
      <CardContent>
        <Stack
          direction={{ xs: "column", sm: "row" }}
          spacing={2}
          sx={{ alignItems: { sm: "center" }, justifyContent: "space-between", mb: 2 }}
        >
          <Box>
            <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
              Operational history
            </Typography>
            <Typography variant="caption" sx={{ color: "text.secondary" }}>
              {liveApi
                ? "Stored MQTT telemetry from TimescaleDB"
                : "SCADA-style snapshots over the selected period"}
            </Typography>
          </Box>
          <Tabs
            value={period}
            onChange={(_, v: OpsPeriod) => setPeriod(v)}
            variant="scrollable"
            scrollButtons={false}
            sx={{
              minHeight: 36,
              "& .MuiTab-root": {
                minHeight: 36,
                py: 0.75,
                px: 1.5,
                fontSize: 13,
                fontWeight: 600,
                textTransform: "none",
              },
            }}
          >
            {(Object.keys(PERIOD_LABELS) as OpsPeriod[]).map((p) => (
              <Tab key={p} value={p} label={PERIOD_LABELS[p]} />
            ))}
          </Tabs>
        </Stack>

        {liveApi && (isLoading || isFetching) && <LinearProgress sx={{ mb: 2 }} />}

        {emptyLive && (
          <Alert severity="info" variant="outlined" sx={{ mb: 2 }}>
            No telemetry received yet for this turbine. Rows appear here after the gateway publishes
            to MQTT and the server stores messages in <code>telemetry_events</code>.
          </Alert>
        )}

        {!emptyLive && (
          <>
            {/* Summary chips */}
            <Stack
              direction="row"
              spacing={1}
              sx={{ flexWrap: "wrap", gap: 1, mb: 2 }}
              useFlexGap
            >
              <SummaryChip label="Avg power" value={`${totals.avgPower.toLocaleString()} kW`} />
              <SummaryChip label="Peak power" value={`${totals.maxPower.toLocaleString()} kW`} />
              <SummaryChip label="Uptime" value={`${totals.onlinePct}%`} />
              <SummaryChip
                label="Energy in window"
                value={`${Math.round(totals.totalKwhWindow / 1000).toLocaleString()} MWh`}
              />
            </Stack>

            {/* Charts row */}
            <Box
              sx={{
                display: "grid",
                gap: 2,
                gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
                mb: 2.5,
              }}
            >
              <Box>
                <Typography
                  variant="caption"
                  sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
                >
                  Power output (kW)
                </Typography>
                <LineChart
                  height={chartH}
                  series={[
                    {
                      data: chartData.map((r) => r.power),
                      color: CHART_PALETTE.primary,
                      label: "Power",
                      area: true,
                      showMark: false,
                    },
                  ]}
                  xAxis={[{ scaleType: "point", data: xLabels }]}
                  hideLegend
                  {...lineChartDefaults("tight")}
                />
              </Box>
              <Box>
                <Typography
                  variant="caption"
                  sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
                >
                  Wind speed (m/s)
                </Typography>
                <BarChart
                  height={chartH}
                  series={[
                    {
                      data: chartData.map((r) => r.wind_spd),
                      color: "#64748B",
                      label: "Wind",
                    },
                  ]}
                  xAxis={[{ scaleType: "band", data: xLabels }]}
                  margin={{ left: 10, right: 12, top: 14, bottom: 10 }}
                />
              </Box>
            </Box>

            {/* Table — DataGrid handles horizontal scroll natively */}
            <Box
              sx={{
                width: "100%",
                height: { xs: 520, md: 560 },
              }}
            >
              <DataGrid
                rows={rows}
                columns={cols}
                density="compact"
                disableRowSelectionOnClick
                pageSizeOptions={[10, 25, 50]}
                initialState={{
                  pagination: { paginationModel: { pageSize: 25 } },
                }}
                sx={{
                  border: 0,
                  "& .MuiDataGrid-columnHeaders": {
                    background: "transparent",
                    fontWeight: 600,
                  },
                  "& .MuiDataGrid-columnHeader, & .MuiDataGrid-cell": {
                    px: 0.5,
                  },
                  "& .MuiDataGrid-cell:focus, & .MuiDataGrid-cell:focus-within": {
                    outline: "none",
                  },
                  "& .MuiDataGrid-cell[data-field]:not([data-field='status']):not([data-field='date']):not([data-field='time'])":
                    {
                      fontFamily: "ui-monospace, SFMono-Regular, Menlo, monospace",
                      fontSize: 12,
                    },
                }}
              />
            </Box>
          </>
        )}
      </CardContent>
    </Card>
  );
}

function SummaryChip({ label, value }: { label: string; value: string }) {
  return (
    <Box
      sx={{
        px: 1.25,
        py: 0.5,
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
          display: "block",
          lineHeight: 1.2,
        }}
      >
        {label}
      </Typography>
      <Typography
        variant="body2"
        sx={{
          fontWeight: 600,
          fontFamily: "ui-monospace, SFMono-Regular, Menlo, monospace",
          fontSize: 13,
        }}
      >
        {value}
      </Typography>
    </Box>
  );
}
