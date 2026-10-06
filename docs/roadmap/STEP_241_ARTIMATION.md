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
