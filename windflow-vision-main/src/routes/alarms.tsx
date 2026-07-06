import { createFileRoute } from "@tanstack/react-router";
import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
  Box,
  Grid,
  Button,
} from "@mui/material";
import ErrorRoundedIcon from "@mui/icons-material/ErrorRounded";
import WarningAmberRoundedIcon from "@mui/icons-material/WarningAmberRounded";
import InfoRoundedIcon from "@mui/icons-material/InfoRounded";
import { PageHeader } from "@/components/PageHeader";
import { StatCard } from "@/components/StatCard";
import { useAlarms, useTurbines } from "@/lib/data";
import { ALARM_SEVERITY_HEX, type AlarmSeverity } from "@/lib/status";
import { useRegion } from "@/contexts/RegionContext";
import { useMemo } from "react";

export const Route = createFileRoute("/alarms")({
  head: () => ({ meta: [{ title: "Alarms — Chennai WindOps" }] }),
  component: AlarmsPage,
});

type Severity = AlarmSeverity;

// Per-severity icon + display label live on the page itself, since they're
// presentation-specific. Colours come from the shared status module.
const severityMeta: Record<
  Severity,
  { color: string; icon: React.ElementType; label: string }
> = {
  critical: { color: ALARM_SEVERITY_HEX.critical, icon: ErrorRoundedIcon, label: "Critical" },
  warning: { color: ALARM_SEVERITY_HEX.warning, icon: WarningAmberRoundedIcon, label: "Warning" },
  info: { color: ALARM_SEVERITY_HEX.info, icon: InfoRoundedIcon, label: "Info" },
};

function AlarmsPage() {
  const { data: alarms = [] } = useAlarms();
  const { data: turbines = [] } = useTurbines();
  const { region, filterTurbines } = useRegion();

  // Only show alarms attached to turbines that belong to the current region.
  // Fleet-wide alarms (turbine_id null) are always shown.
  const regionAlarms = useMemo(() => {
    const ids = new Set(filterTurbines(turbines).map((t) => t.id));
    return alarms.filter(
      (a) => a.turbine_id == null || ids.has(a.turbine_id),
    );
  }, [alarms, turbines, filterTurbines]);

  const counts = {
    critical: regionAlarms.filter((a) => a.severity === "critical").length,
    warning: regionAlarms.filter((a) => a.severity === "warning").length,
    info: regionAlarms.filter((a) => a.severity === "info").length,
  };

  return (
    <>
      <PageHeader
        title="Alarms & Events"
        subtitle={`${region?.name ?? "All regions"} · operational alerts`}
      />

      <Grid
        container
        spacing={{ xs: 1.5, md: 2 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 6, sm: 4 }} sx={{ display: "flex" }}>
          <StatCard
            label="Critical"
            value={counts.critical}
            accent={severityMeta.critical.color}
            icon={<ErrorRoundedIcon />}
          />
        </Grid>
        <Grid size={{ xs: 6, sm: 4 }} sx={{ display: "flex" }}>
          <StatCard
            label="Warnings"
            value={counts.warning}
            accent={severityMeta.warning.color}
            icon={<WarningAmberRoundedIcon />}
          />
        </Grid>
        <Grid size={{ xs: 12, sm: 4 }} sx={{ display: "flex" }}>
          <StatCard
            label="Informational"
            value={counts.info}
            accent={severityMeta.info.color}
            icon={<InfoRoundedIcon />}
          />
        </Grid>
      </Grid>

      <Card>
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 2 }}>
            Active alarms
          </Typography>
          {regionAlarms.length === 0 ? (
            <Typography variant="body2" sx={{ color: "text.secondary" }}>
              No active alarms.
            </Typography>
          ) : (
            <Stack spacing={1.25}>
              {regionAlarms.map((a) => {
                const meta = severityMeta[a.severity as Severity] ?? severityMeta.info;
                const Icon = meta.icon;
                return (
                  <Box
                    key={a.id}
                    sx={{
                      p: { xs: 1.25, sm: 1.75 },
                      borderRadius: "8px",
                      border: "1px solid",
                      borderColor: "divider",
                      borderLeft: `3px solid ${meta.color}`,
                      transition: "background-color 140ms ease",
                      "&:hover": {
                        backgroundColor: (t) =>
                          t.palette.mode === "dark"
                            ? "rgba(226,232,240,0.03)"
                            : "rgba(15,23,42,0.02)",
                      },
                    }}
                  >
                    <Stack
                      direction={{ xs: "column", sm: "row" }}
                      spacing={{ xs: 1, sm: 2 }}
                      sx={{ alignItems: { sm: "center" } }}
                    >
                      {/* Severity icon (compact on mobile, square tile on desktop) */}
                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          alignItems: "center",
                          justifyContent: { xs: "space-between", sm: "flex-start" },
                          minWidth: { sm: 40 },
                        }}
                      >
                        <Box
                          sx={{
                            display: "grid",
                            placeItems: "center",
                            color: meta.color,
                            width: { xs: 28, sm: 32 },
                            height: { xs: 28, sm: 32 },
                            borderRadius: "8px",
                            backgroundColor: `${meta.color}1A`,
                          }}
                        >
                          <Icon sx={{ fontSize: { xs: 18, sm: 20 } }} />
                        </Box>
                        {/* Severity chip — visible only on mobile (right side of icon row) */}
                        <Chip
                          size="small"
                          label={meta.label}
                          sx={{
                            display: { xs: "inline-flex", sm: "none" },
                            textTransform: "uppercase",
                            fontWeight: 700,
                            fontSize: 10,
                            bgcolor: `${meta.color}1A`,
                            color: meta.color,
                            border: 0,
                          }}
                        />
                      </Stack>

                      {/* Body */}
                      <Box sx={{ flex: 1, minWidth: 0 }}>
                        <Stack
                          direction="row"
                          spacing={1}
                          sx={{
                            alignItems: "center",
                            flexWrap: "wrap",
                            gap: 0.75,
                          }}
                        >
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {a.title}
                          </Typography>
                          <Chip
                            size="small"
                            label={`T-${String(a.turbine_id).padStart(2, "0")}`}
                            variant="outlined"
                            sx={{ fontWeight: 500, fontSize: 11 }}
                          />
                          {/* Severity chip on desktop only */}
                          <Chip
                            size="small"
                            label={meta.label}
                            sx={{
                              display: { xs: "none", sm: "inline-flex" },
                              textTransform: "uppercase",
                              fontWeight: 700,
                              fontSize: 10,
                              bgcolor: `${meta.color}1A`,
                              color: meta.color,
                              border: 0,
                            }}
                          />
                        </Stack>
                        <Typography
                          variant="body2"
                          sx={{
                            color: "text.secondary",
                            mt: 0.5,
                            fontSize: 13,
                            lineHeight: 1.45,
                          }}
                        >
                          {a.message}
                        </Typography>
                      </Box>

                      {/* Right rail: timestamp + acknowledge */}
                      <Stack
                        direction={{ xs: "row", sm: "column" }}
                        spacing={{ xs: 1, sm: 0.75 }}
                        sx={{
                          alignItems: { xs: "center", sm: "flex-end" },
                          justifyContent: "space-between",
                          minWidth: { sm: 150 },
                          mt: { xs: 0.5, sm: 0 },
                        }}
                      >
                        <Typography
                          variant="caption"
                          sx={{
                            color: "text.secondary",
                            whiteSpace: "nowrap",
                            fontSize: 11.5,
                          }}
                        >
                          {new Date(a.created_at).toLocaleString("en-US", {
                            month: "short",
                            day: "numeric",
                            hour: "2-digit",
                            minute: "2-digit",
                          })}
                        </Typography>
                        <Button size="small" variant="outlined">
                          Acknowledge
                        </Button>
                      </Stack>
                    </Stack>
                  </Box>
                );
              })}
            </Stack>
          )}
        </CardContent>
      </Card>
    </>
  );
}
