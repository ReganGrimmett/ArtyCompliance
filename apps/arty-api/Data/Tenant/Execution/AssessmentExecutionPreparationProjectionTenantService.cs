using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.AssessmentExecution;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    private static async Task
        OverlayObjectiveOperationalProjectionAsync(
            TenantDbContext db,
            Guid assessmentId,
            IList<
                AssessmentExecutionNodeResult> nodes,
            CancellationToken cancellationToken)
    {
        if (nodes.Count == 0)
        {
            return;
        }

        var operational =
            await db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .Include(
                    x => x.PreparationStatuses)
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .ToDictionaryAsync(
                    x =>
                        x.AssessmentFrameworkNodeId,
                    cancellationToken);

        for (
            var index = 0;
            index < nodes.Count;
            index++)
        {
            var node =
                nodes[index];

            if (
                !operational.TryGetValue(
                    node.AssessmentFrameworkNodeId,
                    out var state))
            {
                continue;
            }

            nodes[index] =
                node with
                {
                    PreparationStatuses =
                        AssessmentObjectiveOperationalRules
                            .NormalizeStatusSelection(
                                state.PreparationStatuses
                                    .Select(
                                        x => x.Status)),

                    TrendingDetermination =
                        AssessmentObjectiveOperationalRules
                            .NormalizeTrendingDetermination(
                                state
                                    .TrendingDetermination)
                };
        }
    }

    private static async Task
        RecalculatePreparationProjectionAsync(
            TenantDbContext db,
            Guid assessmentId,
            AssessmentObjectiveOperationalState
                stateOverride,
            CancellationToken cancellationToken)
    {
        var assessment =
            await db.Assessments
                .Include(
                    x => x.FrameworkNodes)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ?? throw ObjectiveNotFound(
                "Assessment was not found.");

        var operational =
            await db.Set<
                    AssessmentObjectiveOperationalState>()
                .AsNoTracking()
                .Include(
                    x => x.PreparationStatuses)
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .ToDictionaryAsync(
                    x =>
                        x.AssessmentFrameworkNodeId,
                    cancellationToken);

        /*
         * The current mutation has not yet been committed.
         * Overlay the tracked state so aggregate calculation sees
         * the exact state that will be saved atomically.
         */
        operational[
            stateOverride
                .AssessmentFrameworkNodeId] =
            stateOverride;

        /*
         * Legacy Trending remains a read-only compatibility source
         * for Objectives that have not yet materialized canonical
         * operational state. Canonical operational state always wins.
         */
        var legacyTrending =
            await db.Set<
                    AssessmentExecutionNodeState>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .ToDictionaryAsync(
                    x =>
                        x.AssessmentFrameworkNodeId,
                    x =>
                        x.TrendingDetermination,
                    cancellationToken);

        string? TrendingFor(
            Guid assessmentFrameworkNodeId)
        {
            if (
                operational.TryGetValue(
                    assessmentFrameworkNodeId,
                    out var state))
            {
                return state
                    .TrendingDetermination;
            }

            return legacyTrending
                .TryGetValue(
                    assessmentFrameworkNodeId,
                    out var legacy)
                        ? legacy
                        : null;
        }

        IReadOnlyCollection<string>
            PreparationFor(
                Guid assessmentFrameworkNodeId)
        {
            if (
                !operational.TryGetValue(
                    assessmentFrameworkNodeId,
                    out var state))
            {
                return Array.Empty<string>();
            }

            return AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    state.PreparationStatuses
                        .Select(
                            x => x.Status));
        }

        var objectiveNodes =
            assessment.FrameworkNodes
                .Where(
                    node =>
                        node.IsAssessable &&
                        IsPreparationObjectiveNode(
                            node))
                .ToArray();

        var rollup =
            AssessmentObjectivePreparationRollupRules
                .Build(
                    objectiveNodes.Select(
                        node =>
                            new
                                AssessmentObjectivePreparationRollupInput(
                                    node.Id,
                                    true,
                                    PreparationFor(
                                        node.Id),
                                    TrendingFor(
                                        node.Id))));

        assessment.ProgressPercent =
            rollup.ProgressPercent;

        /*
         * Assessment readiness is the canonical preparation
         * completion projection. Keep the persisted percentage in
         * lockstep so landing sorting/cards cannot read stale data.
         */
        assessment.ReadinessPercent =
            rollup.ProgressPercent;

        /*
         * Start with authoritative formal execution evaluation.
         * Objective Trending is used only when no formal
         * determination has been established for that Objective.
         */
        var evaluationByNodeId =
            assessment.FrameworkNodes
                .ToDictionary(
                    node => node.Id,
                    node =>
                        FrameworkRules
                            .GetEvaluationState(
                                node.Determination,
                                node.WorkflowState));

        foreach (
            var node
            in objectiveNodes)
        {
            if (
                !string.IsNullOrWhiteSpace(
                    node.Determination))
            {
                continue;
            }

            evaluationByNodeId[
                node.Id] =
                AssessmentObjectivePreliminaryScoringRules
                    .ToEvaluationState(
                        TrendingFor(
                            node.Id));
        }

        /*
         * CMMC scoring rules are normally attached to Requirement /
         * Control nodes. Roll Objective preliminary evaluation up
         * through rollup-enabled parents in memory before scoring.
         */
        RollUpPreparationEvaluation(
            assessment.FrameworkNodes,
            evaluationByNodeId);

        if (
            !assessment.FrameworkVersionId
                .HasValue)
        {
            assessment.CurrentScore =
                null;

            assessment.MaximumScore =
                null;

            assessment.ScoringComplete =
                true;

            foreach (
                var node
                in assessment.FrameworkNodes)
            {
                node.ScoreContribution =
                    0m;
            }
        }
        else
        {
            var profile =
                await db.FrameworkScoringProfiles
                    .AsNoTracking()
                    .Include(
                        x => x.Rules)
                    .SingleOrDefaultAsync(
                        x =>
                            x.FrameworkVersionId ==
                            assessment
                                .FrameworkVersionId
                                .Value,
                        cancellationToken);

            if (
                profile is null ||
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
                    var node
                    in assessment.FrameworkNodes)
                {
                    node.ScoreContribution =
                        0m;
                }
            }
            else
            {
                var score =
                    FrameworkScoringEngine
                        .Calculate(
                            profile.InitialScore,
                            profile
                                .AllowNegativeScores,
                            profile.MinimumScore,
                            profile.MaximumScore,
                            profile.Rules.Select(
                                rule =>
                                    new
                                        FrameworkScoreRule(
                                            rule.FrameworkNodeId,
                                            rule.MetDelta,
                                            rule.NotMetDelta,
                                            rule.NeedsEvidenceDelta,
                                            rule.NotApplicableDelta,
                                            rule.IsRequiredForCompletion)),
                            assessment.FrameworkNodes
                                .Select(
                                    node =>
                                        new
                                            FrameworkDeterminationValue(
                                                node.FrameworkNodeId,
                                                evaluationByNodeId[
                                                    node.Id])));

                assessment.CurrentScore =
                    score.Score;

                assessment.MaximumScore =
                    score.MaximumScore;

                assessment.ScoringComplete =
                    score.IsComplete;

                foreach (
                    var node
                    in assessment.FrameworkNodes)
                {
                    node.ScoreContribution =
                        score.Contributions
                            .TryGetValue(
                                node.FrameworkNodeId,
                                out var contribution)
                                    ? contribution
                                    : 0m;
                }
            }
        }

        /*
         * ProgressPercent, CurrentScore, MaximumScore and
         * ScoringComplete are deterministic projections of the
         * canonical Objective operational state.
         *
         * They are persisted by the surrounding SaveChanges so
         * Assessment landing/workspace reads remain inexpensive,
         * but they do not create an independent Assessment
         * business mutation:
         *
         * - do not rotate Assessment.ConcurrencyToken;
         * - do not increment Assessment.VersionNumber;
         * - do not duplicate the authoritative Objective
         *   operational audit event with an Assessment revision.
         *
         * EF still evaluates the tracked Assessment concurrency
         * token during persistence, so a genuinely concurrent
         * Assessment mutation continues to fail closed.
         */
    }

    private static void
        RollUpPreparationEvaluation(
            ICollection<
                AssessmentFrameworkNode> nodes,
            IDictionary<
                Guid,
                string> evaluationByNodeId)
    {
        var byId =
            nodes.ToDictionary(
                node => node.Id);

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
                    group => group.Key,
                    group => group.ToArray());

        var depths =
            new Dictionary<Guid, int>();

        int GetDepth(
            AssessmentFrameworkNode node)
        {
            if (
                depths.TryGetValue(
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
                        ? GetDepth(
                            parent) + 1
                        : 0;

            depths[
                node.Id] =
                depth;

            return depth;
        }

        foreach (
            var parent
            in nodes
                .Where(
                    node =>
                        node.RollupFromChildren &&
                        children.ContainsKey(
                            node.Id))
                .OrderByDescending(
                    GetDepth))
        {
            evaluationByNodeId[
                parent.Id] =
                FrameworkRules
                    .RollUpDetermination(
                        children[
                                parent.Id]
                            .Select(
                                child =>
                                    evaluationByNodeId[
                                        child.Id]));
        }
    }

    private static bool
        IsPreparationObjectiveNode(
            AssessmentFrameworkNode node)
    {
        static string NormalizeType(
            string? value) =>
            string.IsNullOrWhiteSpace(
                value)
                ? string.Empty
                : new string(
                    value
                        .Where(
                            char.IsLetterOrDigit)
                        .Select(
                            char.ToLowerInvariant)
                        .ToArray());

        var canonical =
            NormalizeType(
                node.CanonicalType);

        var display =
            NormalizeType(
                node.DisplayType);

        return
            canonical.EndsWith(
                "objective",
                StringComparison.Ordinal) ||
            display.EndsWith(
                "objective",
                StringComparison.Ordinal);
    }
}