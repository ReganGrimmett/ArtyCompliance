# Step 241M release validation

Status: IN PROGRESS. Step 241 is not complete and production release is not approved.
Branch: feature/tenant-foundation. Latest pushed production-source checkpoint: `f908c61` (audited Assessment current-version admission plus roadmap checkpoint), verified pushed to `origin/feature/tenant-foundation`. The consolidated broad local gate remains based at `95bfe0c`; later changed surfaces use the targeted validation recorded below.

## Local gate evidence

| Surface | Current result |
| --- | --- |
| Solution/API/runner/Application compilation | Passed: 0 errors; existing warnings remain |
| Full API regression | The broad run completed 7,022 cases with 6,983 passing and 39 bounded stale/race failures. Repairs for all four failure categories pass 110/110 exact and directly related checks. The unaffected 6,983 results remain trustworthy under the repair policy |
| Full Application regression | Final pass: 479/479 |
| Explicit real PostgreSQL Artimation acceptance | The zero-skip broad API run exercised the comprehensive Artimation PostgreSQL and migration cohorts; repaired Assessment selection and canonical evidence-projection cohorts are included in the 110/110 repair pass |
| Both EF model drift checks | Central and Target model-drift assertions pass within the zero-skip API/PostgreSQL gate. The later requirement-history index migration has a clean Target model-drift check and was applied successfully to the verified local tenant database |
| Portal TypeScript/unit/lint/production build | The broad unit run completed 2,630 checks with 2,629 passing and one stale text contract; the repaired file passes 7/7. Full lint, focused repair lint, TypeScript and production build pass on Node 24.20.0 |
| Full Artimation browser acceptance | The Artimation-only Chromium run completed 31 files and 215 checks with 206 passing and nine stale contract/accessibility failures. The seven affected files pass 46/46 after repair, establishing an effective 215/215 local gate; authenticated deployed acceptance remains pending |
| NuGet known-vulnerability scan | Final clean-checkpoint scan at 95bfe0c: every solution project reports no known vulnerable packages |
| npm known-vulnerability scan | Final clean-checkpoint scan at 95bfe0c: 0 vulnerabilities across 356 installed dependency entries |
| Repository dependency SBOM | CycloneDX 1.6 inventory regenerated from clean production-source checkpoint f908c61: 458 components, dirty=false, SHA-256 8168B3743EB3637E4A7366E00E624BAF5301887F914F928EB84E872E005DDD6A |

## Consolidated local release gate

The refreshed local Step 241M gate at `95bfe0c` passed the complete Release solution build, full Application regression, effective full API coverage, portal unit/lint/TypeScript/production build, effective 215-check Artimation Chromium acceptance, comprehensive zero-skip PostgreSQL/model/migration coverage, dependency scans and a clean-commit SBOM. The API repair aligns extracted canonical evidence-projection contracts, canonical Artifact-owned Recipes and the bounded Conditional Access render probe. The browser repair aligns Authentication Source wording, artifact-owned creation and activation, collection-session receipts and color contrast. Under the repair policy, passed unaffected broad results were retained and only failed or directly affected cohorts were rerun.

No interactive identity, IAM, cloud provisioning, tenant mutation, hosted storage operation or live Microsoft collection occurred during this gate. Local completion evidence does not satisfy the deployed acceptance boundary below.

## Scoped hardening

Axios 1.19.0 was replaced with pinned 1.20.0. This matches the maintained security release at <https://github.com/axios/axios/releases/tag/v1.20.0>. The installed runtime exposed a lowercase stale Authorization header surviving sign-out. The API client now uses case-insensitive header set/delete operations and preserves configured-token precedence. Ten tests cover header casing, token rotation, queued sign-out, cancellation and JSON transport.

Transitive development dependency brace-expansion 5.0.9 was updated within its existing dependency range to 5.0.12 for <https://github.com/advisories/GHSA-q2hr-2g5m-vwhr>. A fresh audit then identified `source-map-js` below 1.2.2 through PostCSS/Vite; the compatible transitive version is now 1.2.2 for <https://github.com/advisories/GHSA-68fv-2mgg-jv7q>. The current audit reports zero known vulnerabilities. These results are observations from 6 October 2026, not a guarantee against unknown vulnerabilities.

The Artifact header summary now uses one column at narrow mobile widths, two at small widths, four at medium widths and the approved four-summary/two-metric layout at large widths. The responsive source contract follows the extracted implementation instead of its wrapper.

The original portal main bundle was 3,123.80 kB (821.67 kB gzip). The current production build is 2,495.93 kB (647.69 kB gzip). `ArtimationRunsPage` (4.95 kB) and `ArtimationRunDetail` (15.06 kB) remain separate lazy chunks. TypeScript, focused lint, effective 215-check Chromium acceptance and the production build pass. Vite still reports the generic main chunk above 500 kB. The warning is retained as a known advisory; the Artimation route split remains validated.

Generate the repository dependency inventory after restore/install with `tools/Get-ArtimationReleaseInventory.ps1`. It inventories resolved production .NET assets and the portal lock, including development dependencies. It does not attest container/OS packages, browser binaries, identity credentials, external services or complete licenses. Inventory artifacts belong to the ignored local work directory and must be regenerated from the final clean release commit and included in release evidence separately.

## Runtime support

Official review on 5 October 2026: the [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy) lists .NET 9 in maintenance through 10 November 2026. Local SDK 9.0.318 resolves installed .NET/ASP.NET/WindowsDesktop 9.0.20 runtimes. The repository declares 9.0.18 framework NuGet packages, whose scan reports no known vulnerabilities. Actual deployed runtime patch and the short support horizon must still be verified before release. No target-framework migration or SDK provisioning is inferred from a passing build.

The repository requires Node `>=24.20.0 <25`. Node 24.20.0 is now installed and was used for full lint and production build validation. Node 24 support runs through April 2028 under the existing engine policy.

## Evidence malware scanning

Commit `c55a2648e4987085625febc56b07418b2b0552d6` implements the production Defender for Storage result adapter and bounded quarantine progression. Defender scans the exact evidence object in Azure Blob Storage; the tenant evidence database records immutable identity, scan attempts, disposition and release/rejection state. Clean release requires the configured storage resource and Blob URI, Defender ETag, byte count and recomputed SHA-256 to match the quarantined Evidence Version. Missing, malformed, stale, unsupported, mismatched or unavailable results stay quarantined or become recoverable errors. The affected Defender/quarantine surface passes 33/33 and API startup passes with scanning disabled by default.

Authentic cloud acceptance is still required: bind ARTY-managed evidence to the configured production Blob container, enable Defender on-upload scanning and authenticated Log Analytics results, grant least-privilege managed-identity access, then prove harmless-clean release, approved EICAR rejection, recovery, and tenant/object mismatch denial. BYOS must provide equivalent authenticated scanning and exact-object proof or remain fail closed.

The production control-plane contract now binds hosted or approved BYOS storage to the exact Target data-authority instance and epoch. Test configuration generates a fresh 256-bit challenge and requires a bounded receipt proving metadata/object recovery, exact manifests and restored-object hashes, historical-version access, Target isolation and audit reconstruction under the configured immutable backup policy. The focused infrastructure suite passes 63/63. This is local adapter-contract validation; matching metadata/object backup and restore on authentic hosted and BYOS infrastructure remains a deployed release gate.

## Local sovereign and cross-target readiness

The production infrastructure, certificate-token and intercepted MSAL wire suites pass 92/92. They verify target-scoped managed-identity control-plane requests and receipts, Commercial and US Government issuer boundaries, exact tenant/resource scopes, certificate-only workload identity, certificate removal and expiry fences, and real MSAL client-assertion behavior without external identity calls. Existing Connection governance continues to accept the supported Commercial, GCC and GCC High values while unsupported or mismatched execution profiles fail closed.

The mandatory affected cross-target surface passes 457/457. It covers Organization A execution with Organization B Connection/version, Artifact and Assessment selection, foreign execution bindings, lease completion and settlement, output staging and materialization, storage/evidence authority, credential/runtime binding, governed downloads, retry/continuation, runner selection and Test Run target changes. These are local deterministic negative-path and integration checks; authentic two-organization deployed routing and external storage remain part of the final deployed gate.

The refreshed clean production-source inventory at `f908c61` records 458 CycloneDX 1.6 components, reports `dirty=false` and has SHA-256 `8168B3743EB3637E4A7366E00E624BAF5301887F914F928EB84E872E005DDD6A`. The dependency versions and zero-vulnerability results remain unchanged from the `95bfe0c` consolidated gate because no dependency manifests changed.

## Assessment current-version admission

Commit `8cf6c47` makes an explicit collection against an open Assessment use the Artifact's currently activated immutable publication and Recipe. A stale current requirement advances transactionally with an `ArtifactCollectionRequirementAdvanced` revision, resets its current collection status and gains versioned current control bindings. Prior executions, evidence and binding rows retain their original publication and Recipe pins. Current Assessment evidence and Objective projections select only the current requirement version.

The affected API and test projects build, focused admission/projection checks pass 66/66, affected PostgreSQL admission/restart/rollback/shared-session checks pass 5/5, Target model drift is clean, and migration `20261009203405_Step241MAssessmentArtifactRequirementVersionHistory` applied successfully to the verified local tenant database. The rebuilt API is healthy. On 9 October 2026, the real three-Artifact Assessment collection passed with one interactive Microsoft sign-in and one sealed session/runner. Conditions and Target Resources used Recipe v1; Conditional Access Policy used its current working Recipe v5. All three produced one released PNG (evidence v5, v3 and v13). Immutable mapping snapshots and effective Assessment Objective associations matched at 44, 13 and 8. The real portal showed all three as Succeeded and Collected · Available; Policy and Conditions in-page previews were inspected, and the Policy PNG downloaded directly to Downloads. The user confirmed the working result. The browser tool prohibited the blob new-tab action, so that separate check is not claimed. Temporary diagnostics were removed. No production-source change or broad regression rerun was required.

## Deployed acceptance boundary

The deployment runbook and native runner host documentation retain authentic Entra, network-level egress, real hosted storage/BYOS and live provider collection as release gates. Local intercepted identity endpoints, synthetic executors and storage test adapters cannot satisfy those gates.

Required external evidence includes an authorized nonproduction Actor/Target/Assessment matrix; enrolled runner and accessible workload certificate; actual API/cloud identity and storage profiles; unrestricted-network deployment verification; hosted/BYOS destinations; supported sovereign-cloud fixtures; live Entra Users CSV collection; matching metadata/object backup and restore; deployment dependency/SBOM scan; and pinned browser/runtime evidence. Use secure references and never place credential values in this report, roadmap state or the live dashboard.

Step 241M remains incomplete until the comprehensive local and deployed gates pass. Do not begin Step 242.

## Current deployment-configuration reconciliation — 8 October 2026

The repository contains the production control-plane client, hosted/BYOS storage binding, Defender result verifier, backup/recovery receipt contract, sovereign-cloud validation and the permission-aware GUI deployment flow. No additional placeholder configuration or user-selectable infrastructure field is required in product code. The current environment remains deliberately on the validated development-host profile.

The remaining production acceptance requires operator-owned values and deployed resources rather than inferred source defaults:

- `Arty:ArtimationInfrastructure:DeploymentProfile=ProductionControlPlane` with `Production.Enabled`, the approved HTTPS control-plane endpoint, managed-identity scope and optional user-assigned identity, cloud environment, region, immutable release version/hash and fixed ARTY API origin.
- For hosted storage, the approved remote adapter endpoint and protected credential reference, exact Blob object-host boundary and Target root, plus an immutable backup-policy reference. BYOS may instead retain its exact approved registration and must provide equivalent object/scanner authority or remain fail closed.
- `Artifacts:MalwareScanning:DefenderForStorage` with the exact Log Analytics workspace, Azure storage resource, Blob container, allowed Blob hosts, result endpoint and optional managed-identity client identifier. Defender must be enabled on that storage account and its result-delivery/IAM path must exist before the API profile is enabled.
- An authorized second development workspace for the same acceptance identity to perform the authentic Organization A/B routing test.

The API startup validators reject incomplete production profiles, and the Runners GUI reports blocked readiness until these inputs are present. Values, credentials and identifiers must come from the approved nonproduction deployment; none are invented or written to source control. While interactive Microsoft access is deferred, all local and runner-fleet checks may continue, but authentic deployment, clean/EICAR, backup/restore and second-workspace results remain unclaimed.
