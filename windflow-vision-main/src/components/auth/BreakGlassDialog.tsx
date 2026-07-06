// Break-glass activation flow. Distinct from the normal login form — emphasises
// the seriousness of emergency access and requires explicit confirmations.

import { useState } from "react";
import {
  Alert,
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import WarningAmberRoundedIcon from "@mui/icons-material/WarningAmberRounded";
import { useAuth } from "@/contexts/AuthContext";
import { SecurityKeyCeremony } from "./SecurityKeyCeremony";

export function BreakGlassDialog({ open, onClose }: { open: boolean; onClose: () => void }) {
  const { adapter, refresh } = useAuth();
  const [reason, setReason] = useState("");
  const [incidentRef, setIncidentRef] = useState("");
  const [ack, setAck] = useState(false);
  const [ceremonyOpen, setCeremonyOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function reset() {
    setReason("");
    setIncidentRef("");
    setAck(false);
    setError(null);
  }

  function close() {
    reset();
    onClose();
  }

  function start() {
    if (!reason.trim() || !incidentRef.trim() || !ack) {
      setError("Provide a reason, an incident reference and confirm the prompt.");
      return;
    }
    setError(null);
    setCeremonyOpen(true);
  }

  async function confirm() {
    await adapter.activateBreakGlass({
      emergencyReason: reason,
      incidentRef,
      acknowledgedNormalAuthUnavailable: ack,
    });
    await refresh();
    setCeremonyOpen(false);
    close();
  }

  return (
    <>
      <Dialog open={open} onClose={close} maxWidth="sm" fullWidth>
        <DialogTitle sx={{ display: "flex", alignItems: "center", gap: 1 }}>
          <WarningAmberRoundedIcon color="warning" />
          Emergency access (break-glass)
        </DialogTitle>
        <DialogContent>
          <Stack spacing={2}>
            <Alert severity="warning" variant="outlined">
              Break-glass access is monitored and recorded with high-priority
              audit events. Emergency credentials must be rotated after use.
            </Alert>
            <TextField
              label="Emergency reason"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              multiline
              rows={2}
              fullWidth
            />
            <TextField
              label="Incident / ticket reference"
              value={incidentRef}
              onChange={(e) => setIncidentRef(e.target.value)}
              placeholder="e.g. INC-2026-0419"
              fullWidth
            />
            <FormControlLabel
              control={<Checkbox checked={ack} onChange={(e) => setAck(e.target.checked)} />}
              label={
                <Typography variant="body2">
                  I confirm that normal authentication is unavailable or
                  unsuitable for this incident.
                </Typography>
              }
            />
            {error && <Alert severity="error">{error}</Alert>}
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={close}>Cancel</Button>
          <Button variant="contained" color="warning" onClick={start}>
            Continue to verification
          </Button>
        </DialogActions>
      </Dialog>

      <SecurityKeyCeremony
        open={ceremonyOpen}
        title="Emergency verification"
        subtitle="Physical authenticator required"
        onConfirm={confirm}
        onClose={() => setCeremonyOpen(false)}
      />
    </>
  );
}
