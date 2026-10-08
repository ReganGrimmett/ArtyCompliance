# Step 241M release validation

Status: IN PROGRESS. Step 241 is not complete and production release is not approved.
Branch: feature/tenant-foundation. Latest pushed functional checkpoint: `d52716e52b5f0ed3cb5a6068271f7ab78b999f8d`.

## Local gate evidence

| Surface | Current result |
| --- | --- |
| Solution/API/runner/Application compilation | Passed: 0 errors; existing warnings remain |
| Full API regression | Initial Step 241M run: 6,421 passed and one stale granular Evidence permission-count assertion failed. The assertion now checks both endpoint and service authorization; its full contract class passes 3/3. A final full rerun remains required after remaining M work |
| Full Application regression | Passed: 421/421 |
| Explicit real PostgreSQL Artimation acceptance | Repaired historical reference-image migration/restart cohort passes 5/5. Comprehensive explicit PostgreSQL final gate remains pending |
| Both EF model drift checks | Pending final gate; Defender scanner and dependency batches made no model or migration change |
| Portal TypeScript/unit/lint/production build | Full unit run reached 2,608/2,609 with one extracted-header responsive contract failure. Narrow repair passes 8/8; all other cases were green. Full lint and production build pass on Node 24.20.0 |
| Full Artimation browser acceptance | Local Artimation-only Chromium gate established across 29/29 files and 209/209 checks; authenticated deployed acceptance remains pending |
| NuGet known-vulnerability scan | Refreshed at clean checkpoint 3a9e22f: every solution project reports no known vulnerable packages |
| npm known-vulnerability scan | Refreshed at clean checkpoint 3a9e22f: 0 vulnerabilities across 356 installed dependency entries |
| Repository dependency SBOM | CycloneDX 1.6 inventory regenerated from clean checkpoint 3a9e22f: 458 components, dirty=false, SHA-256 D0CCB1AD449711707CB3350FAC380E780A2188ACEB4859BA90A0DD77E8EF9154. Regenerate once more from the final release commit |

## Scoped hardening

Axios 1.19.0 was replaced with pinned 1.20.0. This matches the maintained security release at <https://github.com/axios/axios/releases/tag/v1.20.0>. The installed runtime exposed a lowercase stale Authorization header surviving sign-out. The API client now uses case-insensitive header set/delete operations and preserves configured-token precedence. Ten tests cover header casing, token rotation, queued sign-out, cancellation and JSON transport.

Transitive development dependency brace-expansion 5.0.9 was updated within its existing dependency range to 5.0.12 for <https://github.com/advisories/GHSA-q2hr-2g5m-vwhr>. A fresh audit then identified `source-map-js` below 1.2.2 through PostCSS/Vite; the compatible transitive version is now 1.2.2 for <https://github.com/advisories/GHSA-68fv-2mgg-jv7q>. The current audit reports zero known vulnerabilities. These results are observations from 6 October 2026, not a guarantee against unknown vulnerabilities.

The Artifact header summary now uses one column at narrow mobile widths, two at small widths, four at medium widths and the approved four-summary/two-metric layout at large widths. The responsive source contract follows the extracted implementation instead of its wrapper.

The original portal main bundle was 3,123.80 kB (821.67 kB gzip). The current production build is 2,487.82 kB (645.36 kB gzip). `ArtimationRunsPage` (4.95 kB) and `ArtimationRunDetail` (15.06 kB) now emit as separate lazy chunks; the prior ineffective Runs-page dynamic-import warning is gone. TypeScript, focused lint, 61 affected Chromium checks and the production build pass. Vite still reports the generic main chunk above 500 kB, so broader bundle decomposition and final navigation performance acceptance remain open M work.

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

Clean-checkpoint release inventory at `3a9e22f` records .NET SDK 9.0.318 with .NET/ASP.NET 9.0.20, Node 24.20.0, npm 11.19.0 and Playwright 1.61.1. npm reports zero known vulnerabilities; every solution project reports no known vulnerable NuGet packages. The CycloneDX 1.6 inventory contains 458 components and reports a clean source tree. Final release evidence must regenerate these inventories after the last release commit.
## Deployed acceptance boundary

The deployment runbook and native runner host documentation retain authentic Entra, network-level egress, real hosted storage/BYOS and live provider collection as release gates. Local intercepted identity endpoints, synthetic executors and storage test adapters cannot satisfy those gates.

Required external evidence includes an authorized nonproduction Actor/Target/Assessment matrix; enrolled runner and accessible workload certificate; actual API/cloud identity and storage profiles; egress enforcement; hosted/BYOS destinations; supported sovereign-cloud fixtures; live Entra Users CSV collection; matching metadata/object backup and restore; deployment dependency/SBOM scan; and pinned browser/runtime evidence. Use secure references and never place credential values in this report, roadmap state or the live dashboard.

Step 241M remains incomplete until the comprehensive local and deployed gates pass. Do not begin Step 242.
