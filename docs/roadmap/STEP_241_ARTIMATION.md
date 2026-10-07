# Step 241 — Artimation Remaining Authoritative Roadmap

## Purpose

Continue the existing ARTY Artimation architecture.

Do not restart Artimation.

Do not replace the Step 176 architecture.

The current implementation has completed Step 241A through Step 241D and substantial Step 241E implementation.

The agent must first reconcile the repository against all remaining Step 241E requirements, then proceed sequentially through Step 241M.

## Global Artimation invariants

One Artimation execution equals one immutable Target Organization.

Actor Organization and Target Organization remain distinct.

All authorization, connection resolution, evidence materialization, runner execution, storage, and audit must preserve target isolation.

Never trust frontend-selected organization state as backend authority.

Fail closed on target mismatch.

Preserve immutable published Recipe and Script versions.

Preserve exact historical evidence/version references.

Never expose a generic remote shell.

## Reconciled Step 241 completion plan — 7 October 2026

This plan reconciles the authoritative roadmap, validated commits through a227354, the current source and tests, the Artifact Automation GUI contract, the Step 241M release report, and the preserved uncommitted Assessment-collection batch. It supersedes older “next objective” text when that text has already been completed by a later validated checkpoint.

### Completion state to retain

- Steps 241A through 241D are complete.
- Step 241E governed Script collection and Step 241F Web Runner capability infrastructure are implemented. Their authentic deployed collection scenarios remain part of the final Step 241M gate.
- Steps 241G, 241H and 241I are complete at their affected-surface gates.
- Step 241J, Step 241K and Step 241L have substantial server-backed production GUI implementation and multiple real-browser checkpoints, but remain open until the final Artifact-first mockup comparison and populated operational acceptance are reconciled.
- Step 241M remains in progress. Local PostgreSQL/model, dependency, evidence policy, runner fleet, recovery and one real official evidence path have passed. Production deployment and the final consolidated release gate have not passed.
- Assessment scope already uses the tenant-owned Artifact Settings catalogs for Service Agreements, Technologies and Device Types through multi-select Assessment Settings. The validated scope and applicability batch must not be reopened without evidence of a regression.
- Test Run output remains isolated preview/download content. It must never become organization or Assessment evidence. Official collection alone may create an immutable Artifact Evidence Version and Assessment association.
- The administrator evidence-hold policy is implemented: enabled waits for authenticated malware clearance; disabled makes the exact collected version available immediately while retaining nongating scan history and later malicious rejection.
- Web Runner networking follows the user-approved unrestricted profile. Final validation must verify that identity, Target, immutable Recipe/Connection, download integrity, session isolation and evidence provenance controls remain effective without reintroducing destination allow-list restrictions.

### Ordered remaining implementation batches

1. **Assessment-targeted official collection and evidence workspace**
   - Finish the preserved working-tree batch.
   - Resolve matching active Assessments on the server from authoritative Artifact applicability and current Actor/Target authority.
   - Automatically select one exact match, require an explicit plain-language choice when several match, and retain organization evidence only when no Assessment matches or the caller lacks Assessment scope.
   - Revalidate the chosen Assessment during admission and include it in the immutable idempotency scope.
   - In Assessment Artifacts / Evidence, list every applicable Artifact, including uncollected items, with exact Assessment-specific collected/missing state.
   - Show the exact evidence version, storage availability and collection time. Provide authorized View, Open in new tab and Download actions. Never substitute the organization current version for the Assessment’s evidence.
   - Refresh the table after watched collection settlement while preserving stale-organization protection.
   - Validate only the changed API, PostgreSQL query/materialization path, portal client/components, authorization negatives and production build. No interactive Microsoft authentication is required for this batch.

2. **Step 241J/K/L Artifact-first GUI closure**
   - Reconcile every GUI-contract row against the current running portal and current source, replacing the stale 5 October classifications with current evidence.
   - Match the six approved Artifact Automation states for setup, details, builder, validation/schedule, review/activate and active operation. Repair material differences in hierarchy, panels, controls, density, typography and responsive behavior.
   - Keep the Artifact Automation tab as the sole primary Artifact designer. Global Compliance Operations Artimation remains oversight and deep-links back to the originating Artifact.
   - Confirm visible, permission-aware access to Overview, Automations, Recipes, Script Library, Visual Recorder, semantic drag/drop Designer, Advanced Editor, Step Inspector, reference images, autosave/recovery, all scoped test actions, Validate, Publish, Connections, Schedules, Runs, live Run Detail, Audit Log, Runners and Settings.
   - Keep normal authoring human-readable. Do not expose selectors, graph identifiers, Connection versions, runner bindings, storage identities or raw Recipe JSON.
   - Complete populated execution actions: Run Now, Collect Now, Collect with Artimation, Run Collection, Retry, Re-run and Cancel.
   - Validate loading, error, empty, permission, browser history, keyboard, accessibility, responsive and organization-switch stale-state behavior. Use existing authorized sessions only; do not start a human-authentication task while the user is unavailable.

3. **Production client infrastructure deployment**
   - Extend the validated development-host deployment workflow into an approved production/client infrastructure profile rather than a manual runbook-only path.
   - Preserve the GUI workflow: Check readiness, Review deployment, Deploy infrastructure, Test configuration.
   - Provision or bind target-isolated Browser and PowerShell runner capacity, workload identity, protected certificate references, durable process supervision, monitoring, renewal, managed storage selection and immutable deployment receipts through approved adapters.
   - Maintain a warm standby target so a replacement begins provisioning when capacity is claimed. Keep user actions free of runner, identity and storage selectors.
   - Verify that every completed, failed, cancelled, timed-out or authority-lost browser execution destroys its authenticated Chromium context and clears Target, Actor and authentication bindings before the runner returns to service.
   - Add a read-only identity inventory/collision check that explains whether an existing “Arty Compliance Collector” application is a collector Connection or a runner workload identity. Do not alter app registrations, credentials, IAM or production infrastructure without the established authorization.
   - The current Windows development-host adapter remains valid evidence but does not satisfy client production deployment.

4. **Hosted storage, malware scanning and BYOS completion**
   - Bind ARTY-managed evidence to the production Azure Blob provider with least-privilege managed identity and authenticated Defender for Storage/Log Analytics results.
   - Prove harmless-file clean release, approved EICAR rejection, unavailable/stale/malformed result recovery, exact ETag/size/SHA-256 verification, and tenant/object substitution denial.
   - Verify the administrator hold-on and hold-off paths against exact official Artifact and Assessment evidence.
   - Implement and accept an equivalent BYOS scanner/object-identity adapter or retain explicit fail-closed BYOS readiness.
   - Prove metadata plus object backup/restore, historical-version access and audit reconstruction.

5. **Runner, network, cloud and collection acceptance**
   - Measure admission-to-claim latency with idle capacity and under bounded concurrency; verify immediate claim, truthful queued state, replacement capacity and recovery after runner loss.
   - Validate the unrestricted Web Runner network profile across Microsoft sign-in, registration and management endpoints without destination allow-list enforcement.
   - Retain URL-credential rejection, immutable connection/tenant proof, bounded downloads, browser/process isolation and evidence integrity.
   - Complete Commercial and supported sovereign-cloud profile validation, hosted and BYOS destinations, cancellation, late completion, retry, idempotency, lease expiry and recovery.
   - Complete the mandatory Organization A/Organization B cross-target matrix and prove reused browser context, output path, download file and abandoned workspace cannot cross tenants.

6. **Required real collection scenarios**
   - Re-run the Conditional Access Require MFA official collection as Assessment-scoped evidence and verify the full Microsoft portal-content screenshot, immutable version, Objective propagation, visible Assessment row and authorized preview/download.
   - Run the mandatory Entra Users CSV governed Script/Graph scenario end to end using an existing approved noninteractive Connection where possible.
   - The requested Intune Devices Artifact is an additional content fixture: create and associate it only when an existing approved noninteractive Connection can do so without human authentication; otherwise it does not block the Step 241 platform gate.
   - Any Microsoft interaction that truly requires a human sign-in remains an explicit external acceptance item. Continue all independent implementation and validation first.

7. **Final local and deployed release gate**
   - After all implementation repairs are complete, run the comprehensive PostgreSQL Artimation cohorts, both EF model-drift checks, migration apply/down/up checks where applicable, mandatory Recipe validation matrix, security/cross-tenant acceptance, final portal/browser/accessibility/responsive suite and production builds.
   - Run the full API and full Application regressions once at this final Step 241M gate, unless a concrete earlier failure makes a broader run technically necessary.
   - Regenerate the final SBOM and dependency inventories from the clean release commit; recheck npm and NuGet vulnerabilities, actual deployed .NET patch/support status, browser/runtime pins and portal bundle/navigation performance.
   - Repair failures narrowly, rerun the failed and directly affected validation first, and repeat a broad gate only if the repair could invalidate it.

8. **Completion checkpoint**
   - Review diffs and working-tree state, commit and push each validated logical batch, and keep ROADMAP_STATE.md current.
   - Mark Step 241J/K/L complete only after their real production GUI acceptance is current.
   - Mark Step 241M and Step 241 complete only after local and deployed gates pass, including any required human-authenticated scenario.
   - Stop with the completion report. Do not begin Step 242.
## Step 241E — Governed Script Collection

Implement first-class PowerShell Script collection.

Required capability:

Script Library
draft/version lifecycle
validation
publication
immutable script versions
content hash
parameter definitions
output definitions
Windows Runner governed script execution
isolated workspace
cancellation
timeout
output manifest
safe logging

Do not create a generic remote shell.

Validate the Entra Users CSV scenario end-to-end.

Current repository state already contains significant validated Step 241E implementation through B3D.

Before implementing additional E work, inspect current code and tests and identify only the remaining unmet requirements.

## Step 241F — Web Runner Capability Expansion

Extend Web Runner with governed actions required by the designer.

Add where required:

Scroll
governed Download File
additional Wait types
keyboard interaction
table extraction
other approved low-code actions

Preserve all network hardening.

Downloads remain capability-controlled.

Build reference-image infrastructure.

Build recorder backend/runtime contracts required for the Visual Recorder.

## Step 241G — Connections, Scheduling, Batch Execution, and Operational Orchestration

Complete missing production management APIs for:

connections
validation
schedules
recurrence
manual runs
multi-Organization batch fan-out
retries
cancellation
re-run
recovery
operational status

Reuse Step 240 Microsoft integration infrastructure where secure and appropriate.

Validate Commercial, GCC, and GCC High handling according to supported capability.

## Step 241H — Evidence Materialization and Artifact/Assessment Integration

Complete automatic collection:

Recipe or Script
to Execution
to Runner
to output
to hash
to quarantine
to Artifact Evidence Version
to Assessment/objective association

Implement deterministic screenshot naming.

Required guarantees:

refresh creates a new evidence version
historical evidence never rewrites
finalized packages retain exact-version references
BYOS preserves equivalent logical guarantees
multiple outputs materialize independently

## Step 241I — Server-Backed Artimation Workspace APIs

Build complete read and mutation APIs required by the GUI.

No placeholder counts.

No fake frontend state.

No local mock data for production workspaces.

Provide server-backed surfaces for:

overview
automations
recipes
scripts
connections
schedules
runs
runners
settings
audit
target coverage
evidence freshness

Add paging, filtering, and sorting where appropriate.

## Step 241J — Compliance Operations Navigation and Artimation Shell

Move Artimation under Compliance Operations.

Canonical route:

/compliance/artimation

Create subordinate detail routes as required.

Preserve sensible redirects from previous routes.

Build:

Artimation shell
internal navigation
Overview
permission-aware visibility
loading states
error states
empty states
responsive behavior

Do not create additional primary application navigation.

## Step 241K — Artifact Automation and Full Recipe Designer GUI

Build:

Artifact Automation inventory
Automation detail
Recipe inventory
Recipe detail
Script Library
Visual Recorder
Drag-and-Drop Workflow Designer
Advanced Editor
Step Inspector
reference images
autosave and recovery
Test Step
Test Branch
Run From Here
Run Through Here
Test Run
Validate
Publish

This is the major GUI implementation batch.

All production UI must remain server-backed and permission-aware.

## Step 241L — Connections, Schedules, Runs, Runners, Settings, and Contextual Execution GUI

Build operational GUI for:

Connections
Schedules
Runs
Run detail
Runners
Settings

Add contextual execution actions:

Run Now
Collect Now
Collect with Artimation
+ Run Collection
Retry
Re-run
Cancel

Implement organization-switch stale-state protection.

## Step 241M — Production Hardening and Full End-to-End Validation

Do not declare Step 241 complete until production release gates pass.

Validate:

runner workload authentication
replay resistance
runner protocol validation
network egress policy
SSRF defenses
DNS rebinding defenses
secret handling
target isolation
cross-tenant failures
browser isolation
script workspace isolation
script security
governed download
cancellation
late completion
retry
idempotency
capacity leases
runner recovery
BYOS
hosted storage
supported sovereign clouds
backup and recovery implications
audit reconstruction
dependency and SBOM vulnerability checks where infrastructure supports them
accessibility
responsive GUI
performance
frontend stale-response behavior

## Mandatory Cross-Tenant Acceptance

Use at least Organization A and Organization B.

Explicitly test unsafe cross-target combinations including:

A execution with B connection
A execution with B connection version
A execution with B Artifact
A execution with B Assessment
A job with B execution binding
A lease with B completion
A output manifest with B Artifact
A materialization with B storage
A execution with B credential reference
retry after target context changes
Test Run while UI changes organizations
stale HTTP response after organization switch
parallel organization runs
abandoned runner workspace followed by another tenant run
reused browser context
reused download file
reused output path
late runner success after cancellation
Provider batch across multiple target organizations

Unsafe combinations must reject, quarantine, or fail closed.

Evidence must never materialize into the wrong organization.

## Mandatory Recipe Validation

Cover at least:

malformed graph
duplicate node IDs
unreachable nodes
missing branch target
invalid cycles
unbounded loops
invalid variable reference
invalid output reference
missing required Connection
unsupported runner action
unsupported runner protocol
secret embedded in Recipe
invalid URL
unauthorized host
invalid download definition
invalid Script Version
unpublished Script
changed Script hash
changed Recipe hash
invalid fallback
all fallbacks fail
successful fallback
validation failure after technical success
normalized output across fallback methods
concurrency conflict
published-version mutation rejection

## Completion Rule

Step 241 is COMPLETE only when:

all remaining roadmap capability is implemented
required migrations are valid
backend tests pass
frontend tests pass
browser acceptance passes where required
security and cross-tenant tests pass
production builds pass
git diff --check passes
the working tree is in the expected state
ROADMAP_STATE.md records Step 241 COMPLETE

Do not begin Step 242 automatically.
