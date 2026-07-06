import { createFileRoute, useNavigate } from "@tanstack/react-router";
import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
  LinearProgress,
  Box,
} from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import { useMemo } from "react";
import { PageHeader } from "@/components/PageHeader";
import { enrichTurbine, useTurbines, type EnrichedTurbine } from "@/lib/data";
import { turbineChipColor } from "@/lib/status";
import { useRegion } from "@/contexts/RegionContext";
import { RegionSelector } from "@/components/RegionSelector";

export const Route = createFileRoute("/turbines/")({
  head: () => ({ meta: [{ title: "Turbines — Chennai WindOps" }] }),
  component: TurbinesPage,
});

function performanceColor(pct: number): string {
  if (pct >= 90) return "#16A34A";
  if (pct >= 70) return "#D97706";
  return "#DC2626";
}

function TurbinesPage() {
  const { data: turbines = [], isLoading } = useTurbines();
  const navigate = useNavigate();
  const { region, filterTurbines } = useRegion();

  // Filter the grid down to the currently-selected region so the device count
  // matches the headline stats on the overview / energy / performance pages.
  const regionTurbines = useMemo(
    () => filterTurbines(turbines),
    [filterTurbines, turbines],
  );

  const rows = useMemo<EnrichedTurbine[]>(
    () => regionTurbines.map((t) => enrichTurbine(t)),
    [regionTurbines],
  );

  const columns: GridColDef[] = [
    { field: "device", headerName: "Device", width: 110 },
    { field: "htsc", headerName: "HTSC", width: 72 },
    { field: "location", headerName: "Location", width: 90 },
    { field: "feeder", headerName: "Feeder", width: 80 },
    { field: "date", headerName: "Date", width: 90 },
    { field: "time", headerName: "Time", width: 62 },
    {
      field: "status",
      headerName: "Status",
      width: 100,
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
    {
      field: "wind_ms",
      headerName: "Wind (m/s)",
      width: 88,
      type: "number",
      valueFormatter: (v: unknown) =>
        typeof v === "number" ? v.toFixed(1) : String(v ?? ""),
    },
    {
      field: "power_kw",
      headerName: "Power (kW)",
      width: 95,
      type: "number",
      valueFormatter: (v: unknown) =>
        typeof v === "number" ? v.toLocaleString("en-US") : String(v ?? ""),
    },
    {
      field: "gad_kwh",
      headerName: "GAD (kWh)",
      width: 100,
      type: "number",
      valueFormatter: (v: unknown) =>
        typeof v === "number" ? v.toLocaleString("en-US") : String(v ?? ""),
    },
    {
      field: "performance_pct",
      headerName: "Performance (%)",
      width: 140,
      type: "number",
      renderCell: (p) => {
        const pct = (p.value as number) ?? 0;
        return (
          <Stack
            direction="row"
            spacing={1}
            sx={{ alignItems: "center", width: "100%" }}
          >
            <Box
              sx={{
                flex: 1,
                height: 4,
                borderRadius: 4,
                background: (t) =>
                  t.palette.mode === "dark"
                    ? "rgba(226,232,240,0.08)"
                    : "rgba(15,23,42,0.06)",
                overflow: "hidden",
              }}
            >
              <Box
                sx={{
                  height: "100%",
                  width: `${Math.min(100, Math.max(0, pct))}%`,
                  background: performanceColor(pct),
                }}
              />
            </Box>
            <Typography
              variant="caption"
              sx={{
                fontWeight: 600,
                minWidth: 36,
                textAlign: "right",
                color: performanceColor(pct),
              }}
            >
              {pct}%
            </Typography>
          </Stack>
        );
      },
    },
  ];

  return (
    <>
      <PageHeader
        title="Turbines"
        subtitle={`${region?.name ?? "All regions"} · ${rows.length} devices · click a row for detail`}
        actions={<RegionSelector />}
      />
      <Card>
        <CardContent>
          {isLoading && <LinearProgress sx={{ mb: 2 }} />}
          <Box sx={{ width: "100%", height: 640 }}>
            <DataGrid
              rows={rows}
              columns={columns}
              disableRowSelectionOnClick
              density="compact"
              pageSizeOptions={[10, 25, 50]}
              initialState={{ pagination: { paginationModel: { pageSize: 25 } } }}
              onRowClick={(params) =>
                navigate({
                  to: "/turbines/$turbineId",
                  params: { turbineId: String(params.id) },
                })
              }
              sx={{
                border: 0,
                fontSize: 12.5,
                "& .MuiDataGrid-row": { cursor: "pointer" },
                "& .MuiDataGrid-columnHeaders": {
                  background: "transparent",
                  fontWeight: 600,
                },
                "& .MuiDataGrid-columnHeader, & .MuiDataGrid-cell": {
                  px: 0.75,
                },
                "& .MuiDataGrid-cell:focus, & .MuiDataGrid-cell:focus-within": {
                  outline: "none",
                },
              }}
            />
          </Box>
        </CardContent>
      </Card>
    </>
  );
}
