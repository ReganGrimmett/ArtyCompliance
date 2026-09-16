namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsScheduledReviewStatuses
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Pending,
                InProgress,
                Completed,
                Cancelled
            },
            StringComparer.Ordinal);

    public static bool IsTerminal(string? value) =>
        value is Completed or Cancelled;
}

public static class ComplianceOperationsScheduledReviewItemDispositions
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Exception = "Exception";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Pending,
                Approved,
                Exception
            },
            StringComparer.Ordinal);

    public static bool IsTerminal(string? value) =>
        value is Approved or Exception;
}

public static class ComplianceOperationsScheduledReviewEventTypes
{
    public const string Generated = "Generated";
    public const string Viewed = "Viewed";
    public const string ItemDispositioned = "ItemDispositioned";
    public const string BulkDispositioned = "BulkDispositioned";
    public const string Attested = "Attested";
    public const string Cancelled = "Cancelled";
    public const string NotificationEmitted =
        "NotificationEmitted";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Generated,
                Viewed,
                ItemDispositioned,
                BulkDispositioned,
                Attested,
                Cancelled,
                NotificationEmitted
            },
            StringComparer.Ordinal);
}

public static class
    ComplianceOperationsScheduledReviewNotificationContracts
{
    public const string SourceType =
        "ComplianceScheduledReview";
}

/*
 * Immutable materialized version of a configured Review Template.
 *
 * Review-template settings remain the authoring surface. A new row is
 * created only when the normalized template definition fingerprint
 * changes. Historical Scheduled Reviews retain the exact version used
 * when they were generated.
 */
public sealed class ComplianceScheduledReviewTemplateVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ReviewTemplateId { get; set; }

    public int SourceSettingsVersion { get; set; }

    public int VersionNumber { get; set; } = 1;

    public string DefinitionFingerprint { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string ScopeKey { get; set; } =
        string.Empty;

    public string ResponsibilityArea { get; set; } =
        string.Empty;

    public string RecurrenceRule { get; set; } =
        string.Empty;

    /*
     * Null is retained only for immutable template versions created
     * before Step 240FC, when the authoring contract did not expose
     * an explicit recurrence start date or due behavior.
     *
     * New normalized definitions require both values.
     */
    public DateTime? RecurrenceAnchorUtc { get; set; }

    public string TimeZoneId { get; set; } =
        "UTC";

    public int? DueAfterDays { get; set; }

    public string ScopeFilterJson { get; set; } =
        "{}";

    public string ReminderOffsetsDaysJson { get; set; } =
        "[]";

    public bool IsEnabled { get; set; } = true;

    public string DefinitionJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Immutable materialized version of a configured Review Schedule.
 *
 * Schedule settings may evolve or be disabled without rewriting
 * historical review occurrences.
 */
public sealed class ComplianceScheduledReviewScheduleVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ReviewScheduleId { get; set; }

    public int SourceSettingsVersion { get; set; }

    public int VersionNumber { get; set; } = 1;

    public string DefinitionFingerprint { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string ScopeKey { get; set; } =
        string.Empty;

    public string ResponsibilityArea { get; set; } =
        string.Empty;

    public Guid? ReviewTemplateId { get; set; }
    /*
     * Exact template version bound when this immutable schedule
     * version was synchronized. A referenced template without this
     * pin is a legacy schedule version and cannot materialize.
     */
    public Guid? TemplateVersionId { get; set; }

    public string RecurrenceRule { get; set; } =
        string.Empty;

    public DateTime? RecurrenceAnchorUtc { get; set; }

    public string TimeZoneId { get; set; } =
        "UTC";

    /*
     * Null identifies immutable schedule versions that predate
     * explicit Step 240FC due behavior. New synchronized versions
     * always persist a validated value.
     */
    public int? DueAfterDays { get; set; }

    public string ScopeFilterJson { get; set; } =
        "{}";

    public bool IsEnabled { get; set; } = true;

    public string DefinitionJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Mutable operational cursor only.
 *
 * Definition history remains immutable above. This row tracks the
 * currently effective schedule version and recurrence position across
 * process restarts and worker cycles.
 */
public sealed class ComplianceScheduledReviewScheduleCursor
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ReviewScheduleId { get; set; }

    public Guid CurrentScheduleVersionId { get; set; }

    public DateTime? NextOccurrenceAtUtc { get; set; }

    public DateTime? LastMaterializedOccurrenceAtUtc { get; set; }

    public DateTime? LastEvaluatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * A generated certification review is historical evidence.
 *
 * ReviewScheduleId + OccurrenceKey is the semantic occurrence identity.
 * ScheduleVersionId and optional TemplateVersionId freeze the exact
 * definitions used to generate this review.
 */
public sealed class ComplianceScheduledReview
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public string FriendlyNumber { get; set; } =
        string.Empty;

    public Guid ReviewScheduleId { get; set; }

    public Guid ScheduleVersionId { get; set; }

    public Guid? ReviewTemplateId { get; set; }

    public Guid? TemplateVersionId { get; set; }

    public string OccurrenceKey { get; set; } =
        string.Empty;

    public string Title { get; set; } =
        string.Empty;

    public string ScopeKey { get; set; } =
        string.Empty;

    public string ResponsibilityArea { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        ComplianceOperationsScheduledReviewStatuses.Pending;

    public Guid? AssignedReviewerUserId { get; set; }

    public DateTime ScheduledForUtc { get; set; }

    public DateTime DueAtUtc { get; set; }
    /*
     * Immutable notification-plan snapshot for this review run.
     * Later settings edits do not rewrite already-generated runs.
     */
    public string ReminderOffsetsDaysJson { get; set; } =
        "[]";

    public int? EscalateDaysPastDue { get; set; }

    public DateTime GeneratedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid? AttestedByUserId { get; set; }

    public Guid? AttestedActorOrganizationId { get; set; }

    public string? AttestedAccessPath { get; set; }

    public string? AttestedDesignation { get; set; }

    public Guid? AttestedAccessGrantId { get; set; }

    public DateTime? AttestedAtUtc { get; set; }

    /*
     * Canonical immutable Compliance Review Snapshot.
     *
     * AttestationJson contains the exact completed review, frozen
     * source evidence, final item decisions, remediation references,
     * configured routing provenance, and attesting actor context.
     * The SHA-256 fingerprint allows immutable integrity verification.
     */
    public int? AttestationSnapshotSchemaVersion { get; set; }

    public string? AttestationSnapshotFingerprint { get; set; }

    public string? AttestationJson { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Exact governed-record snapshot included in the certification review.
 *
 * There is intentionally no polymorphic FK to inventory tables.
 * SubjectKind + SubjectObjectId preserves canonical identity while the
 * immutable snapshot remains review evidence if the live record later
 * changes or disappears.
 */
public sealed class ComplianceScheduledReviewItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ScheduledReviewId { get; set; }

    public string ScopeKey { get; set; } =
        string.Empty;

    public string SubjectKind { get; set; } =
        string.Empty;

    public Guid SubjectObjectId { get; set; }

    public int SourceVersion { get; set; }

    public Guid SourceConcurrencyToken { get; set; }

    public int SnapshotSchemaVersion { get; set; } = 1;

    public string SnapshotFingerprint { get; set; } =
        string.Empty;

    public string SnapshotJson { get; set; } =
        "{}";

    public string Disposition { get; set; } =
        ComplianceOperationsScheduledReviewItemDispositions.Pending;

    public string? DispositionReason { get; set; }

    public string? DispositionDetailsJson { get; set; }

    /*
     * Optional remediation association for an Exception decision.
     *
     * This is intentionally an association to an existing canonical
     * Task, Finding, or POA&M item. Scheduled Reviews are not
     * assessment-scoped and therefore do not synthesize an Assessment
     * merely to create assessment-owned remediation records.
     */
    public string? LinkedWorkKind { get; set; }

    public Guid? LinkedWorkId { get; set; }

    public Guid? DispositionByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime? DispositionAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Configured routing provenance.
 *
 * As with Change Review, persisted configured principals are not an
 * authorization grant. Live users will be resolved independently when
 * notifications are emitted.
 */
public sealed class ComplianceScheduledReviewRecipient
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ScheduledReviewId { get; set; }

    public string PrincipalKind { get; set; } =
        string.Empty;

    public Guid PrincipalOrganizationId { get; set; }

    public Guid PrincipalId { get; set; }

    public string ResolutionSource { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Append-only Scheduled Review event/audit history.
 */
public sealed class ComplianceScheduledReviewEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ScheduledReviewId { get; set; }

    public Guid? ScheduledReviewItemId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public Guid? UserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Reason { get; set; }

    public string DetailsJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}