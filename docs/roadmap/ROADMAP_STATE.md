# ARTY Roadmap State

## Current Major Step

Step 241 — Artimation Comprehensive Backend Validation and Full GUI Buildout

## Branch

feature/tenant-foundation

## Protected Pre-Agent Recovery Point

safety/pre-agent-automation-ready-20261003

This tag must never be moved, rewritten, or deleted by an autonomous agent.

## Completed Major Step 241 Areas

Step 241A — repository inspection and baseline analysis — COMPLETE

Step 241B — Artimation authority, target isolation, and backend foundation — COMPLETE

Step 241C — canonical Artimation authority/permission/API cutover — COMPLETE

Step 241D — execution graph, compiler, and durable workflow runtime — COMPLETE

Step 241E — Governed Script Collection — backend implementation COMPLETE; production release acceptance remains tracked in G/H/K/M

Step 241F — Web Runner capability expansion — backend infrastructure COMPLETE; designer GUI and deployed acceptance remain K/M.

Validated Step 241E work includes the governed script lifecycle, PowerShell sandbox/isolation, canonical runtime binding, and durable governed script test orchestration through Step 241E.B3D.

The Step 241E.B3D validation passed 3,788 API tests with zero failures, no migration drift, intended migration scope, confirmed migration reversibility, and no script plaintext or secret bytes persisted by test-run orchestration.

## Autonomous Continuation Rule

Continue from the latest validated checkpoint and exact next objective below.
E and F backend batches are complete; do not restart their discovery or repeat
validated implementation without evidence of an actual regression.

Proceed through Step 241G, H, I, J, K, L and M. Production acceptance deferred
from E/F remains in the appropriate G/H/K/M gates. Do not begin Step 242.
## State Update Requirement

After every validated logical roadmap batch, update this document with:

Current completed batch
Current branch
Current commit
Validation totals
Migration state if relevant
Working-tree state
Exact next unfinished roadmap objective

Keep updates concise and factual.

## Latest Validated Batch — 3 October 2026

Step 241F reference-image storage and exact Recipe version binding — COMPLETE.
Step 241F backend capability infrastructure is COMPLETE. Step 241 remains IN PROGRESS.

Implementation commit: 4941634928c434962a49495ce498242f5cd2aab9.
Branch: feature/tenant-foundation; push verified against origin.

- Persist owner/user/Recipe/node admission, verified PNG metadata and an exact
  server-resolved storage registration. No image bytes or signed URLs are stored
  in tenant metadata. Reference images remain manual authoring assets.
- Recover lost Begin/Complete receipts. Fence abort before cleanup; recover the
  exact Begin identity and delete aborted objects. Late responses cannot release
  images or commit Ready audits. Provider idempotency/fencing contracts are explicit.
- Recorder completion selects the latest durable capture ordinal per node.
  Draft/publication validation rejects foreign, pending or changed references;
  immutable published bindings retain exact image versions and hashes.
- Granular owner Edit/Test/View authorization and historical registration checks
  reject cross-organization, source, route and storage redirection failures.

Validation: full API 4,204/4,204 (Artimation 782) and full Application 391/391
(Artimation 385); zero failures/skips. Explicit local PostgreSQL 10/10 passed:
recorder 5/5 and reference-image 5/5, including restart, microsecond round-trip,
constraints, concurrency rollback, publication and migration down/up. Repaired
SQL literal and test JSONB baseline comparisons were freshly compiled and rerun.
Solution build passed with two existing API nullable warnings and 59 existing
test compiler/analyzer warnings; no errors. Tenant and central EF drift checks
and git diff --check passed. Working tree clean after implementation push.

Migration: 20261004021125_Step241FReferenceImageAssets adds only image assets and
immutable Recipe-version links, with restrictive foreign keys, bounded state/
deadline checks and request/capture/object-key uniqueness. Temporary acceptance
databases were removed; no production database was changed.
See STEP_241F_RECONCILIATION.md for completed scope and later release gates.

Prior durable recorder 7b8e52f passed full API 4,150/4,150, Application 378/378
and PostgreSQL 5/5. Recorder/reference contracts 151e0fa, download capture
7c12944, admission b456394, table a12c9aa and interaction bdcb652 remain
validated/pushed. E publication integration remains validated at 9cdc05d.

Protected safety tags and intentional .codex/config.toml remain unchanged.
Authorized historical cleanup commits a56d31e and eb21daf remain pushed.
Validation outputs and live progress remain ignored in .arty-work.

Exact next objective: Step 241G target-scoped Connection management and
configuration validation APIs, with granular permissions, redacted bounded
reads and server-owned credential/source admission. Continue operational
orchestration, authenticated runners, recurrence/batches and G through M.
Visual Recorder/designer GUI remains K; deployed storage/identity/transport
acceptance remains in the release gates. Do not begin Step 242.
