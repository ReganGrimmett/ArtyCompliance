# Step 183 — Calendar / Scheduling

## Source of truth

`ComplianceCalendarItem` remains the canonical durable calendar object.

An Assessment schedule is authoritative only when the item has all of the following identity:

- `AssessmentId = Assessment.Id`
- `SourceType = Assessment`
- `SourceId = Assessment.Id`
- `SourceStableKey = assessment:{AssessmentId}`

`StartAtUtc` and `DueAtUtc` are the authoritative schedule interval.

`Assessment.AssessmentDate` is retained as a synchronized compatibility/query projection. It is not independent schedule authority.

If multiple canonical Assessment schedule records are resolved, scheduling fails closed.

## Resource assignments

`AssessmentResourceAssignment` remains the canonical Assessment resource assignment.

Step 183 does not create another resource-assignment table.

Scheduling detects conflicts between active resource assignments and overlapping canonical Assessment schedules.

Creating a resource assignment invokes the same scheduling conflict boundary so scheduling constraints cannot be bypassed by assigning a resource after an Assessment is scheduled.

A real conflict may be overridden only when:
- the caller explicitly requests override;
- the caller has `calendar.manage`;
- an override reason is supplied.

The override and reason are auditable.

## Organization scheduling settings

Each Target Organization may configure:
- scheduling time zone;
- optional maximum number of Assessments touching a local calendar day;
- whether resource conflicts block scheduling.

A null daily capacity means no ceiling is configured. Arty does not invent operational capacity.

Capacity calculations use the Organization scheduling time zone and count canonical Assessment schedules that overlap the relevant local calendar day.

## Mutation boundary

The generic Calendar API remains available for normal calendar items, reads, reminders, and history.

The generic Calendar API cannot create or mutate an Assessment-source schedule.

Assessment schedule create/reschedule/cancel operations use the dedicated scheduling service/API.

Cancellation preserves the canonical Calendar row and history rather than deleting it.

Finalized Assessments reject schedule mutations.

Assessment schedule mutation advances Assessment concurrency/version state and creates an `AssessmentRevision`.

## Audit and historical truth

Step 183 retains generic `ComplianceCalendarHistory` and adds immutable `CalendarSchedulingAuditEvent` records.

Material scheduling events record:
- actor user;
- Actor Organization;
- Target Organization;
- Access Path;
- designation;
- access grant;
- Assessment;
- Calendar item;
- action;
- timestamp;
- conflict/override details when applicable.

Scheduling audit history cannot be modified or deleted.

Historical Assessment revisions capture the schedule state at each material schedule mutation.

## Tenant and authority boundary

Scheduling data belongs in the Target Organization tenant database.

Every scheduling endpoint resolves the tenant database through `TenantDbContextResolver`.

Therefore Step 181 `OrganizationAuthorityState` remains the sole data-instance authority selector.

Step 183 does not introduce an alternate schedule authority, Provider-side client schedule copy, cross-tenant scheduling database, or multi-master behavior.

Provider-delegated scheduling activity is attributed to the Provider Actor Organization but is written to the Target Organization authoritative tenant database.

## BYOS and self-hosted compatibility

Calendar/scheduling metadata remains relational tenant data.

BYOS affects governed object storage and does not alter scheduling authority.

Hosted and self-hosted deployments use the same scheduling model, concurrency, authorization, history, and Target Organization boundary.

## External calendar systems

Microsoft Outlook/Exchange, Google Calendar, iCloud, ICS publishing/subscription, and similar external calendar synchronization are not authoritative Step 183 scope.

Future connectors may project canonical Arty schedules externally, but external calendar state must not silently become competing Arty Assessment schedule truth.

## GUI

Step 183 establishes the backend scheduling contract.

The final Calendar and Assessment scheduling user experience remains part of Step 187 — Final GUI / Product Experience.