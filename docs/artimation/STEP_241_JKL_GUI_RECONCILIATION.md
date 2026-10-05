# Step 241J/K/L running-portal reconciliation

Status: IN PROGRESS. J/K/L completion claims are reopened pending authenticated production GUI acceptance. Step 241M completion is held behind this gate.

Authority: STEP_241_ARTIMATION.md, current source and HEAD 080d294, real API at localhost:5128, real Vite at localhost:5173, and installed Playwright Chromium. No transport, session, or workspace data mocks are used in the live inspection.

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

The mandatory user confirmation gate follows implementation and automated real GUI acceptance. Step241M progression remains held until the user explicitly confirms the accepted screenshots and GUI. Do not begin Step242.
