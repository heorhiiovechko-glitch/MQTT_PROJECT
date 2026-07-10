import { useState } from "react";
import { Alert, Button, Stack, Typography } from "@mui/material";
import PlayArrowRoundedIcon from "@mui/icons-material/PlayArrowRounded";
import StopRoundedIcon from "@mui/icons-material/StopRounded";
import PauseRoundedIcon from "@mui/icons-material/PauseRounded";
import ReplayRoundedIcon from "@mui/icons-material/ReplayRounded";
import {
  hasWindopsApi,
  windopsApi,
  type TurbineCommand,
} from "@/lib/windops-api";

const ACTIONS: { command: TurbineCommand; label: string; icon: React.ReactNode; color?: "error" | "warning" | "success" }[] = [
  { command: "start", label: "Start", icon: <PlayArrowRoundedIcon />, color: "success" },
  { command: "stop", label: "Stop", icon: <StopRoundedIcon />, color: "error" },
  { command: "pause", label: "Pause", icon: <PauseRoundedIcon />, color: "warning" },
  { command: "reset", label: "Reset", icon: <ReplayRoundedIcon /> },
];

export function TurbineCommandPanel({ imei, turbineName }: { imei: string; turbineName: string }) {
  const [busy, setBusy] = useState<TurbineCommand | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  if (!hasWindopsApi()) return null;

  const run = async (command: TurbineCommand) => {
    setBusy(command);
    setMessage(null);
    setError(null);
    try {
      const result = await windopsApi.sendCommand(imei, command, "dashboard");
      const channels = [
        result.tcp ? "TCP queued" : null,
        result.mqtt ? "MQTT published" : null,
      ].filter(Boolean).join(" + ");
      setMessage(`${turbineName}: ${command} — ${channels || "sent"}`);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Command failed");
    } finally {
      setBusy(null);
    }
  };

  return (
    <Stack spacing={1.5}>
      <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
        Remote control
      </Typography>
      <Typography variant="caption" sx={{ color: "text.secondary" }}>
        IMEI {imei} — commands queue on TCP :8888 and publish on MQTT command topic
      </Typography>
      <Stack direction="row" spacing={1} sx={{ flexWrap: "wrap", gap: 1 }}>
        {ACTIONS.map((a) => (
          <Button
            key={a.command}
            variant="outlined"
            size="small"
            color={a.color ?? "primary"}
            startIcon={a.icon}
            disabled={busy !== null}
            onClick={() => void run(a.command)}
          >
            {busy === a.command ? "Sending…" : a.label}
          </Button>
        ))}
      </Stack>
      {message && <Alert severity="success">{message}</Alert>}
      {error && <Alert severity="error">{error}</Alert>}
    </Stack>
  );
}
