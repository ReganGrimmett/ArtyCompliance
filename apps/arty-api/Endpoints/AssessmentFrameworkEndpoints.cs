using System.Text.Json;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;

using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Services;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Arty.Contracts.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class AssessmentFrameworkEndpoints
{
    public static void MapAssessmentFrameworkEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/framework")
            /*
             * STEP238GE_TARGET_ORGANIZATION_BOUNDARY
             */
            .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                GetAssessmentFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.View);

        group.MapPost(
                "/instantiate",
                InstantiateAssessmentFrameworkAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);
        /*
         * STEP238GE_DEDICATED_CMMC_ASSESSMENT_MIGRATION_ENDPOINT
         *
         * Framework activation and Assessment migration remain
         * separate explicit operations.
         */
        group.MapPost(
                "/migrate-cmmc-version",
                MigrateCmmcFrameworkVersionAsync)
            .RequirePermission(
                ArtyPermissions.Assessment.Manage);

        group.MapPut(
                "/nodes/{assessmentNodeId:guid}",
                RetiredLegacyDetermination)
            .RequirePermission(
                ArtyPermissions
                    .AssessmentExecution
                    .Determine);
    }

    private static IResult
        RetiredLegacyDetermination()
    {
        return Results.Problem(
            title:
                "Legacy assessment determination endpoint retired",
            detail:
                "Use the assessment execution workspace determination endpoint so concurrency, execution history, actor/target attribution, scoring, and readiness invalidation are enforced.",
            statusCode:
                StatusCodes.Status410Gone);
    }
    private static async Task<IResult>
        GetAssessmentFrameworkAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await tenantDb.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        var nodes =
            await tenantDb.AssessmentFrameworkNodes
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            ToResponse(
                assessment,
                nodes));
    }
    private static async Task<IResult>
        MigrateCmmcFrameworkVersionAsync(
            Guid organizationId,
            Guid assessmentId,
            MigrateCmmcAssessmentFrameworkRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        /*
         * STEP238GE_MIGRATION_HANDLER_SECURITY_CONTEXT
         */
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        /*
         * Defense in depth:
         * - EnforceTargetOrganizationBoundary protects the route.
         * - RequirePermission enforces assessment.manage.
         * - Assessment-scoped grants must match this assessment.
         */
        if (
            current.TargetOrganizationId !=
                organizationId ||
            (
                current.AssessmentId.HasValue &&
                current.AssessmentId.Value !=
                    assessmentId
            ))
        {
            return Results.Forbid();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        try
        {
            var result =
                await CmmcAssessmentFrameworkMigrationService
                    .MigrateAsync(
                        tenantDb,
                        new CmmcAssessmentFrameworkMigrationCommand(
                            organizationId,
                            assessmentId,
                            request.ExpectedConcurrencyToken,
                            request.Reason,
                            new CmmcAssessmentFrameworkMigrationActor(
                                current.UserId,
                                current.ActorOrganizationId,
                                current.AccessPath.ToString(),
                                current.Designation?.ToString(),
                                current.AccessGrantId)),
                        cancellationToken);

            return Results.Ok(
                new CmmcAssessmentFrameworkMigrationResponse(
                    result.AssessmentId,
                    result.FrameworkId,
                    result.PreviousFrameworkVersionId,
                    result.CurrentFrameworkVersionId,
                    result.MigratedNodeCount,
                    result.PreservedAssessmentFrameworkNodeIdCount,
                    result.VersionNumber,
                    result.ConcurrencyToken,
                    result.SemanticFingerprint,
                    result.Migrated));
        }
        catch (
            CmmcAssessmentFrameworkMigrationConcurrencyException
                exception)
        {
            return Results.Problem(
                title:
                    "cmmc_assessment_migration.concurrency",
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status409Conflict);
        }
        catch (
            CmmcAssessmentFrameworkMigrationValidationException
                exception)
        {
            var statusCode =
                exception.Code switch
                {
                    "cmmc_assessment_migration.assessment_not_found" =>
                        StatusCodes.Status404NotFound,

                    "cmmc_assessment_migration.identifier_required" or
                    "cmmc_assessment_migration.actor_required" or
                    "cmmc_assessment_migration.access_path_invalid" or
                    "cmmc_assessment_migration.designation_invalid" or
                    "cmmc_assessment_migration.reason_required" =>
                        StatusCodes.Status400BadRequest,

                    _ =>
                        StatusCodes.Status409Conflict
                };

            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    statusCode);
        }
    }


    private static async Task<IResult>
        InstantiateAssessmentFrameworkAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await tenantDb.Assessments
                .Include(x => x.FrameworkNodes)
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        if (assessment.IsFinalized)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "A finalized assessment cannot instantiate framework state."
                });
        }

        if (!assessment.FrameworkId.HasValue ||
            !assessment.FrameworkVersionId.HasValue)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment does not have framework identifiers."
                });
        }

        if (assessment.FrameworkNodes.Count > 0)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "Assessment framework state is already instantiated."
                });
        }

        var version =
            await tenantDb.FrameworkVersions
                .AsNoTracking()
                .Include(x => x.Nodes)
                .Include(x => x.ScoringProfile)
                    .ThenInclude(x => x!.Rules)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessment
                                .FrameworkVersionId
                                .Value &&
                        x.FrameworkId ==
                            assessment
                                .FrameworkId
                                .Value,
                    cancellationToken);

        if (version is null ||
            !FrameworkRules.IsPublished(
                version.Status))
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment must reference a published framework version."
                });
        }

        var now =
            DateTime.UtcNow;

        var instances =
            new Dictionary<
                Guid,
                AssessmentFrameworkNode>();

        foreach (
            var node
            in version.Nodes
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code))
        {
            var instance =
                new AssessmentFrameworkNode
                {
                    AssessmentId =
                        assessment.Id,

                    FrameworkVersionId =
                        version.Id,

                    FrameworkNodeId =
                        node.Id,

                    LogicalNodeId =
                        node.LogicalNodeId,

                    NodeKey =
                        node.Key,

                    CanonicalType =
                        node.CanonicalType,

                    DisplayType =
                        node.DisplayType,

                    Code =
                        node.Code,

                    Title =
                        node.Title,

                    SortOrder =
                        node.SortOrder,

                    IsAssessable =
                        node.IsAssessable,

                    IsScoreBearing =
                        node.IsScoreBearing,

                    AllowNotApplicable =
                        node.AllowNotApplicable,

                    RollupFromChildren =
                        node.RollupFromChildren,

                    InheritanceAllowed =
                        node.InheritanceAllowed,

                    Determination =
                        null,

                    WorkflowState =
                        FrameworkWorkflowStates
                            .NeedsEvidence,

                    ResponsibilityType =
                        FrameworkResponsibilityTypes
                            .Customer,

                    CreatedAtUtc =
                        now
                };

            instances[node.Id] =
                instance;

            assessment.FrameworkNodes.Add(
                instance);
        }

        foreach (var node in version.Nodes)
        {
            if (!node.ParentNodeId.HasValue)
            {
                continue;
            }

            instances[node.Id]
                .ParentAssessmentNodeId =
                    instances[
                        node.ParentNodeId.Value]
                    .Id;
        }

        if (version.ScoringProfile is null ||
            string.Equals(
                version.ScoringProfile.Method,
                FrameworkScoringMethods.None,
                StringComparison.Ordinal))
        {
            assessment.CurrentScore =
                null;

            assessment.MaximumScore =
                null;

            assessment.ScoringComplete =
                true;
        }
        else
        {
            assessment.CurrentScore =
                version.ScoringProfile
                    .InitialScore;

            assessment.MaximumScore =
                version.ScoringProfile
                    .MaximumScore ??
                version.ScoringProfile
                    .InitialScore;

            assessment.ScoringComplete =
                false;
        }

        assessment.ProgressPercent =
            0m;

        assessment.ReadinessPercent =
            null;

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        AddAssessmentRevision(
            tenantDb,
            assessment,
            current,
            "FrameworkInstantiated",
            new
            {
                version.FrameworkId,
                FrameworkVersionId =
                    version.Id,

                NodeCount =
                    version.Nodes.Count
            },
            now);

        await tenantDb.SaveChangesAsync(
            cancellationToken);

        return Results.Ok(
            ToResponse(
                assessment,
                assessment.FrameworkNodes
                    .ToList()));
    }

    private static async Task<IResult>
        UpdateDeterminationAsync(
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentFrameworkNodeRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await tenantDb.Assessments
                .Include(x => x.FrameworkNodes)
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            return Results.NotFound();
        }

        if (assessment.IsFinalized)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment is finalized. Reopen it before changing determinations."
                });
        }

        if (assessment.ConcurrencyToken !=
            request.ExpectedAssessmentConcurrencyToken)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment changed since it was loaded. Reload before retrying.",

                    concurrencyToken =
                        assessment.ConcurrencyToken
                });
        }

        if (!FrameworkRules
                .IsKnownDetermination(
                    request.EvaluationState))
        {
            return Results.BadRequest(
                new
                {
                    error =
                        "Assessment determination is invalid."
                });
        }

        if (!FrameworkRules
                .IsKnownResponsibilityType(
                    request.ResponsibilityType))
        {
            return Results.BadRequest(
                new
                {
                    error =
                        "Responsibility type is invalid."
                });
        }

        var node =
            assessment.FrameworkNodes
                .SingleOrDefault(
                    x =>
                        x.Id ==
                        assessmentNodeId);

        if (node is null)
        {
            return Results.NotFound();
        }

        if (!node.IsAssessable)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        "Only assessable nodes can receive direct determinations."
                });
        }

        if (
            string.Equals(
                request.EvaluationState,
                FrameworkDeterminations.NotApplicable,
                StringComparison.Ordinal) &&
            !node.AllowNotApplicable)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        "This framework node does not permit a Not Applicable determination."
                });
        }

        if (string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes.Inherited,
                StringComparison.Ordinal))
        {
            if (!node.InheritanceAllowed)
            {
                return Results.BadRequest(
                    new
                    {
                        error =
                            "This framework node does not permit inheritance."
                    });
            }

            if (!request
                    .InheritedFromOrganizationId
                    .HasValue)
            {
                return Results.BadRequest(
                    new
                    {
                        error =
                            "Inherited responsibility requires a source organization."
                    });
            }
        }

        if (string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes.Shared,
                StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(
                request.SharedResponsibilityNotes))
        {
            return Results.BadRequest(
                new
                {
                    error =
                        "Shared responsibility requires responsibility notes."
                });
        }

        var now =
            DateTime.UtcNow;

        var persistedEvaluation =
            FrameworkRules.ToPersistence(
                request.EvaluationState);

        node.Determination =
            persistedEvaluation.Determination;

        node.WorkflowState =
            persistedEvaluation.WorkflowState;

        node.ResponsibilityType =
            request.ResponsibilityType;

        node.InheritedFromOrganizationId =
            string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes.Inherited,
                StringComparison.Ordinal)
                ? request.InheritedFromOrganizationId
                : null;

        node.SharedResponsibilityNotes =
            string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes.Shared,
                StringComparison.Ordinal)
                ? Normalize(
                    request.SharedResponsibilityNotes)
                : null;

        node.UpdatedByUserId =
            current.UserId;

        node.UpdatedAtUtc =
            now;

        RollUpParents(
            assessment.FrameworkNodes);

        await RecalculateAssessmentAsync(
            tenantDb,
            assessment,
            cancellationToken);

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        AddAssessmentRevision(
            tenantDb,
            assessment,
            current,
            "FrameworkDeterminationUpdated",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.NodeKey,
                node.Determination,
                node.ResponsibilityType,
                node.InheritedFromOrganizationId
            },
            now);

        try
        {
            await tenantDb.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(
                new
                {
                    error =
                        "The assessment was modified by another operation. Reload it before retrying."
                });
        }

        return Results.Ok(
            ToResponse(
                assessment,
                assessment.FrameworkNodes
                    .ToList()));
    }

    private static void RollUpParents(
        ICollection<AssessmentFrameworkNode> nodes)
    {
        var byId =
            nodes.ToDictionary(
                x => x.Id);

        var children =
            nodes
                .Where(
                    x =>
                        x.ParentAssessmentNodeId
                            .HasValue)
                .GroupBy(
                    x =>
                        x.ParentAssessmentNodeId!
                            .Value)
                .ToDictionary(
                    x => x.Key,
                    x => x.ToList());

        var depths =
            new Dictionary<Guid, int>();

        int GetDepth(
            AssessmentFrameworkNode node)
        {
            if (depths.TryGetValue(
                    node.Id,
                    out var cached))
            {
                return cached;
            }

            var depth =
                node.ParentAssessmentNodeId
                    .HasValue &&
                byId.TryGetValue(
                    node.ParentAssessmentNodeId
                        .Value,
                    out var parent)
                    ? GetDepth(parent) + 1
                    : 0;

            depths[node.Id] =
                depth;

            return depth;
        }

        foreach (
            var parent
            in nodes
                .Where(
                    x =>
                        !x.IsAssessable &&
                        x.RollupFromChildren &&
                        children.ContainsKey(
                            x.Id))
                .OrderByDescending(
                    GetDepth))
        {
            var rolledUpEvaluation =
                FrameworkRules
                    .RollUpDetermination(
                        children[parent.Id]
                            .Select(
                                x =>
                                    FrameworkRules
                                        .GetEvaluationState(
                                            x.Determination,
                                            x.WorkflowState)));

            var persistedRollup =
                FrameworkRules.ToPersistence(
                    rolledUpEvaluation);

            parent.Determination =
                persistedRollup.Determination;

            parent.WorkflowState =
                persistedRollup.WorkflowState;
        }
    }

    private static async Task
        RecalculateAssessmentAsync(
            TenantDbContext tenantDb,
            Assessment assessment,
            CancellationToken cancellationToken)
    {
        if (!assessment
                .FrameworkVersionId
                .HasValue)
        {
            return;
        }

        var profile =
            await tenantDb
                .FrameworkScoringProfiles
                .AsNoTracking()
                .Include(x => x.Rules)
                .SingleOrDefaultAsync(
                    x =>
                        x.FrameworkVersionId ==
                        assessment
                            .FrameworkVersionId
                            .Value,
                    cancellationToken);

        if (profile is null ||
            string.Equals(
                profile.Method,
                FrameworkScoringMethods.None,
                StringComparison.Ordinal))
        {
            assessment.CurrentScore =
                null;

            assessment.MaximumScore =
                null;

            assessment.ScoringComplete =
                true;

            foreach (
                var instance
                in assessment.FrameworkNodes)
            {
                instance.ScoreContribution =
                    0m;
            }
        }
        else
        {
            var score =
                FrameworkScoringEngine.Calculate(
                    profile.InitialScore,
                    profile.AllowNegativeScores,
                    profile.MinimumScore,
                    profile.MaximumScore,
                    profile.Rules.Select(
                        x =>
                            new FrameworkScoreRule(
                                x.FrameworkNodeId,
                                x.MetDelta,
                                x.NotMetDelta,
                                x.NeedsEvidenceDelta,
                                x.NotApplicableDelta,
                                x.IsRequiredForCompletion)),
                    assessment.FrameworkNodes.Select(
                        x =>
                            new FrameworkDeterminationValue(
                                x.FrameworkNodeId,
                                FrameworkRules
                                    .GetEvaluationState(
                                        x.Determination,
                                        x.WorkflowState))));

            assessment.CurrentScore =
                score.Score;

            assessment.MaximumScore =
                score.MaximumScore;

            assessment.ScoringComplete =
                score.IsComplete;

            foreach (
                var instance
                in assessment.FrameworkNodes)
            {
                instance.ScoreContribution =
                    score.Contributions
                        .TryGetValue(
                            instance.FrameworkNodeId,
                            out var contribution)
                            ? contribution
                            : 0m;
            }
        }

        var assessable =
            assessment.FrameworkNodes
                .Where(x => x.IsAssessable)
                .ToArray();

        if (assessable.Length == 0)
        {
            assessment.ProgressPercent =
                0m;

            assessment.ReadinessPercent =
                null;

            return;
        }

        var resolved =
            assessable.Count(
                x =>
                    string.Equals(
                        x.WorkflowState,
                        FrameworkWorkflowStates.Determined,
                        StringComparison.Ordinal));

        assessment.ProgressPercent =
            Math.Round(
                resolved * 100m /
                assessable.Length,
                2);

        var determined =
            assessable
                .Where(
                    x =>
                        string.Equals(
                            x.Determination,
                            FrameworkDeterminations.Met,
                            StringComparison.Ordinal) ||
                        string.Equals(
                            x.Determination,
                            FrameworkDeterminations.NotMet,
                            StringComparison.Ordinal))
                .ToArray();

        assessment.ReadinessPercent =
            determined.Length == 0
                ? null
                : Math.Round(
                    determined.Count(
                        x =>
                            string.Equals(
                                x.Determination,
                                FrameworkDeterminations.Met,
                                StringComparison.Ordinal)) *
                    100m /
                    determined.Length,
                    2);
    }

    private static void AdvanceAssessment(
        Assessment assessment,
        Guid userId,
        DateTime now)
    {
        assessment.VersionNumber++;

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        assessment.UpdatedByUserId =
            userId;

        assessment.UpdatedAtUtc =
            now;
    }

    private static void AddAssessmentRevision(
        TenantDbContext tenantDb,
        Assessment assessment,
        ActiveSecurityContext current,
        string eventType,
        object details,
        DateTime now)
    {
        tenantDb.AssessmentRevisions.Add(
            new AssessmentRevision
            {
                AssessmentId =
                    assessment.Id,

                VersionNumber =
                    assessment.VersionNumber,

                EventType =
                    eventType,

                SnapshotJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            assessment.Id,
                            assessment.FrameworkId,
                            assessment.FrameworkVersionId,
                            assessment.CurrentScore,
                            assessment.MaximumScore,
                            assessment.ScoringComplete,
                            assessment.ProgressPercent,
                            assessment.ReadinessPercent,
                            Details =
                                details
                        }),

                ChangedByUserId =
                    current.UserId,

                TargetOrganizationId =
                    current.TargetOrganizationId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                OccurredAtUtc =
                    now
            });
    }

    private static AssessmentFrameworkResponse
        ToResponse(
            Assessment assessment,
            IReadOnlyList<
                AssessmentFrameworkNode> nodes) =>
        new(
            assessment.Id,
            assessment.FrameworkVersionId ??
                Guid.Empty,
            assessment.CurrentScore,
            assessment.MaximumScore,
            assessment.ScoringComplete,
            assessment.ProgressPercent,
            assessment.ReadinessPercent,
            assessment.ConcurrencyToken,
            nodes
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .Select(
                    x =>
                        new AssessmentFrameworkNodeResponse(
                            x.Id,
                            x.ParentAssessmentNodeId,
                            x.FrameworkNodeId,
                            x.LogicalNodeId,x.NodeKey,
                            x.CanonicalType,
                            x.DisplayType,
                            x.Code,
                            x.Title,
                            x.SortOrder,
                            x.IsAssessable,
                            x.IsScoreBearing,
                            x.AllowNotApplicable,
                            x.RollupFromChildren,
                            x.InheritanceAllowed,
                            x.Determination,
                            x.WorkflowState,
                            FrameworkRules
                                .GetEvaluationState(
                                    x.Determination,
                                    x.WorkflowState),
                            x.ResponsibilityType,
                            x.InheritedFromOrganizationId,
                            x.SharedResponsibilityNotes,
                            x.ScoreContribution))
                .ToList());

    private static string? Normalize(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
}