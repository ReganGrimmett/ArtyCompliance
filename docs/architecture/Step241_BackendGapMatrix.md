# Step 241 Backend Gap Matrix

<!-- STEP241B3F_BEGIN -->
## Current baseline reconciliation: Step 241B.3F

This section supersedes earlier B-phase runtime, test-inclusion and
NOT RUN observations only where stated below. Original records remain
historical evidence. C-M implementation states and acceptance gates are
not promoted by these baseline results.

| Record | Reconciled state and scope |
| --- | --- |
| B-01 | Verified source checkpoint: feature/tenant-foundation at 3c989e95d346af7a4e138c8df1f24378aad2c98b plus the validated Application test-project inclusion. No current remote fetch or deployment claim. |
| B-02 | Local runtime prerequisite verified: Node v24.20.0, npm 11.19.0, effective .NET SDK 9.0.318. Dependency-wide license, support, vulnerability, resolved-package and deployment acceptance remains Partial and assigned to the dependency records and owning phases. |
| B-03 | Verified evaluated compilation and executable discovery: five Application source files; six restored Artimation cases; full Application suite 12/12, API 3569/3569, portal 2484/2484 across 484 files, Chromium 263/263 across 18 files. |
| B-04 | Register establishment verified: six documents, 46 requirement records, 14 dependency records, 20 controlling decisions and ten screen records. Requirement implementation and live acceptance remain individually governed. |

The baseline recovery build succeeded with zero errors and 59 warnings.
Both model-drift checks reported no changes since the last migration.
No migration was applied.

The six restored Artimation cases are existing service smoke tests, not
proof of tenant isolation, delegated collection, worker deployment or
trusted evidence materialization. API totals remain separate.

Warnings remain assigned in Step241_TestLedger.md. They were not hidden,
suppressed or waived. The baseline is suitable for beginning 241C, not for
claiming Step241 production readiness.

Next boundary: checkpoint the six registers and one test-project edit.
Then begin 241C.1 with executable canonical actor/target denial coverage.
Do not replay the superseded speculative 241B.2A endpoint patch.
<!-- STEP241B3F_END -->


Control: ARTY Step 241 Artimation Master Buildout Guide, revision 1 October 2026.
Source baseline: `Step241B1R2_MasterGuideBaseline.txt`, captured 2026-10-01T15:04:21.9285600Z.
Source report SHA-256: `B432DD5385CEB53341FB0090470F76DD22EA9FAB2BEF07EF6F6F48C8FD274858`.
Repository checkpoint: `feature/tenant-foundation` at `3c989e95d346af7a4e138c8df1f24378aad2c98b`.

## Status semantics

Verified means the specifically stated evidence is verified, not that an entire subsystem is production-ready. Present but unverified means source or a plausible integration point exists without the required acceptance evidence. Partial identifies a demonstrated mismatch or incomplete coverage. Missing is used only for a specifically evidenced absence. Blocked by deployment access requires an actual access limitation, not merely lack of a test. Not applicable with reason records an explicit scope exclusion.

The 241B.1R2 report ran no builds/tests/deployments. Capped source excerpts and zero keyword matches are not proof that an implementation is absent. The prior speculative 241B.2A patch was not applied; it is superseded, not a completed security repair. TenantDbContextResolver already performs an active-target check, so no cross-tenant exploit is established by an endpoint-local omission.

## Requirement index

| ID | Remediation phase | Requirement | State |
| --- | --- | --- | --- |
| B-01 | 241B | Repository and source boundary | Verified |
| B-02 | 241B | Compatible active toolchain and pinned dependencies | Partial |
| B-03 | 241B | Actual test discovery rather than filename counts | Partial |
| B-04 | 241B | Complete traceability and inherited-capability reconciliation | Partial |
| C-01 | 241C | Request target and actor attribution | Partial |
| C-02 | 241C | Fresh ownership, permissions, grants and entitlements | Partial |
| C-03 | 241C | Arty target to downstream source identity mapping | Present but unverified |
| C-04 | 241C | Three identities and attended delegated collection | Partial |
| C-05 | 241C | Background authorization lifecycle and explicit alternatives | Present but unverified |
| C-06 | 241C | One Assessment-first preflight and collection command | Present but unverified |
| C-07 | 241C | Immutable binding consistency at sensitive boundaries | Present but unverified |
| D-01 | 241D | Versioned workflow compiler and legacy compatibility | Present but unverified |
| D-02 | 241D | Server-owned action catalog and locked boundaries | Present but unverified |
| D-03 | 241D | Bounded control flow, retries and fallback semantics | Present but unverified |
| E-01 | 241E | Governed script versions and safe draft testing | Present but unverified |
| E-02 | 241E | OS-isolated PowerShell attempt runtime | Present but unverified |
| E-03 | 241E | Exact script output bytes and safe previews | Present but unverified |
| F-01 | 241F | Playwright execution and governed browser actions | Present but unverified |
| F-02 | 241F | Controlled Visual Recorder transport | Present but unverified |
| F-03 | 241F | Versioned reference assets without cross-client leakage | Present but unverified |
| F-04 | 241F | Optional runtime image matching | Not applicable with reason |
| G-01 | 241G | Deployable worker hosts and trusted transport | Partial |
| G-02 | 241G | Durable dispatch, capacity, fencing and recovery | Present but unverified |
| G-03 | 241G | Assessment-bound schedules and deterministic time behavior | Present but unverified |
| G-04 | 241G | Independent batch children and partial-failure recovery | Present but unverified |
| H-01 | 241H | Trusted output manifest, source provenance and destination | Present but unverified |
| H-02 | 241H | Canonical evidence lifecycle and historical Assessment integrity | Present but unverified |
| H-03 | 241H | Hosted/BYOS upload recovery and objective naming | Present but unverified |
| I-01 | 241I | Canonical shared cards, pills and Artifact header | Partial |
| I-02 | 241I | Honest server read models, filters and realtime scope | Present but unverified |
| I-03 | 241I | Canonical audit, safe diagnostics, exports and notifications | Present but unverified |
| J-01 | 241J | Single Artifact authoring route and governed draft resilience | Partial |
| K-01 | 241K | Four-view operational route without configuration editors | Partial |
| L-01 | 241L | Ten-screen accessibility, responsive behavior and integration | Present but unverified |
| L-02 | 241L | End-to-end acceptance Cases A-G | Present but unverified |
| M-01 | 241M | Safe migrations, packaging, scans, recovery and release | Present but unverified |
| ART-01 | 241J | Pre-configuration overview | Partial |
| ART-02 | 241J | Details | Partial |
| ART-03 | 241J | Builder and selected-step inspector | Partial |
| ART-04 | 241J | Validation & Schedule | Partial |
| ART-05 | 241J | Review & Activate | Partial |
| ART-06 | 241J | Post-configuration overview | Partial |
| OPS-01 | 241K | Overview | Partial |
| OPS-02 | 241K | Collect Artifacts | Partial |
| OPS-03 | 241K | Runs | Partial |
| OPS-04 | 241K | Audit | Partial |

## Requirement traceability

Remediation phases below are engineering ownership assignments, not named staff or claims of completed work.

### B-01: Repository and source boundary

| Field | Record |
| --- | --- |
| Source | Guide sections 2, 21, 24 |
| Current file/type/endpoint/resource | HEAD 3c989e95d346af7a4e138c8df1f24378aad2c98b; feature/tenant-foundation; saved Step241A and delta comparison anchors retained. |
| Tests | Git checkpoint and changed-path inventory, not an execution test. |
| State | Verified |
| Gap / limitation | Remote-tracking comparison was local only; no remote fetch or deployment validation. |
| Proposed fix | Preserve Step240R9 and existing diagnostics; refresh checkpoint at each logical batch. |
| Dependency | None for this documentation batch. |
| Acceptance gate | Current HEAD, branch, staging boundary and dirty state recorded without resetting history. |
| Validation evidence | Baseline lines 9-28 and 30-71; no application edits or tests were performed by that inspection. |
| Remediation owner | 241B implementation; deployment operator assigned when the profile/access is established. |

### B-02: Compatible active toolchain and pinned dependencies

| Field | Record |
| --- | --- |
| Source | Guide sections 4, 9, 23 |
| Current file/type/endpoint/resource | package.json engines.node is >=24.20.0 <25; active Node is v22.12.0. global.json requests SDK 9.0.316; installed SDK list contains 9.0.318 and 10.0.302/303. |
| Tests | Actual resolved SDK/Node and lockfile reconciliation remain to be run. |
| State | Partial |
| Gap / limitation | The active Node version does not satisfy the declared repository range. Resolved SDK and package pins were not established. |
| Proposed fix | Resolve an available exact runtime satisfying repository policy; verify official availability before any installation or version change. Do not lower the engine requirement just to pass. |
| Dependency | Existing version manager; package lock; official version/support verification if a change is required. |
| Acceptance gate | Fresh baseline runs under recorded compatible versions; lockfile is unchanged unless a separate approved dependency batch changes it. |
| Validation evidence | Baseline lines 73-84, 188-196, 287-340 and 478-480. |
| Remediation owner | 241B implementation; deployment operator assigned when the profile/access is established. |

### B-03: Actual test discovery rather than filename counts

| Field | Record |
| --- | --- |
| Source | Guide sections 4, 21-23 |
| Current file/type/endpoint/resource | Arty.Application.Tests.csproj sets EnableDefaultCompileItems=false and includes only Evidence\**\*.cs; the inventory also lists three Artimation application test files. |
| Tests | Inspect evaluated MSBuild Compile items and discovered tests; API, Application and browser tests need separate totals. |
| State | Partial |
| Gap / limitation | The declared Compile list does not cover the listed Artimation application tests; externally imported items have not been evaluated. |
| Proposed fix | Confirm evaluated inclusion. Inspect excluded tests and their current dependencies before narrowly repairing test inclusion; do not enable every legacy test directory blindly. |
| Dependency | B-02; existing .NET test projects and frontend scripts. |
| Acceptance gate | Discovered tests mapped to compiled sources; total, passed, failed, skipped and environment-blocked results recorded separately. |
| Validation evidence | Baseline lines 216-285 and 790-813. This report contains no new test results. |
| Remediation owner | 241B implementation; deployment operator assigned when the profile/access is established. |

### B-04: Complete traceability and inherited-capability reconciliation

| Field | Record |
| --- | --- |
| Source | Guide sections 2-4, 21, 24; inherited P1 capabilities not superseded by the master guide |
| Current file/type/endpoint/resource | No docs/**/Step241*.md register files were found by the scoped baseline search. |
| Tests | Documentation consistency checks only in this batch. |
| State | Partial |
| Gap / limitation | Registers are being established; requirements remain open until their actual gates have evidence. Capped excerpts are not a complete audit. |
| Proposed fix | Create the six master-guide deliverables and retain exact source/phase/gate links; expand only missing implementation excerpts when needed. |
| Dependency | Saved Step241A, previous delta report, master guide, ten references. |
| Acceptance gate | Every required capability has a state, remediation owner phase and evidence limit; historical counts are not promoted to current passes. |
| Validation evidence | Baseline lines 3337-3347; current batch writes documentation only. |
| Remediation owner | 241B implementation; deployment operator assigned when the profile/access is established. |

### C-01: Request target and actor attribution

| Field | Record |
| --- | --- |
| Source | Guide sections 6, 15, 22 |
| Current file/type/endpoint/resource | ArtimationJobEndpoints has RequireCurrentAsync and actor conversion. ArtimationEvidenceEndpoints uses TenantDbContextResolver.CreateAsync; the resolver checks the active target. |
| Tests | Existing ArtimationEndpointContractTests is listed; resolver/request-level executable negative coverage must be reviewed. |
| State | Partial |
| Gap / limitation | Explicit endpoint consistency, attribution and HTTP error behavior need validation. A missing endpoint-local check is not proof of a tenant bypass because the resolver already enforces the target. |
| Proposed fix | Use canonical current-security and resolver authority; add behavior tests for missing context, target mismatch and invalid attribution before adding any new shared abstraction. |
| Dependency | B-03; canonical permission handler and resolver. |
| Acceptance gate | Denied requests never resolve/use a foreign tenant; legitimate direct and delegated paths preserve actor and target separately. |
| Validation evidence | Baseline lines 487-719, 949-1084. The previously proposed 241B.2A helper and tests are absent. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### C-02: Fresh ownership, permissions, grants and entitlements

| Field | Record |
| --- | --- |
| Source | Guide sections 1, 5-7, 15, 22 |
| Current file/type/endpoint/resource | HttpCurrentSecurityContext reads direct-member or delegated authority and relationship/target context; jobs retain coarse Artimation permissions. |
| Tests | Use multiple users, an authorized Provider and an unrelated Provider; add HTTP and worker-time denial cases. |
| State | Partial |
| Gap / limitation | Granular action permissions, Provider IP protection, entitlement checks and revocation at dispatch/commit are not proven by the baseline. |
| Proposed fix | Extend the canonical registry/role bundles and authority services without role-name checks; recheck after preflight, while queued and before sensitive commits. |
| Dependency | Canonical permission, relationship, grant, entitlement and ownership services. |
| Acceptance gate | View/configure/publish/test/collect/cancel/retry/export rights are independently enforced server-side; revocation prevents later side effects. |
| Validation evidence | Baseline lines 512-635 and 949-1052; master guide supplies the new requirements. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### C-03: Arty target to downstream source identity mapping

| Field | Record |
| --- | --- |
| Source | Guide sections 6-7, 22 |
| Current file/type/endpoint/resource | Canonical identity and organization-authority candidates are listed; exact downstream Artimation mapping contracts were not shown. |
| Tests | Two Arty targets with distinct source tenants; same user authorized to both; wrong mapping/cloud/resource denials. |
| State | Present but unverified |
| Gap / limitation | An Arty organization GUID must not be mistaken for an external Entra tenant GUID. |
| Proposed fix | Resolve authorized target/service/cloud/resource mappings through existing registries; preserve Provider-owned definition applicability. |
| Dependency | Identity/integration registry; C-02. |
| Acceptance gate | Trusted service context independently verifies the intended source; source provenance is not taken solely from a script field or filename. |
| Validation evidence | Baseline lines 1103-1127 and 949-1052; implementation excerpts remain incomplete. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### C-04: Three identities and attended delegated collection

| Field | Record |
| --- | --- |
| Source | Guide section 7 |
| Current file/type/endpoint/resource | API declares Microsoft.Identity.Web 4.14.2 and Microsoft.Identity.Client 4.87.0; API and browser authentication wiring exists. |
| Tests | Real delegated acquisition smoke when an authorized environment is available; wrong audience/issuer, insufficient consent and interaction-required cases. |
| State | Partial |
| Gap / limitation | Sign-in wiring does not demonstrate downstream delegated acquisition or a usable Microsoft portal browser session. |
| Proposed fix | Keep Arty actor, downstream collection principal and runner workload identity distinct. Use the supported canonical acquisition stack and safe readiness reasons. |
| Dependency | Target mapping; supported delegated acquisition; consent and service access. |
| Acceptance gate | Attended collection uses the selected authorized principal for the correct target/service without forwarding an Arty token as a service token. |
| Validation evidence | Baseline lines 113-127, 834-887 and 3290-3329; no live acquisition was run. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### C-05: Background authorization lifecycle and explicit alternatives

| Field | Record |
| --- | --- |
| Source | Guide section 7 and sections 14, 22 |
| Current file/type/endpoint/resource | No protected durable delegated-cache or background-authorization evidence was captured. |
| Tests | Named-owner revocation, expiry, interaction recovery and no-interactive-user execution; distinguish blocked from successful cases. |
| State | Present but unverified |
| Gap / limitation | Schedules cannot assume the live browser token remains usable. Tool installation does not prove cache or credential deployment. |
| Proposed fix | Implement supported durable protected authorization ownership/recovery; retain existing explicitly approved service-account capability only under policy and explicit choice. |
| Dependency | C-03/C-04; protected distributed cache; secret/key lifecycle; 241G. |
| Acceptance gate | No silent identity fallback or MFA bypass; unavailable background authorization blocks safely and notifies the authorized owner. |
| Validation evidence | Baseline evidence does not establish this capability; guide sections 7 and 14 remain the acceptance authority. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### C-06: One Assessment-first preflight and collection command

| Field | Record |
| --- | --- |
| Source | Guide sections 1, 12, 17-18 |
| Current file/type/endpoint/resource | AssessmentArtimationController, AssessmentArtimationService and Artifact automation models are listed. |
| Tests | HTTP/service tests across two Assessments in A and one in B; stale preflight, wrong requirement, closed Assessment and duplicate submit. |
| State | Present but unverified |
| Gap / limitation | The new mandatory Assessment-bound command and eligible selection rules are not established by filenames. |
| Proposed fix | One preflight/submit service for operations, Artifact and Assessment shortcuts; bind exact requirements/versions and explicitly handle exclusions. |
| Dependency | C-02/C-03; canonical Artifact/Assessment eligibility; 241H. |
| Acceptance gate | No production collection without a valid target Assessment; Test Runs remain explicitly non-authoritative. |
| Validation evidence | Baseline lines 724-785 and 3140-3153; no current implementation or behavior result proves the revised command. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### C-07: Immutable binding consistency at sensitive boundaries

| Field | Record |
| --- | --- |
| Source | Guide sections 5-8, 12-13 |
| Current file/type/endpoint/resource | ExecutionBinding, Job, Attempt, lease and evidence services/model/history files are present. |
| Tests | Tampered actor/target/Assessment/version/destination, stale grant and late completion tests. |
| State | Present but unverified |
| Gap / limitation | Existing snapshots do not establish continuing authority after revocation or full new Assessment/source binding. |
| Proposed fix | Validate binding/job/attempt/lease/activation/source/database/storage/Assessment consistency; preserve historical unknowns rather than fabricate IDs. |
| Dependency | C-01 through C-06; 241G/241H. |
| Acceptance gate | Every sensitive dispatch and evidence commit uses a fresh authorized scope and exact immutable target. |
| Validation evidence | Baseline lines 730-760 and 1480-1862; history excerpts are partly capped. |
| Remediation owner | 241C implementation; deployment operator assigned when the profile/access is established. |

### D-01: Versioned workflow compiler and legacy compatibility

| Field | Record |
| --- | --- |
| Source | Guide sections 5, 10, 20 |
| Current file/type/endpoint/resource | ArtimationGovernanceModels, GovernanceRules, Fingerprint, RecipeTenantService and published-version history are present. |
| Tests | Compile/reject matrix and old sequential recipe fixtures with unchanged fingerprints. |
| State | Present but unverified |
| Gap / limitation | Typed graph compilation and explicit compatibility for current published sequential recipes were not verified. |
| Proposed fix | Extend the existing engine with schema-versioned plans and a tested compatibility adapter; never rewrite historical JSON/fingerprints in place. |
| Dependency | C-02; action/script/validator version authority. |
| Acceptance gate | Unsupported plan/protocol versions fail closed; existing recipes retain meaning. |
| Validation evidence | Baseline lines 737-750, 769-789 and 1635-1738. |
| Remediation owner | 241D implementation; deployment operator assigned when the profile/access is established. |

### D-02: Server-owned action catalog and locked boundaries

| Field | Record |
| --- | --- |
| Source | Guide sections 3, 10-11, 17 |
| Current file/type/endpoint/resource | WebRunnerContracts/Rules and WindowsRunnerContracts/Rules are present; no complete typed catalog excerpt was captured. |
| Tests | Unsupported action/runner, schema, permission, output and system-stage tampering cases. |
| State | Present but unverified |
| Gap / limitation | Requested categories and enabled-capability truth need a server-owned catalog rather than UI constants. |
| Proposed fix | Version Browser, Script, Graph/API, Data, Validation, Logic and Evidence actions; context/auth/evidence commit remain system-managed. |
| Dependency | D-01; C authority; 241E/241F runtime capabilities. |
| Acceptance gate | GUI/runner/publication share the catalog; tokens cannot become ordinary variables; collection is read-only unless explicit mutation authority exists. |
| Validation evidence | Baseline lines 755-789; guide sections 10 and 17 provide the required catalog scope. |
| Remediation owner | 241D implementation; deployment operator assigned when the profile/access is established. |

### D-03: Bounded control flow, retries and fallback semantics

| Field | Record |
| --- | --- |
| Source | Guide section 10 |
| Current file/type/endpoint/resource | Orchestration models and retry/job services exist; graph node execution coverage is not demonstrated. |
| Tests | Conditions/switch, ordered fallback, valid empty output, bounded loops, parallel joins, human-review suspension and retry budget exhaustion. |
| State | Present but unverified |
| Gap / limitation | A successful process/HTTP result is not output validity; security denial must never enter a weaker fallback. |
| Proposed fix | Implement deterministic typed edges, durable node state, bounded For Each/Repeat Until, isolated branch outputs and total attempt/time/output budgets. |
| Dependency | D-01/D-02; 241G durable progress; 241H output contracts. |
| Acceptance gate | First Valid Output requires complete declared evidence; no unbounded cycles, retry storms or concealed required-output failures. |
| Validation evidence | Baseline lists orchestration types/tests at lines 785-809 but does not show the requested graph implementation. |
| Remediation owner | 241D implementation; deployment operator assigned when the profile/access is established. |

### E-01: Governed script versions and safe draft testing

| Field | Record |
| --- | --- |
| Source | Guide sections 5, 10-11, 17 |
| Current file/type/endpoint/resource | SafeWindowsRunner and Windows rules/policy files exist. They do not by themselves prove safe arbitrary .ps1 execution. |
| Tests | Published and sealed-draft snapshots; typed/metacharacter parameters; hash/module/engine mismatch; Provider source visibility. |
| State | Present but unverified |
| Gap / limitation | Governed custom script authoring/version APIs and sealed test execution need verification/completion. |
| Proposed fix | Support paste, .ps1 upload and authorized reuse within Artifact Builder; safe invocation, exact immutable hashes and dependency manifests. |
| Dependency | C authority; D compiler/catalog; OS isolation. |
| Acceptance gate | Test Step/Run executes the shown sealed revision; no command-string concatenation or trusted evidence from an unpromoted preview. |
| Validation evidence | Baseline lines 171-186, 758-761 and 807-813; no custom-script runtime proof. |
| Remediation owner | 241E implementation; deployment operator assigned when the profile/access is established. |

### E-02: OS-isolated PowerShell attempt runtime

| Field | Record |
| --- | --- |
| Source | Guide sections 8-9, 11, 22 |
| Current file/type/endpoint/resource | Windows runner project is a library project with a shared application reference; worker/sandbox hosting is not established. |
| Tests | Concurrent A/B scripts, process-tree termination, profile/cache leakage, reparse traversal, output quotas and redacted stream capture. |
| State | Present but unverified |
| Gap / limitation | Separate directory names or PowerShell execution policy are not the required isolation boundary. |
| Proposed fix | Provide threat-model-appropriate OS isolation, typed invocation, fixed approved engine/modules, separated input/work/output/diagnostic paths and cleanup. |
| Dependency | 241G trusted worker host and egress; protected execution authorization. |
| Acceptance gate | No API-process execution, host credentials, unrelated mounts/caches or residual output reuse; cancellation/timeout terminates the owned process tree. |
| Validation evidence | Baseline lines 171-186, 753-761 and 3331-3335; deployment state not established. |
| Remediation owner | 241E implementation; deployment operator assigned when the profile/access is established. |

### E-03: Exact script output bytes and safe previews

| Field | Record |
| --- | --- |
| Source | Guide sections 10-11, 22 Case A |
| Current file/type/endpoint/resource | Canonical evidence/output contracts and Artifact services exist; the actual Entra export script/sample are not contained in this baseline. |
| Tests | Byte-exact CSV shape, column order, delimiter/encoding; formula/HTML-safe preview without altering originals; valid zero-record dataset. |
| State | Present but unverified |
| Gap / limitation | The end-to-end exact-export acceptance input and execution result are not yet recorded. |
| Proposed fix | Register declared outputs only; preserve bytes unless an explicit transformation is configured; obtain the authorized sample from existing sources when executing Case A. |
| Dependency | E-01/E-02; H trusted storage and output contracts. |
| Acceptance gate | Original CSV byte/content requirements survive collection, quarantine and exact-version association; diagnostics remain separate. |
| Validation evidence | Master guide sections 11 and 22 Case A; baseline provides no live export evidence. |
| Remediation owner | 241E implementation; deployment operator assigned when the profile/access is established. |

### F-01: Playwright execution and governed browser actions

| Field | Record |
| --- | --- |
| Source | Guide sections 8-11, 22 |
| Current file/type/endpoint/resource | PlaywrightWebRunner, WebRunnerNetworkPolicy and Chromium/runtime/rules tests are listed; .NET Playwright is declared at 1.61.0. |
| Tests | Real Navigate/Click/Fill/Select/Scroll/Wait/extraction/screenshot/download; frames/popups/WSS/DNS/TLS and cancellation. |
| State | Present but unverified |
| Gap / limitation | Action completeness, controlled download/upload, matching Chromium installation and runtime behavior require proof. |
| Proposed fix | Extend the existing Playwright runner; version actions, listener-before-trigger downloads, bounded locators/waits and target-attempt output validation. |
| Dependency | D catalog; C browser authorization; G runtime/network. |
| Acceptance gate | Real-browser tests and deployment dependencies pass; private-network access uses an explicit private profile, never a global bypass. |
| Validation evidence | Baseline lines 150-169 and 755-807; no tests executed in this report. |
| Remediation owner | 241F implementation; deployment operator assigned when the profile/access is established. |

### F-02: Controlled Visual Recorder transport

| Field | Record |
| --- | --- |
| Source | Guide sections 8-11, 17, 22 |
| Current file/type/endpoint/resource | No live recorder transport or record/replay evidence was captured in this baseline. |
| Tests | Authenticated start/stop, safe element selection, redaction, replay, disconnect and cleanup across two targets. |
| State | Present but unverified |
| Gap / limitation | A preview window or sample steps would not meet the real controlled-browser requirement. |
| Proposed fix | Add real authorized recorder control transport and convert safe recorded events into typed editable nodes within Artifact Builder. |
| Dependency | C authorization; D catalog; F-01; G trusted transport. |
| Acceptance gate | Passwords/tokens/MFA never enter recipes; browser state is secret and target-scoped; record/replay is demonstrated. |
| Validation evidence | Master guide section 11; baseline does not establish an implemented recorder. |
| Remediation owner | 241F implementation; deployment operator assigned when the profile/access is established. |

### F-03: Versioned reference assets without cross-client leakage

| Field | Record |
| --- | --- |
| Source | Guide section 11 and 17 |
| Current file/type/endpoint/resource | Governed rich-text/reference and storage candidates exist; exact Artimation reference-asset linkage is unverified. |
| Tests | Upload/paste/capture, annotations and versioning; Client A image cannot appear for B through a reusable Provider recipe. |
| State | Present but unverified |
| Gap / limitation | Human reference images are required but must not automatically become evidence or shared client content. |
| Proposed fix | Reuse canonical governed assets with target restrictions and explicit sanitized-copy approval. |
| Dependency | C ownership; H storage/lifecycle; shared governed editor. |
| Acceptance gate | Versioned references remain correctly scoped; only independently validated output becomes evidence. |
| Validation evidence | Baseline lines 3133-3147; master guide section 11. |
| Remediation owner | 241F implementation; deployment operator assigned when the profile/access is established. |

### F-04: Optional runtime image matching

| Field | Record |
| --- | --- |
| Source | Guide section 11 |
| Current file/type/endpoint/resource | Runtime image matching is explicitly optional future capability, not a required implemented feature. |
| Tests | No release pass claimed; future implementation needs confidence/ambiguity/search/fallback tests. |
| State | Not applicable with reason |
| Gap / limitation | Not mandatory for this buildout; a thumbnail cannot imply working runtime matching. |
| Proposed fix | Keep disabled/not offered unless a later explicit capability decision authorizes and validates it. |
| Dependency | Future capability decision only. |
| Acceptance gate | No enabled or working claim appears in the GUI for an unavailable optional feature. |
| Validation evidence | Guide lines 447-454. |
| Remediation owner | 241F implementation; deployment operator assigned when the profile/access is established. |

### G-01: Deployable worker hosts and trusted transport

| Field | Record |
| --- | --- |
| Source | Guide sections 8-9, 20, 22 |
| Current file/type/endpoint/resource | API registers registry/capacity/dispatcher services; Web/Windows projects shown are libraries. Scoped deployment-file inventory contains architecture docs and development compose. |
| Tests | Real authenticated worker start/health/claim/result flow, tamper/replay/wrong-runner/expiry/revocation cases. |
| State | Partial |
| Gap / limitation | Service registration and runner libraries do not establish executable workers, deployment packaging or authenticated transport. |
| Proposed fix | Complete worker hosting, options validation, compatible protocol, protected dispatch/result transport, workload identity and deployment artifacts. |
| Dependency | C authorization; D plan; E/F engines; infrastructure access. |
| Acceptance gate | Source, packaged, deployed and live-tested stages each have distinct evidence; GUIDs/hashes are not treated as transport authentication. |
| Validation evidence | Baseline lines 150-186, 834-947 and 3331-3335. Program excerpt is capped. |
| Remediation owner | 241G implementation; deployment operator assigned when the profile/access is established. |

### G-02: Durable dispatch, capacity, fencing and recovery

| Field | Record |
| --- | --- |
| Source | Guide sections 8, 12, 14, 20, 22 |
| Current file/type/endpoint/resource | DispatcherTenantService, RunnerRegistryService, CapacityLeaseService and job/attempt/history persistence are present. |
| Tests | Real-provider contention across tenant databases/app instances; lease expiry/replacement; duplicate delivery, crash, cancellation and late completion. |
| State | Present but unverified |
| Gap / limitation | Live distributed behavior and control-plane/tenant partial-commit recovery are not proven. |
| Proposed fix | Preserve distributed leases; extend idempotent outbox/inbox/reconciliation where established rather than use process-local semaphores. |
| Dependency | Real database provider; trusted worker host; C fresh authority. |
| Acceptance gate | One accepted attempt retains authority; expired/replayed/cancelled work cannot commit; crash recovery leaves reconcilable durable state. |
| Validation evidence | Baseline lines 727-760, 1129-1187 and 1740-1862. |
| Remediation owner | 241G implementation; deployment operator assigned when the profile/access is established. |

### G-03: Assessment-bound schedules and deterministic time behavior

| Field | Record |
| --- | --- |
| Source | Guide sections 7, 14, 20, 22 |
| Current file/type/endpoint/resource | Existing calendar recurrence and Compliance scheduled-worker candidates are listed; no Artimation schedule implementation is proven. |
| Tests | Named owner, DST gaps/repeats, missed/duplicate fires, overlap, windows, closed Assessment, revoked authorization and schedule changes during execution. |
| State | Present but unverified |
| Gap / limitation | Need target-specific approved versions, selected Assessment and authorization owner; schedule templates are not activations. |
| Proposed fix | Reuse existing durable recurrence/worker authority where appropriate; explicit timezone/DST/misfire policies and next-occurrence preview. |
| Dependency | C-05/C-06; D retry budgets; G-01/G-02. |
| Acceptance gate | Schedules never run as whoever is logged in or silently change identity/Assessment; blocked capability remains visible. |
| Validation evidence | Baseline lines 1103-1127; no scheduled Artimation runtime result. |
| Remediation owner | 241G implementation; deployment operator assigned when the profile/access is established. |

### G-04: Independent batch children and partial-failure recovery

| Field | Record |
| --- | --- |
| Source | Guide sections 6, 12, 14, 22 |
| Current file/type/endpoint/resource | Job idempotency and orchestration types exist; new assessed batch coordination is not demonstrated. |
| Tests | Repeated submit, duplicate delivery, partial exclusion, per-child failure and cross-target Provider fanout. |
| State | Present but unverified |
| Gap / limitation | Batch selection must not merge unrelated Artifacts into a shared execution/session. |
| Proposed fix | Use one target/Assessment per submitted child contract, normally one Artifact per run; allow only explicitly declared validated multi-output recipes. |
| Dependency | C-06; G-02; H output identity. |
| Acceptance gate | Repeated requests return existing authority without duplicate evidence; a Provider coordination record cannot broaden child scopes. |
| Validation evidence | Baseline lines 730-752 and 785-798; new batch behavior comes from guide section 12. |
| Remediation owner | 241G implementation; deployment operator assigned when the profile/access is established. |

### H-01: Trusted output manifest, source provenance and destination

| Field | Record |
| --- | --- |
| Source | Guide sections 6, 8, 12-13 |
| Current file/type/endpoint/resource | EvidenceMaterializationTenantService, output/manifest contracts and authority-aware object storage are present. |
| Tests | Wrong target/storage/output reference, tampered hash/version/lease, undeclared/oversized output and late result. |
| State | Present but unverified |
| Gap / limitation | Exact new Assessment/source/action/script provenance and trusted commit-time validation need proof. |
| Proposed fix | Only orchestrator/storage authority resolves destinations; independently verify hashes and exact output/attempt/Assessment bindings. |
| Dependency | C authority; D output contracts; G fencing. |
| Acceptance gate | No bytes retained in an unverified destination; byte integrity and source provenance are separate claims. |
| Validation evidence | Baseline lines 733-750, 869-887 and 1511-1633. |
| Remediation owner | 241H implementation; deployment operator assigned when the profile/access is established. |

### H-02: Canonical evidence lifecycle and historical Assessment integrity

| Field | Record |
| --- | --- |
| Source | Guide sections 5, 12-13, 20, 22 |
| Current file/type/endpoint/resource | Artifact quarantine, evidence/history and Assessment integration candidates exist. |
| Tests | Collected/validated/quarantined/released/approved/finalized/associated states; Assessment 1 versus 2; immutable finalized package references. |
| State | Present but unverified |
| Gap / limitation | A run success or preview must not become a satisfied requirement before canonical trust conditions. |
| Proposed fix | Reuse existing Artifact QA/finalization and exact-version association services; new collection creates a new immutable version without changing old snapshots. |
| Dependency | H-01; Artifact lifecycle; Assessment requirements. |
| Acceptance gate | Only eligible canonical evidence satisfies the exact selected requirements; Test Runs cannot silently promote output. |
| Validation evidence | Baseline lines 1450-1478, 1511-1633 and 1864-1937. |
| Remediation owner | 241H implementation; deployment operator assigned when the profile/access is established. |

### H-03: Hosted/BYOS upload recovery and objective naming

| Field | Record |
| --- | --- |
| Source | Guide section 13 and 20 |
| Current file/type/endpoint/resource | AuthorityAwareArtifactObjectStorage, Remote/Disabled backends and target authority candidates are listed. |
| Tests | Narrow session expiry/attempt scope, duplicate completion, scanner outage, database failure after upload, orphan bytes and identical names across A/B. |
| State | Present but unverified |
| Gap / limitation | Neither live storage/BYOS access nor idempotent end-to-end association/name allocation is established. |
| Proposed fix | Complete trusted upload/reconciliation and atomic Objective-derived suffix allocation; preserve exact immutable namespace identity separately from display names. |
| Dependency | Storage profile and credentials; G recovery; H lifecycle. |
| Acceptance gate | One authoritative accepted output version; -2/-3 collision allocation is atomic in its target/Assessment namespace; no arbitrary script-selected object key. |
| Validation evidence | Baseline lines 1103-1127 and 834-887; no storage smoke was run. |
| Remediation owner | 241H implementation; deployment operator assigned when the profile/access is established. |

### I-01: Canonical shared cards, pills and Artifact header

| Field | Record |
| --- | --- |
| Source | Guide sections 1, 3, 16 and Appendix A |
| Current file/type/endpoint/resource | ComplianceOperationsInventoryMetricCard and InventoryAreaChrome source is supplied; Artifact workspace navigation/header and production theme are identified. |
| Tests | Existing Inventory regression plus selected/hover/focus/click behavior and two authorized header quick views. |
| State | Partial |
| Gap / limitation | Reusable extraction and new consumers are unimplemented/unverified; static references do not prove interactions. |
| Proposed fix | Extract/reuse the actual card/pill primitives with compatibility; no page-local style clones. Preserve Artifact toolbar, one metadata strip and canonical publication chip. |
| Dependency | Existing production theme and components; C capabilities. |
| Acceptance gate | All consumers retain exact visual/interaction behavior; metric clicks filter/navigate, never run/pause. |
| Validation evidence | Baseline lines 2109-2858, 2860-3123 and 3188-3329. |
| Remediation owner | 241I implementation; deployment operator assigned when the profile/access is established. |

### I-02: Honest server read models, filters and realtime scope

| Field | Record |
| --- | --- |
| Source | Guide sections 12, 15, 18-19 |
| Current file/type/endpoint/resource | ArtimationWorkspaceReadService, API clients and legacy workspace models are listed. |
| Tests | Full-dataset totals versus current-page rows; authorized selectors; pagination/sort; target switch, stale response and subscription/export denial. |
| State | Present but unverified |
| Gap / limitation | Ten revised screen contracts, real readiness and separate record/file/version/association metrics are not proven. |
| Proposed fix | Add bounded authorized projections/as-of metadata/reason codes/allowed actions; use canonical error/concurrency/client contracts and bounded polling or approved realtime. |
| Dependency | C capability/Assessment preflight; G/H durable state. |
| Acceptance gate | No fabricated baselines, cross-target rows/counts, N+1 tenant scans or stale data portrayed as healthy. |
| Validation evidence | Baseline lines 763-784 and 3135-3179; master guide sections 15/18/19. |
| Remediation owner | 241I implementation; deployment operator assigned when the profile/access is established. |

### I-03: Canonical audit, safe diagnostics, exports and notifications

| Field | Record |
| --- | --- |
| Source | Guide sections 6, 13, 15, 18-19 |
| Current file/type/endpoint/resource | ArtimationAuditEvent and append-only history exist; canonical notification/audit/export integrations require expansion. |
| Tests | Organization-scoped audit/count/search/export; field-level Provider IP protection; export auditing; deduplicated authorized notifications. |
| State | Present but unverified |
| Gap / limitation | Operational audit/export must not become a parallel mutable log or leak recipe bodies, evidence or credentials. |
| Proposed fix | Project the canonical event stream with actor/emitter distinction and immutable lineage; bound/redact diagnostics and enforce independent view/download/export rights. |
| Dependency | C permissions; H provenance; existing audit/notification infrastructure. |
| Acceptance gate | No edit/delete audit controls; exports honor scope/filters/fields and are audited; logs/recordings are governed data. |
| Validation evidence | Baseline lines 1506-1508 and 1702-1714; exact audit projection behavior not shown. |
| Remediation owner | 241I implementation; deployment operator assigned when the profile/access is established. |

### J-01: Single Artifact authoring route and governed draft resilience

| Field | Record |
| --- | --- |
| Source | Guide sections 1, 5, 15-17, 19 |
| Current file/type/endpoint/resource | ArtifactAutomationExperience, Panel, Management and Dashboard exist alongside legacy ArtimationAutomationWorkspacePage. |
| Tests | No hidden second builder through legacy URL; owner rights, sealed test fingerprint invalidation, autosave conflict/recovery and target switch. |
| State | Partial |
| Gap / limitation | Existing multiple source surfaces must be reconciled to the one authoring placement, not multiplied. |
| Proposed fix | Embed the complete four-stage authoring workflow under Artifact > Automation; redirect aliases; reuse governed rich text, edit leases and authority-keyed recovery. |
| Dependency | C/D/E/F/I. |
| Acceptance gate | Exactly four stages above changing panels; no per-step connection creation; lossless authorized draft behavior. |
| Validation evidence | Baseline lines 763-768 and 3125-3179; details excerpts are capped. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### K-01: Four-view operational route without configuration editors

| Field | Record |
| --- | --- |
| Source | Guide sections 1, 3, 15-18 |
| Current file/type/endpoint/resource | Legacy ArtimationWorkspacePage and automation page/API clients are present. |
| Tests | Canonical routes, permissions, sibling sidebar preservation, four pills and authoring deep links. |
| State | Partial |
| Gap / limitation | Revised operational-only contract is not established by the existing pages. |
| Proposed fix | Implement only Overview, Collect Artifacts, Runs and Audit; no recipe/script/connection/schedule/runner editors or filtered-subset primary nav. |
| Dependency | C/G/H/I; J authoring deep links. |
| Acceptance gate | Operational detail is read-only except independently authorized run/pause actions; every configuration edit returns to Artifact authoring. |
| Validation evidence | Baseline lines 763-768 and 3125-3179. |
| Remediation owner | 241K implementation; deployment operator assigned when the profile/access is established. |

### L-01: Ten-screen accessibility, responsive behavior and integration

| Field | Record |
| --- | --- |
| Source | Guide sections 16-19, 22 and Appendix A |
| Current file/type/endpoint/resource | Ten attached references control layout; Inventory primitives and real-browser configuration are available. |
| Tests | Ten screen records; 1366x768, 1440x900, 1920x1080, 2560x1440, split/tablet/mobile, long labels and 200% zoom. |
| State | Present but unverified |
| Gap / limitation | No Step241 GUI implementation screenshots or behavior tests are present in this baseline. |
| Proposed fix | Test production theme/shell, sticky stepper, collapsing panes and click/keyboard alternatives to drag; use deterministic correctly scoped data and all explicit corrections. |
| Dependency | 241I/J/K plus runtime APIs. |
| Acceptance gate | All ten screens pass visible and executable interaction gates without shrinking away failures or approving synthetic runtime claims. |
| Validation evidence | Guide sections 16-18 and 22; baseline Chromium config lines 375-475 is infrastructure evidence only. |
| Remediation owner | 241L implementation; deployment operator assigned when the profile/access is established. |

### L-02: End-to-end acceptance Cases A-G

| Field | Record |
| --- | --- |
| Source | Guide section 22 |
| Current file/type/endpoint/resource | Existing runner/service/test foundation; no live Case A-G results captured. |
| Tests | A exact Entra CSV; B browser; C valid fallback; D Provider/two clients; E Assessment integrity; F background authorization; G recovery/no duplicates. |
| State | Present but unverified |
| Gap / limitation | Compilation, mocked clients and screenshot existence do not satisfy the end-to-end matrix. |
| Proposed fix | Execute the named cases with authorized nonproduction identities and real provider/storage/worker where available; record unavailable gates distinctly. |
| Dependency | All implementation phases C-K; representative data and live access. |
| Acceptance gate | Prove source identity, target isolation and exact historical associations across all seven cases; blocked interaction is not unattended success. |
| Validation evidence | Guide lines 930-953; no fresh test execution in baseline lines 1-7. |
| Remediation owner | 241L implementation; deployment operator assigned when the profile/access is established. |

### M-01: Safe migrations, packaging, scans, recovery and release

| Field | Record |
| --- | --- |
| Source | Guide sections 9, 20-23 |
| Current file/type/endpoint/resource | net9.0 projects, Step176 migrations/history and three deployment/documentation candidates are listed. |
| Tests | Real-provider constraints/rollout, representative old/new tenant migrations, scans/SBOM/license/support checks, restore/rollback and live profile acceptance. |
| State | Present but unverified |
| Gap / limitation | Installed tools, libraries and migration files do not prove deployed or production-ready capability; licenses/vulnerabilities/support status remain unchecked. |
| Proposed fix | Use additive migrations and compatible API/worker/UI rollout; preserve unknown legacy Assessment context; gate each supported profile and record evidence per tenant. |
| Dependency | C-L completion; infrastructure access; backups; official dependency verification. |
| Acceptance gate | No blind all-tenant migration, destructive evidence rollback or unsupported release claim; exact next roadmap item comes from the roadmap, not invention. |
| Validation evidence | Baseline lines 86-285, 2098-2107 and 3331-3347. |
| Remediation owner | 241M implementation; deployment operator assigned when the profile/access is established. |

### ART-01: Pre-configuration overview

| Field | Record |
| --- | --- |
| Source | Guide section 17, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 09_30_15 AM-1(1).png |
| Current file/type/endpoint/resource | Artifact Automation components and models exist, but this screen's complete revised implementation was not inspected. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | Replace Integration Connection with Execution Identity / Authorization Readiness; no green ready state without validation. |
| Proposed fix | Setup summary; four-stage roadmap; Configure Automation stays in the Artifact; authorization readiness is informational and truthful. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Setup summary; four-stage roadmap; Configure Automation stays in the Artifact; authorization readiness is informational and truthful. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### ART-02: Details

| Field | Record |
| --- | --- |
| Source | Guide section 17, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 09_30_24 AM-4(1).png |
| Current file/type/endpoint/resource | Artifact Automation components and models exist, but this screen's complete revised implementation was not inspected. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | No credential textbox or per-step connection selector; reusable definition must not capture the current client's execution identity. |
| Proposed fix | Name, governed description, source registry, Script/Browser/Graph API/Hybrid strategy, outputs, scope, notes/tags and exact mappings. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Name, governed description, source registry, Script/Browser/Graph API/Hybrid strategy, outputs, scope, notes/tags and exact mappings. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### ART-03: Builder and selected-step inspector

| Field | Record |
| --- | --- |
| Source | Guide section 17, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 09_30_23 AM-3(1).png |
| Current file/type/endpoint/resource | Artifact Automation components and models exist, but this screen's complete revised implementation was not inspected. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | Context/auth/evidence commit are locked boundaries; no exposed token variable, shared output path or ambiguous Continue On Success toggle. |
| Proposed fix | One searchable catalog, ordered workflow, selected-node inspector and collapsible Help; stable IDs; Add/Move and keyboard/drag alternatives; script and recorder flows. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | One searchable catalog, ordered workflow, selected-node inspector and collapsible Help; stable IDs; Add/Move and keyboard/drag alternatives; script and recorder flows. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### ART-04: Validation & Schedule

| Field | Record |
| --- | --- |
| Source | Guide section 17, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 09_30_15 AM-2(1).png |
| Current file/type/endpoint/resource | Artifact Automation components and models exist, but this screen's complete revised implementation was not inspected. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | JSON properties/schema instead of CSV headers for JSON; QA means Artifact lifecycle; background authorization and DST cannot be assumed. |
| Proposed fix | Output-type-specific validation, real test fingerprint/results, Manual/Scheduled configuration, timezone/window and named authorization owner/Assessment. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Output-type-specific validation, real test fingerprint/results, Manual/Scheduled configuration, timezone/window and named authorization owner/Assessment. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### ART-05: Review & Activate

| Field | Record |
| --- | --- |
| Source | Guide section 17, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 09_30_25 AM-5(1).png |
| Current file/type/endpoint/resource | Artifact Automation components and models exist, but this screen's complete revised implementation was not inspected. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | Activation is not collection, Artifact publication or evidence approval; stale tests/authorization block activation. |
| Proposed fix | One versioned summary with edit links, exact scope/Assessment, output/validation/schedule/test gates, mappings and authoritative activation checks. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | One versioned summary with edit links, exact scope/Assessment, output/validation/schedule/test gates, mappings and authoritative activation checks. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### ART-06: Post-configuration overview

| Field | Record |
| --- | --- |
| Source | Guide section 17, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 09_30_25 AM-6(1).png |
| Current file/type/endpoint/resource | Artifact Automation components and models exist, but this screen's complete revised implementation was not inspected. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | No implication that enabled automation is currently executing; production Run requires Assessment selection/confirmation; distinguish Test Runs. |
| Proposed fix | Active/Paused/Blocked configuration state; version, identity/readiness, schedule, validation, last/next collection, evidence freshness and recent runs. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Active/Paused/Blocked configuration state; version, identity/readiness, schedule, validation, last/next collection, evidence freshness and recent runs. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241J implementation; deployment operator assigned when the profile/access is established. |

### OPS-01: Overview

| Field | Record |
| --- | --- |
| Source | Guide section 18, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 10_20_35 AM-1(1).png |
| Current file/type/endpoint/resource | Legacy Artimation workspace/read/API files exist; this operational-only screen contract is not proven. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | Tall Inventory card primitive, not compact horizontal approximations; card clicks filter/navigate; framework names are not Assessment names. |
| Proposed fix | Six canonical metric cards; Collection Readiness, Needs Attention, Upcoming Collections and Recent Activity with scope/as-of and real Assessment data. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Six canonical metric cards; Collection Readiness, Needs Attention, Upcoming Collections and Recent Activity with scope/as-of and real Assessment data. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241K implementation; deployment operator assigned when the profile/access is established. |

### OPS-02: Collect Artifacts

| Field | Record |
| --- | --- |
| Source | Guide section 18, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 10_20_36 AM-2(1).png |
| Current file/type/endpoint/resource | Legacy Artimation workspace/read/API files exist; this operational-only screen contract is not proven. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | No arbitrary-user impersonation dropdown; Needs Collection is not inherently not-ready; no builder or configuration controls in review. |
| Proposed fix | Select authorized target Assessment first; eligible Artifact selection independent from row detail; page/filter selection semantics; collapsible review; canonical preflight/submit. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Select authorized target Assessment first; eligible Artifact selection independent from row detail; page/filter selection semantics; collapsible review; canonical preflight/submit. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241K implementation; deployment operator assigned when the profile/access is established. |

### OPS-03: Runs

| Field | Record |
| --- | --- |
| Source | Guide section 18, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 10_20_37 AM-3(1).png |
| Current file/type/endpoint/resource | Legacy Artimation workspace/read/API files exist; this operational-only screen contract is not proven. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | Use the same pills, not underline navigation; Re-run for successful completion, Retry only for eligible failure; separate records/files/versions/associations. |
| Proposed fix | Four canonical cards; server-backed filters/history; collapsible read-only detail with immutable identity, timeline, diagnostics, outputs and authorized actions. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Four canonical cards; server-backed filters/history; collapsible read-only detail with immutable identity, timeline, diagnostics, outputs and authorized actions. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241K implementation; deployment operator assigned when the profile/access is established. |

### OPS-04: Audit

| Field | Record |
| --- | --- |
| Source | Guide section 18, section 16, Appendix A; reference ChatGPT Image Oct 1, 2026, 10_20_37 AM-4(1).png |
| Current file/type/endpoint/resource | Legacy Artimation workspace/read/API files exist; this operational-only screen contract is not proven. |
| Tests | Real API/permission interaction tests and production-themed visual acceptance across the guide's viewport matrix. |
| State | Partial |
| Gap / limitation | No All Targets or other-client rows in Organization scope; distinguish initiating actor from scheduler/runner emitter; no edit/delete event control. |
| Proposed fix | Canonical append-only audit projections, scoped cards/filters, safe event detail/lineage and independently authorized audited export. |
| Dependency | 241C-H runtime/authority; 241I read models/shared primitives; no simulated data as production. |
| Acceptance gate | Canonical append-only audit projections, scoped cards/filters, safe event detail/lineage and independently authorized audited export. Apply all section 3 corrections. |
| Validation evidence | Reference attachment accepted as design input, not as implementation evidence. Step241B baseline ran no GUI tests. |
| Remediation owner | 241K implementation; deployment operator assigned when the profile/access is established. |

## Next baseline gates

241B.3 must establish compatible active toolchain versions, evaluated test inclusion, fresh test results and migration-model status. Resolve the Node mismatch and test discovery before treating totals as a baseline. Keep live delegated authentication, worker deployment, sandbox and storage gates open until demonstrated.

No requirement above is approved solely by a source token, build success, screenshot existence or an old test total.
