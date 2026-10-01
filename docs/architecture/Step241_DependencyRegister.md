# Step 241 Dependency Register

<!-- STEP241B3F_BEGIN -->
## Current local validation: Step 241B.3F

This update supersedes earlier local runtime and NOT RUN observations.
It does not upgrade dependencies or certify deployment, licenses,
support lifecycle, vulnerability state or SBOM completeness.

| Record | Newly verified evidence | Remaining obligation |
| --- | --- | --- |
| DEP-01 | Effective SDK 9.0.318; net9.0 solution builds. Recovery build: zero errors, 59 warnings. | Runtime support and deployment compatibility remain explicitly unverified; resolve before release under 241M, earlier if blocking. |
| DEP-02 | Node v24.20.0 and npm 11.19.0 satisfied the portal engine policy and ran the frontend baseline. Provisioning checksums were recorded in 241B.3A. | PATH selection was process-local. CI/worker runtime selection and security/support verification are separate gates. |
| DEP-03 | API compilation and all 3569 API tests passed with the existing package declarations. | Passing tests do not establish complete resolved-package, license or vulnerability acceptance, or live delegated authorization. |
| DEP-04 | The .NET WebRunner library compiled as part of the solution. | Matching production Chromium packaging, sandbox and deployed worker behavior remain under 241F/241G. Frontend browser success is not substitute evidence. |
| DEP-05 | Frontend Chromium regression: 18 files, 263 passed, zero failed/pending/todo; 34 act warnings recorded. | Repair and revalidate the affected admin harness without suppressing diagnostics. Keep production runner and frontend browser evidence separate. |
| DEP-06 | Portal regression: 484 files, 2484 passed; production bundle generated; lint reported no findings. | Dynamic-import and bundle-size diagnostics remain assigned for shared UI/performance review. New Artimation screen acceptance remains open. |
| DEP-09 | TenantDbContext and ArtyDbContext both reported no pending model changes. | This is not proof of applied database schema state, representative migration rollout, real-provider isolation, backups or restore. |

All other dependency records retain their existing state and remediation
phase. No resource access denial, successful cloud deployment or live
customer collection is inferred from these local results.

Use the exact run references and warning dispositions in Step241_TestLedger.md.
No engine requirement, lockfile, package version or security control was
changed by the baseline reconciliation.
<!-- STEP241B3F_END -->


Control: master guide sections 9, 20-23. This register records observed declarations, not recommended upgrades.
Source: `Step241B1R2_MasterGuideBaseline.txt` at `3c989e95d346af7a4e138c8df1f24378aad2c98b`.

## Common evidence limits

No third-party version is installed, upgraded or selected by this batch. Declared semver ranges are not lockfile resolutions. Local command availability does not prove deployed resources.

License, vulnerability, support-lifecycle and SBOM findings were not supplied. They are NOT CHECKED, not clean/passed. Future choices or upgrades require current official documentation plus local resolved-dependency evidence.

Use distinct infrastructure stages: source present, packaged, deployed and live-tested. An unavailable-environment test must not be counted as passed; do not classify access as denied until actually established.

Captured package-lock.json SHA-256: `EC118909ACCFDE5657107632B993DAE66F2E4DC4138C09D9B3656D238194FAC1`.

## Dependency records

### DEP-01: .NET SDK and target runtimes

| Field | Record |
| --- | --- |
| Current declared version/resource | global.json requests 9.0.316; local SDK list: 9.0.318, 10.0.302, 10.0.303; inspected projects target net9.0. |
| Consumer and required capability | API, shared projects, Web/Windows runner libraries and test projects. |
| Compatible runtime / configuration | Run effective SDK/runtime resolution; validate build and supported deployment runtime. The patch-number difference alone does not establish failure. |
| Current evidence / stage | Source declarations and local SDK inventory only; effective SDK/runtime selection unverified. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Run effective SDK/runtime resolution; validate build and supported deployment runtime. The patch-number difference alone does not establish failure. |
| Responsible phase | 241B; supportability decision reviewed with official sources before any upgrade. |
| Upgrade / rollback | Keep existing SDK/target until a separately validated change; pin a chosen replacement and retain a known-good build/runtime image for rollback. |

### DEP-02: Node/npm and portal engine policy

| Field | Record |
| --- | --- |
| Current declared version/resource | Active Node v22.12.0; package.json requires >=24.20.0 <25. npm.cmd is present; npm version and installed compatible Node releases not recorded. |
| Consumer and required capability | apps/arty-portal scripts, Vite/Vitest/ESLint/TypeScript. |
| Compatible runtime / configuration | Resolve an exact available compliant Node version and npm version before fresh frontend baseline. Verify official release availability before installing. |
| Current evidence / stage | Confirmed active-runtime mismatch; no engine policy change or installation performed. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Resolve an exact available compliant Node version and npm version before fresh frontend baseline. Verify official release availability before installing. |
| Responsible phase | 241B blocking prerequisite for accepted frontend results. |
| Upgrade / rollback | Switch only to an available pinned compliant runtime; do not weaken engines or bypass checks to manufacture a pass. Rollback restores the recorded runtime without claiming it is compliant. |

### DEP-03: NuGet authentication and persistence packages

| Field | Record |
| --- | --- |
| Current declared version/resource | API declares JwtBearer/OpenApi/EF packages 9.0.18, Microsoft.Identity.Web 4.14.2, Microsoft.Identity.Client 4.87.0 and Npgsql.EntityFrameworkCore.PostgreSQL 9.0.4. |
| Consumer and required capability | Arty.Api.csproj; canonical security/tenant resolver and service data access. |
| Compatible runtime / configuration | Reconcile resolved assets and restore/build; test real-provider constraints and correct identity integration. |
| Current evidence / stage | Declared package versions; restored/transitive assets, license and security scans not captured. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Reconcile resolved assets and restore/build; test real-provider constraints and correct identity integration. |
| Responsible phase | 241B inventory; 241C authority; 241M support/security. |
| Upgrade / rollback | No change now. Any future dependency change needs exact pin, compatibility/scan evidence and a reproducible rollback artifact. |

### DEP-04: .NET Playwright and Chromium

| Field | Record |
| --- | --- |
| Current declared version/resource | Arty.Artimation.WebRunner.csproj declares Microsoft.Playwright 1.61.0; matching installed browser build/OS dependencies were not captured. |
| Consumer and required capability | Production Web runner and API Chromium runtime tests. |
| Compatible runtime / configuration | Use the installation/runtime contract for the restored .NET package; verify actual executable, browser build, sandbox, fonts and OS prerequisites. |
| Current evidence / stage | Library source present; package restore, packaged browser and live runner deployment not established. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Use the installation/runtime contract for the restored .NET package; verify actual executable, browser build, sandbox, fonts and OS prerequisites. |
| Responsible phase | 241F/241G. |
| Upgrade / rollback | Pin matching browser/runtime in the worker artifact; canary replacement and retain compatible prior image. Do not infer browser readiness from package presence. |

### DEP-05: Node Playwright and Vitest browser provider

| Field | Record |
| --- | --- |
| Current declared version/resource | package.json pins playwright 1.61.1, @vitest/browser-playwright 4.1.11 and vitest 4.1.11; browser config uses headless Chromium at 1440x900. |
| Consumer and required capability | Frontend runtime and visual test harness. |
| Compatible runtime / configuration | Resolve package-lock and installed packages; run real browser tests under a compliant Node runtime with approved theme/shell fixtures. |
| Current evidence / stage | Declared pins/config present; actual lock/installed state and fresh test results unverified. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Resolve package-lock and installed packages; run real browser tests under a compliant Node runtime with approved theme/shell fixtures. |
| Responsible phase | 241B/241I-L. |
| Upgrade / rollback | Treat Node and .NET Playwright consumers separately; their declared patch difference alone is not a defect. Do not force equality or use one install as proof for the other. |

### DEP-06: React/Vite/MUI and shared enterprise GUI

| Field | Record |
| --- | --- |
| Current declared version/resource | Declared ranges include React 19.2.8, React DOM 19.2.8, MUI/icons 9.3.1, Vite 8.2.0, router 7.18.2 and TypeScript ~6.0.2; exact lock resolutions not captured. |
| Consumer and required capability | Portal, Artifact authoring, operations, existing card/pill/theme. |
| Compatible runtime / configuration | Use installed repository primitives and record resolved versions; test Inventory/Artifact consumers during any extraction. |
| Current evidence / stage | package.json and package-lock identity present; canonical Inventory component source inspected. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Use installed repository primitives and record resolved versions; test Inventory/Artifact consumers during any extraction. |
| Responsible phase | 241I/241J/241K. |
| Upgrade / rollback | No new library or upgrade in this batch; rollback UI/component changes without dropping scope or evidence safety. |

### DEP-07: Governed editor, drag/drop and typed code editing

| Field | Record |
| --- | --- |
| Current declared version/resource | Existing Tiptap packages declared at 3.30.5 and governed rich-text infrastructure identified; a dedicated code editor/drag-drop choice is not established. |
| Consumer and required capability | Artifact Builder and long-form fields; reusable governed assets. |
| Compatible runtime / configuration | Inspect/reuse existing component APIs before choosing any additional dependency; assess accessibility, CSP, bundle/runtime cost, ownership and safe previews. |
| Current evidence / stage | Existing primitives are candidates, not proof of full new authoring capability. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Inspect/reuse existing component APIs before choosing any additional dependency; assess accessibility, CSP, bundle/runtime cost, ownership and safe previews. |
| Responsible phase | 241D/241E/241I/241J. |
| Upgrade / rollback | Pin any selected library only after official documentation, license/security and integration tests; keep draft model independent of a UI vendor. |

### DEP-08: PowerShell engine/modules and OS sandbox

| Field | Record |
| --- | --- |
| Current declared version/resource | pwsh command is available; version, approved Microsoft Graph modules and isolation host are not recorded. Windows runner project is a net9.0 library. |
| Consumer and required capability | Custom governed PowerShell collection and sealed Test Runs. |
| Compatible runtime / configuration | Verify exact engine/module set, safe parameter invocation, isolated process/cache, output controls, process tree termination and malicious cross-run isolation. |
| Current evidence / stage | Tool availability only; no sandbox or safe custom-script runtime proof. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Verify exact engine/module set, safe parameter invocation, isolated process/cache, output controls, process tree termination and malicious cross-run isolation. |
| Responsible phase | 241E/241G. |
| Upgrade / rollback | Build pinned runtime/module artifacts; no per-run latest-module install. Roll back worker images/capabilities without weakening sandbox controls. |

### DEP-09: Target PostgreSQL and migrations

| Field | Record |
| --- | --- |
| Current declared version/resource | Npgsql EF provider is declared; TenantDbContext/ArtyDbContext and Step176 migrations/history are listed. |
| Consumer and required capability | Target jobs/evidence; control-plane runner/capacity; canonical resolver. |
| Compatible runtime / configuration | Resolve actual EF CLI/provider versions; check model drift without applying migrations; test real provider/old/new tenant constraints before additive rollout. |
| Current evidence / stage | Schema source present; current model drift, applied databases and representative migration evidence not recorded. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Resolve actual EF CLI/provider versions; check model drift without applying migrations; test real provider/old/new tenant constraints before additive rollout. |
| Responsible phase | 241B/241G/241H/241M. |
| Upgrade / rollback | Explicit per-tenant rollout with backups and compatibility; no blind all-tenant update or destructive down migration of evidence history. |

### DEP-10: Delegated acquisition, consent and protected durable cache

| Field | Record |
| --- | --- |
| Current declared version/resource | MSAL/Identity.Web packages and sign-in wiring exist; live downstream consent/mapping/cache resources not captured. |
| Consumer and required capability | Attended collection and named-principal background execution. |
| Compatible runtime / configuration | Validate correct source/audience acquisition, target mapping, protected partitioned cache, revocation and interaction recovery with authorized environments. |
| Current evidence / stage | Sign-in source only; configured, deployed and live-tested authorization are not established. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Validate correct source/audience acquisition, target mapping, protected partitioned cache, revocation and interaction recovery with authorized environments. |
| Responsible phase | 241C/241G. |
| Upgrade / rollback | No silent app-only or service-account fallback. Version cache/authorization policy safely and revoke/disable new collection without leaking protected state. |

### DEP-11: Worker transport, durable queue/scheduler and capacity

| Field | Record |
| --- | --- |
| Current declared version/resource | Dispatcher, registry and capacity DI/services exist; complete Program excerpt is capped; executable host/transport/queue deployment not demonstrated. |
| Consumer and required capability | Web/Windows worker fleet, scheduled and manual batches. |
| Compatible runtime / configuration | Verify trusted machine transport, replay/expiry, outbox/inbox/recovery, recurrence and distributed lease fencing across control-plane/tenant stores. |
| Current evidence / stage | Some source present; packaging, deployment and live operation unverified. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Verify trusted machine transport, replay/expiry, outbox/inbox/recovery, recurrence and distributed lease fencing across control-plane/tenant stores. |
| Responsible phase | 241G. |
| Upgrade / rollback | Maintain compatible protocol/plan versions and drain/fence old attempts; operational rollback must preserve durable jobs and late-result denial. |

### DEP-12: Target storage, scanner, quarantine and BYOS

| Field | Record |
| --- | --- |
| Current declared version/resource | AuthorityAwareArtifactObjectStorage and Remote/Disabled backend candidates exist; live target stores/scanner endpoints not identified in the report. |
| Consumer and required capability | Evidence uploads, quarantine/QA, reference images and run diagnostics. |
| Compatible runtime / configuration | Verify narrow attempt-bound upload sessions, trusted hash checks, scanner outage behavior, canonical trust transitions and partial-upload reconciliation. |
| Current evidence / stage | Source candidates only; backend selection and environment/resource access unverified. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Verify narrow attempt-bound upload sessions, trusted hash checks, scanner outage behavior, canonical trust transitions and partial-upload reconciliation. |
| Responsible phase | 241H/241M. |
| Upgrade / rollback | Preserve immutable object versions and metadata reconciliation; disable collection on missing authority rather than falling back to Provider storage. |

### DEP-13: Secret-safe observability, audit and notifications

| Field | Record |
| --- | --- |
| Current declared version/resource | Artimation append-only audit/history source is present; deployment telemetry/notification bindings were not captured. |
| Consumer and required capability | Run lineage, owner reauthorization, failure alerts, diagnostics and audited exports. |
| Compatible runtime / configuration | Use canonical audit/notification infrastructure; test target/actor partitioning, bounded data, deduplication and safe internal correlation. |
| Current evidence / stage | Partial source inventory; recipient permissions, redaction/retention and live observability unverified. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Use canonical audit/notification infrastructure; test target/actor partitioning, bounded data, deduplication and safe internal correlation. |
| Responsible phase | 241I/241G/241M. |
| Upgrade / rollback | Retain immutable audit; rollback emitters/projections without event deletion or exposing raw script/token/customer content. |

### DEP-14: CI, infrastructure and deployment access

| Field | Record |
| --- | --- |
| Current declared version/resource | Scoped packaging inventory: Artimation-Production-Hardening.md, Step185-Tenant-Deployment-Automation.md, infrastructure/docker/docker-compose.dev.yml. docker and az commands are available. |
| Consumer and required capability | Supported hosted/private runner profiles and release pipeline. |
| Compatible runtime / configuration | Inventory actual resources/pipeline/profile access; record inaccessible gates as Blocked by deployment access only after an actual limitation is established. |
| Current evidence / stage | File/tool presence only. No Azure deployment, container daemon readiness, images, network policy, backup or operator permission has been verified. |
| License | Not checked in supplied evidence; verify exact resolved package/runtime distributions. |
| Vulnerability / support / SBOM | Not checked; official/current verification and scan evidence required. |
| Deployment location / access | Local source paths above are known; deployed environment/resources and permissions remain unverified. |
| Validation / acceptance | Inventory actual resources/pipeline/profile access; record inaccessible gates as Blocked by deployment access only after an actual limitation is established. |
| Responsible phase | 241G/241M; deployment operator not yet identified by supplied evidence. |
| Upgrade / rollback | Exact commands/resource IDs require verified environment wiring; use canary/disable/restore plans, never invent a successful deployment. |

## Immediate blocking observations

DEP-02: active Node is incompatible with the portal's declared engines range. Obtain a compliant exact version before accepting a new frontend baseline.

B-03: Application test inclusion is a separate baseline gap, not a package issue. Confirm evaluated Compile items before accepting discovery totals.

DEP-01: verify effective SDK selection; do not infer a required SDK migration from 9.0.316 versus installed 9.0.318 alone. No target-framework change is authorized by this documentation batch.
