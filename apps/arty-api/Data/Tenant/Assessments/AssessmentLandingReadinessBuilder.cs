using Arty.Application.AssessmentExecution;

namespace Arty.Api.Data.Tenant.Assessments;

internal sealed record AssessmentLandingReadinessBreakdown(
    AssessmentLandingReadinessCounts Domains,
    AssessmentLandingReadinessCounts Controls,
    AssessmentLandingReadinessCounts Objectives);

internal sealed record AssessmentLandingFrameworkNodeProjection(
    Guid AssessmentId,
    Guid Id,
    Guid? ParentAssessmentNodeId,
    string? CanonicalType,
    string? DisplayType,
    bool IsAssessable,
    string? Determination);

internal sealed record AssessmentLandingResourceProjection(
    Guid AssessmentId,
    Guid AssignmentId,
    Guid ResourceRoleDefinitionId,
    string RoleKey,
    string RoleName,
    Guid AssignedUserId,
    DateTime EffectiveFromUtc,
    DateTime AssignedAtUtc);

internal static class AssessmentLandingReadinessBuilder
{
    public static AssessmentLandingReadinessBreakdown Build(
        IReadOnlyList<
            AssessmentLandingFrameworkNodeProjection>
            nodes,
        IReadOnlyDictionary<
            Guid,
            IReadOnlyCollection<string>>
            preparationStatusesByNodeId)
    {
        ArgumentNullException.ThrowIfNull(
            nodes);

        ArgumentNullException.ThrowIfNull(
            preparationStatusesByNodeId);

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

        var controls =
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

        var completedObjectiveIds =
            objectives
                .Where(
                    objective =>
                        IsObjectivePrepared(
                            objective.Id,
                            preparationStatusesByNodeId))
                .Select(
                    objective =>
                        objective.Id)
                .ToHashSet();

        return new
            AssessmentLandingReadinessBreakdown(
                new AssessmentLandingReadinessCounts(
                    domains.Count(
                        node =>
                            IsPreparationHierarchyComplete(
                                node.Id,
                                byId,
                                children,
                                completedObjectiveIds)),
                    domains.Length),

                new AssessmentLandingReadinessCounts(
                    controls.Count(
                        node =>
                            IsPreparationHierarchyComplete(
                                node.Id,
                                byId,
                                children,
                                completedObjectiveIds)),
                    controls.Length),

                new AssessmentLandingReadinessCounts(
                    completedObjectiveIds.Count,
                    objectives.Length));
    }

    public static AssessmentLandingReadinessBreakdown
        Empty() =>
            new(
                new AssessmentLandingReadinessCounts(
                    0,
                    0),

                new AssessmentLandingReadinessCounts(
                    0,
                    0),

                new AssessmentLandingReadinessCounts(
                    0,
                    0));

    private static bool IsObjectivePrepared(
        Guid objectiveId,
        IReadOnlyDictionary<
            Guid,
            IReadOnlyCollection<string>>
            preparationStatusesByNodeId)
    {
        return
            preparationStatusesByNodeId
                .TryGetValue(
                    objectiveId,
                    out var statuses) &&
            AssessmentObjectiveOperationalRules
                .IsPreparationComplete(
                    statuses);
    }

    private static bool
        IsPreparationHierarchyComplete(
            Guid rootId,
            IReadOnlyDictionary<
                Guid,
                AssessmentLandingFrameworkNodeProjection>
                byId,
            IReadOnlyDictionary<
                Guid,
                AssessmentLandingFrameworkNodeProjection[]>
                children,
            IReadOnlySet<Guid>
                completedObjectiveIds)
    {
        if (
            !byId.TryGetValue(
                rootId,
                out var root)
        )
        {
            return false;
        }

        if (
            IsNodeType(
                root,
                "objective")
        )
        {
            return
                completedObjectiveIds
                    .Contains(
                        root.Id);
        }

        var stack =
            new Stack<
                AssessmentLandingFrameworkNodeProjection>();

        var visited =
            new HashSet<Guid>();

        var foundObjective =
            false;

        stack.Push(
            root);

        while (
            stack.Count >
            0
        )
        {
            var current =
                stack.Pop();

            if (
                !visited.Add(
                    current.Id)
            )
            {
                continue;
            }

            if (
                IsNodeType(
                    current,
                    "objective")
            )
            {
                foundObjective =
                    true;

                if (
                    !completedObjectiveIds
                        .Contains(
                            current.Id)
                )
                {
                    return false;
                }

                continue;
            }

            if (
                !children.TryGetValue(
                    current.Id,
                    out var childNodes)
            )
            {
                continue;
            }

            foreach (
                var child
                in childNodes)
            {
                stack.Push(
                    child);
            }
        }

        return foundObjective;
    }

    private static bool IsNodeType(
        AssessmentLandingFrameworkNodeProjection node,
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

                return
                    canonical ==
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
        if (
            string.IsNullOrWhiteSpace(
                value)
        )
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
}