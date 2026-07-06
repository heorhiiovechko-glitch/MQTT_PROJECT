import { createFileRoute } from "@tanstack/react-router";
import { useMemo, useState } from "react";
import {
  Alert,
  Box,
  Card,
  CardContent,
  Chip,
  LinearProgress,
  Stack,
  Typography,
  Button,
} from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "@/components/PageHeader";
import { useAuth } from "@/contexts/AuthContext";
import { AccessDenied } from "@/components/auth/AccessDenied";
import { StepUpDialog } from "@/components/auth/StepUpDialog";
import { canPerform } from "@/features/auth/policies";
import type { DemoSession } from "@/features/auth/types";

export const Route = createFileRoute("/sessions")({
  head: () => ({ meta: [{ title: "Active Sessions — Chennai WindOps" }] }),
  component: SessionsPage,
});

type Row = {
  id: string;
  user: string;
  device: string;
  method: string;
  sourceZone: string;
  createdAt: string;
  expiresAt: string;
  assurance: string;
  rawId: string;
};

function SessionsPage() {
  const { adapter, user, session, users } = useAuth();
  const qc = useQueryClient();
  const { data: sessions = [], isLoading } = useQuery<DemoSession[]>({
    queryKey: ["sessions"],
    queryFn: () => adapter.listSessions(),
  });

  const decision = canPerform({ user, session, permission: "session.read" });

  const [pendingRevoke, setPendingRevoke] = useState<DemoSession | null>(null);
  const [feedback, setFeedback] = useState<string | null>(null);

  const revokeMut = useMutation({
    mutationFn: (id: string) => adapter.revokeSession(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["sessions"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      setFeedback("Session revoked.");
    },
    onError: (e: Error) => setFeedback(e.message),
  });

  const userById = useMemo(() => new Map(users.map((u) => [u.id, u])), [users]);

  const rows: Row[] = useMemo(
    () =>
      sessions.map((s) => ({
        // Display id is a short masked handle, never the raw mock id.
        id: `sess-${s.id.slice(-4)}`,
        rawId: s.id,
        user: userById.get(s.userId)?.displayName ?? s.userId,
        device: s.device,
        method: s.authenticationMethod,
        sourceZone: s.sourceZone,
        createdAt: new Date(s.createdAt).toLocaleString(),
        expiresAt: new Date(s.expiresAt).toLocaleString(),
        assurance: s.assurance,
      })),
    [sessions, userById],
  );

  const cols: GridColDef<Row>[] = useMemo(
    () => [
      { field: "id", headerName: "Session", width: 110 },
      { field: "user", headerName: "User", width: 170 },
      { field: "device", headerName: "Device", width: 160 },
      { field: "method", headerName: "Method", width: 130 },
      { field: "sourceZone", headerName: "Source", width: 140 },
      { field: "createdAt", headerName: "Created", width: 170 },
      { field: "expiresAt", headerName: "Expires", width: 170 },
      {
        field: "assurance",
        headerName: "Assurance",
        width: 140,
        renderCell: (p) => (
          <Chip
            size="small"
            variant="outlined"
            label={p.value as string}
            color={p.value === "break_glass" ? "warning" : "default"}
            sx={{ textTransform: "capitalize", fontWeight: 500 }}
          />
        ),
      },
      {
        field: "actions",
        headerName: "",
        width: 110,
        sortable: false,
        renderCell: (p) => (
          <Button
            size="small"
            color="error"
            onClick={() => {
              const s = sessions.find((x) => x.id === p.row.rawId);
              if (s) setPendingRevoke(s);
            }}
          >
            Revoke
          </Button>
        ),
      },
    ],
    [sessions],
  );

  if (!user || !session) return null;
  if (!decision.allowed) {
    return (
      <>
        <PageHeader title="Active Sessions" subtitle="Session management" />
        <AccessDenied
          decision={decision}
          requestedAction="View active sessions"
          requiredPermission="session.read"
          currentRole={user.roles}
          suggestion="Switch to the Security Administrator demo user."
        />
      </>
    );
  }

  return (
    <>
      <PageHeader
        title="Active Sessions"
        subtitle="Inspect and revoke simulated sessions"
      />
      {feedback && (
        <Alert severity="info" sx={{ mb: 2 }} onClose={() => setFeedback(null)}>
          {feedback}
        </Alert>
      )}
      <Card>
        <CardContent>
          {isLoading && <LinearProgress sx={{ mb: 2 }} />}
          <Typography variant="caption" sx={{ color: "text.secondary", display: "block", mb: 1 }}>
            {sessions.length} active session{sessions.length === 1 ? "" : "s"} ·
            Session identifiers are masked.
          </Typography>
          <Box sx={{ width: "100%", height: 520 }}>
            <DataGrid
              rows={rows}
              columns={cols}
              density="compact"
              disableRowSelectionOnClick
              pageSizeOptions={[10, 25]}
              initialState={{ pagination: { paginationModel: { pageSize: 10 } } }}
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

      <StepUpDialog
        open={!!pendingRevoke}
        title="Verify before revoking session"
        subtitle={pendingRevoke ? `Session sess-${pendingRevoke.id.slice(-4)}` : undefined}
        onConfirmed={async () => {
          if (!pendingRevoke) return;
          await revokeMut.mutateAsync(pendingRevoke.id);
          setPendingRevoke(null);
        }}
        onClose={() => setPendingRevoke(null)}
      />
    </>
  );
}
