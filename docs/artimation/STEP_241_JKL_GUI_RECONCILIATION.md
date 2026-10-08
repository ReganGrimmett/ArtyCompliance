# Step 241J/K/L running-portal reconciliation

Status: IN PROGRESS. J/K/L local implementation and affected-browser acceptance are validated; protected authenticated/deployed lifecycle acceptance remains in Step 241M.

Authority: STEP_241_ARTIMATION.md, current source and the verified checkpoints below (initial inspection HEAD 080d294), real API at localhost:5128, real Vite at localhost:5173, and installed Playwright Chromium. No transport, session, or workspace data mocks are used in the live inspection.
## Current local closure checkpoint — 7 October 2026

This section supersedes the older requirement classifications for current execution status. Functional checkpoint `e1a82bb` is pushed and verified identical to `origin/feature/tenant-foundation`.

The bounded Artimation Chromium gate is established across 29/29 files and 209/209 checks. Twenty-eight unchanged files passed in the initial gate; the repaired Designer file then passed 7/7. The gate covers canonical navigation, Artifact-first setup and four-step authoring, semantic drag/drop and workflow paths, Step Inspector, governed Script selection, Visual Recorder/reference-image controls, autosave/recovery, all five test scopes, validation/publication surfaces, one-click collection, schedules, populated Runs and live Run Detail, Runners, Settings, permissions, stale Target cancellation, accessibility, responsive widths and loading/error/empty states. Focused ESLint passed. Bounded context anchors now retain one entry per line instead of collapsing them into a single-line value.

Validated local implementation is not a substitute for the remaining external acceptance. Authentic Connection/Script lifecycle mutations, an enrolled nonproduction runner, second-workspace organization switching, hosted Defender/BYOS release evidence and genuine Microsoft collection still require existing authorized external identities or infrastructure. Those gates remain in Step 241M and are deferred while human authentication is unavailable. No separate user-confirmation stop gate applies.

Current classification:

| Area | Classification | Remaining gate |
|---|---|---|
| J — canonical workspace, navigation, responsive and state behavior | IMPLEMENTED AND VISIBLY ACCESSIBLE | Reconfirm only as part of final authenticated/deployed M acceptance |
| K — Artifact-first authoring, semantic Designer, validation and publication UI | IMPLEMENTED AND VISIBLY ACCESSIBLE | Authentic protected Connection/Script/runner lifecycle outcomes remain in M |
| L — operations, schedules, runs/live detail, runners, settings and simple actions | IMPLEMENTED AND VISIBLY ACCESSIBLE | Authentic populated deployed execution, evidence release and two-workspace acceptance remain in M |

## Current verified reconciliation — 5 October 2026

This section supersedes the historical initial classifications below. Artifact-first GUI contract governs scope. Current verified functional checkpoint: 4cb6ee730ad282c518905116f98be4d1004c5ea2, pushed on feature/tenant-foundation. J/K/L remain REOPENED; no complete real execution or GUI completion claim.

| Requirement | Current classification | Actual production GUI evidence / remaining acceptance |
|---|---|---|
| Canonical workspace/internal navigation | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real signed-in Compliance Operations Artimation and authorized global tabs |
| Global Overview | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual counts, run-health summaries, persisted upcoming collection, freshness and runner observations; five widths/WCAG clean |
| Global Automations inventory | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual immutable published Recipe v1, Artifact/Target, honest empty Schedule/run/evidence and canonical Artifact link; five widths/WCAG clean |
| Artifact Automation primary context | IMPLEMENTED AND VISIBLY ACCESSIBLE | Existing Artifact Automation tab contains contextual dashboard, canonical configuration and four-step wizard; no competing global designer |
| Details, Builder, Validation, Review | IMPLEMENTED AND VISIBLY ACCESSIBLE | All four actual signed-in states and selected Step Inspector inspected at five widths; persisted Recipe and scoped receipts |
| Drag/drop Recipe Designer / Advanced Editor | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual native exact browser.scroll drag, typed inspector save and visible editor recovered after reload/workspace restoration; final connector/keyboard gate remains open |
| Step Inspector / Save Step | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual selected persisted action, compact settings/advanced disclosure, canonical Save Step, negative incomplete JSON guard and five widths |
| Visual Recorder / reference images | PARTIAL | Actual contextual Recorder/reference-image dialog passes five widths/WCAG and correctly denies session start without Connection access; real recording/image workflow still open |
| Autosave/recovery | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual typed action Save Step, full reload exact graph recovery and workspace restoration passed; final protected lifecycle/isolation gate remains open |
| Governed Script Library / Script selection | PARTIAL | Real library inventory accessible and governed picker implemented; real lifecycle/selection gate needs explicit local Script permissions |
| Test Step / Test Branch / Run From Here / Run Through Here / Test Run | PARTIAL | All five modes prepared by actual API against saved Artifact graph; queue is correctly disabled; real receipt/execution outcomes require Connection access and authorized runner |
| Validate / Publish / activation review | PARTIAL | Actual focused immutable binding dialog, current saved draft, published v1 and honest validation state inspected; complete real lifecycle gate still open |
| Automation Active / Run Now / evidence-version result | PARTIAL | Persisted dashboard/status/evidence and immutable-origin APIs validated; actual Target has no runs/Schedules/runners, so active collection/evidence cannot be claimed |
| Connections | IMPLEMENTED BUT NOT WIRED/ACCESSIBLE | Real identity lacks Connection viewing/lifecycle permissions; permission guard is observed; explicit local test-access decision pending |
| Schedules | PARTIAL | Actual authorized empty inventory at five widths/WCAG and contextual controls; global immutable Artifact links and PostgreSQL initialized cursor/pause accepted; real lifecycle requires Connection/runner prerequisites |
| Runs / live Run Detail / retry / re-run / cancel | PARTIAL | Actual Runs/Schedules empty inventories accepted at five widths/WCAG; persisted nodes, attempts, lease timestamps and Audit-only immutable provenance validated by actual PostgreSQL/affected Chromium; actual populated execution gate still open |
| Audit Log | PARTIAL | Canonical global operational read implementation retained; final real configuration/publication/execution provenance acceptance still open |
| Runners | PARTIAL | Actual empty enrolled inventory and observations accessible; enrolled workload/heartbeat/capacity and execution gate need authorized nonproduction runner |
| Settings | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual operational policies/catalog visible; existing granular guards retained |
| Permission-aware behavior | PARTIAL | Real denied Connection/Script actions, direct runner-admin guard, negative API/Chromium cases; full authorized protected workflow gate open |
| Organization-switch stale-state protection | PARTIAL | Abort/suppression and slow polling pass affected Chromium; actual chooser removes old Artifact and restores saved graph, but only one authorized workspace exists; real second-Target gate open |
| Responsive layout / accessibility | PARTIAL | Artifact dashboard/wizard and global inventory/Overview five widths and focused WCAG accepted; complete remaining operational final gate open |
| Loading/error/empty states | PARTIAL | Actual empty/missing states and recoverable component outages accepted; final full real portal gate open |

Confirmed local acceptance prerequisites: current signed-in identity lacks Connection viewing/lifecycle and Script lifecycle permissions, and the actual Target has zero enrolled runners. Do not assign IAM or create credentials without required explicit authorization. No external runner execution, tenant evidence, protected mutation or fake success is substituted.

Ignored actual screenshots: .arty-work/step241K-wizard-<details|builder|validation|review>-<width>-live.png; step241K-wizard-activation-dialog-live.png; step241K-global-inventory-<width>-live.png; step241K-global-overview-<width>-live.png and corresponding comparison-live.png files. Operational screenshots: .arty-work/step241K-global-<runs|schedules>-<width>-live.png and corresponding comparison-live.png files. Actual contextual dialog screenshots: .arty-work/step241K-context-<recorder|selected-step>-<width>-live.png and comparison-live.png. Full deployed authenticated acceptance remains tracked in Step 241M; no separate user-confirmation stop gate applies.

## Findings and repairs

- The actual local central database stopped at Step 240 and lacked all Step 241 permissions. A real signed-in Owner was redirected to Access restricted; the Artimation navigation entry was absent.
- Reviewed seven additive central migrations and upgraded them on the verified localhost development database. Upgraded both stable, Hosted, localhost canonical tenant instances through the existing maintenance service. No reset, rollback, production database, credential, identity-provider or infrastructure change.
- Real authenticated Artimation navigation and server-backed empty inventories then became visible. New Connection and Script lifecycle permissions intentionally remain unassigned; this is an access-configuration boundary, not permission bypass scope.
- The real workspace breadcrumb incorrectly said Overview. Repaired it to Artimation.
- Run Detail read state only once and required manual refresh. Reopened L and added nonoverlapping automatic reads, terminal-state stop, last-verified outage indication, disabled stale mutation actions, preserved operation state, and Target-switch cancellation.
- Targeted Run Detail Chromium: all 12 cases established after narrow repairs. Axe found five contrast failures; three resolved in the first repair and the two remaining collection cases passed their narrow rerun. TypeScript, changed-surface lint and diff check passed. Component fixtures supplement this evidence; they do not establish live production portal completion.

## Requirement classification

PARTIAL includes requirements whose production implementation exists but whose real authenticated detail or workflow acceptance is not yet established. Empty inventory acceptance does not prove its absent records' detail workflows. ACCESSIBLE means observed in the actual running portal, not inferred from component tests.

| Step | Requirement | Classification | Live evidence / unfinished gate |
|---|---|---|---|
| J | Canonical workspace under Compliance Operations | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real route and sidebar entry appeared after upgrade |
| J | Internal navigation | IMPLEMENTED AND VISIBLY ACCESSIBLE | Authorized tabs and actual hrefs observed |
| J | Overview | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual API counts and empty state rendered |
| J | Subordinate routes | PARTIAL | Inventory routes visited; detail workflows require persisted acceptance fixtures |
| J | Legacy redirects | PARTIAL | Real redirect acceptance pending |
| J | Permission-aware visibility | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real denied identity before migration; denied Connection tab after migration |
| J | Loading/error/empty states | PARTIAL | Actual empty inventories and access denial observed; controlled live loading/error checks pending |
| J | Responsive layout | PARTIAL | 1440px actual portal has no horizontal overflow; remaining widths pending |
| K | Artifact Automation inventory | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual persisted empty inventory and authoring inventory visited |
| K | Automation detail | PARTIAL | No existing automation records; real creation/detail acceptance pending |
| K | Recipe inventory | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real empty list and Create Recipe action observed |
| K | Recipe detail | PARTIAL | Real draft creation/detail acceptance pending |
| K | Script Library | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real empty list/search observed; lifecycle actions need explicit local test grants |
| K | Visual Recorder | PARTIAL | Real saved Recipe entry and controls still require acceptance |
| K | Drag/drop Recipe Designer | PARTIAL | Real draft and physical drag/drop acceptance pending |
| K | Advanced Editor | PARTIAL | Real draft editor acceptance pending |
| K | Step Inspector | PARTIAL | Real selected-step inspection pending |
| K | Reference images | PARTIAL | Real Recipe/recording image workflow and storage acceptance pending |
| K | Autosave/recovery | PARTIAL | Real persisted edit/reload recovery pending |
| K | Test Step | PARTIAL | Real saved graph controls and scope preparation pending |
| K | Test Branch | PARTIAL | Real saved graph controls and scope preparation pending |
| K | Run From Here | PARTIAL | Real saved graph controls and scope preparation pending |
| K | Run Through Here | PARTIAL | Real saved graph controls and scope preparation pending |
| K | Test Run | PARTIAL | Real Connection selection requires test grants; authentic runner outcome remains external release scope |
| K | Validate | PARTIAL | Real authoring mutation acceptance pending |
| K | Publish | PARTIAL | Real immutable publication acceptance pending |
| K | Server-backed, permission-aware authoring | PARTIAL | Actual inventories and denied actions observed; detail mutations pending |
| L | Connections | IMPLEMENTED BUT NOT WIRED/ACCESSIBLE | Current real identity has no Connection view grant; direct route shows permission requirement |
| L | Schedules | PARTIAL | Real empty inventory visible; create/configure needs Connection grant and published fixture |
| L | Runs | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real persisted empty inventory/search observed |
| L | Run Detail with active/live state | PARTIAL | Automatic state was MISSING; repair passes affected browser tests, real active run acceptance pending |
| L | Runners | IMPLEMENTED AND VISIBLY ACCESSIBLE | Real empty registration inventory/filter observed |
| L | Settings | IMPLEMENTED AND VISIBLY ACCESSIBLE | Actual worker configuration, nullable applicability and governed catalog rendered |
| L | Run Now | PARTIAL | Protected by missing Connection grant and published automation fixture |
| L | Collect Now | PARTIAL | Protected by missing Connection grant and published automation fixture |
| L | Collect with Artimation | PARTIAL | Real contextual Artifact toolbar acceptance pending |
| L | + Run Collection | PARTIAL | Hidden under current missing Connection grant; real admission pending |
| L | Retry | PARTIAL | Real settled run fixture needed |
| L | Re-run | PARTIAL | Real settled run fixture needed |
| L | Cancel | PARTIAL | Real active run fixture needed |
| L | Organization-switch stale-state protection | PARTIAL | Target-switch negative tests retained; real two-workspace browser acceptance pending |

## Next work

Complete interactive real Recipe authoring acceptance, establish explicitly authorized local acceptance access for protected Connection/Script workflows, and finish operational/detail/responsive/isolation acceptance. Reopen and repair any resulting gap before returning to M. Preserve all uncommitted M work and prior successful unchanged validation. The cancelled broad PostgreSQL run is incomplete and is not a release pass.

## Authoritative Artifact-first correction — 5 October 2026

The user supplied six Artifact Automation visual states and the authoritative product contract in ARTIFACT_AUTOMATION_GUI_CONTRACT.md. Artifact Automation is the primary designer; Compliance Operations is global oversight. Earlier generic Recipe component acceptance does not establish this GUI contract.

The actual Artifact tab previously contained only three metadata labels and an informational message: the required setup/wizard/active screens were MISSING. The uncommitted repair now adds contextual setup, four-step authoring, server checkpoint selection, atomic Artifact-required Recipe creation, inline Recorder/reference images, governed Script version selection, and canonical global inventory/Audit navigation. These remain PARTIAL pending real portal acceptance and full visual comparison.

Remaining substantive scope includes exact Artifact-bound publication/activation, server-backed per-Artifact active dashboard and execution/evidence details, mockup-fidelity validation/schedule controls, inline operational continuation, complete runtime requirements, Provider authoring/grant acceptance, and dedicated five-viewport real Chromium acceptance. Global legacy authoring routes now resolve authorized Artifact contexts; old unassociated Recipe work remains preserved for contextual association. No GUI completion claim is made from component tests.

Automated and authenticated acceptance evidence governs completion. Step241M continues without a separate user-confirmation stop gate, subject to the established human-involvement conditions for unavailable external identity or infrastructure. Do not begin Step242.
