import { createFileRoute } from "@tanstack/react-router";
import { Card, CardContent, Grid, Typography } from "@mui/material";
import { LineChart, BarChart, ScatterChart } from "@mui/x-charts";
import { PageHeader } from "@/components/PageHeader";
import { StatCard } from "@/components/StatCard";
import TrendingUpRoundedIcon from "@mui/icons-material/TrendingUpRounded";
import SpeedRoundedIcon from "@mui/icons-material/SpeedRounded";
import EqualizerRoundedIcon from "@mui/icons-material/EqualizerRounded";
import {
  useTurbines,
  computeFleetMetrics,
} from "@/lib/data";
import { useChartHeight } from "@/lib/useChartHeight";
import { useMemo } from "react";
import { useRegion } from "@/contexts/RegionContext";
import { RegionSelector } from "@/components/RegionSelector";
import {
  CHART_PALETTE,
  barChartDefaults,
  lineChartDefaults,
} from "@/lib/chartTheme";

export const Route = createFileRoute("/performance")({
  head: () => ({ meta: [{ title: "Performance — Chennai WindOps" }] }),
  component: PerformancePage,
});

const MONTHS = [
  "Jan", "Feb", "Mar", "Apr", "May", "Jun",
  "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
];

function PerformancePage() {
  const { data: turbines = [] } = useTurbines();
  const { region, filterTurbines } = useRegion();
  const chartH = useChartHeight({ xs: 220, sm: 280, md: 320 });

  const regionTurbines = useMemo(
    () => filterTurbines(turbines),
    [filterTurbines, turbines],
  );
  const stats = useMemo(
    () => computeFleetMetrics(regionTurbines),
    [regionTurbines],
  );

  // Power curve (wind speed × power) — every turbine in the region as a point.
  const scatter = useMemo(
    () =>
      regionTurbines.map((t) => ({
        x: t.wind_speed,
        y: t.power_mw,
        id: t.id,
      })),
    [regionTurbines],
  );

  // Specific yield = energy produced / installed capacity. Use today's energy
  // and current capacity → kWh per kW.
  const specificYield = stats.capacity
    ? +(stats.energyMwh / stats.capacity).toFixed(2)
    : 0;
  // Performance ratio: actual / theoretical max at this wind speed. Approx via
  // capFactor / 0.83 (typical Betz-adjusted theoretical) capped at 100.
  const performanceRatio = Math.min(
    100,
    Math.round(stats.capFactor / 0.83),
  );

  // Monthly MWh — scale a seasonal pattern by the current fleet power so the
  // chart adjusts to the selected region.
  const monthly = useMemo(() => {
    const seasonal = [
      0.74, 0.71, 0.83, 0.88, 0.97, 1.0, 1.06, 1.02, 0.9, 0.84, 0.77, 0.72,
    ];
    // Pivot value: fleet running at current capFactor for a 30-day month (× 24h).
    const monthlyAtRef = stats.power * 24 * 30;
    return seasonal.map((f) => Math.round(monthlyAtRef * f));
  }, [stats.power]);

  return (
    <>
      <PageHeader
        title="Performance Analytics"
        subtitle={`${region?.name ?? "All regions"} · power curves, yields & efficiency trends`}
        actions={<RegionSelector />}
      />

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, sm: 4 }} sx={{ display: "flex" }}>
          <StatCard
            label="Specific yield"
            value={specificYield.toFixed(2)}
            unit="kWh/kW"
            accent={CHART_PALETTE.primary}
            icon={<TrendingUpRoundedIcon />}
            trend={{ dir: "up", text: "Live" }}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }} sx={{ display: "flex" }}>
          <StatCard
            label="Performance ratio"
            value={`${performanceRatio}%`}
            accent={CHART_PALETTE.good}
            icon={<SpeedRoundedIcon />}
            trend={{ dir: "up", text: "Live" }}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }} sx={{ display: "flex" }}>
          <StatCard
            label="Capacity factor"
            value={`${stats.capFactor}%`}
            accent={CHART_PALETTE.series[1]}
            icon={<EqualizerRoundedIcon />}
            trend={{ dir: "up", text: "Live" }}
          />
        </Grid>
      </Grid>

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, lg: 7 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                Monthly energy production (MWh)
              </Typography>
              <BarChart
                height={chartH}
                xAxis={[{ scaleType: "band", data: MONTHS }]}
                series={[
                  {
                    data: monthly,
                    color: CHART_PALETTE.primary,
                    label: "MWh",
                  },
                ]}
                hideLegend
                {...barChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>
        <Grid size={{ xs: 12, lg: 5 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                Power curve · wind vs output
              </Typography>
              <ScatterChart
                height={chartH}
                series={[
                  {
                    data: scatter,
                    label: "Turbines",
                    color: CHART_PALETTE.series[1],
                    markerSize: 4,
                  },
                ]}
                xAxis={[{ label: "Wind speed (km/h)" }]}
                yAxis={[{ label: "Power (MW)" }]}
                {...lineChartDefaults("default")}
              />
            </CardContent>
          </Card>
        </Grid>
        <Grid size={12} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
                Year-over-year output (MWh)
              </Typography>
              <LineChart
                height={chartH}
                xAxis={[{ scaleType: "point", data: MONTHS }]}
                series={[
                  {
                    data: monthly,
                    label: "This year",
                    color: CHART_PALETTE.primary,
                    area: true,
                    showMark: false,
                    curve: "monotoneX",
                  },
                  {
                    data: monthly.map((m) => Math.round(m * 0.92)),
                    label: "Last year",
                    color: CHART_PALETTE.reference,
                    showMark: false,
                    curve: "monotoneX",
                  },
                ]}
                {...lineChartDefaults("default")}
              />
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </>
  );
}
