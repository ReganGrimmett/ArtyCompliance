# Step 240O.B.R31.R2 â€” Batch C/D Live-Acceptance Repairs

Status: Applied, unvalidated.

## Batch C corrections

- The Compliance Operations workspace navigation and contextual action row are no longer sticky.
- Only the Changes Requiring Review area retains persistent sticky behavior.
- The prior Batch C contract that positively asserted sticky workspace navigation is corrected.
- Manual source synchronization now surfaces safe server problem details instead of always replacing the actual failure with a generic ambiguity message.
- Optional Microsoft capability limitations are rendered as human-readable operational states.
- Raw provider capability codes remain available only in Technical Details.

## Batch D corrections

- The canonical Artimation `GetExecutableVersionAsync` current-active-version rule is preserved unchanged.
- Historical Artimation Connection versions remain immutable.
- Added an explicit operator-driven maintenance repair that can move the persisted Compliance Operations Entra source binding from an obsolete version of the same connection to that connection's current active published version.
- The repair verifies the current version is executable before changing settings.
- The repair uses `ComplianceOperationsSettingsTenantService.SaveSectionAsync`, preserving settings concurrency and audit behavior.
- No secret material is copied or rewritten.

## Current live environment finding

The test tenant Entra source is bound to an obsolete Artimation Connection version while the same connection has a newer current published version. The maintenance repair command is intended to correct that exact persisted binding after this implementation has been built and validated.

## Deferred within the B/C/D recovery

- Batch B routine Enterprise Application user synchronization worker is implemented in the next corrective substep.
- Intune, Defender, Azure, and SharePoint remain intentionally unconfigured until existing/current Artimation Connection availability is inspected after the core repair.
- No live Microsoft synchronization is executed in this implementation step.
- No database migration is required by this C/D repair.
