using Arty.Application.Readiness;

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
    DateTime CalculatedAtUtc,
    decimal? EvidenceHealthPercent = null,
    decimal? DocumentHealthPercent = null,
    decimal? SspHealthPercent = null,
    bool IsCurrent = false,
    string? InputFingerprint = null,
    IReadOnlyList<AssessmentReadinessIssue>? Issues = null);

public sealed record AssessmentReadinessTrendPoint(
    Guid SnapshotId,
    long Sequence,
    string StatusKey,
    decimal OverallPercent,
    decimal CompletionPercent,
    DateTime CalculatedAtUtc,
    string? PolicyProfile = null);