# Step 241 Test Ledger

<!-- STEP241B3F_BEGIN -->
## Reconciled baseline: Step 241B.3F

Validated source: feature/tenant-foundation at
3c989e95d346af7a4e138c8df1f24378aad2c98b plus the one-line
Artimation\**\*.cs inclusion in Arty.Application.Tests.csproj.

This section supersedes earlier baseline NOT RUN/blocked observations
for the checks listed below. Earlier logs remain historical evidence.
No successful check was rerun by 241B.3F.

| Gate | Recorded result | Qualification |
| --- | --- | --- |
| Application compilation | Succeeded; zero warnings/errors in 241B.3C | Five evaluated source files; default compilation remains disabled. |
| Application discovery | Six restored Artimation cases discovered | Existing tests, not newly authored security acceptance. |
| Application regression | 12 total, 12 passed, zero failed/skipped | Six Artimation cases plus six Evidence cases. |
| Solution build | Succeeded; zero errors, 59 warnings in 241B.3E | Incremental recovery build, not a clean rebuild or warning-free certification. |
| API regression | 3569 total/executed/passed; zero failed/notExecuted | Fresh Api.trx; restored Application cases are not added to this total. |
| Portal regression | 484 files; 2484 passed; zero failed/pending/todo | Recorded under Node v24.20.0 and npm 11.19.0. |
| Portal build | Production bundle generated | Existing dynamic-import, chunk-size and timing diagnostics retained. |
| Portal lint | Completed with no reported findings | Original command output retained. |
| Chromium regression | 18 files; 263 passed; zero failed/pending/todo | 34 act warnings; not a warning-free browser run. |
| Tenant model drift | No changes since last migration | Model comparison only; no database update. |
| Control-plane model drift | No changes since last migration | Model comparison only; no database update. |

### Open diagnostic dispositions

| ID | Observed diagnostic | Responsible work and acceptance |
| --- | --- | --- |
| BASE-W01 | 59 compiler/analyzer warnings in the recovery solution build. Two production nullable diagnostics were also observed in the earlier blocked build. | Existing component/test maintenance, with 241M release review. Retain both observations; incremental output does not prove the earlier production warnings disappeared. Do not weaken nullable/analyzer settings. |
| BASE-W02 | 34 React act warnings in ApplicationUsersDirectory.runtime.browser.tsx across light/dark scenarios. | Shared browser-harness maintenance during 241I regression work, before 241M release decision. Revalidate the affected interactions and complete suite; do not silence console output or remove assertions. |
| BASE-W03 | Ineffective dynamic import and oversized portal bundle diagnostics. Build also emitted plugin timing information. | Shared routing/performance work in 241I and 241M. Measure actual impact and preserve routing/security behavior; do not merely raise warning thresholds. Timing information is recorded, not classified as a failed test. |

The API file lock was an environmental build obstruction. Recovery
verified and stopped only this checkout's Arty.Api executable. The API
was not automatically restarted. The failed 241B.3D API/EF build stages
do not count as executed failing tests or model-drift results; 241B.3E
supplies their successful replacement evidence.

Unavailable live acceptance is not included in the passing totals.
Cases A-G, authentic delegated acquisition, production worker/sandbox,
storage/BYOS, actual database rollout, and ten-screen acceptance remain
open according to their owning phases. No new feature tests were authored
during this baseline; six previously excluded cases were restored.

### Original evidence identities

| Evidence | Original run | SHA-256 |
| --- | --- | --- |
| Application | Step241B3C_20261001_161207_221\Step241B3C_ApplicationValidation.txt | C483F3157EC88FD598B610E2411F47EF1C86DDC37AB5A60FC52CF2337273393D |
| Portal | Step241B3D_20261001_162816_845\Step241B3D_RemainingBaseline.txt | 1161D905E4CF448AABC1C2A6254312ADABCD4E5C931EE40C233B3D6658BECEB7 |
| Backend | Step241B3E_20261001_165627_755\Step241B3E_BackendRecovery.txt | FE139FFCA043C3D47C1E9556F26A401100D8749DED55A48918DE346F45615B35 |
<!-- STEP241B3F_END -->


<!-- STEP241B3C_VERIFIED_BEGIN -->
## Verified Application baseline: Step 241B.3C

Evidence: Step241B3C_20261001_161207_221/Application.trx and the
user-supplied Pasted text(20261001-161532).txt.

- Evaluated compilation: five source files, comprising three Artimation
  files and two Evidence files.
- Application build: succeeded, zero warnings, zero errors.
- Restored Artimation discovery: six of six cases.
- Complete Application regression: twelve passed, zero failed,
  zero skipped or not executed.
- Composition: six existing Artimation cases and six existing Evidence cases.
- New test cases authored: zero.
- Production code changed by the inclusion repair: none.

This verifies test inclusion and the existing Application assertions.
It does not establish live delegated collection, worker deployment,
tenant isolation, or trusted Assessment evidence materialization.

Next unfinished gate: Step241B.3D remaining solution/API, portal/browser
and model-drift baseline. Its results require reconciliation before
Step241B is closed. No staging or commit is authorized by this record.
<!-- STEP241B3C_VERIFIED_END -->


<!-- STEP241B3B_BEGIN -->
## Latest evidence: Step 241B.3B implementation

Source: Step241B3A_RuntimeAndTestInclusion_20261001_154524_641.txt.
Reviewed HEAD: 3c989e95d346af7a4e138c8df1f24378aad2c98b.

Observed in 241B.3A:
- Effective Node v24.20.0; npm 11.19.0; .NET SDK 9.0.318.
- Node PATH selection applies only to the existing PowerShell process.
- Application test evaluation included two Compile items.
- The three reviewed Artimation test sources were excluded from both evaluated projects.
- No build, executable discovery or test run was performed.

Prepared in 241B.3B:
- Add Artimation\**\*.cs alongside Evidence\**\*.cs.
- Preserve EnableDefaultCompileItems=false.
- Preserve package references, project references and all three test sources.
- Expected Application Compile items after evaluation: five.
- Expected restored Artimation test cases: six existing Fact declarations.
- New executable test cases authored in this batch: zero.
- Full Application test total: not yet established.

Coverage classification:
These six cases provide existing service smoke coverage. They do not establish
HTTP authorization, tenant isolation, persistence, recipe publication,
delegated collection, worker execution or trusted evidence materialization.
Their method names are not proof of those capabilities.

Validation status:
Project XML and source-preservation checks only. Compilation, test discovery,
test outcomes and the fresh full baseline remain pending.
Next validation: Step241B.3C. Build the newly included sources normally; do not
use --no-build. Reconcile actual discovered and executed counts before closure.

This entry supersedes earlier runtime/inclusion observations only where
explicitly stated. Step241B remains open.
<!-- STEP241B3B_END -->


Inspection checkpoint: `3c989e95d346af7a4e138c8df1f24378aad2c98b` on `feature/tenant-foundation`.
Inspection timestamp: 2026-10-01T15:04:21.9285600Z.

## Current evidence

The 241B.1R2 report ran NO tests, builds, migrations or deployments. Current fresh baseline totals are UNKNOWN. Historical Step240R9 results are historical only; no count has been seeded as a Step241 pass.

Step241B.2 creates six documentation records. It adds zero production source files and zero executable test files. Its post-write file/count/hash/whitespace checks are documentation structural checks, not product unit, HTTP, browser, integration or deployment tests.

## Baseline prerequisites

1. Resolve the active Node mismatch against package.json without weakening engines. Record exact Node/npm and effective .NET SDK versions.
2. Evaluate Application test Compile items. Evidence-only explicit inclusion cannot establish coverage for the three listed Artimation test sources. Review compatibility before any inclusion repair.
3. Confirm lockfile/restored versions, actual local CLI availability and test configuration; do not install an unpinned latest package.

## Prospective validation entry points

These are recorded command entry points, NOT executed results. The next numbered validation response supplies execution order and any discovered prerequisite repair. Do not run them as part of the documentation implementation.

| Gate | Recorded command / check | Result and totals |
| --- | --- | --- |
| Toolchain | `node --version`; `npm.cmd --version`; `dotnet --version`; compare to repository requirements | NOT RUN for new baseline; captured Node mismatch remains open |
| Evaluated Application test inclusion | Resolve evaluated MSBuild Compile items, then `dotnet test .\tests\Arty.Application.Tests\Arty.Application.Tests.csproj --list-tests` | NOT RUN; do not infer absence/presence solely from filenames |
| Solution compilation | `dotnet build .\ArtyCompliance.sln` | NOT RUN; warnings/errors not measured |
| Targeted API Artimation regression | `dotnet test .\tests\Arty.Api.Tests\Arty.Api.Tests.csproj --filter FullyQualifiedName~Artimation --nologo --verbosity minimal` | NOT RUN; discover actual count |
| Full API regression | `dotnet test .\tests\Arty.Api.Tests\Arty.Api.Tests.csproj --nologo --verbosity minimal` | NOT RUN; current total/pass/fail/skip unknown |
| Application regression | `dotnet test .\tests\Arty.Application.Tests\Arty.Application.Tests.csproj --nologo --verbosity minimal` | NOT RUN; interpreted only with evaluated inclusion |
| Portal unit/contract regression | From apps/arty-portal: `npm.cmd run test` | NOT RUN; Node prerequisite open |
| Portal production build | From apps/arty-portal: `npm.cmd run build` | NOT RUN; Node prerequisite open |
| Portal lint | From apps/arty-portal: `npm.cmd run lint` | NOT RUN; Node prerequisite open |
| Full real-browser regression | From apps/arty-portal: `npm.cmd run test:browser` | NOT RUN; count actual selected/discovered cases; screenshot capture modes must not silently update baselines |
| Model drift | Existing `dotnet ef migrations has-pending-model-changes` entry point for TenantDbContext and ArtyDbContext using apps/arty-api/Arty.Api.csproj | NOT RUN; resolve EF CLI/version and both contexts before execution; no database update |
| Real-provider / worker / authorization / storage | Exact existing harness prerequisites and commands require verified source/environment wiring | NOT RUN; separate unavailable-environment gates from passed/skipped |
| Visual / usability | ART-01..ART-06 and OPS-01..OPS-04, guide viewport/interaction matrix | NOT RUN for Step241 |

## Required result fields for every run

Record step/requirement IDs, actual command, source HEAD and dirty state, runtime/package identities, execution time, result/report location, total, passed, failed, skipped and unavailable-environment cases. Record warnings separately. Save artifacts in run-specific locations; do not reuse a stale log or screenshot as evidence of a new run.

Baseline mismatch or unexpected test counts require investigation before commit. Do not use --no-build for newly added test files. Do not append $LASTEXITCODE guard blocks after build/test/lint commands. The product runner still must inspect its own child-process exit status.

## Mandatory integration matrix

| Case | Acceptance | Current result |
| --- | --- | --- |
| A | Exact real Entra-format PowerShell CSV, sealed/tested/published, selected Assessment, correct delegated identity and canonical evidence association | NOT RUN; actual authorized source script/sample not established by this baseline |
| B | Real authorized portal recorder/browser screenshot/download with provenance | NOT RUN |
| C | Valid preauthorized retry/fallback with output completeness; security denial never enters weaker fallback | NOT RUN |
| D | One Provider recipe, two clients, concurrent identical output names, separate auth/workspaces/databases/storage | NOT RUN |
| E | Assessment 1 collection does not satisfy Assessment 2 or alter finalized historic package versions | NOT RUN |
| F | Supported delegated background execution plus separate interaction-required safe block/notification case | NOT RUN |
| G | Duplicate submit/delivery, timeout/cancel/dead worker/expiry/late output/materialization retry creates no duplicate authoritative output | NOT RUN |

## Phase closure

241B is OPEN until discovery/runtime/baseline evidence is recorded and every required capability has an assigned remediation. C-M acceptance remains OPEN. A documentation integrity pass closes only the current register-writing batch.
