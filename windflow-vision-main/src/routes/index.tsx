import { createFileRoute } from "@tanstack/react-router";
import {
  Box,
  Card,
  CardContent,
  Grid,
  Stack,
  Typography,
  LinearProgress,
  Button,
  Alert,
} from "@mui/material";
import { LineChart, BarChart } from "@mui/x-charts";
import CycloneIcon from '@mui/icons-material/Cyclone';
import BoltRoundedIcon from "@mui/icons-material/BoltRounded";
import TrendingUpRoundedIcon from "@mui/icons-material/TrendingUpRounded";
import WbSunnyRoundedIcon from "@mui/icons-material/WbSunnyRounded";
import AttachMoneyRoundedIcon from "@mui/icons-material/AttachMoneyRounded";
import VerifiedRoundedIcon from "@mui/icons-material/VerifiedRounded";
import { PageHeader } from "@/components/PageHeader";
import { StatCard } from "@/components/StatCard";
import { WindFarmMap } from "@/components/WindFarmMap";
import { RangeControls } from "@/components/RangeControls";
import {
  useTurbines,
  useAlarms,
  useMaintenance,
  useFleetSeries,
  computeFleetMetrics,
  REGIONS,
  RANGES,
  TARIFF_USD_PER_MWH,
  type RangeId,
} from "@/lib/data";
import { useMemo, useState, useEffect } from "react";
import { TurbineHoverCard } from "@/components/TurbineHoverCard";
import { getBackgroundVideoUrl } from "@/lib/videoStorage";
import { useChartHeight } from "@/lib/useChartHeight";
import { KeyPerformancePanel } from "@/components/KeyPerformancePanel";
import { RegionSelector } from "@/components/RegionSelector";
import { alarmChipColor, turbineColor } from "@/lib/status";
import { useRegion } from "@/contexts/RegionContext";
import {
  CHART_PALETTE,
  barChartDefaults,
  lineChartDefaults,
} from "@/lib/chartTheme";

// Small section header — matches the title pattern used elsewhere in the app:
// "subtitle1" title (semibold, slightly tight tracking) + muted caption below.
function SectionTitle({
  title,
  caption,
}: {
  title: string;
  caption?: string;
}) {
  return (
    <Box sx={{ mb: 1.5 }}>
      <Typography
        variant="subtitle1"
        sx={{ fontWeight: 600, letterSpacing: "-0.01em" }}
      >
        {title}
      </Typography>
      {caption && (
        <Typography variant="caption" sx={{ color: "text.secondary" }}>
          {caption}
        </Typography>
      )}
    </Box>
  );
}

export const Route = createFileRoute("/")({
  head: () => ({
    meta: [
      { title: "Overview — Chennai WindOps" },
      { name: "description", content: "Wind farm real-time overview dashboard." },
    ],
  }),
  component: Overview,
});

function Overview() {
  const { data: turbines = [], isLoading } = useTurbines();
  const { data: alarms = [] } = useAlarms();
  const { data: maintenance = [] } = useMaintenance();
  const chartH = useChartHeight({ xs: 200, sm: 240, md: 260 });
  const { region, isAll, filterTurbines } = useRegion();
  // The boat is now selection-based: click a map marker to pin the panel,
  // click the close button to dismiss. The side list no longer drives it.
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [range, setRange] = useState<RangeId>("24h");

  // Fetch the user's uploaded background video once and share it with the
  // boat so we don't allocate a new ObjectURL on every selection change.
  const [videoUrl, setVideoUrl] = useState<string | null>(null);
  useEffect(() => {
    let alive = true;
    let url: string | null = null;
    getBackgroundVideoUrl().then((u) => {
      if (!alive) {
        if (u) URL.revokeObjectURL(u);
        return;
      }
      if (u) {
        url = u;
        setVideoUrl(u);
      }
    });
    return () => {
      alive = false;
      if (url) URL.revokeObjectURL(url);
    };
  }, []);

  const regionTurbines = useMemo(
    () => filterTurbines(turbines),
    [filterTurbines, turbines],
  );

  const selectedTurbine = useMemo(
    () =>
      selectedId !== null
        ? (turbines.find((t) => t.id === selectedId) ?? null)
        : null,
    [selectedId, turbines],
  );

  // Center / zoom / maxZoom passed to the map. "All" gives a wider view that
  // contains every region; a specific region zooms in on it.
  const mapView = useMemo(() => {
    if (isAll) {
      // Geometric centre of the three anchors — keeps every cluster on-screen.
      const cy = REGIONS.reduce((s, r) => s + r.lat, 0) / REGIONS.length;
      const cx = REGIONS.reduce((s, r) => s + r.lng, 0) / REGIONS.length;
      return { center: { lat: cy, lng: cx }, zoom: 11, maxZoom: 23 };
    }
    return {
      center: { lat: region!.lat, lng: region!.lng },
      zoom: region!.zoom,
      maxZoom: 23,
    };
  }, [isAll, region]);

  const stats = useMemo(() => computeFleetMetrics(regionTurbines), [regionTurbines]);

  // Live, rolling power series driven by the user-selected range. Tail point
  // is patched with current fleet power so the line tracks live values.
  const liveSeries = useFleetSeries(stats.power, range);

  // Power output by deterministic location bucket (Sector N/S/E/W) for the
  // SCADA analytics bar chart at the bottom.
  const SECTORS = ["Sector N", "Sector S", "Sector E", "Sector W"];
  const byLocation = useMemo(() => {
    const buckets = SECTORS.map((label) => ({ label, mw: 0, count: 0, cap: 0 }));
    for (const t of regionTurbines) {
      const idx = (t.id - 1) % SECTORS.length;
      buckets[idx].mw += t.power_mw;
      buckets[idx].cap += t.capacity_mw;
      buckets[idx].count += 1;
    }
    return buckets;
  }, [regionTurbines]);

  // Operational status breakdown (live counts by status) for the activity row.
  const statusBreakdown = useMemo(
    () => ({
      online: stats.online,
      standby: stats.standby,
      maintenance: stats.maintenance,
      offline: stats.offline,
    }),
    [stats],
  );

  // Combined, time-ordered activity feed (latest alarms + maintenance events).
  const activity = useMemo(() => {
    const turbineName = (id: number | null) =>
      id == null ? "Fleet" : (turbines.find((t) => t.id === id)?.name ?? `T-${id}`);
    const fromAlarms = alarms.slice(0, 8).map((a) => ({
      key: `a-${a.id}`,
      kind: "alarm" as const,
      severity: a.severity,
      title: a.title,
      subtitle: `${turbineName(a.turbine_id)} · ${a.message}`,
      ts: a.created_at,
    }));
    const fromMaint = maintenance.slice(0, 8).map((m) => ({
      key: `m-${m.id}`,
      kind: "maintenance" as const,
      severity: m.status === "critical" ? "critical" : ("info" as const),
      title: m.task,
      subtitle: `${turbineName(m.turbine_id)} · ${m.status.replace("_", " ")}${m.technician ? ` · ${m.technician}` : ""}`,
      ts: m.scheduled_for,
    }));
    return [...fromAlarms, ...fromMaint]
      .sort((a, b) => (a.ts < b.ts ? 1 : -1))
      .slice(0, 6);
  }, [alarms, maintenance, turbines]);

  return (
    <>
      <PageHeader
        title="Wind Farm Overview"
        subtitle={
          region
            ? `${region.name} · real-time monitoring`
            : "All regions · real-time monitoring"
        }
        actions={
          <Stack direction="row" spacing={1.5} sx={{ alignItems: "center" }}>
            <RegionSelector />
            <Button variant="contained">Export Snapshot</Button>
          </Stack>
        }
      />

      {isLoading && <LinearProgress sx={{ mb: 2, borderRadius: '8px' }} />}

      <Grid
        container
        spacing={{ xs: 1.5, sm: 2, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid
          size={{ xs: 6, sm: 4, md: 4, lg: 2 }}
          sx={{ display: "flex" }}
        >
          <StatCard
            label="Turbines online"
            value={`${stats.online}`}
            unit={`/ ${stats.total}`}
            icon={<CycloneIcon />}
            trend={{ dir: "up", text: `${stats.onlinePct}%` }}
            accent="#0D9488"
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 4, lg: 2 }} sx={{ display: "flex" }}>
          <StatCard
            label="Total power output"
            value={stats.powerStr}
            unit="MW"
            icon={<BoltRoundedIcon />}
            trend={{ dir: "up", text: "Live" }}
            accent="#0EA5E9"
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 4, lg: 2 }} sx={{ display: "flex" }}>
          <StatCard
            label="Capacity factor"
            value={`${stats.capFactor}%`}
            icon={<TrendingUpRoundedIcon />}
            trend={{ dir: "up", text: "Live" }}
            accent="#7C3AED"
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 4, lg: 2 }} sx={{ display: "flex" }}>
          <StatCard
            label="Energy today"
            value={stats.energyMwh.toFixed(1)}
            unit="MWh"
            icon={<WbSunnyRoundedIcon />}
            trend={{ dir: "up", text: "Today" }}
            accent="#D97706"
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 4, lg: 2 }} sx={{ display: "flex" }}>
          <StatCard
            label="Revenue today"
            value={`$${stats.revenueUsd.toLocaleString()}`}
            icon={<AttachMoneyRoundedIcon />}
            trend={{ dir: "up", text: `@$${TARIFF_USD_PER_MWH}/MWh` }}
            accent="#16A34A"
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 6, md: 4, lg: 2 }} sx={{ display: "flex" }}>
          <StatCard
            label="Availability"
            value={`${stats.availability}%`}
            icon={<VerifiedRoundedIcon />}
            accent="#0D9488"
          />
        </Grid>
      </Grid>

      {/* ===== MAP + KEY PERFORMANCE ROW ===== */}
      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, lg: 8 }} sx={{ display: "flex" }}>
          <Box sx={{ position: "relative", width: "100%", height: "100%", display: "flex", flexDirection: "column", gap: { xs: 1.5, md: 0 } }}>
            <WindFarmMap
              turbines={regionTurbines}
              onSelectTurbine={setSelectedId}
              height={{ xs: 360, md: 480 }}
              fill
              center={mapView.center}
              zoom={mapView.zoom}
              maxZoom={mapView.maxZoom}
              showGraticule
              activeRegionId={region?.id ?? null}
            >
              {/* On md+ the boat overlays the map (and stays visible in fullscreen).
                  On mobile the overlay is hidden — the card renders below the map
                  instead, so its content isn't clipped by the small map area. */}
              {selectedTurbine && (
                <Box
                  sx={{
                    position: "absolute",
                    left: 12,
                    bottom: 12,
                    width: 320,
                    zIndex: 1100,
                    display: { xs: "none", md: "block" },
                    animation: "boat-enter 220ms ease",
                    "@keyframes boat-enter": {
                      "0%": { opacity: 0, transform: "translateY(8px)" },
                      "100%": { opacity: 1, transform: "translateY(0)" },
                    },
                  }}
                >
                  <TurbineHoverCard
                    turbine={selectedTurbine}
                    videoUrl={videoUrl}
                    onClose={() => setSelectedId(null)}
                  />
                </Box>
              )}
            </WindFarmMap>
            {selectedTurbine && (
              <Box sx={{ display: { xs: "block", md: "none" } }}>
                <TurbineHoverCard
                  turbine={selectedTurbine}
                  videoUrl={videoUrl}
                  onClose={() => setSelectedId(null)}
                />
              </Box>
            )}
          </Box>
        </Grid>

        <Grid size={{ xs: 12, lg: 4 }} sx={{ display: "flex" }}>
          <Card sx={{ width: "100%", height: "100%" }}>
            <CardContent
              sx={{
                height: "100%",
                display: "flex",
                flexDirection: "column",
                "&:last-child": { pb: 2 },
              }}
            >
              <KeyPerformancePanel
                turbines={regionTurbines}
                series={liveSeries.map((p) => ({ hour: p.label, mw: p.mw }))}
                rangeLabel={RANGES[range].label}
              />
            </CardContent>
          </Card>
        </Grid>
      </Grid>
      {/* ===== ANALYTICS ROW ===== */}
      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ alignItems: "stretch", mb: 3 }}
      >
        {/* Power output trend */}
        <Grid size={{ xs: 12, lg: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ width: "100%", height: "100%" }}>
            <CardContent>
              <Stack
                direction="row"
                sx={{
                  alignItems: "flex-start",
                  justifyContent: "space-between",
                  gap: 1,
                  flexWrap: "wrap",
                  mb: 1.5,
                }}
              >
                <SectionTitle
                  title="Power output trend"
                  caption={`Live · ${RANGES[range].interval} ticks · last ${RANGES[range].label}`}
                />
                <RangeControls value={range} onChange={setRange} />
              </Stack>
              <LineChart
                height={chartH}
                series={[
                  {
                    data: liveSeries.map((s) => s.mw),
                    area: true,
                    color: CHART_PALETTE.primary,
                    showMark: false,
                    label: "Fleet output (MW)",
                    curve: "monotoneX",
                  },
                ]}
                xAxis={[
                  {
                    scaleType: "point",
                    data: liveSeries.map((s) => s.label),
                    tickLabelInterval: (_v: unknown, idx: number) =>
                      idx % Math.max(1, Math.ceil(liveSeries.length / 8)) === 0,
                  },
                ]}
                hideLegend
                {...lineChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>

        {/* Power output by location */}
        <Grid size={{ xs: 12, sm: 6, lg: 3 }} sx={{ display: "flex" }}>
          <Card sx={{ width: "100%", height: "100%" }}>
            <CardContent>
              <SectionTitle
                title="Power by location"
                caption="MW per sector"
              />
              <BarChart
                height={chartH}
                xAxis={[
                  {
                    scaleType: "band",
                    data: byLocation.map((b) => b.label.replace("Sector ", "")),
                  },
                ]}
                series={[
                  {
                    data: byLocation.map((b) => +b.mw.toFixed(1)),
                    color: CHART_PALETTE.primary,
                    label: "MW",
                  },
                ]}
                hideLegend
                {...barChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>

        {/* Power locations comparison — load vs capacity per sector */}
        <Grid size={{ xs: 12, sm: 6, lg: 3 }} sx={{ display: "flex" }}>
          <Card sx={{ width: "100%", height: "100%" }}>
            <CardContent>
              <SectionTitle
                title="Load vs capacity"
                caption="MW by sector"
              />
              <BarChart
                height={chartH}
                xAxis={[
                  {
                    scaleType: "band",
                    data: byLocation.map((b) => b.label.replace("Sector ", "")),
                  },
                ]}
                series={[
                  {
                    id: "load",
                    data: byLocation.map((b) => +b.mw.toFixed(1)),
                    color: CHART_PALETTE.primary,
                    label: "Load",
                  },
                  {
                    id: "cap",
                    data: byLocation.map((b) => +b.cap.toFixed(1)),
                    color: CHART_PALETTE.reference,
                    label: "Capacity",
                  },
                ]}
                hideLegend
                {...barChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>
      </Grid>
      {/* ===== OPERATIONAL STATUS + ACTIVITY ROW ===== */}
      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ width: "100%", height: "100%" }}>
            <CardContent>
              <SectionTitle
                title="Operational status"
                caption="Live turbine status breakdown"
              />
              <Stack spacing={1.25}>
                {(["online", "standby", "maintenance", "offline"] as const).map(
                  (s) => {
                    const count = statusBreakdown[s] ?? 0;
                    const totalForBar = stats.total || 1;
                    const pct = Math.round((count / totalForBar) * 100);
                    return (
                      <Box key={s}>
                        <Stack
                          direction="row"
                          sx={{
                            justifyContent: "space-between",
                            alignItems: "center",
                            mb: 0.5,
                          }}
                        >
                          <Stack
                            direction="row"
                            spacing={1}
                            sx={{ alignItems: "center" }}
                          >
                            <Box
                              sx={{
                                width: 8,
                                height: 8,
                                borderRadius: "50%",
                                bgcolor: turbineColor(s),
                              }}
                            />
                            <Typography
                              variant="body2"
                              sx={{ textTransform: "capitalize", fontWeight: 600 }}
                            >
                              {s}
                            </Typography>
                          </Stack>
                          <Typography
                            variant="caption"
                            sx={{ color: "text.secondary", fontWeight: 600 }}
                          >
                            {count} · {pct}%
                          </Typography>
                        </Stack>
                        <LinearProgress
                          variant="determinate"
                          value={pct}
                          sx={{
                            height: 6,
                            borderRadius: 3,
                            "& .MuiLinearProgress-bar": {
                              backgroundColor: turbineColor(s),
                            },
                          }}
                        />
                      </Box>
                    );
                  },
                )}
              </Stack>
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ width: "100%", height: "100%" }}>
            <CardContent>
              <SectionTitle
                title="Site activity"
                caption="Most recent alarms and maintenance events"
              />
              {activity.length === 0 ? (
                <Alert severity="success" variant="outlined">
                  No recent activity recorded.
                </Alert>
              ) : (
                <Stack spacing={1}>
                  {activity.map((it) => (
                    <Box
                      key={it.key}
                      sx={{
                        p: 1.25,
                        borderRadius: "6px",
                        border: "1px solid",
                        borderColor: "divider",
                        borderLeft: "3px solid",
                        borderLeftColor: `${alarmChipColor(it.severity)}.main`,
                      }}
                    >
                      <Stack
                        direction="row"
                        sx={{
                          justifyContent: "space-between",
                          alignItems: "baseline",
                          mb: 0.25,
                        }}
                      >
                        <Typography
                          variant="body2"
                          sx={{ fontWeight: 600, mr: 1 }}
                        >
                          {it.title}
                        </Typography>
                        <Typography
                          variant="caption"
                          sx={{
                            color: "text.secondary",
                            fontSize: 11,
                            textTransform: "uppercase",
                            letterSpacing: "0.06em",
                          }}
                        >
                          {it.kind}
                        </Typography>
                      </Stack>
                      <Typography
                        variant="caption"
                        sx={{ color: "text.secondary", display: "block" }}
                      >
                        {it.subtitle}
                      </Typography>
                    </Box>
                  ))}
                </Stack>
              )}
            </CardContent>
          </Card>
        </Grid>
      </Grid>


    </>
  );
}

