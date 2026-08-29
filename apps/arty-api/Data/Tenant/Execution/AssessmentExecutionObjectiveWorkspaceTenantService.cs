using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.AssessmentExecution;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    public async Task<
        AssessmentObjectiveWorkspaceResult>
        GetObjectiveWorkspaceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        _ =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        var workspace =
            await GetWorkspaceAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        var objective =
            workspace.Nodes
                .SingleOrDefault(
                    x =>
                        x.AssessmentFrameworkNodeId ==
                            assessmentNodeId)
            ?? throw NotFound(
                "Assessment Objective was not found.");

        RequireObjectiveNode(
            objective.IsAssessable);

        var parent =
            objective.ParentAssessmentNodeId
                .HasValue
                ? workspace.Nodes
                    .SingleOrDefault(
                        x =>
                            x.AssessmentFrameworkNodeId ==
                            objective
                                .ParentAssessmentNodeId
                                .Value)
                : null;

        var state =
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

        var objectiveDefinition =
            await db.Set<FrameworkNode>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            objective.FrameworkNodeId)
                .Select(
                    x =>
                        new
                        {
                            x.Description,
                            x.Guidance
                        })
                .SingleOrDefaultAsync(
                    cancellationToken);

        string? controlDescription = null;

        if (parent is not null)
        {
            controlDescription =
                await db.Set<FrameworkNode>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Id ==
                                parent.FrameworkNodeId)
                    .Select(
                        x => x.Description)
                    .SingleOrDefaultAsync(
                        cancellationToken);
        }

        string frameworkVersion =
            workspace.Revision;

        if (
            workspace.FrameworkVersionId
                .HasValue)
        {
            var versionLabel =
                await db.Set<FrameworkVersion>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.Id ==
                                workspace
                                    .FrameworkVersionId
                                    .Value)
                    .Select(
                        x => x.VersionLabel)
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (
                !string.IsNullOrWhiteSpace(
                    versionLabel))
            {
                frameworkVersion =
                    versionLabel.Trim();
            }
        }

        return new
            AssessmentObjectiveWorkspaceResult(
                workspace.AssessmentId,
                objective
                    .AssessmentFrameworkNodeId,
                objective.FrameworkNodeId,
                objective.LogicalNodeId,
                objective.ParentAssessmentNodeId,
                objective.Code,
                objective.Title,
                NormalizeFrameworkText(
                    objectiveDefinition?
                        .Description),
                parent?.Code,
                parent?.Title,
                NormalizeFrameworkText(
                    controlDescription),
                NormalizeFrameworkText(
                    objectiveDefinition?
                        .Guidance),
                workspace.FrameworkVersionId,
                workspace.Framework,
                workspace.Level,
                frameworkVersion,
                ParseAssessmentMethods(
                    state?
                        .AssessmentMethodsJson),
                objective.WorkflowState,
                objective.EvaluationState,
                state?.TrendingDetermination,
                objective.Determination,
                state?.AssignedAssessorUserId,
                state?.DueDateUtc,
                state?.ImplementationStatement,
                state?.OrganizationFacingNotes,
                state?.UpdatedByUserId,
                state?.UpdatedAtUtc,
                objective.FindingCount,
                objective.WorkItemCount,
                objective.EvidenceRequirementCount,
                objective.CollectedEvidenceCount,
                workspace.VersionNumber,
                workspace.AssessmentConcurrencyToken,
                state?.ConcurrencyToken);
    }

    public async Task<
        AssessmentObjectiveWorkspaceResult>
        UpdateObjectiveWorkspaceAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveWorkspaceRequest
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

        if (
            !AssessmentObjectiveWorkspaceRules
                .TryNormalizeAssessmentMethods(
                    request.AssessmentMethods,
                    out var methods,
                    out var methodError))
        {
            throw Validation(
                methodError ??
                "Assessment methods are invalid.");
        }

        string? trending;

        try
        {
            trending =
                AssessmentObjectiveWorkspaceRules
                    .NormalizeTrendingDetermination(
                        request
                            .TrendingDetermination);
        }
        catch (
            ArgumentOutOfRangeException exception)
        {
            throw Validation(
                exception.Message);
        }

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

        RequireObjectiveNode(
            node.IsAssessable);

        if (
            request.AssignedAssessorUserId
                .HasValue)
        {
            var validAssessor =
                await db.Set<
                        AssessmentAssessorAssignment>()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            x.AssessorUserId ==
                                request
                                    .AssignedAssessorUserId
                                    .Value &&
                            x.IsActive,
                        cancellationToken);

            if (!validAssessor)
            {
                throw Validation(
                    "The assigned Objective assessor must be an active assessor on this Assessment.");
            }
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

        var implementationStatement =
            Normalize(
                request.ImplementationStatement,
                16000);

        var organizationFacingNotes =
            Normalize(
                request.OrganizationFacingNotes,
                16000);

        var dueDate =
            NormalizeObjectiveDueDate(
                request.DueDateUtc);

        var existingMethods =
            ParseAssessmentMethods(
                state?
                    .AssessmentMethodsJson);

        var changed =
            state is null
                ? methods.Count > 0 ||
                    trending is not null ||
                    request.AssignedAssessorUserId
                        .HasValue ||
                    dueDate.HasValue ||
                    implementationStatement is not null ||
                    organizationFacingNotes is not null
                : !ObjectiveMethodsEqual(
                        existingMethods,
                        methods) ||
                    !string.Equals(
                        state.TrendingDetermination,
                        trending,
                        StringComparison.Ordinal) ||
                    state.AssignedAssessorUserId !=
                        request
                            .AssignedAssessorUserId ||
                    state.DueDateUtc !=
                        dueDate ||
                    !string.Equals(
                        state.ImplementationStatement,
                        implementationStatement,
                        StringComparison.Ordinal) ||
                    !string.Equals(
                        state.OrganizationFacingNotes,
                        organizationFacingNotes,
                        StringComparison.Ordinal);

        if (!changed)
        {
            return await GetObjectiveWorkspaceAsync(
                db,
                organizationId,
                assessmentId,
                assessmentNodeId,
                cancellationToken);
        }

        var beforeJson =
            SerializeObjectiveWorkspaceAudit(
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

        state.AssessmentMethodsJson =
            methods.Count == 0
                ? null
                : JsonSerializer.Serialize(
                    methods);

        state.TrendingDetermination =
            trending;

        state.AssignedAssessorUserId =
            request.AssignedAssessorUserId;

        state.DueDateUtc =
            dueDate;

        state.ImplementationStatement =
            implementationStatement;

        state.OrganizationFacingNotes =
            organizationFacingNotes;

        state.UpdatedByUserId =
            current.UserId;

        state.UpdatedAtUtc =
            now;

        state.ConcurrencyToken =
            Guid.NewGuid();

        /*
         * Trending status does not bypass the existing
         * workflow/final-determination engine.
         */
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
            AssessmentObjectiveWorkspaceActions
                .WorkspaceUpdated,
            beforeJson,
            SerializeObjectiveWorkspaceAudit(
                node,
                state),
            now);

        AddAssessmentRevision(
            db,
            assessment,
            current,
            "ObjectiveWorkspaceUpdated",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.NodeKey,
                node.WorkflowState,
                state.TrendingDetermination,
                state.AssignedAssessorUserId,
                state.DueDateUtc,
                AssessmentMethods =
                    methods,
                HasImplementationStatement =
                    state.ImplementationStatement
                        is not null,
                HasOrganizationFacingNotes =
                    state.OrganizationFacingNotes
                        is not null
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return await GetObjectiveWorkspaceAsync(
            db,
            organizationId,
            assessmentId,
            assessmentNodeId,
            cancellationToken);
    }

    public async Task<
        AssessmentObjectiveAssessorNotesResult>
        GetObjectiveAssessorNotesAsync(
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

        await RequireActiveAssessorAsync(
            db,
            assessmentId,
            current.UserId,
            cancellationToken);

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ?? throw NotFound(
                "Assessment was not found.");

        var node =
            await db.AssessmentFrameworkNodes
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentNodeId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
            ?? throw NotFound(
                "Assessment Objective was not found.");

        RequireObjectiveNode(
            node.IsAssessable);

        var state =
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

        return new
            AssessmentObjectiveAssessorNotesResult(
                assessment.Id,
                node.Id,
                state?.AssessorNotes,
                state?.UpdatedByUserId,
                state?.UpdatedAtUtc,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,
                state?.ConcurrencyToken);
    }

    public async Task<
        AssessmentObjectiveAssessorNotesResult>
        UpdateObjectiveAssessorNotesAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveAssessorNotesRequest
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

        await RequireActiveAssessorAsync(
            db,
            assessmentId,
            current.UserId,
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

        RequireObjectiveNode(
            node.IsAssessable);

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

        var notes =
            Normalize(
                request.AssessorNotes,
                16000);

        if (
            string.Equals(
                state?.AssessorNotes,
                notes,
                StringComparison.Ordinal))
        {
            return new
                AssessmentObjectiveAssessorNotesResult(
                    assessment.Id,
                    node.Id,
                    state?.AssessorNotes,
                    state?.UpdatedByUserId,
                    state?.UpdatedAtUtc,
                    assessment.VersionNumber,
                    assessment.ConcurrencyToken,
                    state?.ConcurrencyToken);
        }

        var beforeJson =
            SerializePrivateNoteAudit(
                state?.AssessorNotes,
                state?.UpdatedByUserId,
                state?.UpdatedAtUtc,
                state?.ConcurrencyToken);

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

        state.AssessorNotes =
            notes;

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

        db.Set<
                AssessmentExecutionAssessorNoteHistory>()
            .Add(
                new
                    AssessmentExecutionAssessorNoteHistory
                {
                    AssessmentId =
                        assessment.Id,

                    AssessmentFrameworkNodeId =
                        node.Id,

                    Notes =
                        notes,

                    ActorUserId =
                        current.UserId,

                    CreatedAtUtc =
                        now
                });

        AdvanceAssessment(
            assessment,
            current.UserId,
            now);

        /*
         * Shared history records that Assessor Notes changed,
         * but never serializes private note content.
         */
        AddHistory(
            db,
            assessment,
            node,
            state,
            current,
            organizationId,
            AssessmentObjectiveWorkspaceActions
                .AssessorNotesUpdated,
            beforeJson,
            SerializePrivateNoteAudit(
                state.AssessorNotes,
                state.UpdatedByUserId,
                state.UpdatedAtUtc,
                state.ConcurrencyToken),
            now);

        AddAssessmentRevision(
            db,
            assessment,
            current,
            "ObjectiveAssessorNotesUpdated",
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                HasAssessorNotes =
                    state.AssessorNotes
                        is not null
            },
            now);

        await SaveAsync(
            db,
            cancellationToken);

        return new
            AssessmentObjectiveAssessorNotesResult(
                assessment.Id,
                node.Id,
                state.AssessorNotes,
                state.UpdatedByUserId,
                state.UpdatedAtUtc,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,
                state.ConcurrencyToken);
    }

    public async Task<
        IReadOnlyList<
            AssessmentObjectivePrivateNoteRevisionResult>>
        GetObjectiveAssessorNoteHistoryAsync(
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

        await RequireActiveAssessorAsync(
            db,
            assessmentId,
            current.UserId,
            cancellationToken);

        var exists =
            await db.AssessmentFrameworkNodes
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentNodeId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsAssessable,
                    cancellationToken);

        if (!exists)
        {
            throw NotFound(
                "Assessment Objective was not found.");
        }

        return await db.Set<
                AssessmentExecutionAssessorNoteHistory>()
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId)
            .OrderByDescending(
                x => x.CreatedAtUtc)
            .ThenByDescending(
                x => x.Id)
            .Select(
                x =>
                    new
                        AssessmentObjectivePrivateNoteRevisionResult(
                            x.Id,
                            x.Notes,
                            x.ActorUserId,
                            x.CreatedAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<
        AssessmentObjectiveProviderInternalNotesResult>
        GetObjectiveProviderInternalNotesAsync(
            TenantDbContext targetDb,
            TenantDbContext providerDb,
            Guid organizationId,
            Guid providerOrganizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        _ =
            await RequireProviderPrivateContextAsync(
                organizationId,
                providerOrganizationId,
                assessmentId,
                cancellationToken);

        var assessment =
            await targetDb.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ?? throw NotFound(
                "Assessment was not found.");

        var objectiveExists =
            await targetDb
                .AssessmentFrameworkNodes
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentNodeId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsAssessable,
                    cancellationToken);

        if (!objectiveExists)
        {
            throw NotFound(
                "Assessment Objective was not found.");
        }

        var note =
            await providerDb.Set<
                    AssessmentExecutionProviderInternalNote>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.AssessmentFrameworkNodeId ==
                            assessmentNodeId &&
                        x.ProviderOrganizationId ==
                            providerOrganizationId,
                    cancellationToken);

        return new
            AssessmentObjectiveProviderInternalNotesResult(
                organizationId,
                assessment.Id,
                assessmentNodeId,
                providerOrganizationId,
                note?.Notes,
                note?.UpdatedByUserId,
                note?.UpdatedAtUtc,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,
                note?.ConcurrencyToken);
    }

    public async Task<
        AssessmentObjectiveProviderInternalNotesResult>
        UpdateObjectiveProviderInternalNotesAsync(
            TenantDbContext targetDb,
            TenantDbContext providerDb,
            Guid organizationId,
            Guid providerOrganizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            UpdateAssessmentObjectiveProviderInternalNotesRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var current =
            await RequireProviderPrivateContextAsync(
                organizationId,
                providerOrganizationId,
                assessmentId,
                cancellationToken);

        var assessment =
            await targetDb.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ?? throw NotFound(
                "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "The Assessment is finalized. Provider Internal Notes cannot be changed.");
        }

        if (
            request
                .ExpectedAssessmentConcurrencyToken ==
                    Guid.Empty ||
            assessment.ConcurrencyToken !=
                request
                    .ExpectedAssessmentConcurrencyToken)
        {
            throw Conflict(
                "The Assessment changed since it was loaded. Reload before retrying.");
        }

        var objectiveExists =
            await targetDb
                .AssessmentFrameworkNodes
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentNodeId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsAssessable,
                    cancellationToken);

        if (!objectiveExists)
        {
            throw NotFound(
                "Assessment Objective was not found.");
        }

        var note =
            await providerDb.Set<
                    AssessmentExecutionProviderInternalNote>()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.AssessmentFrameworkNodeId ==
                            assessmentNodeId &&
                        x.ProviderOrganizationId ==
                            providerOrganizationId,
                    cancellationToken);

        RequireProviderNoteConcurrency(
            note,
            request
                .ExpectedProviderNoteConcurrencyToken);

        var notes =
            Normalize(
                request.Notes,
                16000);

        if (
            string.Equals(
                note?.Notes,
                notes,
                StringComparison.Ordinal))
        {
            return new
                AssessmentObjectiveProviderInternalNotesResult(
                    organizationId,
                    assessment.Id,
                    assessmentNodeId,
                    providerOrganizationId,
                    note?.Notes,
                    note?.UpdatedByUserId,
                    note?.UpdatedAtUtc,
                    assessment.VersionNumber,
                    assessment.ConcurrencyToken,
                    note?.ConcurrencyToken);
        }

        var now =
            DateTime.UtcNow;

        if (note is null)
        {
            note =
                new
                    AssessmentExecutionProviderInternalNote
                {
                    TargetOrganizationId =
                        organizationId,

                    AssessmentId =
                        assessmentId,

                    AssessmentFrameworkNodeId =
                        assessmentNodeId,

                    ProviderOrganizationId =
                        providerOrganizationId,

                    CreatedAtUtc =
                        now
                };

            providerDb.Set<
                    AssessmentExecutionProviderInternalNote>()
                .Add(note);
        }

        note.Notes =
            notes;

        note.UpdatedByUserId =
            current.UserId;

        note.UpdatedAtUtc =
            now;

        note.ConcurrencyToken =
            Guid.NewGuid();

        providerDb.Set<
                AssessmentExecutionProviderInternalNoteHistory>()
            .Add(
                new
                    AssessmentExecutionProviderInternalNoteHistory
                {
                    TargetOrganizationId =
                        organizationId,

                    AssessmentId =
                        assessmentId,

                    AssessmentFrameworkNodeId =
                        assessmentNodeId,

                    ProviderOrganizationId =
                        providerOrganizationId,

                    Notes =
                        notes,

                    ActorUserId =
                        current.UserId,

                    CreatedAtUtc =
                        now
                });

        /*
         * Provider-private mutations never touch the target
         * Organization's Assessment history or revision counter.
         */
        await SaveAsync(
            providerDb,
            cancellationToken);

        return new
            AssessmentObjectiveProviderInternalNotesResult(
                organizationId,
                assessment.Id,
                assessmentNodeId,
                providerOrganizationId,
                note.Notes,
                note.UpdatedByUserId,
                note.UpdatedAtUtc,
                assessment.VersionNumber,
                assessment.ConcurrencyToken,
                note.ConcurrencyToken);
    }

    public async Task<
        IReadOnlyList<
            AssessmentObjectivePrivateNoteRevisionResult>>
        GetObjectiveProviderInternalNoteHistoryAsync(
            TenantDbContext targetDb,
            TenantDbContext providerDb,
            Guid organizationId,
            Guid providerOrganizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        _ =
            await RequireProviderPrivateContextAsync(
                organizationId,
                providerOrganizationId,
                assessmentId,
                cancellationToken);

        var objectiveExists =
            await targetDb
                .AssessmentFrameworkNodes
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            assessmentNodeId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsAssessable,
                    cancellationToken);

        if (!objectiveExists)
        {
            throw NotFound(
                "Assessment Objective was not found.");
        }

        return await providerDb.Set<
                AssessmentExecutionProviderInternalNoteHistory>()
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        organizationId &&
                    x.AssessmentId ==
                        assessmentId &&
                    x.AssessmentFrameworkNodeId ==
                        assessmentNodeId &&
                    x.ProviderOrganizationId ==
                        providerOrganizationId)
            .OrderByDescending(
                x => x.CreatedAtUtc)
            .ThenByDescending(
                x => x.Id)
            .Select(
                x =>
                    new
                        AssessmentObjectivePrivateNoteRevisionResult(
                            x.Id,
                            x.Notes,
                            x.ActorUserId,
                            x.CreatedAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }

    private async Task<ActiveSecurityContext>
        RequireObjectiveContextAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status403Forbidden,
                    "The active security context is scoped to a different Assessment.");
        }

        return current;
    }

    private async Task<ActiveSecurityContext>
        RequireProviderPrivateContextAsync(
            Guid organizationId,
            Guid providerOrganizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        if (
            current.ActorOrganizationId !=
                providerOrganizationId ||
            !AssessmentObjectiveWorkspaceRules
                .CanAccessProviderInternalNotes(
                    current.AccessPath,
                    current.ActorOrganizationId,
                    organizationId))
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status403Forbidden,
                    "Provider Internal Notes require the active Provider-delegated context.");
        }

        return current;
    }

    private static async Task
        RequireActiveAssessorAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid userId,
            CancellationToken cancellationToken)
    {
        var assigned =
            await db.Set<
                    AssessmentAssessorAssignment>()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.AssessorUserId ==
                            userId &&
                        x.IsActive,
                    cancellationToken);

        if (!assigned)
        {
            throw new
                AssessmentExecutionTenantException(
                    StatusCodes
                        .Status403Forbidden,
                    "Assessor Notes require an active assessor assignment on this Assessment.");
        }
    }

    private static void RequireObjectiveNode(
        bool isAssessable)
    {
        if (!isAssessable)
        {
            throw Validation(
                "Objective workspace operations require an assessable Assessment node.");
        }
    }

    private static DateTime?
        NormalizeObjectiveDueDate(
            DateTime? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc =>
                value.Value,

            DateTimeKind.Local =>
                value.Value
                    .ToUniversalTime(),

            _ =>
                DateTime.SpecifyKind(
                    value.Value,
                    DateTimeKind.Utc)
        };
    }

    private static string?
        NormalizeFrameworkText(
            string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();

    private static bool ObjectiveMethodsEqual(
        IReadOnlyList<string> left,
        IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (
            var index = 0;
            index < left.Count;
            index++)
        {
            if (
                !string.Equals(
                    left[index],
                    right[index],
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static void
        RequireProviderNoteConcurrency(
            AssessmentExecutionProviderInternalNote?
                note,
            Guid? expectedToken)
    {
        if (note is null)
        {
            if (expectedToken.HasValue)
            {
                throw Conflict(
                    "Provider Internal Notes do not yet exist. Reload before retrying.");
            }

            return;
        }

        if (
            !expectedToken.HasValue ||
            expectedToken.Value ==
                Guid.Empty ||
            note.ConcurrencyToken !=
                expectedToken.Value)
        {
            throw Conflict(
                "Provider Internal Notes changed since they were loaded. Reload before retrying.");
        }
    }

    private static string
        SerializeObjectiveWorkspaceAudit(
            AssessmentFrameworkNode node,
            AssessmentExecutionNodeState? state) =>
        JsonSerializer.Serialize(
            new
            {
                AssessmentFrameworkNodeId =
                    node.Id,

                node.FrameworkNodeId,
                node.NodeKey,
                node.WorkflowState,
                node.Determination,

                AssessmentMethods =
                    ParseAssessmentMethods(
                        state?
                            .AssessmentMethodsJson),

                TrendingDetermination =
                    state?
                        .TrendingDetermination,

                AssignedAssessorUserId =
                    state?
                        .AssignedAssessorUserId,

                DueDateUtc =
                    state?.DueDateUtc,

                ImplementationStatement =
                    state?
                        .ImplementationStatement,

                OrganizationFacingNotes =
                    state?
                        .OrganizationFacingNotes,

                UpdatedByUserId =
                    state?
                        .UpdatedByUserId,

                UpdatedAtUtc =
                    state?
                        .UpdatedAtUtc,

                ExecutionConcurrencyToken =
                    state?
                        .ConcurrencyToken
            });

    private static string
        SerializePrivateNoteAudit(
            string? notes,
            Guid? updatedByUserId,
            DateTime? updatedAtUtc,
            Guid? concurrencyToken) =>
        JsonSerializer.Serialize(
            new
            {
                HasContent =
                    !string.IsNullOrWhiteSpace(
                        notes),

                ContentLength =
                    notes?.Length ??
                    0,

                UpdatedByUserId =
                    updatedByUserId,

                UpdatedAtUtc =
                    updatedAtUtc,

                ConcurrencyToken =
                    concurrencyToken
            });
}