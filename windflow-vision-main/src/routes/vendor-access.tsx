import { createFileRoute } from "@tanstack/react-router";
import { useMemo, useState } from "react";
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
  MenuItem,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import FastForwardRoundedIcon from "@mui/icons-material/FastForwardRounded";
import { PageHeader } from "@/components/PageHeader";
import { useAuth } from "@/contexts/AuthContext";
import { useNotify } from "@/contexts/NotificationContext";
import { AccessDenied } from "@/components/auth/AccessDenied";
import { StepUpDialog } from "@/components/auth/StepUpDialog";
import { canPerform } from "@/features/auth/policies";
import { DEMO_WIND_FARMS } from "@/features/auth/seedData";
import type { VendorAccessWindow } from "@/features/auth/types";

export const Route = createFileRoute("/vendor-access")({
  head: () => ({ meta: [{ title: "Vendor Access — Chennai WindOps" }] }),
  component: VendorAccessPage,
});

const STATUS_COLOR: Record<
  VendorAccessWindow["status"],
  "default" | "warning" | "info" | "success" | "error"
> = {
  disabled: "default",
  pending_approval: "warning",
  scheduled: "info",
  active: "success",
  expired: "default",
  revoked: "error",
};

function VendorAccessPage() {
  const { adapter, user, session, users } = useAuth();
  const { notify } = useNotify();
  const qc = useQueryClient();

  const { data: windows = [], isLoading } = useQuery({
    queryKey: ["vendor-windows"],
    queryFn: () => adapter.listVendorWindows(),
  });

  const decision = canPerform({
    user,
    session,
    permission: "vendor.access.activate",
  });

  const vendorUsers = useMemo(
    () => users.filter((u) => u.roles.includes("VENDOR")),
    [users],
  );
  const userById = useMemo(() => new Map(users.map((u) => [u.id, u])), [users]);

  const [feedback, setFeedback] = useState<string | null>(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [pendingActivate, setPendingActivate] = useState<{
    vendorUserId: string;
    workOrderRef: string;
    windFarmId: string;
    turbineIds: string[];
    startsAt: string;
    endsAt: string;
  } | null>(null);
  const [revokeId, setRevokeId] = useState<string | null>(null);

  const activateMut = useMutation({
    mutationFn: () => {
      if (!pendingActivate) throw new Error("No pending window");
      return adapter.activateVendorAccess(pendingActivate);
    },
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["vendor-windows"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      notify("success", "Vendor access activated.");
      setFeedback("Vendor access activated.");
      setPendingActivate(null);
      setCreateOpen(false);
    },
    onError: (e: Error) => {
      notify("error", e.message);
      setFeedback(e.message);
    },
  });

  const revokeMut = useMutation({
    mutationFn: (id: string) => adapter.revokeVendorAccess(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["vendor-windows"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      notify("warning", "Vendor access revoked.");
      setFeedback("Vendor access revoked.");
      setRevokeId(null);
    },
  });

  const advanceMut = useMutation({
    mutationFn: (minutes: number) => adapter.demoAdvanceClock(minutes),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["vendor-windows"] });
      qc.invalidateQueries({ queryKey: ["sessions"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      notify("info", "Clock advanced.");
      setFeedback(null);
    },
  });

  if (!user || !session) return null;
  if (!decision.allowed) {
    return (
      <>
        <PageHeader title="Vendor Access" subtitle="Time-bound third-party access" />
        <AccessDenied
          decision={decision}
          requestedAction="Manage vendor access"
          requiredPermission="vendor.access.activate"
          currentRole={user.roles}
          suggestion="Switch to the Security Administrator demo user."
        />
      </>
    );
  }

  return (
    <>
      <PageHeader
        title="Vendor Access"
        subtitle="Time-bound, asset-scoped third-party access"
        actions={
          <Stack direction="row" spacing={1}>
            <Tooltip title="Advance simulated clock by 8 hours">
              <IconButton
                size="small"
                onClick={() => advanceMut.mutate(8 * 60)}
                aria-label="Advance clock"
              >
                <FastForwardRoundedIcon fontSize="small" />
              </IconButton>
            </Tooltip>
            <Button
              size="small"
              variant="contained"
              startIcon={<AddRoundedIcon />}
              onClick={() => setCreateOpen(true)}
            >
              New access window
            </Button>
          </Stack>
        }
      />

      {feedback && (
        <Alert severity="info" sx={{ mb: 2 }} onClose={() => setFeedback(null)}>
          {feedback}
        </Alert>
      )}
      {isLoading && <LinearProgress sx={{ mb: 2 }} />}

      <Stack spacing={2}>
        {windows.length === 0 && (
          <Card>
            <CardContent>
              <Typography variant="body2" sx={{ color: "text.secondary" }}>
                No vendor windows defined.
              </Typography>
            </CardContent>
          </Card>
        )}
        {windows.map((w) => {
          const vendor = userById.get(w.vendorUserId);
          const farm = DEMO_WIND_FARMS.find((f) => f.id === w.windFarmId);
          const canRevoke = w.status === "active" || w.status === "scheduled";
          return (
            <Card key={w.id}>
              <CardContent>
                <Stack
                  direction={{ xs: "column", md: "row" }}
                  spacing={2}
                  sx={{ alignItems: { md: "center" }, justifyContent: "space-between" }}
                >
                  <Box sx={{ flex: 1, minWidth: 0 }}>
                    <Stack direction="row" spacing={1} sx={{ flexWrap: "wrap", gap: 0.5, mb: 0.5 }}>
                      <Chip
                        size="small"
                        label={w.status.replace("_", " ")}
                        color={STATUS_COLOR[w.status]}
                        sx={{ textTransform: "capitalize", fontWeight: 600 }}
                      />
                      <Chip
                        size="small"
                        variant="outlined"
                        label={w.workOrderRef}
                        sx={{ fontWeight: 500 }}
                      />
                    </Stack>
                    <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                      {vendor?.displayName ?? w.vendorUserId} · {farm?.name ?? w.windFarmId}
                    </Typography>
                    <Typography variant="body2" sx={{ color: "text.secondary" }}>
                      Turbines: {w.turbineIds.join(", ") || "—"}
                    </Typography>
                    <Typography variant="caption" sx={{ color: "text.secondary", display: "block" }}>
                      {new Date(w.startsAt).toLocaleString()} →{" "}
                      {new Date(w.endsAt).toLocaleString()}
                    </Typography>
                  </Box>
                  <Stack direction="row" spacing={1} sx={{ flexShrink: 0 }}>
                    {canRevoke && (
                      <Button
                        size="small"
                        color="error"
                        variant="outlined"
                        onClick={() => setRevokeId(w.id)}
                      >
                        Revoke
                      </Button>
                    )}
                  </Stack>
                </Stack>
              </CardContent>
            </Card>
          );
        })}
      </Stack>

      <CreateVendorWindowDialog
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        vendorUsers={vendorUsers}
        onSubmit={(input) => setPendingActivate(input)}
      />

      <StepUpDialog
        open={!!pendingActivate}
        title="Verify before activating vendor access"
        subtitle={pendingActivate?.workOrderRef}
        onConfirmed={async () => {
          await activateMut.mutateAsync();
        }}
        onClose={() => setPendingActivate(null)}
      />

      <StepUpDialog
        open={!!revokeId}
        title="Verify before revoking vendor access"
        onConfirmed={async () => {
          if (revokeId) await revokeMut.mutateAsync(revokeId);
        }}
        onClose={() => setRevokeId(null)}
      />
    </>
  );
}

function CreateVendorWindowDialog({
  open,
  onClose,
  vendorUsers,
  onSubmit,
}: {
  open: boolean;
  onClose: () => void;
  vendorUsers: Array<{ id: string; displayName: string; scope: { turbineIds?: string[]; windFarmIds: string[] | null } }>;
  onSubmit: (input: {
    vendorUserId: string;
    workOrderRef: string;
    windFarmId: string;
    turbineIds: string[];
    startsAt: string;
    endsAt: string;
  }) => void;
}) {
  const [vendorUserId, setVendorUserId] = useState(vendorUsers[0]?.id ?? "");
  const [workOrderRef, setWorkOrderRef] = useState("");
  const [windFarmId, setWindFarmId] = useState(DEMO_WIND_FARMS[0].id);
  const [turbineIds, setTurbineIds] = useState<string[]>([]);
  const [durationHours, setDurationHours] = useState(6);
  const [error, setError] = useState<string | null>(null);

  const farm = DEMO_WIND_FARMS.find((f) => f.id === windFarmId);

  function submit() {
    if (!vendorUserId || !workOrderRef.trim() || turbineIds.length === 0) {
      setError("All fields required.");
      return;
    }
    const startsAt = new Date().toISOString();
    const endsAt = new Date(Date.now() + durationHours * 3600 * 1000).toISOString();
    onSubmit({
      vendorUserId,
      workOrderRef: workOrderRef.trim(),
      windFarmId,
      turbineIds,
      startsAt,
      endsAt,
    });
    setError(null);
  }

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>New vendor access window</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <TextField
            select
            label="Vendor"
            value={vendorUserId}
            onChange={(e) => setVendorUserId(e.target.value)}
            fullWidth
          >
            {vendorUsers.map((v) => (
              <MenuItem key={v.id} value={v.id}>
                {v.displayName}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            label="Work-order reference"
            value={workOrderRef}
            onChange={(e) => setWorkOrderRef(e.target.value)}
            placeholder="WO-2026-…"
            fullWidth
          />
          <TextField
            select
            label="Wind farm"
            value={windFarmId}
            onChange={(e) => {
              setWindFarmId(e.target.value);
              setTurbineIds([]);
            }}
            fullWidth
          >
            {DEMO_WIND_FARMS.map((f) => (
              <MenuItem key={f.id} value={f.id}>
                {f.name}
              </MenuItem>
            ))}
          </TextField>
          <Stack direction="row" spacing={0.5} sx={{ flexWrap: "wrap", gap: 0.5 }}>
            {farm?.turbineIds.map((t) => {
              const on = turbineIds.includes(t);
              return (
                <Chip
                  key={t}
                  label={t}
                  size="small"
                  color={on ? "primary" : "default"}
                  variant={on ? "filled" : "outlined"}
                  onClick={() =>
                    setTurbineIds((prev) =>
                      prev.includes(t) ? prev.filter((x) => x !== t) : [...prev, t],
                    )
                  }
                  sx={{ cursor: "pointer" }}
                />
              );
            })}
          </Stack>
          <TextField
            type="number"
            label="Duration (hours)"
            value={durationHours}
            onChange={(e) => setDurationHours(Math.max(1, Number(e.target.value) || 1))}
            slotProps={{ htmlInput: { min: 1, max: 48 } }}
          />
          {error && <Alert severity="error">{error}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" onClick={submit}>
          Continue to verification
        </Button>
      </DialogActions>
    </Dialog>
  );
}
