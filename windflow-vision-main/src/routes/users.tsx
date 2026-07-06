import { createFileRoute } from "@tanstack/react-router";
import { useMemo, useState } from "react";
import {
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  LinearProgress,
  Stack,
  Typography,
} from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { PageHeader } from "@/components/PageHeader";
import { useAuth } from "@/contexts/AuthContext";
import { useNotify } from "@/contexts/NotificationContext";
import { AccessDenied } from "@/components/auth/AccessDenied";
import { StepUpDialog } from "@/components/auth/StepUpDialog";
import { CreateUserStepper } from "@/components/auth/CreateUserStepper";
import { ROLE_LABELS, canPerform } from "@/features/auth/policies";
import type { CreateUserInput, DemoUser } from "@/features/auth/types";

export const Route = createFileRoute("/users")({
  head: () => ({ meta: [{ title: "User Management — Chennai WindOps" }] }),
  component: UsersPage,
});

type Row = {
  id: string;
  displayName: string;
  username: string;
  status: DemoUser["status"];
  roles: string;
  scope: string;
  authenticators: number;
  lastSignIn: string;
};

function UsersPage() {
  const { adapter, user, session, refresh } = useAuth();
  const { notify } = useNotify();
  const qc = useQueryClient();

  const decision = canPerform({ user, session, permission: "user.read" });
  const canCreate = canPerform({ user, session, permission: "user.create" }).allowed;
  const canSuspend = canPerform({ user, session, permission: "user.suspend" }).allowed;
  const canReactivate = canPerform({ user, session, permission: "user.reactivate" }).allowed;

  const { data: users = [], isLoading } = useQuery<DemoUser[]>({
    queryKey: ["users"],
    queryFn: () => adapter.listUsers(),
  });

  const [createOpen, setCreateOpen] = useState(false);
  const [pendingAction, setPendingAction] = useState<
    | { kind: "suspend"; user: DemoUser }
    | { kind: "reactivate"; user: DemoUser }
    | { kind: "create"; input: CreateUserInput }
    | null
  >(null);

  const createMut = useMutation({
    mutationFn: (input: CreateUserInput) => adapter.createPendingUser(input),
    onSuccess: (u) => {
      qc.invalidateQueries({ queryKey: ["users"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      void refresh();
      notify("success", `User ${u.displayName} created (pending enrollment).`);
    },
    onError: (e: Error) => notify("error", e.message),
  });

  const suspendMut = useMutation({
    mutationFn: (id: string) => adapter.suspendUser(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["users"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      void refresh();
      notify("warning", "Account suspended.");
    },
  });

  const reactivateMut = useMutation({
    mutationFn: (id: string) => adapter.reactivateUser(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["users"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      void refresh();
      notify("success", "Account reactivated.");
    },
  });

  const rows = useMemo<Row[]>(
    () =>
      users.map((u) => ({
        id: u.id,
        displayName: u.displayName,
        username: u.username,
        status: u.status,
        roles: u.roles.map((r) => ROLE_LABELS[r]).join(", "),
        scope:
          u.scope.windFarmIds === null
            ? "All demo wind farms"
            : u.scope.windFarmIds.join(", ") || "—",
        authenticators: u.authenticatorCount,
        lastSignIn: u.lastSignInAt ? new Date(u.lastSignInAt).toLocaleString() : "Never",
      })),
    [users],
  );

  const cols: GridColDef<Row>[] = useMemo(
    () => [
      { field: "displayName", headerName: "Name", width: 170 },
      { field: "username", headerName: "Username", width: 200 },
      {
        field: "status",
        headerName: "Status",
        width: 130,
        renderCell: (p) => {
          const s = p.value as DemoUser["status"];
          const color =
            s === "active"
              ? "success"
              : s === "pending"
                ? "warning"
                : s === "suspended"
                  ? "error"
                  : "default";
          return (
            <Chip
              size="small"
              variant="outlined"
              label={s.replace("_", " ")}
              color={color}
              sx={{ textTransform: "capitalize", fontWeight: 500 }}
            />
          );
        },
      },
      { field: "roles", headerName: "Roles", width: 220 },
      { field: "scope", headerName: "Scope", width: 220 },
      { field: "authenticators", headerName: "Keys", width: 70, type: "number" },
      { field: "lastSignIn", headerName: "Last sign-in", width: 170 },
      {
        field: "actions",
        headerName: "",
        width: 200,
        sortable: false,
        renderCell: (p) => {
          const u = users.find((x) => x.id === p.row.id);
          if (!u) return null;
          const isSelf = u.id === user?.id;
          return (
            <Stack direction="row" spacing={0.5}>
              {canSuspend && u.status === "active" && !isSelf && (
                <Button
                  size="small"
                  color="error"
                  onClick={() => setPendingAction({ kind: "suspend", user: u })}
                >
                  Suspend
                </Button>
              )}
              {canReactivate && u.status === "suspended" && (
                <Button
                  size="small"
                  color="success"
                  onClick={() => setPendingAction({ kind: "reactivate", user: u })}
                >
                  Reactivate
                </Button>
              )}
            </Stack>
          );
        },
      },
    ],
    [users, user?.id, canSuspend, canReactivate],
  );

  if (!user || !session) return null;
  if (!decision.allowed) {
    return (
      <>
        <PageHeader title="User Management" subtitle="Identity directory" />
        <AccessDenied
          decision={decision}
          requestedAction="View user directory"
          requiredPermission="user.read"
          currentRole={user.roles}
          suggestion="Switch to the Identity Administrator or Auditor demo user."
        />
      </>
    );
  }

  return (
    <>
      <PageHeader
        title="User Management"
        subtitle="Identity directory and lifecycle"
        actions={
          canCreate ? (
            <Button
              size="small"
              variant="contained"
              startIcon={<AddRoundedIcon />}
              onClick={() => setCreateOpen(true)}
            >
              Create user
            </Button>
          ) : undefined
        }
      />

      <Card>
        <CardContent>
          {isLoading && <LinearProgress sx={{ mb: 2 }} />}
          <Typography variant="caption" sx={{ color: "text.secondary", display: "block", mb: 1 }}>
            {users.length} users · {users.filter((u) => u.status === "active").length} active
          </Typography>
          <Box sx={{ width: "100%", height: 600 }}>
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

      <CreateUserStepper
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        actorIsIdentityAdmin={user.roles.includes("IDENTITY_ADMIN")}
        onSubmit={async (input) => {
          // Identity admin cannot self-grant privileged roles — guarded
          // adapter-side in production. The stepper UI also blocks this when
          // username matches the actor.
          if (
            input.username === user.username &&
            ["IDENTITY_ADMIN", "SECURITY_ADMIN", "SENIOR_OPERATOR", "EMERGENCY_OPERATOR"].includes(input.initialRole)
          ) {
            throw new Error("Cannot grant privileged roles to yourself.");
          }
          setPendingAction({ kind: "create", input });
        }}
      />

      <StepUpDialog
        open={!!pendingAction}
        title={
          pendingAction?.kind === "suspend"
            ? "Verify before suspending account"
            : pendingAction?.kind === "reactivate"
              ? "Verify before reactivating account"
              : "Verify before creating user"
        }
        subtitle={
          pendingAction?.kind === "create"
            ? pendingAction.input.displayName
            : pendingAction?.user.displayName
        }
        onConfirmed={async () => {
          if (!pendingAction) return;
          if (pendingAction.kind === "suspend") {
            await suspendMut.mutateAsync(pendingAction.user.id);
          } else if (pendingAction.kind === "reactivate") {
            await reactivateMut.mutateAsync(pendingAction.user.id);
          } else if (pendingAction.kind === "create") {
            await createMut.mutateAsync(pendingAction.input);
            setCreateOpen(false);
          }
          setPendingAction(null);
        }}
        onClose={() => setPendingAction(null)}
      />
    </>
  );
}
