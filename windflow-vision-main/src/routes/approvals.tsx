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
  LinearProgress,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import CheckCircleOutlineRoundedIcon from "@mui/icons-material/CheckCircleOutlineRounded";
import CancelOutlinedIcon from "@mui/icons-material/CancelOutlined";
import PlayArrowRoundedIcon from "@mui/icons-material/PlayArrowRounded";
import AddRoundedIcon from "@mui/icons-material/AddRounded";
import MenuItem from "@mui/material/MenuItem";
import { DEMO_WIND_FARMS } from "@/features/auth/seedData";
import type { ApprovalRiskClass } from "@/features/auth/types";
import { PageHeader } from "@/components/PageHeader";
import { useAuth } from "@/contexts/AuthContext";
import { useNotify } from "@/contexts/NotificationContext";
import { AccessDenied } from "@/components/auth/AccessDenied";
import { StepUpDialog } from "@/components/auth/StepUpDialog";
import { canPerform } from "@/features/auth/policies";
import type {
  ApprovalRequest,
  ApprovalStatus,
} from "@/features/auth/types";

export const Route = createFileRoute("/approvals")({
  head: () => ({ meta: [{ title: "Approval Center — Chennai WindOps" }] }),
  component: ApprovalsPage,
});

const STATUS_COLOR: Record<ApprovalStatus, "default" | "warning" | "success" | "error" | "info"> = {
  pending: "warning",
  approved: "info",
  rejected: "error",
  expired: "default",
  executed: "success",
  cancelled: "default",
};

const RISK_COLOR: Record<"low" | "medium" | "high" | "critical", "default" | "info" | "warning" | "error"> = {
  low: "default",
  medium: "info",
  high: "warning",
  critical: "error",
};

type PendingStepUp =
  | { kind: "approve"; request: ApprovalRequest }
  | { kind: "execute"; request: ApprovalRequest };

function ApprovalsPage() {
  const { adapter, user, session, users } = useAuth();
  const { notify } = useNotify();
  const qc = useQueryClient();
  const { data: requests = [], isLoading } = useQuery({
    queryKey: ["approvals"],
    queryFn: () => adapter.listApprovalRequests(),
  });

  const canApprove = canPerform({
    user,
    session,
    permission: "command.approve",
  }).allowed;
  const canRequest = canPerform({
    user,
    session,
    permission: "command.request.high_impact",
  }).allowed;

  const userById = useMemo(() => {
    const m = new Map(users.map((u) => [u.id, u]));
    return m;
  }, [users]);

  const [pending, setPending] = useState<PendingStepUp | null>(null);
  const [rejectFor, setRejectFor] = useState<ApprovalRequest | null>(null);
  const [rejectReason, setRejectReason] = useState("");
  const [feedback, setFeedback] = useState<string | null>(null);
  const [requestOpen, setRequestOpen] = useState(false);

  const requestMut = useMutation({
    mutationFn: (input: {
      windFarmId: string;
      turbineId: string | null;
      action: string;
      businessReason: string;
      risk: ApprovalRiskClass;
    }) => adapter.requestPrivilegedAction(input),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["approvals"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      const msg = "Request submitted.";
      notify("info", "New approval request submitted.");
      setFeedback(msg);
      setRequestOpen(false);
    },
    onError: (e: Error) => {
      notify("error", e.message);
      setFeedback(e.message);
    },
  });

  const approveMut = useMutation({
    mutationFn: (id: string) => adapter.approveRequest(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["approvals"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      notify("success", "Request approved.");
      setFeedback("Request approved.");
    },
    onError: (e: Error) => {
      notify("error", e.message);
      setFeedback(e.message);
    },
  });

  const executeMut = useMutation({
    mutationFn: (id: string) => adapter.executeApprovedRequest(id),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["approvals"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      const msg = "Execution complete.";
      notify("success", msg);
      setFeedback(msg);
    },
    onError: (e: Error) => {
      notify("error", e.message);
      setFeedback(e.message);
    },
  });

  const rejectMut = useMutation({
    mutationFn: ({ id, reason }: { id: string; reason: string }) =>
      adapter.rejectRequest(id, reason),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ["approvals"] });
      qc.invalidateQueries({ queryKey: ["audit-events"] });
      notify("warning", "Request rejected.");
      setFeedback("Request rejected.");
    },
    onError: (e: Error) => {
      notify("error", e.message);
      setFeedback(e.message);
    },
  });

  if (!user || !session) return null;

  // Auditors can read this page but won't see action buttons.
  const baseDecision = canPerform({
    user,
    session,
    permission: "command.approve",
  });
  const readDecision = canPerform({
    user,
    session,
    permission: "command.request.high_impact",
  });
  if (!baseDecision.allowed && !readDecision.allowed) {
    return (
      <>
        <PageHeader title="Approval Center" subtitle="High-impact action requests" />
        <AccessDenied
          decision={baseDecision}
          requestedAction="View Approval Center"
          requiredPermission="command.approve"
          currentRole={user.roles}
          suggestion="Switch to the Senior Operator or Operator demo user."
        />
      </>
    );
  }

  async function runStepUp() {
    if (!pending) return;
    if (pending.kind === "approve") await approveMut.mutateAsync(pending.request.id);
    else await executeMut.mutateAsync(pending.request.id);
    setPending(null);
  }

  return (
    <>
      <PageHeader
        title="Approval Center"
        subtitle="High-impact action requests"
        actions={
          <Stack direction="row" spacing={1} alignItems="center">
            <Chip
              size="small"
              variant="outlined"
              label={`${requests.filter((r) => r.status === "pending").length} pending`}
              color="warning"
              sx={{ fontWeight: 500 }}
            />
            {canRequest && (
              <Button
                size="small"
                variant="contained"
                startIcon={<AddRoundedIcon />}
                onClick={() => setRequestOpen(true)}
              >
                Request action
              </Button>
            )}
          </Stack>
        }
      />

      {feedback && (
        <Alert
          severity="info"
          sx={{ mb: 2 }}
          onClose={() => setFeedback(null)}
        >
          {feedback}
        </Alert>
      )}

      {isLoading && <LinearProgress sx={{ mb: 2 }} />}

      <Stack spacing={2}>
        {requests.length === 0 && (
          <Card>
            <CardContent>
              <Typography variant="body2" sx={{ color: "text.secondary" }}>
                No approval requests yet.
              </Typography>
            </CardContent>
          </Card>
        )}
        {requests.map((req) => {
          const requester = userById.get(req.requesterId);
          const reviewer = req.reviewerId ? userById.get(req.reviewerId) : null;
          const isSelfRequest = req.requesterId === user.id;
          const showApprove = canApprove && req.status === "pending" && !isSelfRequest;
          const showReject = showApprove;
          const showExecute = canApprove && req.status === "approved";
          return (
            <Card key={req.id}>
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
                        label={req.status}
                        color={STATUS_COLOR[req.status]}
                        sx={{ textTransform: "capitalize", fontWeight: 600 }}
                      />
                      <Chip
                        size="small"
                        variant="outlined"
                        label={`risk: ${req.risk}`}
                        color={RISK_COLOR[req.risk]}
                        sx={{ textTransform: "capitalize", fontWeight: 500 }}
                      />
                      <Chip
                        size="small"
                        variant="outlined"
                        label={`${req.windFarmId}${req.turbineId ? ` · ${req.turbineId}` : ""}`}
                        sx={{ fontWeight: 500 }}
                      />
                    </Stack>
                    <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                      {req.action}
                    </Typography>
                    <Typography variant="body2" sx={{ color: "text.secondary", mb: 0.5 }}>
                      {req.businessReason}
                    </Typography>
                    <Typography variant="caption" sx={{ color: "text.secondary", display: "block" }}>
                      Requested by {requester?.displayName ?? req.requesterId} ·{" "}
                      {new Date(req.requestedAt).toLocaleString()}
                    </Typography>
                    {reviewer && (
                      <Typography variant="caption" sx={{ color: "text.secondary", display: "block" }}>
                        Reviewed by {reviewer.displayName}
                        {req.reviewedAt && ` · ${new Date(req.reviewedAt).toLocaleString()}`}
                        {req.rejectionReason && ` — ${req.rejectionReason}`}
                      </Typography>
                    )}
                    {req.executedAt && (
                      <Alert severity="success" variant="outlined" sx={{ mt: 1, fontSize: 12.5 }}>
                        Executed at {new Date(req.executedAt).toLocaleString()}.
                      </Alert>
                    )}
                    {isSelfRequest && req.status === "pending" && (
                      <Alert severity="info" variant="outlined" sx={{ mt: 1, fontSize: 12.5 }}>
                        You raised this request and cannot approve it (separation of duties).
                      </Alert>
                    )}
                  </Box>
                  <Stack direction="row" spacing={1} sx={{ flexShrink: 0 }}>
                    {showApprove && (
                      <Button
                        variant="contained"
                        size="small"
                        startIcon={<CheckCircleOutlineRoundedIcon />}
                        onClick={() => setPending({ kind: "approve", request: req })}
                      >
                        Approve
                      </Button>
                    )}
                    {showReject && (
                      <Button
                        variant="outlined"
                        color="error"
                        size="small"
                        startIcon={<CancelOutlinedIcon />}
                        onClick={() => {
                          setRejectFor(req);
                          setRejectReason("");
                        }}
                      >
                        Reject
                      </Button>
                    )}
                    {showExecute && (
                      <Button
                        variant="contained"
                        color="success"
                        size="small"
                        startIcon={<PlayArrowRoundedIcon />}
                        onClick={() => setPending({ kind: "execute", request: req })}
                      >
                        Execute
                      </Button>
                    )}
                  </Stack>
                </Stack>
              </CardContent>
            </Card>
          );
        })}
        {!canApprove && canRequest && (
          <Alert severity="info" variant="outlined">
            Your role can raise high-impact requests but not approve them. A Senior
            Operator must review pending items.
          </Alert>
        )}
      </Stack>

      <StepUpDialog
        open={!!pending}
        title={
          pending?.kind === "execute"
            ? "Verify before execution"
            : "Verify before approval"
        }
        subtitle={pending?.request.action}
        onConfirmed={runStepUp}
        onClose={() => setPending(null)}
      />

      <RequestActionDialog
        open={requestOpen}
        onClose={() => setRequestOpen(false)}
        onSubmit={(input) => requestMut.mutate(input)}
      />

      <Dialog
        open={!!rejectFor}
        onClose={() => setRejectFor(null)}
        maxWidth="xs"
        fullWidth
      >
        <DialogTitle>Reject request</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <Typography variant="body2">{rejectFor?.action}</Typography>
            <TextField
              label="Reason"
              value={rejectReason}
              onChange={(e) => setRejectReason(e.target.value)}
              multiline
              rows={3}
              autoFocus
              fullWidth
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setRejectFor(null)}>Cancel</Button>
          <Button
            variant="contained"
            color="error"
            disabled={!rejectReason.trim()}
            onClick={async () => {
              if (!rejectFor) return;
              await rejectMut.mutateAsync({ id: rejectFor.id, reason: rejectReason.trim() });
              setRejectFor(null);
            }}
          >
            Reject
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}

function RequestActionDialog({
  open,
  onClose,
  onSubmit,
}: {
  open: boolean;
  onClose: () => void;
  onSubmit: (input: {
    windFarmId: string;
    turbineId: string | null;
    action: string;
    businessReason: string;
    risk: ApprovalRiskClass;
  }) => void;
}) {
  const [windFarmId, setWindFarmId] = useState(DEMO_WIND_FARMS[0].id);
  const [turbineId, setTurbineId] = useState<string>(DEMO_WIND_FARMS[0].turbineIds[0]);
  const [action, setAction] = useState("Request turbine restart");
  const [businessReason, setBusinessReason] = useState("");
  const [risk, setRisk] = useState<ApprovalRiskClass>("high");
  const [err, setErr] = useState<string | null>(null);
  const farm = DEMO_WIND_FARMS.find((f) => f.id === windFarmId);
  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>Request high-impact action</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ mt: 1 }}>
          <TextField
            select
            label="Wind farm"
            value={windFarmId}
            onChange={(e) => {
              setWindFarmId(e.target.value);
              const f = DEMO_WIND_FARMS.find((x) => x.id === e.target.value);
              if (f) setTurbineId(f.turbineIds[0]);
            }}
            fullWidth
          >
            {DEMO_WIND_FARMS.map((f) => (
              <MenuItem key={f.id} value={f.id}>
                {f.name}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            select
            label="Turbine"
            value={turbineId}
            onChange={(e) => setTurbineId(e.target.value)}
            fullWidth
          >
            {farm?.turbineIds.map((t) => (
              <MenuItem key={t} value={t}>
                {t}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            label="Action"
            value={action}
            onChange={(e) => setAction(e.target.value)}
            fullWidth
          />
          <TextField
            select
            label="Risk"
            value={risk}
            onChange={(e) => setRisk(e.target.value as ApprovalRiskClass)}
            fullWidth
          >
            <MenuItem value="low">Low</MenuItem>
            <MenuItem value="medium">Medium</MenuItem>
            <MenuItem value="high">High</MenuItem>
            <MenuItem value="critical">Critical</MenuItem>
          </TextField>
          <TextField
            label="Business reason"
            value={businessReason}
            onChange={(e) => setBusinessReason(e.target.value)}
            multiline
            rows={3}
            fullWidth
          />
          {err && <Alert severity="error">{err}</Alert>}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button
          variant="contained"
          onClick={() => {
            if (!action.trim() || !businessReason.trim()) {
              setErr("Action and business reason are required.");
              return;
            }
            setErr(null);
            onSubmit({
              windFarmId,
              turbineId,
              action: action.trim(),
              businessReason: businessReason.trim(),
              risk,
            });
          }}
        >
          Submit request
        </Button>
      </DialogActions>
    </Dialog>
  );
}
