// Domain types for the simulated authentication & access-management demo.
//
// IMPORTANT: This is a frontend demonstration. None of these types describe a
// real authentication system. They exist to model the surface area the
// production backend will eventually expose so the UI can be built against a
// stable contract.

export type Role =
  | "VIEWER"
  | "OPERATOR"
  | "SENIOR_OPERATOR"
  | "ENGINEER"
  | "IDENTITY_ADMIN"
  | "SECURITY_ADMIN"
  | "AUDITOR"
  | "VENDOR"
  | "EMERGENCY_OPERATOR";

export type Permission =
  | "telemetry.read"
  | "alarm.read"
  | "alarm.acknowledge"
  | "report.read"
  | "command.request.low_impact"
  | "command.request.high_impact"
  | "command.approve"
  | "command.execute.approved"
  | "engineering.read"
  | "setpoint.change.request"
  | "configuration.change.request"
  | "device.register"
  | "user.read"
  | "user.create"
  | "user.suspend"
  | "user.reactivate"
  | "authenticator.read"
  | "authenticator.revoke"
  | "role.assignment.request"
  | "role.assignment.approve"
  | "session.read"
  | "session.revoke"
  | "security.policy.read"
  | "vendor.access.activate"
  | "audit.read"
  | "security.event.review"
  | "access.report.read"
  | "session.history.read"
  | "access.approve.operational"
  | "maintenance.read"
  | "maintenance.request"
  | "emergency.monitor"
  | "emergency.command.request"
  | "emergency.command.execute";

export type AssuranceLevel =
  | "hardware_key"      // Hardware security key verified
  | "step_up"           // Step-up authentication active
  | "temporary"         // Temporary / vendor access
  | "break_glass";      // Emergency session

export type ResourceScope = {
  // null means "all simulated wind farms" for that role
  windFarmIds: string[] | null;
  turbineIds?: string[]; // optional finer scope (vendor case)
};

export type DemoUser = {
  id: string;
  username: string;
  displayName: string;
  roles: Role[];
  scope: ResourceScope;
  status: "active" | "pending" | "suspended" | "break_glass_only";
  authenticatorCount: number;
  lastSignInAt: string | null;
  createdAt: string;
};

export type DemoSession = {
  id: string;            // not a credential — a demo handle only
  userId: string;
  createdAt: string;
  lastActivityAt: string;
  expiresAt: string;
  device: string;
  sourceZone: string;
  authenticationMethod: "security_key" | "break_glass";
  assurance: AssuranceLevel;
  stepUpExpiresAt: string | null;
};

export type StepUpResult = {
  ok: boolean;
  expiresAt: string;
};

export type ApprovalRiskClass = "low" | "medium" | "high" | "critical";

export type ApprovalStatus =
  | "pending"
  | "approved"
  | "rejected"
  | "expired"
  | "executed"
  | "cancelled";

export type ApprovalRequest = {
  id: string;
  requesterId: string;
  windFarmId: string;
  turbineId: string | null;
  action: string;
  businessReason: string;
  requestedAt: string;
  expiresAt: string;
  risk: ApprovalRiskClass;
  status: ApprovalStatus;
  reviewerId: string | null;
  reviewedAt: string | null;
  rejectionReason: string | null;
  executedAt: string | null;
};

export type VendorAccessWindow = {
  id: string;
  vendorUserId: string;
  workOrderRef: string;
  windFarmId: string;
  turbineIds: string[];
  startsAt: string;
  endsAt: string;
  approvedBy: string | null;
  status:
    | "disabled"
    | "pending_approval"
    | "scheduled"
    | "active"
    | "expired"
    | "revoked";
};

export type AuditSeverity = "info" | "notice" | "warning" | "critical";

export type AuditEvent = {
  id: string;
  timestamp: string;
  actorId: string | null;
  actorDisplay: string;
  action: string;
  target: string;
  result: "success" | "failure" | "denied";
  severity: AuditSeverity;
  sourceZone: string;
  correlationId: string;
  details: Record<string, string | number | boolean | null>;
};

export type CreateUserInput = {
  username: string;
  displayName: string;
  initialRole: Role;
  scope: ResourceScope;
  enrollmentMethod: "security_key_in_person" | "security_key_mailed";
};

export type RoleAssignmentInput = {
  userId: string;
  role: Role;
  reason: string;
};

export type PrivilegedActionRequestInput = {
  windFarmId: string;
  turbineId: string | null;
  action: string;
  businessReason: string;
  risk: ApprovalRiskClass;
};

export type VendorAccessInput = {
  vendorUserId: string;
  workOrderRef: string;
  windFarmId: string;
  turbineIds: string[];
  startsAt: string;
  endsAt: string;
};

export type BreakGlassInput = {
  emergencyReason: string;
  incidentRef: string;
  acknowledgedNormalAuthUnavailable: boolean;
};

export type AuthorizationReasonCode =
  | "ALLOWED"
  | "ROLE_PERMISSION_MISSING"
  | "RESOURCE_SCOPE_MISMATCH"
  | "STEP_UP_REQUIRED"
  | "APPROVAL_REQUIRED"
  | "SESSION_EXPIRED"
  | "VENDOR_WINDOW_INACTIVE"
  | "SEPARATION_OF_DUTIES"
  | "ACCOUNT_SUSPENDED"
  | "NO_SESSION";

export type AuthorizationDecision = {
  allowed: boolean;
  reasonCode: AuthorizationReasonCode;
  humanReadableReason: string;
  requiresStepUp: boolean;
  requiresApproval: boolean;
  scopeMatched: boolean;
};
