using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.AssessmentExecution;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    private const int
        MaximumImplementationStatementLength =
            100_000;

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        GetObjectiveOperationalWorkspaceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequireObjectivePermission(
            current,
            ArtyPermissions
                .AssessmentObjective
                .View);

        return await
            BuildObjectiveOperationalResultAsync(
                db,
                current,
                assessmentId,
                assessmentNodeId,
                stateOverride:
                    null,
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectivePreparationStatusesAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectivePreparationStatusesRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        IReadOnlyList<string> statuses;

        try
        {
            statuses =
                AssessmentObjectiveOperationalRules
                    .NormalizeStatusSelection(
                        request
                            .PreparationStatuses);
        }
        catch (
            ArgumentException exception)
        {
            throw ObjectiveValidation(
                exception.Message);
        }

        return await
            ApplyOperationalMutationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                request
                    .ExpectedOperationalConcurrencyToken,
                ArtyPermissions
                    .AssessmentObjective
                    .EditPreparationStatus,
                formalC3Pao:
                    false,
                AssessmentObjectiveOperationalEventTypes
                    .PreparationUpdated,
                (
                    state,
                    legacy) =>
                {
                    var current =
                        state.PreparationStatuses
                            .Select(
                                x => x.Status)
                            .ToArray();

                    if (
                        AssessmentObjectiveOperationalRules
                            .StatusSelectionsEqual(
                                current,
                                statuses))
                    {
                        return false;
                    }

                    db.Set<
                            AssessmentObjectivePreparationStatus>()
                        .RemoveRange(
                            state.PreparationStatuses);

                    state.PreparationStatuses
                        .Clear();

                    foreach (
                        var status
                        in statuses)
                    {
                        state.PreparationStatuses
                            .Add(
                                new
                                    AssessmentObjectivePreparationStatus
                                {
                                    Status =
                                        status
                                });
                    }

                    return true;
                },
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectiveTrendingAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveTrendingRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        string? trending;

        try
        {
            trending =
                AssessmentObjectiveOperationalRules
                    .NormalizeTrendingDetermination(
                        request
                            .TrendingDetermination);
        }
        catch (
            ArgumentOutOfRangeException exception)
        {
            throw ObjectiveValidation(
                exception.Message);
        }

        return await
            ApplyOperationalMutationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                request
                    .ExpectedOperationalConcurrencyToken,
                ArtyPermissions
                    .AssessmentObjective
                    .EditTrendingDetermination,
                formalC3Pao:
                    false,
                AssessmentObjectiveOperationalEventTypes
                    .TrendingUpdated,
                (
                    state,
                    legacy) =>
                {
                    if (
                        string.Equals(
                            state.TrendingDetermination,
                            trending,
                            StringComparison.Ordinal))
                    {
                        return false;
                    }

                    state.TrendingDetermination =
                        trending;

                    return true;
                },
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectiveImplementationStatementAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveImplementationStatementRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var value =
            NormalizeRichText(
                request
                    .ImplementationStatement);

        await AuthorizeObjectiveRichTextCollaborationAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            "ImplementationStatement",
            requireWrite:
                true,
            cancellationToken);

        await ValidateObjectiveRichTextCommentAnchorsAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            "ImplementationStatement",
            value?.SchemaVersion,
            value?.ContentJson,
            cancellationToken);
        return await
            ApplyOperationalMutationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                request
                    .ExpectedOperationalConcurrencyToken,
                ArtyPermissions
                    .AssessmentObjective
                    .EditImplementationStatement,
                formalC3Pao:
                    false,
                AssessmentObjectiveOperationalEventTypes
                    .ImplementationStatementUpdated,
                (
                    state,
                    legacy) =>
                {
                    if (
                        RichTextEquals(
                            state
                                .ImplementationStatementSchemaVersion,
                            state
                                .ImplementationStatementJson,
                            value) &&
                        string.IsNullOrWhiteSpace(
                            state
                                .ImplementationStatement))
                    {
                        return false;
                    }

                    state
                        .ImplementationStatementSchemaVersion =
                            value?.SchemaVersion;

                    state
                        .ImplementationStatementJson =
                            value?.ContentJson;

                    state.ImplementationStatement =
                        null;

                    return true;
                },
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectiveSummaryNotesAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveSummaryNotesRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var value =
            NormalizeRichText(
                request.SummaryNotes);

        await AuthorizeObjectiveRichTextCollaborationAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            "SummaryNotes",
            requireWrite:
                true,
            cancellationToken);

        await ValidateObjectiveRichTextCommentAnchorsAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            "SummaryNotes",
            value?.SchemaVersion,
            value?.ContentJson,
            cancellationToken);
        return await
            ApplyOperationalMutationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                request
                    .ExpectedOperationalConcurrencyToken,
                ArtyPermissions
                    .AssessmentObjective
                    .EditSummaryNotes,
                formalC3Pao:
                    false,
                AssessmentObjectiveOperationalEventTypes
                    .SummaryNotesUpdated,
                (
                    state,
                    legacy) =>
                {
                    if (
                        RichTextEquals(
                            state
                                .SummaryNotesSchemaVersion,
                            state
                                .SummaryNotesJson,
                            value))
                    {
                        return false;
                    }

                    state.SummaryNotesSchemaVersion =
                        value?.SchemaVersion;

                    state.SummaryNotesJson =
                        value?.ContentJson;

                    return true;
                },
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectiveC3PaoEvidenceStatusesAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveC3PaoEvidenceStatusesRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        IReadOnlyList<string> statuses;

        try
        {
            statuses =
                AssessmentObjectiveOperationalRules
                    .NormalizeStatusSelection(
                        request
                            .C3PaoEvidenceStatuses);
        }
        catch (
            ArgumentException exception)
        {
            throw ObjectiveValidation(
                exception.Message);
        }

        return await
            ApplyOperationalMutationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                request
                    .ExpectedOperationalConcurrencyToken,
                ArtyPermissions
                    .AssessmentObjective
                    .EditC3PaoEvidenceStatus,
                formalC3Pao:
                    true,
                AssessmentObjectiveOperationalEventTypes
                    .C3PaoEvidenceStatusUpdated,
                (
                    state,
                    legacy) =>
                {
                    var current =
                        state.C3PaoEvidenceStatuses
                            .Select(
                                x => x.Status)
                            .ToArray();

                    if (
                        AssessmentObjectiveOperationalRules
                            .StatusSelectionsEqual(
                                current,
                                statuses))
                    {
                        return false;
                    }

                    db.Set<
                            AssessmentObjectiveC3PaoEvidenceStatus>()
                        .RemoveRange(
                            state.C3PaoEvidenceStatuses);

                    state.C3PaoEvidenceStatuses
                        .Clear();

                    foreach (
                        var status
                        in statuses)
                    {
                        state.C3PaoEvidenceStatuses
                            .Add(
                                new
                                    AssessmentObjectiveC3PaoEvidenceStatus
                                {
                                    Status =
                                        status
                                });
                    }

                    return true;
                },
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectiveC3PaoAssessmentNotesAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveC3PaoAssessmentNotesRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var value =
            NormalizeRichText(
                request
                    .C3PaoAssessmentNotes);

        await AuthorizeObjectiveRichTextCollaborationAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            "C3PaoAssessmentNotes",
            requireWrite:
                true,
            cancellationToken);

        await ValidateObjectiveRichTextCommentAnchorsAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            "C3PaoAssessmentNotes",
            value?.SchemaVersion,
            value?.ContentJson,
            cancellationToken);
        return await
            ApplyOperationalMutationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                request
                    .ExpectedOperationalConcurrencyToken,
                ArtyPermissions
                    .AssessmentObjective
                    .EditC3PaoAssessmentNotes,
                formalC3Pao:
                    true,
                AssessmentObjectiveOperationalEventTypes
                    .C3PaoAssessmentNotesUpdated,
                (
                    state,
                    legacy) =>
                {
                    if (
                        RichTextEquals(
                            state
                                .C3PaoAssessmentNotesSchemaVersion,
                            state
                                .C3PaoAssessmentNotesJson,
                            value))
                    {
                        return false;
                    }

                    state
                        .C3PaoAssessmentNotesSchemaVersion =
                            value?.SchemaVersion;

                    state.C3PaoAssessmentNotesJson =
                        value?.ContentJson;

                    return true;
                },
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        UpdateObjectiveFinalDeterminationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveFinalDeterminationRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequireObjectivePermission(
            current,
            ArtyPermissions
                .AssessmentObjective
                .SetFinalDetermination);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        await RequireFormalC3PaoContextAsync(
            db,
            current,
            context.Assessment,
            cancellationToken);

        string finalDetermination;

        try
        {
            finalDetermination =
                AssessmentObjectiveFinalDeterminationRules
                    .Normalize(
                        request
                            .FinalDetermination);
        }
        catch (
            ArgumentOutOfRangeException exception)
        {
            throw ObjectiveValidation(
                exception.Message);
        }

        /*
         * Final Determination participates in the same
         * Objective operational concurrency boundary as
         * Preparation, Trending, Implementation, Summary
         * Notes and formal C3PAO state.
         *
         * This check intentionally occurs before the no-op
         * path and before canonical determination mutation.
         */
        var operationalState =
            await LoadOperationalStateAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalConcurrency(
            operationalState,
            request
                .ExpectedOperationalConcurrencyToken);

        var currentFinal =
            AssessmentObjectiveFinalDeterminationRules
                .FromPersistence(
                    context.Node
                        .Determination);

        if (
            string.Equals(
                currentFinal,
                finalDetermination,
                StringComparison.Ordinal))
        {
            return await
                BuildObjectiveOperationalResultAsync(
                    db,
                    current,
                    assessmentId,
                    assessmentNodeId,
                    operationalState,
                    cancellationToken);
        }

        var legacy =
            await LoadLegacyExecutionStateAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        var newOperationalState =
            operationalState is null;

        if (operationalState is null)
        {
            operationalState =
                CreateOperationalStateFromLegacy(
                    assessmentId,
                    assessmentNodeId,
                    legacy);
        }

        var before =
            SerializeOperationalSnapshot(
                operationalState,
                currentFinal);

        IDbContextTransaction? transaction =
            null;

        try
        {
            if (
                db.Database
                    .IsRelational())
            {
                transaction =
                    await db.Database
                        .BeginTransactionAsync(
                            cancellationToken);
            }

            var canonicalRequest =
                new
                    UpdateAssessmentExecutionDeterminationRequest(
                        request
                            .ExpectedAssessmentConcurrencyToken,
                        request
                            .ExpectedExecutionConcurrencyToken,
                        AssessmentObjectiveFinalDeterminationRules
                            .ToEvaluationState(
                                finalDetermination),
                        context.Node
                            .ResponsibilityType,
                        context.Node
                            .InheritedFromOrganizationId,
                        context.Node
                            .SharedResponsibilityNotes,
                        legacy?
                            .DeterminationRationale);

            await UpdateDeterminationAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                canonicalRequest,
                cancellationToken);

            var refreshedNode =
                await db.Set<
                        AssessmentFrameworkNode>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            x.Id ==
                                assessmentNodeId,
                        cancellationToken)
                ?? throw ObjectiveNotFound(
                    "Assessment Objective was not found after determination update.");

            /*
             * New Objective operational state is deliberately
             * added only after the canonical execution engine
             * has completed its SaveChanges operation.
             */
            if (newOperationalState)
            {
                db.Set<
                        AssessmentObjectiveOperationalState>()
                    .Add(
                        operationalState);
            }

            var now =
                DateTime.UtcNow;

            operationalState.UpdatedByUserId =
                current.UserId;

            operationalState.UpdatedAtUtc =
                now;

            operationalState.ConcurrencyToken =
                Guid.NewGuid();

            AddOperationalRevision(
                db,
                operationalState,
                current,
                AssessmentObjectiveOperationalEventTypes
                    .FinalDeterminationUpdated,
                before,
                SerializeOperationalSnapshot(
                    operationalState,
                    AssessmentObjectiveFinalDeterminationRules
                        .FromPersistence(
                            refreshedNode
                                .Determination)),
                now);

            await SaveOperationalAsync(
                db,
                cancellationToken);

            if (transaction is not null)
            {
                await transaction
                    .CommitAsync(
                        cancellationToken);
            }
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction
                    .RollbackAsync(
                        cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction
                    .DisposeAsync();
            }
        }

        return await
            BuildObjectiveOperationalResultAsync(
                db,
                current,
                assessmentId,
                assessmentNodeId,
                operationalState,
                cancellationToken);
    }
    public async Task<
        IReadOnlyList<
            AssessmentObjectiveOperationalHistoryItemResult>>
        GetObjectiveOperationalHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequireObjectivePermission(
            current,
            ArtyPermissions
                .AssessmentObjective
                .ViewHistory);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        return await db.Set<
                AssessmentObjectiveOperationalRevision>()
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId)
            .OrderByDescending(
                x => x.OccurredAtUtc)
            .ThenByDescending(
                x => x.Id)
            .Select(
                x =>
                    new
                        AssessmentObjectiveOperationalHistoryItemResult(
                            x.Id,
                            x.EventType,
                            x.BeforeJson,
                            x.AfterJson!,
                            x.ChangedByUserId,
                            x.ActorOrganizationId,
                            x.TargetOrganizationId,
                            x.AccessPath,
                            x.Designation,
                            x.AccessGrantId,
                            x.OccurredAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }

    private async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        ApplyOperationalMutationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            Guid? expectedOperationalConcurrencyToken,
            string requiredPermission,
            bool formalC3Pao,
            string eventType,
            Func<
                AssessmentObjectiveOperationalState,
                AssessmentExecutionNodeState?,
                bool> mutation,
            CancellationToken cancellationToken)
    {
        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequireObjectivePermission(
            current,
            requiredPermission);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        if (formalC3Pao)
        {
            await RequireFormalC3PaoContextAsync(
                db,
                current,
                context.Assessment,
                cancellationToken);
        }
        else if (
            !AssessmentObjectiveOperationalLifecycleRules
                .CanEditPreparation(
                    context.Assessment
                        .IsFinalized,
                    context.Assessment
                        .Status,
                    context.Assessment
                        .WorkflowState))
        {
            throw ObjectiveConflict(
                "Objective preparation is read-only in the current Assessment lifecycle state.");
        }

        var legacy =
            await LoadLegacyExecutionStateAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        var state =
            await LoadOperationalStateAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalConcurrency(
            state,
            expectedOperationalConcurrencyToken);

        var newState =
            state is null;

        if (state is null)
        {
            state =
                CreateOperationalStateFromLegacy(
                    assessmentId,
                    assessmentNodeId,
                    legacy);
        }

        var finalDetermination =
            AssessmentObjectiveFinalDeterminationRules
                .FromPersistence(
                    context.Node
                        .Determination);

        var before =
            SerializeOperationalSnapshot(
                state,
                finalDetermination);

        var changed =
            mutation(
                state,
                legacy);

        if (!changed)
        {
            return await
                BuildObjectiveOperationalResultAsync(
                    db,
                    current,
                    assessmentId,
                    assessmentNodeId,
                    newState
                        ? null
                        : state,
                    cancellationToken);
        }

        if (newState)
        {
            db.Set<
                    AssessmentObjectiveOperationalState>()
                .Add(
                    state);
        }

        var now =
            DateTime.UtcNow;

        state.UpdatedByUserId =
            current.UserId;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        PrepareOperationalChildrenForSave(
            db,
            state,
            current.UserId,
            now);

        AddOperationalRevision(
            db,
            state,
            current,
            eventType,
            before,
            SerializeOperationalSnapshot(
                state,
                finalDetermination),
            now);

                if (
            string.Equals(
                eventType,
                AssessmentObjectiveOperationalEventTypes
                    .PreparationUpdated,
                StringComparison.Ordinal) ||
            string.Equals(
                eventType,
                AssessmentObjectiveOperationalEventTypes
                    .TrendingUpdated,
                StringComparison.Ordinal))
        {
            await RecalculatePreparationProjectionAsync(
                db,
                assessmentId,
                state,
                cancellationToken);
        }
await SaveOperationalAsync(
            db,
            cancellationToken);

        return await
            BuildObjectiveOperationalResultAsync(
                db,
                current,
                assessmentId,
                assessmentNodeId,
                state,
                cancellationToken);
    }

    private async Task<
        AssessmentObjectiveOperationalWorkspaceResult>
        BuildObjectiveOperationalResultAsync(
            TenantDbContext db,
            ActiveSecurityContext current,
            Guid assessmentId,
            Guid assessmentNodeId,
            AssessmentObjectiveOperationalState?
                stateOverride,
            CancellationToken cancellationToken)
    {
        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        var legacy =
            await LoadLegacyExecutionStateAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        var persisted =
            stateOverride ??
            await LoadOperationalStateNoTrackingAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        var projection =
            persisted ??
            CreateOperationalStateFromLegacy(
                assessmentId,
                assessmentNodeId,
                legacy);

        var formal =
            await CanUseFormalC3PaoContextAsync(
                db,
                current,
                context.Assessment,
                cancellationToken);

        var canViewC3PaoNotes =
            formal &&
            (
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .EditC3PaoAssessmentNotes) ||
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .SetFinalDetermination) ||
                current.HasPermission(
                    ArtyPermissions
                        .AssessmentObjective
                        .EditC3PaoEvidenceStatus)
            );

        var preparationMutable =
            AssessmentObjectiveOperationalLifecycleRules
                .CanEditPreparation(
                    context.Assessment
                        .IsFinalized,
                    context.Assessment
                        .Status,
                    context.Assessment
                        .WorkflowState);

        var capabilities =
            new
                AssessmentObjectiveOperationalCapabilities(
                    CanView:
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .View),

                    CanEditPreparationStatus:
                        preparationMutable &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .EditPreparationStatus),

                    CanEditTrendingDetermination:
                        preparationMutable &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .EditTrendingDetermination),

                    CanEditImplementationStatement:
                        preparationMutable &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .EditImplementationStatement),

                    CanEditSummaryNotes:
                        preparationMutable &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .EditSummaryNotes),

                    CanEditC3PaoEvidenceStatus:
                        formal &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .EditC3PaoEvidenceStatus),

                    CanSetFinalDetermination:
                        formal &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .SetFinalDetermination),

                    CanEditC3PaoAssessmentNotes:
                        formal &&
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .EditC3PaoAssessmentNotes),

                    CanViewArtifacts:
                        current.HasPermission(
                            ArtyPermissions
                                .Artifact
                                .View),

                    CanViewDocuments:
                        current.HasPermission(
                            ArtyPermissions
                                .Document
                                .View),

                    CanCreateFinding:
                        current.HasPermission(
                            ArtyPermissions
                                .Finding
                                .Create),

                    CanCreatePoam:
                        current.HasPermission(
                            ArtyPermissions
                                .Poam
                                .Create),

                    CanCreateTask:
                        current.HasPermission(
                            ArtyPermissions
                                .Work
                                .Create),

                    CanViewHistory:
                        current.HasPermission(
                            ArtyPermissions
                                .AssessmentObjective
                                .ViewHistory));

        var frameworkContext =
            await LoadObjectiveFrameworkContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);
        var preparationStatuses =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    projection
                        .PreparationStatuses
                        .Select(
                            x => x.Status));

        var c3PaoEvidenceStatuses =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    projection
                        .C3PaoEvidenceStatuses
                        .Select(
                            x => x.Status));

        return new
            AssessmentObjectiveOperationalWorkspaceResult(
                assessmentId,
                assessmentNodeId,
                frameworkContext.ObjectiveCode,
                frameworkContext.ObjectiveStatement,
                frameworkContext.ControlCode,
                frameworkContext.ControlStatement,
                frameworkContext.FrameworkSource,
                preparationStatuses,
                AssessmentObjectiveOperationalRules
                    .NormalizeTrendingDetermination(
                        projection
                            .TrendingDetermination),
                ToImplementationRichTextContract(
                    projection),
                ToRichTextContract(
                    projection
                        .SummaryNotesSchemaVersion,
                    projection
                        .SummaryNotesJson),
                c3PaoEvidenceStatuses,
                AssessmentObjectiveFinalDeterminationRules
                    .FromPersistence(
                        context.Node
                            .Determination),
                canViewC3PaoNotes
                    ? ToRichTextContract(
                        projection
                            .C3PaoAssessmentNotesSchemaVersion,
                        projection
                            .C3PaoAssessmentNotesJson)
                    : null,
                projection
                    .UpdatedByUserId,
                projection
                    .UpdatedAtUtc,
                persisted?
                    .ConcurrencyToken,
                context.Assessment
                    .ConcurrencyToken,
                legacy?
                    .ConcurrencyToken,
                capabilities);
    }

    private static async Task<
        ObjectiveOperationalContext>
        LoadObjectiveContextAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken)
    {
        var assessment =
            await db.Assessments
                .AsNoTracking()
                .Include(
                    x =>
                        x.FrameworkNodes)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ?? throw ObjectiveNotFound(
                "Assessment was not found.");

        var node =
            assessment.FrameworkNodes
                .SingleOrDefault(
                    x =>
                        x.Id ==
                            assessmentNodeId)
            ?? throw ObjectiveNotFound(
                "Assessment Objective was not found.");

        return new(
            assessment,
            node);
    }

    private static async Task<
        AssessmentExecutionNodeState?>
        LoadLegacyExecutionStateAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken) =>
        await db.Set<
                AssessmentExecutionNodeState>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId,
                cancellationToken);

    private static async Task<
        AssessmentObjectiveOperationalState?>
        LoadOperationalStateAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken) =>
        await db.Set<
                AssessmentObjectiveOperationalState>()
            .Include(
                x =>
                    x.PreparationStatuses)
            .Include(
                x =>
                    x.C3PaoEvidenceStatuses)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId,
                cancellationToken);

    private static async Task<
        AssessmentObjectiveOperationalState?>
        LoadOperationalStateNoTrackingAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken) =>
        await db.Set<
                AssessmentObjectiveOperationalState>()
            .AsNoTracking()
            .Include(
                x =>
                    x.PreparationStatuses)
            .Include(
                x =>
                    x.C3PaoEvidenceStatuses)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId,
                cancellationToken);

    private static
        AssessmentObjectiveOperationalState
        CreateOperationalStateFromLegacy(
            Guid assessmentId,
            Guid assessmentNodeId,
            AssessmentExecutionNodeState?
                legacy)
    {
return new
            AssessmentObjectiveOperationalState
            {
                AssessmentId =
                    assessmentId,

                AssessmentFrameworkNodeId =
                    assessmentNodeId,

                TrendingDetermination =
                    NormalizeLegacyTrending(
                        legacy?
                            .TrendingDetermination),

                ImplementationStatement =
                    NormalizeImplementationStatement(
                        legacy?
                            .ImplementationStatement),

                ImplementationStatementSchemaVersion = null,

                ImplementationStatementJson = null,
                SummaryNotesSchemaVersion = null,

                SummaryNotesJson = null,

                C3PaoAssessmentNotesSchemaVersion = null,

                C3PaoAssessmentNotesJson = null,

                UpdatedByUserId =
                    legacy?
                        .UpdatedByUserId,

                UpdatedAtUtc =
                    legacy?
                        .UpdatedAtUtc,

                ConcurrencyToken =
                    Guid.NewGuid()
            };
    }

    private static string?
        NormalizeLegacyTrending(
            string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value) ||
            string.Equals(
                value,
                "NeedsEvidence",
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (
            string.Equals(
                value,
                "TrendingMet",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                value,
                "Met",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                AssessmentObjectiveOperationalTrendingValues
                    .Met;
        }

        if (
            string.Equals(
                value,
                "TrendingNotMet",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                value,
                "NotMet",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                AssessmentObjectiveOperationalTrendingValues
                    .NotMet;
        }

        if (
            string.Equals(
                value,
                "NotApplicable",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                AssessmentObjectiveOperationalTrendingValues
                    .NotApplicable;
        }

        /*
         * Unknown legacy values are intentionally not
         * invented into the new semantic model.
         * Historical audit remains authoritative.
         */
        return null;
    }

    private static
        AssessmentObjectiveRichTextValue?
        NormalizeRichText(
            AssessmentObjectiveRichTextDocument?
                value)
    {
        if (value is null)
        {
            return null;
        }

        try
        {
            return
                AssessmentObjectiveRichTextRules
                    .Normalize(
                        value.SchemaVersion,
                        value.ContentJson);
        }
        catch (
            ArgumentException exception)
        {
            throw ObjectiveValidation(
                exception.Message);
        }
    }

    private static
        AssessmentObjectiveRichTextDocument?
        ToImplementationRichTextContract(
            AssessmentObjectiveOperationalState
                state)
    {
        if (
            state
                .ImplementationStatementSchemaVersion
                .HasValue ||
            !string.IsNullOrWhiteSpace(
                state
                    .ImplementationStatementJson))
        {
            return ToRichTextContract(
                state
                    .ImplementationStatementSchemaVersion,
                state
                    .ImplementationStatementJson);
        }

        var legacy =
            AssessmentObjectiveRichTextRules
                .FromPlainText(
                    state
                        .ImplementationStatement);

        return legacy is null
            ? null
            : new
                AssessmentObjectiveRichTextDocument(
                    legacy.SchemaVersion,
                    legacy.ContentJson);
    }
    private static
        AssessmentObjectiveRichTextDocument?
        ToRichTextContract(
            int? schemaVersion,
            string? contentJson)
    {
        if (
            !schemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(
                contentJson))
        {
            return null;
        }

        /*
         * Validate persisted data again before it is
         * emitted to a renderer. Fail closed on corrupt
         * or unsafe stored content.
         */
        var normalized =
            AssessmentObjectiveRichTextRules
                .Normalize(
                    schemaVersion.Value,
                    contentJson)
            ?? throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status500InternalServerError,
                    "Persisted Objective rich-text content is invalid.");

        return new(
            normalized.SchemaVersion,
            normalized.ContentJson);
    }

    private static bool RichTextEquals(
        int? schemaVersion,
        string? contentJson,
        AssessmentObjectiveRichTextValue?
            value)
    {
        if (value is null)
        {
            return
                !schemaVersion.HasValue &&
                string.IsNullOrWhiteSpace(
                    contentJson);
        }

        return
            schemaVersion ==
                value.SchemaVersion &&
            string.Equals(
                contentJson,
                value.ContentJson,
                StringComparison.Ordinal);
    }

    private static string?
        NormalizeImplementationStatement(
            string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var normalized =
            value.Replace(
                "`r`n",
                "`n",
                StringComparison.Ordinal)
            .Replace(
                "`r",
                "`n",
                StringComparison.Ordinal);

        if (
            normalized.Length >
                MaximumImplementationStatementLength)
        {
            throw ObjectiveValidation(
                $"Implementation Statement cannot exceed {MaximumImplementationStatementLength} characters.");
        }

        return normalized;
    }

    private static void
        RequireOperationalConcurrency(
            AssessmentObjectiveOperationalState?
                state,
            Guid? expectedToken)
    {
        if (state is null)
        {
            if (
                expectedToken.HasValue)
            {
                throw ObjectiveConflict(
                    "Objective operational state does not yet exist. Reload before retrying.");
            }

            return;
        }

        if (
            !expectedToken.HasValue ||
            expectedToken.Value ==
                Guid.Empty ||
            expectedToken.Value !=
                state.ConcurrencyToken)
        {
            throw ObjectiveConflict(
                "Objective operational state changed since it was loaded. Reload before retrying.");
        }
    }

    private static void
        RequireOperationalObjectiveNode(
            AssessmentFrameworkNode node)
    {
        if (!node.IsAssessable)
        {
            throw ObjectiveValidation(
                "Objective operational actions require an assessable Assessment node.");
        }
    }

    private static void
        RequireObjectivePermission(
            ActiveSecurityContext current,
            string permission)
    {
        if (
            !current.HasPermission(
                permission))
        {
            throw ObjectiveForbidden(
                $"Permission '{permission}' is required.");
        }
    }

    private static async Task
        RequireFormalC3PaoContextAsync(
            TenantDbContext db,
            ActiveSecurityContext current,
            Assessment assessment,
            CancellationToken cancellationToken)
    {
        if (
            !await CanUseFormalC3PaoContextAsync(
                db,
                current,
                assessment,
                cancellationToken))
        {
            throw ObjectiveForbidden(
                "Formal C3PAO Objective evaluation requires an Official Assessment, the configured C3PAO or an assessment-scoped external Assessor grant, an active assessor assignment, and an eligible Assessment lifecycle.");
        }
    }

    private static async Task<bool>
        CanUseFormalC3PaoContextAsync(
            TenantDbContext db,
            ActiveSecurityContext current,
            Assessment assessment,
            CancellationToken cancellationToken)
    {
        if (
            !AssessmentObjectiveOperationalLifecycleRules
                .CanPerformFormalC3PaoEvaluation(
                    assessment.IsFinalized,
                    assessment.Status,
                    assessment.WorkflowState,
                    assessment.AssessmentType,
                    assessment
                        .C3PaoOrganizationId
                        .HasValue))
        {
            return false;
        }

        var assigned =
            await db.Set<
                    AssessmentAssessorAssignment>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.AssessorUserId ==
                            current.UserId &&
                        x.IsActive,
                    cancellationToken);

        if (!assigned)
        {
            return false;
        }

        if (
            !assessment
                .C3PaoOrganizationId
                .HasValue)
        {
            return false;
        }

        var c3PaoOrganizationId =
            assessment
                .C3PaoOrganizationId
                .Value;

        if (
            current.AccessPath ==
                AccessPath.ProviderDelegated)
        {
            return
                current.ActorOrganizationId
                    .HasValue &&
                current.ActorOrganizationId.Value == c3PaoOrganizationId;
        }

        if (
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            return
                current.AccessGrantId
                    .HasValue &&
                current.AssessmentId
                    .HasValue &&
                current.AssessmentId
                    .Value ==
                    assessment.Id &&
                current.Designation ==
                    AccessDesignation
                        .Assessor;
        }

        /*
         * Direct membership in the assessed Organization
         * is never sufficient for formal C3PAO authority.
         */
        return false;
    }

    private static void
        PrepareOperationalChildrenForSave(
            TenantDbContext db,
            AssessmentObjectiveOperationalState
                state,
            Guid userId,
            DateTime now)
    {
        foreach (
            var status
            in state.PreparationStatuses)
        {
            PrepareOperationalChildForSave(
                db,
                state,
                status,
                userId,
                now);
        }

        foreach (
            var status
            in state.C3PaoEvidenceStatuses)
        {
            PrepareOperationalChildForSave(
                db,
                state,
                status,
                userId,
                now);
        }
    }

    private static void
        PrepareOperationalChildForSave(
            TenantDbContext db,
            AssessmentObjectiveOperationalState
                state,
            AssessmentObjectivePreparationStatus
                status,
            Guid userId,
            DateTime now)
    {
        status.ObjectiveOperationalStateId =
            state.Id;

        var entry =
            db.Entry(
                status);

        if (
            entry.State ==
                EntityState.Detached ||
            (
                entry.State ==
                    EntityState.Modified &&
                status.CreatedByUserId ==
                    Guid.Empty
            ))
        {
            entry.State =
                EntityState.Added;
        }

        if (
            entry.State ==
                EntityState.Added)
        {
            status.CreatedByUserId =
                userId;

            status.CreatedAtUtc =
                now;
        }
    }

    private static void
        PrepareOperationalChildForSave(
            TenantDbContext db,
            AssessmentObjectiveOperationalState
                state,
            AssessmentObjectiveC3PaoEvidenceStatus
                status,
            Guid userId,
            DateTime now)
    {
        status.ObjectiveOperationalStateId =
            state.Id;

        var entry =
            db.Entry(
                status);

        if (
            entry.State ==
                EntityState.Detached ||
            (
                entry.State ==
                    EntityState.Modified &&
                status.CreatedByUserId ==
                    Guid.Empty
            ))
        {
            entry.State =
                EntityState.Added;
        }

        if (
            entry.State ==
                EntityState.Added)
        {
            status.CreatedByUserId =
                userId;

            status.CreatedAtUtc =
                now;
        }
    }

    private static void AddOperationalRevision(
        TenantDbContext db,
        AssessmentObjectiveOperationalState
            state,
        ActiveSecurityContext current,
        string eventType,
        string? beforeJson,
        string afterJson,
        DateTime now)
    {
        var revision =
            new AssessmentObjectiveOperationalRevision
            {
                ObjectiveOperationalStateId =
                    state.Id,

                AssessmentId =
                    state.AssessmentId,

                AssessmentFrameworkNodeId =
                    state
                        .AssessmentFrameworkNodeId,

                EventType =
                    eventType,

                BeforeJson =
                    beforeJson,

                AfterJson =
                    afterJson,

                ChangedByUserId =
                    current.UserId,

                TargetOrganizationId =
                    current.TargetOrganizationId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                AccessPath =
                    current.AccessPath
                        .ToString(),

                Designation =
                    current.Designation?
                        .ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                OccurredAtUtc =
                    now,

                ObjectiveOperationalState =
                    state
            };

        state.Revisions.Add(
            revision);

        db.Set<
                AssessmentObjectiveOperationalRevision>()
            .Add(
                revision);
    }

    private static string
        SerializeOperationalSnapshot(
            AssessmentObjectiveOperationalState
                state,
            string finalDetermination) =>
        JsonSerializer.Serialize(
            new
            {
                state.AssessmentId,
                state.AssessmentFrameworkNodeId,

                PreparationStatuses =
                    state
                        .PreparationStatuses
                        .Select(
                            x => x.Status)
                        .OrderBy(
                            x => x)
                        .ToArray(),

                state.TrendingDetermination,
                state
                    .ImplementationStatement,
                state
                    .ImplementationStatementSchemaVersion,
                state
                    .ImplementationStatementJson,
                state.SummaryNotesSchemaVersion,
                state.SummaryNotesJson,

                C3PaoEvidenceStatuses =
                    state
                        .C3PaoEvidenceStatuses
                        .Select(
                            x => x.Status)
                        .OrderBy(
                            x => x)
                        .ToArray(),

                FinalDetermination =
                    finalDetermination,

                state
                    .C3PaoAssessmentNotesSchemaVersion,

                state
                    .C3PaoAssessmentNotesJson,

                state.UpdatedByUserId,
                state.UpdatedAtUtc
            });

    private static async Task
        SaveOperationalAsync(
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
                    "Objective operational state changed concurrently.",
                    exception);
        }
        catch (
            DbUpdateException exception)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status409Conflict,
                    "Objective operational persistence constraint failed.",
                    exception);
        }
    }

    private static
        AssessmentExecutionTenantException
        ObjectiveNotFound(
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private static
        AssessmentExecutionTenantException
        ObjectiveForbidden(
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            message);

    private static
        AssessmentExecutionTenantException
        ObjectiveConflict(
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            message);

    private static
        AssessmentExecutionTenantException
        ObjectiveValidation(
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);

    private sealed record
        ObjectiveOperationalContext(
            Assessment Assessment,
            AssessmentFrameworkNode Node);
}
