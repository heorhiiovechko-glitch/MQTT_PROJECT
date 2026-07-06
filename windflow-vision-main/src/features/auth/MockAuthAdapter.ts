// MockAuthAdapter — in-memory simulation of the AuthAdapter for the demo.
//
// PRODUCTION NOTE: every method here must be replaced by an authenticated call
// to a hardened backend. See docs/backend-integration-boundary.md. Nothing in
// this file represents real cryptography or real authorization.

import type { AuthAdapter } from "./AuthAdapter";
import {
  buildSeedApprovals,
  buildSeedAuditEvents,
  buildSeedUsers,
  buildSeedVendorWindows,
} from "./seedData";
import type {
  ApprovalRequest,
  AuditEvent,
  AuditSeverity,
  BreakGlassInput,
  CreateUserInput,
  DemoSession,
  DemoUser,
  PrivilegedActionRequestInput,
  RoleAssignmentInput,
  StepUpResult,
  VendorAccessInput,
  VendorAccessWindow,
} from "./types";

// Reads and writes resolve synchronously — only the visible-ceremony flows
// (sign-in / step-up / break-glass) keep a small delay so the security-key
// modal's "verifying" phase is perceptible.
const sleep = (_ms = 0) => Promise.resolve();
const ceremonyDelay = (ms = 450) =>
  new Promise<void>((r) => setTimeout(r, ms));

function isoIn(ms: number): string {
  return new Date(Date.now() + ms).toISOString();
}

function newId(prefix: string): string {
  return `${prefix}-${Math.random().toString(36).slice(2, 8)}`;
}

export class MockAuthAdapter implements AuthAdapter {
  private users: DemoUser[];
  private approvals: ApprovalRequest[];
  private vendorWindows: VendorAccessWindow[];
  private events: AuditEvent[];
  private sessions: DemoSession[] = [];
  private currentSessionId: string | null = null;

  constructor() {
    this.users = buildSeedUsers();
    this.approvals = buildSeedApprovals();
    this.vendorWindows = buildSeedVendorWindows();
    this.events = buildSeedAuditEvents();
  }

  // ----- Audit helper (internal) -----------------------------------------
  private record(
    actor: DemoUser | null,
    action: string,
    target: string,
    result: AuditEvent["result"],
    severity: AuditSeverity = "info",
    details: Record<string, string | number | boolean | null> = {},
  ): AuditEvent {
    const ev: AuditEvent = {
      id: newId("a"),
      timestamp: new Date().toISOString(),
      actorId: actor?.id ?? null,
      actorDisplay: actor?.displayName ?? "system",
      action,
      target,
      result,
      severity,
      sourceZone: "Demo client",
      correlationId: newId("cor"),
      details,
    };
    this.events = [ev, ...this.events];
    return ev;
  }

  // ----- Session ---------------------------------------------------------
  async getCurrentSession(): Promise<DemoSession | null> {
    await sleep(50);
    if (!this.currentSessionId) return null;
    return this.sessions.find((s) => s.id === this.currentSessionId) ?? null;
  }

  async signInWithSecurityKey(username: string): Promise<DemoSession> {
    await ceremonyDelay(500);
    const user = this.users.find(
      (u) => u.username === username.trim().toLowerCase(),
    );
    // Generic failure for unknown / disabled — never reveal which.
    if (!user || user.status === "suspended" || user.status === "break_glass_only") {
      this.record(null, "Authentication failed", "Session", "failure", "warning", {
        reason: "generic",
      });
      throw new Error("Authentication could not be completed.");
    }
    const session: DemoSession = {
      id: newId("s"),
      userId: user.id,
      createdAt: new Date().toISOString(),
      lastActivityAt: new Date().toISOString(),
      expiresAt: isoIn(8 * 60 * 60 * 1000),
      device: "Demo workstation",
      sourceZone: "Control room",
      authenticationMethod: "security_key",
      assurance: "hardware_key",
      stepUpExpiresAt: null,
    };
    this.sessions.push(session);
    this.currentSessionId = session.id;
    user.lastSignInAt = session.createdAt;
    this.record(user, "Authentication succeeded", "Session", "success", "info", {
      method: "security_key",
    });
    return session;
  }

  async signOut(): Promise<void> {
    await sleep(120);
    if (!this.currentSessionId) return;
    const session = this.sessions.find((s) => s.id === this.currentSessionId);
    const user = session ? this.users.find((u) => u.id === session.userId) : null;
    this.sessions = this.sessions.filter((s) => s.id !== this.currentSessionId);
    this.currentSessionId = null;
    this.record(user ?? null, "Session ended", "Session", "success");
  }

  async stepUpAuthentication(): Promise<StepUpResult> {
    await ceremonyDelay(450);
    const session = this.sessions.find((s) => s.id === this.currentSessionId);
    if (!session) {
      return { ok: false, expiresAt: new Date().toISOString() };
    }
    session.stepUpExpiresAt = isoIn(5 * 60 * 1000); // 5-minute step-up window
    const user = this.users.find((u) => u.id === session.userId) ?? null;
    this.record(user, "Step-up authentication completed", "Session", "success");
    return { ok: true, expiresAt: session.stepUpExpiresAt };
  }

  async demoSwitchUser(username: string): Promise<DemoSession> {
    await sleep(200);
    const user = this.users.find(
      (u) => u.username === username.trim().toLowerCase(),
    );
    if (!user) throw new Error("Demo user not found.");
    if (user.status === "break_glass_only") {
      throw new Error("Use the break-glass demonstration for emergency access.");
    }
    if (this.currentSessionId) {
      this.sessions = this.sessions.filter((s) => s.id !== this.currentSessionId);
    }
    const session: DemoSession = {
      id: newId("s"),
      userId: user.id,
      createdAt: new Date().toISOString(),
      lastActivityAt: new Date().toISOString(),
      expiresAt: isoIn(8 * 60 * 60 * 1000),
      device: "Demo workstation",
      sourceZone: "Control room",
      authenticationMethod: "security_key",
      assurance: "hardware_key",
      stepUpExpiresAt: null,
    };
    this.sessions.push(session);
    this.currentSessionId = session.id;
    this.record(user, "Demo role switched", `Active user → ${user.displayName}`, "success", "notice", {
      demo: true,
    });
    return session;
  }

  // ----- Users -----------------------------------------------------------
  async listUsers(): Promise<DemoUser[]> {
    await sleep(80);
    return [...this.users];
  }

  async createPendingUser(input: CreateUserInput): Promise<DemoUser> {
    await sleep(250);
    // Privileged roles must go through second-person approval in production.
    // The mock surfaces every newly-created user as `pending` regardless.
    const user: DemoUser = {
      id: newId("u"),
      username: input.username.toLowerCase(),
      displayName: input.displayName,
      roles: [input.initialRole],
      scope: input.scope,
      status: "pending",
      authenticatorCount: 0,
      lastSignInAt: null,
      createdAt: new Date().toISOString(),
    };
    this.users = [...this.users, user];
    const actor = this.currentUser();
    this.record(actor, "User created", user.displayName, "success", "notice", {
      username: user.username,
      enrollment: input.enrollmentMethod,
    });
    return user;
  }

  async suspendUser(userId: string): Promise<void> {
    await sleep(150);
    const user = this.users.find((u) => u.id === userId);
    if (!user) throw new Error("User not found.");
    user.status = "suspended";
    this.record(this.currentUser(), "Account suspended", user.displayName, "success", "warning");
  }

  async reactivateUser(userId: string): Promise<void> {
    await sleep(150);
    const user = this.users.find((u) => u.id === userId);
    if (!user) throw new Error("User not found.");
    user.status = "active";
    this.record(this.currentUser(), "Account reactivated", user.displayName, "success");
  }

  async assignRole(input: RoleAssignmentInput): Promise<void> {
    await sleep(150);
    const user = this.users.find((u) => u.id === input.userId);
    if (!user) throw new Error("User not found.");
    if (!user.roles.includes(input.role)) user.roles.push(input.role);
    this.record(this.currentUser(), "Role assignment requested", user.displayName, "success", "notice", {
      role: input.role,
      reason: input.reason,
    });
  }

  async revokeRole(input: RoleAssignmentInput): Promise<void> {
    await sleep(150);
    const user = this.users.find((u) => u.id === input.userId);
    if (!user) throw new Error("User not found.");
    user.roles = user.roles.filter((r) => r !== input.role);
    this.record(this.currentUser(), "Role revoked", user.displayName, "success", "notice", {
      role: input.role,
    });
  }

  // ----- Sessions --------------------------------------------------------
  async listSessions(): Promise<DemoSession[]> {
    await sleep(80);
    return [...this.sessions];
  }

  async revokeSession(sessionId: string): Promise<void> {
    await sleep(150);
    this.sessions = this.sessions.filter((s) => s.id !== sessionId);
    if (this.currentSessionId === sessionId) this.currentSessionId = null;
    this.record(this.currentUser(), "Session revoked", "Session", "success", "notice");
  }

  // ----- Approvals -------------------------------------------------------
  async listApprovalRequests(): Promise<ApprovalRequest[]> {
    await sleep(80);
    return [...this.approvals];
  }

  async requestPrivilegedAction(
    input: PrivilegedActionRequestInput,
  ): Promise<ApprovalRequest> {
    await sleep(200);
    const actor = this.currentUser();
    if (!actor) throw new Error("Not signed in.");
    const req: ApprovalRequest = {
      id: newId("req"),
      requesterId: actor.id,
      windFarmId: input.windFarmId,
      turbineId: input.turbineId,
      action: input.action,
      businessReason: input.businessReason,
      requestedAt: new Date().toISOString(),
      expiresAt: isoIn(4 * 60 * 60 * 1000),
      risk: input.risk,
      status: "pending",
      reviewerId: null,
      reviewedAt: null,
      rejectionReason: null,
      executedAt: null,
    };
    this.approvals = [req, ...this.approvals];
    this.record(actor, "High-impact action requested", `${input.windFarmId} / ${input.turbineId ?? "—"} — ${input.action}`, "success", "notice", {
      requestId: req.id,
      risk: req.risk,
    });
    return req;
  }

  async approveRequest(requestId: string): Promise<ApprovalRequest> {
    await sleep(200);
    const actor = this.currentUser();
    const req = this.approvals.find((r) => r.id === requestId);
    if (!actor || !req) throw new Error("Request not found.");
    if (req.requesterId === actor.id) {
      throw new Error("You cannot approve your own request.");
    }
    if (req.status !== "pending") {
      throw new Error(`Request is ${req.status}.`);
    }
    req.status = "approved";
    req.reviewerId = actor.id;
    req.reviewedAt = new Date().toISOString();
    this.record(actor, "High-impact action approved", `${req.windFarmId} / ${req.turbineId ?? "—"} — ${req.action}`, "success", "notice", {
      requestId: req.id,
    });
    return { ...req };
  }

  async rejectRequest(requestId: string, reason: string): Promise<ApprovalRequest> {
    await sleep(200);
    const actor = this.currentUser();
    const req = this.approvals.find((r) => r.id === requestId);
    if (!actor || !req) throw new Error("Request not found.");
    if (req.requesterId === actor.id) {
      throw new Error("You cannot reject your own request.");
    }
    if (req.status !== "pending") throw new Error(`Request is ${req.status}.`);
    req.status = "rejected";
    req.reviewerId = actor.id;
    req.reviewedAt = new Date().toISOString();
    req.rejectionReason = reason;
    this.record(actor, "High-impact action rejected", `${req.windFarmId} / ${req.turbineId ?? "—"} — ${req.action}`, "success", "warning", {
      requestId: req.id,
      reason,
    });
    return { ...req };
  }

  async executeApprovedRequest(requestId: string): Promise<ApprovalRequest> {
    await sleep(300);
    const actor = this.currentUser();
    const req = this.approvals.find((r) => r.id === requestId);
    if (!actor || !req) throw new Error("Request not found.");
    if (req.status !== "approved") throw new Error("Request is not approved.");
    req.status = "executed";
    req.executedAt = new Date().toISOString();
    this.record(actor, "High-impact action executed (simulated)", `${req.windFarmId} / ${req.turbineId ?? "—"} — ${req.action}`, "success", "notice", {
      requestId: req.id,
      simulated: true,
    });
    return { ...req };
  }

  // ----- Vendor ----------------------------------------------------------
  async listVendorWindows(): Promise<VendorAccessWindow[]> {
    await sleep(80);
    return [...this.vendorWindows];
  }

  async activateVendorAccess(input: VendorAccessInput): Promise<VendorAccessWindow> {
    await sleep(200);
    const actor = this.currentUser();
    const w: VendorAccessWindow = {
      id: newId("vw"),
      vendorUserId: input.vendorUserId,
      workOrderRef: input.workOrderRef,
      windFarmId: input.windFarmId,
      turbineIds: input.turbineIds,
      startsAt: input.startsAt,
      endsAt: input.endsAt,
      approvedBy: actor?.id ?? null,
      status: "active",
    };
    this.vendorWindows = [w, ...this.vendorWindows];
    this.record(actor, "Vendor access activated", input.workOrderRef, "success", "notice", {
      vendorUserId: input.vendorUserId,
    });
    return w;
  }

  async revokeVendorAccess(windowId: string): Promise<VendorAccessWindow> {
    await sleep(150);
    const w = this.vendorWindows.find((v) => v.id === windowId);
    if (!w) throw new Error("Window not found.");
    w.status = "revoked";
    this.record(this.currentUser(), "Vendor access revoked", w.workOrderRef, "success", "warning");
    return { ...w };
  }

  // ----- Break-glass -----------------------------------------------------
  async activateBreakGlass(input: BreakGlassInput): Promise<DemoSession> {
    await ceremonyDelay(500);
    if (!input.acknowledgedNormalAuthUnavailable) {
      throw new Error("Confirmation required.");
    }
    const emergencyUser = this.users.find(
      (u) => u.username === "emergency.operator.demo",
    );
    if (!emergencyUser) throw new Error("Break-glass user missing.");
    if (this.currentSessionId) {
      this.sessions = this.sessions.filter((s) => s.id !== this.currentSessionId);
    }
    const session: DemoSession = {
      id: newId("s"),
      userId: emergencyUser.id,
      createdAt: new Date().toISOString(),
      lastActivityAt: new Date().toISOString(),
      expiresAt: isoIn(30 * 60 * 1000), // short emergency window
      device: "Demo workstation",
      sourceZone: "Emergency console",
      authenticationMethod: "break_glass",
      assurance: "break_glass",
      stepUpExpiresAt: isoIn(5 * 60 * 1000),
    };
    this.sessions.push(session);
    this.currentSessionId = session.id;
    this.record(emergencyUser, "Break-glass activated", `Incident ${input.incidentRef}`, "success", "critical", {
      reason: input.emergencyReason,
      incidentRef: input.incidentRef,
    });
    return session;
  }

  async endBreakGlassSession(): Promise<void> {
    await sleep(200);
    const session = this.sessions.find((s) => s.id === this.currentSessionId);
    if (!session || session.authenticationMethod !== "break_glass") return;
    const user = this.users.find((u) => u.id === session.userId) ?? null;
    this.sessions = this.sessions.filter((s) => s.id !== session.id);
    this.currentSessionId = null;
    this.record(user, "Break-glass session ended", "Emergency credentials require rotation", "success", "critical");
  }

  // ----- Audit -----------------------------------------------------------
  async listAuditEvents(): Promise<AuditEvent[]> {
    await sleep(60);
    return [...this.events];
  }

  // ----- Demo clock ------------------------------------------------------
  async demoAdvanceClock(minutes: number): Promise<void> {
    await sleep(120);
    const advanceMs = minutes * 60 * 1000;
    const now = Date.now() + advanceMs;
    for (const w of this.vendorWindows) {
      if (w.status === "active" && new Date(w.endsAt).getTime() <= now) {
        w.status = "expired";
        // Revoke matching simulated sessions.
        this.sessions = this.sessions.filter((s) => s.userId !== w.vendorUserId);
        this.record(null, "Vendor access expired", w.workOrderRef, "success", "notice", {
          windowId: w.id,
          simulated: true,
        });
      }
      if (w.status === "scheduled" && new Date(w.startsAt).getTime() <= now) {
        w.status = "active";
      }
    }
  }

  // ----- Internal --------------------------------------------------------
  private currentUser(): DemoUser | null {
    const session = this.sessions.find((s) => s.id === this.currentSessionId);
    if (!session) return null;
    return this.users.find((u) => u.id === session.userId) ?? null;
  }
}

// Single shared instance for the demo. In production, the AuthAdapter is
// likely instantiated per-request or per-route loader.
export const mockAuthAdapter: AuthAdapter = new MockAuthAdapter();
