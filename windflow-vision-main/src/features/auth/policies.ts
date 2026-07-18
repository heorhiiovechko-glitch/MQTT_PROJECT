// Role → permission matrix and the authorization helper.
//
// PRODUCTION NOTE: The production backend MUST independently authorize every
// protected operation. Frontend authorization is for user experience only and
// must never be treated as a security boundary. Hiding a UI control does not
// enforce security.

import type {
  AuthorizationDecision,
  DemoSession,
  DemoUser,
  Permission,
  Role,
  VendorAccessWindow,
} from "./types";

export const ROLE_PERMISSIONS: Record<Role, ReadonlyArray<Permission>> = {
  VIEWER: ["telemetry.read", "alarm.read", "report.read"],
  OPERATOR: [
    "telemetry.read",
    "alarm.read",
    "alarm.acknowledge",
    "report.read",
    "command.request.low_impact",
    "command.request.high_impact",
  ],
  SENIOR_OPERATOR: [
    "telemetry.read",
    "alarm.read",
    "alarm.acknowledge",
    "report.read",
    "command.request.low_impact",
    "command.request.high_impact",
    "command.approve",
    "command.execute.approved",
    "access.approve.operational",
    "device.register",
  ],
  ENGINEER: [
    "telemetry.read",
    "alarm.read",
    "engineering.read",
    "setpoint.change.request",
    "configuration.change.request",
    "device.register",
    "report.read",
  ],
  IDENTITY_ADMIN: [
    "user.read",
    "user.create",
    "user.suspend",
    "user.reactivate",
    "authenticator.read",
    "authenticator.revoke",
    "role.assignment.request",
    "device.register",
  ],
  SECURITY_ADMIN: [
    "session.read",
    "session.revoke",
    "security.policy.read",
    "vendor.access.activate",
    "audit.read",
    "security.event.review",
  ],
  AUDITOR: ["audit.read", "user.read", "access.report.read", "session.history.read"],
  VENDOR: ["telemetry.read", "maintenance.read", "maintenance.request"],
  EMERGENCY_OPERATOR: [
    "emergency.monitor",
    "emergency.command.request",
    "emergency.command.execute",
    "telemetry.read",
    "alarm.read",
  ],
};

export const ROLE_LABELS: Record<Role, string> = {
  VIEWER: "Viewer",
  OPERATOR: "Operator",
  SENIOR_OPERATOR: "Senior Operator",
  ENGINEER: "Engineer",
  IDENTITY_ADMIN: "Identity Administrator",
  SECURITY_ADMIN: "Security Administrator",
  AUDITOR: "Auditor",
  VENDOR: "Vendor",
  EMERGENCY_OPERATOR: "Emergency Operator",
};

export function userHasPermission(user: DemoUser, permission: Permission): boolean {
  return user.roles.some((role) => ROLE_PERMISSIONS[role].includes(permission));
}

export function userInScope(
  user: DemoUser,
  windFarmId: string | null,
  turbineId: string | null = null,
): boolean {
  if (windFarmId === null) return true;
  const farms = user.scope.windFarmIds;
  if (farms !== null && !farms.includes(windFarmId)) return false;
  if (turbineId && user.scope.turbineIds && user.scope.turbineIds.length > 0) {
    return user.scope.turbineIds.includes(turbineId);
  }
  return true;
}

export type CanPerformInput = {
  user: DemoUser | null;
  permission: Permission;
  windFarmId?: string | null;
  turbineId?: string | null;
  session: DemoSession | null;
  requireStepUp?: boolean;
  vendorWindow?: VendorAccessWindow | null;
  currentTime?: Date;
};

export function canPerform({
  user,
  permission,
  windFarmId = null,
  turbineId = null,
  session,
  requireStepUp = false,
  vendorWindow = null,
  currentTime = new Date(),
}: CanPerformInput): AuthorizationDecision {
  if (!user || !session) {
    return {
      allowed: false,
      reasonCode: "NO_SESSION",
      humanReadableReason: "Sign in to perform this action.",
      requiresStepUp: false,
      requiresApproval: false,
      scopeMatched: false,
    };
  }

  if (user.status === "suspended") {
    return {
      allowed: false,
      reasonCode: "ACCOUNT_SUSPENDED",
      humanReadableReason: "This account is suspended. Contact an identity administrator.",
      requiresStepUp: false,
      requiresApproval: false,
      scopeMatched: false,
    };
  }

  if (new Date(session.expiresAt) <= currentTime) {
    return {
      allowed: false,
      reasonCode: "SESSION_EXPIRED",
      humanReadableReason: "Your session has expired. Please sign in again.",
      requiresStepUp: false,
      requiresApproval: false,
      scopeMatched: false,
    };
  }

  if (user.roles.includes("VENDOR")) {
    const active =
      vendorWindow &&
      vendorWindow.status === "active" &&
      new Date(vendorWindow.startsAt) <= currentTime &&
      new Date(vendorWindow.endsAt) > currentTime;
    if (!active) {
      return {
        allowed: false,
        reasonCode: "VENDOR_WINDOW_INACTIVE",
        humanReadableReason: "Vendor access window is not currently active.",
        requiresStepUp: false,
        requiresApproval: false,
        scopeMatched: false,
      };
    }
  }

  if (!userHasPermission(user, permission)) {
    return {
      allowed: false,
      reasonCode: "ROLE_PERMISSION_MISSING",
      humanReadableReason:
        "Your current role does not include the permission required for this action.",
      requiresStepUp: false,
      requiresApproval: false,
      scopeMatched: false,
    };
  }

  const inScope = userInScope(user, windFarmId, turbineId);
  if (!inScope) {
    return {
      allowed: false,
      reasonCode: "RESOURCE_SCOPE_MISMATCH",
      humanReadableReason: "The selected asset is outside your assigned scope.",
      requiresStepUp: false,
      requiresApproval: false,
      scopeMatched: false,
    };
  }

  if (requireStepUp) {
    const stepUpOk =
      session.stepUpExpiresAt && new Date(session.stepUpExpiresAt) > currentTime;
    if (!stepUpOk) {
      return {
        allowed: false,
        reasonCode: "STEP_UP_REQUIRED",
        humanReadableReason: "Verify with your security key to proceed.",
        requiresStepUp: true,
        requiresApproval: false,
        scopeMatched: true,
      };
    }
  }

  return {
    allowed: true,
    reasonCode: "ALLOWED",
    humanReadableReason: "Allowed.",
    requiresStepUp: false,
    requiresApproval: false,
    scopeMatched: true,
  };
}

/**
 * Separation-of-duties helper: a user cannot approve a request they raised.
 */
export function canApproveRequest(approverId: string, requesterId: string): boolean {
  return approverId !== requesterId;
}
