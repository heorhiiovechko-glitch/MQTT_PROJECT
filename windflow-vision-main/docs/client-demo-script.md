# Client Demo Script (8–12 minutes)

Phase 3 status: full demo flow available — login, role switching, raise &
approve high-impact actions with step-up, user management with privileged-role
guardrails, role matrix viewer, vendor access with simulated clock, session
revocation, break-glass, audit trail, notification bell + toasts.

## 1. Sign in as an operator (1 min)

- Open the app; the SCADA Access Portal login page renders.
- Enter `operator.demo`. Click "Sign in with security key".
- Walk through the simulated ceremony modal.
- Land on the Overview. Point out: "Demonstration environment" banner,
  user identity, role, "Hardware key verified" assurance chip.

## 2. Role-scoped navigation (30s)

- Users, Sessions, Vendor Access and Audit Trail entries are missing.
- Open Turbines to show the SCADA data the auth layer wraps.

## 3. Raise a high-impact request (1.5 min)

- Open **Approvals** → **Request action**.
- North Ridge / NR-04, action "Restart NR-04 after comms loss", risk high.
- Submit. A toast appears and the request lands in the pending queue.
- Notice the self-approval block on the new request.

## 4. Approve with step-up (1.5 min)

- Demo chip → `senior.operator.demo`.
- Open Approvals → **Approve** on the pending request → step-up modal.
- Status flips to "approved".
- **Execute (simulated)** → another step-up → status "executed" with the
  "no command sent to real equipment" notice.
- Notifications bell shows the trail of events.

## 5. Roles & Permissions matrix (45s)

- Open **Roles**. Show the permission matrix grouped by domain.
- Highlight the reminder that the production backend re-evaluates every
  decision.

## 6. User Management (2 min)

- Demo chip → `identity.admin.demo`.
- Open **Users**.
- Walk through the five-step "Create user" stepper (Identity → Role → Scope
  → Enrollment → Review).
- On the role step, pick a privileged role (e.g. Security Administrator) to
  surface the "pending approval" warning.
- Confirm with step-up → toast confirms creation.
- Suspend an active user → step-up → status flips.

## 7. Vendor access + demo clock (2 min)

- Demo chip → `security.admin.demo`.
- Open **Vendor Access**. Show the pre-seeded active and pending windows.
- Create a new window for Casey Miller / NR-04 with a short duration.
- Submit → step-up → status "active".
- Click **Advance demo clock +8h** — window flips to "expired", vendor
  session invalidated, audit event recorded.

## 8. Active sessions (45s)

- Open **Sessions**. Inspect the masked session list.
- **Revoke** a session → step-up.

## 9. Audit trail (45s)

- Open **Audit Trail**. Show the chain of events: request → approve →
  execute → user create → vendor activate → vendor expire.
- **Export JSON** — file is labelled as demo data.

## 10. Break-glass (1.5 min)

- Sign out.
- Click **Emergency access** on the login page.
- Reason + incident ref + acknowledgement + ceremony.
- Persistent break-glass warning banner; high-priority audit events.
- **End emergency session** returns to login.

## 11. Backend boundary (45s)

- Open `docs/backend-integration-boundary.md`.
- Highlight that every adapter method maps to a real backend call.
