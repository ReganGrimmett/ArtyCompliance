using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class OrganizationArtifactPublicationTenantService
{
    private const int MaximumHistoryItems =
        500;

    private readonly TenantDbContext _db;

    public OrganizationArtifactPublicationTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        OrganizationArtifactPublicationStateResult>
        GetPublicationAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken = default)
    {
        var artifact =
            await RequireArtifactForReadAsync(
                targetOrganizationId,
                artifactId,
                cancellationToken);

        var revisions =
            await _db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .Where(
                    revision =>
                        revision.TargetOrganizationId ==
                            targetOrganizationId &&
                        revision.ArtifactId ==
                            artifact.Id)
                .OrderByDescending(
                    revision =>
                        revision.VersionNumber)
                .ToArrayAsync(
                    cancellationToken);

        return PublicationState(
            artifact,
            revisions);
    }

    public async Task<
        IReadOnlyList<
            OrganizationArtifactPublicationRevisionResult>>
        ListRevisionsAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken = default)
    {
        var artifact =
            await RequireArtifactForReadAsync(
                targetOrganizationId,
                artifactId,
                cancellationToken);

        var revisions =
            await _db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .Where(
                    revision =>
                        revision.TargetOrganizationId ==
                            targetOrganizationId &&
                        revision.ArtifactId ==
                            artifact.Id)
                .OrderByDescending(
                    revision =>
                        revision.VersionNumber)
                .ThenByDescending(
                    revision =>
                        revision.PublishedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        var currentApprovedId =
            revisions
                .Where(
                    revision =>
                        string.Equals(
                            revision.ReviewState,
                            OrganizationArtifactPublicationStates
                                .Approved,
                            StringComparison.Ordinal))
                .OrderByDescending(
                    revision =>
                        revision.VersionNumber)
                .Select(
                    revision =>
                        (Guid?)revision.Id)
                .FirstOrDefault();

        return revisions
            .Select(
                revision =>
                    RevisionResult(
                        revision,
                        currentApprovedId))
            .ToArray();
    }

    public async Task<
        OrganizationArtifactPublicationMutationResult>
        PublishAsync(
            PublishOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await RequireArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                cancellationToken);

        EnsureConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                artifact.PublicationState,
                OrganizationArtifactPublicationStates
                    .PendingApproval,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artifact.publication.pending_exists",
                "This Artifact already has a published version pending approval.");
        }

        var pendingExists =
            await _db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .AnyAsync(
                    revision =>
                        revision.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        revision.ArtifactId ==
                            artifact.Id &&
                        revision.ReviewState ==
                            OrganizationArtifactPublicationStates
                                .PendingApproval,
                    cancellationToken);

        if (pendingExists)
        {
            throw Conflict(
                "artifact.publication.pending_exists",
                "This Artifact already has a published version pending approval.");
        }

        var comment =
            Normalize(
                command.Comment);

        ValidateLength(
            comment,
            4000,
            "Publication comment");

        var snapshotJson =
            await BuildSnapshotJsonAsync(
                command.TargetOrganizationId,
                artifact,
                cancellationToken);

        var fingerprint =
            Fingerprint(
                snapshotJson);

        var revisions =
            await _db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .Where(
                    revision =>
                        revision.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        revision.ArtifactId ==
                            artifact.Id)
                .OrderByDescending(
                    revision =>
                        revision.VersionNumber)
                .ToArrayAsync(
                    cancellationToken);

        var latestRevision =
            revisions.FirstOrDefault();

        if (
            latestRevision is not null &&
            string.Equals(
                latestRevision.ContentFingerprint,
                fingerprint,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artifact.publication.no_changes",
                "The working Artifact matches the most recently published version. Make a governed change before publishing another version.");
        }

        var changeSummary =
            BuildPublicationChangeSummary(
                latestRevision?.SnapshotJson,
                snapshotJson);

        var currentApproved =
            revisions
                .FirstOrDefault(
                    revision =>
                        string.Equals(
                            revision.ReviewState,
                            OrganizationArtifactPublicationStates
                                .Approved,
                            StringComparison.Ordinal));

        var versionNumber =
            revisions.Length == 0
                ? 1
                : checked(
                    revisions.Max(
                        revision =>
                            revision.VersionNumber) +
                    1);

        var now =
            DateTime.UtcNow;

        var userId =
            command.Actor.UserId!.Value;

        var actorOrganizationId =
            command.Actor.ActorOrganizationId!.Value;

        var revision =
            new OrganizationArtifactPublicationRevision
            {
                Id =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    command.TargetOrganizationId,

                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    versionNumber,

                ReviewState =
                    OrganizationArtifactPublicationStates
                        .PendingApproval,

                BaseApprovedRevisionId =
                    currentApproved?.Id,

                SnapshotJson =
                    snapshotJson,

                ContentFingerprint =
                    fingerprint,

                ChangeSummary =
                    changeSummary,

                PublishedByUserId =
                    userId,

                ActorOrganizationId =
                    actorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath!,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                PublishedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.Set<
                OrganizationArtifactPublicationRevision>()
            .Add(
                revision);

        artifact.PublicationState =
            OrganizationArtifactPublicationStates
                .PendingApproval;

        TouchArtifact(
            artifact,
            now);

        AddAudit(
            command.TargetOrganizationId,
            artifact,
            command.Actor,
            "artifact.publication.published",
            new
            {
                RevisionId =
                    revision.Id,

                VersionNumber =
                    revision.VersionNumber,

                BaseApprovedRevisionId =
                    revision.BaseApprovedRevisionId,

                PublicationComment =
                    comment,

                ChangeSummary =
                    revision.ChangeSummary,

                revision.ContentFingerprint
            },
            now);

        await SaveAsync(
            cancellationToken);

        return new(
            artifact.Id,
            revision.Id,
            revision.VersionNumber,
            artifact.PublicationState,
            artifact.ConcurrencyToken);
    }

    public async Task<
        OrganizationArtifactPublicationMutationResult>
        ReviewAsync(
            ReviewOrganizationArtifactPublicationCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        if (
            command.RevisionId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.publication.revision_required",
                "Published Artifact version identifier is required.");
        }

        if (
            !string.Equals(
                command.TargetState,
                OrganizationArtifactPublicationStates
                    .Approved,
                StringComparison.Ordinal) &&
            !string.Equals(
                command.TargetState,
                OrganizationArtifactPublicationStates
                    .ChangesRequested,
                StringComparison.Ordinal) &&
            !string.Equals(
                command.TargetState,
                OrganizationArtifactPublicationStates
                    .Declined,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.publication.review_state_invalid",
                "Published Artifact version review state is invalid.");
        }

        var reason =
            NormalizeRequired(
                command.Reason,
                "artifact.publication.review_reason_required",
                "Approval, change requests, and declines require a review comment.");

        ValidateLength(
            reason,
            4000,
            "Publication review comment");

        var artifact =
            await RequireArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                cancellationToken);

        EnsureConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        if (
            !string.Equals(
                artifact.PublicationState,
                OrganizationArtifactPublicationStates
                    .PendingApproval,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artifact.publication.not_pending",
                "The Artifact does not currently have a version pending approval.");
        }

        var revision =
            await _db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.RevisionId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ArtifactId ==
                            artifact.Id,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.publication.revision_not_found",
                "Published Artifact version was not found in the target Organization.");

        if (
            !string.Equals(
                revision.ReviewState,
                OrganizationArtifactPublicationStates
                    .PendingApproval,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artifact.publication.revision_already_reviewed",
                "This published Artifact version has already received a review disposition.");
        }

        var newerPending =
            await _db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ArtifactId ==
                            artifact.Id &&
                        value.VersionNumber >
                            revision.VersionNumber &&
                        value.ReviewState ==
                            OrganizationArtifactPublicationStates
                                .PendingApproval,
                    cancellationToken);

        if (newerPending)
        {
            throw Conflict(
                "artifact.publication.revision_superseded",
                "A newer Artifact publication is pending review.");
        }

        var now =
            DateTime.UtcNow;

        revision.ReviewState =
            command.TargetState;

        revision.ReviewedByUserId =
            command.Actor.UserId!.Value;

        revision.ReviewedAtUtc =
            now;

        revision.ReviewComment =
            reason;

        revision.ConcurrencyToken =
            Guid.NewGuid();

        artifact.PublicationState =
            command.TargetState;

        TouchArtifact(
            artifact,
            now);

        var eventType =
            command.TargetState switch
            {
                OrganizationArtifactPublicationStates
                    .Approved =>
                    "artifact.publication.approved",

                OrganizationArtifactPublicationStates
                    .ChangesRequested =>
                    "artifact.publication.changes_requested",

                _ =>
                    "artifact.publication.declined"
            };

        AddAudit(
            command.TargetOrganizationId,
            artifact,
            command.Actor,
            eventType,
            new
            {
                RevisionId =
                    revision.Id,

                VersionNumber =
                    revision.VersionNumber,

                ReviewState =
                    revision.ReviewState,

                ReviewComment =
                    reason,

                revision.ContentFingerprint
            },
            now);

        await SaveAsync(
            cancellationToken);

        return new(
            artifact.Id,
            revision.Id,
            revision.VersionNumber,
            artifact.PublicationState,
            artifact.ConcurrencyToken);
    }

    public async Task<
        IReadOnlyList<
            OrganizationArtifactHistoryResult>>
        ListHistoryAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken = default)
    {
        var artifact =
            await RequireArtifactForReadAsync(
                targetOrganizationId,
                artifactId,
                cancellationToken);

        var events =
            await _db
                .Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .AsNoTracking()
                .Where(
                    audit =>
                        audit.TargetOrganizationId ==
                            targetOrganizationId &&
                        audit.ArtifactId ==
                            artifact.Id)
                .OrderByDescending(
                    audit =>
                        audit.OccurredAtUtc)
                .ThenByDescending(
                    audit =>
                        audit.Id)
                .Take(
                    MaximumHistoryItems)
                .ToArrayAsync(
                    cancellationToken);

        return events
            .Select(
                audit =>
                    BuildHistory(
                        artifact.Name,
                        audit))
            .ToArray();
    }

    private async Task<string>
        BuildSnapshotJsonAsync(
            Guid targetOrganizationId,
            Artifact artifact,
            CancellationToken cancellationToken)
    {
        var detail =
            await new
                OrganizationArtifactTenantService(
                    _db)
                .GetAsync(
                    targetOrganizationId,
                    artifact.Id,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.publication.artifact_not_found",
                "Artifact disappeared while building its publication snapshot.");

        object? configuration =
            detail.Configuration is null
                ? null
                : new
                {
                    detail.Configuration
                        .ExpectedFileNamePattern,

                    ExpectedFileExtensions =
                        detail.Configuration
                            .ExpectedFileExtensions
                            .OrderBy(
                                value =>
                                    value,
                                StringComparer.OrdinalIgnoreCase)
                            .ToArray(),

                    detail.Configuration
                        .CollectionInstructions,

                    detail.Configuration
                        .ReviewerGuidance,

                    detail.Configuration
                        .ArtimationDefinitionId,

                    detail.Configuration
                        .ArtimationVersionId,

                    detail.Configuration
                        .IntegrationConnectionId,

                    detail.Configuration
                        .ScheduleExpression,

                    detail.Configuration
                        .AutomationConfigurationJson
                };

        var mappings =
            (
                detail.ObjectiveMappings ??
                Array.Empty<
                    OrganizationArtifactObjectiveMappingResult>()
            )
            .OrderBy(
                mapping =>
                    mapping.FrameworkVersionId)
            .ThenBy(
                mapping =>
                    mapping.LogicalNodeId)
            .Select(
                mapping =>
                    new
                    {
                        mapping.FrameworkId,
                        mapping.FrameworkVersionId,
                        mapping.FrameworkNodeId,
                        mapping.LogicalNodeId,
                        mapping.ObjectiveCode,
                        mapping.ObjectiveTitle,
                        mapping.ControlCode,
                        mapping.ControlTitle,
                        mapping.DomainTitle,
                        mapping.MappingRationale
                    })
            .ToArray();

        var applicability =
            (
                detail.Applicability ??
                Array.Empty<
                    OrganizationArtifactApplicabilitySelectionResult>()
            )
            .OrderBy(
                selection =>
                    selection.StableKey,
                StringComparer.OrdinalIgnoreCase)
            .Select(
                selection =>
                    new
                    {
                        selection.DefinitionId,
                        selection.StableKey,
                        selection.Name,
                        selection.SelectionMode,

                        Values =
                            selection.Values
                                .OrderBy(
                                    value =>
                                        value.StableKey,
                                    StringComparer.OrdinalIgnoreCase)
                                .Select(
                                    value =>
                                        new
                                        {
                                            value.ValueId,
                                            value.StableKey,
                                            value.Name
                                        })
                                .ToArray()
                    })
            .ToArray();

        var snapshot =
            new
            {
                Artifact =
                    new
                    {
                        artifact.Name,
                        artifact.Description,
                        artifact.ArtifactType,
                        artifact.CollectionMethod,
                        artifact.SourceType,
                        artifact.SourceSystem,
                        artifact.ArtifactDefinitionId,
                        artifact.ArtifactDefinitionVersionId,
                        artifact.MetadataJson,
                        artifact.ProvenanceJson
                    },

                RichText =
                    detail.RichText,

                Configuration =
                    configuration,

                Applicability =
                    applicability,

                ObjectiveMappings =
                    mappings
            };

        return JsonSerializer.Serialize(
            snapshot);
    }

    private static string
        BuildPublicationChangeSummary(
            string? previousSnapshotJson,
            string currentSnapshotJson)
    {
        if (
            string.IsNullOrWhiteSpace(
                previousSnapshotJson))
        {
            return "Initial governed Artifact publication.";
        }

        try
        {
            using var previousDocument =
                JsonDocument.Parse(
                    previousSnapshotJson);

            using var currentDocument =
                JsonDocument.Parse(
                    currentSnapshotJson);

            var previous =
                previousDocument.RootElement;

            var current =
                currentDocument.RootElement;

            var changed =
                new List<string>();

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "Name",
                "name");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "Description",
                "description");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "ArtifactType",
                "Artifact type");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "CollectionMethod",
                "collection method");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "SourceType",
                "source type");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "SourceSystem",
                "source system");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "ArtifactDefinitionId",
                "Artifact Definition");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "ArtifactDefinitionVersionId",
                "Artifact Definition version");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "MetadataJson",
                "metadata");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "Artifact",
                "ProvenanceJson",
                "provenance");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "RichText",
                "Description",
                "rich-text description");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "RichText",
                "CollectionInstructions",
                "collection instructions");

            AddNestedPropertyChange(
                changed,
                previous,
                current,
                "RichText",
                "ReviewerGuidance",
                "reviewer guidance");

            AddTopLevelSectionChange(
                changed,
                previous,
                current,
                "Configuration",
                "collection configuration");

            AddTopLevelSectionChange(
                changed,
                previous,
                current,
                "Applicability",
                "applicability");

            AddTopLevelSectionChange(
                changed,
                previous,
                current,
                "ObjectiveMappings",
                "Objective mappings");

            var unique =
                changed
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .ToArray();

            if (unique.Length == 0)
            {
                return "Governed Artifact content changed.";
            }

            return
                $"Changed {string.Join(", ", unique)}.";
        }
        catch (JsonException)
        {
            /*
             * Never prevent publication merely because a historical
             * snapshot cannot be summarized. The immutable snapshot
             * and fingerprint remain authoritative.
             */
            return "Governed Artifact content changed.";
        }
    }

    private static void AddNestedPropertyChange(
        ICollection<string> changed,
        JsonElement previous,
        JsonElement current,
        string sectionName,
        string propertyName,
        string displayName)
    {
        var previousValue =
            ReadNestedRawText(
                previous,
                sectionName,
                propertyName);

        var currentValue =
            ReadNestedRawText(
                current,
                sectionName,
                propertyName);

        if (
            !string.Equals(
                previousValue,
                currentValue,
                StringComparison.Ordinal))
        {
            changed.Add(
                displayName);
        }
    }

    private static void AddTopLevelSectionChange(
        ICollection<string> changed,
        JsonElement previous,
        JsonElement current,
        string propertyName,
        string displayName)
    {
        var previousValue =
            previous.TryGetProperty(
                propertyName,
                out var previousProperty)
                ? previousProperty.GetRawText()
                : null;

        var currentValue =
            current.TryGetProperty(
                propertyName,
                out var currentProperty)
                ? currentProperty.GetRawText()
                : null;

        if (
            !string.Equals(
                previousValue,
                currentValue,
                StringComparison.Ordinal))
        {
            changed.Add(
                displayName);
        }
    }

    private static string? ReadNestedRawText(
        JsonElement root,
        string sectionName,
        string propertyName)
    {
        if (
            !root.TryGetProperty(
                sectionName,
                out var section) ||
            section.ValueKind !=
                JsonValueKind.Object ||
            !section.TryGetProperty(
                propertyName,
                out var property))
        {
            return null;
        }

        return property.GetRawText();
    }
    private static string Fingerprint(
        string snapshotJson)
    {
        var bytes =
            Encoding.UTF8.GetBytes(
                snapshotJson);

        return Convert
            .ToHexString(
                SHA256.HashData(
                    bytes))
            .ToLowerInvariant();
    }

    private static
        OrganizationArtifactPublicationStateResult
        PublicationState(
            Artifact artifact,
            IReadOnlyList<
                OrganizationArtifactPublicationRevision>
                revisions)
    {
        var currentApproved =
            revisions
                .Where(
                    revision =>
                        string.Equals(
                            revision.ReviewState,
                            OrganizationArtifactPublicationStates
                                .Approved,
                            StringComparison.Ordinal))
                .OrderByDescending(
                    revision =>
                        revision.VersionNumber)
                .FirstOrDefault();

        var pending =
            revisions
                .Where(
                    revision =>
                        string.Equals(
                            revision.ReviewState,
                            OrganizationArtifactPublicationStates
                                .PendingApproval,
                            StringComparison.Ordinal))
                .OrderByDescending(
                    revision =>
                        revision.VersionNumber)
                .FirstOrDefault();

        var state =
            OrganizationArtifactPublicationStates.All
                .Contains(
                    artifact.PublicationState)
                ? artifact.PublicationState
                : OrganizationArtifactPublicationStates
                    .Draft;

        return new(
            artifact.Id,
            state,
            string.Equals(
                state,
                OrganizationArtifactPublicationStates.Draft,
                StringComparison.Ordinal),
            currentApproved?.Id,
            currentApproved?.VersionNumber,
            pending?.Id,
            pending?.VersionNumber);
    }

    private static
        OrganizationArtifactPublicationRevisionResult
        RevisionResult(
            OrganizationArtifactPublicationRevision
                revision,
            Guid? currentApprovedId)
    {
        return new(
            revision.Id,
            revision.ArtifactId,
            revision.VersionNumber,
            revision.ReviewState,
            revision.ContentFingerprint,
            revision.ChangeSummary,
            revision.BaseApprovedRevisionId,
            revision.PublishedByUserId,
            null,
            revision.PublishedAtUtc,
            revision.ReviewedByUserId,
            null,
            revision.ReviewedAtUtc,
            revision.ReviewComment,
            currentApprovedId ==
                revision.Id,
            string.Equals(
                revision.ReviewState,
                OrganizationArtifactPublicationStates
                    .PendingApproval,
                StringComparison.Ordinal),
            revision.ConcurrencyToken);
    }

    private static OrganizationArtifactHistoryResult
        BuildHistory(
            string artifactName,
            ArtifactEvidenceGovernanceAuditEvent audit)
    {
        var activityType =
            "Artifact";

        var action =
            "Artifact Activity";

        var details =
            $"{artifactName} activity was recorded.";

        int? publicationVersionNumber =
            null;

        try
        {
            using var document =
                JsonDocument.Parse(
                    string.IsNullOrWhiteSpace(
                        audit.DetailsJson)
                        ? "{}"
                        : audit.DetailsJson);

            var root =
                document.RootElement;

            publicationVersionNumber =
                ReadInt(
                    root,
                    "VersionNumber");

            switch (audit.EventType)
            {
                case "artifact.organization.updated":
                    activityType =
                        "Artifact";

                    action =
                        "Artifact Updated";

                    details =
                        DescribeArtifactUpdate(
                            artifactName,
                            root);

                    break;

                case "artifact.objective_mapping.added":
                    activityType =
                        "Control Mapping";

                    action =
                        "Objective Mapping Added";

                    var addedCodes =
                        ReadAddedObjectiveCodes(
                            root);

                    details =
                        addedCodes.Count == 0
                            ? $"Objective mappings were added to {artifactName}."
                            : addedCodes.Count == 1
                                ? $"{addedCodes[0]} was mapped to {artifactName}."
                                : $"{addedCodes.Count} Objectives were mapped to {artifactName}: {string.Join(", ", addedCodes)}.";

                    break;

                case "artifact.objective_mapping.rationale_updated":
                    activityType =
                        "Control Mapping";

                    action =
                        "Mapping Rationale Updated";

                    var rationaleCode =
                        ReadString(
                            root,
                            "ObjectiveCode");

                    details =
                        string.IsNullOrWhiteSpace(
                            rationaleCode)
                            ? $"An Objective mapping rationale was updated for {artifactName}."
                            : $"The mapping rationale for {rationaleCode} was updated.";

                    break;

                case "artifact.objective_mapping.removed":
                    activityType =
                        "Control Mapping";

                    action =
                        "Objective Mapping Removed";

                    var removedCode =
                        ReadString(
                            root,
                            "ObjectiveCode");

                    details =
                        string.IsNullOrWhiteSpace(
                            removedCode)
                            ? $"An Objective mapping was removed from {artifactName}."
                            : $"{removedCode} was removed from {artifactName}.";

                    break;

                case "artifact.applicability.replaced":
                    activityType =
                        "Applicability";

                    action =
                        "Applicability Updated";

                    details =
                        $"Applicability selections for {artifactName} were updated.";

                    break;

                case "artifact.assessment.linked":
                    activityType =
                        "Relationship";

                    action =
                        "Assessment Linked";

                    details =
                        $"{artifactName} was linked to an Assessment.";

                    break;

                case "artifact.organization.archived":
                    activityType =
                        "Lifecycle";

                    action =
                        "Artifact Archived";

                    details =
                        $"{artifactName} was archived.";

                    break;

                case "artifact.organization.restored":
                    activityType =
                        "Lifecycle";

                    action =
                        "Artifact Restored";

                    details =
                        $"{artifactName} was restored from the archive.";

                    break;

                case "artifact.organization.deleted":
                    activityType =
                        "Lifecycle";

                    action =
                        "Artifact Deleted";

                    details =
                        $"{artifactName} was moved to recoverable deletion.";

                    break;

                case "artifact.organization.deleted_restored":
                    activityType =
                        "Lifecycle";

                    action =
                        "Artifact Restored";

                    details =
                        $"{artifactName} was restored from recoverable deletion.";

                    break;

                case "artifact.organization.duplicated":
                    activityType =
                        "Artifact";

                    action =
                        "Artifact Duplicated";

                    var sourceName =
                        ReadString(
                            root,
                            "SourceArtifactName");

                    details =
                        string.IsNullOrWhiteSpace(
                            sourceName)
                            ? $"{artifactName} was created by duplicating another Artifact."
                            : $"{artifactName} was created from {sourceName}.";

                    break;

                case "artifact.publication.published":
                    activityType =
                        "Version";

                    action =
                        "Artifact Version Published";

                    var publicationChangeSummary =
                        ReadString(
                            root,
                            "ChangeSummary");

                    details =
                        publicationVersionNumber
                            .HasValue
                            ? $"{artifactName} v{publicationVersionNumber.Value} was published for approval."
                            : $"{artifactName} was published for approval.";

                    if (
                        !string.IsNullOrWhiteSpace(
                            publicationChangeSummary))
                    {
                        details =
                            $"{details} {publicationChangeSummary}";
                    }

                    break;

                case "artifact.publication.approved":
                    activityType =
                        "Review";

                    action =
                        "Artifact Version Approved";

                    details =
                        publicationVersionNumber
                            .HasValue
                            ? $"{artifactName} v{publicationVersionNumber.Value} was approved."
                            : $"{artifactName} was approved.";

                    break;

                case "artifact.publication.changes_requested":
                    activityType =
                        "Review";

                    action =
                        "Changes Requested";

                    details =
                        publicationVersionNumber
                            .HasValue
                            ? $"Changes were requested for {artifactName} v{publicationVersionNumber.Value}."
                            : $"Changes were requested for {artifactName}.";

                    break;

                case "artifact.publication.declined":
                    activityType =
                        "Review";

                    action =
                        "Artifact Version Declined";

                    details =
                        publicationVersionNumber
                            .HasValue
                            ? $"{artifactName} v{publicationVersionNumber.Value} was declined."
                            : $"{artifactName} was declined.";

                    break;

                case "artifact.organization.state_changed":
                    activityType =
                        "Lifecycle";

                    action =
                        "Artifact Lifecycle Updated";

                    var previousState =
                        ReadString(
                            root,
                            "PreviousState");

                    var targetState =
                        ReadString(
                            root,
                            "TargetState");

                    details =
                        !string.IsNullOrWhiteSpace(
                            previousState) &&
                        !string.IsNullOrWhiteSpace(
                            targetState)
                            ? $"{artifactName} changed from {previousState} to {targetState}."
                            : $"{artifactName} lifecycle state was updated.";

                    break;

                default:
                    activityType =
                        HumanizeEventCategory(
                            audit.EventType);

                    action =
                        HumanizeEventType(
                            audit.EventType);

                    details =
                        $"{action} was recorded for {artifactName}.";

                    break;
            }
        }
        catch (JsonException)
        {
            action =
                HumanizeEventType(
                    audit.EventType);

            details =
                $"{action} was recorded for {artifactName}.";
        }

        var source =
            HumanizeAccessPath(
                audit.AccessPath);

        return new(
            audit.Id,
            activityType,
            action,
            details,
            audit.UserId,
            null,
            audit.ActorOrganizationId,
            audit.AccessPath,
            audit.Designation,
            audit.OccurredAtUtc,
            audit.ArtifactVersionId,
            publicationVersionNumber,
            source,
            string.IsNullOrWhiteSpace(
                audit.DetailsJson)
                ? "{}"
                : audit.DetailsJson);
    }

    private static string
        DescribeArtifactUpdate(
            string artifactName,
            JsonElement root)
    {
        var changed =
            new List<string>();

        if (
            root.TryGetProperty(
                "Previous",
                out var previous) &&
            root.TryGetProperty(
                "Current",
                out var current)
        )
        {
            AddChangedField(
                changed,
                previous,
                current,
                "Name",
                "name");

            AddChangedField(
                changed,
                previous,
                current,
                "Description",
                "description");

            AddChangedField(
                changed,
                previous,
                current,
                "ArtifactType",
                "type");

            AddChangedField(
                changed,
                previous,
                current,
                "CollectionMethod",
                "collection method");

            AddChangedField(
                changed,
                previous,
                current,
                "SourceType",
                "source type");

            AddChangedField(
                changed,
                previous,
                current,
                "SourceSystem",
                "source system");
        }

        if (
            ReadBoolean(
                root,
                "ConfigurationChanged"))
        {
            changed.Add(
                "collection configuration");
        }

        if (
            ReadBoolean(
                root,
                "RichTextChanged"))
        {
            changed.Add(
                "rich-text content");
        }

        return changed.Count == 0
            ? $"{artifactName} was updated."
            : $"{artifactName} was updated: {string.Join(", ", changed.Distinct(StringComparer.OrdinalIgnoreCase))}.";
    }

    private static void AddChangedField(
        ICollection<string> changed,
        JsonElement previous,
        JsonElement current,
        string propertyName,
        string displayName)
    {
        var previousValue =
            previous.TryGetProperty(
                propertyName,
                out var previousProperty)
                ? previousProperty.GetRawText()
                : null;

        var currentValue =
            current.TryGetProperty(
                propertyName,
                out var currentProperty)
                ? currentProperty.GetRawText()
                : null;

        if (
            !string.Equals(
                previousValue,
                currentValue,
                StringComparison.Ordinal))
        {
            changed.Add(
                displayName);
        }
    }

    private static IReadOnlyList<string>
        ReadAddedObjectiveCodes(
            JsonElement root)
    {
        if (
            !root.TryGetProperty(
                "Added",
                out var added) ||
            added.ValueKind !=
                JsonValueKind.Array)
        {
            return Array.Empty<string>();
        }

        return added
            .EnumerateArray()
            .Select(
                item =>
                    ReadString(
                        item,
                        "ObjectiveCode"))
            .Where(
                value =>
                    !string.IsNullOrWhiteSpace(
                        value))
            .Select(
                value =>
                    value!)
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .Take(
                12)
            .ToArray();
    }

    private static string? ReadString(
        JsonElement element,
        string propertyName)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        return property.ValueKind ==
            JsonValueKind.String
                ? property.GetString()
                : property.ToString();
    }

    private static int? ReadInt(
        JsonElement element,
        string propertyName)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property))
        {
            return null;
        }

        return property.TryGetInt32(
                out var value)
            ? value
            : null;
    }

    private static bool ReadBoolean(
        JsonElement element,
        string propertyName)
    {
        return
            element.TryGetProperty(
                propertyName,
                out var property) &&
            (
                property.ValueKind ==
                    JsonValueKind.True ||
                (
                    property.ValueKind ==
                        JsonValueKind.String &&
                    bool.TryParse(
                        property.GetString(),
                        out var parsed) &&
                    parsed
                )
            );
    }

    private static string HumanizeEventCategory(
        string eventType)
    {
        if (
            eventType.Contains(
                "mapping",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Control Mapping";
        }

        if (
            eventType.Contains(
                "assessment",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Relationship";
        }

        if (
            eventType.Contains(
                "publication",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Version";
        }

        if (
            eventType.Contains(
                "archive",
                StringComparison.OrdinalIgnoreCase) ||
            eventType.Contains(
                "delete",
                StringComparison.OrdinalIgnoreCase) ||
            eventType.Contains(
                "restore",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Lifecycle";
        }

        return "Artifact";
    }

    private static string HumanizeEventType(
        string eventType)
    {
        if (string.IsNullOrWhiteSpace(
                eventType))
        {
            return "Artifact Activity";
        }

        var leaf =
            eventType
                .Split(
                    '.',
                    StringSplitOptions
                        .RemoveEmptyEntries)
                .LastOrDefault() ??
            eventType;

        var words =
            leaf.Replace(
                    "_",
                    " ",
                    StringComparison.Ordinal)
                .Split(
                    ' ',
                    StringSplitOptions
                        .RemoveEmptyEntries);

        return string.Join(
            " ",
            words.Select(
                word =>
                    char.ToUpperInvariant(
                        word[0]) +
                    word[1..]));
    }

    private static string HumanizeAccessPath(
        string accessPath)
    {
        return accessPath switch
        {
            "DirectMember" =>
                "Direct Member",

            "ProviderDelegated" =>
                "Provider Delegation",

            "ExternalGrant" =>
                "External Grant",

            _ =>
                string.IsNullOrWhiteSpace(
                    accessPath)
                    ? "Arty"
                    : accessPath
        };
    }

    private async Task<Artifact>
        RequireArtifactForReadAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (artifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.publication.artifact_required",
                "Artifact identifier is required.");
        }

        return
            await _db.Artifacts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    artifact =>
                        artifact.Id ==
                            artifactId &&
                        artifact.OwnerOrganizationId ==
                            targetOrganizationId &&
                        artifact.OwnershipKind ==
                            "Organization" &&
                        !artifact.IsDeleted,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.publication.artifact_not_found",
                "Artifact was not found in the target Organization.");
    }

    private async Task<Artifact>
        RequireArtifactForMutationAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (artifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.publication.artifact_required",
                "Artifact identifier is required.");
        }

        return
            await _db.Artifacts
                .SingleOrDefaultAsync(
                    artifact =>
                        artifact.Id ==
                            artifactId &&
                        artifact.OwnerOrganizationId ==
                            targetOrganizationId &&
                        artifact.OwnershipKind ==
                            "Organization" &&
                        !artifact.IsDeleted &&
                        !artifact.IsArchived,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.publication.artifact_not_found",
                "Active Organization Artifact was not found.");
    }

    private static void ValidateTargetOrganization(
        Guid targetOrganizationId)
    {
        if (
            targetOrganizationId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.publication.target_required",
                "Target Organization identifier is required.");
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
                actor.AccessPath))
        {
            throw Validation(
                "artifact.publication.actor_invalid",
                "Artifact publication requires an attributed user, actor Organization, and access path.");
        }
    }

    private static void EnsureConcurrency(
        Artifact artifact,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            artifact.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw Conflict(
                "artifact.publication.concurrency",
                "Artifact changed concurrently. Refresh it before retrying the publication operation.");
        }
    }

    private static void TouchArtifact(
        Artifact artifact,
        DateTime now)
    {
        artifact.UpdatedAtUtc =
            now;

        artifact.ConcurrencyToken =
            Guid.NewGuid();
    }

    private void AddAudit(
        Guid targetOrganizationId,
        Artifact artifact,
        DefinitionActorContext actor,
        string eventType,
        object details,
        DateTime occurredAtUtc)
    {
        _db.Set<
                ArtifactEvidenceGovernanceAuditEvent>()
            .Add(
                new ArtifactEvidenceGovernanceAuditEvent
                {
                    Id =
                        Guid.NewGuid(),

                    EventType =
                        eventType,

                    AssessmentId =
                        null,

                    ArtifactId =
                        artifact.Id,

                    /*
                     * Publication revisions are intentionally not
                     * ArtifactVersion IDs.
                     */
                    ArtifactVersionId =
                        null,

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
                            details),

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
                "artifact.publication.concurrency",
                "Artifact publication state changed concurrently.",
                exception);
        }
        catch (
            DbUpdateException exception)
        {
            throw Conflict(
                "artifact.publication.persistence_conflict",
                "Artifact publication violated a persistence or single-pending-review constraint.",
                exception);
        }
    }

    private static string?
        Normalize(
            string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)
            ? null
            : value.Trim();
    }

    private static string
        NormalizeRequired(
            string? value,
            string code,
            string message)
    {
        return Normalize(
                value)
            ??
            throw Validation(
                code,
                message);
    }

    private static void ValidateLength(
        string? value,
        int maximumLength,
        string label)
    {
        if (
            value is not null &&
            value.Length >
                maximumLength)
        {
            throw Validation(
                "artifact.publication.value_too_long",
                $"{label} cannot exceed {maximumLength} characters.");
        }
    }

    private static OrganizationArtifactTenantException
        Validation(
            string code,
            string message)
    {
        return new(
            400,
            code,
            message);
    }

    private static OrganizationArtifactTenantException
        NotFound(
            string code,
            string message)
    {
        return new(
            404,
            code,
            message);
    }

    private static OrganizationArtifactTenantException
        Conflict(
            string code,
            string message,
            Exception? innerException = null)
    {
        return new(
            409,
            code,
            message,
            innerException);
    }
}
