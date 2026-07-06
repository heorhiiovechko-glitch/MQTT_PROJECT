import { createFileRoute } from "@tanstack/react-router";
import {
  Card,
  CardContent,
  Chip,
  Grid,
  Stack,
  Typography,
  Box,
  LinearProgress,
} from "@mui/material";
import BuildRoundedIcon from "@mui/icons-material/BuildRounded";
import ScheduleRoundedIcon from "@mui/icons-material/ScheduleRounded";
import CheckCircleRoundedIcon from "@mui/icons-material/CheckCircleRounded";
import PriorityHighRoundedIcon from "@mui/icons-material/PriorityHighRounded";
import { PageHeader } from "@/components/PageHeader";
import { StatCard } from "@/components/StatCard";
import { useMaintenance, useTurbines } from "@/lib/data";
import { useRegion } from "@/contexts/RegionContext";
import { RegionSelector } from "@/components/RegionSelector";
import { useMemo } from "react";

export const Route = createFileRoute("/maintenance")({
  head: () => ({ meta: [{ title: "Maintenance — Chennai WindOps" }] }),
  component: MaintenancePage,
});

const statusMeta: Record<string, { color: string; label: string }> = {
  scheduled: { color: "#0EA5E9", label: "Scheduled" },
  in_progress: { color: "#F59E0B", label: "In Progress" },
  completed: { color: "#22C55E", label: "Completed" },
  critical: { color: "#EF4444", label: "Critical" },
};

function MaintenancePage() {
  const { data: tasks = [] } = useMaintenance();
  const { data: turbines = [] } = useTurbines();
  const { region, filterTurbines } = useRegion();

  const regionTasks = useMemo(() => {
    const ids = new Set(filterTurbines(turbines).map((t) => t.id));
    return tasks.filter((t) => t.turbine_id == null || ids.has(t.turbine_id));
  }, [tasks, turbines, filterTurbines]);

  const counts = {
    critical: regionTasks.filter((t) => t.status === "critical").length,
    scheduled: regionTasks.filter((t) => t.status === "scheduled").length,
    in_progress: regionTasks.filter((t) => t.status === "in_progress").length,
    completed: regionTasks.filter((t) => t.status === "completed").length,
  };

  return (
    <>
      <PageHeader
        title="Maintenance"
        subtitle={`${region?.name ?? "All regions"} · scheduled, active & completed work orders`}
        actions={<RegionSelector />}
      />

      <Grid
        container
        spacing={{ xs: 1.5, md: 2.5 }}
        sx={{ mb: 3, alignItems: "stretch" }}
      >
        <Grid size={{ xs: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="Critical"
            value={counts.critical}
            accent="#EF4444"
            icon={<PriorityHighRoundedIcon />}
          />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="In Progress"
            value={counts.in_progress}
            accent="#F59E0B"
            icon={<BuildRoundedIcon />}
          />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="Scheduled"
            value={counts.scheduled}
            accent="#0EA5E9"
            icon={<ScheduleRoundedIcon />}
          />
        </Grid>
        <Grid size={{ xs: 6, md: 3 }} sx={{ display: "flex" }}>
          <StatCard
            label="Completed"
            value={counts.completed}
            accent="#22C55E"
            icon={<CheckCircleRoundedIcon />}
          />
        </Grid>
      </Grid>

      <Card>
        <CardContent>
          <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 2 }}>
            Work Orders
          </Typography>
          <Stack spacing={1.5}>
            {regionTasks.map((t) => {
              const meta = statusMeta[t.status];
              return (
                <Box
                  key={t.id}
                  sx={{
                    p: 2,
                    borderRadius: '8px',
                    background: `linear-gradient(135deg, ${meta.color}14, ${meta.color}03)`,
                    border: `1px solid ${meta.color}33`,
                  }}
                >
                  <Stack
                    direction={{ xs: "column", md: "row" }}
                    spacing={2}
                    sx={{ alignItems: { md: "center" }, justifyContent: "space-between" }}
                  >
                    <Box>
                      <Stack direction="row" spacing={1} sx={{ alignItems: "center", mb: 0.5 }}>
                        <Chip
                          size="small"
                          label={meta.label}
                          sx={{ fontWeight: 700, bgcolor: `${meta.color}22`, color: meta.color }}
                        />
                        <Chip
                          size="small"
                          variant="outlined"
                          label={`Turbine ${String(t.turbine_id).padStart(2, "0")}`}
                        />
                      </Stack>
                      <Typography variant="body1" sx={{ fontWeight: 700 }}>
                        {t.task}
                      </Typography>
                      <Typography variant="body2" sx={{ color: "text.secondary" }}>
                        Technician: {t.technician ?? "Unassigned"} ·{" "}
                        {new Date(t.scheduled_for).toLocaleDateString()}
                      </Typography>
                    </Box>
                    {t.status === "in_progress" && (
                      <Box sx={{ minWidth: 200 }}>
                        <Typography variant="caption" sx={{ color: "text.secondary" }}>
                          Progress
                        </Typography>
                        <LinearProgress
                          variant="determinate"
                          value={65}
                          sx={{ height: 8, borderRadius: '8px' }}
                        />
                      </Box>
                    )}
                  </Stack>
                </Box>
              );
            })}
          </Stack>
        </CardContent>
      </Card>
    </>
  );
}
