# Step 241 Decision and Screenshot Register

Control: master guide revision 1 October 2026, latest explicit product decisions, canonical Arty architecture, current source evidence, then visual references. Older instructions retain only capabilities not explicitly superseded.

## Controlling decisions

| ID | Decision | Implementation rule | Source |
| --- | --- | --- | --- |
| DEC-01 | Preserve Step176 and completed Step241A | Keep engine/domain objects, historical versions, current repository and existing Step240R9 work; no reset or second engine. | Guide sections 1-2, 5, 21 |
| DEC-02 | One Artifact authoring surface | All configuration, scripts, workflow, validation, retry/fallback, schedules and activation stay at Artifacts > [Artifact] > Automation. | Guide sections 1, 15, 17 |
| DEC-03 | Exactly four setup stages | Details; Builder; Validation & Schedule; Review & Activate. Sticky horizontal progress above changing content; no separate Connections stage or duplicate progress systems. | Guide sections 1, 3, 16-17 |
| DEC-04 | Exactly four operational views | Overview; Collect Artifacts; Runs; Audit under Compliance Operations. Preserve existing sidebar siblings; no filtered-subset primary navigation. | Guide sections 1, 3, 16, 18 |
| DEC-05 | Authorization readiness instead of connection setup | Replace Integration Connection with Execution Identity / Authorization Readiness. Keep backend connection/version governance and target bindings. | Guide sections 3, 7, 17 |
| DEC-06 | Three identities and explicit background capability | Arty actor, downstream collection principal and runner workload identity are distinct. Default to authorized user collection; no automatic service principal fallback or durable browser-token assumption. | Guide sections 7-8 |
| DEC-07 | Mandatory Assessment for production collection | Operations and both shortcut origins use the same authorized preflight/command. Assessment selection precedes eligible Artifact selection; Test Runs are non-authoritative. | Guide sections 1, 12, 17-18 |
| DEC-08 | One immutable target per execution | Provider reuse means reusable instructions with independent authorized target activations/runs, not shared credentials/state/output paths. | Guide sections 5-8, 12 |
| DEC-09 | Exact source identity mapping | Arty organization IDs differ from service tenant IDs. Verify their canonical authorized mapping; neither script text nor filenames independently prove source origin. | Guide sections 6-7, 13 |
| DEC-10 | Actual canonical Inventory cards and pills | Reuse the inspected Inventory primitives, production theme and shared motion/focus behavior. Cards filter/navigate only. Changes to shared appearance need regression of every consumer. | Guide sections 1, 16 and Appendix A |
| DEC-11 | Artifact header and status separation | One Type/Framework/Collection Type/Last Updated summary; authorized Objective Mappings and Assessments Using quick views; canonical publication-colored status. Publication, activation and evidence trust are separate. | Guide sections 3, 16 |
| DEC-12 | Output-type semantics and truthful quantities | JSON properties/schema for JSON and headers for CSV. Keep source records, output files, evidence versions and Assessment associations distinct. Zero records may be valid. | Guide sections 3, 10-11, 13, 17-18 |
| DEC-13 | Canonical QA and history | QA is existing Artifact review/approval, not a testing environment. Refresh creates a new version; old Assessment/SSP/preparation/closure references remain exact. | Guide sections 3, 13, 20 |
| DEC-14 | Deterministic action and retry semantics | Context/auth/materialization are locked system boundaries; no ordinary token variables or general remote shell. Retry repeats a method; fallback changes preauthorized method and cannot evade denial. | Guide sections 3, 10-11 |
| DEC-15 | Successful completion uses Re-run | Re-run creates new authorized execution; Retry is only for eligible failures. Run-detail UI has no configuration editor. | Guide sections 3, 18 |
| DEC-16 | Real recorder; scoped references; optional image matching | Recorder requires real controlled authenticated browser transport. Human reference images are required and scoped; runtime image matching remains optional/unavailable until separately approved and tested. | Guide section 11 |
| DEC-17 | Selection, drafts and stale-response safety | Checkbox selection differs from row detail; cross-page counts have explicit semantics. Target/Assessment changes reset relevant selections and reject stale reads. Recovery is authority-keyed and contains no secrets. | Guide sections 6, 12, 18-19 |
| DEC-18 | Accessible reflow instead of shrinking | Collapsible Help/detail restores usable width. Add/Move click alternatives plus keyboard support complement dragging. Preserve sidebar until actual mobile breakpoint; test long text and 200% zoom. | Guide sections 16, 19, 22 |
| DEC-19 | Source evidence is not live readiness | Use prescribed requirement states. Distinguish source, packaged, deployed and live-tested stages; do not fabricate passes for missing environment access. | Guide sections 2, 9, 21-23 |
| DEC-20 | Superseded security-patch proposal | The earlier 241B.2A helper/tests were not applied. TenantDbContextResolver already checks the active target. Re-evaluate any endpoint consistency patch under revised 241C with executable tests, not the old vulnerability assumption. | Baseline lines 484-719 and 1054-1084 |

## Shared visual acceptance authority

Asset Inventory's actual component is authoritative for the tall card composition and interactions. The baseline includes the complete ComplianceOperationsInventoryMetricCard.tsx and InventoryAreaChrome.tsx. Do not recreate page-specific approximations. A documented interaction absent from the component is a shared implementation task with regression, not a claim that a screenshot proves it works.

Use ArtyThemeProvider/createArtyTheme and the production shell in visual tests. Generic MUI theme captures are not proof of production style parity. Viewports: 1366x768, 1440x900, 1920x1080 and 2560x1440, plus actual split/tablet/mobile widths, long labels and 200% zoom; these are validation cases, not invented breakpoints.

## Ten reference records

Reference status: approved layout input through the user request and Appendix A. Implementation acceptance: NOT RUN for every screen. Attachments are external evidence; no repository screenshot path or generated baseline is claimed. The '(1)' suffix below reflects the supplied upload names.

### ART-01: Pre-configuration overview

Reference attachment: `ChatGPT Image Oct 1, 2026, 09_30_15 AM-1(1).png`.
Reference SHA-256: `531DBAEADD68E59B2145E9030B6432FE91F0E7E1E9FDF206EDA2BD88C8574F19`.
Implementation phase: 241J; integration/visual closure: 241L.
Acceptance: Setup summary; four-stage roadmap; Configure Automation stays in the Artifact; authorization readiness is informational and truthful.
Required correction: Replace Integration Connection with Execution Identity / Authorization Readiness; no green ready state without validation.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### ART-02: Details

Reference attachment: `ChatGPT Image Oct 1, 2026, 09_30_24 AM-4(1).png`.
Reference SHA-256: `FA20CC24FEF4DE02172D1C6DDAA9391F0C1143AEC54A2AEF500BB71B53A5EBEE`.
Implementation phase: 241J; integration/visual closure: 241L.
Acceptance: Name, governed description, source registry, Script/Browser/Graph API/Hybrid strategy, outputs, scope, notes/tags and exact mappings.
Required correction: No credential textbox or per-step connection selector; reusable definition must not capture the current client's execution identity.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### ART-03: Builder and selected-step inspector

Reference attachment: `ChatGPT Image Oct 1, 2026, 09_30_23 AM-3(1).png`.
Reference SHA-256: `38D9E6726FE53BC8DD02C2CCE30490631EB1EA2166E9AC3D936796615B96C989`.
Implementation phase: 241J; integration/visual closure: 241L.
Acceptance: One searchable catalog, ordered workflow, selected-node inspector and collapsible Help; stable IDs; Add/Move and keyboard/drag alternatives; script and recorder flows.
Required correction: Context/auth/evidence commit are locked boundaries; no exposed token variable, shared output path or ambiguous Continue On Success toggle.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### ART-04: Validation & Schedule

Reference attachment: `ChatGPT Image Oct 1, 2026, 09_30_15 AM-2(1).png`.
Reference SHA-256: `02B5BA985E451A95E3B61D55E566FC621311C46E796F73C7B976E7DDB62733B0`.
Implementation phase: 241J; integration/visual closure: 241L.
Acceptance: Output-type-specific validation, real test fingerprint/results, Manual/Scheduled configuration, timezone/window and named authorization owner/Assessment.
Required correction: JSON properties/schema instead of CSV headers for JSON; QA means Artifact lifecycle; background authorization and DST cannot be assumed.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### ART-05: Review & Activate

Reference attachment: `ChatGPT Image Oct 1, 2026, 09_30_25 AM-5(1).png`.
Reference SHA-256: `EEA089F51CF3B6F18D2F73DDA7747356EC3CBCD4518F4C211ECC5AA8A24A0F64`.
Implementation phase: 241J; integration/visual closure: 241L.
Acceptance: One versioned summary with edit links, exact scope/Assessment, output/validation/schedule/test gates, mappings and authoritative activation checks.
Required correction: Activation is not collection, Artifact publication or evidence approval; stale tests/authorization block activation.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### ART-06: Post-configuration overview

Reference attachment: `ChatGPT Image Oct 1, 2026, 09_30_25 AM-6(1).png`.
Reference SHA-256: `514A59D826EE7E9E3C3C56B25F578185E24B4D9E30A3961FD778580DD441B912`.
Implementation phase: 241J; integration/visual closure: 241L.
Acceptance: Active/Paused/Blocked configuration state; version, identity/readiness, schedule, validation, last/next collection, evidence freshness and recent runs.
Required correction: No implication that enabled automation is currently executing; production Run requires Assessment selection/confirmation; distinguish Test Runs.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### OPS-01: Overview

Reference attachment: `ChatGPT Image Oct 1, 2026, 10_20_35 AM-1(1).png`.
Reference SHA-256: `EFB0A069673529F94C95A9921771CA1FEC246CAE0CB6EE2C41D68B6565026B5A`.
Implementation phase: 241K; integration/visual closure: 241L.
Acceptance: Six canonical metric cards; Collection Readiness, Needs Attention, Upcoming Collections and Recent Activity with scope/as-of and real Assessment data.
Required correction: Tall Inventory card primitive, not compact horizontal approximations; card clicks filter/navigate; framework names are not Assessment names.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### OPS-02: Collect Artifacts

Reference attachment: `ChatGPT Image Oct 1, 2026, 10_20_36 AM-2(1).png`.
Reference SHA-256: `6E1B403E63C5A266914D253923E2C33B5B54F6CB3FD73C59E0066CAB9065FF11`.
Implementation phase: 241K; integration/visual closure: 241L.
Acceptance: Select authorized target Assessment first; eligible Artifact selection independent from row detail; page/filter selection semantics; collapsible review; canonical preflight/submit.
Required correction: No arbitrary-user impersonation dropdown; Needs Collection is not inherently not-ready; no builder or configuration controls in review.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### OPS-03: Runs

Reference attachment: `ChatGPT Image Oct 1, 2026, 10_20_37 AM-3(1).png`.
Reference SHA-256: `F0BFB440A98F38AE7C8C634ED6226534728860E100C5824F7FE6768477AAF4A4`.
Implementation phase: 241K; integration/visual closure: 241L.
Acceptance: Four canonical cards; server-backed filters/history; collapsible read-only detail with immutable identity, timeline, diagnostics, outputs and authorized actions.
Required correction: Use the same pills, not underline navigation; Re-run for successful completion, Retry only for eligible failure; separate records/files/versions/associations.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

### OPS-04: Audit

Reference attachment: `ChatGPT Image Oct 1, 2026, 10_20_37 AM-4(1).png`.
Reference SHA-256: `F4D8116A8F951B066B6D524E3670497AE2D0275AE3725C6819597B69D6A4DB49`.
Implementation phase: 241K; integration/visual closure: 241L.
Acceptance: Canonical append-only audit projections, scoped cards/filters, safe event detail/lineage and independently authorized audited export.
Required correction: No All Targets or other-client rows in Organization scope; distinguish initiating actor from scheduler/runner emitter; no edit/delete event control.
Test/capture result: NOT RUN. No implementation screenshot has been accepted for Step241.
Required evidence: real API/capability behavior, production-themed geometry and interactions, required viewport cases, no unexpected target data or clipped controls.

## Cross-reference acceptance cases

ART-01 through ART-06 are the six states of one Artifact authoring experience, not six independent builders. OPS-01 through OPS-04 are operational-only views. Test/preview is non-authoritative; collection, activation, publication and evidence trust require separate actual authority/state.

Any deviation from section 3 corrections or these shared rules requires an explicit recorded decision; do not silently reconcile a mockup by weakening security or moving the editor.
