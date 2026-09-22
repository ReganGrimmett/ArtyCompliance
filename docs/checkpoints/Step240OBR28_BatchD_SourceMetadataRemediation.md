# Step 240O.B.R28 â€” Batch D Source Metadata Remediation

Status: Applied, unvalidated.

## Scope

- Preserves Batch B/C Entra query-shape, capability, idempotency, and connection-version repairs.
- Adds optional Entra tenant SKU metadata enrichment through `subscribedSkus` only when the configured connection version explicitly approves `LicenseAssignment.Read.All`.
- Does not silently broaden the core Users collector permission contract.
- Records a bounded capability limitation when friendly SKU metadata permission is not configured.
- Preserves enriched license metadata across later lean Entra delta observations.
- Ensures User detail always has a readable license label while retaining SKU/source IDs.
- Locks existing canonical role display-name behavior.
- Locks existing Intune software product/version/installation canonicalization.
- Locks Defender as the current machine/device snapshot source; no duplicate Defender software source is invented.
- Locks SharePoint to the existing bounded `Sites.Selected` site/library access contract.

## Deferred

- No live Microsoft calls were performed.
- Live configured-source validation remains Batch K.
- No frontend production files were changed.
- No migration was required.

## Validation

Not run in this implementation step. Step 240O.B.R29 owns build/test validation.
