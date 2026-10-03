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

Step 241F bounded HTML table collection — COMPLETE as a logical batch.
Step 241F and Step 241 overall remain IN PROGRESS.

Implementation commit: a12c9aa04375e697cd08fcdedb3cf9242be75e93.
Branch: feature/tenant-foundation; push verified against origin.

- Enable structured table JSON in both existing Playwright runner paths.
- Bound rows, columns, cells and canonical output bytes; authored limits may be
  smaller. Omitted/null optional limits retain bounded defaults.
- Reject ragged/merged/oversized tables and malformed captured shapes without
  partial output or cell contents in diagnostics.
- Add forty-five behavior cases, including actual Chromium Unicode, quoted,
  multiline and headerless table collection in both paths.

Validation: API Artimation 573/573 and Application Artimation 263/263; zero
failures or skips. Solution build passed with zero warnings/errors. No model or
schema change/migration. Latest tenant and central EF drift checks remain green.
git diff --check passed. Working tree clean after implementation push.
See STEP_241F_RECONCILIATION.md for detailed capability and acceptance scope.

Prior F interaction commit bdcb652ce90594fdb774b477d67fd9f21d7df56f passed
API Artimation 541/541 and Application 250/250. It added bounded interactions,
wait states, immutable session authority and automatic cancellation cleanup.
E publication integration is validated at 9cdc05d41bd0e14332d5aaabf07b3b447549437c;
remaining production transport/delivery/GUI/deployed acceptance stays in G/H/K/M.

The last full backend regression remains API 3,900/3,900 and Application 231/231
at 0a4fbe636dfbf70eb5cb1323e672930c60f82e16. Current batches validate the affected
Artimation subsystem; no new full API regression count is claimed.

Crash recovery preserved partial work and saved green test results. Protected
safety tags and intentional .codex/config.toml remain unchanged. Authorized
historical cleanup commits a56d31e and eb21daf remain pushed.
Validation outputs and the live progress dashboard remain ignored in .arty-work.

Exact next objective: continue Step 241F with capability-controlled download
admission and isolated bounded file capture through existing runner/evidence
contracts, then reference-image infrastructure and Visual Recorder contracts.
Preserve host/DNS/SSRF policy, immutable target/session authority, declared file
bounds/hash integrity and isolated cleanup. Continue through M; do not begin 242.
