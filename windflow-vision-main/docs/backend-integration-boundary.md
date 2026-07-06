# Backend Integration Boundary

This document describes how the simulated authentication and access-management
demo in this project maps onto a production backend. **Every method on the
`AuthAdapter` interface is currently implemented by `MockAuthAdapter` and must
be replaced by a real API call before production use.**

The frontend never enforces a real security boundary. Hiding a UI control is a
UX hint, not a permission check. The backend authorizes every protected
operation independently.

## Adapter contract

The single integration point is [`src/features/auth/AuthAdapter.ts`](../src/features/auth/AuthAdapter.ts).
To wire up a real backend, implement `AuthAdapter` against the production API
and replace the export in [`src/features/auth/MockAuthAdapter.ts`](../src/features/auth/MockAuthAdapter.ts)
(or, preferably, register the implementation in a DI container at
`AuthProvider` mount time).

## Method-by-method

| Mock method | Production behaviour |
|---|---|
| `getCurrentSession()` | `GET /api/session` returning the server's view of the current session. The client never trusts cached state. |
| `signInWithSecurityKey(username)` | Real WebAuthn ceremony: `POST /api/auth/webauthn/options`, `navigator.credentials.get(...)`, `POST /api/auth/webauthn/verify`. Server issues a session cookie (HttpOnly, Secure, SameSite=Strict). No token in localStorage. |
| `signOut()` | `POST /api/session/revoke`. Server invalidates the session and clears cookies. |
| `stepUpAuthentication()` | Second WebAuthn assertion with `userVerification: "required"`. Server marks the session as step-up-active for a short window. |
| `demoSwitchUser(username)` | **Must be removed in production.** No production endpoint should allow direct identity switching without re-authentication. |
| `listUsers()` / `createPendingUser()` / `suspendUser()` / `reactivateUser()` | Standard IAM endpoints, scoped by the caller's roles. Privileged-role assignment must trigger a second-person approval workflow on the backend. |
| `assignRole()` / `revokeRole()` | Server-side authorization: identity admin cannot grant privileged roles to themselves. |
| `listSessions()` / `revokeSession()` | Server-managed session store; revocation is immediate. |
| `listApprovalRequests()` / `requestPrivilegedAction()` | Persisted to durable storage; idempotency keys prevent duplicate creation. |
| `approveRequest()` / `rejectRequest()` | Server enforces separation of duties: requester ≠ approver. UI check is advisory only. |
| `executeApprovedRequest()` | Server checks status, expiry, and approver identity again before issuing the SCADA command. Single-execution enforced server-side. |
| `activateVendorAccess()` / `revokeVendorAccess()` | Server time-bounds the access and revokes the vendor's session automatically on expiry. |
| `activateBreakGlass()` | Hardware-backed authenticator + simultaneous high-priority alert to security oncall + mandatory post-event review. |
| `listAuditEvents()` | **Audit events must be written by the backend, not the client.** The mock writes events from the UI for demo purposes; in production the UI only reads. |

## Data that is currently fictional

All seed data in [`src/features/auth/seedData.ts`](../src/features/auth/seedData.ts)
is fictional. Wind farms, turbines, user names, approval requests and audit
events have no real-world referent.

## Frontend authorization

`canPerform(...)` in [`src/features/auth/policies.ts`](../src/features/auth/policies.ts)
is duplicated for UX (showing/hiding controls, rendering Access-Denied states).
The production backend re-evaluates every decision and is the only authority.

## Authentication state storage

- The mock keeps the session in memory only.
- A non-sensitive demo identifier may be placed in `sessionStorage` (not
  localStorage) for demo convenience. **No tokens, secrets, or authenticator
  responses are stored.**
- In production, the session is held server-side and identified by an
  HttpOnly Secure SameSite=Strict cookie. The client never touches the
  authenticator response after the WebAuthn API returns it.

## Demo controls that must be removed in production

- `<DemoControls>` — role switcher chip in the topbar.
- `MockAuthAdapter.demoSwitchUser`.
- Any "advance demo clock" controls added in later phases.
- The "demonstration environment" banner becomes a "staging" banner or is
  removed entirely.

## Pages that can remain as production UI

- Login page (replace simulated ceremony with real WebAuthn).
- Audit Trail (switch to read-only API; remove client-side `record(...)`).
- Access-Denied component.
- All operational pages (Overview, Turbines, etc.) once the SCADA data feed
  is real.
