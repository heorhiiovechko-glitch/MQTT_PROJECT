// Authorization logic tests — exercised in isolation from React.
//
// Run with: npm run test

import { describe, expect, it } from "vitest";
import {
  ROLE_PERMISSIONS,
  canApproveRequest,
  canPerform,
  userHasPermission,
  userInScope,
} from "./policies";
import type { DemoSession, DemoUser, VendorAccessWindow } from "./types";

function makeUser(overrides: Partial<DemoUser> = {}): DemoUser {
  return {
    id: "u-test",
    username: "test.demo",
    displayName: "Test User",
    roles: ["VIEWER"],
    scope: { windFarmIds: null },
    status: "active",
    authenticatorCount: 1,
    lastSignInAt: null,
    createdAt: new Date().toISOString(),
    ...overrides,
  };
}

function makeSession(overrides: Partial<DemoSession> = {}): DemoSession {
  return {
    id: "s-test",
    userId: "u-test",
    createdAt: new Date().toISOString(),
    lastActivityAt: new Date().toISOString(),
    expiresAt: new Date(Date.now() + 3600 * 1000).toISOString(),
    device: "Test",
    sourceZone: "Test",
    authenticationMethod: "security_key",
    assurance: "hardware_key",
    stepUpExpiresAt: null,
    ...overrides,
  };
}

describe("ROLE_PERMISSIONS", () => {
  it("operator can request high-impact actions but cannot approve them", () => {
    const ops = ROLE_PERMISSIONS.OPERATOR;
    expect(ops).toContain("command.request.high_impact");
    expect(ops).not.toContain("command.approve");
  });

  it("senior operator can approve and execute approved actions", () => {
    const sr = ROLE_PERMISSIONS.SENIOR_OPERATOR;
    expect(sr).toContain("command.approve");
    expect(sr).toContain("command.execute.approved");
  });

  it("auditor permissions are read-only", () => {
    const aud = ROLE_PERMISSIONS.AUDITOR;
    expect(aud).toContain("audit.read");
    expect(aud).not.toContain("command.approve");
    expect(aud).not.toContain("user.suspend");
  });

  it("identity admin cannot run commands or delete audit", () => {
    const ia = ROLE_PERMISSIONS.IDENTITY_ADMIN;
    expect(ia).not.toContain("command.approve");
    expect(ia).not.toContain("command.execute.approved");
  });
});

describe("userInScope", () => {
  it("global-scope user matches any farm", () => {
    const u = makeUser({ scope: { windFarmIds: null } });
    expect(userInScope(u, "north-ridge")).toBe(true);
    expect(userInScope(u, "highland-point")).toBe(true);
  });

  it("limited-scope user only matches assigned farms", () => {
    const u = makeUser({ scope: { windFarmIds: ["north-ridge"] } });
    expect(userInScope(u, "north-ridge")).toBe(true);
    expect(userInScope(u, "coastal-valley")).toBe(false);
  });

  it("vendor turbine restriction enforces specific turbine ids", () => {
    const u = makeUser({
      scope: { windFarmIds: ["north-ridge"], turbineIds: ["NR-04", "NR-05"] },
    });
    expect(userInScope(u, "north-ridge", "NR-04")).toBe(true);
    expect(userInScope(u, "north-ridge", "NR-01")).toBe(false);
  });
});

describe("canPerform", () => {
  it("denies when there is no session", () => {
    const d = canPerform({
      user: makeUser(),
      session: null,
      permission: "telemetry.read",
    });
    expect(d.allowed).toBe(false);
    expect(d.reasonCode).toBe("NO_SESSION");
  });

  it("denies when account is suspended", () => {
    const d = canPerform({
      user: makeUser({ status: "suspended" }),
      session: makeSession(),
      permission: "telemetry.read",
    });
    expect(d.allowed).toBe(false);
    expect(d.reasonCode).toBe("ACCOUNT_SUSPENDED");
  });

  it("denies when session has expired", () => {
    const d = canPerform({
      user: makeUser(),
      session: makeSession({ expiresAt: new Date(Date.now() - 1000).toISOString() }),
      permission: "telemetry.read",
    });
    expect(d.allowed).toBe(false);
    expect(d.reasonCode).toBe("SESSION_EXPIRED");
  });

  it("denies when role lacks the permission", () => {
    const d = canPerform({
      user: makeUser({ roles: ["VIEWER"] }),
      session: makeSession(),
      permission: "command.approve",
    });
    expect(d.allowed).toBe(false);
    expect(d.reasonCode).toBe("ROLE_PERMISSION_MISSING");
  });

  it("denies on resource-scope mismatch", () => {
    const d = canPerform({
      user: makeUser({ roles: ["OPERATOR"], scope: { windFarmIds: ["north-ridge"] } }),
      session: makeSession(),
      permission: "alarm.acknowledge",
      windFarmId: "coastal-valley",
    });
    expect(d.allowed).toBe(false);
    expect(d.reasonCode).toBe("RESOURCE_SCOPE_MISMATCH");
  });

  it("requires step-up when requested and not present", () => {
    const d = canPerform({
      user: makeUser({ roles: ["SENIOR_OPERATOR"] }),
      session: makeSession(),
      permission: "command.approve",
      requireStepUp: true,
    });
    expect(d.allowed).toBe(false);
    expect(d.requiresStepUp).toBe(true);
    expect(d.reasonCode).toBe("STEP_UP_REQUIRED");
  });

  it("allows when step-up window is active", () => {
    const d = canPerform({
      user: makeUser({ roles: ["SENIOR_OPERATOR"] }),
      session: makeSession({
        stepUpExpiresAt: new Date(Date.now() + 60_000).toISOString(),
      }),
      permission: "command.approve",
      requireStepUp: true,
    });
    expect(d.allowed).toBe(true);
  });

  it("vendor without active window is denied", () => {
    const u = makeUser({
      roles: ["VENDOR"],
      scope: { windFarmIds: ["north-ridge"], turbineIds: ["NR-04"] },
    });
    const w: VendorAccessWindow = {
      id: "vw-x",
      vendorUserId: u.id,
      workOrderRef: "WO",
      windFarmId: "north-ridge",
      turbineIds: ["NR-04"],
      startsAt: new Date(Date.now() + 60_000).toISOString(),
      endsAt: new Date(Date.now() + 3600_000).toISOString(),
      approvedBy: null,
      status: "scheduled",
    };
    const d = canPerform({
      user: u,
      session: makeSession(),
      permission: "telemetry.read",
      windFarmId: "north-ridge",
      turbineId: "NR-04",
      vendorWindow: w,
    });
    expect(d.allowed).toBe(false);
    expect(d.reasonCode).toBe("VENDOR_WINDOW_INACTIVE");
  });

  it("vendor with active window matching scope is allowed", () => {
    const u = makeUser({
      roles: ["VENDOR"],
      scope: { windFarmIds: ["north-ridge"], turbineIds: ["NR-04"] },
    });
    const w: VendorAccessWindow = {
      id: "vw-x",
      vendorUserId: u.id,
      workOrderRef: "WO",
      windFarmId: "north-ridge",
      turbineIds: ["NR-04"],
      startsAt: new Date(Date.now() - 60_000).toISOString(),
      endsAt: new Date(Date.now() + 3600_000).toISOString(),
      approvedBy: "u-sec-admin",
      status: "active",
    };
    const d = canPerform({
      user: u,
      session: makeSession(),
      permission: "telemetry.read",
      windFarmId: "north-ridge",
      turbineId: "NR-04",
      vendorWindow: w,
    });
    expect(d.allowed).toBe(true);
  });
});

describe("canApproveRequest", () => {
  it("blocks self-approval", () => {
    expect(canApproveRequest("u-1", "u-1")).toBe(false);
  });

  it("allows different reviewer", () => {
    expect(canApproveRequest("u-1", "u-2")).toBe(true);
  });
});

describe("userHasPermission", () => {
  it("returns true when any role grants the permission", () => {
    const u = makeUser({ roles: ["VIEWER", "AUDITOR"] });
    expect(userHasPermission(u, "audit.read")).toBe(true);
    expect(userHasPermission(u, "command.approve")).toBe(false);
  });
});
