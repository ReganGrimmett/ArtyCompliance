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

Validated Step 241E work includes the governed script lifecycle, PowerShell sandbox/isolation, canonical runtime binding, and durable governed script test orchestration through Step 241E.B3D.

The Step 241E.B3D validation passed 3,788 API tests with zero failures, no migration drift, intended migration scope, confirmed migration reversibility, and no script plaintext or secret bytes persisted by test-run orchestration.

## Autonomous Continuation Rule

Begin by reconciling the current repository against the remaining requirements of Step 241E.

Do not invent a missing substep number merely to continue.

Determine the smallest next coherent unfinished Step 241E batch from repository evidence and STEP_241_ARTIMATION.md.

After Step 241E is fully satisfied, continue sequentially through:

Step 241F
Step 241G
Step 241H
Step 241I
Step 241J
Step 241K
Step 241L
Step 241M

Do not begin Step 242 automatically.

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

Step 241E governed PowerShell workflow publication integration — COMPLETE.
Step 241 overall remains IN PROGRESS.

Implementation commit: 9cdc05d41bd0e14332d5aaabf07b3b447549437c.
Branch: feature/tenant-foundation; implementation push verified against origin.

- Enable the pinned script.powershell descriptor with typed authoring inputs and
  verified metadata outputs. Only parameter values may use workflow references.
- Validate the exact published Script, owner tenant, source authority, hashes and
  parameter contract before draft save and publication. Recheck retirement.
- Preserve runtime target and Connection admission before secret resolution.
- Add thirty behavior cases and remove one obsolete disabled-action assertion.

Validation: Artimation API 498/498 and Application 234/234; no failures or skips.
Saved TRX results survived the crash and were reconciled rather than repeated.
The interrupted solution build was rerun successfully with zero warnings/errors.
Both EF contexts report no model drift. No model change, migration or database
update. git diff --check passed. Working tree clean after implementation push.

The last full backend regression remains API 3,900/3,900 and Application 231/231
at 0a4fbe636dfbf70eb5cb1323e672930c60f82e16. This batch validated the affected
Artimation subsystem; no new full API regression count is claimed.

Step 241E backend capability is reconciled in STEP_241E_RECONCILIATION.md.
The synthetic Entra CSV acceptance covers real governed processes, immutable
publication and quarantine/Assessment association through test adapters.
Authenticated worker transport, automatic production delivery, Script Library
GUI, live Graph and deployed isolation remain explicit G/H/K/M acceptance gates.
Step 241 cannot be marked COMPLETE until those release gates pass.

Crash recovery confirmed HEAD matched origin at 019019d before this batch;
the partial implementation and green test results were preserved. All five
protected safety tags and intentional .codex/config.toml remain unchanged.
Authorized historical cleanup commits a56d31e and eb21daf remain pushed.

Validation outputs remain in ignored .arty-work/step241-powershell-evidence.
Permanent live progress reporting remains active in .arty-work/agent-progress.md.

Exact next objective: Step 241F — extend the existing hardened Playwright Web
Runner and typed action contracts for bounded interaction/waits, governed
downloads and table extraction; then reference-image and recorder contracts.
Preserve target isolation, destination policy, SSRF/DNS defenses and capability
admission. Continue sequentially through M; do not begin Step 242.
