namespace Arty.Api.Data.Tenant.Readiness;

public sealed record AssessmentReadinessSummaryResult(
    Guid AssessmentId,
    Guid SnapshotId,
    long Sequence,
    string PolicyProfile,
    string StatusKey,
    decimal CompletionPercent,
    decimal DeterminationHealthPercent,
    decimal FindingHealthPercent,
    decimal PoamHealthPercent,
    decimal OverallPercent,
    DateTime CalculatedAtUtc);

public sealed record AssessmentReadinessTrendPoint(
    Guid SnapshotId,
    long Sequence,
    string StatusKey,
    decimal OverallPercent,
    decimal CompletionPercent,
    DateTime CalculatedAtUtc);