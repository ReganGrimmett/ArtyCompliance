using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Application.Poam;
using Arty.Application.Readiness;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Readiness;

public sealed class ReadinessTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public ReadinessTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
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
            cancellationToken);

        await RequireAssessmentAsync(
            db,
            assessmentId,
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

        return snapshot is null
            ? null
            : ToSummary(snapshot);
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
            cancellationToken);

        await RequireAssessmentAsync(
            db,
            assessmentId,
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
                        x.CalculatedAtUtc))
            .ToList();
    }

    /*
     * This method is deliberately not exposed as a public
     * client-supplied scoring endpoint. It derives readiness
     * from tenant records already authorized in the selected
     * assessment workspace.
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
                cancellationToken);

        await RequireAssessmentAsync(
            db,
            assessmentId,
            cancellationToken);

        var nodes =
            await db
                .Set<AssessmentFrameworkNode>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.Determination
                        })
                .ToListAsync(
                    cancellationToken);

        var totalNodes =
            nodes.Count;

        var determined =
            nodes.Count(
                x =>
                    !string.IsNullOrWhiteSpace(
                        x.Determination));

        var met =
            nodes.Count(
                x =>
                    string.Equals(
                        x.Determination,
                        "MET",
                        StringComparison.OrdinalIgnoreCase));

        var notMet =
            nodes.Count(
                x =>
                    string.Equals(
                        x.Determination,
                        "NOT MET",
                        StringComparison.OrdinalIgnoreCase));

        var na =
            nodes.Count(
                x =>
                    string.Equals(
                        x.Determination,
                        "N/A",
                        StringComparison.OrdinalIgnoreCase));

        var findingStates =
            await db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .GroupBy(x => x.LifecycleState)
                .Select(
                    group =>
                        new
                        {
                            Status =
                                group.Key,

                            Count =
                                group.Count()
                        })
                .ToListAsync(
                    cancellationToken);

        int FindingCount(
            string status) =>
            findingStates
                .Where(
                    x =>
                        string.Equals(
                            x.Status,
                            status,
                            StringComparison.Ordinal))
                .Sum(x => x.Count);

        var planIds =
            await db
                .Set<AssessmentPoamPlan>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived &&
                        x.Status !=
                            PoamPlanStates.Closed &&
                        x.Status !=
                            PoamPlanStates.Cancelled)
                .Select(x => x.Id)
                .ToListAsync(
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var poamItems =
            await db
                .Set<AssessmentPoamItem>()
                .AsNoTracking()
                .Where(
                    x =>
                        planIds.Contains(
                            x.PlanId) &&
                        !x.IsArchived &&
                        x.Status !=
                            PoamItemStates.Closed)
                .Select(
                    x =>
                        new
                        {
                            x.TargetCompletionDateUtc
                        })
                .ToListAsync(
                    cancellationToken);

        var input =
            new AssessmentReadinessInput(
                totalNodes,
                determined,
                met,
                notMet,
                na,
                FindingCount("Open"),
                FindingCount("UnderReview"),
                FindingCount("Resolved"),
                FindingCount("Closed"),
                poamItems.Count,
                poamItems.Count(
                    x =>
                        x.TargetCompletionDateUtc.HasValue &&
                        x.TargetCompletionDateUtc.Value <
                            now));

        var result =
            AssessmentReadinessCalculator
                .Calculate(input);

        var nextSequence =
            (await db
                .Set<AssessmentReadinessSnapshot>()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .Select(
                    x =>
                        (long?)x.Sequence)
                .MaxAsync(
                    cancellationToken) ??
             0L) + 1L;

        var snapshot =
            new AssessmentReadinessSnapshot
            {
                AssessmentId =
                    assessmentId,

                Sequence =
                    nextSequence,

                PolicyProfile =
                    ReadinessPolicyProfiles.DefaultV1,

                StatusKey =
                    result.StatusKey,

                CompletionPercent =
                    result.CompletionPercent,

                DeterminationHealthPercent =
                    result.DeterminationHealthPercent,

                FindingHealthPercent =
                    result.FindingHealthPercent,

                PoamHealthPercent =
                    result.PoamHealthPercent,

                OverallPercent =
                    result.OverallPercent,

                TotalAssessmentNodes =
                    input.TotalAssessmentNodes,

                DeterminedAssessmentNodes =
                    input.DeterminedAssessmentNodes,

                MetAssessmentNodes =
                    input.MetAssessmentNodes,

                NotMetAssessmentNodes =
                    input.NotMetAssessmentNodes,

                NaAssessmentNodes =
                    input.NaAssessmentNodes,

                OpenFindings =
                    input.OpenFindings,

                UnderReviewFindings =
                    input.UnderReviewFindings,

                ResolvedFindings =
                    input.ResolvedFindings,

                ClosedFindings =
                    input.ClosedFindings,

                ActivePoamItems =
                    input.ActivePoamItems,

                OverduePoamItems =
                    input.OverduePoamItems,

                CalculationSnapshotJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            PolicyProfile =
                                ReadinessPolicyProfiles
                                    .DefaultV1,

                            Input =
                                input,

                            Result =
                                result,

                            CalculatedAtUtc =
                                now
                        }),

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
                        "Calculated",

                    SnapshotJson =
                        snapshot.CalculationSnapshotJson,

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

        await SaveAsync(
            db,
            cancellationToken);

        return ToSummary(snapshot);
    }

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            throw new ReadinessTenantException(
                StatusCodes.Status401Unauthorized,
                "An active security context is required.");
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            throw new ReadinessTenantException(
                StatusCodes.Status403Forbidden,
                "The requested organization does not match the active target organization.");
        }

        return current;
    }

    private static async Task RequireAssessmentAsync(
        TenantDbContext db,
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        var exists =
            await db
                .Set<Assessment>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                        assessmentId,
                    cancellationToken);

        if (!exists)
        {
            throw new ReadinessTenantException(
                StatusCodes.Status404NotFound,
                "Assessment was not found.");
        }
    }

    private static AssessmentReadinessSummaryResult
        ToSummary(
            AssessmentReadinessSnapshot snapshot) =>
        new(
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
            snapshot.CalculatedAtUtc);

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            throw new ReadinessTenantException(
                StatusCodes.Status409Conflict,
                "The readiness snapshot could not be persisted.",
                exception);
        }
    }
}

public sealed class ReadinessTenantException
    : Exception
{
    public ReadinessTenantException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;
    }

    public ReadinessTenantException(
        int statusCode,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;
    }

    public int StatusCode { get; }
}