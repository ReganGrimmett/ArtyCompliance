using Arty.Application.Assessments;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Api.Data.Tenant.Execution;
using Arty.Application.AssessmentExecution;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed class AssessmentWorkspaceTenantService
{
    private readonly TenantDbContext _db;

    public AssessmentWorkspaceTenantService(
        TenantDbContext db)
    {
        _db = db;
    }

    public async Task<AssessmentWorkspaceResult?> GetAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id == assessmentId)
                .Select(
                    x =>
                        new AssessmentProjection(
                            x.Id,
                            x.Name,
                            x.Framework,
                            x.Level,
                            x.Revision,
                            x.AssessmentType,
                            x.Status,
                            x.WorkflowState,
                            x.IsFinalized,
                            x.ProgressPercent,
                            x.ReadinessPercent,
                            x.CurrentScore,
                            x.MaximumScore,
                            x.ScoringComplete,
                            x.AssessmentDate,
                            x.Outcome,
                            x.Determination,
                            x.VersionNumber,
                            x.ConcurrencyToken,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc,
                            x.WorkflowSequenceNumber,
                            x.WorkflowStateChangedAtUtc))
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        var frameworkNodes =
            await _db.AssessmentFrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.AssessmentId ==
                        assessmentId)
                .Select(
                    node =>
                        new FrameworkNodeProjection(
                            node.Id,
                            node.ParentAssessmentNodeId,
                            node.CanonicalType,
                            node.DisplayType,
                            node.IsAssessable,
                            node.Determination,
                            node.WorkflowState))
                .ToListAsync(
                    cancellationToken);

        /*
         * Step 234D.1S.E.3F.5G.5A
         *
         * Assessment Home completion is a preparation projection.
         * Final C3PAO Determination is deliberately not used to
         * calculate preparation completion.
         */
        var objectiveOperationalStates =
            await _db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .Include(
                    state =>
                        state.PreparationStatuses)
                .Where(
                    state =>
                        state.AssessmentId ==
                            assessmentId)
                .ToListAsync(
                    cancellationToken);

        var preparationStatusesByNodeId =
            objectiveOperationalStates
                .ToDictionary(
                    state =>
                        state
                            .AssessmentFrameworkNodeId,
                    state =>
                        (
                            IReadOnlyCollection<string>
                        )
                        state
                            .PreparationStatuses
                            .Select(
                                status =>
                                    status.Status)
                            .ToArray());

        var requirementSummary =
            BuildRequirementSummary(
                frameworkNodes,
                preparationStatusesByNodeId);

        var evidenceCount =
            await _db.Artifacts
                .AsNoTracking()
                .CountAsync(
                    artifact =>
                        artifact.AssessmentId ==
                            assessmentId &&
                        !artifact.IsDeleted,
                    cancellationToken);

        var documentCount =
            await _db.ManagedDocuments
                .AsNoTracking()
                .CountAsync(
                    document =>
                        document.AssessmentId ==
                            assessmentId &&
                        !document.IsArchived,
                    cancellationToken);

        var finalizedDocumentCount =
            await _db.ManagedDocuments
                .AsNoTracking()
                .CountAsync(
                    document =>
                        document.AssessmentId ==
                            assessmentId &&
                        document.IsFinalized &&
                        !document.IsArchived,
                    cancellationToken);

        var openFindings =
            await _db.Set<AssessmentFinding>()
                .AsNoTracking()
                .CountAsync(
                    finding =>
                        finding.AssessmentId ==
                            assessmentId &&
                        !finding.IsArchived &&
                        finding.LifecycleState !=
                            "Closed",
                    cancellationToken);

        var closedFindings =
            await _db.Set<AssessmentFinding>()
                .AsNoTracking()
                .CountAsync(
                    finding =>
                        finding.AssessmentId ==
                            assessmentId &&
                        finding.LifecycleState ==
                            "Closed",
                    cancellationToken);

        var openTasks =
            await _db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .CountAsync(
                    task =>
                        task.AssessmentId ==
                            assessmentId &&
                        !task.IsArchived &&
                        task.CompletedAtUtc ==
                            null,
                    cancellationToken);

        var completedTasks =
            await _db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .CountAsync(
                    task =>
                        task.AssessmentId ==
                            assessmentId &&
                        !task.IsArchived &&
                        task.CompletedAtUtc !=
                            null,
                    cancellationToken);

        var primaryResources =
            await (
                from assignment in
                    _db.Set<AssessmentResourceAssignment>()
                        .AsNoTracking()
                join role in
                    _db.Set<ResourceRoleDefinition>()
                        .AsNoTracking()
                    on assignment.ResourceRoleDefinitionId
                    equals role.Id
                where
                    assignment.AssessmentId ==
                        assessmentId &&
                    assignment.IsActive &&
                    assignment.IsPrimary &&
                    !role.IsArchived
                orderby
                    role.Name,
                    assignment.AssignedAtUtc
                select
                    new AssessmentWorkspacePrimaryResourceSummary(
                        assignment.Id,
                        role.Id,
                        role.RoleKey,
                        role.Name,
                        assignment.AssignedUserId,
                        assignment.EffectiveFromUtc,
                        assignment.AssignedAtUtc)
            )
            .ToListAsync(
                cancellationToken);

        var totalAssessableNodes =
            frameworkNodes.Count(
                node =>
                    node.IsAssessable);

        var determinedNodes =
            frameworkNodes.Count(
                node =>
                    node.IsAssessable &&
                    !string.IsNullOrWhiteSpace(
                        node.Determination));

        var needsEvidenceNodes =
            frameworkNodes.Count(
                node =>
                    node.IsAssessable &&
                    string.IsNullOrWhiteSpace(
                        node.Determination) &&
                    string.Equals(
                        node.WorkflowState,
                        "NeedsEvidence",
                        StringComparison.OrdinalIgnoreCase));

        var notMetNodes =
            frameworkNodes.Count(
                node =>
                    node.IsAssessable &&
                    string.Equals(
                        node.Determination,
                        "NotMet",
                        StringComparison.OrdinalIgnoreCase));

                var availableTransitions =
            AssessmentWorkflowStateMachine
                .GetAllowedTransitions(
                    assessment.WorkflowState);

        var actionAvailability =
            AssessmentWorkspacePrimaryActionAvailability
                .Resolve(
                    assessment.Status,
                    assessment.WorkflowState,
                    assessment.IsFinalized,
                    assessment.ScoringComplete,
                    availableTransitions);

        var actions =
            new AssessmentWorkspaceActionSummary(
                actionAvailability.CanStartAssessment,
                actionAvailability.CanSendToQa,
                actionAvailability.CanCloseAssessment);

return new AssessmentWorkspaceResult(
            assessment.Id,

            new AssessmentWorkspaceAssessmentSummary(
                assessment.Name,
                assessment.Framework,
                assessment.Level,
                assessment.Revision,
                assessment.AssessmentType,
                assessment.Status,
                assessment.WorkflowState,
                assessment.IsFinalized,
                assessment.ProgressPercent,
                assessment.ReadinessPercent,
                assessment.CurrentScore,
                assessment.MaximumScore,
                assessment.ScoringComplete,
                assessment.AssessmentDate,
                assessment.Outcome,
                assessment.Determination,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,
                assessment.CreatedAtUtc,
                assessment.UpdatedAtUtc),

            new AssessmentWorkspaceWorkflowSummary(
                assessment.WorkflowState,
                assessment.WorkflowSequenceNumber,
                assessment.WorkflowStateChangedAtUtc,
                AssessmentWorkflowStateMachine
                    .GetAllowedTransitions(
                        assessment.WorkflowState)),

            requirementSummary,

            new AssessmentWorkspaceExecutionSummary(
                totalAssessableNodes,
                determinedNodes,
                needsEvidenceNodes,
                notMetNodes),

            new AssessmentWorkspaceEvidenceSummary(
                evidenceCount,
                evidenceCount),

            new AssessmentWorkspaceDocumentSummary(
                documentCount,
                finalizedDocumentCount),

            new AssessmentWorkspaceFindingSummary(
                openFindings,
                closedFindings),

            new AssessmentWorkspaceTaskSummary(
                openTasks,
                completedTasks),

            new AssessmentWorkspaceAssuranceSummary(
                0,
                0),

            primaryResources,

            DateTime.UtcNow)
        {
            Actions = actions
        };
    }

    private static AssessmentWorkspaceRequirementSummary
        BuildRequirementSummary(
            IReadOnlyList<FrameworkNodeProjection> nodes,
            IReadOnlyDictionary<
                Guid,
                IReadOnlyCollection<string>>
                    preparationStatusesByNodeId)
    {
        var byId =
            nodes.ToDictionary(
                node =>
                    node.Id);

        var children =
            nodes
                .Where(
                    node =>
                        node.ParentAssessmentNodeId
                            .HasValue)
                .GroupBy(
                    node =>
                        node.ParentAssessmentNodeId!
                            .Value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.ToArray());

        var domains =
            nodes
                .Where(
                    node =>
                        IsNodeType(
                            node,
                            "domain"))
                .ToArray();

        var requirements =
            nodes
                .Where(
                    node =>
                        IsNodeType(
                            node,
                            "requirement",
                            "control",
                            "practice"))
                .ToArray();

        var objectives =
            nodes
                .Where(
                    node =>
                        IsNodeType(
                            node,
                            "objective"))
                .ToArray();

        bool IsObjectivePrepared(
            FrameworkNodeProjection node)
        {
            return
                preparationStatusesByNodeId
                    .TryGetValue(
                        node.Id,
                        out var statuses) &&
                AssessmentObjectiveOperationalRules
                    .IsPreparationComplete(
                        statuses);
        }

        var completedObjectiveIds =
            objectives
                .Where(
                    IsObjectivePrepared)
                .Select(
                    node =>
                        node.Id)
                .ToHashSet();

        /*
         * Keep the existing wire-contract names for backward
         * compatibility. Their preparation-screen semantics are
         * now canonical Objective completion.
         */
        return new AssessmentWorkspaceRequirementSummary(
            domains.Length,
            domains.Count(
                node =>
                    IsPreparationHierarchyComplete(
                        node.Id,
                        byId,
                        children,
                        completedObjectiveIds)),
            requirements.Length,
            requirements.Count(
                node =>
                    IsPreparationHierarchyComplete(
                        node.Id,
                        byId,
                        children,
                        completedObjectiveIds)),
            objectives.Length,
            completedObjectiveIds.Count,
            objectives.Length,
            completedObjectiveIds.Count);
    }
    private static bool IsPreparationHierarchyComplete(
        Guid rootId,
        IReadOnlyDictionary<
            Guid,
            FrameworkNodeProjection> byId,
        IReadOnlyDictionary<
            Guid,
            FrameworkNodeProjection[]> children,
        IReadOnlySet<Guid>
            completedObjectiveIds)
    {
        if (
            !byId.TryGetValue(
                rootId,
                out var root))
        {
            return false;
        }

        if (
            IsNodeType(
                root,
                "objective"))
        {
            return
                completedObjectiveIds
                    .Contains(
                        root.Id);
        }

        var stack =
            new Stack<
                FrameworkNodeProjection>();

        var visited =
            new HashSet<Guid>();

        var foundObjective =
            false;

        stack.Push(
            root);

        while (
            stack.Count >
            0)
        {
            var current =
                stack.Pop();

            if (
                !visited.Add(
                    current.Id))
            {
                continue;
            }

            if (
                IsNodeType(
                    current,
                    "objective"))
            {
                foundObjective =
                    true;

                if (
                    !completedObjectiveIds
                        .Contains(
                            current.Id))
                {
                    return false;
                }

                continue;
            }

            if (
                children.TryGetValue(
                    current.Id,
                    out var descendants))
            {
                foreach (
                    var child
                    in descendants)
                {
                    stack.Push(
                        child);
                }
            }
        }

        return foundObjective;
    }
    private static bool IsNodeType(
        FrameworkNodeProjection node,
        params string[] expectedTypes)
    {
        var canonical =
            NormalizeNodeType(
                node.CanonicalType);

        var display =
            NormalizeNodeType(
                node.DisplayType);

        return expectedTypes.Any(
            expected =>
            {
                var normalized =
                    NormalizeNodeType(
                        expected);

                return canonical ==
                           normalized ||
                       display ==
                           normalized ||
                       canonical.EndsWith(
                           normalized,
                           StringComparison.Ordinal) ||
                       display.EndsWith(
                           normalized,
                           StringComparison.Ordinal);
            });
    }

    private static string NormalizeNodeType(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return string.Empty;
        }

        return new string(
            value
                .Where(
                    char.IsLetterOrDigit)
                .Select(
                    char.ToLowerInvariant)
                .ToArray());
    }

    private sealed record AssessmentProjection(
        Guid Id,
        string Name,
        string Framework,
        string Level,
        string Revision,
        string AssessmentType,
        string Status,
        string WorkflowState,
        bool IsFinalized,
        decimal ProgressPercent,
        decimal? ReadinessPercent,
        decimal? CurrentScore,
        decimal? MaximumScore,
        bool ScoringComplete,
        DateTime? AssessmentDate,
        string? Outcome,
        string? Determination,
        int VersionNumber,
        Guid ConcurrencyToken,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc,
        int WorkflowSequenceNumber,
        DateTime? WorkflowStateChangedAtUtc);

    private sealed record FrameworkNodeProjection(
        Guid Id,
        Guid? ParentAssessmentNodeId,
        string CanonicalType,
        string DisplayType,
        bool IsAssessable,
        string? Determination,
        string WorkflowState);
}
