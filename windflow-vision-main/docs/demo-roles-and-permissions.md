# Roles and Permissions (Demo)

Defined in [`src/features/auth/policies.ts`](../src/features/auth/policies.ts).
The canonical role → permission matrix is `ROLE_PERMISSIONS`.

| Role | Key permissions |
|---|---|
| Viewer | telemetry.read, alarm.read, report.read |
| Operator | + alarm.acknowledge, command.request.* |
| Senior Operator | + command.approve, command.execute.approved, access.approve.operational |
| Engineer | telemetry.read, engineering.read, setpoint.change.request, configuration.change.request |
| Identity Administrator | user.* (no commands, no audit.delete) |
| Security Administrator | session.*, audit.read, vendor.access.activate (no commands) |
| Auditor | audit.read, user.read, access.report.read (read-only) |
| Vendor | telemetry.read, maintenance.* — scoped to assigned turbines, during access window |
| Emergency Operator | emergency.* — break-glass session only |

Separation of duties:

- A user cannot approve their own request (`canApproveRequest`).
- Identity admin cannot grant privileged roles to themselves (enforced server-side
  in production).

Resource scope:

- Each user has a `ResourceScope` of permitted wind farms and (optionally)
  specific turbines (vendor case). Out-of-scope assets trigger
  `RESOURCE_SCOPE_MISMATCH`.

**Permissions shown here are evaluated again by the production backend before
protected operations are allowed.**
