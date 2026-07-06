import { createFileRoute } from "@tanstack/react-router";
import { Card, CardContent, Grid, Stack, Typography } from "@mui/material";
import { BarChart, LineChart, PieChart } from "@mui/x-charts";
import { PageHeader } from "@/components/PageHeader";
import { StatCard } from "@/components/StatCard";
import { RangeControls } from "@/components/RangeControls";
import { useChartHeight } from "@/lib/useChartHeight";
import BoltRoundedIcon from "@mui/icons-material/BoltRounded";
import AttachMoneyRoundedIcon from "@mui/icons-material/AttachMoneyRounded";
import Co2RoundedIcon from "@mui/icons-material/Co2Rounded";
import ParkRoundedIcon from "@mui/icons-material/ParkRounded";
import { useMemo, useState } from "react";
import { useRegion } from "@/contexts/RegionContext";
import { RegionSelector } from "@/components/RegionSelector";
import {
  useTurbines,
  useFleetSeries,
  computeFleetMetrics,
  RANGES,
  TARIFF_USD_PER_MWH,
  type RangeId,
} from "@/lib/data";
import {
  CHART_PALETTE,
  barChartDefaults,
  lineChartDefaults,
} from "@/lib/chartTheme";

export const Route = createFileRoute("/energy")({
  head: () => ({ meta: [{ title: "Energy — Chennai WindOps" }] }),
  component: EnergyPage,
});

// Grams of CO₂ avoided per MWh of wind energy (US grid average displacement).
const CO2_KG_PER_MWH = 472;
// Sequestration estimate: one mature tree absorbs ~22 kg CO₂/year. Same factor
// the EPA equivalency calculator uses; lets the "trees" stat track CO₂ linearly.
const TREES_PER_TONNE_CO2 = 45;

function EnergyPage() {
  const chartH = useChartHeight({ xs: 220, sm: 280, md: 320 });
  const { data: turbines = [] } = useTurbines();
  const { region, filterTurbines } = useRegion();
  const [range, setRange] = useState<RangeId>("24h");

  const regionTurbines = useMemo(
    () => filterTurbines(turbines),
    [filterTurbines, turbines],
  );
  const stats = useMemo(
    () => computeFleetMetrics(regionTurbines),
    [regionTurbines],
  );
  const series = useFleetSeries(stats.power, range);

  // CO₂ avoided so far today = energy MWh × displacement factor / 1000 (→ tonnes).
  const co2Tonnes = useMemo(
    () => +((stats.energyMwh * CO2_KG_PER_MWH) / 1000).toFixed(1),
    [stats.energyMwh],
  );
  const treesEquivalent = Math.round(co2Tonnes * TREES_PER_TONNE_CO2);

  // Distribution split (deterministic ratio: grid 72 / storage 18 / local 10
  // is a credible regional benchmark — kept here as a single source).
  const distribution = useMemo(
    () => [
      { id: 0, value: Math.round(stats.energyMwh * 0.72 * 10) / 10, label: "Grid Export", color: CHART_PALETTE.series[0] },
      { id: 1, value: Math.round(stats.energyMwh * 0.18 * 10) / 10, label: "Storage", color: CHART_PALETTE.series[1] },
      { id: 2, value: Math.round(stats.energyMwh * 0.1 * 10) / 10, label: "Local Use", color: CHART_PALETTE.series[2] },
    ],
    [stats.energyMwh],
  );

  // Weekly revenue derived from the live energy estimate × tariff with a
  // realistic 5-day variation pattern (deterministic so it doesn't jitter on
  // re-render). Today's value uses the live MWh figure.
  const weeklyRevenue = useMemo(() => {
    const todayUsd = Math.round(stats.energyMwh * TARIFF_USD_PER_MWH);
    const pattern = [0.92, 1.0, 0.83, 0.74, 1.15, 1.28, 1.06];
    const todayIdx = new Date().getDay(); // 0=Sun
    // Shift so Mon is index 0 in the chart.
    const ordered = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
    return ordered.map((day, i) => {
      const dayOfWeek = (i + 1) % 7; // Mon=1, ..., Sun=0
      const factor = pattern[i];
      const isToday = dayOfWeek === todayIdx;
      return {
        day,
        usd: isToday ? todayUsd : Math.round(todayUsd * factor),
      };
    });
  }, [stats.energyMwh]);

  return (
    <>
      <PageHeader
        title="Energy"
        subtitle={`${region?.name ?? "All regions"} · production, distribution & revenue`}
        actions={<RegionSelector />}
      />

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 6, sm: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="Generated Today"
            value={stats.energyMwh.toFixed(1)}
            unit="MWh"
            accent={CHART_PALETTE.primary}
            icon={<BoltRoundedIcon />}
            trend={{ dir: "up", text: "Live" }}
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="Revenue Today"
            value={`$${stats.revenueUsd.toLocaleString()}`}
            accent={CHART_PALETTE.series[2]}
            icon={<AttachMoneyRoundedIcon />}
            trend={{ dir: "up", text: `@$${TARIFF_USD_PER_MWH}/MWh` }}
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="CO₂ Avoided"
            value={co2Tonnes.toLocaleString()}
            unit="tonnes"
            accent={CHART_PALETTE.good}
            icon={<Co2RoundedIcon />}
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="Trees Equivalent"
            value={treesEquivalent.toLocaleString()}
            accent="#16A34A"
            icon={<ParkRoundedIcon />}
          />
        </Grid>
      </Grid>

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, lg: 8 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Stack
                direction="row"
                sx={{
                  alignItems: "flex-start",
                  justifyContent: "space-between",
                  gap: 1,
                  flexWrap: "wrap",
                  mb: 1,
                }}
              >
                <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                  Power production · {RANGES[range].label}
                </Typography>
                <RangeControls value={range} onChange={setRange} />
              </Stack>
              <LineChart
                height={chartH}
                xAxis={[
                  {
                    scaleType: "point",
                    data: series.map((s) => s.label),
                    tickLabelInterval: (_v: unknown, idx: number) =>
                      idx % Math.max(1, Math.ceil(series.length / 8)) === 0,
                  },
                ]}
                series={[
                  {
                    data: series.map((s) => s.mw),
                    area: true,
                    color: CHART_PALETTE.primary,
                    showMark: false,
                    label: "MW",
                    curve: "monotoneX",
                  },
                ]}
                hideLegend
                {...lineChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, lg: 4 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                Energy distribution (MWh)
              </Typography>
              <PieChart
                series={[
                  {
                    data: distribution,
                    innerRadius: 60,
                    outerRadius: 110,
                    paddingAngle: 2,
                    cornerRadius: 6,
                  },
                ]}
                height={chartH}
                margin={{ left: 8, right: 8, top: 8, bottom: 8 }}
              />
            </CardContent>
          </Card>
        </Grid>
        <Grid size={12}>
          <Card>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                Weekly revenue (USD)
              </Typography>
              <BarChart
                height={chartH}
                xAxis={[
                  { scaleType: "band", data: weeklyRevenue.map((d) => d.day) },
                ]}
                series={[
                  {
                    data: weeklyRevenue.map((d) => d.usd),
                    color: CHART_PALETTE.series[2],
                    label: "USD",
                  },
                ]}
                hideLegend
                {...barChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </>
  );
}
