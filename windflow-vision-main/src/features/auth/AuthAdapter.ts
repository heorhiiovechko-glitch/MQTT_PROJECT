// AuthAdapter is the integration boundary between the UI and the
// authentication/access system. The current implementation is
// MockAuthAdapter; the production app will substitute a real backend client
// that calls a secured server. UI components must never bypass this adapter.

import type {
  ApprovalRequest,
  AuditEvent,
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

export interface AuthAdapter {
  getCurrentSession(): Promise<DemoSession | null>;
  signInWithSecurityKey(username: string): Promise<DemoSession>;
  signOut(): Promise<void>;
  stepUpAuthentication(): Promise<StepUpResult>;

  // Demo-only — would be hidden in production.
  demoSwitchUser(username: string): Promise<DemoSession>;

  listUsers(): Promise<DemoUser[]>;
  createPendingUser(input: CreateUserInput): Promise<DemoUser>;
  suspendUser(userId: string): Promise<void>;
  reactivateUser(userId: string): Promise<void>;
  assignRole(input: RoleAssignmentInput): Promise<void>;
  revokeRole(input: RoleAssignmentInput): Promise<void>;

  listSessions(): Promise<DemoSession[]>;
  revokeSession(sessionId: string): Promise<void>;

  listApprovalRequests(): Promise<ApprovalRequest[]>;
  requestPrivilegedAction(
    input: PrivilegedActionRequestInput,
  ): Promise<ApprovalRequest>;
  approveRequest(requestId: string): Promise<ApprovalRequest>;
  rejectRequest(requestId: string, reason: string): Promise<ApprovalRequest>;
  executeApprovedRequest(requestId: string): Promise<ApprovalRequest>;

  listVendorWindows(): Promise<VendorAccessWindow[]>;
  activateVendorAccess(input: VendorAccessInput): Promise<VendorAccessWindow>;
  revokeVendorAccess(windowId: string): Promise<VendorAccessWindow>;

  activateBreakGlass(input: BreakGlassInput): Promise<DemoSession>;
  endBreakGlassSession(): Promise<void>;

  listAuditEvents(): Promise<AuditEvent[]>;

  // Demo-only: advance the simulated clock to demonstrate vendor expiry. Must
  // not exist in production.
  demoAdvanceClock(minutes: number): Promise<void>;
}
