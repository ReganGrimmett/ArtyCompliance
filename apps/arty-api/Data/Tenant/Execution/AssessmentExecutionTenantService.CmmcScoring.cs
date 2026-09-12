using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class AssessmentExecutionTenantService
{
    private const string
        SpecialScoringStateUpdatedAction =
            "SpecialScoringStateUpdated";

    public async Task<
        AssessmentExecutionSpecialScoringStateMutationResult>
        UpdateSpecialScoringStateAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentExecutionSpecialScoringStateRequest
                request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await LoadMutableAssessmentAsync(
                db,
                assessmentId,
                request.ExpectedAssessmentConcurrencyToken,
                cancellationToken);

        var node =
            RequireNode(
                assessment,
                assessmentNodeId);

        await RequireCmmcLevel2SpecialScoringNodeAsync(
            db,
            assessment,
            node,
            cancellationToken);

        var state =
            await GetStateAsync(
                db,
                assessment.Id,
                node.Id,
                cancellationToken);

        RequireExecutionConcurrency(
            state,
            request.ExpectedExecutionConcurrencyToken);

        var normalizedState =
            NormalizeCmmcSpecialScoringState(
                request.SpecialScoringState);

        ValidateCmmcSpecialScoringState(
            node,
            normalizedState);

        if (
            state is null &&
            normalizedState is null
        )
        {
            throw Validation(
                "Special scoring state is already unset for this requirement.");
        }

        if (
            state is not null &&
            string.Equals(
                state.SpecialScoringState,
                normalizedState,
                StringComparison.Ordinal)
        )
        {
            return
                SpecialScoringMutationResult(
                    assessment,
                    node,
                    state);
        }

        var beforeJson =
            SerializeNodeState(
                node,
                state);

        var previousState =
            state?.SpecialScoringState;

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

            db.Set<AssessmentExecutionNodeState>()
                .Add(state);
        }

        state.SpecialScoringState =
            normalizedState;

        state.UpdatedByUserId =
            current.UserId;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        node.UpdatedByUserId =
            current.UserId;

        node.UpdatedAtUtc =
            now;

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
            SpecialScoringStateUpdatedAction,
            beforeJson,
            SerializeNodeState(
                node,
                state),
            now);

        AddAssessmentRevision(
            db,
            assessment,
            current,
            "ExecutionSpecialScoringStateUpdated",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.NodeKey,
                node.Code,

                PreviousSpecialScoringState =
                    previousState,

                SpecialScoringState =
                    state.SpecialScoringState,

                node.ScoreContribution,

                assessment.CurrentScore,
                assessment.MaximumScore,
                assessment.ScoringComplete
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return
            SpecialScoringMutationResult(
                assessment,
                node,
                state);
    }

    private static async Task
        RequireCmmcLevel2SpecialScoringNodeAsync(
            TenantDbContext db,
            Assessment assessment,
            AssessmentFrameworkNode node,
            CancellationToken cancellationToken)
    {
        if (!assessment.FrameworkVersionId.HasValue)
        {
            throw Validation(
                "The assessment does not have a pinned framework version.");
        }

        var profile =
            await db.FrameworkScoringProfiles
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.FrameworkVersionId ==
                        assessment.FrameworkVersionId.Value,
                    cancellationToken);

        if (
            profile is null ||
            !string.Equals(
                profile.PresetKey,
                FrameworkScoringPresets.CmmcLevel2_110,
                StringComparison.Ordinal)
        )
        {
            throw Validation(
                "Special scoring state is available only for assessments using the governed CMMC Level 2 110-point scoring profile.");
        }

        if (
            node.IsAssessable ||
            !node.IsScoreBearing ||
            !node.RollupFromChildren
        )
        {
            throw Validation(
                "Special scoring state belongs to a rolled-up CMMC score-bearing requirement.");
        }

        if (string.IsNullOrWhiteSpace(node.Code))
        {
            throw Validation(
                "The CMMC requirement code is missing.");
        }

        var specialKind =
            CmmcLevel2ScoringPolicy
                .GetExpectedSpecialScoringKind(
                    node.Code);

        if (specialKind is null)
        {
            throw Validation(
                $"CMMC requirement '{node.Code}' does not use special 3/5 scoring.");
        }
    }

    private static string?
        NormalizeCmmcSpecialScoringState(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > 100)
        {
            throw Validation(
                "Special scoring state cannot exceed 100 characters.");
        }

        return normalized;
    }

    private static void
        ValidateCmmcSpecialScoringState(
            AssessmentFrameworkNode node,
            string? specialScoringState)
    {
        if (specialScoringState is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(node.Code))
        {
            throw Validation(
                "The CMMC requirement code is missing.");
        }

        try
        {
            var resolution =
                CmmcLevel2ScoringPolicy
                    .ResolveRequirement(
                        node.Code,
                        FrameworkDeterminations.NotMet,
                        CmmcLevel2ScoringPolicy
                            .FullDeductionPoints,
                        specialScoringState);

            if (!resolution.IsResolved)
            {
                throw Validation(
                    "The supplied special scoring state does not resolve the CMMC requirement score.");
            }
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw Validation(
                exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            throw Validation(
                exception.Message);
        }
    }

    private sealed record
        CmmcLevel2RuntimeScoringContext(
            bool SpecialScoringComplete,
            string SspEvaluationState);

    private static async Task<
        CmmcLevel2RuntimeScoringContext?>
        PrepareCmmcLevel2RuntimeScoringAsync(
            TenantDbContext db,
            Assessment assessment,
            FrameworkScoringProfile profile,
            CancellationToken cancellationToken)
    {
        if (!string.Equals(
                profile.PresetKey,
                FrameworkScoringPresets.CmmcLevel2_110,
                StringComparison.Ordinal))
        {
            return null;
        }

        if (
            !string.Equals(
                profile.Method,
                FrameworkScoringMethods.Additive,
                StringComparison.Ordinal) ||
            profile.InitialScore != 110m ||
            profile.MaximumScore != 110m ||
            !profile.AllowNegativeScores ||
            profile.MinimumScore.HasValue
        )
        {
            throw new InvalidOperationException(
                "The pinned CMMC Level 2 scoring profile is not the governed 110-point profile.");
        }

        var stateByAssessmentNodeId =
            await LoadCmmcExecutionStatesAsync(
                db,
                assessment.Id,
                cancellationToken);

        var specialScoringComplete =
            true;

        foreach (
            var requirementCode
            in new[]
            {
                CmmcLevel2ScoringPolicy
                    .MfaRequirementCode,

                CmmcLevel2ScoringPolicy
                    .EncryptionRequirementCode
            }
        )
        {
            var nodes =
                assessment.FrameworkNodes
                    .Where(
                        x =>
                            string.Equals(
                                x.Code,
                                requirementCode,
                                StringComparison.Ordinal))
                    .ToArray();

            if (nodes.Length != 1)
            {
                throw new InvalidOperationException(
                    $"The pinned CMMC framework must contain exactly one requirement '{requirementCode}'. Found {nodes.Length}.");
            }

            var node =
                nodes[0];

            if (
                node.IsAssessable ||
                !node.IsScoreBearing ||
                !node.RollupFromChildren
            )
            {
                throw new InvalidOperationException(
                    $"CMMC special-scoring node '{requirementCode}' has invalid requirement semantics.");
            }

            var rules =
                profile.Rules
                    .Where(
                        x =>
                            x.FrameworkNodeId ==
                            node.FrameworkNodeId)
                    .ToArray();

            if (rules.Length != 1)
            {
                throw new InvalidOperationException(
                    $"CMMC special-scoring requirement '{requirementCode}' must have exactly one scoring rule. Found {rules.Length}.");
            }

            var rule =
                rules[0];

            if (
                rule.MetDelta != 0m ||
                rule.NotMetDelta != -5m ||
                rule.NeedsEvidenceDelta != 0m ||
                rule.NotApplicableDelta != 0m
            )
            {
                throw new InvalidOperationException(
                    $"CMMC special-scoring requirement '{requirementCode}' does not retain the canonical five-point baseline rule.");
            }

            var evaluationState =
                FrameworkRules.GetEvaluationState(
                    node.Determination,
                    node.WorkflowState);

            stateByAssessmentNodeId.TryGetValue(
                node.Id,
                out var executionState);

            var specialState =
                executionState?
                    .SpecialScoringState;

            /*
             * Validate any persisted qualifier even when the
             * requirement is currently MET. This prevents stale or
             * unknown state values from silently surviving.
             */
            if (!string.IsNullOrWhiteSpace(
                    specialState))
            {
                CmmcLevel2ScoringPolicy
                    .ResolveRequirement(
                        requirementCode,
                        FrameworkDeterminations.NotMet,
                        CmmcLevel2ScoringPolicy
                            .FullDeductionPoints,
                        specialState);
            }

            if (!string.Equals(
                    evaluationState,
                    FrameworkDeterminations.NotMet,
                    StringComparison.Ordinal))
            {
                continue;
            }

            var resolution =
                CmmcLevel2ScoringPolicy
                    .ResolveRequirement(
                        requirementCode,
                        evaluationState,
                        CmmcLevel2ScoringPolicy
                            .FullDeductionPoints,
                        specialState);

            if (!resolution.IsResolved)
            {
                /*
                 * Fail closed:
                 * retain the canonical -5 baseline as a
                 * conservative interim score, but prevent
                 * assessment scoring completion.
                 */
                specialScoringComplete =
                    false;

                continue;
            }

            if (!resolution.ScoreDelta.HasValue)
            {
                throw new InvalidOperationException(
                    $"CMMC special-scoring requirement '{requirementCode}' resolved without a score delta.");
            }

            rule.NotMetDelta =
                resolution.ScoreDelta.Value;
        }

        var sspNodes =
            assessment.FrameworkNodes
                .Where(
                    x =>
                        string.Equals(
                            x.Code,
                            CmmcLevel2ScoringPolicy
                                .SspRequirementCode,
                            StringComparison.Ordinal))
                .ToArray();

        if (sspNodes.Length != 1)
        {
            throw new InvalidOperationException(
                $"The pinned CMMC framework must contain exactly one SSP requirement '{CmmcLevel2ScoringPolicy.SspRequirementCode}'. Found {sspNodes.Length}.");
        }

        var sspNode =
            sspNodes[0];

        if (
            sspNode.IsAssessable ||
            !sspNode.IsScoreBearing ||
            !sspNode.RollupFromChildren
        )
        {
            throw new InvalidOperationException(
                "The CMMC SSP completion prerequisite has invalid requirement semantics.");
        }

        var sspEvaluationState =
            FrameworkRules.GetEvaluationState(
                sspNode.Determination,
                sspNode.WorkflowState);

        return new(
            specialScoringComplete,
            sspEvaluationState);
    }

    private static async Task<
        IReadOnlyDictionary<
            Guid,
            AssessmentExecutionNodeState>>
        LoadCmmcExecutionStatesAsync(
            TenantDbContext db,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var persisted =
            await db.Set<AssessmentExecutionNodeState>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                        assessmentId)
                .ToListAsync(
                    cancellationToken);

        var byNodeId =
            persisted.ToDictionary(
                x => x.AssessmentFrameworkNodeId);

        /*
         * Overlay tracked entities so an unsaved special-state
         * mutation participates in scoring within the same
         * transaction.
         */
        foreach (
            var local
            in db.Set<AssessmentExecutionNodeState>()
                .Local
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        db.Entry(x).State !=
                            EntityState.Deleted)
        )
        {
            byNodeId[
                local.AssessmentFrameworkNodeId] =
                    local;
        }

        return byNodeId;
    }

    private static
        AssessmentExecutionSpecialScoringStateMutationResult
        SpecialScoringMutationResult(
            Assessment assessment,
            AssessmentFrameworkNode node,
            AssessmentExecutionNodeState state) =>
        new(
            assessment.Id,
            node.Id,
            state.SpecialScoringState,
            node.ScoreContribution,
            assessment.CurrentScore,
            assessment.MaximumScore,
            assessment.ScoringComplete,
            assessment.VersionNumber,
            assessment.ConcurrencyToken,
            state.ConcurrencyToken);
}