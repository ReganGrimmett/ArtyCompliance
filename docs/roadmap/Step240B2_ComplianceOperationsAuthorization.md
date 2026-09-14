# Step 240B.2: Compliance Operations authorization foundation

Base: `5d370db132747e48648e0a33f0a147afd03b3e39` on `feature/tenant-foundation`.

This is an authorization and target-context foundation, not completion of the inventory,
connector, review, or GUI buildout. Existing role and permission tables, current security
context, permission middleware, denial auditing, and data authority resolution are reused.

## Ownership and access

`Organization` and `ProviderSelf` are distinct logical target kinds. Both use the existing
Organization identity of their owner to resolve that owner's dedicated authoritative
data instance. No provider-as-customer record, cross-tenant copy, or provider credential
sharing is created. ProviderSelf is direct self membership only and requires its own
explicit permission plus the existing Provider Operations view capability. No active
customer relationship is required just to operate on the provider's own data.

Provider portfolio access is restricted to the direct ProviderSelf path; a customer grant
cannot be used as portfolio authority. Provider Delegation only addresses an Organization target. The active grant, actor
membership, source/target relationship, effective dates, role permissions, and context
shape are rechecked. Provider permissions are not unioned with customer grant permissions.
External and Assessment-scoped contexts cannot enter this organization-wide endpoint.

The existing Organization entity has no provider/customer type field. This batch does not
infer one from a display name or the presence of customers. ProviderSelf is an explicitly
authorized logical mode. Subsequent persistence must retain TargetKind plus owner identity
and must not alias one kind to another in saved views, tracking sequences, or snapshots.

`AuthorizedComplianceOperationsTarget` is request-local. Future read and mutation handlers
must resolve it again, then enforce record ownership, OOS/assessor visibility, immutable
history, concurrency, and canonical downstream permissions. It is not a transferable lease.
The public access DTO exposes no server, database, secret reference, or storage binding.

## Granular permissions

97 independently assignable canonical keys cover workspace entry and portfolio, every
inventory, each settings section, changes, certification, exports, source diagnostics,
audit, private/shared views, and manual import. Existing Task/Finding/POA&M permissions
remain canonical. A view grant never grants edit, decision, export, or administration.

`ComplianceOperationsPermissionCatalog` supplies labels and explicit prerequisite metadata.
It does not store or assign grants. Services use `RequireAsync` and per-record
`RequireSubjectAsync`; mixed-subject bulk operations must check every affected record.
Change review and periodic certification have distinct per-subject rights.

## Deployment and default assignments

The data-only control-plane migration adds individual keys and individual role-permission
rows for the established Owner and Admin role identities. There is no runtime role-name
bypass or wildcard. Assessor, Reviewer, and Standard User existing roles are not broadened.

Three new unassigned presets are seeded into the same canonical role store:
- Compliance Operations Viewer: basic permitted inventories/reviews, no decision or export.
- Compliance Operations Reviewer: review/certification rights and existing task follow-up rights.
- Compliance Inventory Steward: inventory governance/export plus existing Finding rights needed
  for unauthorized software decisions, not review/attestation/settings administration.

No memberships or ThirdPartyAccessGrants are created or reassigned. Individual permission
rows remain configurable. Applying this migration is a separate reviewed validation/deployment
step. It adds no tables and changes no tenant schema. Its designer metadata is copied from
the captured latest control-plane migration, without editing historical migrations or snapshots.
Rollback removes only its own grant IDs and retains custom references and assigned roles.

## Integration gate

The mapped access endpoint is:
`GET /api/compliance-operations/targets/{targetKind}/{targetId}/access`.

It is guarded by the canonical permission middleware and uses no-store responses. Frontend
helpers bind returned permissions to the issuing session, target, actor, access path, grant
and designation, then intersect prerequisites with the live permission collection.
This batch does not change the sidebar or expose inventory projections prematurely.

API tests added: 62. Frontend tests added: 42 in two files.
Existing baselines: API 2086, Application 6, Control Map 316, Assessments 655, browsers 185.
Expected full API total after compiling: 2148. The browser total remains 185.

Next: Step 240B.2.V validation, including migration metadata/SQL review and applicable
migration testing, then Step 240B.3 target-owned operational persistence and numbering.
