# Step 240O.B.R2 - Batch A implementation gap map

## Evidence and execution boundary

Inspection: Step240OBR1_WorkspaceRemediationInspection.txt.
Inspected branch: feature/tenant-foundation.
Inspected HEAD: abd5c3761ee45c0ae5b23f5f020192e19caddc9e.
Previous regression baseline: 3,037 solution tests and 1,967 frontend tests.
This file records implementation scope, not a successful validation result.

The amended Compliance Operations directive remains authoritative. Step 241 remains Artimation.
No connector provisioning, inventory mutation, migration, staging, or commit is included in this batch.

## Verified gaps and modifications

| Area | Current route or source | Existing backend / persistence | Existing permission and tests | Required change implemented in Batch A |
| --- | --- | --- | --- | --- |
| Semantic actions | Raw MUI Buttons in ComplianceOperationsWorkspacePage, ComplianceOperationsSettingsWorkspacePage, SettingsPage; shared theme.ts defines sizing rather than action intents | No new backend or stored state | Existing route/workspace contracts retained; new token, render, and browser tests | Shared ArtyActionButton and theme-derived semantic tokens; current inspected navigation and administration actions adopt it. Inventory and review-specific actions migrate with their scheduled domain batches. |
| Local Settings entry | /compliance and /compliance/settings place Settings in the ordinary navigation row | Existing settings bundle / section API | compliance.operations.view plus existing granular section grants | Remove Settings from both inspected ordinary navigation rows; add the server-authorized top-right Settings action on the overview and a semantic Back action on Settings. |
| Central Settings | /settings currently contains administration links, with no Compliance Operations registration | Reuse /api/compliance-operations/targets/{targetKind}/{targetId}/settings and /{sectionKey}; reuse ComplianceOperationsSettingsSection | Existing section view/manage registry and complianceOperationsSettingsRoute.contract.test.ts | Register the actual Compliance Operations editor under Settings > Compliance Operations; central route /settings/workspaces/:workspaceKey renders that same editor, including section URL state. No second configuration store or save endpoint. |
| Hub access | /settings is currently gated only by organization.manage | Existing Arty session and Compliance Operations access endpoint | Existing granular section view/manage permissions; no new permissions | Permit the Settings hub for existing organization managers or server-authorized workspace settings viewers. Retain organization.manage around existing ordinary administration cards. A view grant never becomes a manage grant. |
| Settings help | Twelve existing section definitions; structured editor remains the form authority | No settings schema changes; reuse existing editor concurrency token and audit workflow | Existing structured editor and settings workspace tests; new help metadata and keyboard tests | Reusable named information control with a focus-managed dialog; section-level descriptions, scope, controls, examples, and consequences for all twelve existing sections. Field-level metadata adoption continues with Batch J. |
| Session safety | AppLayout already keys Outlet by workspaceSessionKey | Existing actor/target/access/grant context and canonical access resolver | New Organization, ProviderSelf, delegated, revoked-grant, changed-session, changed-permission, denied-server and cancelled-request tests | Catalog contains navigation capability metadata only. Abort old requests and hide previous entries immediately when identity, grant, permissions, or reload state changes. |

The original APIs continue to own settings data, section authorization, optimistic concurrency,
normalization, audit events, and runtime settings consumers. This batch does not claim those
consumers have been revalidated against every amended requirement.

## Remaining amendment work

| Batch | Verified evidence / current boundary | Remaining acceptance work |
| --- | --- | --- |
| B | The filename-only Admin Users search did not resolve an implementation. That is not evidence of absence. | Resolve the actual identity and user-management endpoints, membership and role models, tests, and Enterprise Application synchronization before modifying them. |
| C | Existing /compliance, inventory, change-review and scheduled-review routes; existing Overview read services and ComplianceOperationsScheduledReconciliationService are listed. | Approved nested navigation, persistent alert, actionable cards, source health, Refresh / Sync, and routine synchronization. |
| D | Entra live state was validated previously. Intune, Defender, Azure, and SharePoint data-source bindings were unconfigured. | Inspect reusable published connection versions before provisioning. Real Intune devices, Defender observations and software ingestion are required; an unconfigured skip is not acceptance. |
| E | Existing canonical inventory list/detail routes and projection files are indexed. | Inspect exact query, classification and history contracts; complete shared filtering/grouping, readable projections, status, detail and breadcrumbs. |
| F | Existing service-account rules, read projection and governance work must be preserved. | Confirm prerequisites, permanent negative decisions, signal availability distinctions, default-list behavior and history. |
| G | Existing change-review routes and linked remediation files are indexed. | Friendly change metadata, fields, actual actor snapshots, readable history/provenance, inline decisions and target-owned Task/Finding/POAM creation or linking. |
| H | /tasks is in navigation but no tasks route is registered in the inspected router. WorkManagementEndpoints.cs exists in the index. | Resolve the canonical task implementation, then complete Tasks / My Tasks as views over the same model and authorized target. |
| I | Findings routes mount FindingsWorkspacePage directly. Its wrapper renders FindingWorkspaceExperience. Main.tsx and AppLayout contain no WorkspaceContextProvider. FindingDetailWorkspacePage currently displays the route ID in an information alert. | Trace the experience's immediate consumers before choosing the smallest provider/route repair; preserve canonical Findings/POAM. This batch does not claim to fix the reported runtime error. |
| J | Existing settings section API, structured editor, people/role/source selectors and settings event models are identified. | Field-level readability/help, typed principal selection, each runtime consumer, concurrency, audit, refreshed projections and local/central parity. |
| K | Previous regression is a baseline, not final acceptance of the amendment. | Cross-workspace, both themes, accessibility, laptop/mobile/ultrawide behavior, all security contexts, required live source ingestion, complete regression and final acceptance. |

## Batch A validation expectations

New unit/render/contract tests: 42.
Modified existing routing contract tests: 4, with the same test count.
Targeted Batch A selection: 46 tests.
Expected full frontend total, absent other changes: 2,009 tests in 414 files.
Dedicated new browser interaction suite: 8 tests, covering both themes.
Backend tests and migrations are unchanged by this batch.

Run the separate Step240OBR3_BatchA_Validate.ps1 only after implementation succeeds.
Do not stage or commit based on an installation marker.
