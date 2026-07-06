import { createFileRoute } from "@tanstack/react-router";
import {
  Box,
  Card,
  CardContent,
  Chip,
  LinearProgress,
  Stack,
  Typography,
} from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import { useQuery } from "@tanstack/react-query";
import { PageHeader } from "@/components/PageHeader";
import { AccessDenied } from "@/components/auth/AccessDenied";
import { useAuth } from "@/contexts/AuthContext";
import { canPerform } from "@/features/auth/policies";
import type { AuditEvent, AuditSeverity } from "@/features/auth/types";

export const Route = createFileRoute("/audit")({
  head: () => ({ meta: [{ title: "Audit Trail — Chennai WindOps" }] }),
  component: AuditPage,
});

const severityColor: Record<AuditSeverity, "default" | "info" | "warning" | "error"> = {
  info: "default",
  notice: "info",
  warning: "warning",
  critical: "error",
};

const cols: GridColDef<AuditEvent>[] = [
  {
    field: "timestamp",
    headerName: "Time",
    width: 170,
    valueFormatter: (v: unknown) =>
      typeof v === "string" ? new Date(v).toLocaleString() : String(v ?? ""),
  },
  { field: "actorDisplay", headerName: "Actor", width: 160 },
  { field: "action", headerName: "Action", width: 260 },
  { field: "target", headerName: "Target", width: 280 },
  {
    field: "result",
    headerName: "Result",
    width: 110,
    renderCell: (p) => (
      <Chip
        size="small"
        variant="outlined"
        label={p.value as string}
        color={
          p.value === "success" ? "success" : p.value === "denied" ? "warning" : "error"
        }
        sx={{ textTransform: "capitalize", fontWeight: 500 }}
      />
    ),
  },
  {
    field: "severity",
    headerName: "Severity",
    width: 110,
    renderCell: (p) => (
      <Chip
        size="small"
        variant="outlined"
        color={severityColor[p.value as AuditSeverity]}
        label={p.value as string}
        sx={{ textTransform: "capitalize", fontWeight: 500 }}
      />
    ),
  },
  { field: "sourceZone", headerName: "Source", width: 140 },
  { field: "correlationId", headerName: "Correlation", width: 130 },
];

function AuditPage() {
  const { adapter, user, session } = useAuth();
  const { data: events = [], isLoading } = useQuery({
    queryKey: ["audit-events"],
    queryFn: () => adapter.listAuditEvents(),
  });

  const decision = canPerform({
    user,
    session,
    permission: "audit.read",
  });

  if (!decision.allowed) {
    return (
      <>
        <PageHeader title="Audit Trail" subtitle="Security event history" />
        <AccessDenied
          decision={decision}
          requestedAction="View audit trail"
          requiredPermission="audit.read"
          currentRole={user?.roles ?? []}
          suggestion="Switch to the Security Administrator or Auditor demo user to view audit events."
        />
      </>
    );
  }

  function exportJson() {
    const blob = new Blob([JSON.stringify({ demo: true, events }, null, 2)], {
      type: "application/json",
    });
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = `windflow-audit-demo-${new Date().toISOString().slice(0, 10)}.json`;
    a.click();
    URL.revokeObjectURL(url);
  }

  return (
    <>
      <PageHeader
        title="Audit Trail"
        subtitle="Security event history"
        actions={
          <Stack direction="row" spacing={1}>
            <Chip
              size="small"
              variant="outlined"
              label="Read-only"
              sx={{ fontWeight: 500 }}
            />
            <Chip
              size="small"
              variant="outlined"
              color="primary"
              label="Export JSON"
              onClick={exportJson}
              sx={{ cursor: "pointer", fontWeight: 500 }}
            />
          </Stack>
        }
      />
      <Card>
        <CardContent>
          {isLoading && <LinearProgress sx={{ mb: 2 }} />}
          <Typography variant="caption" sx={{ color: "text.secondary", display: "block", mb: 1 }}>
            {events.length} event{events.length === 1 ? "" : "s"}
          </Typography>
          <Box sx={{ width: "100%", height: 640 }}>
            <DataGrid
              rows={events}
              columns={cols}
              density="compact"
              disableRowSelectionOnClick
              pageSizeOptions={[10, 25, 50]}
              initialState={{ pagination: { paginationModel: { pageSize: 25 } } }}
              sx={{
                border: 0,
                fontSize: 12.5,
                "& .MuiDataGrid-columnHeader, & .MuiDataGrid-cell": { px: 0.75 },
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
