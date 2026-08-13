using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;

namespace Arty.Api.Services;

public static class AssessmentFrameworkMaterializer
{
    public static int Materialize(
        Assessment assessment,
        FrameworkVersion version,
        DateTime createdAtUtc)
    {
        ArgumentNullException.ThrowIfNull(
            assessment);

        ArgumentNullException.ThrowIfNull(
            version);

        if (!FrameworkRules
                .CanUseVersionForAssessment(
                    version.Status))
        {
            throw new InvalidOperationException(
                "Only a published framework version can be materialized into an assessment.");
        }

        if (assessment.FrameworkNodes.Count > 0)
        {
            throw new InvalidOperationException(
                "Assessment framework state has already been materialized.");
        }

        if (
            assessment.FrameworkId !=
                version.FrameworkId ||
            assessment.FrameworkVersionId !=
                version.Id)
        {
            throw new InvalidOperationException(
                "Assessment framework references do not match the framework version being materialized.");
        }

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
                        createdAtUtc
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

            if (!instances.TryGetValue(
                    node.ParentNodeId.Value,
                    out var parent))
            {
                throw new InvalidOperationException(
                    $"Framework node '{node.Key}' references a parent that is not part of the pinned version.");
            }

            instances[node.Id]
                .ParentAssessmentNodeId =
                    parent.Id;
        }

        if (
            version.ScoringProfile is null ||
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
                !version.ScoringProfile.Rules
                    .Any(
                        x =>
                            x.IsRequiredForCompletion);
        }

        assessment.ProgressPercent =
            0m;

        assessment.ReadinessPercent =
            null;

        return instances.Count;
    }
}