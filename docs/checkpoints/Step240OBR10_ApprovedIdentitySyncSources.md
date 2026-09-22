# Step 240O.B.R10: approved identity synchronization sources

## Accepted entry baseline
R9 passed 95 targeted tests, 3126 API tests and 6 Application tests.
The solution total is 3132, not 3132 API tests.
Frontend remains 2044 tests across 417 files; no frontend source changes here.

## Delivered operation
The administrative source-configuration write path is implemented under:
`/api/admin/targets/{targetKind}/{targetId}/users/synchronization/sources`.

- GET the bounded source list.
- GET a source and its current immutable version.
- GET descending, cursor-paged source-version history.
- PUT an explicit source ID to approve a new source or append a revised version.
- POST `{sourceId}/disable` to append a disabled version without requiring Microsoft.

Both users.view and users.manage are required for this sensitive configuration.
The existing directory authority service verifies the active target, ProviderSelf
and provider-delegation context. Read-only directory users do not acquire source
management access.

Approval performs a fresh server-side R8 preview using an explicitly selected
identity provider, Enterprise Application, and immutable Artimation connection
version. The caller cannot supply an assignment snapshot as approval evidence.
The collector client ID is never substituted for the Enterprise Application ID.

Each source's target, identity-provider ID and Enterprise Application ID remain
stable. Updating them requires a separate explicitly approved source. The unique
target/provider/application constraint prevents competing copies of one source.
Connection rotation and initial-role changes create new versions with compare-and-
swap concurrency and explicit reasons. Clients supply a new idempotency GUID for
each logical operation; an identical retry returns its original receipt and the
current configuration without rerunning a preview or resurrecting an old version.

The initial Arty role must already be assigned to an active direct target member.
Its permissions must be canonical and must not exceed the caller's effective
target permissions or, for delegation, the actor's direct membership permissions.
It is a proposed initial role for subsequent controlled provisioning, not a role
assignment. Remote application-role names never grant an Arty role.

Before approval, the service rechecks caller authority, the identity authority,
the resolved connection and the role fingerprint after remote reads. Later user
synchronization must independently recheck these at execution time. Approval is
not a guarantee that a connection remains executable after this request.

## Persistence and audit
New control-plane tables:
- application_user_sync_sources
- application_user_sync_source_versions

No credentials, tokens, Graph user payloads, login subjects, user accounts or
membership copies are stored in these tables. They are configuration provenance
over the existing canonical identity and connection systems.

A composite alternate key on OrganizationIdentityProvider (OrganizationId, Id)
enables a database foreign key that cannot point across target organizations.
A second composite foreign key keeps versions on their source's target.
One preexisting preview test now creates a genuine foreign authority instead of
moving a persisted alternate-key principal; its 403 assertion is unchanged.

Version data is append-only through the service and its API. EF after-save
behavior rejects modifications to approved version properties. No deletion route
exists. These application safeguards do not claim to prevent an administrator
with direct SQL access from bypassing the application.

A single relational SaveChanges persists the current pointer, new immutable
version and canonical SecurityAuditEvent together. Actor, target, access path,
grant, reason and operation identity are retained. There is no shadow audit store.
A failed preview or stale/concurrent command does not write a success version.

The API describes configuration status only. Neither an approved source nor its
preview timestamp represents a synchronization run, successful provisioning,
successful login, inventory collection, or a last-success health measurement.

## Schema and validation
R10 applies source files only. R11 scaffolds the control-plane migration with EF,
checks its additive operation allowlist through a regression test, exports SQL,
verifies no remaining control-plane model drift, then runs backend regression.
It never runs database update or live Microsoft collection. Existing tenant
migrations and their snapshots must not be edited.

New cases: 54.
Targeted total: 149 (36 directory + 59 preview + 54 source configuration).
Expected API: 3180. Application: 6. Solution: 3186.
The migration test requires R11 scaffolding before test execution.

The tests use isolated in-memory databases and the real current-security-context
resolver. Schema operation/model checks are not a PostgreSQL migration rehearsal.
Live database application and live source approval remain explicit later gates.

## Batch B still open
Next: controlled user provisioning and reconciliation against this persisted
source and version, safe first-login subject linking, run health and history, and
the permission-aware configuration/Sync Users UI. Do not overwrite manual roles,
globally disable multi-organization users, or delete memberships from a preview
absence. Do not start Step 241 or stage/commit this unfinished correction batch.
