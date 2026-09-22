# Step 240O.B.R14 â€” Controlled Enterprise Application Provisioning and Reconciliation

This batch adds the write-side synchronization engine but does not execute it during installation.

Security invariants:
- synchronization always reloads an approved immutable source/version and runs a fresh server-side preview;
- Microsoft application-role names/values are provenance only and never become Arty RBAC roles;
- the approved InitialRoleId is used only when the source creates a new target membership;
- pre-existing memberships and manual role changes are preserved;
- identities match only by the canonical Entra tenant/object key, never by email or UPN;
- newly provisioned identities use a reserved pending subject until a validated Entra token safely binds its app-specific `sub`;
- removal never deletes the canonical User or UserExternalIdentity;
- source-owned membership removal is explicit and ownership can transfer only to another current enabled source;
- durable runs provide idempotency, failure state, counters, audit correlation, and source health.

The new run and managed-principal tables require a separate control-plane migration in the validation step.
