using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Readiness;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Data.Tenant.Readiness;

public sealed class ReadinessTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public ReadinessTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<AssessmentReadinessSummaryResult?>
        GetLatestAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            assessmentId,
            cancellationToken);

        var assessment =
            await RequireAssessmentAsync(
                db,
                assessmentId,
                tracking: false,
                cancellationToken);

        var snapshot =
            await db
                .Set<AssessmentReadinessSnapshot>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .OrderByDescending(x => x.Sequence)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (snapshot is null)
        {
            return null;
        }

        var isCurrent =
            false;

        if (
            string.Equals(
                snapshot.PolicyProfile,
                ReadinessPolicyProfiles.DefaultV2,
                StringComparison.Ordinal) &&
            !string.IsNullOrWhiteSpace(
                snapshot.InputFingerprint))
        {
            var resolved =
                await ReadinessInputResolver
                    .ResolveAsync(
                        db,
                        assessment,
                        DateTime.UtcNow,
                        cancellationToken);

            isCurrent =
                string.Equals(
                    snapshot.InputFingerprint,
                    resolved.InputFingerprint,
                    StringComparison.Ordinal);
        }

        return ToSummary(
            snapshot,
            isCurrent);
    }

    public async Task<IReadOnlyList<AssessmentReadinessTrendPoint>>
        GetTrendAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            int take = 30,
            CancellationToken cancellationToken = default)
    {
        await RequireContextAsync(
            organizationId,
            assessmentId,
            cancellationToken);

        _ =
            await RequireAssessmentAsync(
                db,
                assessmentId,
                tracking: false,
                cancellationToken);

        take =
            Math.Clamp(
                take,
                1,
                365);

        var snapshots =
            await db
                .Set<AssessmentReadinessSnapshot>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .OrderByDescending(x => x.Sequence)
                .Take(take)
                .OrderBy(x => x.Sequence)
                .ToListAsync(
                    cancellationToken);

        return snapshots
            .Select(
                x =>
                    new AssessmentReadinessTrendPoint(
                        x.Id,
                        x.Sequence,
                        x.StatusKey,
                        x.OverallPercent,
                        x.CompletionPercent,
                        x.CalculatedAtUtc,
                        x.PolicyProfile))
            .ToList();
    }

    /*
     * Recalculation is derived from current canonical records.
     * A finalized Assessment cannot be silently recalculated
     * from later mutable configuration/state.
     */
    public async Task<AssessmentReadinessSummaryResult>
        CalculateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var assessment =
            await RequireAssessmentAsync(
                db,
                assessmentId,
                tracking: true,
                cancellationToken);

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "readiness.assessment.finalized",
                "A finalized Assessment cannot be recalculated from current mutable readiness inputs. Reopen it through the governed Assessment lifecycle if a new calculation is required.");
        }

        var now =
            DateTime.UtcNow;

        var resolved =
            await ReadinessInputResolver
                .ResolveAsync(
                    db,
                    assessment,
                    now,
                    cancellationToken);

        var result =
            AssessmentReadinessCalculatorV2
                .Calculate(
                    resolved.Input);

        /*
         * Exact same source state + exact same policy is
         * idempotent. Do not create duplicate snapshots.
         */
        var latest =
            await db
                .Set<AssessmentReadinessSnapshot>()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .OrderByDescending(x => x.Sequence)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (
            latest is not null &&
            string.Equals(
                latest.PolicyProfile,
                ReadinessPolicyProfiles.Current,
                StringComparison.Ordinal) &&
            string.Equals(
                latest.InputFingerprint,
                resolved.InputFingerprint,
                StringComparison.Ordinal))
        {
            if (
                assessment.ReadinessPercent !=
                    latest.OverallPercent)
            {
                assessment.ReadinessPercent =
                    latest.OverallPercent;

                await SaveAsync(
                    db,
                    cancellationToken);
            }

            return ToSummary(
                latest,
                isCurrent: true);
        }

        var nextSequence =
            (latest?.Sequence ?? 0L) + 1L;

        var issuesJson =
            JsonSerializer.Serialize(
                result.Issues);

        var snapshotJson =
            JsonSerializer.Serialize(
                new
                {
                    PolicyProfile =
                        ReadinessPolicyProfiles.Current,

                    Assessment =
                        new
                        {
                            assessment.Id,
                            assessment.FrameworkVersionId,
                            assessment.VersionNumber,
                            assessment.ConcurrencyToken,
                            assessment.IsFinalized
                        },

                    InputFingerprint =
                        resolved.InputFingerprint,

                    Input =
                        resolved.Input,

                    Result =
                        result,

                    SourceSnapshotJson =
                        resolved.ProvenanceJson,

                    CalculatedAtUtc =
                        now
                });

        var snapshot =
            new AssessmentReadinessSnapshot
            {
                AssessmentId =
                    assessmentId,

                Sequence =
                    nextSequence,

                PolicyProfile =
                    ReadinessPolicyProfiles.Current,

                StatusKey =
                    result.StatusKey,

                CompletionPercent =
                    result.CompletionPercent,

                DeterminationHealthPercent =
                    result
                        .DeterminationHealthPercent,

                EvidenceHealthPercent =
                    result.EvidenceHealthPercent,

                DocumentHealthPercent =
                    result.DocumentHealthPercent,

                SspHealthPercent =
                    result.SspHealthPercent,

                FindingHealthPercent =
                    result.FindingHealthPercent,

                PoamHealthPercent =
                    result.PoamHealthPercent,

                OverallPercent =
                    result.OverallPercent,

                /*
                 * Existing columns remain populated so V1/V2
                 * trend and reporting consumers remain stable.
                 */
                TotalAssessmentNodes =
                    resolved.Input
                        .TotalAssessableNodes,

                DeterminedAssessmentNodes =
                    resolved.Input
                        .DeterminedAssessmentNodes,

                MetAssessmentNodes =
                    resolved.Input
                        .MetAssessmentNodes,

                NotMetAssessmentNodes =
                    resolved.Input
                        .NotMetAssessmentNodes,

                NaAssessmentNodes =
                    resolved.Input
                        .NaAssessmentNodes,

                OpenFindings =
                    resolved.Input.OpenFindings,

                UnderReviewFindings =
                    resolved.Input.UnderReviewFindings,

                ResolvedFindings =
                    resolved.Input.ResolvedFindings,

                ClosedFindings =
                    resolved.Input.ClosedFindings,

                ActivePoamItems =
                    resolved.Input.ActivePoamItems,

                OverduePoamItems =
                    resolved.Input.OverduePoamItems,

                FrameworkVersionIdSnapshot =
                    assessment.FrameworkVersionId,

                AssessmentVersionNumberSnapshot =
                    assessment.VersionNumber,

                AssessmentConcurrencyTokenSnapshot =
                    assessment.ConcurrencyToken,

                AssessmentFinalizedAtCalculation =
                    assessment.IsFinalized,

                RequiredArtifactRequirements =
                    resolved.Input
                        .RequiredArtifactRequirements,

                SatisfiedArtifactRequirements =
                    resolved.Input
                        .SatisfiedArtifactRequirements,

                StaleArtifactRequirements =
                    resolved.Input
                        .StaleArtifactRequirements,

                ExpiredArtifactRequirements =
                    resolved.Input
                        .ExpiredArtifactRequirements,

                ManagedDocumentCount =
                    resolved.Input
                        .ManagedDocumentCount,

                FinalizedManagedDocumentCount =
                    resolved.Input
                        .FinalizedManagedDocumentCount,

                SystemSecurityPlanCount =
                    resolved.Input
                        .SystemSecurityPlanCount,

                FinalizedSystemSecurityPlanCount =
                    resolved.Input
                        .FinalizedSystemSecurityPlanCount,

                InputFingerprint =
                    resolved.InputFingerprint,

                IssuesJson =
                    issuesJson,

                CalculationSnapshotJson =
                    snapshotJson,

                CalculatedByUserId =
                    current.UserId,

                CalculatedAtUtc =
                    now
            };

        db.Set<AssessmentReadinessSnapshot>()
            .Add(snapshot);

        db.Set<AssessmentReadinessHistory>()
            .Add(
                new AssessmentReadinessHistory
                {
                    AssessmentId =
                        assessmentId,

                    ReadinessSnapshotId =
                        snapshot.Id,

                    Action =
                        "CalculatedV2",

                    SnapshotJson =
                        snapshotJson,

                    ActorUserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    TargetOrganizationId =
                        organizationId,

                    AccessPath =
                        current.AccessPath.ToString(),

                    Designation =
                        current.Designation?
                            .ToString(),

                    AccessGrantId =
                        current.AccessGrantId,

                    CreatedAtUtc =
                        now
                });

        /*
         * Compatibility/query projection only.
         * Snapshot + canonical input fingerprint establish
         * whether this value is still current.
         */
        assessment.ReadinessPercent =
            result.OverallPercent;

        await SaveAsync(
            db,
            cancellationToken);

        return ToSummary(
            snapshot,
            isCurrent: true);
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw Unauthorized(
                "readiness.context.required",
                "An active security context is required.");
        }

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "readiness.context.target_mismatch",
                "The requested Organization does not match the active Target Organization.");
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "readiness.context.assessment_mismatch",
                "The active security context is scoped to another Assessment.");
        }

        return current;
    }

    private static async Task<Assessment>
        RequireAssessmentAsync(
            TenantDbContext db,
            Guid assessmentId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<Assessment> query =
            db.Set<Assessment>()
                .Where(
                    x =>
                        x.Id ==
                            assessmentId);

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return await query
            .SingleOrDefaultAsync(
                cancellationToken)
            ?? throw NotFound(
                "readiness.assessment.not_found",
                "Assessment was not found.");
    }

    private static AssessmentReadinessSummaryResult
        ToSummary(
            AssessmentReadinessSnapshot snapshot,
            bool isCurrent)
    {
        var issues =
            DeserializeIssues(snapshot);

        return new(
            snapshot.AssessmentId,
            snapshot.Id,
            snapshot.Sequence,
            snapshot.PolicyProfile,
            snapshot.StatusKey,
            snapshot.CompletionPercent,
            snapshot.DeterminationHealthPercent,
            snapshot.FindingHealthPercent,
            snapshot.PoamHealthPercent,
            snapshot.OverallPercent,
            snapshot.CalculatedAtUtc,
            snapshot.EvidenceHealthPercent,
            snapshot.DocumentHealthPercent,
            snapshot.SspHealthPercent,
            isCurrent,
            snapshot.InputFingerprint,
            issues);
    }

    private static IReadOnlyList<AssessmentReadinessIssue>
        DeserializeIssues(
            AssessmentReadinessSnapshot snapshot)
    {
        if (string.IsNullOrWhiteSpace(
                snapshot.IssuesJson))
        {
            return Array.Empty<
                AssessmentReadinessIssue>();
        }

        try
        {
            return JsonSerializer.Deserialize<
                    AssessmentReadinessIssue[]>(
                    snapshot.IssuesJson) ??
                Array.Empty<
                    AssessmentReadinessIssue>();
        }
        catch (JsonException exception)
        {
            throw Conflict(
                "readiness.snapshot.invalid",
                "The persisted readiness issue snapshot is invalid.",
                exception);
        }
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw Conflict(
                "readiness.concurrency",
                "Readiness source state changed concurrently. Reload before retrying.",
                exception);
        }
        catch (DbUpdateException exception)
            when (
                exception.InnerException
                    is PostgresException postgres &&
                postgres.SqlState ==
                    PostgresErrorCodes.UniqueViolation)
        {
            throw Conflict(
                "readiness.sequence.concurrent_conflict",
                "Another readiness calculation committed concurrently. Reload before retrying.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw Conflict(
                "readiness.persistence.failed",
                "The readiness snapshot could not be persisted.",
                exception);
        }
    }

    private static ReadinessTenantException
        Unauthorized(
            string code,
            string message,
            Exception? inner = null) =>
        new(
            StatusCodes.Status401Unauthorized,
            code,
            message,
            inner);

    private static ReadinessTenantException
        Forbidden(
            string code,
            string message,
            Exception? inner = null) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message,
            inner);

    private static ReadinessTenantException
        NotFound(
            string code,
            string message,
            Exception? inner = null) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message,
            inner);

    private static ReadinessTenantException
        Conflict(
            string code,
            string message,
            Exception? inner = null) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message,
            inner);
}

public sealed class ReadinessTenantException
    : Exception
{
    public ReadinessTenantException(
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