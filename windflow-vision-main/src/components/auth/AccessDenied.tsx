import { Alert, Box, Card, CardContent, Stack, Typography } from "@mui/material";
import LockOutlinedIcon from "@mui/icons-material/LockOutlined";
import type {
  AuthorizationDecision,
  Permission,
  Role,
} from "@/features/auth/types";
import { ROLE_LABELS } from "@/features/auth/policies";

export type AccessDeniedProps = {
  decision?: AuthorizationDecision;
  requestedAction: string;
  requiredPermission?: Permission;
  currentRole?: Role | Role[];
  resourceScope?: string;
  suggestion?: string;
};

export function AccessDenied({
  decision,
  requestedAction,
  requiredPermission,
  currentRole,
  resourceScope,
  suggestion,
}: AccessDeniedProps) {
  const reason =
    decision?.humanReadableReason ??
    "You do not have access to this resource.";
  const roles = Array.isArray(currentRole)
    ? currentRole.map((r) => ROLE_LABELS[r]).join(", ")
    : currentRole
      ? ROLE_LABELS[currentRole]
      : "—";

  return (
    <Card sx={{ maxWidth: 640 }}>
      <CardContent>
        <Stack direction="row" spacing={2} alignItems="flex-start">
          <Box
            sx={{
              width: 40,
              height: 40,
              borderRadius: "8px",
              backgroundColor: (t) =>
                t.palette.mode === "dark"
                  ? "rgba(244,114,182,0.12)"
                  : "rgba(244,114,182,0.10)",
              display: "grid",
              placeItems: "center",
              color: "error.main",
              flexShrink: 0,
            }}
          >
            <LockOutlinedIcon />
          </Box>
          <Box sx={{ flex: 1, minWidth: 0 }}>
            <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
              Access denied
            </Typography>
            <Typography variant="body2" sx={{ color: "text.secondary", mt: 0.25 }}>
              {reason}
            </Typography>
            <Box sx={{ mt: 2 }}>
              <Detail label="Requested action" value={requestedAction} />
              {requiredPermission && (
                <Detail label="Required permission" value={requiredPermission} mono />
              )}
              <Detail label="Current role" value={roles} />
              {resourceScope && <Detail label="Resource scope" value={resourceScope} />}
              {decision && (
                <Detail label="Reason code" value={decision.reasonCode} mono />
              )}
            </Box>
            {suggestion && (
              <Alert severity="info" variant="outlined" sx={{ mt: 2, fontSize: 12.5 }}>
                {suggestion}
              </Alert>
            )}
          </Box>
        </Stack>
      </CardContent>
    </Card>
  );
}

function Detail({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <Stack direction="row" spacing={2} sx={{ py: 0.5 }}>
      <Typography
        variant="caption"
        sx={{
          color: "text.secondary",
          textTransform: "uppercase",
          letterSpacing: "0.06em",
          fontSize: 10.5,
          width: 150,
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
        {value}
      </Typography>
    </Stack>
  );
}
