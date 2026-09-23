# Step 240O.B.R31.R3 â€” Batch B Routine Enterprise Application User Synchronization

Status: Applied, unvalidated.

## Purpose

Close the Batch B acceptance gap where users assigned to the approved Arty Enterprise Application did not automatically reconcile into Admin > Users.

## Implementation

- Preserves the existing permission-protected manual `Sync Users` operation.
- Adds a server-owned `SynchronizeScheduledAsync` path to the existing canonical Application User reconciliation service.
- The scheduled path does not call `ICurrentSecurityContext`, does not impersonate a signed-in administrator, and does not depend on an external/delegated access grant.
- The immutable approved source version remains the authority for:
  - target organization
  - identity provider
  - Enterprise Application
  - Microsoft connection/version/fingerprint
  - initial Arty role and role-permission fingerprint.
- The source-version approver ID is retained on the durable run only as approval provenance because the existing schema requires `RequestedByUserId`.
- Scheduled security audit events use `UserId = null`, `AccessPath = System`, and `Designation = ScheduledEnterpriseApplicationSync`.
- Adds a bounded background worker. Default cadence is 5 minutes and configuration is restricted to 1â€“1440 minutes.
- Adds deterministic per-source/per-version/per-time-bucket idempotency so multiple application instances converge on the same operation identity.
- Adds an explicit `--run-application-user-sync-sweep` maintenance command for controlled live acceptance.
- Existing unique running-source and idempotency persistence constraints remain authoritative.
- No schema change and no migration are required.

## Deferred

- No build or tests are run in this implementation step.
- No Graph request or database synchronization sweep is executed in this implementation step.
- Live acceptance occurs only after R31.R4 build/test validation.
- Batch E remains paused.
