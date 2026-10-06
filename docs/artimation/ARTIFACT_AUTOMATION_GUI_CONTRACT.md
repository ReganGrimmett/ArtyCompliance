# Authoritative Artifact Automation GUI Product Contract

Approved user direction, 5 October 2026. This supersedes competing global authoring interpretations. The six supplied Artifact Automation design images are the visual acceptance contract.

ARTY ARTIMATION GUI DIRECTION — AUTHORITATIVE PRODUCT REQUIREMENT
Apply the following requirements to the current Artimation GUI reconciliation and implementation work. These requirements supersede any earlier interpretation that placed the primary automation-authoring workflow inside the Compliance Operations Artimation workspace.
1. Artifact is the primary automation context
An existing Artifact is required before an Artifact automation can be created or associated.
Do not allow creation of an Artifact-scoped automation with no Artifact context and do not create an orphan automation that is later optionally attached to an Artifact.
The intended workflow is:
Existing Artifact
→ Artifact Workspace
→ Automation tab
→ Create / configure automation
→ build Recipe
→ optionally use governed Script Library scripts
→ configure Connection / Runner / Schedule as applicable
→ validate
→ publish
→ run / collect
→ materialize new Artifact Evidence Version

The Artifact is therefore the canonical business object to which the configured evidence-collection automation belongs.
Reusable lower-level assets such as governed Scripts may exist independently in the Script Library and may be reused by multiple Artifact automations. Do not force scripts themselves to belong to one Artifact.
Preserve immutable versions, historical references, permissions, Target Organization authority, evidence provenance, and existing Artimation security architecture.
2. Artifact Workspace → Automation is the primary design workspace
The main Artimation design and configuration workflow must live under the existing Artifact Workspace Automation tab.
This is where a user working on a specific Artifact should perform the day-to-day automation work.
The Artifact Automation tab must expose the appropriate Artifact-scoped capabilities, including:
- automation status for this Artifact
- create/configure automation
- associated Recipe
- visual Recipe Designer
- Advanced Editor where applicable
- Step Inspector
- Script steps selected from the governed Script Library
- Connections
- schedule configuration
- runner/runtime requirements
- reference images where applicable
- recorder/browser automation capabilities
- autosave/recovery
- validation
- Test Step
- Test Branch
- Run From Here
- Run Through Here
- Test Run
- Publish
- Run Now / Collect Now
- execution history for this Artifact
- latest collection state
- evidence/version results produced by automation
- retry/re-run/cancel where permitted
Do not require users to leave the Artifact Workspace and navigate to Compliance Operations merely to design or maintain that Artifact's automation.
Contextual links to global operational information are acceptable, but the Artifact Automation tab remains the primary authoring experience.
3. Artifact Automation GUI mockup is a visual contract
The approved Artifact Workspace Automation tab GUI mockup must be treated as the authoritative visual design contract.
Implement it to match the approved mockup as closely as technically possible, including:
- information architecture
- card hierarchy
- layout
- panels
- tabs
- labels
- actions
- control placement
- table/grid structure
- spacing
- visual density
- typography hierarchy
- designer layout
- inspector placement
- status presentation
- responsive behavior
Do not reinterpret the mockup into a substantially different experience because an existing component is easier to reuse.
Reuse existing ARTY components where they can reproduce the approved design correctly.
If existing components prevent the approved layout or interaction model, extend/refactor them rather than materially changing the design.
Preserve established ARTY enterprise SaaS styling and responsiveness.
4. Compliance Operations → Artimation has a different purpose
The Compliance Operations Artimation workspace is the global operational and administrative view, not the primary Artifact automation designer.
It should be visually consistent with the Artifact Automation experience, but optimized for cross-Artifact operational oversight.
The Compliance Operations Artimation area should primarily provide:
Overview
- overall Artimation health
- active/running collections
- upcoming schedules
- failed/retrying runs
- runner health
- evidence freshness/collection status
- useful operational metrics
Automations
- inventory of configured Artifact automations
- Artifact name/identity
- owning/Target Organization
- Recipe/version
- enabled/published state
- schedule
- latest run
- next run
- current status
- evidence freshness
- permission-aware actions
- ability to open the originating Artifact Automation tab
Do not create a second competing automation-authoring workflow here.
Schedules
- global schedule inventory
- recurrence
- next occurrence
- associated Artifact/automation
- status
- pause/resume where authorized
Runs
- current and historical executions
- live/near-live execution state
- Artifact
- automation/Recipe
- Target Organization
- Runner
- step/progress state
- retries
- evidence/output state
- timestamps
- failures
Run Detail
- actual server-backed execution status
- current step
- completed/pending steps
- attempt/retry history
- runner/lease state
- sanitized errors
- outputs
- evidence materialization status
- cancellation/recovery status
- audit/provenance information
Active runs must update automatically without requiring manual browser refresh. Do not fabricate progress from client-side timers; display actual server-authoritative execution/node/output state.
Audit Log
- configuration changes
- publications
- schedule changes
- runs
- cancellations
- retries
- runner operations
- evidence-materialization events
- Actor/Target provenance where appropriate
Runners
- enrolled runners
- workload identity
- enabled/disabled state
- capabilities
- approved build/protocol
- heartbeat/health
- capacity/status
- relevant operational actions
Settings
- Artimation operational settings
- permission-aware configuration
- safe runtime policies
- applicable provider/client behavior
Script Library
Retain the Script Library in Compliance Operations Artimation.
This is the governed reusable script-management area where authorized users can:
- create Script drafts
- edit/version Scripts
- define inputs/outputs
- validate/test
- approve/publish
- review immutable versions
- reuse a Script in Artifact automations
The Script Library is a reusable platform capability and is not required to belong to a single Artifact.
5. Do not duplicate concepts unnecessarily
Maintain the established ARTY navigation rule:
Do not create separate navigation items for concepts that should be contextual or filtered views of the same underlying object.
Specifically:
- Artifact Automation = primary Artifact-scoped authoring workflow.
- Compliance Operations Artimation = global operational/administrative oversight.
- Script Library = reusable governed automation building blocks.
Avoid maintaining two competing Recipe Designers or two independent automation-management models.
Where Compliance Operations needs to edit an Artifact automation, prefer opening/deep-linking to that Artifact's canonical Automation tab unless there is a specific global operation that legitimately belongs in Compliance Operations.
6. Server-backed behavior is mandatory
All production GUI state must come from the canonical server-backed Artimation APIs.
Do not use:
- mock production data
- placeholder counts
- frontend-only persistence
- frontend state as authority
- fake run percentages
- fake schedules
- fake runner state
Preserve Actor Organization versus Target Organization isolation and all granular Artimation permissions.
Provider users must only see or operate Artifact automations for Target Organizations for which their current relationship, grants, roles and permissions authorize access.
7. Reconcile the current implementation before claiming completion
Review the actual current implementation of Steps 241J, 241K and 241L against these requirements.
Classify each relevant GUI capability as:
IMPLEMENTED AND ACCESSIBLE
IMPLEMENTED BUT NOT WIRED/ACCESSIBLE
PARTIAL
MISSING

Do not count backend APIs, test contracts, dormant components or route scaffolding as completed GUI functionality.
Reopen J/K/L scope as necessary and implement all missing visible functionality before continuing final Step 241M completion.
8. Mandatory real GUI acceptance after implementation
After the GUI implementation is complete, stop roadmap progression and perform a dedicated GUI validation phase.
Start the real local:
- ARTY API
- PostgreSQL dependencies required by the workflow
- Vite portal
- Artimation services/runners that can safely be exercised in the local test environment
Use Playwright/Chromium against the actual running application.
Do not validate the GUI only through source inspection or component tests.
Validate at minimum:
Artifact Workspace
- open an existing Artifact
- open its Automation tab
- verify a user cannot create an Artifact-scoped automation without an existing Artifact
- create/configure an automation from that Artifact
- navigate the designer
- add/configure steps
- select a governed Script from the Script Library
- configure applicable Connection/schedule/runtime settings
- save/autosave
- reload and confirm server-backed persistence
- validate
- publish where test prerequisites permit
- exercise available test/run actions
- confirm resulting execution/evidence state returns to the correct Artifact
Compliance Operations Artimation
- Overview
- Automations
- Schedules
- Runs
- Run Detail
- Audit Log
- Runners
- Settings
- Script Library
Verify global inventory views correctly link back to the canonical Artifact Automation context.
Functional acceptance
Validate:
- canonical routing
- navigation
- loading states
- empty states
- error states
- forms
- persistence
- permissions
- disabled/hidden actions
- organization switching
- stale-response protection
- browser back/forward behavior where relevant
- live run-status refresh
- retry/re-run/cancel state
- responsive layout
- keyboard interaction
- accessibility fundamentals
- no console errors
- no unexpected failed network requests
- no mojibake
Responsive acceptance
At minimum test representative:
- normal 15-inch laptop viewport
- wider desktop
- ultrawide
- tablet/split-width layout
- genuinely narrow/mobile width
Sidebar behavior must remain consistent with established ARTY design rules.
9. Compare against the approved mockup
Capture Playwright screenshots of the implemented Artifact Automation tab at the important states represented by the approved mockup.
Perform an explicit visual comparison.
The approved mockup is the acceptance target.
Fix meaningful differences in layout, hierarchy, spacing, sizing, component placement, controls, or workflow before declaring the GUI accepted.
Do not waive visual differences merely because the page is functional.
10. REAL ACCEPTANCE AND AUTONOMOUS CONTINUATION
The latest Conditional Access MFA / Assessment Collection side-quest instruction supersedes the earlier separate GUI user-confirmation stop gate.
Preserve every real GUI acceptance requirement above and the side-quest execution, evidence, Assessment, mapping and collection acceptance gates.
Report verified implementation, routes, targeted tests, actual console/network, responsive results, screenshots, discrepancies and commit/push status.
After the complete side quest is implemented, validated, committed and pushed, checkpoint the roadmap and immediately resume the exact unfinished Step 241 position through Step 241M.
No separate user-confirmation stop gate applies. Pause only for established human-decision conditions, including interactive Microsoft authentication when required.
Do not begin Step 242.
## Test output validation

Saved Recipe tests keep captures separate from organization Artifact evidence.
A test never creates Artifact files, versions, evidence materialization, or
assessment evidence links. Only authenticated runner captures with exact test,
snapshot, invocation, storage and integrity receipts become visible in Recent
test runs. Successful capture steps remain inspectable if a later step fails.

Offer Preview for captured images and Download test output for every retained
file. Downloads use the browser's Downloads destination and verify the immutable
byte count and SHA-256 before exposing the file. Preview/download must stop and
remove old output state when the organization or Recipe changes. Transfer storage
is target scoped, quota bounded, and download access expires after seven days;
it grants no compliance evidence authority. Ordinary collection remains the
separate published execution and evidence lifecycle.
### Simple end-user execution

Artifact Test Run starts the saved authorized Recipe directly. The server resolves its saved approved Connection or a unique compatible published Connection and pins the exact version. The user does not select a test Connection/version or prepare a test scope separately. A saved published Recipe can be tested without creating a working draft. Advanced scoped testing and inputs remain optional. Run Now/Collect opens scope confirmation and uses the same governed saved defaults; lack of Run History permission must not disable an otherwise authorized collection. Ambiguous or missing configuration fails closed with actionable administrator guidance. These rules implement the ARTY-wide simple-action policy in AGENTS.md.

## Semantic Recipe authoring

The normal Artifact Recipe Designer captures human intent and never asks for selectors, locators, DOM paths, node identifiers or backend bindings. Browser steps use visible concepts: destination, target, labeled field, option, visible text, named area and evidence name. ARTY's server validates and pins the semantic action version; the runner resolves the current page through accessible roles/names, labels, visible text and bounded internal fallbacks. Selector-based historical versions remain executable and immutable but stay outside the primary palette.

The Step Inspector uses plain labels and accessible help. Canvas cards show the step and its visible business target, while ARTY privately owns graph identities and connections. Errors name the missing or ambiguous visible item and the area needed to disambiguate it. Raw Recipe JSON is not part of the normal Artifact workflow.
