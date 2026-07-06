// Simulated security-key ceremony modal. Does NOT perform real WebAuthn.
// Displays the UX a hardware-key flow will have once the production backend
// is wired up.

import { useEffect, useState } from "react";
import {
  Box,
  Dialog,
  DialogContent,
  Stack,
  Typography,
  LinearProgress,
  Button,
} from "@mui/material";
import VpnKeyRoundedIcon from "@mui/icons-material/VpnKeyRounded";
import CheckCircleRoundedIcon from "@mui/icons-material/CheckCircleRounded";
import ErrorOutlineRoundedIcon from "@mui/icons-material/ErrorOutlineRounded";

type Phase = "prompt" | "verifying" | "success" | "error";

export type SecurityKeyCeremonyProps = {
  open: boolean;
  title: string;
  subtitle?: string;
  // The work to run once the user "taps" the key. Resolves on success,
  // rejects with an Error for failure.
  onConfirm: () => Promise<void>;
  onClose: () => void;
};

export function SecurityKeyCeremony({
  open,
  title,
  subtitle,
  onConfirm,
  onClose,
}: SecurityKeyCeremonyProps) {
  const [phase, setPhase] = useState<Phase>("prompt");
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (open) {
      setPhase("prompt");
      setError(null);
    }
  }, [open]);

  async function start() {
    setPhase("verifying");
    setError(null);
    try {
      await onConfirm();
      setPhase("success");
      window.setTimeout(() => onClose(), 600);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Verification failed.");
      setPhase("error");
    }
  }

  return (
    <Dialog
      open={open}
      onClose={phase === "verifying" ? undefined : onClose}
      maxWidth="xs"
      fullWidth
      aria-labelledby="security-key-title"
    >
      <DialogContent sx={{ p: 3 }}>
        <Stack spacing={2} alignItems="center" sx={{ textAlign: "center" }}>
          <Box
            sx={{
              width: 56,
              height: 56,
              borderRadius: "50%",
              backgroundColor: (t) =>
                t.palette.mode === "dark"
                  ? "rgba(13,148,136,0.16)"
                  : "rgba(13,148,136,0.10)",
              display: "grid",
              placeItems: "center",
              color: phase === "error" ? "error.main" : "primary.main",
            }}
          >
            {phase === "success" ? (
              <CheckCircleRoundedIcon sx={{ fontSize: 28 }} />
            ) : phase === "error" ? (
              <ErrorOutlineRoundedIcon sx={{ fontSize: 28 }} />
            ) : (
              <VpnKeyRoundedIcon sx={{ fontSize: 28 }} />
            )}
          </Box>
          <Typography id="security-key-title" variant="h6" sx={{ fontWeight: 700 }}>
            {title}
          </Typography>
          {subtitle && (
            <Typography variant="body2" sx={{ color: "text.secondary" }}>
              {subtitle}
            </Typography>
          )}
          <Typography variant="body2" sx={{ color: "text.secondary" }}>
            {phase === "prompt" && "Insert or tap your security key to continue."}
            {phase === "verifying" && "Verifying user presence…"}
            {phase === "success" && "Authentication successful."}
            {phase === "error" && (error ?? "Verification failed.")}
          </Typography>
          {phase === "verifying" && (
            <Box sx={{ width: "100%" }}>
              <LinearProgress />
            </Box>
          )}
          <Typography variant="caption" sx={{ color: "text.secondary", fontSize: 11 }}>
            Your security key uses public-key cryptography to verify identity.
          </Typography>
          {phase !== "verifying" && phase !== "success" && (
            <Stack direction="row" spacing={1} sx={{ width: "100%", pt: 1 }}>
              <Button variant="outlined" onClick={onClose} fullWidth>
                Cancel
              </Button>
              <Button
                variant="contained"
                onClick={start}
                fullWidth
                startIcon={<VpnKeyRoundedIcon />}
              >
                Verify
              </Button>
            </Stack>
          )}
        </Stack>
      </DialogContent>
    </Dialog>
  );
}
