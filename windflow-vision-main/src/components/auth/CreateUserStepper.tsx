// Multi-step user creation: identity → role → scope → enrollment → review.
// Privileged roles surface a "pending approval" notice so the demo conveys
// the second-person-approval requirement.

import { useState } from "react";
import {
  Alert,
  Box,
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Stack,
  Step,
  StepLabel,
  Stepper,
  TextField,
  Typography,
} from "@mui/material";
import { DEMO_WIND_FARMS } from "@/features/auth/seedData";
import { ROLE_LABELS } from "@/features/auth/policies";
import type { CreateUserInput, Role } from "@/features/auth/types";

const STEPS = ["Identity", "Initial role", "Scope", "Enrollment", "Review"];

const PRIVILEGED_ROLES: Role[] = [
  "SENIOR_OPERATOR",
  "IDENTITY_ADMIN",
  "SECURITY_ADMIN",
  "AUDITOR",
  "EMERGENCY_OPERATOR",
];

const ASSIGNABLE_ROLES: Role[] = [
  "VIEWER",
  "OPERATOR",
  "SENIOR_OPERATOR",
  "ENGINEER",
  "IDENTITY_ADMIN",
  "SECURITY_ADMIN",
  "AUDITOR",
  "VENDOR",
];

export type CreateUserStepperProps = {
  open: boolean;
  onClose: () => void;
  // Whether the current user is themselves an identity admin (used to gate
  // self-privilege escalation).
  actorIsIdentityAdmin: boolean;
  onSubmit: (input: CreateUserInput) => Promise<void>;
};

export function CreateUserStepper({
  open,
  onClose,
  actorIsIdentityAdmin,
  onSubmit,
}: CreateUserStepperProps) {
  const [step, setStep] = useState(0);
  const [username, setUsername] = useState("");
  const [displayName, setDisplayName] = useState("");
  const [role, setRole] = useState<Role>("VIEWER");
  const [windFarmIds, setWindFarmIds] = useState<string[]>([
    DEMO_WIND_FARMS[0].id,
  ]);
  const [enrollment, setEnrollment] =
    useState<CreateUserInput["enrollmentMethod"]>("security_key_in_person");
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  const isPrivileged = PRIVILEGED_ROLES.includes(role);

  function reset() {
    setStep(0);
    setUsername("");
    setDisplayName("");
    setRole("VIEWER");
    setWindFarmIds([DEMO_WIND_FARMS[0].id]);
    setEnrollment("security_key_in_person");
    setError(null);
  }

  function close() {
    reset();
    onClose();
  }

  function next() {
    setError(null);
    if (step === 0) {
      if (!username.trim() || !displayName.trim()) {
        setError("Username and display name are required.");
        return;
      }
      if (!/^[a-z0-9._-]+$/.test(username.trim())) {
        setError("Username may contain lowercase letters, digits, dots, dashes and underscores only.");
        return;
      }
    }
    if (step === 2 && windFarmIds.length === 0) {
      setError("Select at least one wind farm or 'All'.");
      return;
    }
    setStep((s) => s + 1);
  }

  async function submit() {
    setSubmitting(true);
    try {
      await onSubmit({
        username: username.trim(),
        displayName: displayName.trim(),
        initialRole: role,
        scope: { windFarmIds: windFarmIds.includes("__all") ? null : windFarmIds },
        enrollmentMethod: enrollment,
      });
      close();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Dialog open={open} onClose={submitting ? undefined : close} maxWidth="sm" fullWidth>
      <DialogTitle>Create user</DialogTitle>
      <DialogContent>
        <Stepper activeStep={step} alternativeLabel sx={{ mb: 3 }}>
          {STEPS.map((s) => (
            <Step key={s}>
              <StepLabel>{s}</StepLabel>
            </Step>
          ))}
        </Stepper>

        {step === 0 && (
          <Stack spacing={2}>
            <TextField
              label="Username"
              value={username}
              onChange={(e) => setUsername(e.target.value.toLowerCase())}
              placeholder="e.g. casey.smith.demo"
              fullWidth
              autoFocus
            />
            <TextField
              label="Display name"
              value={displayName}
              onChange={(e) => setDisplayName(e.target.value)}
              placeholder="Casey Smith"
              fullWidth
            />
          </Stack>
        )}

        {step === 1 && (
          <Stack spacing={2}>
            <TextField
              select
              label="Initial role"
              value={role}
              onChange={(e) => setRole(e.target.value as Role)}
              fullWidth
            >
              {ASSIGNABLE_ROLES.map((r) => (
                <MenuItem key={r} value={r}>
                  {ROLE_LABELS[r]}
                </MenuItem>
              ))}
            </TextField>
            {isPrivileged && actorIsIdentityAdmin && (
              <Alert severity="warning" variant="outlined">
                {ROLE_LABELS[role]} is a privileged role. Identity administrators
                cannot grant privileged roles to themselves and the assignment
                will be created in <b>pending approval</b> status, awaiting a
                second-person review.
              </Alert>
            )}
          </Stack>
        )}

        {step === 2 && (
          <Stack spacing={2}>
            <Typography variant="body2">Resource scope</Typography>
            <Stack direction="row" sx={{ flexWrap: "wrap", gap: 0.75 }}>
              {[{ id: "__all", name: "All demo wind farms" }, ...DEMO_WIND_FARMS].map(
                (f) => {
                  const on = windFarmIds.includes(f.id);
                  return (
                    <Chip
                      key={f.id}
                      label={f.name}
                      onClick={() => {
                        if (f.id === "__all") {
                          setWindFarmIds(["__all"]);
                        } else {
                          setWindFarmIds((prev) => {
                            const without = prev.filter((x) => x !== "__all");
                            return on ? without.filter((x) => x !== f.id) : [...without, f.id];
                          });
                        }
                      }}
                      color={on ? "primary" : "default"}
                      variant={on ? "filled" : "outlined"}
                      sx={{ cursor: "pointer" }}
                    />
                  );
                },
              )}
            </Stack>
          </Stack>
        )}

        {step === 3 && (
          <Stack spacing={2}>
            <Typography variant="body2">Authenticator enrollment</Typography>
            <TextField
              select
              label="Enrollment method"
              value={enrollment}
              onChange={(e) =>
                setEnrollment(e.target.value as CreateUserInput["enrollmentMethod"])
              }
              fullWidth
            >
              <MenuItem value="security_key_in_person">Security key — in person</MenuItem>
              <MenuItem value="security_key_mailed">Security key — mailed</MenuItem>
            </TextField>
            <Typography variant="caption" sx={{ color: "text.secondary" }}>
              Production enrollment runs the real WebAuthn registration ceremony
              with a hardware-bound credential.
            </Typography>
          </Stack>
        )}

        {step === 4 && (
          <Stack spacing={1.25}>
            <Review label="Username" value={username} mono />
            <Review label="Display name" value={displayName} />
            <Review label="Initial role" value={ROLE_LABELS[role]} />
            <Review
              label="Scope"
              value={
                windFarmIds.includes("__all")
                  ? "All demo wind farms"
                  : windFarmIds
                      .map((id) => DEMO_WIND_FARMS.find((f) => f.id === id)?.name ?? id)
                      .join(", ")
              }
            />
            <Review
              label="Enrollment"
              value={
                enrollment === "security_key_in_person"
                  ? "Security key — in person"
                  : "Security key — mailed"
              }
            />
            {isPrivileged && (
              <Alert severity="info" variant="outlined" sx={{ mt: 1 }}>
                Privileged role — the new account will be created in <b>pending</b>
                status until a second identity administrator approves it.
              </Alert>
            )}
          </Stack>
        )}

        {error && <Alert severity="error" sx={{ mt: 2 }}>{error}</Alert>}
      </DialogContent>
      <DialogActions>
        <Button onClick={close} disabled={submitting}>
          Cancel
        </Button>
        {step > 0 && (
          <Button onClick={() => setStep((s) => s - 1)} disabled={submitting}>
            Back
          </Button>
        )}
        {step < STEPS.length - 1 ? (
          <Button onClick={next} variant="contained">
            Next
          </Button>
        ) : (
          <Button onClick={submit} variant="contained" disabled={submitting}>
            {submitting ? "Creating…" : "Create user"}
          </Button>
        )}
      </DialogActions>
    </Dialog>
  );
}

function Review({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <Box sx={{ display: "flex", gap: 2 }}>
      <Typography
        variant="caption"
        sx={{
          color: "text.secondary",
          textTransform: "uppercase",
          letterSpacing: "0.06em",
          fontSize: 10.5,
          width: 110,
          flexShrink: 0,
          pt: 0.25,
        }}
      >
        {label}
      </Typography>
      <Typography
        variant="body2"
        sx={{
          fontFamily: mono ? "ui-monospace, SFMono-Regular, Menlo, monospace" : undefined,
          fontSize: mono ? 12.5 : 13.5,
        }}
      >
        {value || "—"}
      </Typography>
    </Box>
  );
}
