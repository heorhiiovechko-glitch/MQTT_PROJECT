import { createFileRoute, Link } from "@tanstack/react-router";
import {
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Grid,
  LinearProgress,
  Stack,
  Typography,
  Alert,
} from "@mui/material";
import { LineChart } from "@mui/x-charts";
import {
  CHART_PALETTE,
  lineChartDefaults,
} from "@/lib/chartTheme";
import { RangeControls } from "@/components/RangeControls";
import { useState, useMemo } from "react";
import { type RangeId, RANGES, useFleetSeries, useTurbineSeries } from "@/lib/data";
import ArrowBackRoundedIcon from "@mui/icons-material/ArrowBackRounded";
import BoltRoundedIcon from "@mui/icons-material/BoltRounded";
import AirRoundedIcon from "@mui/icons-material/AirRounded";
import SpeedRoundedIcon from "@mui/icons-material/SpeedRounded";
import ThermostatRoundedIcon from "@mui/icons-material/ThermostatRounded";
import PlaceRoundedIcon from "@mui/icons-material/PlaceRounded";
import { PageHeader } from "@/components/PageHeader";
import { WindFarmMap } from "@/components/WindFarmMap";
import { LiveCameraFeed } from "@/components/LiveCameraFeed";
import { OperationalHistory } from "@/components/OperationalHistory";
import { TurbineCommandPanel } from "@/components/TurbineCommandPanel";
import { useChartHeight } from "@/lib/useChartHeight";
import { alarmChipColor, turbineChipColor } from "@/lib/status";
import {
  useTurbines,
  useAlarms,
  useMaintenance,
} from "@/lib/data";
import { hasWindopsApi } from "@/lib/windops-api";

export const Route = createFileRoute("/turbines/$turbineId")({
  head: () => ({ meta: [{ title: "Turbine — Chennai WindOps" }] }),
  component: TurbineDetailPage,
});

function StatRow({
  icon,
  label,
  value,
  unit,
}: {
  icon: React.ReactNode;
  label: string;
  value: React.ReactNode;
  unit?: string;
}) {
  return (
    <Stack
      direction="row"
      sx={{
        alignItems: "center",
        justifyContent: "space-between",
        py: 1.25,
        borderBottom: "1px solid",
        borderColor: "divider",
        "&:last-of-type": { borderBottom: 0 },
      }}
    >
      <Stack direction="row" spacing={1.5} sx={{ alignItems: "center" }}>
        <Box sx={{ color: "text.secondary", display: "grid", placeItems: "center" }}>
          {icon}
        </Box>
        <Typography variant="body2" sx={{ color: "text.secondary" }}>
          {label}
        </Typography>
      </Stack>
      <Stack direction="row" spacing={0.5} sx={{ alignItems: "baseline" }}>
        <Typography variant="body2" sx={{ fontWeight: 600 }}>
          {value}
        </Typography>
        {unit && (
          <Typography variant="caption" sx={{ color: "text.secondary" }}>
            {unit}
          </Typography>
        )}
      </Stack>
    </Stack>
  );
}

function TurbineDetailPage() {
  const { turbineId } = Route.useParams();
  const chartH = useChartHeight({ xs: 200, sm: 240, md: 300 });
  const id = Number(turbineId);

  const { data: turbines = [], isLoading } = useTurbines();
  const { data: alarms = [] } = useAlarms();
  const { data: tasks = [] } = useMaintenance();

  const turbine = useMemo(() => turbines.find((t) => t.id === id), [turbines, id]);
  const turbineAlarms = useMemo(
    () => alarms.filter((a) => a.turbine_id === id),
    [alarms, id],
  );
  const turbineTasks = useMemo(
    () => tasks.filter((t) => t.turbine_id === id),
    [tasks, id],
  );

  const [range, setRange] = useState<RangeId>("24h");
  const syntheticSeries = useFleetSeries(turbine ? turbine.power_mw || 0 : 0, range);
  const liveSeries = useTurbineSeries(id, range, turbine?.power_mw ?? 0);
  const series = hasWindopsApi() ? liveSeries : syntheticSeries;

  if (isLoading) {
    return <LinearProgress />;
  }

  if (!turbine) {
    return (
      <>
        <PageHeader title="Turbine not found" subtitle={`No turbine with ID ${id}`} />
        <Button
          component={Link}
          to="/turbines"
          startIcon={<ArrowBackRoundedIcon />}
          variant="outlined"
        >
          Back to turbines
        </Button>
      </>
    );
  }

  const capacityPct = Math.min(
    100,
    Math.round((turbine.power_mw / (turbine.capacity_mw || 3.5)) * 100),
  );
  const installed = new Date(turbine.installed_at).toLocaleDateString("en-US", {
    year: "numeric",
    month: "long",
    day: "numeric",
  });

  return (
    <>
      <PageHeader
        title={turbine.name}
        subtitle={`${turbine.model} · installed ${installed}`}
        actions={
          <Stack direction="row" spacing={1.5} sx={{ alignItems: "center" }}>
            <Chip
              label={turbine.status}
              color={turbineChipColor(turbine.status)}
              variant="outlined"
              sx={{ textTransform: "capitalize", fontWeight: 500 }}
            />
            <Button
              component={Link}
              to="/turbines"
              startIcon={<ArrowBackRoundedIcon />}
              variant="outlined"
            >
              Back
            </Button>
          </Stack>
        }
      />

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, md: 4 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Typography
                variant="subtitle1"
                sx={{ fontWeight: 600, mb: 1.5 }}
              >
                Live telemetry
              </Typography>
              <StatRow
                icon={<BoltRoundedIcon fontSize="small" />}
                label="Power output"
                value={turbine.power_mw}
                unit="MW"
              />
              <StatRow
                icon={<SpeedRoundedIcon fontSize="small" />}
                label="Capacity"
                value={turbine.capacity_mw}
                unit="MW"
              />
              <StatRow
                icon={<AirRoundedIcon fontSize="small" />}
                label="Wind speed"
                value={turbine.wind_speed}
                unit="km/h"
              />
              <StatRow
                icon={<SpeedRoundedIcon fontSize="small" />}
                label="Rotor"
                value={turbine.rpm}
                unit="RPM"
              />
              <StatRow
                icon={<ThermostatRoundedIcon fontSize="small" />}
                label="Temperature"
                value={turbine.temperature}
                unit="°C"
              />
              <StatRow
                icon={<PlaceRoundedIcon fontSize="small" />}
                label="Coordinates"
                value={`${turbine.lat.toFixed(4)}, ${turbine.lng.toFixed(4)}`}
              />

              <Divider sx={{ my: 2 }} />
              <Stack
                direction="row"
                sx={{ justifyContent: "space-between", mb: 0.75 }}
              >
                <Typography variant="caption" sx={{ color: "text.secondary" }}>
                  Capacity utilisation
                </Typography>
                <Typography variant="caption" sx={{ fontWeight: 600 }}>
                  {capacityPct}%
                </Typography>
              </Stack>
              <LinearProgress variant="determinate" value={capacityPct} />

              {turbine.imei && (
                <>
                  <Divider sx={{ my: 2 }} />
                  <TurbineCommandPanel imei={turbine.imei} turbineName={turbine.name} />
                </>
              )}
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 8 }} sx={{ display: "flex" }}>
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
                <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                  Power output · {RANGES[range].label}
                </Typography>
                <RangeControls value={range} onChange={setRange} />
              </Stack>
              <LineChart
                height={chartH}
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
                xAxis={[
                  {
                    scaleType: "point",
                    data: series.map((s) => s.label),
                    tickLabelInterval: (_v: unknown, idx: number) =>
                      idx % Math.max(1, Math.ceil(series.length / 8)) === 0,
                  },
                ]}
                hideLegend
                {...lineChartDefaults("tight")}
              />
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 12, lg: 8 }} sx={{ display: "flex" }}>
          <Box sx={{ width: "100%", display: "flex", flexDirection: "column" }}>
            <LiveCameraFeed turbineId={turbine.id} name={turbine.name} />
          </Box>
        </Grid>
        <Grid size={{ xs: 12, lg: 4 }} sx={{ display: "flex" }}>
          <Box
            sx={{
              width: "100%",
              height: "100%",
              display: "flex",
              flexDirection: "column",
              minHeight: { xs: 240, md: 320 },
            }}
          >
            <WindFarmMap
              turbines={[turbine]}
              center={{ lat: turbine.lat, lng: turbine.lng }}
              zoom={14}
              showLegend={false}
              showGraticule
              showRegions={false}
              fill
            />
          </Box>
        </Grid>
      </Grid>

      <Grid container spacing={2.5} sx={{ mb: 3 }}>
        <Grid size={{ xs: 12 }}>
          <OperationalHistory turbine={turbine} />
        </Grid>
      </Grid>

      <Grid container spacing={2.5}>
        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Stack
                direction="row"
                sx={{
                  alignItems: "center",
                  justifyContent: "space-between",
                  mb: 1.5,
                }}
              >
                <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                  Recent alarms
                </Typography>
                <Chip
                  size="small"
                  label={`${turbineAlarms.length} total`}
                  variant="outlined"
                />
              </Stack>
              {turbineAlarms.length === 0 ? (
                <Alert severity="success" variant="outlined">
                  No alarms for this turbine.
                </Alert>
              ) : (
                <Stack spacing={1}>
                  {turbineAlarms.map((a) => (
                    <Box
                      key={a.id}
                      sx={{
                        p: 1.5,
                        borderRadius: "6px",
                        border: "1px solid",
                        borderColor: "divider",
                      }}
                    >
                      <Stack
                        direction="row"
                        sx={{
                          alignItems: "center",
                          justifyContent: "space-between",
                          mb: 0.5,
                        }}
                      >
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {a.title}
                        </Typography>
                        <Chip
                          size="small"
                          label={a.severity}
                          color={alarmChipColor(a.severity)}
                          variant="outlined"
                          sx={{ textTransform: "capitalize" }}
                        />
                      </Stack>
                      <Typography variant="caption" sx={{ color: "text.secondary" }}>
                        {a.message}
                      </Typography>
                    </Box>
                  ))}
                </Stack>
              )}
            </CardContent>
          </Card>
        </Grid>

        <Grid size={{ xs: 12, md: 6 }} sx={{ display: "flex" }}>
          <Card sx={{ height: "100%", width: "100%" }}>
            <CardContent>
              <Stack
                direction="row"
                sx={{
                  alignItems: "center",
                  justifyContent: "space-between",
                  mb: 1.5,
                }}
              >
                <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                  Maintenance history
                </Typography>
                <Chip
                  size="small"
                  label={`${turbineTasks.length} total`}
                  variant="outlined"
                />
              </Stack>
              {turbineTasks.length === 0 ? (
                <Alert severity="info" variant="outlined">
                  No maintenance records for this turbine.
                </Alert>
              ) : (
                <Stack spacing={1}>
                  {turbineTasks.map((t) => (
                    <Box
                      key={t.id}
                      sx={{
                        p: 1.5,
                        borderRadius: "6px",
                        border: "1px solid",
                        borderColor: "divider",
                      }}
                    >
                      <Stack
                        direction="row"
                        sx={{
                          alignItems: "center",
                          justifyContent: "space-between",
                          mb: 0.25,
                        }}
                      >
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {t.task}
                        </Typography>
                        <Chip
                          size="small"
                          label={t.status.replace("_", " ")}
                          variant="outlined"
                          sx={{ textTransform: "capitalize" }}
                        />
                      </Stack>
                      <Typography variant="caption" sx={{ color: "text.secondary" }}>
                        {t.technician ?? "Unassigned"} ·{" "}
                        {new Date(t.scheduled_for).toLocaleDateString("en-US", {
                          year: "numeric",
                          month: "short",
                          day: "numeric",
                        })}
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
