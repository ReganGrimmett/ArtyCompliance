namespace Arty.Api.Data.Tenant.Productivity;

public sealed record Step180SearchItemResult(
    string ItemType,
    Guid ItemId,
    Guid? AssessmentId,
    string Title,
    string? Subtitle,
    string? Status,
    DateTime? RelevantAtUtc);

public sealed record Step180SearchResult(
    string Query,
    int Returned,
    IReadOnlyList<Step180SearchItemResult> Items);

public sealed record AssessmentPortfolioRow(
    Guid AssessmentId,
    string Name,
    string Status,
    string Framework,
    DateTime? AssessmentDate,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    bool IsFinalized);

public sealed record AssessmentOperationalReportResult(
    Guid AssessmentId,
    string AssessmentName,
    string Framework,
    string? Level,
    string? Revision,
    string AssessmentType,
    string Status,
    string? Outcome,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    decimal? CurrentScore,
    decimal? MaximumScore,
    bool ScoringComplete,
    bool IsFinalized,
    int RequirementNodeCount,
    int ArtifactCount,
    int FinalizedEvidenceCount,
    int WorkItemCount,
    int OpenWorkItemCount,
    int OverdueWorkItemCount,
    int ActiveFindingCount,
    int PoamItemCount,
    int OpenPoamItemCount,
    int OverduePoamItemCount,
    int ManagedDocumentCount,
    int FinalizedManagedDocumentCount,
    bool HasSystemSecurityPlan,
    int AssuranceReviewCount,
    int OpenAssuranceObservationCount,
    int CalendarItemCount,
    int OverdueCalendarItemCount,
    int DueSoonCalendarItemCount,
    DateTime GeneratedAtUtc);

public sealed record Step180ReportExportResult(
    Guid ExportId,
    string FileName,
    string MediaType,
    string Sha256,
    byte[] Content);

public sealed record Step180NotificationResult(
    Guid NotificationId,
    Guid? AssessmentId,
    string KindKey,
    string SeverityKey,
    string Title,
    string Body,
    string SourceType,
    Guid? SourceId,
    string? SourceStableKey,
    DateTime AvailableAtUtc,
    DateTime? ReadAtUtc,
    DateTime? DismissedAtUtc,
    DateTime? WithdrawnAtUtc,
    Guid ConcurrencyToken);

public sealed record Step180SavedViewResult(
    Guid SavedViewId,
    Guid? AssessmentId,
    string ModuleKey,
    string Name,
    string FilterJson,
    string? SortJson,
    bool IsDefault,
    Guid ConcurrencyToken);

public sealed record Step180PinnedItemResult(
    Guid PinnedItemId,
    Guid? AssessmentId,
    string ItemType,
    Guid ItemId,
    Guid? ItemVersionId,
    string? DisplayLabelSnapshot,
    DateTime CreatedAtUtc,
    Guid ConcurrencyToken);

public sealed record Step180RecentItemResult(
    Guid RecentItemId,
    Guid? AssessmentId,
    string ItemType,
    Guid ItemId,
    Guid? ItemVersionId,
    string? DisplayLabelSnapshot,
    DateTime LastAccessedAtUtc,
    long AccessCount,
    Guid ConcurrencyToken);

public sealed record CreateStep180SavedViewRequest(
    string ModuleKey,
    string Name,
    string? FilterJson,
    string? SortJson,
    bool IsDefault);

public sealed record UpdateStep180SavedViewRequest(
    Guid ExpectedConcurrencyToken,
    string ModuleKey,
    string Name,
    string? FilterJson,
    string? SortJson,
    bool IsDefault);

public sealed record CreateStep180PinnedItemRequest(
    string ItemType,
    Guid ItemId,
    Guid? ItemVersionId,
    string? DisplayLabelSnapshot);

public sealed record TouchStep180RecentItemRequest(
    string ItemType,
    Guid ItemId,
    Guid? ItemVersionId,
    string? DisplayLabelSnapshot);

public sealed record UpdateStep180NotificationStateRequest(
    Guid ExpectedConcurrencyToken);

public sealed class Step180TenantException :
    Exception
{
    public Step180TenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}