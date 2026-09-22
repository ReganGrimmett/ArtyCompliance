# Step 240O.B.R5 - Batch B application user directory

## Scope and status

Implementation prepared for feature/tenant-foundation after the R4 inspection at
abd5c3761ee45c0ae5b23f5f020192e19caddc9e. This document is not a test-pass record.

Batch A acceptance remains 2009 frontend tests in 414 files and eight browser
interactions. React act warnings remain recorded for Batch K.

R5 implements the application user directory portion of Batch B. Batch B is NOT
complete until its remaining identity synchronization and access-management
requirements are implemented and validated.

## Confirmed existing architecture

- Control-plane User, UserExternalIdentity, OrganizationMembership, ArtyRole,
  RolePermission, OrganizationIdentityProvider and ThirdPartyAccessGrant remain
  the source of application identity and authorization.
- Each existing OrganizationMembership has one RoleId. Additional grant paths
  remain separate assignments. The directory does not invent inherited roles,
  multiple direct role assignments or permission overrides.
- EntraPrincipalResolver and ExternalIdentityResolver resolve existing
  issuer/subject identities; the inspected implementations do not provision users.
- The established users.view and users.manage permission keys are distinct
  from Compliance Operations inventory permissions.
- The shared API client owns the active security token. New reads verify their
  issued scope and token both at dispatch and when accepting a response.

## Implemented routes and canonical reuse

| Area | Route or implementation | Persistence and permission |
| --- | --- | --- |
| Admin Users | /admin/users | users.view; no inventory queries |
| User detail | /admin/users/:userId | Same target-scoped canonical app User |
| Directory API | GET /api/admin/targets/{targetKind}/{targetId}/users | Existing memberships and grants; users.view |
| Detail API | GET /api/admin/targets/{targetKind}/{targetId}/users/{userId} | Existing role definitions and authority-linked identities |
| Typed choices | GET .../users/selectors/{User or Role} | Active direct members or roles assigned in this target |
| Sidebar | ApplicationUserAdministrationNavigation | One Admin > Users entry; existing central Settings action retained |

ProviderSelf requires the provider's own authorized direct membership and
provider.operations.view. Delegated Organization reads require the valid existing
grant, valid relationship, no assessment-only scope, users.view on the selected
grant, and users.view on the actor's own membership. External-grant callers cannot
administer application users.

All queries are bounded and target scoped. Search, role/status filtering, sorting
and pagination execute on the server. Detail responses expose per-access-path
role permission grants, not a union that could imply additional authorization.
Existing resource-specific authorization remains authoritative.

Directory read timestamps and identity-link timestamps are labelled as such.
No last-sign-in or last-synchronization timestamp is fabricated. Role definitions
are current definitions, not immutable historical name snapshots.

No source synchronization, identity creation, role mutation, new permission,
migration, tenant database write or provider API request is added in this feature.

## Tests added

- 36 backend cases using the real HttpCurrentSecurityContext with an isolated
  EF in-memory fixture: target denial, provider self, valid/revoked delegation,
  actor permission ceilings, external/assessment denial, typed selectors,
  bounded query behavior, readable role grants and read-only persistence.
- 35 frontend model, API and wiring cases, including issued-scope/token changes,
  response identity validation and request-interceptor token replacement.
- Eight browser interactions: four behaviors in each theme.
- Existing Batch A browser suite must also remain eight passed.

Expected post-feature totals: API 3073; frontend 2044 in 417 files.
These are expected totals, not observed results. In-memory tests do not establish
PostgreSQL execution, and browser transport fixtures are not live API acceptance.

## Remaining Batch B work

1. Configure the exact authorized Enterprise Application service principal and
   credential/connection authority through existing secure runtime primitives.
2. Synchronize direct and supported group-derived assignments with paging,
   concurrency, retry, cancellation, durable run health and complete-snapshot
   handling. Never treat partial collection as authoritative deletion.
3. Map directory tenant/object identity to canonical Arty identity without
   deriving token subjects or matching users by email. Preserve existing login
   behavior until the corrected resolution path and its negative tests pass.
4. Separate discovery visibility from application access grants. Use explicit
   approved role mappings and preserve human decisions, audit and target ownership.
5. Add truthful synchronization and successful Arty sign-in metadata, protected
   Sync Users actions, role-management integration and audit history.
6. Reuse the typed principal directory where consumer authority agrees; do not
   substitute active members for consumers supporting distinct delegated or
   external grant semantics.
7. Perform relational/API/live identity acceptance before closing Batch B.

The targeted synchronization-boundary report exported with R5 captures contracts
omitted by R4. It is not another architecture discovery or a test result.

Do not stage, commit or start Step 241 from this checkpoint.
