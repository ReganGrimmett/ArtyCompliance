using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

// STEP234D1T_C_B1_EVIDENCE_REQUEST_SERVICE

public sealed class ArtifactEvidenceRequestTenantService
{
    private const int RequestNumberMaxLength =
        80;

    private const int TitleMaxLength =
        500;

    private const int EvidenceNeededMaxLength =
        12000;

    private const int DescriptionMaxLength =
        12000;

    private const int FrameworkSnapshotMaxLength =
        500;

    private const int RequirementSnapshotMaxLength =
        1000;

    private const int ExpectedFormatMaxLength =
        1000;

    private const int CollectionMethodMaxLength =
        80;

    private const int PriorityMaxLength =
        30;

    private const int StatusMaxLength =
        50;

    private const int NotesMaxLength =
        12000;

    private readonly TenantDbContext _db;

    public ArtifactEvidenceRequestTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ArtifactEvidenceRequestListResult>
        ListAsync(
            ArtifactEvidenceRequestQuery request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        ValidateTargetOrganization(
            request.TargetOrganizationId);

        if (
            request.AssessmentId.HasValue &&
            request.AssessmentId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence_request.assessment_invalid",
                "Assessment identifier cannot be empty.");
        }

        if (
            request.AssignedToUserId.HasValue &&
            request.AssignedToUserId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence_request.assignee_invalid",
                "Assignee identifier cannot be empty.");
        }

        if (request.Page <= 0)
        {
            throw Validation(
                "artifact.evidence_request.page_invalid",
                "Evidence Request page must be greater than zero.");
        }

        if (
            request.PageSize <= 0 ||
            request.PageSize > 100
        )
        {
            throw Validation(
                "artifact.evidence_request.page_size_invalid",
                "Evidence Request page size must be between 1 and 100.");
        }

        var search =
            Normalize(
                request.Search);

        if (search?.Length > 250)
        {
            throw Validation(
                "artifact.evidence_request.search_too_long",
                "Evidence Request search cannot exceed 250 characters.");
        }

        var statuses =
            CanonicalizeMany(
                request.Statuses,
                ArtifactEvidenceRequestStatuses.All,
                "artifact.evidence_request.status_invalid",
                "Evidence Request status is invalid.");

        var priorities =
            CanonicalizeMany(
                request.Priorities,
                ArtifactEvidenceRequestPriorities.All,
                "artifact.evidence_request.priority_invalid",
                "Evidence Request priority is invalid.");

        var dueFromUtc =
            NormalizeUtc(
                request.DueFromUtc);

        var dueToUtc =
            NormalizeUtc(
                request.DueToUtc);

        if (
            dueFromUtc.HasValue &&
            dueToUtc.HasValue &&
            dueToUtc.Value <
                dueFromUtc.Value
        )
        {
            throw Validation(
                "artifact.evidence_request.due_range_invalid",
                "Evidence Request due-to time cannot precede due-from time.");
        }

        var query =
            _db.ArtifactEvidenceRequests
                .AsNoTracking()
                .Where(
                    item =>
                        item.TargetOrganizationId ==
                            request.TargetOrganizationId);

        if (request.AssessmentId.HasValue)
        {
            var assessmentId =
                request.AssessmentId.Value;

            query =
                query.Where(
                    item =>
                        item.AssessmentId ==
                            assessmentId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lowered =
                search.ToLowerInvariant();

            query =
                query.Where(
                    item =>
                        item.RequestNumber
                            .ToLower()
                            .Contains(lowered) ||
                        item.Title
                            .ToLower()
                            .Contains(lowered) ||
                        item.EvidenceNeeded
                            .ToLower()
                            .Contains(lowered) ||
                        (
                            item.RequirementSnapshot !=
                                null &&
                            item.RequirementSnapshot
                                .ToLower()
                                .Contains(lowered)
                        ) ||
                        (
                            item.FrameworkSnapshot !=
                                null &&
                            item.FrameworkSnapshot
                                .ToLower()
                                .Contains(lowered)
                        ));
        }

        if (statuses.Count > 0)
        {
            query =
                query.Where(
                    item =>
                        statuses.Contains(
                            item.Status));
        }

        if (priorities.Count > 0)
        {
            query =
                query.Where(
                    item =>
                        priorities.Contains(
                            item.Priority));
        }

        if (request.AssignedToUserId.HasValue)
        {
            var assignedToUserId =
                request.AssignedToUserId.Value;

            query =
                query.Where(
                    item =>
                        item.AssignedToUserId ==
                            assignedToUserId);
        }

        if (dueFromUtc.HasValue)
        {
            var dueFrom =
                dueFromUtc.Value;

            query =
                query.Where(
                    item =>
                        item.DueAtUtc.HasValue &&
                        item.DueAtUtc.Value >=
                            dueFrom);
        }

        if (dueToUtc.HasValue)
        {
            var dueTo =
                dueToUtc.Value;

            query =
                query.Where(
                    item =>
                        item.DueAtUtc.HasValue &&
                        item.DueAtUtc.Value <=
                            dueTo);
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var rows =
            await query
                .OrderBy(
                    item =>
                        item.DueAtUtc ==
                            null)
                .ThenBy(
                    item =>
                        item.DueAtUtc)
                .ThenByDescending(
                    item =>
                        item.UpdatedAtUtc ??
                        item.RequestedAtUtc)
                .ThenBy(
                    item =>
                        item.Id)
                .Skip(
                    (request.Page - 1) *
                    request.PageSize)
                .Take(
                    request.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        if (rows.Length == 0)
        {
            return new(
                Array.Empty<
                    ArtifactEvidenceRequestItemResult>(),
                totalCount,
                request.Page,
                request.PageSize);
        }

        var requestIds =
            rows
                .Select(
                    item =>
                        item.Id)
                .ToArray();

        var objectiveCounts =
            await _db
                .ArtifactEvidenceRequestObjectives
                .AsNoTracking()
                .Where(
                    item =>
                        requestIds.Contains(
                            item.EvidenceRequestId))
                .GroupBy(
                    item =>
                        item.EvidenceRequestId)
                .Select(
                    group =>
                        new
                        {
                            EvidenceRequestId =
                                group.Key,
                            Count =
                                group.Count()
                        })
                .ToDictionaryAsync(
                    item =>
                        item.EvidenceRequestId,
                    item =>
                        item.Count,
                    cancellationToken);

        var artifactCounts =
            await _db
                .ArtifactEvidenceRequestAssociations
                .AsNoTracking()
                .Where(
                    item =>
                        requestIds.Contains(
                            item.EvidenceRequestId))
                .GroupBy(
                    item =>
                        item.EvidenceRequestId)
                .Select(
                    group =>
                        new
                        {
                            EvidenceRequestId =
                                group.Key,
                            Count =
                                group.Count()
                        })
                .ToDictionaryAsync(
                    item =>
                        item.EvidenceRequestId,
                    item =>
                        item.Count,
                    cancellationToken);

        var items =
            rows
                .Select(
                    item =>
                        ToItemResult(
                            item,
                            objectiveCounts
                                .GetValueOrDefault(
                                    item.Id),
                            artifactCounts
                                .GetValueOrDefault(
                                    item.Id)))
                .ToArray();

        return new(
            items,
            totalCount,
            request.Page,
            request.PageSize);
    }

    public Task<ArtifactEvidenceRequestDetailResult?>
        GetAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            CancellationToken cancellationToken = default)
    {
        ValidateIdentity(
            targetOrganizationId,
            assessmentId,
            evidenceRequestId);

        return ProjectDetailAsync(
            targetOrganizationId,
            assessmentId,
            evidenceRequestId,
            cancellationToken);
    }

    public async Task<ArtifactEvidenceRequestDetailResult?>
        GetForOrganizationAsync(
            Guid targetOrganizationId,
            Guid evidenceRequestId,
            CancellationToken cancellationToken = default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (evidenceRequestId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence_request.identity_required",
                "Evidence Request identifier is required.");
        }

        var scope =
            await _db.ArtifactEvidenceRequests
                .AsNoTracking()
                .Where(
                    item =>
                        item.Id ==
                            evidenceRequestId &&
                        item.TargetOrganizationId ==
                            targetOrganizationId)
                .Select(
                    item =>
                        new
                        {
                            item.Id,
                            item.AssessmentId
                        })
                .SingleOrDefaultAsync(
                    cancellationToken);

        if (scope is null)
        {
            return null;
        }

        return await ProjectDetailAsync(
            targetOrganizationId,
            scope.AssessmentId,
            scope.Id,
            cancellationToken);
    }
    public async Task<ArtifactEvidenceRequestDetailResult>
        CreateAsync(
            CreateArtifactEvidenceRequestCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        if (command.AssessmentId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence_request.assessment_required",
                "Assessment identifier is required.");
        }

        ValidateOptionalIdentity(
            command.ArtifactDefinitionOwnerOrganizationId,
            "artifact.evidence_request.definition_owner_invalid",
            "Artifact Definition owner identifier cannot be empty.");

        ValidateOptionalIdentity(
            command.ArtifactDefinitionId,
            "artifact.evidence_request.definition_invalid",
            "Artifact Definition identifier cannot be empty.");

        ValidateOptionalIdentity(
            command.ArtifactDefinitionVersionId,
            "artifact.evidence_request.definition_version_invalid",
            "Artifact Definition Version identifier cannot be empty.");

        if (
            command.ArtifactDefinitionVersionId.HasValue &&
            !command.ArtifactDefinitionId.HasValue
        )
        {
            throw Validation(
                "artifact.evidence_request.definition_identity_invalid",
                "Artifact Definition Version requires an Artifact Definition identifier.");
        }

        if (
            command.RequirementNodeId.HasValue &&
            command.RequirementNodeId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence_request.requirement_invalid",
                "Requirement identifier cannot be empty.");
        }

        if (command.ObjectiveNodeIds is null)
        {
            throw Validation(
                "artifact.evidence_request.objectives_required",
                "Objective identifier collection is required.");
        }

        if (
            command.ObjectiveNodeIds.Any(
                id =>
                    id == Guid.Empty)
        )
        {
            throw Validation(
                "artifact.evidence_request.objective_invalid",
                "Objective identifiers cannot be empty.");
        }

        var objectiveIds =
            command.ObjectiveNodeIds
                .Distinct()
                .ToArray();

        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    item =>
                        item.Id ==
                            command.AssessmentId)
                .Select(
                    item =>
                        new RequestAssessmentScope(
                            item.Id,
                            item.Framework,
                            item.Level,
                            item.Revision,
                            item.IsFinalized))
                .SingleOrDefaultAsync(
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.evidence_request.assessment_not_found",
                "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "artifact.evidence_request.assessment_finalized",
                "Finalized Assessments cannot create Evidence Requests.");
        }

        var requirementAndObjectives =
            await ResolveRequestScopeAsync(
                command.AssessmentId,
                command.RequirementNodeId,
                objectiveIds,
                cancellationToken);

        var title =
            NormalizeRequired(
                command.Title,
                TitleMaxLength,
                "artifact.evidence_request.title_required",
                "artifact.evidence_request.title_too_long",
                "Evidence Request title is required.",
                "Evidence Request title is too long.");

        var evidenceNeeded =
            NormalizeRequired(
                command.EvidenceNeeded,
                EvidenceNeededMaxLength,
                "artifact.evidence_request.evidence_needed_required",
                "artifact.evidence_request.evidence_needed_too_long",
                "Requested evidence is required.",
                "Requested evidence is too long.");

        var description =
            NormalizeBounded(
                command.Description,
                DescriptionMaxLength,
                "artifact.evidence_request.description_too_long",
                "Evidence Request description is too long.");

        var expectedFormat =
            NormalizeBounded(
                command.ExpectedFormat,
                ExpectedFormatMaxLength,
                "artifact.evidence_request.expected_format_too_long",
                "Evidence Request expected format is too long.");

        var collectionMethod =
            NormalizeBounded(
                command.CollectionMethod,
                CollectionMethodMaxLength,
                "artifact.evidence_request.collection_method_too_long",
                "Evidence Request collection method is too long.")
            ??
            ArtifactCollectionMethods.Manual;

        var priority =
            Canonicalize(
                command.Priority ??
                    ArtifactEvidenceRequestPriorities.Normal,
                ArtifactEvidenceRequestPriorities.All,
                "artifact.evidence_request.priority_invalid",
                "Evidence Request priority is invalid.");

        if (priority.Length > PriorityMaxLength)
        {
            throw Validation(
                "artifact.evidence_request.priority_too_long",
                "Evidence Request priority is too long.");
        }

        var notes =
            NormalizeBounded(
                command.Notes,
                NotesMaxLength,
                "artifact.evidence_request.notes_too_long",
                "Evidence Request notes are too long.");

        if (
            command.AssignedToUserId.HasValue &&
            command.AssignedToUserId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence_request.assignee_invalid",
                "Evidence Request assignee identifier cannot be empty.");
        }

        var now =
            DateTime.UtcNow;

        var id =
            Guid.NewGuid();

        var requestNumber =
            $"ER-{id:N}";

        if (requestNumber.Length > RequestNumberMaxLength)
        {
            throw new InvalidOperationException(
                "Generated Evidence Request number exceeds the configured persistence boundary.");
        }

        var frameworkSnapshot =
            ClampSnapshot(
                BuildFrameworkSnapshot(
                    assessment),
                FrameworkSnapshotMaxLength);

        var requirementSnapshot =
            ClampSnapshot(
                requirementAndObjectives
                    .Requirement?
                    .Code,
                RequirementSnapshotMaxLength);

        var status =
            command.AssignedToUserId.HasValue
                ? ArtifactEvidenceRequestStatuses
                    .Assigned
                : ArtifactEvidenceRequestStatuses
                    .Open;

        if (status.Length > StatusMaxLength)
        {
            throw new InvalidOperationException(
                "Canonical Evidence Request status exceeds the configured persistence boundary.");
        }

        var request =
            new ArtifactEvidenceRequest
            {
                Id =
                    id,

                RequestNumber =
                    requestNumber,

                AssessmentId =
                    command.AssessmentId,

                TargetOrganizationId =
                    command.TargetOrganizationId,

                ArtifactDefinitionOwnerOrganizationId =
                    command.ArtifactDefinitionOwnerOrganizationId,

                ArtifactDefinitionId =
                    command.ArtifactDefinitionId,

                ArtifactDefinitionVersionId =
                    command.ArtifactDefinitionVersionId,

                RequirementNodeId =
                    requirementAndObjectives
                        .Requirement?
                        .Id,

                Title =
                    title,

                EvidenceNeeded =
                    evidenceNeeded,

                Description =
                    description,

                FrameworkSnapshot =
                    frameworkSnapshot,

                RequirementSnapshot =
                    requirementSnapshot,

                ExpectedFormat =
                    expectedFormat,

                CollectionMethod =
                    collectionMethod,

                RequestedByUserId =
                    command.Actor.UserId!.Value,

                ActorOrganizationId =
                    command.Actor
                        .ActorOrganizationId,

                RecipientOrganizationId =
                    command.TargetOrganizationId,

                AssignedToUserId =
                    command.AssignedToUserId,

                Priority =
                    priority,

                RequestedAtUtc =
                    now,

                DueAtUtc =
                    NormalizeUtc(
                        command.DueAtUtc),

                Status =
                    status,

                Notes =
                    notes,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.ArtifactEvidenceRequests.Add(
            request);

        foreach (
            var objective
            in requirementAndObjectives.Objectives)
        {
            _db.ArtifactEvidenceRequestObjectives.Add(
                new ArtifactEvidenceRequestObjective
                {
                    EvidenceRequestId =
                        request.Id,

                    AssessmentId =
                        request.AssessmentId,

                    AssessmentFrameworkNodeId =
                        objective.Id,

                    ObjectiveCodeSnapshot =
                        ClampSnapshot(
                            objective.Code,
                            250),

                    CreatedAtUtc =
                        now
                });
        }

        AddAudit(
            command.TargetOrganizationId,
            command.Actor,
            "EvidenceRequestCreated",
            request.AssessmentId,
            request.Id,
            null,
            null,
            new
            {
                request.Id,
                request.RequestNumber,
                request.Title,
                request.Status,
                request.Priority,
                request.RequirementNodeId,
                ObjectiveNodeIds =
                    requirementAndObjectives
                        .Objectives
                        .Select(
                            objective =>
                                objective.Id)
                        .ToArray(),
                request.AssignedToUserId,
                request.DueAtUtc
            },
            now);

        await SaveAsync(
            cancellationToken);

        return await RequireDetailAsync(
            command.TargetOrganizationId,
            command.AssessmentId,
            request.Id,
            cancellationToken);
    }

    public async Task<ArtifactEvidenceRequestDetailResult>
        AssignAsync(
            AssignArtifactEvidenceRequestCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateMutationIdentity(
            command.TargetOrganizationId,
            command.AssessmentId,
            command.EvidenceRequestId,
            command.ExpectedConcurrencyToken,
            command.Actor);

        if (command.AssignedToUserId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence_request.assignee_required",
                "Evidence Request assignee identifier is required.");
        }

        var request =
            await LoadMutableAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                command.EvidenceRequestId,
                command.ExpectedConcurrencyToken,
                cancellationToken);

        EnsureRequestNotTerminal(
            request);

        if (
            request.AssignedToUserId ==
                command.AssignedToUserId
        )
        {
            return await RequireDetailAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                request.Id,
                cancellationToken);
        }

        var previousAssignee =
            request.AssignedToUserId;

        var previousStatus =
            request.Status;

        request.AssignedToUserId =
            command.AssignedToUserId;

        if (
            string.Equals(
                request.Status,
                ArtifactEvidenceRequestStatuses.Open,
                StringComparison.Ordinal)
        )
        {
            request.Status =
                ArtifactEvidenceRequestStatuses
                    .Assigned;
        }

        var now =
            DateTime.UtcNow;

        Touch(
            request,
            now);

        AddAudit(
            command.TargetOrganizationId,
            command.Actor,
            "EvidenceRequestAssigned",
            request.AssessmentId,
            request.Id,
            null,
            null,
            new
            {
                request.Id,
                request.RequestNumber,
                PreviousAssignedToUserId =
                    previousAssignee,
                AssignedToUserId =
                    request.AssignedToUserId,
                PreviousStatus =
                    previousStatus,
                Status =
                    request.Status
            },
            now);

        await SaveAsync(
            cancellationToken);

        return await RequireDetailAsync(
            command.TargetOrganizationId,
            command.AssessmentId,
            request.Id,
            cancellationToken);
    }

    public async Task<ArtifactEvidenceRequestDetailResult>
        TransitionAsync(
            TransitionArtifactEvidenceRequestCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateMutationIdentity(
            command.TargetOrganizationId,
            command.AssessmentId,
            command.EvidenceRequestId,
            command.ExpectedConcurrencyToken,
            command.Actor);

        var toStatus =
            Canonicalize(
                command.ToStatus,
                ArtifactEvidenceRequestStatuses.All,
                "artifact.evidence_request.status_invalid",
                "Evidence Request status is invalid.");

        var request =
            await LoadMutableAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                command.EvidenceRequestId,
                command.ExpectedConcurrencyToken,
                cancellationToken);

        if (
            string.Equals(
                request.Status,
                toStatus,
                StringComparison.Ordinal)
        )
        {
            return await RequireDetailAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                request.Id,
                cancellationToken);
        }

        if (
            !ArtifactEvidenceRequestTransitions
                .CanTransition(
                    request.Status,
                    toStatus)
        )
        {
            throw Conflict(
                "artifact.evidence_request.transition_invalid",
                $"Evidence Request cannot transition from '{request.Status}' to '{toStatus}'.");
        }

        var reason =
            NormalizeBounded(
                command.Reason,
                NotesMaxLength,
                "artifact.evidence_request.transition_reason_too_long",
                "Evidence Request transition reason is too long.");

        if (
            (
                string.Equals(
                    toStatus,
                    ArtifactEvidenceRequestStatuses
                        .UpdateRequested,
                    StringComparison.Ordinal) ||
                string.Equals(
                    toStatus,
                    ArtifactEvidenceRequestStatuses
                        .Cancelled,
                    StringComparison.Ordinal) ||
                string.Equals(
                    toStatus,
                    ArtifactEvidenceRequestStatuses
                        .NotApplicable,
                    StringComparison.Ordinal)
            ) &&
            string.IsNullOrWhiteSpace(
                reason)
        )
        {
            throw Validation(
                "artifact.evidence_request.transition_reason_required",
                "This Evidence Request transition requires a reason.");
        }

        /*
         * Evidence Submitted independently revalidates the exact linked governed Artifact Versions.
         * RequireTrustedLinkedEvidenceAsync reloads ArtifactEvidenceRequestAssociations and
         * ArtifactVersions and requires ArtifactVersionLifecycleStates.Finalized together with
         * ArtifactStorageStates.Released before the workflow can advance.
         */
        if (
            string.Equals(
                toStatus,
                ArtifactEvidenceRequestStatuses
                    .EvidenceSubmitted,
                StringComparison.Ordinal)
        )
        {
            await RequireTrustedLinkedEvidenceAsync(
                request,
                cancellationToken);
        }

        /*
         * Acceptance performs the same trusted Evidence revalidation again.
         * Trust established at submission is never assumed to remain valid
         * at the later acceptance boundary.
         */
        if (
            string.Equals(
                toStatus,
                ArtifactEvidenceRequestStatuses
                    .Accepted,
                StringComparison.Ordinal)
        )
        {
            await RequireTrustedLinkedEvidenceAsync(
                request,
                cancellationToken);
        }
        var fromStatus =
            request.Status;

        request.Status =
            toStatus;

        var now =
            DateTime.UtcNow;

        request.ResolvedAtUtc =
            IsTerminalStatus(
                toStatus)
                ? now
                : null;

        Touch(
            request,
            now);

        AddAudit(
            command.TargetOrganizationId,
            command.Actor,
            "EvidenceRequestTransitioned",
            request.AssessmentId,
            request.Id,
            null,
            null,
            new
            {
                request.Id,
                request.RequestNumber,
                FromStatus =
                    fromStatus,
                ToStatus =
                    toStatus,
                Reason =
                    reason,
                request.ResolvedAtUtc
            },
            now);

        await SaveAsync(
            cancellationToken);

        return await RequireDetailAsync(
            command.TargetOrganizationId,
            command.AssessmentId,
            request.Id,
            cancellationToken);
    }

    public async Task<ArtifactEvidenceRequestDetailResult>
        LinkArtifactAsync(
            LinkArtifactToEvidenceRequestCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateMutationIdentity(
            command.TargetOrganizationId,
            command.AssessmentId,
            command.EvidenceRequestId,
            command.ExpectedConcurrencyToken,
            command.Actor);

        if (command.ArtifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence_request.artifact_required",
                "Artifact identifier is required.");
        }

        if (
            command.ArtifactVersionId.HasValue &&
            command.ArtifactVersionId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence_request.artifact_version_invalid",
                "Artifact Version identifier cannot be empty.");
        }

        var request =
            await LoadMutableAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                command.EvidenceRequestId,
                command.ExpectedConcurrencyToken,
                cancellationToken);

        EnsureRequestNotTerminal(
            request);

        var artifact =
            await _db.Artifacts
                .SingleOrDefaultAsync(
                    item =>
                        item.Id ==
                            command.ArtifactId &&
                        item.OwnerOrganizationId ==
                            command.TargetOrganizationId &&
                        !item.IsDeleted &&
                        !item.IsArchived,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.evidence_request.artifact_not_found",
                "Organization-owned Artifact was not found.");

        var artifactVersionId =
            command.ArtifactVersionId ??
            artifact.CurrentFinalizedVersionId
            ??
            throw Conflict(
                "artifact.evidence_request.finalized_version_required",
                "Evidence Request response requires a finalized trusted Artifact Version.");

        var version =
            await _db.ArtifactVersions
                .SingleOrDefaultAsync(
                    item =>
                        item.Id ==
                            artifactVersionId &&
                        item.ArtifactId ==
                            artifact.Id,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.evidence_request.artifact_version_not_found",
                "Artifact Version was not found.");

        if (
            !version.FinalizedAtUtc.HasValue ||
            !string.Equals(
                version.LifecycleState,
                ArtifactVersionLifecycleStates.Finalized,
                StringComparison.Ordinal) ||
            !string.Equals(
                version.StorageState,
                ArtifactStorageStates.Released,
                StringComparison.Ordinal)
        )
        {
            throw Conflict(
                "artifact.evidence_request.artifact_version_not_trusted",
                "Evidence Request response requires a finalized Artifact Version promoted from quarantine into trusted storage.");
        }

        var existingRequestAssociation =
            await _db
                .ArtifactEvidenceRequestAssociations
                .SingleOrDefaultAsync(
                    association =>
                        association.EvidenceRequestId ==
                            request.Id &&
                        association.ArtifactId ==
                            artifact.Id &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken);

        if (
            existingRequestAssociation is not null &&
            existingRequestAssociation.ArtifactVersionId.HasValue &&
            existingRequestAssociation.ArtifactVersionId.Value !=
                version.Id
        )
        {
            throw Conflict(
                "artifact.evidence_request.artifact_version_conflict",
                "This Artifact is already linked to the Evidence Request using a different exact version. Explicit version replacement must be used instead of silently rewriting request history.");
        }

        var objectiveLinks =
            await (
                from link
                    in _db
                        .ArtifactEvidenceRequestObjectives
                        .AsNoTracking()
                join node
                    in _db
                        .AssessmentFrameworkNodes
                        .AsNoTracking()
                    on link.AssessmentFrameworkNodeId
                    equals node.Id
                where
                    link.EvidenceRequestId ==
                        request.Id &&
                    link.AssessmentId ==
                        request.AssessmentId
                select new RequestObjectiveScope(
                    node.Id,
                    node.Code,
                    node.Title,
                    node.ParentAssessmentNodeId)
            )
            .ToArrayAsync(
                cancellationToken);

        var parentIds =
            objectiveLinks
                .Where(
                    node =>
                        node.ParentAssessmentNodeId
                            .HasValue)
                .Select(
                    node =>
                        node.ParentAssessmentNodeId!
                            .Value)
                .Distinct()
                .ToArray();

        var parents =
            parentIds.Length == 0
                ? Array.Empty<RequestRequirementScope>()
                : await _db
                    .AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.AssessmentId ==
                                request.AssessmentId &&
                            parentIds.Contains(
                                node.Id))
                    .Select(
                        node =>
                            new RequestRequirementScope(
                                node.Id,
                                node.Code,
                                node.Title))
                    .ToArrayAsync(
                        cancellationToken);

        var parentLookup =
            parents.ToDictionary(
                parent =>
                    parent.Id);

        var assessmentAssociation =
            await _db
                .AssessmentArtifactAssociations
                .SingleOrDefaultAsync(
                    association =>
                        association.AssessmentId ==
                            request.AssessmentId &&
                        association.ArtifactId ==
                            artifact.Id &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            command.TargetOrganizationId,
                    cancellationToken);

        var now =
            DateTime.UtcNow;

        var canonicalRelationshipChanged =
            false;

        if (assessmentAssociation is null)
        {
            assessmentAssociation =
                new AssessmentArtifactAssociation
                {
                    AssessmentId =
                        request.AssessmentId,

                    ArtifactId =
                        artifact.Id,

                    ArtifactVersionId =
                        version.Id,

                    ArtifactOwnerOrganizationId =
                        command.TargetOrganizationId,

                    ArtifactSourceDataInstanceId =
                        artifact.SourceDataInstanceId,

                    OwnershipKindSnapshot =
                        artifact.OwnershipKind,

                    ArtifactNameSnapshot =
                        artifact.Name,

                    RelationshipType =
                        ArtifactAssociationTypes
                            .EvidenceRequestResponse,

                    IsActive =
                        true,

                    LinkReason =
                        $"Evidence Request {request.RequestNumber}",

                    LinkedByUserId =
                        command.Actor.UserId!.Value,

                    ActorOrganizationId =
                        command.Actor
                            .ActorOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    LinkedAtUtc =
                        now,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            _db.AssessmentArtifactAssociations.Add(
                assessmentAssociation);

            canonicalRelationshipChanged =
                true;
        }
        else
        {
            if (!assessmentAssociation.IsActive)
            {
                assessmentAssociation.IsActive =
                    true;

                canonicalRelationshipChanged =
                    true;
            }

            if (
                assessmentAssociation.ArtifactVersionId !=
                    version.Id
            )
            {
                assessmentAssociation.ArtifactVersionId =
                    version.Id;

                canonicalRelationshipChanged =
                    true;
            }

            if (canonicalRelationshipChanged)
            {
                assessmentAssociation.UpdatedAtUtc =
                    now;

                assessmentAssociation.ConcurrencyToken =
                    Guid.NewGuid();
            }
        }

        var existingObjectiveIds =
            await _db
                .AssessmentObjectiveArtifactAssociations
                .AsNoTracking()
                .Where(
                    association =>
                        association
                            .AssessmentArtifactAssociationId ==
                            assessmentAssociation.Id)
                .Select(
                    association =>
                        association
                            .AssessmentFrameworkNodeId)
                .ToArrayAsync(
                    cancellationToken);

        var existingObjectiveSet =
            existingObjectiveIds
                .ToHashSet();

        foreach (
            var objective
            in objectiveLinks)
        {
            if (
                existingObjectiveSet.Contains(
                    objective.Id)
            )
            {
                continue;
            }

            RequestRequirementScope? parent =
                null;

            if (
                objective.ParentAssessmentNodeId
                    .HasValue
            )
            {
                parentLookup.TryGetValue(
                    objective
                        .ParentAssessmentNodeId
                        .Value,
                    out parent);
            }

            _db
                .AssessmentObjectiveArtifactAssociations
                .Add(
                    new AssessmentObjectiveArtifactAssociation
                    {
                        AssessmentArtifactAssociationId =
                            assessmentAssociation.Id,

                        AssessmentId =
                            request.AssessmentId,

                        AssessmentFrameworkNodeId =
                            objective.Id,

                        ParentRequirementNodeId =
                            objective
                                .ParentAssessmentNodeId,

                        ObjectiveCodeSnapshot =
                            ClampSnapshot(
                                objective.Code,
                                250),

                        RequirementCodeSnapshot =
                            ClampSnapshot(
                                parent?.Code,
                                250),

                        CreatedByUserId =
                            command.Actor.UserId!.Value,

                        ActorOrganizationId =
                            command.Actor
                                .ActorOrganizationId,

                        AccessPath =
                            command.Actor.AccessPath,

                        Designation =
                            command.Actor.Designation,

                        AccessGrantId =
                            command.Actor.AccessGrantId,

                        CreatedAtUtc =
                            now
                    });

            canonicalRelationshipChanged =
                true;
        }

        var requestRelationshipChanged =
            false;

        if (existingRequestAssociation is null)
        {
            _db.ArtifactEvidenceRequestAssociations.Add(
                new ArtifactEvidenceRequestAssociation
                {
                    EvidenceRequestId =
                        request.Id,

                    AssessmentId =
                        request.AssessmentId,

                    ArtifactId =
                        artifact.Id,

                    ArtifactVersionId =
                        version.Id,

                    ArtifactOwnerOrganizationId =
                        command.TargetOrganizationId,

                    ArtifactSourceDataInstanceId =
                        artifact.SourceDataInstanceId,

                    OwnershipKindSnapshot =
                        artifact.OwnershipKind,

                    LinkedByUserId =
                        command.Actor.UserId!.Value,

                    ActorOrganizationId =
                        command.Actor
                            .ActorOrganizationId,

                    AccessPath =
                        command.Actor.AccessPath,

                    Designation =
                        command.Actor.Designation,

                    AccessGrantId =
                        command.Actor.AccessGrantId,

                    LinkedAtUtc =
                        now
                });

            requestRelationshipChanged =
                true;
        }

        if (
            !requestRelationshipChanged &&
            !canonicalRelationshipChanged
        )
        {
            return await RequireDetailAsync(
                command.TargetOrganizationId,
                command.AssessmentId,
                request.Id,
                cancellationToken);
        }

        Touch(
            request,
            now);

        AddAudit(
            command.TargetOrganizationId,
            command.Actor,
            "EvidenceRequestArtifactLinked",
            request.AssessmentId,
            request.Id,
            artifact.Id,
            version.Id,
            new
            {
                request.Id,
                request.RequestNumber,
                ArtifactId =
                    artifact.Id,
                ArtifactVersionId =
                    version.Id,
                ArtifactOwnerOrganizationId =
                    artifact.OwnerOrganizationId,
                ObjectiveNodeIds =
                    objectiveLinks
                        .Select(
                            objective =>
                                objective.Id)
                        .ToArray(),
                CanonicalAssessmentAssociationId =
                    assessmentAssociation.Id
            },
            now);

        await SaveAsync(
            cancellationToken);

        return await RequireDetailAsync(
            command.TargetOrganizationId,
            command.AssessmentId,
            request.Id,
            cancellationToken);
    }

    private async Task RequireTrustedLinkedEvidenceAsync(
        ArtifactEvidenceRequest request,
        CancellationToken cancellationToken)
    {
        var associations =
            await _db
                .ArtifactEvidenceRequestAssociations
                .AsNoTracking()
                .Where(
                    association =>
                        association.EvidenceRequestId ==
                            request.Id &&
                        association.AssessmentId ==
                            request.AssessmentId)
                .ToArrayAsync(
                    cancellationToken);

        if (associations.Length == 0)
        {
            throw Conflict(
                "artifact.evidence_request.evidence_required",
                "Evidence Request cannot enter this state until at least one governed Artifact is linked.");
        }

        if (
            associations.Any(
                association =>
                    !association.ArtifactVersionId
                        .HasValue)
        )
        {
            throw Conflict(
                "artifact.evidence_request.artifact_version_not_trusted",
                "All Evidence Request responses must bind an exact governed Artifact Version.");
        }

        var versionIds =
            associations
                .Select(
                    association =>
                        association
                            .ArtifactVersionId!
                            .Value)
                .Distinct()
                .ToArray();

        var versions =
            await (
                from version
                    in _db.ArtifactVersions
                        .AsNoTracking()
                join artifact
                    in _db.Artifacts
                        .AsNoTracking()
                    on version.ArtifactId
                    equals artifact.Id
                where
                    versionIds.Contains(
                        version.Id)
                select new
                {
                    VersionId =
                        version.Id,

                    version.ArtifactId,

                    version.FinalizedAtUtc,

                    version.LifecycleState,

                    version.StorageState,

                    artifact.OwnerOrganizationId,

                    artifact.IsDeleted
                }
            )
            .ToArrayAsync(
                cancellationToken);

        if (
            versions.Length !=
                versionIds.Length
        )
        {
            throw Conflict(
                "artifact.evidence_request.artifact_version_not_trusted",
                "One or more Evidence Request Artifact Versions no longer resolve to governed evidence.");
        }

        var versionLookup =
            versions.ToDictionary(
                version =>
                    version.VersionId);

        foreach (var association in associations)
        {
            var versionId =
                association
                    .ArtifactVersionId!
                    .Value;

            if (
                !versionLookup.TryGetValue(
                    versionId,
                    out var version) ||
                version.ArtifactId !=
                    association.ArtifactId ||
                version.OwnerOrganizationId !=
                    request.TargetOrganizationId ||
                association
                    .ArtifactOwnerOrganizationId !=
                    request.TargetOrganizationId ||
                version.IsDeleted ||
                !version.FinalizedAtUtc.HasValue ||
                !string.Equals(
                    version.LifecycleState,
                    ArtifactVersionLifecycleStates
                        .Finalized,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    version.StorageState,
                    ArtifactStorageStates
                        .Released,
                    StringComparison.Ordinal)
            )
            {
                throw Conflict(
                    "artifact.evidence_request.artifact_version_not_trusted",
                    "Evidence Request submission and acceptance require exact finalized Organization-owned Artifact Versions in trusted released storage.");
            }
        }
    }
    private async Task<RequestResolvedScope>
        ResolveRequestScopeAsync(
            Guid assessmentId,
            Guid? requestedRequirementNodeId,
            IReadOnlyList<Guid> objectiveNodeIds,
            CancellationToken cancellationToken)
    {
        RequestRequirementScope? requirement =
            null;

        if (requestedRequirementNodeId.HasValue)
        {
            var requestedRequirement =
                await _db
                    .AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.Id ==
                                requestedRequirementNodeId
                                    .Value &&
                            node.AssessmentId ==
                                assessmentId)
                    .Select(
                        node =>
                            new RequestNodeScope(
                                node.Id,
                                node.Code,
                                node.Title,
                                node.CanonicalType,
                                node.IsAssessable,
                                node.ParentAssessmentNodeId))
                    .SingleOrDefaultAsync(
                        cancellationToken)
                ??
                throw Validation(
                    "artifact.evidence_request.requirement_scope_invalid",
                    "Requested Requirement does not belong to this Assessment.");

            if (
                !IsRequirementType(
                    requestedRequirement.CanonicalType)
            )
            {
                throw Validation(
                    "artifact.evidence_request.requirement_type_invalid",
                    "Evidence Request Requirement context must be a Requirement, Control, or Practice node.");
            }

            requirement =
                new RequestRequirementScope(
                    requestedRequirement.Id,
                    requestedRequirement.Code,
                    requestedRequirement.Title);
        }

        if (objectiveNodeIds.Count == 0)
        {
            return new(
                requirement,
                Array.Empty<
                    RequestObjectiveScope>());
        }

        var objectiveNodes =
            await _db
                .AssessmentFrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.AssessmentId ==
                            assessmentId &&
                        objectiveNodeIds.Contains(
                            node.Id))
                .Select(
                    node =>
                        new RequestNodeScope(
                            node.Id,
                            node.Code,
                            node.Title,
                            node.CanonicalType,
                            node.IsAssessable,
                            node.ParentAssessmentNodeId))
                .ToArrayAsync(
                    cancellationToken);

        if (
            objectiveNodes.Length !=
                objectiveNodeIds.Count
        )
        {
            throw Validation(
                "artifact.evidence_request.objective_scope_invalid",
                "One or more Evidence Request Objectives do not belong to this Assessment.");
        }

        if (
            objectiveNodes.Any(
                node =>
                    !node.IsAssessable ||
                    !string.Equals(
                        node.CanonicalType,
                        "Objective",
                        StringComparison.OrdinalIgnoreCase))
        )
        {
            throw Validation(
                "artifact.evidence_request.objective_type_invalid",
                "Evidence Request Objective associations require assessable Objective nodes.");
        }

        var parentIds =
            objectiveNodes
                .Select(
                    node =>
                        node.ParentAssessmentNodeId)
                .Distinct()
                .ToArray();

        if (
            parentIds.Length != 1 ||
            !parentIds[0].HasValue
        )
        {
            throw Validation(
                "artifact.evidence_request.objective_parent_invalid",
                "A single Evidence Request cannot span Objectives from different parent Requirements with the current canonical request schema.");
        }

        var parentId =
            parentIds[0]!.Value;

        if (
            requirement is not null &&
            requirement.Id !=
                parentId
        )
        {
            throw Validation(
                "artifact.evidence_request.requirement_objective_mismatch",
                "Evidence Request Objective context does not belong to the selected Requirement.");
        }

        if (requirement is null)
        {
            var parent =
                await _db
                    .AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            node.Id ==
                                parentId &&
                            node.AssessmentId ==
                                assessmentId)
                    .Select(
                        node =>
                            new RequestNodeScope(
                                node.Id,
                                node.Code,
                                node.Title,
                                node.CanonicalType,
                                node.IsAssessable,
                                node.ParentAssessmentNodeId))
                    .SingleOrDefaultAsync(
                        cancellationToken)
                ??
                throw Conflict(
                    "artifact.evidence_request.assessment_hierarchy_invalid",
                    "Evidence Request Objective parent Requirement could not be resolved.");

            if (!IsRequirementType(parent.CanonicalType))
            {
                throw Conflict(
                    "artifact.evidence_request.assessment_hierarchy_invalid",
                    "Evidence Request Objective parent is not a Requirement, Control, or Practice node.");
            }

            requirement =
                new RequestRequirementScope(
                    parent.Id,
                    parent.Code,
                    parent.Title);
        }

        var objectives =
            objectiveNodes
                .OrderBy(
                    node =>
                        node.Code)
                .ThenBy(
                    node =>
                        node.Id)
                .Select(
                    node =>
                        new RequestObjectiveScope(
                            node.Id,
                            node.Code,
                            node.Title,
                            node.ParentAssessmentNodeId))
                .ToArray();

        return new(
            requirement,
            objectives);
    }

    private async Task<ArtifactEvidenceRequest>
        LoadMutableAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken)
    {
        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    item =>
                        item.Id ==
                            assessmentId)
                .Select(
                    item =>
                        new
                        {
                            item.Id,
                            item.IsFinalized
                        })
                .SingleOrDefaultAsync(
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.evidence_request.assessment_not_found",
                "Assessment was not found.");

        if (assessment.IsFinalized)
        {
            throw Conflict(
                "artifact.evidence_request.assessment_finalized",
                "Finalized Assessments cannot modify Evidence Requests.");
        }

        var request =
            await _db.ArtifactEvidenceRequests
                .SingleOrDefaultAsync(
                    item =>
                        item.Id ==
                            evidenceRequestId &&
                        item.AssessmentId ==
                            assessmentId &&
                        item.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.evidence_request.not_found",
                "Evidence Request was not found.");

        if (
            request.ConcurrencyToken !=
                expectedConcurrencyToken
        )
        {
            throw Conflict(
                "artifact.evidence_request.concurrency",
                "Evidence Request changed concurrently. Reload before retrying.");
        }

        return request;
    }

    private async Task<ArtifactEvidenceRequestDetailResult>
        RequireDetailAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            CancellationToken cancellationToken)
    {
        return
            await ProjectDetailAsync(
                targetOrganizationId,
                assessmentId,
                evidenceRequestId,
                cancellationToken)
            ??
            throw NotFound(
                "artifact.evidence_request.not_found",
                "Evidence Request was not found.");
    }

    private async Task<ArtifactEvidenceRequestDetailResult?>
        ProjectDetailAsync(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid evidenceRequestId,
            CancellationToken cancellationToken)
    {
        var request =
            await _db.ArtifactEvidenceRequests
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item =>
                        item.Id ==
                            evidenceRequestId &&
                        item.AssessmentId ==
                            assessmentId &&
                        item.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken);

        if (request is null)
        {
            return null;
        }

        var objectives =
            await _db
                .ArtifactEvidenceRequestObjectives
                .AsNoTracking()
                .Where(
                    item =>
                        item.EvidenceRequestId ==
                            request.Id &&
                        item.AssessmentId ==
                            assessmentId)
                .OrderBy(
                    item =>
                        item.ObjectiveCodeSnapshot)
                .ThenBy(
                    item =>
                        item.AssessmentFrameworkNodeId)
                .Select(
                    item =>
                        new ArtifactEvidenceRequestObjectiveResult(
                            item.AssessmentFrameworkNodeId,
                            item.ObjectiveCodeSnapshot))
                .ToArrayAsync(
                    cancellationToken);

        var associations =
            await _db
                .ArtifactEvidenceRequestAssociations
                .AsNoTracking()
                .Where(
                    item =>
                        item.EvidenceRequestId ==
                            request.Id &&
                        item.AssessmentId ==
                            assessmentId)
                .OrderByDescending(
                    item =>
                        item.LinkedAtUtc)
                .ThenBy(
                    item =>
                        item.Id)
                .ToArrayAsync(
                    cancellationToken);

        var artifactIds =
            associations
                .Select(
                    association =>
                        association.ArtifactId)
                .Distinct()
                .ToArray();

        var artifactNames =
            artifactIds.Length == 0
                ? new Dictionary<Guid, string>()
                : await _db.Artifacts
                    .AsNoTracking()
                    .Where(
                        artifact =>
                            artifactIds.Contains(
                                artifact.Id))
                    .ToDictionaryAsync(
                        artifact =>
                            artifact.Id,
                        artifact =>
                            artifact.Name,
                        cancellationToken);

        var artifactResults =
            associations
                .Where(
                    association =>
                        association.ArtifactVersionId
                            .HasValue)
                .Select(
                    association =>
                        new ArtifactEvidenceRequestArtifactResult(
                            association.Id,
                            association.ArtifactId,
                            association
                                .ArtifactVersionId!
                                .Value,
                            association
                                .ArtifactOwnerOrganizationId,
                            association
                                .ArtifactSourceDataInstanceId,
                            association
                                .OwnershipKindSnapshot,
                            artifactNames
                                .GetValueOrDefault(
                                    association.ArtifactId,
                                    "Artifact"),
                            association.LinkedAtUtc))
                .ToArray();

        return new(
            request.Id,
            request.RequestNumber,
            request.AssessmentId,
            request.TargetOrganizationId,
            request.ArtifactDefinitionOwnerOrganizationId,
            request.ArtifactDefinitionId,
            request.ArtifactDefinitionVersionId,
            request.RequirementNodeId,
            request.Title,
            request.EvidenceNeeded,
            request.Description,
            request.FrameworkSnapshot,
            request.RequirementSnapshot,
            request.ExpectedFormat,
            request.CollectionMethod,
            request.RequestedByUserId,
            request.ActorOrganizationId,
            request.RecipientOrganizationId,
            request.AssignedToUserId,
            request.Priority,
            request.RequestedAtUtc,
            request.DueAtUtc,
            request.Status,
            request.Notes,
            request.ResolvedAtUtc,
            request.UpdatedAtUtc,
            objectives,
            artifactResults,
            request.ConcurrencyToken);
    }

    private static ArtifactEvidenceRequestItemResult
        ToItemResult(
            ArtifactEvidenceRequest request,
            int objectiveCount,
            int artifactCount)
    {
        return new(
            request.Id,
            request.RequestNumber,
            request.AssessmentId,
            request.TargetOrganizationId,
            request.ArtifactDefinitionOwnerOrganizationId,
            request.ArtifactDefinitionId,
            request.ArtifactDefinitionVersionId,
            request.RequirementNodeId,
            request.Title,
            request.EvidenceNeeded,
            request.FrameworkSnapshot,
            request.RequirementSnapshot,
            request.RequestedByUserId,
            request.RecipientOrganizationId,
            request.AssignedToUserId,
            request.Priority,
            request.RequestedAtUtc,
            request.DueAtUtc,
            request.Status,
            request.ResolvedAtUtc,
            request.UpdatedAtUtc,
            objectiveCount,
            artifactCount,
            request.ConcurrencyToken);
    }

    private void AddAudit(
        Guid targetOrganizationId,
        DefinitionActorContext actor,
        string eventType,
        Guid assessmentId,
        Guid evidenceRequestId,
        Guid? artifactId,
        Guid? artifactVersionId,
        object details,
        DateTime occurredAtUtc)
    {
        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    EventType =
                        eventType,

                    AssessmentId =
                        assessmentId,

                    ArtifactId =
                        artifactId,

                    ArtifactVersionId =
                        artifactVersionId,

                    UserId =
                        actor.UserId!.Value,

                    ActorOrganizationId =
                        actor.ActorOrganizationId!.Value,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        actor.AccessPath!,

                    Designation =
                        actor.Designation,

                    AccessGrantId =
                        actor.AccessGrantId,

                    DetailsJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                EvidenceRequestId =
                                    evidenceRequestId,
                                Details =
                                    details
                            }),

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException exception)
        {
            throw Conflict(
                "artifact.evidence_request.persistence_concurrency",
                "Evidence Request state changed concurrently.",
                exception);
        }
        catch (DbUpdateException exception)
        {
            throw Conflict(
                "artifact.evidence_request.persistence_conflict",
                "Evidence Request state violated a persistence constraint.",
                exception);
        }
    }

    private static void Touch(
        ArtifactEvidenceRequest request,
        DateTime now)
    {
        request.UpdatedAtUtc =
            now;

        request.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static bool IsTerminalStatus(
        string status)
    {
        return
            string.Equals(
                status,
                ArtifactEvidenceRequestStatuses.Accepted,
                StringComparison.Ordinal) ||
            string.Equals(
                status,
                ArtifactEvidenceRequestStatuses.Cancelled,
                StringComparison.Ordinal) ||
            string.Equals(
                status,
                ArtifactEvidenceRequestStatuses.NotApplicable,
                StringComparison.Ordinal);
    }

    private static void EnsureRequestNotTerminal(
        ArtifactEvidenceRequest request)
    {
        if (IsTerminalStatus(request.Status))
        {
            throw Conflict(
                "artifact.evidence_request.terminal",
                "Terminal Evidence Requests cannot be modified.");
        }
    }

    private static bool IsRequirementType(
        string canonicalType)
    {
        return
            string.Equals(
                canonicalType,
                "Requirement",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                canonicalType,
                "Control",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                canonicalType,
                "Practice",
                StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildFrameworkSnapshot(
        RequestAssessmentScope assessment)
    {
        return string.Join(
            " · ",
            new[]
            {
                assessment.Framework,
                assessment.Level,
                assessment.Revision
            }
            .Where(
                value =>
                    !string.IsNullOrWhiteSpace(
                        value))
            .Select(
                value =>
                    value.Trim()));
    }

    private static string? ClampSnapshot(
        string? value,
        int maximumLength)
    {
        var normalized =
            Normalize(
                value);

        if (normalized is null)
        {
            return null;
        }

        return normalized.Length <=
            maximumLength
                ? normalized
                : normalized[..maximumLength];
    }

    private static string NormalizeRequired(
        string? value,
        int maximumLength,
        string requiredCode,
        string lengthCode,
        string requiredMessage,
        string lengthMessage)
    {
        var normalized =
            Normalize(
                value);

        if (normalized is null)
        {
            throw Validation(
                requiredCode,
                requiredMessage);
        }

        if (normalized.Length > maximumLength)
        {
            throw Validation(
                lengthCode,
                lengthMessage);
        }

        return normalized;
    }

    private static string? NormalizeBounded(
        string? value,
        int maximumLength,
        string code,
        string message)
    {
        var normalized =
            Normalize(
                value);

        if (
            normalized is not null &&
            normalized.Length >
                maximumLength
        )
        {
            throw Validation(
                code,
                message);
        }

        return normalized;
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(
            value)
                ? null
                : value.Trim();
    }

    private static DateTime? NormalizeUtc(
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

    private static string Canonicalize(
        string? value,
        IReadOnlySet<string> allowed,
        string code,
        string message)
    {
        var normalized =
            Normalize(
                value);

        if (normalized is null)
        {
            throw Validation(
                code,
                message);
        }

        var canonical =
            allowed.FirstOrDefault(
                candidate =>
                    string.Equals(
                        candidate,
                        normalized,
                        StringComparison.OrdinalIgnoreCase));

        return
            canonical ??
            throw Validation(
                code,
                message);
    }

    private static IReadOnlyList<string>
        CanonicalizeMany(
            IReadOnlyList<string>? values,
            IReadOnlySet<string> allowed,
            string code,
            string message)
    {
        if (
            values is null ||
            values.Count == 0
        )
        {
            return Array.Empty<string>();
        }

        return values
            .Select(
                value =>
                    Canonicalize(
                        value,
                        allowed,
                        code,
                        message))
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static void ValidateTargetOrganization(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence_request.target_required",
                "Target Organization identifier is required.");
        }
    }

    private static void ValidateIdentity(
        Guid targetOrganizationId,
        Guid assessmentId,
        Guid evidenceRequestId)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (
            assessmentId == Guid.Empty ||
            evidenceRequestId == Guid.Empty
        )
        {
            throw Validation(
                "artifact.evidence_request.identity_required",
                "Assessment and Evidence Request identifiers are required.");
        }
    }

    private static void ValidateMutationIdentity(
        Guid targetOrganizationId,
        Guid assessmentId,
        Guid evidenceRequestId,
        Guid expectedConcurrencyToken,
        DefinitionActorContext actor)
    {
        ValidateIdentity(
            targetOrganizationId,
            assessmentId,
            evidenceRequestId);

        ValidateActor(
            actor);

        if (expectedConcurrencyToken == Guid.Empty)
        {
            throw Validation(
                "artifact.evidence_request.concurrency_required",
                "Expected Evidence Request concurrency token is required.");
        }
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value ==
                Guid.Empty ||
            !actor.ActorOrganizationId.HasValue ||
            actor.ActorOrganizationId.Value ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                actor.AccessPath)
        )
        {
            throw Validation(
                "artifact.evidence_request.actor_invalid",
                "Evidence Request mutations require an attributed actor security context.");
        }
    }

    private static void ValidateOptionalIdentity(
        Guid? value,
        string code,
        string message)
    {
        if (
            value.HasValue &&
            value.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                code,
                message);
        }
    }

    private static ArtifactEvidenceRequestTenantException
        Validation(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status400BadRequest,
            code,
            message);
    }

    private static ArtifactEvidenceRequestTenantException
        NotFound(
            string code,
            string message)
    {
        return new(
            StatusCodes.Status404NotFound,
            code,
            message);
    }

    private static ArtifactEvidenceRequestTenantException
        Conflict(
            string code,
            string message,
            Exception? innerException = null)
    {
        return new(
            StatusCodes.Status409Conflict,
            code,
            message,
            innerException);
    }

    private sealed record RequestAssessmentScope(
        Guid Id,
        string Framework,
        string Level,
        string Revision,
        bool IsFinalized);

    private sealed record RequestNodeScope(
        Guid Id,
        string Code,
        string Title,
        string CanonicalType,
        bool IsAssessable,
        Guid? ParentAssessmentNodeId);

    private sealed record RequestRequirementScope(
        Guid Id,
        string Code,
        string Title);

    private sealed record RequestObjectiveScope(
        Guid Id,
        string Code,
        string Title,
        Guid? ParentAssessmentNodeId);

    private sealed record RequestResolvedScope(
        RequestRequirementScope? Requirement,
        IReadOnlyList<RequestObjectiveScope>
            Objectives);
}
