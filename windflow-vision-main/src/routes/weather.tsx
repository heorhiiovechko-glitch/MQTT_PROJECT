import { createFileRoute } from "@tanstack/react-router";
import { useEffect, useMemo, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  IconButton,
  InputBase,
  LinearProgress,
  MenuItem,
  Select,
  Skeleton,
  Stack,
  Tab,
  Tabs,
  Tooltip,
  Typography,
} from "@mui/material";
import { LineChart, BarChart } from "@mui/x-charts";
import {
  CHART_PALETTE,
  barChartDefaults,
  lineChartDefaults,
} from "@/lib/chartTheme";
import LocationOnRoundedIcon from "@mui/icons-material/LocationOnRounded";
import MyLocationRoundedIcon from "@mui/icons-material/MyLocationRounded";
import SearchRoundedIcon from "@mui/icons-material/SearchRounded";
import RefreshRoundedIcon from "@mui/icons-material/RefreshRounded";
import AccessTimeRoundedIcon from "@mui/icons-material/AccessTimeRounded";
import ChevronLeftRoundedIcon from "@mui/icons-material/ChevronLeftRounded";
import ChevronRightRoundedIcon from "@mui/icons-material/ChevronRightRounded";
import AirRoundedIcon from "@mui/icons-material/AirRounded";
import OpacityRoundedIcon from "@mui/icons-material/OpacityRounded";
import CompressRoundedIcon from "@mui/icons-material/CompressRounded";
import DeviceThermostatRoundedIcon from "@mui/icons-material/DeviceThermostatRounded";
import WbSunnyRoundedIcon from "@mui/icons-material/WbSunnyRounded";
import CloudRoundedIcon from "@mui/icons-material/CloudRounded";
import ThunderstormRoundedIcon from "@mui/icons-material/ThunderstormRounded";
import WaterDropRoundedIcon from "@mui/icons-material/WaterDropRounded";
import AcUnitRoundedIcon from "@mui/icons-material/AcUnitRounded";
import VisibilityRoundedIcon from "@mui/icons-material/VisibilityRounded";
import WbTwilightRoundedIcon from "@mui/icons-material/WbTwilightRounded";
import { PageHeader } from "@/components/PageHeader";
import { useChartHeight } from "@/lib/useChartHeight";
import { pad2 } from "@/lib/format";
import {
  cardinalDirection,
  describeWeatherCode,
  useGeolocation,
  useLocationName,
  useWeather,
  type Coords,
  type WeatherIcon,
} from "@/lib/weather";

export const Route = createFileRoute("/weather")({
  head: () => ({ meta: [{ title: "Weather — Chennai WindOps" }] }),
  component: WeatherPage,
});

const ICON_MAP: Record<WeatherIcon, React.ElementType> = {
  sun: WbSunnyRoundedIcon,
  cloud: CloudRoundedIcon,
  rain: WaterDropRoundedIcon,
  snow: AcUnitRoundedIcon,
  storm: ThunderstormRoundedIcon,
  fog: VisibilityRoundedIcon,
};

const ICON_COLOR: Record<WeatherIcon, string> = {
  sun: "#F59E0B",
  cloud: "#94A3B8",
  rain: "#0284C7",
  snow: "#0EA5E9",
  storm: "#7C3AED",
  fog: "#64748B",
};

type Period = "hourly" | "daily" | "weekly";

function formatHourLabel(iso: string): string {
  const d = new Date(iso);
  return `${pad2(d.getHours())}:00`;
}

function formatDayLabel(iso: string): string {
  const d = new Date(iso);
  return d.toLocaleDateString("en-US", { weekday: "short", day: "numeric" });
}

function formatTimeOnly(iso: string): string {
  const d = new Date(iso);
  return `${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
}

function WeatherIconBig({
  icon,
  size = 96,
}: {
  icon: WeatherIcon;
  // Accepts a fixed number or a responsive { xs, sm, md } map.
  size?: number | { xs?: number; sm?: number; md?: number };
}) {
  const Icon = ICON_MAP[icon];
  return (
    <Icon
      sx={{
        fontSize: size,
        color: ICON_COLOR[icon],
        filter: `drop-shadow(0 6px 18px ${ICON_COLOR[icon]}55)`,
        flexShrink: 0,
      }}
    />
  );
}

function MetricTile({
  icon: Icon,
  label,
  value,
  unit,
}: {
  icon: React.ElementType;
  label: string;
  value: string | number;
  unit?: string;
}) {
  return (
    <Box
      sx={{
        p: 1.75,
        borderRadius: "8px",
        backgroundColor: (t) =>
          t.palette.mode === "dark"
            ? "rgba(226,232,240,0.04)"
            : "rgba(15,23,42,0.03)",
        border: "1px solid",
        borderColor: "divider",
      }}
    >
      <Stack
        direction="row"
        spacing={1}
        sx={{ alignItems: "center", mb: 0.75 }}
      >
        <Icon sx={{ fontSize: 16, color: "text.secondary" }} />
        <Typography
          variant="caption"
          sx={{
            color: "text.secondary",
            textTransform: "uppercase",
            letterSpacing: "0.06em",
            fontSize: 11,
            fontWeight: 600,
          }}
        >
          {label}
        </Typography>
      </Stack>
      <Stack direction="row" spacing={0.5} sx={{ alignItems: "baseline" }}>
        <Typography
          variant="h6"
          sx={{ fontWeight: 700, letterSpacing: "-0.01em" }}
        >
          {value}
        </Typography>
        {unit && (
          <Typography variant="caption" sx={{ color: "text.secondary" }}>
            {unit}
          </Typography>
        )}
      </Stack>
    </Box>
  );
}

function SnapStat({
  icon: Icon,
  value,
  unit,
}: {
  icon: React.ElementType;
  value: string | number;
  unit?: string;
}) {
  return (
    <Stack
      direction="row"
      spacing={0.5}
      sx={{ alignItems: "center", color: "text.secondary" }}
    >
      <Icon sx={{ fontSize: 14 }} />
      <Typography
        variant="caption"
        sx={{
          fontWeight: 600,
          fontFamily: "ui-monospace, SFMono-Regular, Menlo, monospace",
          fontSize: 12,
          color: "text.primary",
        }}
      >
        {value}
      </Typography>
      {unit && (
        <Typography variant="caption" sx={{ fontSize: 10.5 }}>
          {unit}
        </Typography>
      )}
    </Stack>
  );
}

function LegendDot({ color, label }: { color: string; label: string }) {
  return (
    <Stack direction="row" spacing={0.5} sx={{ alignItems: "center" }}>
      <Box sx={{ width: 8, height: 8, borderRadius: "50%", bgcolor: color }} />
      <Typography variant="caption" sx={{ color: "text.secondary", fontSize: 11 }}>
        {label}
      </Typography>
    </Stack>
  );
}

function WeatherPage() {
  const chartH = useChartHeight({ xs: 180, sm: 220, md: 240 });
  const { coords: geoCoords, status: geoStatus, request: refetchLocation } =
    useGeolocation();

  // Region override: when the user searches a place we use that instead of
  // the browser's geolocation. "Use my location" clears the override.
  const [override, setOverride] = useState<Coords | null>(null);
  const effectiveCoords: Coords = override ?? geoCoords;

  const {
    data: weather,
    isLoading: weatherLoading,
    isFetching: weatherFetching,
    error: weatherError,
    refetch: refetchWeather,
  } = useWeather(effectiveCoords);
  const { data: locationName } = useLocationName(effectiveCoords);

  const [period, setPeriod] = useState<Period>("hourly");
  const [searchQuery, setSearchQuery] = useState("");
  const [searching, setSearching] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);

  async function onSearchPlace(e: React.FormEvent) {
    e.preventDefault();
    const q = searchQuery.trim();
    if (!q) return;
    setSearching(true);
    setSearchError(null);
    try {
      const res = await fetch(
        `https://nominatim.openstreetmap.org/search?q=${encodeURIComponent(
          q,
        )}&format=json&limit=1`,
        { headers: { Accept: "application/json" } },
      );
      const data = (await res.json()) as Array<{ lat: string; lon: string }>;
      if (data.length === 0) {
        setSearchError("No results");
        return;
      }
      setOverride({ lat: Number(data[0].lat), lng: Number(data[0].lon) });
    } catch {
      setSearchError("Search failed");
    } finally {
      setSearching(false);
    }
  }

  function useMyLocation() {
    setOverride(null);
    setSearchQuery("");
    refetchLocation();
  }

  // ---- Time-of-interest slider --------------------------------------------
  // Index into weather.hourly (~14 days × 24h = 336 points).
  const [snapshotIdx, setSnapshotIdx] = useState<number | null>(null);
  // Default the slider to "now" when fresh data arrives.
  useEffect(() => {
    if (!weather) return;
    const now = Date.now();
    let bestIdx = 0;
    let bestDiff = Infinity;
    weather.hourly.forEach((p, i) => {
      const diff = Math.abs(new Date(p.time).getTime() - now);
      if (diff < bestDiff) {
        bestDiff = diff;
        bestIdx = i;
      }
    });
    setSnapshotIdx(bestIdx);
  }, [weather]);

  const snapshot =
    weather && snapshotIdx !== null ? weather.hourly[snapshotIdx] ?? null : null;

  // ---- Day + hour selectors (replaces the imprecise 336-step slider) -------
  // Open-Meteo returns ISO strings like "2026-06-17T14:00" already in the
  // location's local timezone, so we slice the string instead of parsing —
  // avoids any browser-timezone drift.
  const dayOptions = useMemo(() => {
    if (!weather) return [] as { value: string; label: string }[];
    const seen = new Set<string>();
    const out: { value: string; label: string }[] = [];
    for (const p of weather.hourly) {
      const key = p.time.slice(0, 10);
      if (!seen.has(key)) {
        seen.add(key);
        out.push({
          value: key,
          label: new Date(`${key}T00:00`).toLocaleDateString("en-US", {
            weekday: "short",
            month: "short",
            day: "numeric",
          }),
        });
      }
    }
    return out;
  }, [weather]);

  const selDate = snapshot ? snapshot.time.slice(0, 10) : "";
  const selHour = snapshot ? Number(snapshot.time.slice(11, 13)) : 0;

  const hourOptions = useMemo(() => {
    if (!weather || !selDate) return [] as number[];
    return weather.hourly
      .filter((p) => p.time.slice(0, 10) === selDate)
      .map((p) => Number(p.time.slice(11, 13)));
  }, [weather, selDate]);

  function findHourlyIdx(date: string, hour: number): number {
    if (!weather) return 0;
    const hh = pad2(hour);
    let idx = weather.hourly.findIndex(
      (p) => p.time.slice(0, 10) === date && p.time.slice(11, 13) === hh,
    );
    if (idx === -1) {
      // Fall back to the first hour available on that day.
      idx = weather.hourly.findIndex((p) => p.time.slice(0, 10) === date);
    }
    return idx === -1 ? (snapshotIdx ?? 0) : idx;
  }

  function stepSnapshot(delta: number) {
    if (!weather || snapshotIdx === null) return;
    const next = Math.min(
      Math.max(snapshotIdx + delta, 0),
      weather.hourly.length - 1,
    );
    setSnapshotIdx(next);
  }

  // ---- Slice data for the active tab ---------------------------------------

  // Hourly: next 24 hours starting from now
  const hourlyData = useMemo(() => {
    if (!weather) return [];
    const now = Date.now();
    return weather.hourly
      .filter((p) => {
        const t = new Date(p.time).getTime();
        return t >= now - 60 * 60_000 && t <= now + 24 * 3600_000;
      })
      .slice(0, 25);
  }, [weather]);

  // Daily: next 7 days (today onward)
  const dailyData = useMemo(() => {
    if (!weather) return [];
    const today = new Date().toISOString().slice(0, 10);
    return weather.daily.filter((d) => d.date >= today).slice(0, 7);
  }, [weather]);

  // Weekly: full 14-day window (past 7 + next 7)
  const weeklyData = useMemo(() => weather?.daily ?? [], [weather]);

  const periodData = useMemo(() => {
    if (period === "hourly") {
      return {
        labels: hourlyData.map((p) => formatHourLabel(p.time)),
        temp: hourlyData.map((p) => p.temperature),
        precipitation: hourlyData.map((p) => p.precipitation),
        wind: hourlyData.map((p) => p.windSpeed),
        humidity: hourlyData.map((p) => p.humidity),
      };
    }
    const series = period === "daily" ? dailyData : weeklyData;
    return {
      labels: series.map((d) => formatDayLabel(d.date)),
      temp: [] as number[],
      tempMax: series.map((d) => d.tempMax),
      tempMin: series.map((d) => d.tempMin),
      precipitation: series.map((d) => d.precipitationSum),
      wind: series.map((d) => d.windMax),
      humidity: [] as number[],
    };
  }, [period, hourlyData, dailyData, weeklyData]);

  const current = weather?.current;
  const todayDaily = weather?.daily?.find(
    (d) => d.date === new Date().toISOString().slice(0, 10),
  );

  return (
    <>
      <PageHeader
        title="Weather"
        subtitle="Real-time conditions for your current location"
        actions={
          <Stack direction="row" spacing={1.5} sx={{ alignItems: "center" }}>
            {locationName && (
              <Chip
                icon={<LocationOnRoundedIcon sx={{ fontSize: 14 }} />}
                size="small"
                label={locationName}
                variant="outlined"
                sx={{ maxWidth: 280 }}
              />
            )}
            <Tooltip title="Refresh">
              <IconButton
                size="small"
                onClick={() => refetchWeather()}
                disabled={weatherFetching}
              >
                <RefreshRoundedIcon
                  sx={{
                    fontSize: 18,
                    animation: weatherFetching
                      ? "wfm-spin 0.9s linear infinite"
                      : "none",
                    "@keyframes wfm-spin": {
                      "0%": { transform: "rotate(0deg)" },
                      "100%": { transform: "rotate(360deg)" },
                    },
                  }}
                />
              </IconButton>
            </Tooltip>
          </Stack>
        }
      />

      {geoStatus === "denied" && (
        <Alert
          severity="info"
          sx={{ mb: 2.5 }}
          action={
            <Button color="inherit" size="small" onClick={refetchLocation}>
              Try again
            </Button>
          }
        >
          Location access was denied — showing weather for the default site
          (Kannupothai). Grant permission to see your local conditions.
        </Alert>
      )}

      {weatherError && (
        <Alert severity="error" sx={{ mb: 2.5 }}>
          Couldn't load the weather feed. Open-Meteo may be unreachable from
          this network.
        </Alert>
      )}

      {weatherFetching && weatherLoading && (
        <LinearProgress sx={{ mb: 2.5, borderRadius: 1 }} />
      )}

      {/* ===== Region + time picker (combined header) ===== */}
      <Card sx={{ mb: 2.5 }}>
        <CardContent sx={{ pb: 2 }}>
          {/* Row 1 — region */}
          <Stack
            direction={{ xs: "column", md: "row" }}
            spacing={1.5}
            sx={{ alignItems: { md: "center" } }}
          >
            <Stack
              direction="row"
              spacing={1}
              sx={{ alignItems: "center", flex: 1, minWidth: 0 }}
            >
              <LocationOnRoundedIcon
                sx={{ color: "text.secondary", fontSize: 18 }}
              />
              <Box sx={{ minWidth: 0 }}>
                <Typography
                  variant="body2"
                  sx={{
                    fontWeight: 600,
                    overflow: "hidden",
                    textOverflow: "ellipsis",
                    whiteSpace: "nowrap",
                  }}
                >
                  {locationName ?? "Locating…"}
                </Typography>
                <Typography
                  variant="caption"
                  sx={{ color: "text.secondary", fontFamily: "monospace" }}
                >
                  {effectiveCoords.lat.toFixed(3)},{" "}
                  {effectiveCoords.lng.toFixed(3)}
                  {override ? " · custom region" : ""}
                </Typography>
              </Box>
            </Stack>

            <Box
              component="form"
              onSubmit={onSearchPlace}
              sx={{
                display: "flex",
                alignItems: "center",
                border: "1px solid",
                borderColor: searchError ? "error.main" : "divider",
                borderRadius: "8px",
                px: 1.25,
                py: 0.25,
                minWidth: { md: 280 },
              }}
            >
              <SearchRoundedIcon
                sx={{ fontSize: 16, color: "text.secondary", mr: 1 }}
              />
              <InputBase
                placeholder="Search any region…"
                value={searchQuery}
                onChange={(e) => {
                  setSearchQuery(e.target.value);
                  if (searchError) setSearchError(null);
                }}
                sx={{ flex: 1, fontSize: 13.5 }}
              />
              <IconButton
                size="small"
                type="submit"
                disabled={searching || !searchQuery.trim()}
                sx={{ p: 0.5 }}
              >
                {searching ? (
                  <CircularProgress size={14} />
                ) : (
                  <SearchRoundedIcon sx={{ fontSize: 16 }} />
                )}
              </IconButton>
            </Box>

            <Button
              size="small"
              variant="outlined"
              startIcon={<MyLocationRoundedIcon sx={{ fontSize: 16 }} />}
              onClick={useMyLocation}
              sx={{ whiteSpace: "nowrap" }}
            >
              Use my location
            </Button>
          </Stack>
          {searchError && (
            <Typography
              variant="caption"
              sx={{ color: "error.main", fontSize: 12, mt: 1, display: "block" }}
            >
              {searchError}
            </Typography>
          )}

          {/* Divider */}
          {weather && snapshot && snapshotIdx !== null && (
            <>
              <Box
                sx={{
                  my: 2,
                  height: 1,
                  background: (t) =>
                    t.palette.mode === "dark"
                      ? "linear-gradient(90deg, transparent, rgba(226,232,240,0.08), transparent)"
                      : "linear-gradient(90deg, transparent, rgba(15,23,42,0.08), transparent)",
                }}
              />

              {/* Row 2 — time picker + snapshot */}
              <Stack
                direction={{ xs: "column", md: "row" }}
                spacing={2}
                sx={{ alignItems: { md: "center" } }}
              >
                <Box sx={{ flex: 1, minWidth: 0 }}>
                  <Stack
                    direction="row"
                    spacing={0.75}
                    sx={{ alignItems: "center", mb: 0.75 }}
                  >
                    <AccessTimeRoundedIcon
                      sx={{ color: "text.secondary", fontSize: 15 }}
                    />
                    <Typography
                      variant="caption"
                      sx={{
                        color: "text.secondary",
                        fontWeight: 600,
                        textTransform: "uppercase",
                        letterSpacing: "0.08em",
                        fontSize: 10.5,
                      }}
                    >
                      Specific time
                    </Typography>
                  </Stack>

                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{ alignItems: "center", flexWrap: "wrap", gap: 1 }}
                  >
                    <Select
                      size="small"
                      value={selDate}
                      onChange={(e) =>
                        setSnapshotIdx(findHourlyIdx(e.target.value, selHour))
                      }
                      sx={{ minWidth: 140, fontSize: 13 }}
                    >
                      {dayOptions.map((d) => (
                        <MenuItem key={d.value} value={d.value} sx={{ fontSize: 13 }}>
                          {d.label}
                        </MenuItem>
                      ))}
                    </Select>

                    <Select
                      size="small"
                      value={selHour}
                      onChange={(e) =>
                        setSnapshotIdx(
                          findHourlyIdx(selDate, Number(e.target.value)),
                        )
                      }
                      sx={{ minWidth: 96, fontSize: 13 }}
                    >
                      {hourOptions.map((h) => (
                        <MenuItem key={h} value={h} sx={{ fontSize: 13 }}>
                          {pad2(h)}:00
                        </MenuItem>
                      ))}
                    </Select>

                    <Stack direction="row" spacing={0.25}>
                      <Tooltip title="Previous hour">
                        <span>
                          <IconButton
                            size="small"
                            onClick={() => stepSnapshot(-1)}
                            disabled={snapshotIdx === 0}
                            sx={{
                              border: "1px solid",
                              borderColor: "divider",
                              borderRadius: "8px",
                            }}
                          >
                            <ChevronLeftRoundedIcon sx={{ fontSize: 18 }} />
                          </IconButton>
                        </span>
                      </Tooltip>
                      <Tooltip title="Next hour">
                        <span>
                          <IconButton
                            size="small"
                            onClick={() => stepSnapshot(1)}
                            disabled={
                              snapshotIdx === weather.hourly.length - 1
                            }
                            sx={{
                              border: "1px solid",
                              borderColor: "divider",
                              borderRadius: "8px",
                            }}
                          >
                            <ChevronRightRoundedIcon sx={{ fontSize: 18 }} />
                          </IconButton>
                        </span>
                      </Tooltip>
                    </Stack>
                  </Stack>
                </Box>

                {/* Compact snapshot */}
                <Stack
                  direction="row"
                  spacing={1.5}
                  sx={{
                    alignItems: "center",
                    px: 2,
                    py: 1,
                    borderRadius: "8px",
                    border: "1px solid",
                    borderColor: "divider",
                    backgroundColor: (t) =>
                      t.palette.mode === "dark"
                        ? "rgba(226,232,240,0.03)"
                        : "rgba(15,23,42,0.02)",
                    width: { xs: "100%", md: "auto" },
                    minWidth: { md: 340 },
                    flexShrink: 0,
                  }}
                >
                  <WeatherIconBig
                    icon={describeWeatherCode(snapshot.weatherCode).icon}
                    size={42}
                  />
                  <Box>
                    <Typography
                      sx={{
                        fontSize: 28,
                        fontWeight: 300,
                        lineHeight: 1,
                        letterSpacing: "-0.02em",
                      }}
                    >
                      {Math.round(snapshot.temperature)}°
                    </Typography>
                    <Typography
                      variant="caption"
                      sx={{
                        color: "text.secondary",
                        fontSize: 11.5,
                        display: "block",
                      }}
                    >
                      {describeWeatherCode(snapshot.weatherCode).label}
                    </Typography>
                  </Box>
                  <Box
                    sx={{
                      ml: "auto",
                      display: "grid",
                      gridTemplateColumns: "repeat(3, auto)",
                      gap: 1.25,
                    }}
                  >
                    <SnapStat
                      icon={AirRoundedIcon}
                      value={snapshot.windSpeed.toFixed(1)}
                      unit="m/s"
                    />
                    <SnapStat
                      icon={OpacityRoundedIcon}
                      value={Math.round(snapshot.humidity)}
                      unit="%"
                    />
                    <SnapStat
                      icon={WaterDropRoundedIcon}
                      value={snapshot.precipitation.toFixed(1)}
                      unit="mm"
                    />
                  </Box>
                </Stack>
              </Stack>
            </>
          )}
        </CardContent>
      </Card>

      {/* ===== Hero current weather card ===== */}
      <Card sx={{ mb: 2.5, overflow: "hidden", position: "relative" }}>
        <Box
          sx={{
            position: "absolute",
            inset: 0,
            background: (t) =>
              t.palette.mode === "dark"
                ? "radial-gradient(900px 400px at 85% 0%, rgba(13,148,136,0.16), transparent 65%), radial-gradient(700px 360px at 10% 100%, rgba(56,189,248,0.12), transparent 60%)"
                : "radial-gradient(900px 400px at 85% 0%, rgba(13,148,136,0.10), transparent 65%), radial-gradient(700px 360px at 10% 100%, rgba(56,189,248,0.08), transparent 60%)",
            pointerEvents: "none",
          }}
        />
        <CardContent sx={{ position: "relative", p: { xs: 2.5, md: 4 } }}>
          {!current ? (
            <Skeleton variant="rectangular" height={180} />
          ) : (
            <Box
              sx={{
                display: "flex",
                flexWrap: "wrap",
                alignItems: "center",
                gap: { xs: 2.5, md: 4 },
              }}
            >
              <Stack
                direction="row"
                spacing={{ xs: 1.5, sm: 2, md: 3 }}
                sx={{
                  alignItems: "center",
                  flex: "1 1 300px",
                  minWidth: 0,
                }}
              >
                <WeatherIconBig
                  icon={describeWeatherCode(current.weatherCode).icon}
                  size={{ xs: 64, sm: 88, md: 112 }}
                />
                <Box sx={{ minWidth: 0 }}>
                  <Typography
                    variant="caption"
                    sx={{
                      color: "text.secondary",
                      letterSpacing: "0.08em",
                      textTransform: "uppercase",
                      display: "block",
                      mb: 0.25,
                    }}
                  >
                    Current conditions
                  </Typography>
                  <Stack
                    direction="row"
                    spacing={0.5}
                    sx={{ alignItems: "baseline" }}
                  >
                    <Typography
                      sx={{
                        fontSize: { xs: 52, sm: 72, md: 88 },
                        fontWeight: 300,
                        letterSpacing: "-0.04em",
                        lineHeight: 1,
                      }}
                    >
                      {Math.round(current.temperature)}
                    </Typography>
                    <Typography
                      sx={{
                        fontSize: { xs: 22, sm: 30, md: 36 },
                        color: "text.secondary",
                        fontWeight: 300,
                      }}
                    >
                      °C
                    </Typography>
                  </Stack>
                  <Typography
                    sx={{
                      fontWeight: 600,
                      letterSpacing: "-0.01em",
                      fontSize: { xs: 15, sm: 18, md: 20 },
                      lineHeight: 1.3,
                    }}
                  >
                    {describeWeatherCode(current.weatherCode).label}
                  </Typography>
                  <Typography
                    variant="caption"
                    sx={{ color: "text.secondary", display: "block" }}
                  >
                    Feels like {Math.round(current.apparentTemperature)}°C ·
                    updated{" "}
                    {new Date(current.time).toLocaleTimeString("en-US", {
                      hour: "2-digit",
                      minute: "2-digit",
                    })}
                  </Typography>
                </Box>
              </Stack>

              <Box
                sx={{
                  display: "grid",
                  gridTemplateColumns: "repeat(2, minmax(0, 1fr))",
                  gap: 1.25,
                  flex: "1 1 300px",
                  minWidth: 0,
                }}
              >
                <MetricTile
                  icon={DeviceThermostatRoundedIcon}
                  label="Feels like"
                  value={`${Math.round(current.apparentTemperature)}°`}
                />
                <MetricTile
                  icon={OpacityRoundedIcon}
                  label="Humidity"
                  value={Math.round(current.humidity)}
                  unit="%"
                />
                <MetricTile
                  icon={AirRoundedIcon}
                  label="Wind"
                  value={`${current.windSpeed.toFixed(1)} m/s`}
                  unit={cardinalDirection(current.windDirection)}
                />
                <MetricTile
                  icon={CompressRoundedIcon}
                  label="Pressure"
                  value={Math.round(current.surfacePressure)}
                  unit="hPa"
                />
              </Box>
            </Box>
          )}
        </CardContent>
      </Card>

      {/* ===== Today extras row ===== */}
      {todayDaily && (
        <Card sx={{ mb: 2.5 }}>
          <CardContent>
            <Typography
              variant="subtitle1"
              sx={{ fontWeight: 600, mb: 1.5 }}
            >
              Today
            </Typography>
            <Box
              sx={{
                display: "grid",
                gap: 1.5,
                gridTemplateColumns: {
                  xs: "repeat(2, 1fr)",
                  sm: "repeat(3, 1fr)",
                  md: "repeat(5, 1fr)",
                },
              }}
            >
              <MetricTile
                icon={DeviceThermostatRoundedIcon}
                label="High / Low"
                value={`${Math.round(todayDaily.tempMax)}° / ${Math.round(
                  todayDaily.tempMin,
                )}°`}
              />
              <MetricTile
                icon={WaterDropRoundedIcon}
                label="Precipitation"
                value={todayDaily.precipitationSum.toFixed(1)}
                unit="mm"
              />
              <MetricTile
                icon={AirRoundedIcon}
                label="Wind max"
                value={`${todayDaily.windMax.toFixed(1)} m/s`}
              />
              <MetricTile
                icon={WbTwilightRoundedIcon}
                label="Sunrise / set"
                value={`${formatTimeOnly(todayDaily.sunrise)} · ${formatTimeOnly(
                  todayDaily.sunset,
                )}`}
              />
              <MetricTile
                icon={WbSunnyRoundedIcon}
                label="UV index"
                value={todayDaily.uvIndexMax.toFixed(1)}
              />
            </Box>
          </CardContent>
        </Card>
      )}

      {/* ===== Weekly outlook ===== */}
      {weather && (
        <Card sx={{ mb: 2.5 }}>
          <CardContent>
            <Stack
              direction={{ xs: "column", sm: "row" }}
              spacing={1.5}
              sx={{ alignItems: { sm: "center" }, justifyContent: "space-between", mb: 1.5 }}
            >
              <Box>
                <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                  Weekly outlook
                </Typography>
                <Typography variant="caption" sx={{ color: "text.secondary" }}>
                  7-day forecast — temperature, precipitation, wind
                </Typography>
              </Box>
              <Stack direction="row" spacing={1}>
                <LegendDot color="#DC2626" label="High" />
                <LegendDot color="#0284C7" label="Low" />
                <LegendDot color="#7C3AED" label="Wind" />
              </Stack>
            </Stack>

            {(() => {
              const today = new Date().toISOString().slice(0, 10);
              const week = weather.daily
                .filter((d) => d.date >= today)
                .slice(0, 7);
              if (week.length === 0) return null;
              const labels = week.map((d) =>
                new Date(d.date).toLocaleDateString("en-US", {
                  weekday: "short",
                }),
              );
              return (
                <Box
                  sx={{
                    display: "grid",
                    gap: 1,
                    gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
                  }}
                >
                  <Box>
                    <Typography
                      variant="caption"
                      sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
                    >
                      Temperature (°C) + Precipitation (mm)
                    </Typography>
                    <LineChart
                      height={chartH}
                      series={[
                        {
                          data: week.map((d) => d.tempMax),
                          label: "High",
                          color: CHART_PALETTE.bad,
                          curve: "monotoneX",
                          showMark: true,
                        },
                        {
                          data: week.map((d) => d.tempMin),
                          label: "Low",
                          color: CHART_PALETTE.info,
                          curve: "monotoneX",
                          showMark: true,
                        },
                      ]}
                      xAxis={[{ scaleType: "point", data: labels }]}
                      {...lineChartDefaults("tight")}
                    />
                  </Box>
                  <Box>
                    <Typography
                      variant="caption"
                      sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
                    >
                      Max wind (m/s)
                    </Typography>
                    <BarChart
                      height={chartH}
                      series={[
                        {
                          data: week.map((d) => d.windMax),
                          color: CHART_PALETTE.series[2],
                          label: "Wind m/s",
                        },
                      ]}
                      xAxis={[{ scaleType: "band", data: labels }]}
                      {...barChartDefaults("tight")}
                    />
                  </Box>

                  {/* Day-by-day table strip for context */}
                  <Box
                    sx={{
                      gridColumn: { md: "1 / -1" },
                      display: "grid",
                      gridTemplateColumns: {
                        xs: "repeat(2, 1fr)",
                        sm: "repeat(4, 1fr)",
                        md: "repeat(7, 1fr)",
                      },
                      gap: 1,
                      mt: 1,
                    }}
                  >
                    {week.map((d) => (
                      <Box
                        key={d.date}
                        sx={{
                          p: 1.25,
                          borderRadius: "8px",
                          border: "1px solid",
                          borderColor: "divider",
                          textAlign: "center",
                          backgroundColor: (t) =>
                            t.palette.mode === "dark"
                              ? "rgba(226,232,240,0.03)"
                              : "rgba(15,23,42,0.02)",
                        }}
                      >
                        <Typography
                          variant="caption"
                          sx={{
                            color: "text.secondary",
                            fontWeight: 600,
                            textTransform: "uppercase",
                            letterSpacing: "0.06em",
                            fontSize: 10.5,
                            display: "block",
                          }}
                        >
                          {new Date(d.date).toLocaleDateString("en-US", {
                            weekday: "short",
                          })}
                        </Typography>
                        <Box
                          sx={{
                            display: "grid",
                            placeItems: "center",
                            my: 0.5,
                          }}
                        >
                          <WeatherIconBig
                            icon={describeWeatherCode(d.weatherCode).icon}
                            size={28}
                          />
                        </Box>
                        <Typography
                          variant="body2"
                          sx={{ fontWeight: 600, fontSize: 13 }}
                        >
                          {Math.round(d.tempMax)}°/
                          <Box
                            component="span"
                            sx={{ color: "text.secondary" }}
                          >
                            {Math.round(d.tempMin)}°
                          </Box>
                        </Typography>
                        <Typography
                          variant="caption"
                          sx={{ color: "text.secondary", fontSize: 10.5 }}
                        >
                          {d.precipitationSum.toFixed(1)} mm
                        </Typography>
                      </Box>
                    ))}
                  </Box>
                </Box>
              );
            })()}
          </CardContent>
        </Card>
      )}

      {/* ===== History tabs ===== */}
      <Card>
        <CardContent>
          <Stack
            direction={{ xs: "column", sm: "row" }}
            spacing={2}
            sx={{
              alignItems: { sm: "center" },
              justifyContent: "space-between",
              mb: 2.5,
            }}
          >
            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Weather over time
              </Typography>
              <Typography variant="caption" sx={{ color: "text.secondary" }}>
                {period === "hourly"
                  ? "Next 24 hours, hour-by-hour"
                  : period === "daily"
                    ? "Next 7 days"
                    : "Past 7 + next 7 days"}
              </Typography>
            </Box>
            <Tabs
              value={period}
              onChange={(_, v: Period) => setPeriod(v)}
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
              <Tab value="hourly" label="Hourly" />
              <Tab value="daily" label="Daily" />
              <Tab value="weekly" label="Weekly" />
            </Tabs>
          </Stack>

          <Box
            sx={{
              display: "grid",
              gap: 2.5,
              gridTemplateColumns: { xs: "1fr", md: "1fr 1fr" },
            }}
          >
            {/* Temperature */}
            <Box>
              <Typography
                variant="caption"
                sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
              >
                {period === "hourly"
                  ? "Temperature (°C)"
                  : "Daily high / low (°C)"}
              </Typography>
              {period === "hourly" ? (
                <LineChart
                  height={chartH}
                  series={[
                    {
                      data: periodData.temp,
                      label: "°C",
                      color: CHART_PALETTE.primary,
                      area: true,
                      showMark: false,
                    },
                  ]}
                  xAxis={[{ scaleType: "point", data: periodData.labels }]}
                  {...lineChartDefaults("tight")}
                />
              ) : (
                <LineChart
                  height={chartH}
                  series={[
                    {
                      data: periodData.tempMax ?? [],
                      label: "High",
                      color: CHART_PALETTE.bad,
                      showMark: true,
                    },
                    {
                      data: periodData.tempMin ?? [],
                      label: "Low",
                      color: CHART_PALETTE.info,
                      showMark: true,
                    },
                  ]}
                  xAxis={[{ scaleType: "point", data: periodData.labels }]}
                  {...lineChartDefaults("tight")}
                />
              )}
            </Box>

            {/* Precipitation */}
            <Box>
              <Typography
                variant="caption"
                sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
              >
                Precipitation (mm)
              </Typography>
              <BarChart
                height={chartH}
                series={[
                  {
                    data: periodData.precipitation,
                    label: "mm",
                    color: CHART_PALETTE.info,
                  },
                ]}
                xAxis={[{ scaleType: "band", data: periodData.labels }]}
                {...barChartDefaults("tight")}
              />
            </Box>

            {/* Wind */}
            <Box sx={{ gridColumn: { md: "1 / -1" } }}>
              <Typography
                variant="caption"
                sx={{ color: "text.secondary", display: "block", mb: 0.5 }}
              >
                {period === "hourly" ? "Wind speed (m/s)" : "Max wind (m/s)"}
              </Typography>
              <LineChart
                height={chartH}
                series={[
                  {
                    data: periodData.wind,
                    label: "m/s",
                    color: CHART_PALETTE.series[2],
                    area: true,
                    showMark: false,
                  },
                ]}
                xAxis={[{ scaleType: "point", data: periodData.labels }]}
                {...lineChartDefaults("tight")}
              />
            </Box>
          </Box>
        </CardContent>
      </Card>

    </>
  );
}
