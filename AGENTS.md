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
