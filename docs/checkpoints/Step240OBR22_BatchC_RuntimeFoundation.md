# Step 240O.B.R22: Batch C runtime foundation

## Roadmap status

Step 240 is OPEN. Batch B remains the latest completed correction batch.
Batch C is IN PROGRESS. Batches D through K are not accepted as complete.
Step 241 is BLOCKED. The earlier Step240_COMPLETE console marker and overbroad
commit subject do not constitute correction-program acceptance.

## Implementation boundary

Base commit: 1746033f43c7f64d7b913cbbbcfc7f7f8c30de43
Branch: feature/tenant-foundation

This batch adds:
* Backward-compatible PendingChangeBannerScope in canonical Alert Rules JSON.
* A read-only, subject-authorized pending Change Review attention projection.
* Explicit ProviderSelf/Organization runtime routes using existing target authority.
* Source health and Manual Sync adapters over the existing canonical dispatcher.
* Connection-version-scoped reconciliation-attempt lookup.
* Target/session/permission-bound frontend clients with no automatic Sync retry.
* Canonical Pending query links and isolated per-user collapse-preference rules.
* 28 targeted backend cases and 39 targeted frontend cases.

Existing migrations, synchronization receipts, memberships, external identities,
and approved connection/source state are not modified by the implementation script.
No live API or database command is executed. No new database migration is required
for this additive JSON configuration property.

## Validation status

Code written is NOT code validated. This checkpoint is not Batch C acceptance.
New tests require compilation and execution. Baseline before this batch:
3,228 total solution backend tests; 2,065 frontend tests.
Targeted new tests: 28 backend; 39 frontend. Do not add targeted totals twice
to full-suite totals.

## Next boundary

Complete Batch C GUI integration using the exported current GUI binding contracts:
shared navigation, persistent alert mounting, policy control in the existing
Settings editor, overview metric navigation/information, and source-health actions.
Do not connect preview/demo task data as a production workspace.
Retain the canonical Tasks and Findings workflows for their later correction batches.
Then run separate build, targeted/full regression, lint, browser and git validation.
Do not stage, commit or begin Step 241 until the relevant gates are actually verified.

Reports and source captures are exported outside the repository:
C:\Projects\ArtyExports
