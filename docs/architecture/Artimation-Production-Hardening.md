# Artimation Production Hardening Contract

Status: Step 176F hardening baseline.

This document defines the security and deployment conditions that must remain true when Artimation moves from the application foundation into hosted, BYOS, and future self-hosted production deployments.

## Security boundary

Artimation execution is always bound to an explicit Actor Organization and Target Organization. The Target Organization remains the authority for collected customer evidence. A Provider may own reusable Artifact Definitions, mappings, recipes, selectors, transformations, and collection methodology without transferring that reusable intellectual property into the Target Organization data boundary.

Artimation-generated evidence must use the canonical Artifact lifecycle. Materialization ends in quarantine and does not itself approve, release, finalize, or satisfy evidence. Malware scanning, release, optional QA, finalization, retention, replacement history, and Assessment binding remain governed by the existing Artifact/Evidence services.

## Runner protocol

The orchestrator defines one current Artimation runner protocol version. Runner registrations may retain their reported protocol version for inventory and controlled upgrades, but dispatch eligibility fails closed when the runner protocol does not equal the orchestrator-supported protocol.

Protocol compatibility must be validated before a runner receives work. A future rolling-upgrade design may support an explicit compatibility range, but silent compatibility assumptions are prohibited.

## Runner capacity

Runner registrations declare MaxConcurrentJobs.

Step 176F-B introduces centralized control-plane capacity leases so capacity is enforced across dedicated Target Organization tenant databases and across application instances. Per-process semaphores are not an acceptable production substitute because they cannot enforce a global runner limit in a scaled deployment.

Capacity reservations must be leased, renewable, expiring, idempotent, and recoverable. A crashed API process or abandoned tenant dispatch must not permanently consume a runner slot.

## Web Runner network policy

The application layer enforces:

- explicit hostname allowlists;
- HTTPS for browser network requests;
- WSS for WebSocket traffic;
- no embedded URL credentials;
- standard TLS ports for runtime browser network destinations;
- initial DNS validation;
- runtime DNS re-resolution;
- rejection when any resolved address is private, loopback, link-local, reserved, benchmark, documentation, multicast, or otherwise non-public according to the Web Runner address policy;
- fresh nonpersistent browser contexts;
- service-worker blocking;
- download denial unless a later governed capability explicitly permits downloads.

Application DNS validation is defense-in-depth, not the final production egress boundary.

## Production egress requirement

Hosted and self-hosted Artimation runner deployments must use deployment-level outbound deny-by-default controls.

The production network boundary must provide a controlled DNS/egress architecture appropriate to the deployment, such as a restricted egress proxy, firewall, controlled resolver, destination policy, or equivalent mechanism. Redirects, frames, popups, WebSockets, background browser requests, identity endpoints, storage endpoints, and target APIs remain subject to that boundary.

A hostname that was public during application preflight must not be trusted solely because the hostname remains unchanged later in execution.

## Microsoft cloud matrix

Microsoft Commercial, GCC, and GCC High are distinct target cloud environments.

Runner eligibility and connection binding must preserve the exact cloud environment. Identity authorities, Microsoft Graph endpoints, Azure service endpoints, app registrations, credentials, and connector capability decisions must be resolved from the target cloud profile rather than silently defaulting to Commercial.

Production validation must include separate Commercial, GCC, and GCC High integration matrices where the corresponding connector capability is supported.

## Credentials and secrets

Recipes do not contain raw customer credentials.

Connection records contain governed configuration and opaque credential/secret references only. Production credential material must be resolved just in time from managed secret/key infrastructure, scoped to the exact Target Organization and connection version, retained only as long as necessary, and excluded from normal logs, audit payloads, error messages, evidence metadata, source control, and browser URLs.

Credential-access audit is distinct from evidence-read access.

## Runner workload identity

Public anonymous runner claim, heartbeat, completion, or evidence-materialization endpoints are prohibited.

Production runner transport requires an authenticated machine/workload identity boundary with replay resistance and integrity protection for the dispatch envelope. Mutual service authentication/signing remains a production integration requirement and must not be approximated by exposing the internal tenant dispatcher directly to the Internet.

Until that boundary exists, dispatcher operations remain internal service APIs.

## Provider proprietary boundary

Target-facing Artimation evidence APIs may expose the lineage required to defend collected evidence, including execution identity, Artifact Definition/version identity, Artimation definition/version identity, connection version identity, runner identity/build, mapping fingerprint, output manifest fingerprint, timestamps, file hashes, and resolved Assessment associations.

They must not expose Provider recipe bodies, selectors, queries, transformations, reusable mapping methodology, credential references, or secret material merely because a Provider initiated the collection.

## Evidence QA

Artimation does not own a second evidence approval lifecycle.

After materialization, generated files remain subject to the same quarantine, malware-scanning, Artifact QA, finalization, retention, update/replacement, and historical rules as manually uploaded evidence.

When an Assessment requires Artifact QA approval before finalization, Artimation output cannot bypass that requirement.

## Commercial entitlement boundary

RBAC and commercial entitlement are separate decisions.

Step 176 establishes the Artimation security and execution contracts. Product entitlement enforcement is implemented by the commercial-entitlement roadmap in Step 181 and must be checked server-side before Artimation execution is commercially permitted.

RBAC permission alone must not be treated as proof of product entitlement.

## Hosted, BYOS, and self-hosted deployment rules

Hosted storage uses the Target Organization's resolved authoritative hosted storage destination.

BYOS uses the same authorization, upload-session, hash, quarantine, evidence-version, provenance, and QA contracts while the authoritative binary destination is Organization-controlled storage.

Future self-hosted deployments preserve the same logical Actor/Target authorization, recipe governance, connection binding, runner protocol, capacity, evidence lifecycle, audit, and network-policy semantics. Self-hosting is not permission to weaken tenant isolation or runner security.

## Operational release gates

Before production release, the deployment must demonstrate controlled runner workload identity, network-level egress enforcement, managed secret/key storage and rotation, browser/runtime version pinning, dependency/SBOM and vulnerability scanning, structured secret-safe logging, runner health/version inventory, queue and lease telemetry, retry/timeout/cancellation recovery, BYOS integration tests where offered, sovereign-cloud integration validation where offered, backup/recovery behavior, and end-to-end audit reconstruction.

Later roadmap steps provide the remaining commercial, BYOS/self-hosted, platform-administration, and production-operations implementation needed to satisfy those deployment gates.

Step 176F should therefore be interpreted as the hardened Artimation application baseline, not as a claim that every production infrastructure control has already been deployed.