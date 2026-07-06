import { useState } from "react";
import {
  Box,
  Button,
  Card,
  CardContent,
  Link,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import VpnKeyRoundedIcon from "@mui/icons-material/VpnKeyRounded";
import ShieldOutlinedIcon from "@mui/icons-material/ShieldOutlined";
import FiberManualRecordIcon from "@mui/icons-material/FiberManualRecord";
import { useAuth } from "@/contexts/AuthContext";
import { SecurityKeyCeremony } from "./SecurityKeyCeremony";
import { BreakGlassDialog } from "./BreakGlassDialog";

export function LoginPage() {
  const { signIn } = useAuth();
  const [username, setUsername] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [ceremonyOpen, setCeremonyOpen] = useState(false);
  const [breakGlassOpen, setBreakGlassOpen] = useState(false);

  function start() {
    if (!username.trim()) {
      setError("Enter your username to continue.");
      return;
    }
    setError(null);
    setCeremonyOpen(true);
  }

  async function confirmCeremony() {
    try {
      await signIn(username);
    } catch (e) {
      // Generic — do not reveal whether the user exists.
      throw new Error(
        e instanceof Error && e.message
          ? "Authentication could not be completed."
          : "Authentication could not be completed.",
      );
    }
  }

  return (
    <Box
      sx={{
        minHeight: "100vh",
        display: "grid",
        placeItems: "center",
        p: { xs: 2, md: 4 },
        backgroundColor: "background.default",
      }}
    >
      <Card sx={{ width: "100%", maxWidth: 440 }}>
        <CardContent sx={{ p: { xs: 3, md: 4 } }}>
          <Stack spacing={3}>
            <Stack direction="row" spacing={1.5} alignItems="center">
              <Box
                sx={{
                  width: 40,
                  height: 40,
                  borderRadius: "8px",
                  backgroundColor: "primary.main",
                  display: "grid",
                  placeItems: "center",
                  flexShrink: 0,
                }}
              >
                <ShieldOutlinedIcon sx={{ color: "primary.contrastText", fontSize: 22 }} />
              </Box>
              <Box sx={{ minWidth: 0 }}>
                <Typography variant="h6" sx={{ fontWeight: 700, lineHeight: 1.2 }}>
                  Chennai WindOps Access Portal
                </Typography>
                <Stack direction="row" spacing={0.75} alignItems="center" sx={{ mt: 0.25 }}>
                  <FiberManualRecordIcon sx={{ fontSize: 8, color: "success.main" }} />
                  <Typography variant="caption" sx={{ color: "text.secondary" }}>
                    Service available
                  </Typography>
                </Stack>
              </Box>
            </Stack>

            <TextField
              label="Username"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              autoComplete="username"
              error={!!error}
              helperText={error ?? " "}
              onKeyDown={(e) => {
                if (e.key === "Enter") start();
              }}
              fullWidth
              autoFocus
            />

            <Button
              variant="contained"
              size="large"
              startIcon={<VpnKeyRoundedIcon />}
              onClick={start}
              fullWidth
              sx={{ py: 1.25 }}
            >
              Sign in with security key
            </Button>

            <Typography variant="caption" sx={{ color: "text.secondary", lineHeight: 1.5 }}>
              Authentication uses a hardware security key bound to your account.
              No passwords are stored or transmitted.
            </Typography>

            <Box sx={{ borderTop: 1, borderColor: "divider", pt: 2 }}>
              <Link
                component="button"
                type="button"
                underline="hover"
                onClick={() => setBreakGlassOpen(true)}
                sx={{ fontSize: 13, fontWeight: 600 }}
              >
                Emergency access →
              </Link>
              <Typography variant="caption" sx={{ display: "block", color: "text.secondary", mt: 0.5 }}>
                Incident response only.
              </Typography>
            </Box>
          </Stack>
        </CardContent>
      </Card>

      <SecurityKeyCeremony
        open={ceremonyOpen}
        title="Verify with security key"
        subtitle={`Signing in as ${username || "—"}`}
        onConfirm={confirmCeremony}
        onClose={() => setCeremonyOpen(false)}
      />

      <BreakGlassDialog open={breakGlassOpen} onClose={() => setBreakGlassOpen(false)} />
    </Box>
  );
}
