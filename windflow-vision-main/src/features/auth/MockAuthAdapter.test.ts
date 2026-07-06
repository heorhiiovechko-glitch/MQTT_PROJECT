// Integration tests for the mock adapter — these cover the flows the demo
// promises will be enforced by the production backend.

import { beforeEach, describe, expect, it } from "vitest";
import { MockAuthAdapter } from "./MockAuthAdapter";

let adapter: MockAuthAdapter;

beforeEach(() => {
  adapter = new MockAuthAdapter();
});

describe("authentication", () => {
  it("signs in a known demo user and creates a session", async () => {
    const session = await adapter.signInWithSecurityKey("operator.demo");
    expect(session.userId).toBeTruthy();
    const current = await adapter.getCurrentSession();
    expect(current?.id).toBe(session.id);
  });

  it("returns a generic failure for unknown usernames", async () => {
    await expect(adapter.signInWithSecurityKey("nope.demo")).rejects.toThrow(
      /Authentication could not be completed/,
    );
  });

  it("rejects sign-in for break-glass-only accounts via the normal path", async () => {
    await expect(
      adapter.signInWithSecurityKey("emergency.operator.demo"),
    ).rejects.toThrow();
  });

  it("clears the current session on sign-out", async () => {
    await adapter.signInWithSecurityKey("operator.demo");
    await adapter.signOut();
    const current = await adapter.getCurrentSession();
    expect(current).toBeNull();
  });
});

describe("step-up", () => {
  it("sets a step-up window on success", async () => {
    await adapter.signInWithSecurityKey("senior.operator.demo");
    const result = await adapter.stepUpAuthentication();
    expect(result.ok).toBe(true);
    expect(new Date(result.expiresAt).getTime()).toBeGreaterThan(Date.now());
  });
});

describe("demo role switcher", () => {
  it("switches the active session to the named user", async () => {
    await adapter.signInWithSecurityKey("operator.demo");
    await adapter.demoSwitchUser("senior.operator.demo");
    const current = await adapter.getCurrentSession();
    const users = await adapter.listUsers();
    const sr = users.find((u) => u.username === "senior.operator.demo");
    expect(current?.userId).toBe(sr?.id);
  });

  it("refuses to switch into the emergency operator account", async () => {
    await adapter.signInWithSecurityKey("operator.demo");
    await expect(adapter.demoSwitchUser("emergency.operator.demo")).rejects.toThrow();
  });
});

describe("approval workflow", () => {
  it("creates a pending request from the current user", async () => {
    await adapter.signInWithSecurityKey("operator.demo");
    const req = await adapter.requestPrivilegedAction({
      windFarmId: "north-ridge",
      turbineId: "NR-01",
      action: "Restart",
      businessReason: "Test",
      risk: "high",
    });
    expect(req.status).toBe("pending");
  });

  it("blocks self-approval", async () => {
    await adapter.signInWithSecurityKey("senior.operator.demo");
    const req = await adapter.requestPrivilegedAction({
      windFarmId: "north-ridge",
      turbineId: "NR-01",
      action: "Restart",
      businessReason: "Test",
      risk: "high",
    });
    await expect(adapter.approveRequest(req.id)).rejects.toThrow(/cannot approve your own/i);
  });

  it("supports the full request → approve → execute lifecycle", async () => {
    await adapter.signInWithSecurityKey("operator.demo");
    const req = await adapter.requestPrivilegedAction({
      windFarmId: "north-ridge",
      turbineId: "NR-01",
      action: "Restart",
      businessReason: "Test",
      risk: "high",
    });
    await adapter.demoSwitchUser("senior.operator.demo");
    const approved = await adapter.approveRequest(req.id);
    expect(approved.status).toBe("approved");
    const executed = await adapter.executeApprovedRequest(req.id);
    expect(executed.status).toBe("executed");
  });

  it("prevents duplicate execution", async () => {
    await adapter.signInWithSecurityKey("operator.demo");
    const req = await adapter.requestPrivilegedAction({
      windFarmId: "north-ridge",
      turbineId: "NR-01",
      action: "Restart",
      businessReason: "Test",
      risk: "high",
    });
    await adapter.demoSwitchUser("senior.operator.demo");
    await adapter.approveRequest(req.id);
    await adapter.executeApprovedRequest(req.id);
    await expect(adapter.executeApprovedRequest(req.id)).rejects.toThrow();
  });
});

describe("user lifecycle", () => {
  it("suspends and reactivates a user", async () => {
    await adapter.signInWithSecurityKey("identity.admin.demo");
    const users = await adapter.listUsers();
    const target = users.find((u) => u.username === "viewer.demo");
    if (!target) throw new Error("seed missing");
    await adapter.suspendUser(target.id);
    expect((await adapter.listUsers()).find((u) => u.id === target.id)?.status).toBe(
      "suspended",
    );
    await adapter.reactivateUser(target.id);
    expect((await adapter.listUsers()).find((u) => u.id === target.id)?.status).toBe(
      "active",
    );
  });
});

describe("vendor access", () => {
  it("activates and revokes a window", async () => {
    await adapter.signInWithSecurityKey("security.admin.demo");
    const users = await adapter.listUsers();
    const vendor = users.find((u) => u.roles.includes("VENDOR"));
    if (!vendor) throw new Error("seed missing");
    const w = await adapter.activateVendorAccess({
      vendorUserId: vendor.id,
      workOrderRef: "WO-test",
      windFarmId: "north-ridge",
      turbineIds: ["NR-04"],
      startsAt: new Date().toISOString(),
      endsAt: new Date(Date.now() + 3600_000).toISOString(),
    });
    expect(w.status).toBe("active");
    const revoked = await adapter.revokeVendorAccess(w.id);
    expect(revoked.status).toBe("revoked");
  });

  it("expires active windows when the demo clock advances past their end", async () => {
    await adapter.signInWithSecurityKey("security.admin.demo");
    const users = await adapter.listUsers();
    const vendor = users.find((u) => u.roles.includes("VENDOR"));
    if (!vendor) throw new Error("seed missing");
    const w = await adapter.activateVendorAccess({
      vendorUserId: vendor.id,
      workOrderRef: "WO-test",
      windFarmId: "north-ridge",
      turbineIds: ["NR-04"],
      startsAt: new Date().toISOString(),
      endsAt: new Date(Date.now() + 60_000).toISOString(),
    });
    await adapter.demoAdvanceClock(60); // +1 hour
    const after = (await adapter.listVendorWindows()).find((x) => x.id === w.id);
    expect(after?.status).toBe("expired");
  });
});

describe("break-glass", () => {
  it("requires the acknowledgement flag", async () => {
    await expect(
      adapter.activateBreakGlass({
        emergencyReason: "x",
        incidentRef: "INC-1",
        acknowledgedNormalAuthUnavailable: false,
      }),
    ).rejects.toThrow();
  });

  it("creates an emergency-marked session", async () => {
    const session = await adapter.activateBreakGlass({
      emergencyReason: "comms failure",
      incidentRef: "INC-1",
      acknowledgedNormalAuthUnavailable: true,
    });
    expect(session.assurance).toBe("break_glass");
    await adapter.endBreakGlassSession();
    expect(await adapter.getCurrentSession()).toBeNull();
  });
});

describe("audit", () => {
  it("records an event for every meaningful action", async () => {
    const before = (await adapter.listAuditEvents()).length;
    await adapter.signInWithSecurityKey("operator.demo");
    const after = (await adapter.listAuditEvents()).length;
    expect(after).toBeGreaterThan(before);
  });
});
