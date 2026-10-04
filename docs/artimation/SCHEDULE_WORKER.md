# Artimation schedule worker

The API hosted worker admits bounded scheduled work through the existing
single-Target admission coordinator. It never executes scripts or browser work
inside the API, issues credentials, or turns directory discovery into permission.
Each admission rechecks the original schedule author's current membership,
grant, role, permissions, source approval and immutable publication.

## Configuration

Optional `Artimation:ScheduleWorker` settings use these server defaults:

| Setting | Default |
| --- | ---: |
| TargetsPerSweep | 16 |
| SchedulesPerTarget | 25 |
| DecisionsPerSweep | 100 |
| DecisionsPerSchedule | 10 |
| SweepTimeoutSeconds | 120 |
| CandidateTimeoutSeconds | 30 |
| CandidateClaimSeconds | 300 |
| DirectoryClaimSeconds | 600 |
| IntervalSeconds | 60 |
| InitialDelaySeconds | 300 |

Invalid or unbounded settings fail startup. Directory claims must outlive the
sweep; candidate claims must outlive their operation deadline. Immutable schedule
catch-up limits can lower the decision cap. These bounds do not modify runner
leases or production runtime processor configuration.

## Recovery and observations

Persistent UUID cursors rotate across eligible existing active, stable, ready
working Targets and their schedules. Metadata transactions finish before source
or original Actor authority is acquired. An unavailable Target cannot pin the
scan prefix. Busy schedules receive bounded round-robin decisions.

Authority denial leaves the occurrence cursor unchanged. Fixed system
observations distinguish blocked authorizers/publications, unavailable authority,
transient failure, superseded selection and uncertain commits. Backoff is
5 minutes, 15 minutes, 1 hour, then 4 hours, with a bounded failure counter.
These observations grant no human permission and are not runner completion.

After a commit response is lost, a new scope reconstructs exact immutable
occurrence, receipt, binding, job, plan, policy, runtime and audit seals before
acknowledgment. Original author revocation or pause does not erase committed
history. Corrupt or unavailable history stays uncertain; no blind enqueue or
cursor fallback is permitted. Process cancellation leaves an expiring claim for
reconciliation. No exception body, private variables or tenant locator is stored.

## Migration and acceptance boundaries

Apply the normal reviewed central and tenant migrations before hosting this
worker. The central checkpoint contains disposable fairness bookkeeping; tenant
claims and append-only observations preserve operational history. Tenant worker
rollback refuses populated dispatch/history before dropping anything. Empty
rollback/restoration preserves existing occurrence and execution history.

Targeted acceptance includes actual PostgreSQL concurrency, original authority
revocation, borrowed source fences, restart, lost acknowledgment, cross-Target
constraints and guarded rollback. Synthetic acceptance does not prove deployed
credentials, database routing, runner availability or evidence materialization.
Calendar projection and multi-Organization fan-out remain separate capabilities.
