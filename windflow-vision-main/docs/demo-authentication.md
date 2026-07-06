# Demo Authentication

The login page accepts any of the demo usernames listed in
[`src/features/auth/seedData.ts`](../src/features/auth/seedData.ts) and runs a
simulated security-key ceremony. There are no passwords.

Demo usernames:

- `viewer.demo`
- `operator.demo`
- `senior.operator.demo`
- `engineer.demo`
- `identity.admin.demo`
- `security.admin.demo`
- `auditor.demo`
- `vendor.demo` (pending — sign-in blocked by design)
- `emergency.operator.demo` (break-glass only)

Unknown usernames produce a generic "Authentication could not be completed"
message — never username enumeration.

The "Demo" chip in the topbar lets a presenter switch between fictional users
without manually logging out. This control is clearly labelled and must not be
present in production.

The emergency-access link opens a separate break-glass workflow that requires
a reason, an incident reference, and an explicit confirmation that normal
authentication is unavailable.
