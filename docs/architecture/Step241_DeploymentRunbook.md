# Step 241 Deployment Runbook

Status: baseline planning record, not a completed deployment procedure or release approval.
Source checkpoint: `3c989e95d346af7a4e138c8df1f24378aad2c98b`. Guide sections 8-9, 20-23 control this record.

## Known source boundary

Inspected projects target net9.0. Web and Windows runner csproj files shown are libraries, not proven executable hosts. API DI registers registry/capacity/dispatcher services. The scoped deployment index identifies existing hardening/deployment documentation and development compose. It does not establish that other deployment artifacts are absent or that any profile is deployed.

Existing references: `docs/architecture/Artimation-Production-Hardening.md`, `docs/architecture/Step185-Tenant-Deployment-Automation.md`, `infrastructure/docker/docker-compose.dev.yml`.

Do not overwrite these established documents or infer cloud resources from their names.

## Profiles and access ledger

| Profile | Source/package stage | Deployed stage | Live test stage | Access |
| --- | --- | --- | --- | --- |
| Hosted public-address collection | Runner/service foundation present; executable host/package not verified | Not verified | Not run | Not assessed |
| Explicit private-network runner | Exact host/network profile not verified | Not verified | Not run | Not assessed |
| Hosted authoritative object storage | Authority-aware/remote/disabled source candidates | Actual selection/resource not verified | Not run | Not assessed |
| Organization-controlled BYOS | Canonical logical boundary required; actual offered adapter/profile not verified | Not verified | Not run | Not assessed |
| Future self-hosted compatibility | Preserve logical tenant/auth/protocol/lifecycle contracts | No deployment claim | Not run | Not assessed |

'Blocked by deployment access' is recorded only when an actual access restriction prevents a named gate. Lack of a test is not evidence that permission was denied.

## Required deployment inputs before issuing mutating commands

Record the authorized nonproduction target/Assessment fixtures, actor and collection principal, external source tenant mapping, cloud/profile, worker workload identity and protocol/build, database authority/schema state, object storage/scanner destination, runtime/module/browser versions, network allowlists, telemetry/retention and backup/restore points. Keep credential values, token caches and browser state out of shared reports.

The current report does not provide resource group names, subscription/environment IDs, image registries/digests, worker service names, secret references, offered BYOS endpoints or current CI deployment permissions. No executable deployment command using invented values is supplied.

## Rollout sequence and validation gates

| Sequence | Required action | Evidence before proceeding | Owner phase |
| --- | --- | --- | --- |
| 1 | Close compatible-runtime and evaluated-test baseline; inspect current production support/license/security using official sources before a version change | Exact versions, resolved packages, test ledger and scan/support decision | 241B / 241M |
| 2 | Complete target/source mapping, granular permissions and delegated lifecycle | Cross-target/auth/Assessment denial tests; authorized acquisition smoke where available | 241C |
| 3 | Version workflow/runtime contracts and prepare additive schema changes | Legacy recipe/fingerprint compatibility and representative database migration tests | 241D / 241G / 241H |
| 4 | Build isolated pinned worker artifacts and authenticated transport | No host-secret/container-socket exposure; egress deny; protocol/lease replay and process cleanup tests | 241E / 241F / 241G |
| 5 | Stage API/worker/schema compatibility in nonproduction | Old/new protocol compatibility, per-tenant schema state and backup/restore evidence | 241G / 241M |
| 6 | Enable a scoped canary activation and assessed collection | Cases A-G as applicable, exact source/target/evidence lineage and unavailable gates explicitly recorded | 241L |
| 7 | Enable supported profiles progressively with observed health/capacity | No unresolved required release gate called passed; audited scope and rollback controls | 241M |

Do not apply a global database update to every tenant. Do not create placeholder GUIDs to fill unknown legacy Assessment context. Do not call the development compose stack a production isolation or network-security deployment.

## Production evidence malware scanning

ARTY-hosted evidence uses Microsoft Defender for Storage on-upload malware scanning against the Azure Blob container that holds quarantined evidence. Defender scans object storage; it does not scan the evidence database. The tenant database records the immutable object identity, quarantine state, scan attempts, provider disposition and release/rejection transition.

Enable `Artifacts:MalwareScanning:DefenderForStorage` only in a deployment whose managed evidence binding resolves to the configured Azure Blob container. Required configuration is the Log Analytics workspace ID, exact storage-account resource ID, exact HTTPS container URI, an explicit allowed Blob host and, when used, the user-assigned managed-identity client ID. Values are deployment configuration, not user-selectable collection inputs. The API managed identity requires least-privilege Log Analytics query access and read access to the evidence container. No storage key, connection string or bearer token belongs in configuration or reports.

Defender for Storage must be enabled on the storage account with on-upload malware scanning and Log Analytics results for the configured workspace. The bounded ARTY worker starts and refreshes durable scan attempts. It authenticates to Log Analytics with managed identity, matches the exact storage resource and Blob URI, then conditionally reopens the Blob using the Defender result ETag. A clean disposition releases evidence only when the current byte count and recomputed SHA-256 match the quarantined database identity. A malicious disposition rejects it. Missing, late, unsupported, mismatched or unavailable results remain quarantined or enter a recoverable error attempt. Editable Blob index tags are never the sole release authority.

Organization-controlled BYOS remains fail closed unless its approved adapter provides an equivalent authenticated scan result and exact-object identity proof. A successful storage upload/download canary alone does not prove malware-scanning readiness. Production deployment acceptance must upload a harmless clean fixture and an approved EICAR test fixture, prove clean release and malicious rejection, verify cross-tenant/object mismatch denial, and verify recovery after temporary Log Analytics or Blob unavailability.
## Rollback, disable and recovery obligations

New activations and dispatch must be gateable by implemented capability controls; exact control names/commands will be recorded after their source and deployment wiring are verified. Do not invent an environment flag at baseline.

Preserve durable in-flight job/attempt/lease state and immutable evidence. Drain or fence attempts before incompatible worker replacement; late results must remain denied. Never roll back by deleting evidence history or performing a blind destructive down migration.

Reconcile uploads/scans/database metadata after partial failures. Test restoration of matching metadata and immutable storage versions. Closed Assessments and expired/revoked background authorization block rather than retarget or switch principals.

## Initial non-mutating validation boundary

The next validation batch establishes actual SDK/Node selection, evaluated test inclusion, solution/test outcomes and model drift. It does not run customer collection, deploy a worker, apply migrations or claim cloud access. Exact live deployment commands follow only after the missing profile inputs and current implementations are verified.
