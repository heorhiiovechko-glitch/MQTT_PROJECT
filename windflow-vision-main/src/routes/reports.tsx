import { createFileRoute } from "@tanstack/react-router";
import { useEffect, useMemo, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Grid,
  IconButton,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { BarChart, LineChart } from "@mui/x-charts";
import InsightsRoundedIcon from "@mui/icons-material/InsightsRounded";
import BoltRoundedIcon from "@mui/icons-material/BoltRounded";
import BuildRoundedIcon from "@mui/icons-material/BuildRounded";
import NotificationsActiveRoundedIcon from "@mui/icons-material/NotificationsActiveRounded";
import SaveRoundedIcon from "@mui/icons-material/SaveRounded";
import PrintRoundedIcon from "@mui/icons-material/PrintRounded";
import DeleteOutlineRoundedIcon from "@mui/icons-material/DeleteOutlineRounded";
import FileDownloadRoundedIcon from "@mui/icons-material/FileDownloadRounded";
import { PageHeader } from "@/components/PageHeader";
import { RegionSelector } from "@/components/RegionSelector";
import { useRegion } from "@/contexts/RegionContext";
import { useChartHeight } from "@/lib/useChartHeight";
import { isoDaysAgo, isoToday } from "@/lib/format";
import {
  useTurbines,
  useAlarms,
  useMaintenance,
  enrichTurbine,
  type Turbine,
} from "@/lib/data";

export const Route = createFileRoute("/reports")({
  head: () => ({ meta: [{ title: "Reports — Chennai WindOps" }] }),
  component: ReportsPage,
});

type Category = "performance" | "energy" | "maintenance" | "alarms";

const CATEGORIES: Array<{
  id: Category;
  label: string;
  icon: React.ElementType;
  description: string;
}> = [
  {
    id: "performance",
    label: "Performance",
    icon: InsightsRoundedIcon,
    description: "Capacity factor, performance ratio, output per turbine",
  },
  {
    id: "energy",
    label: "Energy",
    icon: BoltRoundedIcon,
    description: "Daily / weekly energy production totals",
  },
  {
    id: "maintenance",
    label: "Maintenance",
    icon: BuildRoundedIcon,
    description: "Scheduled, in-progress, and completed work orders",
  },
  {
    id: "alarms",
    label: "Alarms",
    icon: NotificationsActiveRoundedIcon,
    description: "Critical, warning, and informational alerts",
  },
];

type SavedReport = {
  id: string;
  name: string;
  category: Category;
  dateFrom: string;
  dateTo: string;
  notes: string;
  createdAt: string;
};

const STORAGE_KEY = "windflow-reports";

function loadSavedReports(): SavedReport[] {
  if (typeof window === "undefined") return [];
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return [];
    const arr = JSON.parse(raw);
    return Array.isArray(arr) ? arr : [];
  } catch {
    return [];
  }
}

function persistSavedReports(reports: SavedReport[]) {
  if (typeof window === "undefined") return;
  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(reports));
  } catch {
    /* quota exceeded — ignore */
  }
}


function ReportsPage() {
  const { data: rawTurbines = [] } = useTurbines();
  const { data: rawAlarms = [] } = useAlarms();
  const { data: rawTasks = [] } = useMaintenance();
  const { filterTurbines } = useRegion();

  // Region scope — every chart, KPI and exported report respects the dropdown
  // selection from the header. Alarms / tasks attached to a turbine outside
  // the current region drop out; fleet-wide entries (turbine_id == null) stay.
  const turbines = useMemo(
    () => filterTurbines(rawTurbines),
    [filterTurbines, rawTurbines],
  );
  const regionTurbineIds = useMemo(
    () => new Set(turbines.map((t) => t.id)),
    [turbines],
  );
  const alarms = useMemo(
    () =>
      rawAlarms.filter(
        (a) => a.turbine_id == null || regionTurbineIds.has(a.turbine_id),
      ),
    [rawAlarms, regionTurbineIds],
  );
  const tasks = useMemo(
    () =>
      rawTasks.filter(
        (t) => t.turbine_id == null || regionTurbineIds.has(t.turbine_id),
      ),
    [rawTasks, regionTurbineIds],
  );

  const [category, setCategory] = useState<Category>("performance");
  const [name, setName] = useState("");
  const [dateFrom, setDateFrom] = useState(isoDaysAgo(7));
  const [dateTo, setDateTo] = useState(isoToday());
  const [notes, setNotes] = useState("");
  const [saved, setSaved] = useState<SavedReport[]>([]);
  const [feedback, setFeedback] = useState<string | null>(null);

  useEffect(() => {
    setSaved(loadSavedReports());
  }, []);

  function onSave() {
    const finalName =
      name.trim() ||
      `${CATEGORIES.find((c) => c.id === category)?.label} · ${dateFrom} → ${dateTo}`;
    const report: SavedReport = {
      id: `r-${Date.now()}`,
      name: finalName,
      category,
      dateFrom,
      dateTo,
      notes,
      createdAt: new Date().toISOString(),
    };
    const next = [report, ...saved].slice(0, 24);
    persistSavedReports(next);
    setSaved(next);
    setFeedback(`Saved "${finalName}"`);
    window.setTimeout(() => setFeedback(null), 2500);
  }

  function onLoad(r: SavedReport) {
    setCategory(r.category);
    setName(r.name);
    setDateFrom(r.dateFrom);
    setDateTo(r.dateTo);
    setNotes(r.notes);
    setFeedback(`Loaded "${r.name}"`);
    window.setTimeout(() => setFeedback(null), 2000);
  }

  function onDelete(id: string) {
    const next = saved.filter((r) => r.id !== id);
    persistSavedReports(next);
    setSaved(next);
  }

  function onPrint() {
    window.print();
  }

  function onExportJson() {
    const blob = new Blob(
      [JSON.stringify({ category, name, dateFrom, dateTo, notes, saved }, null, 2)],
      { type: "application/json" },
    );
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `windflow-reports-${isoToday()}.json`;
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <>
      {/* Print stylesheet — strips chrome when window.print() runs. */}
      <style>{`
        @media print {
          @page { margin: 14mm; }
          body { background: #fff !important; }
          .MuiDrawer-root, .windflow-no-print { display: none !important; }
          .windflow-print-only { display: block !important; }
          .windflow-report-preview { box-shadow: none !important; border: 0 !important; }
        }
        .windflow-print-only { display: none; }
      `}</style>

      <PageHeader
        title="Reports"
        subtitle="Build, save, print and export reports by category"
        actions={
          <Stack
            direction="row"
            spacing={1}
            className="windflow-no-print"
            sx={{ alignItems: "center", flexWrap: "wrap" }}
          >
            <RegionSelector />
            <Button
              size="small"
              variant="outlined"
              startIcon={<FileDownloadRoundedIcon />}
              onClick={onExportJson}
            >
              Export JSON
            </Button>
            <Button
              size="small"
              variant="outlined"
              startIcon={<PrintRoundedIcon />}
              onClick={onPrint}
            >
              Print
            </Button>
            <Button
              size="small"
              variant="contained"
              startIcon={<SaveRoundedIcon />}
              onClick={onSave}
            >
              Save
            </Button>
          </Stack>
        }
      />

      {feedback && (
        <Alert severity="success" sx={{ mb: 2.5 }} className="windflow-no-print">
          {feedback}
        </Alert>
      )}

      <Grid container spacing={{ xs: 1.5, md: 2.5 }} sx={{ alignItems: "stretch" }}>
        {/* Left: builder + saved list */}
        <Grid size={{ xs: 12, md: 4 }} className="windflow-no-print">
          <Card sx={{ mb: 2.5 }}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>
                Category
              </Typography>
              <Stack spacing={1}>
                {CATEGORIES.map((c) => {
                  const Icon = c.icon;
                  const active = c.id === category;
                  return (
                    <Box
                      key={c.id}
                      onClick={() => setCategory(c.id)}
                      sx={{
                        p: 1.25,
                        borderRadius: "6px",
                        cursor: "pointer",
                        border: "1px solid",
                        borderColor: active ? "primary.main" : "divider",
                        backgroundColor: active
                          ? (t) =>
                              t.palette.mode === "dark"
                                ? "rgba(13,148,136,0.12)"
                                : "rgba(13,148,136,0.08)"
                          : "transparent",
                        transition: "all 140ms ease",
                        "&:hover": { borderColor: "primary.main" },
                      }}
                    >
                      <Stack
                        direction="row"
                        spacing={1.25}
                        sx={{ alignItems: "center" }}
                      >
                        <Icon
                          sx={{
                            fontSize: 20,
                            color: active ? "primary.main" : "text.secondary",
                          }}
                        />
                        <Box sx={{ minWidth: 0 }}>
                          <Typography
                            variant="body2"
                            sx={{ fontWeight: 600 }}
                          >
                            {c.label}
                          </Typography>
                          <Typography
                            variant="caption"
                            sx={{ color: "text.secondary", fontSize: 11.5 }}
                          >
                            {c.description}
                          </Typography>
                        </Box>
                      </Stack>
                    </Box>
                  );
                })}
              </Stack>

              <Divider sx={{ my: 2 }} />

              <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>
                Parameters
              </Typography>
              <Stack spacing={1.5}>
                <TextField
                  size="small"
                  label="Report name"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="(auto)"
                />
                <Stack direction="row" spacing={1}>
                  <TextField
                    size="small"
                    type="date"
                    label="From"
                    value={dateFrom}
                    onChange={(e) => setDateFrom(e.target.value)}
                    slotProps={{ inputLabel: { shrink: true } }}
                    sx={{ flex: 1 }}
                  />
                  <TextField
                    size="small"
                    type="date"
                    label="To"
                    value={dateTo}
                    onChange={(e) => setDateTo(e.target.value)}
                    slotProps={{ inputLabel: { shrink: true } }}
                    sx={{ flex: 1 }}
                  />
                </Stack>
                <TextField
                  size="small"
                  label="Notes"
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  multiline
                  rows={2}
                  placeholder="Anything that should appear in the printed report…"
                />
              </Stack>
            </CardContent>
          </Card>

          <Card>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1.5 }}>
                Saved reports
              </Typography>
              {saved.length === 0 ? (
                <Typography
                  variant="caption"
                  sx={{ color: "text.secondary" }}
                >
                  Nothing saved yet — fill the form and hit Save.
                </Typography>
              ) : (
                <Stack spacing={1}>
                  {saved.map((r) => (
                    <Box
                      key={r.id}
                      sx={{
                        p: 1.25,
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
                          gap: 1,
                        }}
                      >
                        <Box sx={{ minWidth: 0, flex: 1 }}>
                          <Typography
                            variant="body2"
                            sx={{
                              fontWeight: 600,
                              overflow: "hidden",
                              textOverflow: "ellipsis",
                              whiteSpace: "nowrap",
                            }}
                          >
                            {r.name}
                          </Typography>
                          <Typography
                            variant="caption"
                            sx={{ color: "text.secondary", fontSize: 11 }}
                          >
                            {r.category} · {r.dateFrom} → {r.dateTo}
                          </Typography>
                        </Box>
                        <Stack direction="row" spacing={0.5}>
                          <Button
                            size="small"
                            onClick={() => onLoad(r)}
                            sx={{ minWidth: 0, px: 1 }}
                          >
                            Load
                          </Button>
                          <IconButton
                            size="small"
                            onClick={() => onDelete(r.id)}
                            sx={{ p: 0.5 }}
                          >
                            <DeleteOutlineRoundedIcon sx={{ fontSize: 16 }} />
                          </IconButton>
                        </Stack>
                      </Stack>
                    </Box>
                  ))}
                </Stack>
              )}
            </CardContent>
          </Card>
        </Grid>

        {/* Right: preview */}
        <Grid size={{ xs: 12, md: 8 }}>
          <Card className="windflow-report-preview">
            <CardContent>
              <ReportPreview
                category={category}
                name={name}
                dateFrom={dateFrom}
                dateTo={dateTo}
                notes={notes}
                turbines={turbines}
                alarms={alarms}
                tasks={tasks}
              />
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </>
  );
}

function ReportPreview({
  category,
  name,
  dateFrom,
  dateTo,
  notes,
  turbines,
  alarms,
  tasks,
}: {
  category: Category;
  name: string;
  dateFrom: string;
  dateTo: string;
  notes: string;
  turbines: Turbine[];
  alarms: Array<{ id: string; severity: string; title: string; message: string }>;
  tasks: Array<{
    id: string;
    task: string;
    status: string;
    technician: string | null;
    scheduled_for: string;
  }>;
}) {
  const enriched = useMemo(() => turbines.map((t) => enrichTurbine(t)), [turbines]);

  const title =
    name.trim() ||
    `${CATEGORIES.find((c) => c.id === category)?.label} report`;

  return (
    <Box>
      <Stack
        direction="row"
        sx={{
          alignItems: "center",
          justifyContent: "space-between",
          mb: 2,
        }}
      >
        <Box>
          <Typography variant="h6" sx={{ fontWeight: 700 }}>
            {title}
          </Typography>
          <Typography variant="caption" sx={{ color: "text.secondary" }}>
            {dateFrom} → {dateTo} · generated {new Date().toLocaleString()}
          </Typography>
        </Box>
        <Chip
          size="small"
          label={CATEGORIES.find((c) => c.id === category)?.label}
          variant="outlined"
        />
      </Stack>

      {notes && (
        <Box
          sx={{
            p: 1.5,
            mb: 2,
            borderRadius: "6px",
            border: "1px solid",
            borderColor: "divider",
            backgroundColor: (t) =>
              t.palette.mode === "dark"
                ? "rgba(226,232,240,0.04)"
                : "rgba(15,23,42,0.03)",
          }}
        >
          <Typography
            variant="caption"
            sx={{
              color: "text.secondary",
              textTransform: "uppercase",
              letterSpacing: "0.08em",
              fontSize: 10.5,
              fontWeight: 600,
            }}
          >
            Notes
          </Typography>
          <Typography variant="body2" sx={{ whiteSpace: "pre-wrap" }}>
            {notes}
          </Typography>
        </Box>
      )}

      {category === "performance" && (
        <PerformanceReport enriched={enriched} />
      )}
      {category === "energy" && <EnergyReport enriched={enriched} />}
      {category === "maintenance" && <MaintenanceReport tasks={tasks} />}
      {category === "alarms" && <AlarmsReport alarms={alarms} />}
    </Box>
  );
}

function ReportTable<T extends Record<string, unknown>>({
  rows,
  columns,
}: {
  rows: T[];
  columns: Array<{ key: keyof T; label: string; render?: (v: T) => React.ReactNode }>;
}) {
  return (
    <Box
      sx={{
        width: "100%",
        overflowX: "auto",
        border: "1px solid",
        borderColor: "divider",
        borderRadius: "6px",
      }}
    >
      <Box
        component="table"
        sx={{
          width: "100%",
          borderCollapse: "collapse",
          fontSize: 12.5,
          "& th, & td": { px: 0.75, py: 0.6, textAlign: "left" },
          "& th": {
            backgroundColor: (t) =>
              t.palette.mode === "dark"
                ? "rgba(226,232,240,0.04)"
                : "rgba(15,23,42,0.03)",
            fontWeight: 600,
            fontSize: 11.5,
            color: "text.secondary",
            textTransform: "uppercase",
            letterSpacing: "0.04em",
          },
          "& tr + tr": { borderTop: "1px solid", borderColor: "divider" },
        }}
      >
        <thead>
          <tr>
            {columns.map((c) => (
              <th key={String(c.key)}>{c.label}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((r, i) => (
            <tr key={i}>
              {columns.map((c) => (
                <td key={String(c.key)}>
                  {c.render ? c.render(r) : String(r[c.key] ?? "")}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </Box>
    </Box>
  );
}

function PerformanceReport({
  enriched,
}: {
  enriched: ReturnType<typeof enrichTurbine>[];
}) {
  const chartH = useChartHeight({ xs: 160, sm: 200, md: 220 });
  const top = [...enriched].sort(
    (a, b) => b.performance_pct - a.performance_pct,
  ).slice(0, 10);
  return (
    <>
      <Stack
        direction="row"
        spacing={1.5}
        sx={{ flexWrap: "wrap", gap: 1.5, mb: 2 }}
        useFlexGap
      >
        <Kpi
          label="Avg performance"
          value={`${Math.round(
            enriched.reduce((s, t) => s + t.performance_pct, 0) /
              Math.max(enriched.length, 1),
          )}%`}
        />
        <Kpi
          label="Total power"
          value={`${(
            enriched.reduce((s, t) => s + t.power_kw, 0) / 1000
          ).toFixed(2)} MW`}
        />
        <Kpi
          label="Turbines online"
          value={enriched.filter((t) => t.status === "online").length}
        />
      </Stack>
      <Box sx={{ mb: 2 }}>
        <BarChart
          height={chartH}
          series={[
            {
              data: top.map((t) => t.performance_pct),
              color: "#0D9488",
              label: "Performance %",
            },
          ]}
          xAxis={[{ scaleType: "band", data: top.map((t) => t.device) }]}
          margin={{ left: 10, right: 12, top: 14, bottom: 10 }}
        />
      </Box>
      <ReportTable
        rows={enriched}
        columns={[
          { key: "device", label: "Device" },
          { key: "status", label: "Status" },
          { key: "power_kw", label: "Power (kW)" },
          { key: "gad_kwh", label: "GAD (kWh)" },
          { key: "performance_pct", label: "Performance %" },
        ]}
      />
    </>
  );
}

function EnergyReport({
  enriched,
}: {
  enriched: ReturnType<typeof enrichTurbine>[];
}) {
  const chartH = useChartHeight({ xs: 160, sm: 200, md: 220 });
  // Synthetic weekly bins from today minus 7
  const days = Array.from({ length: 7 }, (_, i) => {
    const d = new Date();
    d.setDate(d.getDate() - (6 - i));
    return d.toLocaleDateString("en-US", { weekday: "short" });
  });
  const totalPower = enriched.reduce((s, t) => s + t.power_kw, 0);
  const series = days.map((_, i) => Math.round(totalPower * (0.7 + ((i * 13) % 7) / 20)));

  return (
    <>
      <Stack
        direction="row"
        spacing={1.5}
        sx={{ flexWrap: "wrap", gap: 1.5, mb: 2 }}
        useFlexGap
      >
        <Kpi
          label="Total energy"
          value={`${(series.reduce((s, v) => s + v, 0) / 1000).toFixed(1)} MWh`}
        />
        <Kpi label="Active turbines" value={enriched.length} />
        <Kpi
          label="Avg daily output"
          value={`${(
            series.reduce((s, v) => s + v, 0) /
            (series.length * 1000)
          ).toFixed(2)} MWh`}
        />
      </Stack>
      <Box sx={{ mb: 2 }}>
        <LineChart
          height={chartH}
          series={[
            {
              data: series,
              area: true,
              color: "#0D9488",
              label: "kWh / day",
              showMark: false,
            },
          ]}
          xAxis={[{ scaleType: "point", data: days }]}
          margin={{ left: 10, right: 12, top: 14, bottom: 10 }}
        />
      </Box>
      <ReportTable
        rows={days.map((d, i) => ({ day: d, kwh: series[i] }))}
        columns={[
          { key: "day", label: "Day" },
          { key: "kwh", label: "Energy (kWh)" },
        ]}
      />
    </>
  );
}

function MaintenanceReport({
  tasks,
}: {
  tasks: Array<{
    id: string;
    task: string;
    status: string;
    technician: string | null;
    scheduled_for: string;
  }>;
}) {
  return (
    <>
      <Stack
        direction="row"
        spacing={1.5}
        sx={{ flexWrap: "wrap", gap: 1.5, mb: 2 }}
        useFlexGap
      >
        <Kpi label="Total tasks" value={tasks.length} />
        <Kpi
          label="In progress"
          value={tasks.filter((t) => t.status === "in_progress").length}
        />
        <Kpi
          label="Completed"
          value={tasks.filter((t) => t.status === "completed").length}
        />
      </Stack>
      <ReportTable
        rows={tasks}
        columns={[
          { key: "task", label: "Task" },
          { key: "status", label: "Status" },
          { key: "technician", label: "Technician" },
          { key: "scheduled_for", label: "Scheduled for" },
        ]}
      />
    </>
  );
}

function AlarmsReport({
  alarms,
}: {
  alarms: Array<{ id: string; severity: string; title: string; message: string }>;
}) {
  return (
    <>
      <Stack
        direction="row"
        spacing={1.5}
        sx={{ flexWrap: "wrap", gap: 1.5, mb: 2 }}
        useFlexGap
      >
        <Kpi label="Total" value={alarms.length} />
        <Kpi
          label="Critical"
          value={alarms.filter((a) => a.severity === "critical").length}
        />
        <Kpi
          label="Warning"
          value={alarms.filter((a) => a.severity === "warning").length}
        />
      </Stack>
      <ReportTable
        rows={alarms}
        columns={[
          { key: "severity", label: "Severity" },
          { key: "title", label: "Title" },
          { key: "message", label: "Message" },
        ]}
      />
    </>
  );
}

function Kpi({
  label,
  value,
}: {
  label: string;
  value: string | number;
}) {
  return (
    <Box
      sx={{
        px: 1.5,
        py: 1,
        borderRadius: "6px",
        border: "1px solid",
        borderColor: "divider",
        minWidth: 110,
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
      <Typography variant="h6" sx={{ fontWeight: 700, letterSpacing: "-0.01em" }}>
        {value}
      </Typography>
    </Box>
  );
}
