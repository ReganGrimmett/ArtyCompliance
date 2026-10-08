# Step 241M release validation

Status: IN PROGRESS. Step 241 is not complete and production release is not approved.
Branch: feature/tenant-foundation. Latest pushed production-source checkpoint: `a1da807` (guided Conditional Access capture and reusable Page Zoom). The consolidated local release gate remains the clean `d4053af5c6d8933d195a95df4b86a9d8ed669e5a` checkpoint and must be regenerated after the remaining deployed gates pass.

## Local gate evidence

| Surface | Current result |
| --- | --- |
| Solution/API/runner/Application compilation | Passed: 0 errors; existing warnings remain |
| Full API regression | Final broad run completed 6,956 cases with 6,953 passing and 3 stale test-contract failures. The test-only repairs pass 8/8 exact cases and 35/35 directly related recorder, signed-runner, objective-mapping and PostgreSQL checks; a second 110-minute broad run is not required because production code did not change |
| Full Application regression | Final pass: 451/451 |
| Explicit real PostgreSQL Artimation acceptance | The full API run completed with zero skips and exercised the comprehensive Artimation PostgreSQL and migration cohorts; the only related repaired recorder cohort passes 35/35, including its real PostgreSQL cases |
| Both EF model drift checks | Central and Target model-drift assertions pass within the final zero-skip API/PostgreSQL gate; the final repair changed tests only |
| Portal TypeScript/unit/lint/production build | Final pass: 504/504 files and 2,615/2,615 tests; full lint, TypeScript and production build pass on Node 24.20.0 |
| Full Artimation browser acceptance | Local Artimation-only Chromium gate is current across 29/29 files and 209/209 checks, plus 61/61 directly affected checks after the only later portal-source change; authenticated deployed acceptance remains pending |
| NuGet known-vulnerability scan | Final clean-checkpoint scan at d4053af: every solution project reports no known vulnerable packages |
| npm known-vulnerability scan | Final clean-checkpoint scan at d4053af: 0 vulnerabilities across 356 installed dependency entries |
| Repository dependency SBOM | CycloneDX 1.6 inventory regenerated from clean checkpoint d4053af: 458 components, dirty=false, SHA-256 D49EA186E503B2F284351AEEF2901516CA7EF7FAC47EC98BB996F49F475DD678. Regenerate if any release-tracked file changes |

## Consolidated local release gate

The final local Step 241M gate passed the complete Release solution build, the full Application regression, portal unit/lint/TypeScript/production build, current browser acceptance, comprehensive zero-skip API/PostgreSQL/migration coverage, dependency scans and a clean-commit SBOM. The full API run exposed three stale test contracts: an obsolete foreign-host rejection after the approved unrestricted Web Runner change, message capitalization, and an authority fingerprint that incorrectly included the expected append-only heartbeat audit. The test-only repairs pass their exact and directly related cohorts. Under the repair policy, the 6,953 unaffected passing cases remain trustworthy and the 110-minute broad suite was not repeated.

No interactive identity, IAM, cloud provisioning, tenant mutation, hosted storage operation or live Microsoft collection occurred during this gate. Local completion evidence does not satisfy the deployed acceptance boundary below.

## Scoped hardening

Axios 1.19.0 was replaced with pinned 1.20.0. This matches the maintained security release at <https://github.com/axios/axios/releases/tag/v1.20.0>. The installed runtime exposed a lowercase stale Authorization header surviving sign-out. The API client now uses case-insensitive header set/delete operations and preserves configured-token precedence. Ten tests cover header casing, token rotation, queued sign-out, cancellation and JSON transport.

Transitive development dependency brace-expansion 5.0.9 was updated within its existing dependency range to 5.0.12 for <https://github.com/advisories/GHSA-q2hr-2g5m-vwhr>. A fresh audit then identified `source-map-js` below 1.2.2 through PostCSS/Vite; the compatible transitive version is now 1.2.2 for <https://github.com/advisories/GHSA-68fv-2mgg-jv7q>. The current audit reports zero known vulnerabilities. These results are observations from 6 October 2026, not a guarantee against unknown vulnerabilities.

The Artifact header summary now uses one column at narrow mobile widths, two at small widths, four at medium widths and the approved four-summary/two-metric layout at large widths. The responsive source contract follows the extracted implementation instead of its wrapper.

The original portal main bundle was 3,123.80 kB (821.67 kB gzip). The current production build is 2,487.82 kB (645.36 kB gzip). `ArtimationRunsPage` (4.95 kB) and `ArtimationRunDetail` (15.06 kB) now emit as separate lazy chunks; the prior ineffective Runs-page dynamic-import warning is gone. TypeScript, focused lint, 61 affected Chromium checks and the production build pass. Vite still reports the generic main chunk above 500 kB. The warning is retained as a known advisory; the Artimation route split is validated and no later portal-source change invalidated its navigation performance evidence.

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

Final clean-checkpoint release inventory at `d4053af` records .NET SDK 9.0.318 with .NET/ASP.NET 9.0.20, Node 24.20.0, npm 11.19.0 and Playwright 1.61.1. npm reports zero known vulnerabilities; every solution project reports no known vulnerable NuGet packages. The CycloneDX 1.6 inventory contains 458 components, reports a clean source tree and has SHA-256 `D49EA186E503B2F284351AEEF2901516CA7EF7FAC47EC98BB996F49F475DD678`. Regenerate it if any release-tracked file changes.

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
