# Artimation infrastructure deployment

The Runners page at `/compliance/artimation/runners` exposes **Check readiness → Review deployment → Deploy infrastructure → Test configuration** for the current Target Organization.

## Supported profile

The first executable profile is **ARTY development host**, explicitly enabled on a Windows API host in the Development environment. Other hosts and production environments return blocked readiness. This profile establishes a real testable deployment path; it does not claim automatic customer production infrastructure deployment.

The host administrator configures the approved runner bundle directory, PowerShell executable, fixed HTTPS API address and protected application-data directories through `Arty:ArtimationInfrastructure` and `Arty:ManagedEvidenceStorage`. Configuration contains no caller-supplied shell commands, application identifiers, certificates, directory identifiers or filesystem paths. The Target Organization's unique approved Commercial Entra identity mapping supplies directory authority.

Production client deployment requires a separately approved host adapter and infrastructure profile, durable process supervision, operational monitoring, certificate renewal and an authorized provisioning identity. The development administrator's Azure CLI session is never a production deployment credential.

## Selected capabilities

- **Browser Runner:** installs the approved Playwright Chromium dependency, creates a nonexportable certificate identity and starts the approved native Web Runner.
- **PowerShell Runner:** creates a separate certificate identity and starts the approved Windows Runner for governed Scripts. Enrollment does not establish readiness for every destination machine or Script.
- **ARTY-managed evidence storage:** installs the canonical hosted provider only on an unused validated Disabled registration. An operating provider, historical admission or upload reference requires the established storage transition procedure. Binary objects remain outside the database and the web root.
- **Production malware scanning:** the hosted production profile enables Defender for Storage on the managed Azure Blob evidence account and configures the API's managed identity for exact Log Analytics result and Blob ETag/hash verification. Development filesystem storage remains quarantined because it has no approved scanner. BYOS requires an equivalent approved adapter capability.

The dedicated development workload API emits v2 app-only tokens with `idtyp=app` and exposes only the `Artimation.Runner` application role. This operation does not alter existing Microsoft collector applications or grant Microsoft data-collection permissions. Collector Connections retain their independent credential references and consent requirements.

## Security and recovery

Server-side direct Target membership, Runner administration and Deployment view are required to inspect readiness. Deployment management is additionally required for mutations, and Storage management for selected storage installation. Delegated, assessment-scoped, foreign-Target and missing-permission contexts fail closed. The portal aborts stale reads and mutations when its authorization context changes.

Canonical tenant deployment requests and history preserve phases and results. Private target-specific receipts preserve created identities and certificates across interruption; repeat deployment reuses them. Failed provisioning remains a reviewable failure rather than silently erasing its history. Reusing an Active approved deployment may resume stopped owned processes while preserving native durable selectors and exact identity/configuration pins. It does not replay effects or supply a fresh health result; Test configuration must recheck runtime health.

An incorrect release binding may be repaired only for this deployment's unchanged, never-started registration: no authenticated heartbeat, capacity lease or persisted execution selector may exist. Canonical enrollment uses the expected registration token and preserves identity, organization and runner type. Existing operating configurations require review.

## Configuration verification

A launched process, enrollment timestamp or registration update is not runtime health. **Test configuration** requires a fresh authenticated heartbeat audit for every selected runner and the exact enrolled workload identity. Selected managed storage receives a random temporary canary through its real HTTPS upload/download endpoints, verifies the complete hash and bytes, and removes the object. Redirects, cookies, invalid TLS, missing ETags and unexpected response sizes fail verification. This canary is not Artifact evidence and creates no Evidence Version.

Configuration verification does not substitute for governed Script execution, Recipe execution, destination access, human MFA interaction or evidence materialization. These remain separate acceptance gates. Unsupported or failed checks never display a successful deployment result.

## Local validation checkpoint

The real API, canonical PostgreSQL databases and Vite portal provisioned Browser and PowerShell workloads through the GUI and passed configuration verification. Targeted authority, negative-path, recovery, filesystem integrity and permission-migration tests accompany the implementation. The broader Artifact GUI and Conditional Access collection side quest remain open.
