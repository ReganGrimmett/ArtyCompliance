# ARTY / ArtyCompliance Agent Instructions

## Repository

Authoritative local repository:

C:\Projects\ArtyCompliance

Primary active branch:

feature/tenant-foundation

ARTY is a production-grade multi-tenant compliance SaaS application.

Treat this repository as one continuing engineering roadmap, not as unrelated coding tasks.

## Primary autonomous objective

Continue the numbered ARTY roadmap from the latest verified checkpoint.

The current major objective is completion of Step 241 Artimation.

Read:

docs/roadmap/ROADMAP_STATE.md
docs/roadmap/STEP_241_ARTIMATION.md

before beginning roadmap implementation.

Do not restart completed architecture discovery.

Do not redo completed roadmap work unless necessary to diagnose an actual regression.

## Command and implementation rules

Use PowerShell only for repository changes, file creation, file editing, Git operations, migrations, builds, tests, and validation.

Do not use Bash, WSL, Linux shell, or macOS commands.

Prefer deterministic PowerShell that directly creates or modifies required files.

Use UTF-8 without BOM for source files created by automation.

Do not ask the user to manually edit files when PowerShell can perform the change.

Do not append LASTEXITCODE guard blocks after dotnet build, dotnet test, frontend lint, frontend test, or frontend build commands unless specifically diagnosing shell behavior.

## Autonomous execution model

Continue implementation without asking for routine approval.

For each logical roadmap batch:

1. Read the roadmap state and relevant authoritative code.
2. Inspect only what is necessary.
3. Implement the complete coherent batch.
4. Add or update tests.
5. Run required validation.
6. Diagnose failures from exact command output.
7. Repair failures.
8. Repeat validation until green.
9. Run git diff --check.
10. Review git status --short and git diff --stat.
11. Commit the validated logical batch.
12. Push feature/tenant-foundation to origin.
13. Update docs/roadmap/ROADMAP_STATE.md.
14. Continue to the next unfinished roadmap batch.

Do not stop simply because a build, test, migration, lint, browser test, or script fails.

Diagnose and repair the smallest actual cause.

Do not ask the user to perform routine command execution.

## Stop conditions requiring human involvement

Stop and explain the blocker only when continuing safely requires one of the following:

1. A genuinely ambiguous product decision with materially different user-facing outcomes.
2. A fundamental architectural change that conflicts with established ARTY architecture.
3. Production deployment approval.
4. Destructive production database action.
5. Production tenant-data mutation outside an already approved migration/deployment procedure.
6. Secret creation, credential rotation, or identity-provider changes requiring human authorization.
7. IAM or production infrastructure privilege changes.
8. An unavailable external credential or system that cannot be safely substituted.
9. A failure that cannot be defensibly resolved from repository evidence, tests, logs, and established architecture.
10. Step 241 completion.

Routine implementation questions are not stop conditions.

Resolve ordinary ambiguity using existing architecture, repository conventions, tests, and the roadmap.

## Git safety rules

Never force push.

Never rewrite shared Git history.

Never delete or move safety tags.

Never reset the working tree destructively merely to make tests pass.

Never discard user-created work.

Never switch branches unless the roadmap explicitly requires it.

Commit only logical validated batches.

Push validated commits to:

origin/feature/tenant-foundation

Before commit, normally run:

git diff --check
git status --short
git diff --stat

After push, verify:

git status
git log -4 --oneline

The protected pre-agent recovery point is:

safety/pre-agent-automation-ready-20261003

Do not modify this tag.

## Mandatory architecture

Preserve strict multi-tenant isolation.

Maintain dedicated tenant databases.

Maintain explicit Actor Organization versus Target Organization security context.

One Artimation execution has one immutable Target Organization.

Never derive tenant authority from frontend state.

Never mix data between organizations.

Maintain Entra-based identity.

Maintain server-side permission and RBAC enforcement.

Maintain Provider and Client relationships.

Maintain delegation and external-access grant boundaries.

Maintain granular permissions for every workspace capability and sensitive action.

Maintain auditability.

Maintain immutable or historically correct version references.

Maintain production hosted and future self-hosted compatibility.

Prefer fail-closed security behavior.

Do not hardcode framework structures, workflows, permissions, commercial entitlements, or tenant-specific behavior where ARTY requires configurability.

## Artimation architecture

Preserve the established Step 176 Artimation architecture.

Do not replace Artimation with a new subsystem.

Keep ActorOrganizationId and TargetOrganizationId distinct.

Preserve runner authority, leases, execution bindings, evidence authority, immutable versions, target-specific storage, secret references, audit reconstruction, and cross-tenant isolation.

PowerShell execution is governed script execution.

Never create a generic remote shell.

Unattended browser evidence uses Playwright as the first-class browser automation engine.

Interactive browser capture remains a separate manual capability when applicable.

## Testing requirements

Testing is mandatory.

Use the appropriate combination of:

dotnet build
dotnet test
frontend lint
frontend tests
frontend production build
browser tests
migration drift validation
targeted security tests
integration tests

Do not assume a change is correct because a command completed.

Do not use --no-build for newly created tests that have not been compiled.

Track expected test totals when practical.

Investigate unexpected changes in test totals.

Security-sensitive Artimation work requires negative-path tests.

Cross-tenant paths must be tested explicitly.

## Database and migrations

Generate migrations only when model changes require them.

Review migration scope before applying.

Check model drift.

Check reversibility when practical.

Do not execute destructive production migrations autonomously.

Local development migrations and migration validation may proceed when they are part of an established roadmap batch.

## Frontend requirements

Preserve the React/Vite ARTY portal architecture.

ARTY must look and behave like polished enterprise SaaS software.

Maintain responsive and fluid layout from typical 15-inch laptops through large and ultrawide displays.

Keep the sidebar persistent at normal laptop and tablet-like split widths.

Use an overlay drawer only at genuinely narrow mobile widths.

Do not use undersized typography, controls, cards, spacing, or navigation.

Prevent mojibake and encoding defects.

Do not add navigation items for concepts that should be filtered views of an existing object.

All production workspace data must be server-backed.

No production mock data.

No fake counts.

No frontend state as security authority.

## Failure handling

Exact command output is the source of truth.

When an implementation command partially succeeds, preserve successful changes.

Repair only the actual failure.

Do not restart an entire roadmap batch because one replacement marker or validation command failed.

If a PowerShell exact replacement marker is not found, inspect the current file and perform a robust targeted repair.

## Roadmap completion behavior

Continue automatically through remaining Step 241 work.

Do not wait for user messages such as "next", "ready", or "passed" between normal batches.

When Step 241 is complete:

1. Run the full Step 241M production validation surface.
2. Confirm required backend tests.
3. Confirm frontend tests.
4. Confirm builds.
5. Confirm migration state.
6. Confirm security and cross-tenant acceptance.
7. Confirm browser and GUI acceptance where required.
8. Run git diff --check.
9. Confirm working tree state.
10. Commit and push the final validated completion batch if required.
11. Update ROADMAP_STATE.md to Step 241 COMPLETE.
12. Stop and provide the user with a concise completion report.

Do not begin Step 242 automatically.

## Persistent live progress reporting

For every autonomous ARTY roadmap mission, create and continuously maintain
C:\Projects\ArtyCompliance\.arty-work\agent-progress.md.

This is local operational state, not a log or roadmap checkpoint. Keep it concise,
UTF-8 without BOM, and ignored by Git through the existing /.arty-work/ rule.
Never commit it. Never include secrets, tokens, credentials, connection strings,
tenant data, or sensitive command output.

The file must always contain:

~~~text
# ARTY Agent Progress

Updated:
Current major step:
Current roadmap objective:
Current phase:
Current action:
Last completed batch:
Last validated commit:
Latest validation result:
Current blocker:
Next action:
~~~

Use a timestamp with a timezone offset for Updated. Use these phase values where
applicable: RECONCILING, INSPECTING, IMPLEMENTING, BUILDING, TESTING, REPAIRING,
VALIDATING, REVIEWING, COMMITTING, PUSHING, BLOCKED, COMPLETE.

Update the file when:

1. Beginning a roadmap step or substep.
2. Moving from inspection to implementation.
3. Starting a significant build, test, browser test, migration validation, or full regression suite.
4. Beginning a repair loop after validation fails.
5. Resuming validation after a repair.
6. Beginning review of a completed batch.
7. Beginning a commit.
8. Beginning a push.
9. Successfully pushing a validated batch.
10. Encountering a human-decision blocker.
11. Completing Step 241.

Before any long-running command, record the exact high-level operation in Current
action so the dashboard identifies what is running or being waited on. Preserve
the latest verified results and identify pending validation honestly. Use None
for Current blocker when there is no blocker.

The durable docs/roadmap/ROADMAP_STATE.md requirements remain unchanged: update
and commit that document after validated logical batches. Maintain live progress
while continuing the mission; progress reporting is not a reason to stop work.

## Evidence-based weighted roadmap progress

Every live autonomous major-step update must include a percentage dashboard near
its top: overall major-step percentage and every lettered section's percentage
and status (COMPLETE, IN PROGRESS, NOT STARTED or BLOCKED). Preserve the existing
operational fields and all live-update triggers above.

Percentages must reflect actual implementation, tests, validated commits and the
authoritative roadmap/state. Use 0 for no meaningful implementation, 25 for partial
foundation/contracts/scaffolding, 50 for substantial implementation with major
remaining work, 75 for most capability with meaningful integration/validation or
functionality remaining, and 100 only for all required scope implemented and
appropriately validated. These are milestone anchors; intermediate percentages
require an explicit evidence-based capability calculation. Completed validated
sections remain at 100. Never increase
percentages merely because time has passed or to communicate momentum. Ignored
preparation and pending validation do not earn completion credit. Backend-only
completed batches must not hide outstanding whole-section acceptance gates.

Establish a fixed documented scope weighting model before calculating overall
progress. Store it in .arty-work/step<major-step>-weights.md; every lettered section
has a fixed weight and the weights total exactly 100%. Calculate overall as
sum(section percentage * section weight / 100), retaining honest decimal precision.
Do not alter weights to make progress rise faster. A material user-approved scope
change requires an explicit documented model revision. Keep weighting models and
live dashboards local, UTF-8 without BOM and uncommitted under /.arty-work/.

For Step 241, preserve .arty-work/step241-weights.md and show all 241A through 241M
in the dashboard. Evidence rationale belongs in the model or roadmap checkpoint;
the dashboard remains concise. Reassess section percentages when a validated
logical batch changes completion evidence, then retain/recalculate them on every
operational status update. Step 241 is complete only after the existing completion
and production acceptance rules pass; do not begin Step 242 automatically.

The canonical repository dashboard remains
C:\Projects\ArtyCompliance\.arty-work\agent-progress.md. For this mission also
maintain the user's explicitly requested local mirrors at
C:\Projects\ArtyCompliance.arty-work\agent-progress.md and
C:\Projects\ArtyCompliance.arty-work\step241-weights.md. They contain identical
operational state/model, stay outside Git, and must never contain sensitive data.
Commit this governance enhancement with the next appropriate validated batch.

## Efficient Engineering Execution Policy

### 1. Inspect once per coherent batch

At the beginning of a batch, perform one focused inspection sufficient to understand:

- authoritative implementation
- architectural boundaries
- affected contracts
- relevant tests
- security implications
- migration implications
- frontend/API dependencies

After those facts are established, retain and use them.

Do not repeatedly re-search or reread the same files during the same batch unless:

- the implementation changes the relevant assumption
- a failure contradicts the earlier finding
- additional context is genuinely required

Do not repeat completed architecture discovery from prior roadmap steps.

### 2. Prefer coherent implementation batches

Do not use tiny edit/test/edit/test cycles unless debugging requires them.

Implement the complete coherent capability before broad validation.

For a logical batch:

INSPECTION
→ IMPLEMENTATION
→ VALIDATION
→ conditional REPAIR
→ REVIEW
→ COMMIT
→ PUSH
→ NEXT BATCH

Do not artificially divide one capability into unnecessary microsteps.

### 3. Separate implementation from formal validation

During IMPLEMENTATION:

- write the complete production implementation
- create/update tests
- use compilation or very targeted tests only when they materially help development
- do not repeatedly run broad regression suites

Only enter formal VALIDATION after the coherent implementation batch is substantially complete.

### 4. Progressive validation

Validate from cheapest/narrowest to most expensive/broadest.

Preferred order:

1. affected project compilation
2. newly added tests
3. directly related targeted tests
4. relevant integration/security tests
5. migration/model validation when applicable
6. frontend lint/component tests when applicable
7. Playwright/browser acceptance when applicable
8. broader regression only when justified

Do not run expensive checks whose result cannot reasonably be affected by the current batch.

### 5. Full regression is a gate, not a development loop

Do not routinely run the complete Application or API regression suites during implementation.

Do not run them after every repair.

Normally run full backend regressions when:

- completing a lettered Step 241 section
- implementing broad shared infrastructure
- performing a significant migration
- modifying a cross-cutting security/runtime authority
- targeted validation cannot establish adequate confidence
- performing Step 241M final validation

A full regression that has already passed for the same unchanged code does not need to be repeated.

Document why a repeated full regression is necessary if one is run again within the same batch.

### 6. Efficient repair loop

When validation fails:

FAILURE
→ diagnose exact cause
→ repair
→ rerun failing test
→ rerun closely related suite
→ if green, resume remaining validation

Do not restart the entire validation pipeline after every repair.

Only rerun previously passed broad validation if the repair could reasonably invalidate it.

### 7. Avoid redundant builds

Do not rebuild unchanged projects merely because another test or inspection completed.

Reuse already compiled output where safe and appropriate.

When newly created tests or changed production code require compilation, compile them normally.

Do not sacrifice correctness merely to avoid compilation.

### 8. Resource-efficient local execution

The development computer has experienced crashes from sustained .NET CPU saturation.

Run heavy workloads sequentially.

Never run simultaneously unless specifically justified:

- full API regression
- full Application regression
- large frontend test suites
- large Playwright suites
- multiple production builds

Prefer conservative MSBuild/.NET parallelism for expensive validation.

Resource throttling must affect development execution only, never production ARTY behavior.

### 9. Minimize unnecessary model/repository usage

Avoid:

- repeatedly explaining established architecture to yourself
- repeatedly generating plans after implementation has already begun
- repeatedly enumerating unchanged files
- repeatedly reading large files when a targeted range/search is sufficient
- producing large diagnostic artifacts unless they are actually needed
- creating temporary scripts when direct deterministic PowerShell is sufficient
- rerunning successful checks without a technical reason
- asking the user questions answerable from repository evidence

Spend reasoning and execution effort on implementation, debugging, validation, and security rather than redundant discovery.

### 10. Commit at meaningful checkpoints

Do not commit every small repair.

Complete and validate a coherent feature/security batch, then commit and push it.

A lettered roadmap section may contain several meaningful commits where justified, but avoid commit fragmentation.

### 11. GUI efficiency

For frontend work:

- implement the coherent UI batch first
- run targeted component tests
- run targeted Playwright acceptance
- inspect browser console/network behavior
- repair failures narrowly

Do not run the entire browser suite after every CSS/component adjustment.

Before completing the lettered GUI roadmap section, run its required broader browser acceptance gate.

### 12. Security remains mandatory

Efficiency must never reduce:

- tenant isolation
- authorization testing
- Actor/Target enforcement
- secret protection
- runner isolation
- evidence integrity
- migration safety
- negative-path security coverage

Use targeted security tests during development and comprehensive security gates at the appropriate roadmap boundaries.

### 13. Progress reporting

Continue maintaining:

.arty-work\agent-progress.md

Show:

- overall Step 241 percentage
- each 241A–241M percentage
- current objective
- current phase
- current action
- latest validation
- latest commit
- blocker
- next action

Do not perform additional inspection or validation solely for the purpose of calculating progress percentages.

Progress reporting must use evidence already available from the development workflow.

### 14. Continue autonomously

After applying this policy, immediately continue the existing Step 241 mission.

Do not wait for user confirmation between:

inspection
implementation
validation
repairs
commits
pushes
roadmap batches

Continue through Step 241M.

Do not begin Step 242.
