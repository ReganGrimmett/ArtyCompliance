using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Services;
using Arty.Application.AssessmentExecution;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.EntityFrameworkCore;

using Arty.Api.Data.Tenant.Frameworks;
namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class AssessmentExecutionTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public AssessmentExecutionTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext;
    }

    public async Task<
        AssessmentExecutionWorkspaceResult>
        GetWorkspaceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .Include(x => x.FrameworkNodes)
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken) ??
            throw NotFound(
                "Assessment was not found.");

        var states =
            await db.Set<
                    AssessmentExecutionNodeState>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .ToListAsync(
                    cancellationToken);

        var findings =
            await db.Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived &&
                        x.AssessmentFrameworkNodeId
                            .HasValue)
                .Select(
                    x =>
                        x.AssessmentFrameworkNodeId!
                            .Value)
                .ToListAsync(
                    cancellationToken);

        var workItems =
            await db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived)
                .Select(x => x.Id)
                .ToListAsync(
                    cancellationToken);

        var workLinks =
            workItems.Count == 0
                ? new List<
                    AssessmentWorkItemLink>()
                : await db.Set<
                        AssessmentWorkItemLink>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            workItems.Contains(
                                x.WorkItemId) &&
                            x.LinkType ==
                                WorkItemLinkTypes
                                    .AssessmentNode &&
                            !x.IsRevoked)
                    .ToListAsync(
                        cancellationToken);

        var requirements =
            await db.Set<
                    AssessmentArtifactRequirement>()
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
                            x.ArtifactId
                        })
                .ToListAsync(
                    cancellationToken);

        var relationships =
            await db.Set<
                    AssessmentArtifactRelationship>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.LogicalNodeId.HasValue)
                .Select(
                    x =>
                        new
                        {
                            x.AssessmentArtifactRequirementId,
                            LogicalNodeId =
                                x.LogicalNodeId!.Value
                        })
                .ToListAsync(
                    cancellationToken);

        var stateByNode =
            states.ToDictionary(
                x => x.AssessmentFrameworkNodeId);

        var findingsByNode =
            findings
                .GroupBy(x => x)
                .ToDictionary(
                    x => x.Key,
                    x => x.Count());

        var workByNode =
            workLinks
                .GroupBy(x => x.TargetId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                        x.Select(y => y.WorkItemId)
                            .Distinct()
                            .Count());

        var requirementById =
            requirements.ToDictionary(
                x => x.Id);

        var requirementsByLogicalNode =
            relationships
                .GroupBy(x => x.LogicalNodeId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                        x.Select(
                                y =>
                                    y.AssessmentArtifactRequirementId)
                            .Distinct()
                            .ToArray());

        var nodes =
            assessment.FrameworkNodes
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Code)
                .Select(
                    node =>
                    {
                        stateByNode.TryGetValue(
                            node.Id,
                            out var state);

                        findingsByNode.TryGetValue(
                            node.Id,
                            out var findingCount);

                        workByNode.TryGetValue(
                            node.Id,
                            out var workItemCount);

                        var requirementIds =
                            requirementsByLogicalNode
                                .TryGetValue(
                                    node.LogicalNodeId,
                                    out var mapped)
                                ? mapped
                                : Array.Empty<Guid>();

                        var collectedCount =
                            requirementIds.Count(
                                id =>
                                    requirementById
                                        .TryGetValue(
                                            id,
                                            out var requirement) &&
                                    requirement.ArtifactId
                                        .HasValue);

                        return new
                            AssessmentExecutionNodeResult(
                                node.Id,
                                node.ParentAssessmentNodeId,
                                node.FrameworkNodeId,
                                node.LogicalNodeId,
                                node.NodeKey,
                                node.CanonicalType,
                                node.DisplayType,
                                node.Code,
                                node.Title,
                                node.SortOrder,
                                node.IsAssessable,
                                node.IsScoreBearing,
                                node.AllowNotApplicable,
                                node.RollupFromChildren,
                                node.InheritanceAllowed,
                                node.Determination,
                                node.WorkflowState,
                                FrameworkRules
                                    .GetEvaluationState(
                                        node.Determination,
                                        node.WorkflowState),
                                node.ResponsibilityType,
                                node.InheritedFromOrganizationId,
                                node.SharedResponsibilityNotes,
                                node.ScoreContribution,
                                state?
                                    .ImplementationStatement,
                                state?.AssessmentNotes,
                                state?
                                    .DeterminationRationale,
                                state?.ConcurrencyToken,
                                findingCount,
                                workItemCount,
                                requirementIds.Length,
                                collectedCount)
                            {
                                SpecialScoringState =
                                    state?.SpecialScoringState,

                                AssessmentMethods =
                                    ParseAssessmentMethods(
                                        state?
                                            .AssessmentMethodsJson),

                                TrendingDetermination =
                                    state?.TrendingDetermination,

                                AssignedAssessorUserId =
                                    state?
                                        .AssignedAssessorUserId,

                                DueDateUtc =
                                    state?
                                        .DueDateUtc,

                                UpdatedByUserId =
                                    state?
                                        .UpdatedByUserId,

                                UpdatedAtUtc =
                                    state?
                                        .UpdatedAtUtc
                            };
                    })
                .ToList();
        await OverlayObjectiveOperationalProjectionAsync(
            db,
            assessmentId,
            nodes,
            cancellationToken);

        return new(
            assessment.Id,
            assessment.Name,
            assessment.FrameworkId,
            assessment.FrameworkVersionId,
            assessment.Framework,
            assessment.Level,
            assessment.Revision,
            assessment.AssessmentType,
            assessment.Status,
            assessment.Outcome,
            assessment.ProgressPercent,
            assessment.ReadinessPercent,
            assessment.CurrentScore,
            assessment.MaximumScore,
            assessment.ScoringComplete,
            assessment.IsFinalized,
            assessment.VersionNumber,
            assessment.ConcurrencyToken,
            nodes);
    }

    public async Task<
        AssessmentExecutionMutationResult>
        UpdateNarrativeAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentExecutionNarrativeRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await LoadMutableAssessmentAsync(
                db,
                assessmentId,
                request
                    .ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var node =
            RequireNode(
                assessment,
                assessmentNodeId);

        if (!node.IsAssessable)
        {
            throw Validation(
                "Only assessable nodes can store execution narratives.");
        }

        var state =
            await GetStateAsync(
                db,
                assessment.Id,
                node.Id,
                cancellationToken);

        RequireExecutionConcurrency(
            state,
            request
                .ExpectedExecutionConcurrencyToken);

        var beforeJson =
            SerializeNodeState(
                node,
                state);

        var now =
            DateTime.UtcNow;

        if (state is null)
        {
            state =
                new AssessmentExecutionNodeState
                {
                    AssessmentId =
                        assessment.Id,

                    AssessmentFrameworkNodeId =
                        node.Id,

                    CreatedAtUtc =
                        now
                };

            db.Set<
                    AssessmentExecutionNodeState>()
                .Add(state);
        }

        state.ImplementationStatement =
            Normalize(
                request.ImplementationStatement,
                16000);

        state.AssessmentNotes =
            Normalize(
                request.AssessmentNotes,
                8000);

        state.UpdatedByUserId =
            current.UserId;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        node.WorkflowState =
            AssessmentExecutionRules
                .ResolveWorkflowState(
                    node.Determination,
                    state.ImplementationStatement);

        node.UpdatedByUserId =
            current.UserId;

        node.UpdatedAtUtc =
            now;

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        AddHistory(
            db,
            assessment,
            node,
            state,
            current,
            organizationId,
            AssessmentExecutionActions
                .NarrativeUpdated,
            beforeJson,
            SerializeNodeState(
                node,
                state),
            now);

        AddAssessmentRevision(
            db,
            assessment,
            current,
            "ExecutionNarrativeUpdated",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.NodeKey,
                node.WorkflowState
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return MutationResult(
            assessment,
            node,
            state);
    }

    public async Task<
        AssessmentExecutionMutationResult>
        UpdateDeterminationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentExecutionDeterminationRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await LoadMutableAssessmentAsync(
                db,
                assessmentId,
                request
                    .ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var node =
            RequireNode(
                assessment,
                assessmentNodeId);

        ValidateDeterminationRequest(
            node,
            request);

        var state =
            await GetStateAsync(
                db,
                assessment.Id,
                node.Id,
                cancellationToken);

        RequireExecutionConcurrency(
            state,
            request
                .ExpectedExecutionConcurrencyToken);

        var beforeJson =
            SerializeNodeState(
                node,
                state);

        var parentBefore =
            assessment.FrameworkNodes
                .Where(
                    x =>
                        !x.IsAssessable &&
                        x.RollupFromChildren)
                .ToDictionary(
                    x => x.Id,
                    x =>
                        SerializeNodeState(
                            x,
                            null));

        var now =
            DateTime.UtcNow;

        if (state is null)
        {
            state =
                new AssessmentExecutionNodeState
                {
                    AssessmentId =
                        assessment.Id,

                    AssessmentFrameworkNodeId =
                        node.Id,

                    CreatedAtUtc =
                        now
                };

            db.Set<
                    AssessmentExecutionNodeState>()
                .Add(state);
        }

        state.DeterminationRationale =
            Normalize(
                request.DeterminationRationale,
                8000);

        state.UpdatedByUserId =
            current.UserId;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        var persistence =
            AssessmentExecutionRules
                .ToPersistence(
                    request.EvaluationState,
                    state.ImplementationStatement);

        node.Determination =
            persistence.Determination;

        node.WorkflowState =
            persistence.WorkflowState;

        node.ResponsibilityType =
            request.ResponsibilityType;

        node.InheritedFromOrganizationId =
            string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes
                    .Inherited,
                StringComparison.Ordinal)
                ? request.InheritedFromOrganizationId
                : null;

        node.SharedResponsibilityNotes =
            string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes
                    .Shared,
                StringComparison.Ordinal)
                ? Normalize(
                    request.SharedResponsibilityNotes,
                    4000)
                : null;

        node.UpdatedByUserId =
            current.UserId;

        node.UpdatedAtUtc =
            now;

        string? pinnedFrameworkProfile =
            null;

        if (assessment.FrameworkVersionId.HasValue)
        {
            pinnedFrameworkProfile =
                await db.FrameworkVersions
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Id ==
                            assessment.FrameworkVersionId.Value)
                    .Select(
                        x => x.Profile)
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (pinnedFrameworkProfile is null)
            {
                throw Conflict(
                    "The assessment's pinned framework version could not be resolved.");
            }
        }

        var notApplicableEquivalentToMet =
            string.Equals(
                pinnedFrameworkProfile,
                BuiltInCmmcFrameworkCatalog.PolicyProfile,
                StringComparison.Ordinal);

        RollUpParents(
            assessment.FrameworkNodes,
            notApplicableEquivalentToMet);

        foreach (
            var parent
            in assessment.FrameworkNodes
                .Where(
                    x =>
                        parentBefore.ContainsKey(
                            x.Id)))
        {
            var after =
                SerializeNodeState(
                    parent,
                    null);

            if (string.Equals(
                    parentBefore[parent.Id],
                    after,
                    StringComparison.Ordinal))
            {
                continue;
            }

            parent.UpdatedByUserId =
                current.UserId;

            parent.UpdatedAtUtc =
                now;

            AddHistory(
                db,
                assessment,
                parent,
                null,
                current,
                organizationId,
                AssessmentExecutionActions
                    .RollupUpdated,
                parentBefore[parent.Id],
                SerializeNodeState(
                    parent,
                    null),
                now);
        }

        await RecalculateAssessmentAsync(
            db,
            assessment,
            cancellationToken);

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        AddHistory(
            db,
            assessment,
            node,
            state,
            current,
            organizationId,
            AssessmentExecutionActions
                .DeterminationUpdated,
            beforeJson,
            SerializeNodeState(
                node,
                state),
            now);

        AddAssessmentRevision(
            db,
            assessment,
            current,
            "ExecutionDeterminationUpdated",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.NodeKey,
                node.Determination,
                node.WorkflowState,
                node.ResponsibilityType,
                node.InheritedFromOrganizationId
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return MutationResult(
            assessment,
            node,
            state);
    }

    public async Task<
        IReadOnlyList<
            AssessmentExecutionNodeHistory>>
        GetNodeHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        await RequireContextAsync(
            organizationId,
            cancellationToken);

        var nodeExists =
            await db.AssessmentFrameworkNodes
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentNodeId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken);

        if (!nodeExists)
        {
            throw NotFound(
                "Assessment execution node was not found.");
        }

        return await db.Set<
                AssessmentExecutionNodeHistory>()
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId)
            .OrderByDescending(
                x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(
                cancellationToken);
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
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status401Unauthorized,
                    "An active security context is required.");
        }

        if (current.TargetOrganizationId !=
            organizationId)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status403Forbidden,
                    "The requested organization does not match the active target organization.");
        }

        return current;
    }

    private static async Task<Assessment>
        LoadMutableAssessmentAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken)
    {
        var assessment =
            await db.Assessments
                .Include(x => x.FrameworkNodes)
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken) ??
            throw NotFound(
                "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "The assessment is finalized. Reopen it before changing execution state.");
        }

        if (expectedConcurrencyToken ==
                Guid.Empty ||
            assessment.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "The assessment changed since it was loaded. Reload it before retrying.");
        }

        return assessment;
    }

    private static AssessmentFrameworkNode
        RequireNode(
            Assessment assessment,
            Guid assessmentNodeId) =>
        assessment.FrameworkNodes
            .SingleOrDefault(
                x =>
                    x.Id ==
                    assessmentNodeId) ??
        throw NotFound(
            "Assessment execution node was not found.");

    private static async Task<
        AssessmentExecutionNodeState?>
        GetStateAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken) =>
        await db.Set<
                AssessmentExecutionNodeState>()
            .SingleOrDefaultAsync(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId,
                cancellationToken);

    private static void
        RequireExecutionConcurrency(
            AssessmentExecutionNodeState? state,
            Guid? expectedToken)
    {
        if (state is null)
        {
            if (expectedToken.HasValue)
            {
                throw Conflict(
                    "Execution state does not yet exist for this node. Reload it before retrying.");
            }

            return;
        }

        if (!expectedToken.HasValue ||
            expectedToken.Value ==
                Guid.Empty ||
            state.ConcurrencyToken !=
                expectedToken.Value)
        {
            throw Conflict(
                "The execution node changed since it was loaded. Reload it before retrying.");
        }
    }

    private static void ValidateDeterminationRequest(
        AssessmentFrameworkNode node,
        UpdateAssessmentExecutionDeterminationRequest
            request)
    {
        if (!node.IsAssessable)
        {
            throw Validation(
                "Only assessable nodes can receive direct determinations.");
        }

        if (!FrameworkRules.IsKnownDetermination(
                request.EvaluationState))
        {
            throw Validation(
                "Assessment determination is invalid.");
        }

        if (!FrameworkRules
                .IsKnownResponsibilityType(
                    request.ResponsibilityType))
        {
            throw Validation(
                "Responsibility type is invalid.");
        }

        if (
            string.Equals(
                request.EvaluationState,
                FrameworkDeterminations
                    .NotApplicable,
                StringComparison.Ordinal) &&
            !node.AllowNotApplicable)
        {
            throw Validation(
                "This framework node does not permit a Not Applicable determination.");
        }

        if (string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes
                    .Inherited,
                StringComparison.Ordinal))
        {
            if (!node.InheritanceAllowed)
            {
                throw Validation(
                    "This framework node does not permit inheritance.");
            }

            if (!request
                    .InheritedFromOrganizationId
                    .HasValue ||
                request
                    .InheritedFromOrganizationId
                    .Value ==
                    Guid.Empty)
            {
                throw Validation(
                    "Inherited responsibility requires a source organization.");
            }
        }
        else if (request
                     .InheritedFromOrganizationId
                     .HasValue)
        {
            throw Validation(
                "InheritedFromOrganizationId is only valid for inherited responsibility.");
        }

        if (
            string.Equals(
                request.ResponsibilityType,
                FrameworkResponsibilityTypes
                    .Shared,
                StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(
                request.SharedResponsibilityNotes))
        {
            throw Validation(
                "Shared responsibility requires responsibility notes.");
        }
    }

    private static void RollUpParents(
        ICollection<AssessmentFrameworkNode>
            nodes,
        bool notApplicableEquivalentToMet)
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
            var rolledUp =
                FrameworkRules
                    .RollUpDetermination(
                        children[parent.Id]
                            .Select(
                                child =>
                                    FrameworkRules
                                        .GetEvaluationState(
                                            child.Determination,
                                            child.WorkflowState)));


            rolledUp =
                FrameworkRules
                    .NormalizeRolledUpDetermination(
                        rolledUp,
                        notApplicableEquivalentToMet &&
                        string.Equals(
                            parent.CanonicalType,
                            FrameworkNodeTypes.Requirement,
                            StringComparison.Ordinal));

            var persistence =
                FrameworkRules.ToPersistence(
                    rolledUp);

            parent.Determination =
                persistence.Determination;

            parent.WorkflowState =
                persistence.WorkflowState;
        }
    }

    private static async Task
        RecalculateAssessmentAsync(
            TenantDbContext db,
            Assessment assessment,
            CancellationToken cancellationToken)
    {
        if (!assessment.FrameworkVersionId
                .HasValue)
        {
            assessment.ReadinessPercent =
                null;

            return;
        }

        var profile =
            await db.FrameworkScoringProfiles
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
            var cmmcRuntime =
                await PrepareCmmcLevel2RuntimeScoringAsync(
                    db,
                    assessment,
                    profile,
                    cancellationToken);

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
                    assessment.FrameworkNodes
                        .Select(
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
                cmmcRuntime is null
                    ? score.IsComplete
                    : CmmcLevel2ScoringPolicy
                        .EvaluateAssessmentCompletion(
                            score.IsComplete,
                            cmmcRuntime
                                .SpecialScoringComplete,
                            cmmcRuntime
                                .SspEvaluationState)
                        .IsComplete;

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
                        FrameworkWorkflowStates
                            .Determined,
                        StringComparison.Ordinal));

        assessment.ProgressPercent =
            Math.Round(
                resolved *
                100m /
                assessable.Length,
                2);

        /*
         * Step 172 is the authoritative operational
         * readiness engine. Any assessment execution
         * mutation invalidates the previously projected
         * readiness value until readiness is recalculated.
         */
        assessment.ReadinessPercent =
            null;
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

        assessment.ReadinessPercent =
            null;
    }

    private static void AddHistory(
        TenantDbContext db,
        Assessment assessment,
        AssessmentFrameworkNode node,
        AssessmentExecutionNodeState? state,
        ActiveSecurityContext current,
        Guid targetOrganizationId,
        string action,
        string? beforeJson,
        string afterJson,
        DateTime now)
    {
        db.Set<
                AssessmentExecutionNodeHistory>()
            .Add(
                new AssessmentExecutionNodeHistory
                {
                    AssessmentId =
                        assessment.Id,

                    AssessmentFrameworkNodeId =
                        node.Id,

                    ExecutionNodeStateId =
                        state?.Id,

                    Action =
                        action,

                    BeforeJson =
                        beforeJson,

                    AfterJson =
                        afterJson,

                    ActorUserId =
                        current.UserId,

                    ActorOrganizationId =
                        current.ActorOrganizationId,

                    TargetOrganizationId =
                        targetOrganizationId,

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
    }

    private static void AddAssessmentRevision(
        TenantDbContext db,
        Assessment assessment,
        ActiveSecurityContext current,
        string eventType,
        object details,
        DateTime now)
    {
        db.AssessmentRevisions.Add(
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
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                OccurredAtUtc =
                    now
            });
    }

    private static string SerializeNodeState(
        AssessmentFrameworkNode node,
        AssessmentExecutionNodeState? state)
    {
        return JsonSerializer.Serialize(
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.LogicalNodeId,
                node.NodeKey,
                node.Determination,
                node.WorkflowState,
                node.ResponsibilityType,
                node.InheritedFromOrganizationId,
                node.SharedResponsibilityNotes,
                node.ScoreContribution,

                ImplementationStatement =
                    state?
                        .ImplementationStatement,

                AssessmentNotes =
                    state?.AssessmentNotes,

                DeterminationRationale =
                    state?
                        .DeterminationRationale,

                SpecialScoringState =
                    state?.SpecialScoringState,

                ExecutionConcurrencyToken =
                    state?.ConcurrencyToken
            });
    }

    private static IReadOnlyList<string>
        ParseAssessmentMethods(
            string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<string>();
        }

        string[] values;

        try
        {
            values =
                JsonSerializer.Deserialize<
                    string[]>(json) ??
                Array.Empty<string>();
        }
        catch (JsonException exception)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status500InternalServerError,
                    "Persisted Objective assessment methods contain invalid JSON.",
                    exception);
        }

        if (
            !AssessmentObjectiveWorkspaceRules
                .TryNormalizeAssessmentMethods(
                    values,
                    out var normalized,
                    out var error))
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status500InternalServerError,
                    error ??
                    "Persisted Objective assessment methods are invalid.");
        }

        return normalized;
    }

    private static
        AssessmentExecutionMutationResult
        MutationResult(
            Assessment assessment,
            AssessmentFrameworkNode node,
            AssessmentExecutionNodeState state) =>
        new(
            assessment.Id,
            node.Id,
            node.Determination,
            node.WorkflowState,
            FrameworkRules.GetEvaluationState(
                node.Determination,
                node.WorkflowState),
            node.ResponsibilityType,
            node.InheritedFromOrganizationId,
            node.SharedResponsibilityNotes,
            state.ImplementationStatement,
            state.AssessmentNotes,
            state.DeterminationRationale,
            node.ScoreContribution,
            assessment.ProgressPercent,
            assessment.ReadinessPercent,
            assessment.CurrentScore,
            assessment.MaximumScore,
            assessment.ScoringComplete,
            assessment.VersionNumber,
            assessment.ConcurrencyToken,
            state.ConcurrencyToken);

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException
                exception)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status409Conflict,
                    "The assessment execution state changed concurrently.",
                    exception);
        }
        catch (DbUpdateException exception)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status409Conflict,
                    "The assessment execution operation violated a persistence constraint.",
                    exception);
        }
    }

    private static string? Normalize(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw Validation(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static
        AssessmentExecutionTenantException
        NotFound(
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private static
        AssessmentExecutionTenantException
        Conflict(
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            message);

    private static
        AssessmentExecutionTenantException
        Validation(
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);
}

public sealed class
    AssessmentExecutionTenantException
    : Exception
{
    public AssessmentExecutionTenantException(
        int statusCode,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;
    }

    public AssessmentExecutionTenantException(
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