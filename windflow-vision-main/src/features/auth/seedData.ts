// Seed data for the simulated authentication demo. Fictional users, fictional
// assets, fictional audit events. None of this represents real people or real
// equipment.

import type {
  ApprovalRequest,
  AuditEvent,
  DemoUser,
  VendorAccessWindow,
} from "./types";

export type DemoWindFarm = {
  id: string;
  name: string;
  turbineIds: string[];
};

export const DEMO_WIND_FARMS: DemoWindFarm[] = [
  {
    id: "north-ridge",
    name: "North Ridge Wind Farm",
    turbineIds: ["NR-01", "NR-02", "NR-03", "NR-04", "NR-05"],
  },
  {
    id: "coastal-valley",
    name: "Coastal Valley Wind Farm",
    turbineIds: ["CV-01", "CV-02", "CV-03", "CV-04"],
  },
  {
    id: "highland-point",
    name: "Highland Point Wind Farm",
    turbineIds: ["HP-01", "HP-02", "HP-03"],
  },
];

export function buildSeedUsers(): DemoUser[] {
  return [
    {
      id: "u-viewer",
      username: "viewer.demo",
      displayName: "Alex Morgan",
      roles: ["VIEWER"],
      scope: { windFarmIds: ["north-ridge"] },
      status: "active",
      authenticatorCount: 1,
      lastSignInAt: "2026-06-18T16:42:00Z",
      createdAt: "2026-01-05T09:00:00Z",
    },
    {
      id: "u-operator",
      username: "operator.demo",
      displayName: "Maya Chen",
      roles: ["OPERATOR"],
      scope: { windFarmIds: ["north-ridge"] },
      status: "active",
      authenticatorCount: 2,
      lastSignInAt: "2026-06-19T05:11:00Z",
      createdAt: "2026-01-12T09:00:00Z",
    },
    {
      id: "u-senior-op",
      username: "senior.operator.demo",
      displayName: "Daniel Weber",
      roles: ["SENIOR_OPERATOR"],
      scope: { windFarmIds: null },
      status: "active",
      authenticatorCount: 2,
      lastSignInAt: "2026-06-18T22:08:00Z",
      createdAt: "2025-11-02T09:00:00Z",
    },
    {
      id: "u-engineer",
      username: "engineer.demo",
      displayName: "Sofia Martinez",
      roles: ["ENGINEER"],
      scope: { windFarmIds: ["north-ridge", "coastal-valley"] },
      status: "active",
      authenticatorCount: 2,
      lastSignInAt: "2026-06-19T07:01:00Z",
      createdAt: "2025-10-14T09:00:00Z",
    },
    {
      id: "u-id-admin",
      username: "identity.admin.demo",
      displayName: "Jordan Kim",
      roles: ["IDENTITY_ADMIN"],
      scope: { windFarmIds: null },
      status: "active",
      authenticatorCount: 2,
      lastSignInAt: "2026-06-18T11:30:00Z",
      createdAt: "2025-08-22T09:00:00Z",
    },
    {
      id: "u-sec-admin",
      username: "security.admin.demo",
      displayName: "Taylor Singh",
      roles: ["SECURITY_ADMIN"],
      scope: { windFarmIds: null },
      status: "active",
      authenticatorCount: 2,
      lastSignInAt: "2026-06-19T06:25:00Z",
      createdAt: "2025-08-22T09:00:00Z",
    },
    {
      id: "u-auditor",
      username: "auditor.demo",
      displayName: "Robin Davis",
      roles: ["AUDITOR"],
      scope: { windFarmIds: null },
      status: "active",
      authenticatorCount: 1,
      lastSignInAt: "2026-06-17T14:00:00Z",
      createdAt: "2026-02-01T09:00:00Z",
    },
    {
      id: "u-vendor",
      username: "vendor.demo",
      displayName: "Casey Miller",
      roles: ["VENDOR"],
      scope: { windFarmIds: ["north-ridge"], turbineIds: ["NR-04", "NR-05"] },
      status: "pending",
      authenticatorCount: 1,
      lastSignInAt: null,
      createdAt: "2026-06-10T09:00:00Z",
    },
    {
      id: "u-emergency",
      username: "emergency.operator.demo",
      displayName: "Emergency Operator",
      roles: ["EMERGENCY_OPERATOR"],
      scope: { windFarmIds: null },
      status: "break_glass_only",
      authenticatorCount: 1,
      lastSignInAt: null,
      createdAt: "2025-08-22T09:00:00Z",
    },
  ];
}

export function buildSeedApprovals(): ApprovalRequest[] {
  return [
    {
      id: "req-001",
      requesterId: "u-operator",
      windFarmId: "north-ridge",
      turbineId: "NR-04",
      action: "Request turbine restart",
      businessReason:
        "Communication unavailable since 06:12 UTC. Restart required to re-establish telemetry.",
      requestedAt: "2026-06-19T07:48:00Z",
      expiresAt: "2026-06-19T11:48:00Z",
      risk: "high",
      status: "pending",
      reviewerId: null,
      reviewedAt: null,
      rejectionReason: null,
      executedAt: null,
    },
    {
      id: "req-002",
      requesterId: "u-engineer",
      windFarmId: "coastal-valley",
      turbineId: "CV-02",
      action: "Set point change — yaw bias +1.5°",
      businessReason: "Wake-loss correction following morning ramp-up.",
      requestedAt: "2026-06-19T06:30:00Z",
      expiresAt: "2026-06-19T10:30:00Z",
      risk: "medium",
      status: "approved",
      reviewerId: "u-senior-op",
      reviewedAt: "2026-06-19T06:42:00Z",
      rejectionReason: null,
      executedAt: null,
    },
  ];
}

export function buildSeedVendorWindows(): VendorAccessWindow[] {
  const now = Date.now();
  return [
    {
      id: "vw-001",
      vendorUserId: "u-vendor",
      workOrderRef: "WO-2026-3142",
      windFarmId: "north-ridge",
      turbineIds: ["NR-04", "NR-05"],
      startsAt: new Date(now - 60 * 60 * 1000).toISOString(),
      endsAt: new Date(now + 4 * 60 * 60 * 1000).toISOString(),
      approvedBy: "u-sec-admin",
      status: "active",
    },
    {
      id: "vw-002",
      vendorUserId: "u-vendor",
      workOrderRef: "WO-2026-3201",
      windFarmId: "coastal-valley",
      turbineIds: ["CV-02"],
      startsAt: "2026-06-20T09:00:00Z",
      endsAt: "2026-06-20T15:00:00Z",
      approvedBy: null,
      status: "pending_approval",
    },
  ];
}

export function buildSeedAuditEvents(): AuditEvent[] {
  return [
    {
      id: "a-001",
      timestamp: "2026-06-19T07:48:00Z",
      actorId: "u-operator",
      actorDisplay: "Maya Chen",
      action: "High-impact action requested",
      target: "north-ridge / NR-04 — Restart",
      result: "success",
      severity: "notice",
      sourceZone: "Control room",
      correlationId: "cor-7af1",
      details: { requestId: "req-001", risk: "high" },
    },
    {
      id: "a-002",
      timestamp: "2026-06-19T07:01:00Z",
      actorId: "u-engineer",
      actorDisplay: "Sofia Martinez",
      action: "Authentication succeeded",
      target: "Session",
      result: "success",
      severity: "info",
      sourceZone: "Engineering office",
      correlationId: "cor-2a98",
      details: { method: "security_key" },
    },
    {
      id: "a-003",
      timestamp: "2026-06-19T06:42:00Z",
      actorId: "u-senior-op",
      actorDisplay: "Daniel Weber",
      action: "High-impact action approved",
      target: "coastal-valley / CV-02 — Yaw bias +1.5°",
      result: "success",
      severity: "notice",
      sourceZone: "Control room",
      correlationId: "cor-c0de",
      details: { requestId: "req-002" },
    },
    {
      id: "a-004",
      timestamp: "2026-06-18T22:08:00Z",
      actorId: "u-senior-op",
      actorDisplay: "Daniel Weber",
      action: "Step-up authentication completed",
      target: "Session",
      result: "success",
      severity: "info",
      sourceZone: "Control room",
      correlationId: "cor-9912",
      details: {},
    },
    {
      id: "a-005",
      timestamp: "2026-06-18T18:30:00Z",
      actorId: null,
      actorDisplay: "unknown",
      action: "Authentication failed",
      target: "Session",
      result: "failure",
      severity: "warning",
      sourceZone: "External",
      correlationId: "cor-d31b",
      details: { reason: "unknown_user" },
    },
  ];
}
