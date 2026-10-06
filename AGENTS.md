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

For every coherent roadmap batch, use the Efficient Engineering Execution Policy in this file as the canonical execution model:

INSPECTION
→ IMPLEMENTATION
→ VALIDATION
→ conditional REPAIR
→ REVIEW
→ COMMIT
→ PUSH
→ NEXT BATCH

Do not artificially split one coherent capability into unnecessary microsteps.

Inspection establishes the batch scope and authoritative implementation once.

Implementation completes the coherent production change and its tests before broad validation.

Validation proceeds progressively from the narrowest relevant checks to the required completion gate.

If validation fails, repair the smallest actual cause and rerun the failed or closely related validation first. Do not automatically restart broad regression suites after every repair.

After a validated logical batch:

1. Run git diff --check.
2. Review git status --short and git diff --stat.
3. Commit the validated logical batch.
4. Push feature/tenant-foundation to origin.
5. Verify the push.
6. Update docs/roadmap/ROADMAP_STATE.md.
7. Continue directly to the next unfinished roadmap batch.

Do not stop merely because a build, test, migration, lint, browser test, or script fails.

Diagnose and repair routine engineering failures autonomously.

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

Maintain exactly one local live-status file:

C:\Projects\ArtyCompliance\.arty-work\agent-progress.md

Do not maintain a second mirror.

The live dashboard reports only the CURRENT lettered roadmap step. Do not continuously report an overall Step 241 percentage or percentages for every other lettered section.

Keep this file concise, UTF-8 without BOM, ignored by Git, and uncommitted.

Never include secrets, credentials, tokens, connection strings, tenant data, private script content, or sensitive command output.

Use this format:

~~~text
# ARTY Agent Progress

Updated:

Current major roadmap: Step 241
Current step: Step 241G - <name>
Current step progress: XX.X%

Current objective:
Current phase:
Current action:

Current-step requirements:
- <requirement> - COMPLETE / PARTIAL / NOT STARTED
- <requirement> - COMPLETE / PARTIAL / NOT STARTED

Completed weighted scope:
Remaining weighted scope:
Estimated substantive batches remaining:

Last completed batch:
Last validated commit:
Latest validation result:
Current blocker:
Next action:
~~~

Allowed phases:

RECONCILING
INSPECTING
IMPLEMENTING
BUILDING
TESTING
REPAIRING
VALIDATING
REVIEWING
COMMITTING
PUSHING
BLOCKED
COMPLETE

Current blocker is None unless a real blocker exists.

### Current-step percentage

For the active lettered step only, maintain a fixed requirement-weight model in:

.arty-work/step<major-step><letter>-weights.md

The requirement weights must total exactly 100%.

Calculate current-step progress mechanically as:

sum(requirement weight × requirement completion fraction)

Display the resulting weighted estimate to one decimal place.

Example:

51.8%

Do not round the displayed percentage to 1%, 5%, 10%, 25%, or any other reporting interval.

Do not discuss, justify, debate, or reason about percentage rounding in the Codex chat.

Do not perform additional repository inspection, builds, tests, or model reasoning solely to calculate progress.

The percentage is operational telemetry and is subordinate to engineering work.

Update it only when existing development evidence materially changes the completion estimate.

Elapsed time earns no progress.

Ignored or speculative preparation earns no progress.

Do not modify fixed weights merely to make the percentage increase.

A requirement may remain PARTIAL while its weighted completion estimate advances internally.

Reserve a meaningful final portion of the active step for its required completion validation gate.

The active lettered step may not report 100.0% until all required scope and its completion gate have passed.

### Update triggers

Update agent-progress.md when:

1. Beginning or changing the active roadmap objective.
2. Meaningful implementation advances.
3. A current-step requirement completes.
4. Moving between inspection, implementation, validation, repair, review, commit or push.
5. Starting a significant long-running build, test, browser test, migration validation or regression.
6. Significant validation succeeds or fails.
7. A repair materially changes remaining work.
8. A validated batch is committed or pushed.
9. A human-decision blocker occurs.
10. The active lettered step completes.

Before a long-running command, record the high-level operation in Current action.

After it finishes, update validation evidence and progress only if the result materially changes completion evidence.

After the active lettered step reaches 100.0%, switch the dashboard to the next unfinished lettered step.

Do not spend Codex chat output narrating routine percentage changes unless the user explicitly asks.

Durable docs/roadmap/ROADMAP_STATE.md behavior remains unchanged: update and commit it after validated logical batches.

Progress reporting must never stop, restart, or otherwise disrupt the autonomous engineering mission.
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

### 5. Risk-based completion validation before Step 241M

For Steps 241G through 241L, do not start routine full API or full Application regression suites, including at lettered-step completion gates.

Use affected-surface validation in this order:

1. affected build;
2. new or changed tests;
3. directly related Artimation tests;
4. relevant PostgreSQL tests;
5. relevant security and cross-tenant tests;
6. migration and model-drift checks where applicable;
7. frontend and browser checks where applicable.

Required lettered-step completion validation remains mandatory and must establish confidence across the changed surface. Reuse trustworthy results for unchanged code.

Reserve full API and full Application regressions for Step 241M final release validation. Before any pre-241M full regression, state the specific technical reason that targeted validation cannot establish confidence. If there is no concrete justification, do not run it.

After a repair, rerun only failed and directly affected validation first. Do not restart broad suites automatically. Repeat a previously passed check only when the intervening repair could invalidate its result.

Step 241M remains the comprehensive final production-release validation surface.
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

The local development computer has experienced crashes from sustained .NET CPU saturation.

Run heavy workloads sequentially.

Do not concurrently run:

- full API regression
- full Application regression
- large frontend test suites
- large Playwright/browser suites
- multiple production builds

Use targeted validation during implementation and reserve expensive broad validation for justified gates.

For expensive local .NET validation, use conservative process/build parallelism where supported and compatible with the command.

A suitable local-only processor cap is:

$env:DOTNET_PROCESSOR_COUNT = [Math]::Min(4, [Environment]::ProcessorCount)

For MSBuild-backed commands, prefer maximum parallelism around 2 where supported and where it does not invalidate the test/build behavior being verified.

Do not persist these development throttles into ARTY production runtime configuration.

If machine stability remains poor, reduce local validation concurrency further rather than skipping required completion validation.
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

Maintain only:

.arty-work\agent-progress.md

Use the Persistent live progress reporting policy above as the single source of truth.

Report only the active lettered step.

Display its current weighted estimate to one decimal place.

Do not round to reporting intervals.

Do not discuss percentage mechanics unless the user explicitly asks.

Do not perform extra inspection, testing, or reasoning solely to update progress.

Progress reporting must use evidence already produced by normal engineering work.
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

## Authoritative Artifact Automation GUI and side-quest continuation

Follow docs/artimation/ARTIFACT_AUTOMATION_GUI_CONTRACT.md for the current J/K/L reconciliation. The existing Artifact Workspace Automation tab is the primary authoring context. An existing authorized Artifact is required before creating or associating its automation. Preserve the canonical Artimation lifecycle, immutable versions and Actor/Target boundaries; do not create a second automation model or competing global Recipe Designer. Governed Scripts remain independently reusable.

Compliance Operations Artimation is the global operational/admin view. Its Artifact automation inventories and edit actions must return to the originating Artifact Automation tab. Include authorized Overview, Automations, Schedules, Runs/live Run Detail, Audit Log, Runners, Settings and Script Library surfaces.

The six approved Artifact Automation mockups are the visual acceptance contract. Match their hierarchy, panels, workflow, control placement, tables, spacing and responsive behavior as closely as technically possible. All statuses, counts, schedules, runs and evidence results must be server backed. A presentation checkpoint never supplies runtime or tenant authority.

After completing the GUI implementation, perform dedicated real API/PostgreSQL/Vite/Playwright acceptance, including Artifact context, persistence, authorized execution and evidence, global operational links, permission/stale-context boundaries, console/network, accessibility, responsive layouts and screenshot comparison with the approved mockups. Component tests alone do not satisfy this gate.

After implementation and real GUI acceptance pass, report the verified results, relevant routes, screenshots, discrepancies and Git commit/push state. The Conditional Access MFA / Assessment Collection side quest takes priority until its complete real execution/evidence and Assessment acceptance gates pass. There is no separate user-confirmation stop gate after this side quest: checkpoint the validated logical batches, return to the exact unfinished Step 241 position and continue through Step 241M. Human involvement remains required only for the established stop conditions, including interactive Microsoft authentication when needed. Do not begin Step 242.

## Simple user actions and server-controlled defaults

Across ARTY, keep normal end-user workflows as simple as the task allows. Use saved, server-controlled configuration instead of requiring users to repeatedly select technical Connections, immutable versions, storage destinations, runner identities or infrastructure settings during ordinary actions. Resolve only authorized, compatible defaults on the server; pin exact versions for auditability. Never infer tenant authority from frontend state or silently choose between materially different ambiguous configurations.

Separate administrator setup and optional advanced controls from normal actions. Collection should be: click Collect, verify the intended Artifact or Assessment scope, confirm collection, and optionally watch live status/progress. Test Run should start the saved authorized configuration directly, without Connection/version selection or a separate preparation step. Provide clear actionable readiness errors when administrator setup is genuinely missing. Test outputs remain validation downloads/preview and never become organization Artifact evidence merely because a test ran.

Apply this principle to affected workflows during normal engineering work, with permission-aware actions, stale-organization protection, server-backed status and appropriate validation. Do not disrupt the current roadmap by rewriting unrelated workflows solely for visual simplification.

## Human-readable Artimation authoring

Keep technical browser automation inside ARTY's server normalization, compiler and runner layers. The normal Recipe Designer expresses semantic user intent such as Open Destination, Click a visible target, Enter Text in a labeled field, Select a visible option, Wait For or Find visible content, Verify visible wording, Screenshot a page or named area, and Interactive Sign-In. A normal compliance user must never supply CSS, XPath, Playwright expressions, DOM identifiers, graph/node/edge identifiers, Connection versions, Runner bindings, storage identities or other backend identifiers.

Persist business-oriented intent in new immutable action versions and resolve transient browser details at runtime. Prefer accessible role and name, associated label, visible text, semantic context, stable application automation attributes, learned/reference locators and then bounded technical fallbacks. Ambiguity and timeouts must be explained in human terms. Historical selector-based Recipe versions remain executable; keep them out of the primary authoring palette and never rewrite a published version.

User-configurable fields require accessible plain-language help. ARTY generates graph identities, defaults, bindings and canonical configuration at the authoritative layer. Test normalization, server validation, immutable publication, runtime resolution, ambiguity handling and GUI round-trip behavior. The Conditional Access MFA workflow must be authorable without technical selectors.
