# Step 240O.B.R8: Enterprise Application assignment preview

## Scope delivered
The read side of application-principal synchronization is implemented as:
`POST /api/admin/targets/{targetKind}/{targetId}/users/synchronization/preview`.

Request: `identityProviderId`, `enterpriseApplicationId`, `connectionId`,
`connectionVersionId`. All are explicit GUIDs. The selected application is a
candidate for preview, not an approved persistent identity-sync source.
The collector client ID is never substituted for the Enterprise Application ID.

The operation reuses the current directory authorization, authenticated tenant
database resolver, immutable Artimation connection resolver, Graph transport,
token provider and approved permission/host checks.

It reads the application's app-role assignments, direct user members of assigned
groups, and bounded batches of the resulting user object IDs. It does not expand
nested groups or convert service principals to people.

## Security and interpretation
Both `users.view` and `users.manage` are required. Provider delegation cannot
supply either permission missing from the actor's own membership. Assessment
scopes and external grants cannot perform previews. Source tenant, issuer,
connection version and target must match. Caller authority is checked before and
after every remote page; the provider and executable connection are checked again
before results are disclosed.

The preview joins canonical identities by issuer, directory tenant and object ID
only when they already have a direct membership in the selected target. It never
matches email/UPN, invents a login `sub`, exposes another target's internal user
ID, changes roles, or reactivates users.

The current login resolver still expects a validated issuer/subject binding.
That has not been changed in this batch.

A completed preview means every requested page was read. It is not an atomic
Microsoft directory snapshot, approval to provision, proof of successful login,
or an inventory synchronization. Assignment-required=false is returned explicitly;
explicit assignments do not enumerate every user who might be able to sign in.

The operation has page/user/assignment/origin safety limits and a two-minute
request budget. Denied, invalid, repeated, escaped, incomplete or over-limit
sources fail without returning a partial success. Cancellation is propagated.
Structured completion logs include actor/target/source IDs and counts, not tokens,
secret references, login subjects or remote response bodies.

## Exact remaining Batch B work
The next controlled implementation must persist an approved identity-source
binding and role-mapping policy; implement audited, idempotent, concurrency-safe
provisioning/reconciliation; link the validated login identity without fabricated
subjects; expose synchronization health and last-success state; and connect the
permission-protected Sync Users UI to that persisted policy.

Do not apply preview JSON supplied by a client. Do not use a preview for absence
deprovisioning. Do not overwrite manually governed memberships or globally disable
a multi-organization user. Live acceptance still requires an assigned Enterprise
Application user appearing in Admin > Users through the actual synchronization.

## Validation status
Implementation only until R9 passes. New cases: 59.
Targeted run: existing 36 directory cases + 59 preview cases = 95.
Expected full API tests: 3126. Application tests: 6. Solution total: 3132.
Frontend baseline remains 2044 tests; no frontend files changed.
No migration, live API call, staging or commit is performed by the installer.

## Microsoft protocol references
- https://learn.microsoft.com/en-us/graph/api/serviceprincipal-list-approleassignedto?view=graph-rest-1.0
- https://learn.microsoft.com/en-us/graph/api/group-list-members?view=graph-rest-1.0
- https://learn.microsoft.com/en-us/entra/identity/enterprise-apps/what-is-access-management
- https://learn.microsoft.com/en-us/entra/identity-platform/id-token-claims-reference
