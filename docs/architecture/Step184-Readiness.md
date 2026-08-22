# Step 184 — Readiness

## Source of truth

Readiness is derived state.

The authoritative business records remain:

- Assessment and pinned Framework/Framework Version state;
- assessable Assessment Framework Nodes and their determinations;
- materialized Assessment Artifact Requirements;
- actual Target Organization Artifacts and exact Artifact Versions;
- Assessment-scoped Managed Documents;
- the Assessment SSP and its governed Managed Document;
- Assessment Findings;
- Assessment POA&M Plans and Items.

`AssessmentReadinessSnapshot` is an immutable record of a calculation over those canonical inputs. It does not become competing business truth.

`Assessment.ReadinessPercent` is a compatibility/query projection of the latest successful current calculation. It is invalidated for known readiness-input mutations. Snapshot `InputFingerprint` remains the definitive currentness check.

## Policy versioning

`ARTY-READINESS-V1` is historical and must never be silently redefined.

Step 184 introduces `ARTY-READINESS-V2`.

A future change that alters readiness semantics must use another immutable policy identifier.

Readiness is an Arty operational indicator. It is not the official framework or CMMC score. Framework scoring remains independent.

## V2 dimensions

V2 evaluates:

- assessable-node completion;
- determination health;
- evidence health;
- Managed Document health;
- existing SSP health;
- Finding health;
- POA&M health.

Weights are:

- completion: 25%;
- determination health: 20%;
- evidence health: 20%;
- Managed Documents: 10%;
- SSP: 10%;
- Findings: 10%;
- POA&M: 5%.

An Assessment with zero assessable nodes receives zero overall readiness rather than appearing ready.

## No invented requirements

Readiness does not infer a requirement merely because Arty supports a capability.

Therefore:

- zero materialized Artifact requirements is neutral;
- zero Assessment-scoped Managed Documents is neutral;
- no canonical SSP is neutral.

When those canonical objects exist, their governed state contributes to readiness.

Formal workflow gates remain owned by the corresponding Assessment, Assurance, Document, SSP, Evidence, and lifecycle services.

## Evidence

Step 184 consumes `AssessmentArtifactRequirement` as the already-resolved Assessment evidence expectation.

It does not re-evaluate Artifact Definition applicability and does not introduce per-control applicability.

A requirement is satisfied for readiness when its canonical Target Organization Artifact resolves to its current finalized Artifact Version, that version is finalized and released, and it is not expired.

Stale but not expired evidence remains usable under the current Artifact lifecycle contract but produces a readiness warning.

Expired evidence is not counted as satisfied.

## Provider proprietary boundary

Readiness must not copy, serialize, expose, or depend on reusable Provider implementation details such as:

- Provider Artifact Definition content;
- Provider mapping libraries;
- Provider Standards / Assessment Stacks;
- Artimation recipes;
- selectors;
- queries;
- transformations;
- connection credentials or secret material.

Readiness uses only Target Organization Assessment state and already-resolved evidence associations/results needed to evaluate that Assessment.

Provider-owned methodology remains exclusively in the Provider Management plane.

## Historical truth

Readiness snapshots and readiness history are immutable.

Each V2 snapshot captures:

- policy identifier;
- Assessment version/concurrency/framework context;
- normalized readiness input;
- result and issue list;
- SHA-256 source-input fingerprint;
- actor/target/access-path provenance;
- calculation timestamp.

A finalized Assessment cannot be recalculated from current mutable state. A correction requires the governed Assessment lifecycle, such as reopening or superseding as appropriate.

Old V1 snapshots remain valid historical records after V2 is introduced.

## Currentness

V2 generates a deterministic fingerprint from the exact readiness-relevant Target Organization state.

The latest snapshot is current only when that fingerprint still matches current canonical input state.

This detects changes including:

- Assessment execution changes;
- evidence/version/freshness changes;
- Document state changes;
- SSP state changes;
- Finding state changes;
- POA&M state or due-date changes.

Time-dependent freshness and overdue state are represented in the normalized source state, so a snapshot can become stale when an evidence expiration or POA&M due threshold is crossed even without a database mutation.

## Scheduling and Assurance

Calendar/Scheduling remains the Step 183 canonical scheduling domain and is not duplicated or weighted into Readiness.

Preparation Package, QA, and Assessment closure remain Assurance/lifecycle concerns and are not included in V2 weighting. Making a Preparation Package a readiness prerequisite would create a circular dependency.

Those workflows may consume the Readiness result as one input to their own explicit backend validation.

## Tenant authority

All readiness operations continue to resolve the Target Organization through `TenantDbContextResolver`.

Step 181 `OrganizationAuthorityState` remains the sole Organization data-instance authority selector.

Readiness introduces no control-plane copy, Provider-side client readiness authority, storage authority, or multi-master state.

Hosted, BYOS, and self-hosted deployments therefore use the same Readiness semantics because the calculation runs against the currently authoritative Target Organization tenant data.