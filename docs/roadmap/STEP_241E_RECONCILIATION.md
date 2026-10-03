# Step 241E reconciliation — 3 October 2026

Baseline: feature/tenant-foundation at eb3bbad96ff1b4b70676b3eb58764a00fb02ecbf,
matching safety/codex-governance-ready-20261003. Initial working tree was clean;
all five safety tags were present. No completed architecture discovery was repeated.

## Required capability and current evidence

| Requirement | Authoritative implementation / tests | Remaining acceptance |
| --- | --- | --- |
| Script Library and draft/version lifecycle | ArtimationScriptEndpoints, ArtimationScriptTenantService; ScriptTenantServiceTests and ScriptEndpointContractTests | Library GUI belongs to Step 241K. |
| Validation and publication | ArtimationScriptRules; validation/test snapshots and PublishAsync; ScriptRulesTests and ScriptTenantServiceTests | Real draft execution and exact-source publication validated by the CSV integration scenario. |
| Immutable versions and content hash | ArtimationScriptContentProtector, TenantDbContext.ArtimationScriptHistory, published source resolver; persistence/content/runtime-source tests | Published execution version/hash provenance retained through the CSV evidence acceptance. |
| Parameters and output definitions | ArtimationScriptContracts, ArtimationPowerShellActionBindingRules; binding and rules tests | Synthetic Entra CSV crosses the real process, publication and tenant materialization services. |
| Governed Windows execution | SafeWindowsRunner, GovernedPowerShellSandbox, WindowsWorkflowActionAdapter; execution, sandbox and adapter tests | Production worker transport is explicitly deferred to Step 241G by the script-test service. |
| Isolated workspace | WindowsProcessJob, sandbox, production identity/firewall/destination guards; sandbox/isolation tests | Deployed production isolation acceptance remains a Step 241M gate. Test-only permissive guards are not production isolation evidence. |
| Cancellation and timeout | Durable test-run queue/cancel/recovery and runner process cancellation | Reconciliation found missing completion lease/deadline checks and unbounded heartbeat renewal; repaired in the lease-authority batch. |
| Output manifest | Sandbox output capture and hash; typed test-manifest validation | Unexpected/duplicate fields and mismatched typed metadata reject; CSV byte/hash integrity validated through quarantine. |
| Safe logging | Sandbox stream redaction and bounded diagnostics; secret resolver/runtime binder tests | Validate that untrusted runner metadata cannot persist script content or secret material. |
| Entra Users CSV end-to-end | Existing isolated tests use Entra_Users.csv, synthetic manifests, and separate binder/runner/materialization fixtures | Synthetic lifecycle-to-quarantine/Assessment chain validated; admission is seeded, storage is a byte-verifying test adapter, isolation is test-only. Live Graph, authenticated transport and deployed acceptance remain G/H/M gates. |

The remaining work is not a replacement subsystem. Reuse the existing script
lifecycle, runner, tenant dispatcher, evidence materialization and authority rules.
Internal claim/heartbeat/complete methods must remain inaccessible to ordinary
authoring clients until the runner-authenticated transport is implemented.

## First coherent batch: test-run lease authority

Completion and heartbeat must require a live tenant lease, an unelapsed execution
deadline, current runner eligibility and the originally admitted runner build.
Completion also verifies the exact active central capacity reservation.
Heartbeat renewal cannot exceed the pinned test timeout.

Negative coverage includes missing/expired lease, missing/expired start deadline,
released/expired/cross-target capacity, disabled/stale/wrong-cloud/wrong-protocol
runner, changed build, wrong-target requests, stale-token replay and post-recovery
completion. Valid completion and cancellation behavior remain covered.

Validation totals and the committed checkpoint are recorded in ROADMAP_STATE.md.
No model change or migration is required for this batch.

## Next unfinished objective

Close CSV integration and remaining safe diagnostic retention gaps, then reconcile E
acceptance again. Runner-authenticated transport/worker deployment remains owned
by Step 241G; production isolation and live deployment acceptance remain release
gates. Step 241E and Step 241 overall remain IN PROGRESS.

## Output-manifest retention batch

The Script test snapshot boundary now rejects undeclared and duplicate JSON
properties at both manifest and output levels. File names and content types for
JSON/metadata outputs must match the existing Windows runtime contract, as file
outputs already did. Rejection messages do not echo untrusted names or values.

Twelve new cases reproduced acceptance of sensitive/ambiguous metadata before the
repair. After repair: targeted script/PowerShell tests 102/102, API Artimation
regression 407/407, Application Artimation regression 225/225; no failures or skips.
The solution build passed and both EF contexts report no model drift.
No schema change or migration. Full API regression remains last verified at the
previous lease-authority commit (3,817/3,817); this batch uses the affected subsystem
regression and does not claim a newly executed full API count.

## Sealed-draft runner integration batch

Reconciliation found that durable orchestration produced a
WindowsPowerShellTestExecutionRequest, but no Windows Runner method consumed it.
The new draft-test entry point reuses the existing sandbox, process-job control,
egress/isolation guard, quotas, output capture and redaction. Published requests
retain their published-version identity; tests retain TestRunId and validation,
draft and contract fingerprints. No published version is fabricated for a draft.

A shared process-input interface contains no published or draft version identity.
Each typed entry point validates its own identity before entering the common
sandbox. Draft workspaces add a tests/TestRunId/ValidationSnapshotId namespace
inside the existing immutable target/execution directories.

Eleven added cases cover a real Windows PowerShell process exporting synthetic
Entra-shaped rows (Unicode and CSV quoting), exact byte/hash retention, durable
completion and publication of the same source, malformed test identity and hash,
wrong target, fail-closed isolation, parallel targets with colliding execution
identifiers, timeout, and cancellation. These are in-process integration tests
with synthetic source data and test-only isolation; no live Graph access,
production OS isolation or deployment is claimed.

The cancellation acceptance uncovered an existing shared sandbox cleanup gap:
the process was killed but cancellation bypassed workspace cleanup. Cancellation
now cleans the workspace after process/job and isolation disposal and fails
closed if cleanup cannot finish.

Targeted validation: 113/113 script and PowerShell tests passed. The full backend
regression result and committed checkpoint are recorded in ROADMAP_STATE.md.

Remaining CSV acceptance: the evidence conversion layer supports Web and legacy
Windows results but has no PowerShell-result conversion. Bridge published
PowerShell output bytes into the existing evidence materialization contract and
validate Assessment association; keep draft previews ineligible for evidence.
Authenticated runner transport remains a Step 241G dependency.

## Published PowerShell evidence bridge batch

The existing evidence conversion layer now accepts published PowerShell results
against an exact server-admitted request. It verifies execution, actor/target,
Assessment, Recipe, runner/machine, Connection and immutable Script identities,
timestamps, declared output cardinality/type/name, byte limits, hashes, typed
JSON, and strict manifest equivalence. Payloads own copied verified bytes and
contain fixed provenance; console output and arbitrary runner metadata are not
copied into evidence metadata. Draft result types have no evidence entry point.

Windows workflow completion invokes the same validation before accepting output
metadata. Assessment identity is now included in its session mismatch check.

The CSV integration continues after publication into a second, published
PowerShell process, then existing target-owned materialization, byte-verifying
test storage, quarantine, pending malware scan and Assessment requirement/control
association. A wrong-target job lookup fails without extra materialization.
This is an in-process acceptance with seeded admitted job state; it does not
claim live Graph, production isolation, authenticated transport or automatic
production upload delivery. Those remain explicit G/H/M acceptance work.

Validation: 45 added cases cover evidence provenance/integrity and native action
tampering; the existing CSV acceptance was extended. Targeted tests 102/102,
all Artimation API tests 463/463 and Application tests 225/225 passed.
The full solution build passed; both EF contexts report no model drift.
No schema change, migration or database update.

A local API process locked the normal Debug outputs. Validation used the
isolated .arty-work/step241-powershell-evidence/artifacts directory so that API
was not stopped or restarted. Exact diagnostics and results remain local.

## Safe diagnostic retention batch

Failed durable test completion and direct immutable test-snapshot creation now
retain only recognized PowerShell failure codes or the fixed generic runner
failure code. Unknown codes, console text and credential-like strings cannot
be stored through FailureCode. The server-owned cancellation outcome remains
distinct. Failed completion discards the supplied output manifest as before.

Fifteen added cases cover both persistence boundaries, safe known-code retention,
unknown and multiline diagnostics, and empty failure input at durable completion.
Targeted lifecycle/diagnostic tests passed 79/79. Full backend regression passed
API 3,900/3,900 and Application 231/231 with no failures or skips. The solution
build passed and both EF contexts have no model drift. No migration is required.

Reconciliation found one further E integration gap: the canonical workflow
action catalog still marks script.powershell as publication-disabled and has no
typed authoring inputs. Keep this gate until the complete publication, pinned
Script Version validation, scheduler input binding and runtime admission path
is implemented and tested. E remains IN PROGRESS; this is the next coherent
batch before F, not a reason to bypass the publication guard.

## Governed workflow publication integration batch

The canonical script.powershell version 1 descriptor now has literal immutable
owner/definition/version inputs, individually bound parameter values, and
verified JSON metadata outputs. Recipe draft save and publication read the exact
published Script in the Recipe owner's tenant, verify source and contract hashes,
match Provider/Organization source authority, and validate its parameter contract.
Missing integrity protection fails closed. Publication rechecks retirement.

The scheduler resolves only whole parameter references. Script identity cannot
be supplied by a variable or output. Runtime binding rechecks concrete parameter
types and the original target/Connection authority before resolving credentials.
The metadata descriptor grants no binary upload or materialization authority.

Thirty added behavior cases replace one obsolete publication-disabled assertion:
API Artimation regression 498/498 and Application Artimation regression 234/234
passed without failures or skips. Tests include both source authorities, literal
and reference parameters, wrong owner/version/source, changed source hash,
retirement, undeclared/missing/invalid parameters, mutable identity and changed
runtime target. The post-crash solution build passed; both EF contexts have no
model drift. No schema change, migration or database update.

Step 241E backend implementation is reconciled. The Script Library GUI is owned
by K; authenticated worker orchestration and automatic output delivery are owned
by G/H; live Graph and deployed isolation remain M release acceptance gates.
The earlier CSV scenario proves synthetic real-process execution, immutable
publication and quarantine/Assessment association through test adapters. It does
not establish those remaining production release gates. Continue with F while
preserving those explicit dependencies for final Step 241 acceptance.
