import { createFileRoute } from "@tanstack/react-router";
import {
  Box,
  Card,
  CardContent,
  Stack,
  Typography,
  Chip,
} from "@mui/material";
import CheckRoundedIcon from "@mui/icons-material/CheckRounded";
import { PageHeader } from "@/components/PageHeader";
import { ROLE_LABELS, ROLE_PERMISSIONS } from "@/features/auth/policies";
import type { Permission, Role } from "@/features/auth/types";

export const Route = createFileRoute("/roles")({
  head: () => ({ meta: [{ title: "Roles & Permissions — Chennai WindOps" }] }),
  component: RolesPage,
});

// Group permissions for the matrix columns.
const GROUPS: Array<{ label: string; permissions: Permission[] }> = [
  {
    label: "Telemetry & alarms",
    permissions: ["telemetry.read", "alarm.read", "alarm.acknowledge", "report.read"],
  },
  {
    label: "Commands",
    permissions: [
      "command.request.low_impact",
      "command.request.high_impact",
      "command.approve",
      "command.execute.approved",
    ],
  },
  {
    label: "Engineering",
    permissions: [
      "engineering.read",
      "setpoint.change.request",
      "configuration.change.request",
    ],
  },
  {
    label: "Identity",
    permissions: [
      "user.read",
      "user.create",
      "user.suspend",
      "user.reactivate",
      "authenticator.read",
      "authenticator.revoke",
      "role.assignment.request",
      "role.assignment.approve",
    ],
  },
  {
    label: "Security & audit",
    permissions: [
      "session.read",
      "session.revoke",
      "security.policy.read",
      "vendor.access.activate",
      "audit.read",
      "security.event.review",
      "access.report.read",
      "session.history.read",
      "access.approve.operational",
    ],
  },
  {
    label: "Maintenance & vendor",
    permissions: ["maintenance.read", "maintenance.request"],
  },
  {
    label: "Emergency",
    permissions: [
      "emergency.monitor",
      "emergency.command.request",
      "emergency.command.execute",
    ],
  },
];

const ROLES_ORDER: Role[] = [
  "VIEWER",
  "OPERATOR",
  "SENIOR_OPERATOR",
  "ENGINEER",
  "IDENTITY_ADMIN",
  "SECURITY_ADMIN",
  "AUDITOR",
  "VENDOR",
  "EMERGENCY_OPERATOR",
];

function RolesPage() {
  return (
    <>
      <PageHeader
        title="Roles & Permissions"
        subtitle="Role matrix — inspect-only"
        actions={
          <Chip
            size="small"
            variant="outlined"
            label="Read-only"
            sx={{ fontWeight: 500 }}
          />
        }
      />

      <Stack spacing={2}>
        {GROUPS.map((group) => (
          <Card key={group.label}>
            <CardContent>
              <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1.5 }}>
                {group.label}
              </Typography>
              <Box sx={{ overflowX: "auto" }}>
                <Box
                  component="table"
                  sx={{
                    width: "100%",
                    borderCollapse: "collapse",
                    fontSize: 12.5,
                    "& th, & td": {
                      px: 1,
                      py: 0.75,
                      textAlign: "left",
                      borderBottom: "1px solid",
                      borderColor: "divider",
                    },
                    "& th": {
                      color: "text.secondary",
                      fontWeight: 600,
                      textTransform: "uppercase",
                      letterSpacing: "0.04em",
                      fontSize: 11,
                    },
                    "& td.permission": {
                      fontFamily: "ui-monospace, SFMono-Regular, Menlo, monospace",
                      fontSize: 11.5,
                      color: "text.secondary",
                    },
                  }}
                >
                  <thead>
                    <tr>
                      <th style={{ width: 220 }}>Permission</th>
                      {ROLES_ORDER.map((r) => (
                        <th key={r} style={{ textAlign: "center" }}>
                          {ROLE_LABELS[r].split(" ").map((w) => w[0]).join("")}
                        </th>
                      ))}
                    </tr>
                  </thead>
                  <tbody>
                    {group.permissions.map((perm) => (
                      <tr key={perm}>
                        <td className="permission">{perm}</td>
                        {ROLES_ORDER.map((r) => {
                          const has = ROLE_PERMISSIONS[r].includes(perm);
                          return (
                            <td key={r} style={{ textAlign: "center" }}>
                              {has ? (
                                <CheckRoundedIcon
                                  fontSize="small"
                                  color="primary"
                                  aria-label={`${ROLE_LABELS[r]} has ${perm}`}
                                />
                              ) : (
                                <Box
                                  component="span"
                                  aria-label={`${ROLE_LABELS[r]} does not have ${perm}`}
                                  sx={{ color: "text.disabled" }}
                                >
                                  ·
                                </Box>
                              )}
                            </td>
                          );
                        })}
                      </tr>
                    ))}
                  </tbody>
                </Box>
              </Box>
            </CardContent>
          </Card>
        ))}

        <Card>
          <CardContent>
            <Typography variant="subtitle1" sx={{ fontWeight: 700, mb: 1 }}>
              Role legend
            </Typography>
            <Stack direction="row" sx={{ flexWrap: "wrap", gap: 1 }}>
              {ROLES_ORDER.map((r) => (
                <Chip
                  key={r}
                  size="small"
                  variant="outlined"
                  label={`${ROLE_LABELS[r].split(" ").map((w) => w[0]).join("")} — ${ROLE_LABELS[r]}`}
                />
              ))}
            </Stack>
            <Typography variant="caption" sx={{ display: "block", color: "text.secondary", mt: 1.5 }}>
              Separation of duties: a user cannot approve their own request.
              Identity administrators cannot grant privileged roles to
              themselves (enforced server-side in production).
            </Typography>
          </CardContent>
        </Card>
      </Stack>
    </>
  );
}
