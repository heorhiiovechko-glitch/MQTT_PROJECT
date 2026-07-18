import { createFileRoute, useNavigate } from "@tanstack/react-router";
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  IconButton,
  LinearProgress,
  Stack,
  Tooltip,
  Typography,
} from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import EditRoundedIcon from "@mui/icons-material/EditRounded";
import DeleteOutlineRoundedIcon from "@mui/icons-material/DeleteOutlineRounded";
import { useMemo, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "@/components/PageHeader";
import { DeviceFormDialog } from "@/components/DeviceFormDialog";
import { RegisterDeviceButton } from "@/components/RegisterDeviceDialog";
import { useTurbines, type Turbine } from "@/lib/data";
import { turbineChipColor } from "@/lib/status";
import { useRegion } from "@/contexts/RegionContext";
import { RegionSelector } from "@/components/RegionSelector";
import { useAuth } from "@/contexts/AuthContext";
import { userHasPermission } from "@/features/auth/policies";
import { hasWindopsApi, windopsApi } from "@/lib/windops-api";

export const Route = createFileRoute("/turbines/")({
  head: () => ({ meta: [{ title: "Turbines — Chennai WindOps" }] }),
  component: TurbinesPage,
});

function formatLastSeen(value?: string | null): string {
  if (!value) return "Never";
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return String(value);
  return d.toLocaleString();
}

function registryChip(registered?: boolean) {
  if (registered === undefined) return "—";
  return registered ? "Yes" : "No";
}

function TurbinesPage() {
  const { data: turbines = [], isLoading } = useTurbines();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { user } = useAuth();
  const { region, filterTurbines } = useRegion();
  const liveApi = hasWindopsApi();
  const canManage = liveApi && user !== null && userHasPermission(user, "device.register");

  const [editTarget, setEditTarget] = useState<Turbine | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<Turbine | null>(null);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState(false);

  const regionTurbines = useMemo(() => filterTurbines(turbines), [filterTurbines, turbines]);

  const refresh = () => void queryClient.invalidateQueries({ queryKey: ["turbines"] });

  async function confirmDelete() {
    if (!deleteTarget) return;
    setDeleting(true);
    setDeleteError(null);
    try {
      await windopsApi.deleteTurbine(deleteTarget.id);
      setDeleteTarget(null);
      refresh();
    } catch (e) {
      setDeleteError(e instanceof Error ? e.message : "Delete failed");
    } finally {
      setDeleting(false);
    }
  }

  const columns: GridColDef<Turbine>[] = [
    { field: "name", headerName: "Device", width: 110 },
    { field: "imei", headerName: "IMEI", width: 150, valueFormatter: (v) => (v ? String(v) : "—") },
    {
      field: "model_type",
      headerName: "Type",
      width: 72,
      valueFormatter: (v) => (v != null ? String(v) : "—"),
    },
    {
      field: "live_status",
      headerName: "Connected",
      width: 110,
      valueGetter: (_, row) => row.live_status ?? row.status,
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
      field: "emqx_registered",
      headerName: "EMQX",
      width: 80,
      renderCell: (p) => (
        <Chip
          size="small"
          label={registryChip(p.value as boolean | undefined)}
          color={p.value ? "success" : "default"}
          variant="outlined"
        />
      ),
    },
    {
      field: "last_seen_at",
      headerName: "Last seen",
      width: 160,
      valueFormatter: (v) => formatLastSeen(v as string | null),
    },
    {
      field: "wind_speed",
      headerName: "Wind (m/s)",
      width: 88,
      type: "number",
      valueFormatter: (v: unknown) => (typeof v === "number" ? v.toFixed(1) : "0.0"),
    },
    {
      field: "power_mw",
      headerName: "Power (kW)",
      width: 95,
      type: "number",
      valueGetter: (_, row) => Math.round((row.power_mw ?? 0) * 1000),
      valueFormatter: (v: unknown) => (typeof v === "number" ? v.toLocaleString("en-US") : "0"),
    },
    {
      field: "raw_status",
      headerName: "Tag status",
      width: 100,
      valueFormatter: (v) => (v ? String(v) : "—"),
    },
    ...(canManage
      ? [
          {
            field: "actions",
            headerName: "",
            width: 96,
            sortable: false,
            filterable: false,
            disableColumnMenu: true,
            renderCell: (p) => (
              <Stack direction="row" spacing={0.25} onClick={(e) => e.stopPropagation()}>
                <Tooltip title="Edit device">
                  <IconButton size="small" onClick={() => setEditTarget(p.row)}>
                    <EditRoundedIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
                <Tooltip title="Delete device">
                  <IconButton size="small" color="error" onClick={() => setDeleteTarget(p.row)}>
                    <DeleteOutlineRoundedIcon fontSize="small" />
                  </IconButton>
                </Tooltip>
              </Stack>
            ),
          } as GridColDef<Turbine>,
        ]
      : []),
  ];

  return (
    <>
      <PageHeader
        title="Turbines"
        subtitle={
          liveApi
            ? `${region?.name ?? "All regions"} · ${regionTurbines.length} devices · Connected = live MQTT session`
            : `${region?.name ?? "All regions"} · demo data`
        }
        actions={
          <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
            {canManage && <RegisterDeviceButton onRegistered={refresh} />}
            <RegionSelector />
          </Stack>
        }
      />

      {liveApi && (
        <Alert severity="info" sx={{ mb: 2 }}>
          Online/Connected shows a live MQTT session on EMQX. Last seen and telemetry values are the last
          recorded data from the device.
        </Alert>
      )}

      <Card>
        <CardContent>
          {isLoading && <LinearProgress sx={{ mb: 2 }} />}
          <Box sx={{ width: "100%", height: 640 }}>
            <DataGrid
              rows={regionTurbines}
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
                "& .MuiDataGrid-columnHeaders": { background: "transparent", fontWeight: 600 },
                "& .MuiDataGrid-columnHeader, & .MuiDataGrid-cell": { px: 0.75 },
                "& .MuiDataGrid-cell:focus, & .MuiDataGrid-cell:focus-within": { outline: "none" },
              }}
            />
          </Box>
        </CardContent>
      </Card>

      <DeviceFormDialog
        open={editTarget !== null}
        mode="edit"
        turbine={editTarget}
        onClose={() => setEditTarget(null)}
        onSaved={() => {
          setEditTarget(null);
          refresh();
        }}
      />

      <Dialog open={deleteTarget !== null} onClose={() => !deleting && setDeleteTarget(null)} maxWidth="xs" fullWidth>
        <DialogTitle>Delete device</DialogTitle>
        <DialogContent>
          <Typography variant="body2" sx={{ mb: 1 }}>
            Remove <strong>{deleteTarget?.name}</strong> ({deleteTarget?.imei}) from WindOps database and EMQX?
          </Typography>
          {deleteError && (
            <Typography variant="body2" color="error">
              {deleteError}
            </Typography>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteTarget(null)} disabled={deleting}>
            Cancel
          </Button>
          <Button color="error" variant="contained" onClick={() => void confirmDelete()} disabled={deleting}>
            {deleting ? "Deleting…" : "Delete"}
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
