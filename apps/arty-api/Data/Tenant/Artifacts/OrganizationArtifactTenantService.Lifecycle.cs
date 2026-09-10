using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    public async Task<OrganizationArtifactDetailResult>
        UpdateAsync(
            UpdateOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await LoadOrganizationArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                includeArchived:
                    false,
                includeDeleted:
                    false,
                cancellationToken);

        EnsureOrganizationArtifactConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        EnsureOrganizationArtifactPublicationMutable(
            artifact);

        var name =
            NormalizeRequired(
                command.Name,
                "artifact.library.name_required",
                "Artifact name is required.");

        ValidateLength(
            name,
            250,
            "Artifact name");

        var description =
            Normalize(
                command.Description);

        ValidateLength(
            description,
            2000,
            "Artifact description");

        var artifactType =
            Normalize(
                command.ArtifactType) ??
            "Evidence";

        ValidateLength(
            artifactType,
            100,
            "Artifact type");

        var collectionMethod =
            NormalizeCollectionMethod(
                command.CollectionMethod);

        var sourceType =
            Normalize(
                command.SourceType) ??
            "Manual";

        ValidateLength(
            sourceType,
            100,
            "Artifact source type");

        var sourceSystem =
            Normalize(
                command.SourceSystem);

        ValidateLength(
            sourceSystem,
            250,
            "Artifact source system");

        var richTextIntent =
            command.RichText is null
                ? null
                : NormalizeOrganizationArtifactRichText(
                    command.RichText);

        if (richTextIntent is not null)
        {
            /*
             * Legacy text is a derived compatibility/search mirror.
             * Structured rich-text JSON remains authoritative.
             */
            description =
                ToLegacyPlainText(
                    richTextIntent.Description,
                    2000);
        }
        await ValidateOrganizationArtifactRichTextAssetsAsync(
            command.TargetOrganizationId,
            artifact.Id,
            richTextIntent,
            cancellationToken);
        await ValidateOrganizationArtifactRichTextCommentAnchorsAsync(
            command.TargetOrganizationId,
            artifact.Id,
            richTextIntent,
            cancellationToken);
        var configurationRequested =
            command.Configuration is not null ||
            command.RichText is not null;

        var configurationIntent =
            command.Configuration is null
                ? null
                : NormalizeCreationConfiguration(
                    command.Configuration);

        var existingConfiguration =
            configurationRequested
                ? await _db
                    .OrganizationArtifactConfigurations
                    .SingleOrDefaultAsync(
                        value =>
                            value.ArtifactId ==
                                artifact.Id,
                        cancellationToken)
                : null;

        if (
            existingConfiguration is not null &&
            existingConfiguration.TargetOrganizationId !=
                command.TargetOrganizationId
        )
        {
            throw Conflict(
                "artifact.library.configuration_scope_conflict",
                "Artifact collection configuration belongs to a different Organization boundary.");
        }

        var identityChanged =
            !string.Equals(
                artifact.Name,
                name,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.Description,
                description,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.ArtifactType,
                artifactType,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.CollectionMethod,
                collectionMethod,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.SourceType,
                sourceType,
                StringComparison.Ordinal) ||
            !string.Equals(
                artifact.SourceSystem,
                sourceSystem,
                StringComparison.Ordinal);

        var legacyDescriptionChanged =
            command.RichText is null &&
            !string.Equals(
                artifact.Description,
                description,
                StringComparison.Ordinal);

        var legacyCollectionInstructionsChanged =
            command.RichText is null &&
            configurationIntent is not null &&
            !string.Equals(
                existingConfiguration?
                    .CollectionInstructions,
                configurationIntent
                    .CollectionInstructions,
                StringComparison.Ordinal);

        var legacyReviewerGuidanceChanged =
            command.RichText is null &&
            configurationIntent is not null &&
            !string.Equals(
                existingConfiguration?
                    .ReviewerGuidance,
                configurationIntent
                    .ReviewerGuidance,
                StringComparison.Ordinal);

        var richTextChanged =
            richTextIntent is not null &&
            (
                !RichTextStorageEquals(
                    artifact
                        .DescriptionSchemaVersion,
                    artifact
                        .DescriptionJson,
                    richTextIntent
                        .Description) ||
                !RichTextStorageEquals(
                    existingConfiguration?
                        .CollectionInstructionsSchemaVersion,
                    existingConfiguration?
                        .CollectionInstructionsJson,
                    richTextIntent
                        .CollectionInstructions) ||
                !RichTextStorageEquals(
                    existingConfiguration?
                        .ReviewerGuidanceSchemaVersion,
                    existingConfiguration?
                        .ReviewerGuidanceJson,
                    richTextIntent
                        .ReviewerGuidance)
            );

        var configurationChanged =
            false;

        if (configurationRequested)
        {
            var normalizedConfiguration =
                configurationIntent;

            var needsConfigurationRow =
                command.Configuration is not null ||
                richTextIntent?
                    .CollectionInstructions is not null ||
                richTextIntent?
                    .ReviewerGuidance is not null;

            if (
                existingConfiguration is null &&
                needsConfigurationRow
            )
            {
                normalizedConfiguration ??=
                    NormalizeCreationConfiguration(
                        new
                            OrganizationArtifactConfigurationInput(
                                null,
                                Array.Empty<string>(),
                                null,
                                null));

                if (
                    normalizedConfiguration is null)
                {
                    throw new
                        InvalidOperationException(
                            "Artifact configuration normalization unexpectedly returned null.");
                }

                AddCreationConfigurationRow(
                    artifact.Id,
                    command.TargetOrganizationId,
                    normalizedConfiguration,
                    command.Actor,
                    DateTime.UtcNow);

                existingConfiguration =
                    _db
                        .OrganizationArtifactConfigurations
                        .Local
                        .Single(
                            value =>
                                value.ArtifactId ==
                                    artifact.Id);

                configurationChanged =
                    true;
            }

            if (
                existingConfiguration is not null)
            {
                if (
                    normalizedConfiguration is not null)
                {
                    var plainConfigurationChanged =
                        !string.Equals(
                            existingConfiguration
                                .ExpectedFileNamePattern,
                            normalizedConfiguration
                                .ExpectedFileNamePattern,
                            StringComparison.Ordinal) ||
                        !string.Equals(
                            existingConfiguration
                                .ExpectedFileExtensionsJson,
                            normalizedConfiguration
                                .ExpectedFileExtensionsJson,
                            StringComparison.Ordinal) ||
                        !string.Equals(
                            existingConfiguration
                                .CollectionInstructions,
                            normalizedConfiguration
                                .CollectionInstructions,
                            StringComparison.Ordinal) ||
                        !string.Equals(
                            existingConfiguration
                                .ReviewerGuidance,
                            normalizedConfiguration
                                .ReviewerGuidance,
                            StringComparison.Ordinal);

                    if (
                        plainConfigurationChanged)
                    {
                        existingConfiguration
                            .ExpectedFileNamePattern =
                                normalizedConfiguration
                                    .ExpectedFileNamePattern;

                        existingConfiguration
                            .ExpectedFileExtensionsJson =
                                normalizedConfiguration
                                    .ExpectedFileExtensionsJson;

                        existingConfiguration
                            .CollectionInstructions =
                                normalizedConfiguration
                                    .CollectionInstructions;

                        existingConfiguration
                            .ReviewerGuidance =
                                normalizedConfiguration
                                    .ReviewerGuidance;

                        configurationChanged =
                            true;
                    }
                }

                if (richTextIntent is not null)
                {
                    var collectionRichTextChanged =
                        !RichTextStorageEquals(
                            existingConfiguration
                                .CollectionInstructionsSchemaVersion,
                            existingConfiguration
                                .CollectionInstructionsJson,
                            richTextIntent
                                .CollectionInstructions);

                    var reviewerRichTextChanged =
                        !RichTextStorageEquals(
                            existingConfiguration
                                .ReviewerGuidanceSchemaVersion,
                            existingConfiguration
                                .ReviewerGuidanceJson,
                            richTextIntent
                                .ReviewerGuidance);

                    if (
                        collectionRichTextChanged)
                    {
                        existingConfiguration
                            .CollectionInstructions =
                                ToLegacyPlainText(
                                    richTextIntent
                                        .CollectionInstructions,
                                    12000);

                        existingConfiguration
                            .CollectionInstructionsSchemaVersion =
                                richTextIntent
                                    .CollectionInstructions?
                                    .SchemaVersion;

                        existingConfiguration
                            .CollectionInstructionsJson =
                                richTextIntent
                                    .CollectionInstructions?
                                    .ContentJson;

                        configurationChanged =
                            true;
                    }

                    if (
                        reviewerRichTextChanged)
                    {
                        existingConfiguration
                            .ReviewerGuidance =
                                ToLegacyPlainText(
                                    richTextIntent
                                        .ReviewerGuidance,
                                    12000);

                        existingConfiguration
                            .ReviewerGuidanceSchemaVersion =
                                richTextIntent
                                    .ReviewerGuidance?
                                    .SchemaVersion;

                        existingConfiguration
                            .ReviewerGuidanceJson =
                                richTextIntent
                                    .ReviewerGuidance?
                                    .ContentJson;

                        configurationChanged =
                            true;
                    }
                }

                if (
                    richTextIntent is null &&
                    legacyCollectionInstructionsChanged
                )
                {
                    existingConfiguration
                        .CollectionInstructionsSchemaVersion =
                            null;

                    existingConfiguration
                        .CollectionInstructionsJson =
                            null;
                }

                if (
                    richTextIntent is null &&
                    legacyReviewerGuidanceChanged
                )
                {
                    existingConfiguration
                        .ReviewerGuidanceSchemaVersion =
                            null;

                    existingConfiguration
                        .ReviewerGuidanceJson =
                            null;
                }

                if (configurationChanged)
                {
                    existingConfiguration
                        .UpdatedAtUtc =
                            DateTime.UtcNow;

                    existingConfiguration
                        .ConcurrencyToken =
                            Guid.NewGuid();
                }
            }
        }

        if (
            !identityChanged &&
            !configurationChanged &&
            !richTextChanged
        )
        {
            return
                await GetAsync(
                    command.TargetOrganizationId,
                    artifact.Id,
                    cancellationToken)
                ??
                throw new
                    InvalidOperationException(
                        "Artifact disappeared while projecting an idempotent update.");
        }

        var previous =
            new
            {
                artifact.Name,
                artifact.Description,
                artifact.ArtifactType,
                artifact.CollectionMethod,
                artifact.SourceType,
                artifact.SourceSystem
            };

        artifact.Name =
            name;

        artifact.Description =
            description;

        if (richTextIntent is not null)
        {
            artifact
                .DescriptionSchemaVersion =
                    richTextIntent
                        .Description?
                        .SchemaVersion;

            artifact
                .DescriptionJson =
                    richTextIntent
                        .Description?
                        .ContentJson;
        }

        if (
            richTextIntent is null &&
            legacyDescriptionChanged
        )
        {
            artifact
                .DescriptionSchemaVersion =
                    null;

            artifact
                .DescriptionJson =
                    null;
        }

        artifact.ArtifactType =
            artifactType;

        artifact.CollectionMethod =
            collectionMethod;

        artifact.SourceType =
            sourceType;

        artifact.SourceSystem =
            sourceSystem;

        var now =
            DateTime.UtcNow;

        MarkOrganizationArtifactPublicationDraft(
            artifact);

        TouchOrganizationArtifact(
            artifact,
            now);

        AddOrganizationLifecycleEvent(
            artifact,
            "artifact.organization.updated",
            artifact.Status,
            artifact.Status,
            null,
            command.Actor,
            new
            {
                Previous =
                    previous,

                Current =
                    new
                    {
                        artifact.Name,
                        artifact.Description,
                        artifact.ArtifactType,
                        artifact.CollectionMethod,
                        artifact.SourceType,
                        artifact.SourceSystem
                    },

                ConfigurationChanged =
                    configurationChanged,

                RichTextChanged =
                    richTextChanged,

                RichText =
                    richTextIntent is null
                        ? null
                        : new
                        {
                            Description =
                                ToRichTextAuditSummary(
                                    richTextIntent
                                        .Description),

                            CollectionInstructions =
                                ToRichTextAuditSummary(
                                    richTextIntent
                                        .CollectionInstructions),

                            ReviewerGuidance =
                                ToRichTextAuditSummary(
                                    richTextIntent
                                        .ReviewerGuidance)
                        }
            },
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.organization.updated",
            command.Actor,
            new
            {
                Previous =
                    previous,

                Current =
                    new
                    {
                        artifact.Name,
                        artifact.Description,
                        artifact.ArtifactType,
                        artifact.CollectionMethod,
                        artifact.SourceType,
                        artifact.SourceSystem
                    },

                ConfigurationChanged =
                    configurationChanged,

                RichTextChanged =
                    richTextChanged,

                RichText =
                    richTextIntent is null
                        ? null
                        : new
                        {
                            Description =
                                ToRichTextAuditSummary(
                                    richTextIntent
                                        .Description),

                            CollectionInstructions =
                                ToRichTextAuditSummary(
                                    richTextIntent
                                        .CollectionInstructions),

                            ReviewerGuidance =
                                ToRichTextAuditSummary(
                                    richTextIntent
                                        .ReviewerGuidance)
                        }
            },
            now);
        await SaveOrganizationArtifactMutationAsync(
            cancellationToken);

        return
            await GetAsync(
                command.TargetOrganizationId,
                artifact.Id,
                cancellationToken)
            ??
            throw new InvalidOperationException(
                "Artifact disappeared after a successful update.");
    }

    public async Task<
        OrganizationArtifactLifecycleMutationResult>
        ArchiveAsync(
            ArchiveOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await LoadOrganizationArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                includeArchived:
                    true,
                includeDeleted:
                    false,
                cancellationToken);

        EnsureOrganizationArtifactConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        if (artifact.IsArchived)
        {
            return LifecycleResult(
                artifact);
        }

        var reason =
            Normalize(
                command.Reason);

        ValidateLength(
            reason,
            2000,
            "Artifact archive reason");

        var previousState =
            artifact.Status;

        artifact.ArchivedFromStatus =
            artifact.Status;

        artifact.Status =
            ArtifactLifecycleStates.Archived;

        artifact.IsArchived =
            true;

        artifact.ArchiveReason =
            reason;

        var now =
            DateTime.UtcNow;

        TouchOrganizationArtifact(
            artifact,
            now);

        AddOrganizationLifecycleEvent(
            artifact,
            "artifact.organization.archived",
            previousState,
            artifact.Status,
            reason,
            command.Actor,
            new
            {
                ArchivedFromStatus =
                    previousState
            },
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.organization.archived",
            command.Actor,
            new
            {
                PreviousStatus =
                    previousState,

                ArchiveReason =
                    reason
            },
            now);

        await SaveOrganizationArtifactMutationAsync(
            cancellationToken);

        return LifecycleResult(
            artifact);
    }

    public async Task<
        OrganizationArtifactLifecycleMutationResult>
        RestoreAsync(
            RestoreOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await LoadOrganizationArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                includeArchived:
                    true,
                includeDeleted:
                    false,
                cancellationToken);

        EnsureOrganizationArtifactConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        if (!artifact.IsArchived)
        {
            return LifecycleResult(
                artifact);
        }

        var previousState =
            artifact.Status;

        var restoredState =
            string.IsNullOrWhiteSpace(
                artifact.ArchivedFromStatus)
                ? ArtifactLifecycleStates.Pending
                : artifact.ArchivedFromStatus;

        artifact.Status =
            restoredState;

        artifact.IsArchived =
            false;

        artifact.RestoredAtUtc =
            DateTime.UtcNow;

        artifact.ArchivedFromStatus =
            null;

        artifact.ArchiveReason =
            null;

        var now =
            DateTime.UtcNow;

        TouchOrganizationArtifact(
            artifact,
            now);

        AddOrganizationLifecycleEvent(
            artifact,
            "artifact.organization.restored",
            previousState,
            restoredState,
            null,
            command.Actor,
            new
            {
                RestoredStatus =
                    restoredState
            },
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.organization.restored",
            command.Actor,
            new
            {
                PreviousStatus =
                    previousState,

                RestoredStatus =
                    restoredState
            },
            now);

        await SaveOrganizationArtifactMutationAsync(
            cancellationToken);

        return LifecycleResult(
            artifact);
    }

    public async Task<
        OrganizationArtifactLifecycleMutationResult>
        DeleteAsync(
            DeleteOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await LoadOrganizationArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                includeArchived:
                    true,
                includeDeleted:
                    true,
                cancellationToken);

        EnsureOrganizationArtifactConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        if (artifact.IsDeleted)
        {
            return LifecycleResult(
                artifact);
        }

        var reason =
            NormalizeRequired(
                command.Reason,
                "artifact.library.delete_reason_required",
                "Artifact deletion requires a reason.");

        ValidateLength(
            reason,
            2000,
            "Artifact deletion reason");

        var hasActiveAssociation =
            artifact.AssessmentId.HasValue ||
            await _db
                .AssessmentArtifactAssociations
                .AsNoTracking()
                .AnyAsync(
                    association =>
                        association.ArtifactId ==
                            artifact.Id &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            command.TargetOrganizationId &&
                        association.IsActive,
                    cancellationToken);

        if (hasActiveAssociation)
        {
            throw Conflict(
                "artifact.library.delete_active_associations",
                "Artifact is actively associated with an Assessment. Archive it instead or remove the active Assessment association before deletion.");
        }

        artifact.IsDeleted =
            true;

        artifact.DeletedAtUtc =
            DateTime.UtcNow;

        var now =
            DateTime.UtcNow;

        TouchOrganizationArtifact(
            artifact,
            now);

        AddOrganizationLifecycleEvent(
            artifact,
            "artifact.organization.deleted",
            artifact.Status,
            artifact.Status,
            reason,
            command.Actor,
            new
            {
                artifact.IsArchived,
                DeletedAtUtc =
                    artifact.DeletedAtUtc
            },
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.organization.deleted",
            command.Actor,
            new
            {
                Reason =
                    reason,

                artifact.IsArchived,
                DeletedAtUtc =
                    artifact.DeletedAtUtc
            },
            now);

        await SaveOrganizationArtifactMutationAsync(
            cancellationToken);

        return LifecycleResult(
            artifact);
    }

    public async Task<
        OrganizationArtifactLifecycleMutationResult>
        RestoreDeletedAsync(
            RestoreDeletedOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await LoadOrganizationArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                includeArchived:
                    true,
                includeDeleted:
                    true,
                cancellationToken);

        EnsureOrganizationArtifactConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        if (!artifact.IsDeleted)
        {
            return LifecycleResult(
                artifact);
        }

        var deletedAtUtc =
            artifact.DeletedAtUtc;

        artifact.IsDeleted =
            false;

        artifact.DeletedAtUtc =
            null;

        var now =
            DateTime.UtcNow;

        TouchOrganizationArtifact(
            artifact,
            now);

        AddOrganizationLifecycleEvent(
            artifact,
            "artifact.organization.deleted_restored",
            artifact.Status,
            artifact.Status,
            null,
            command.Actor,
            new
            {
                PreviousDeletedAtUtc =
                    deletedAtUtc,

                artifact.IsArchived
            },
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.organization.deleted_restored",
            command.Actor,
            new
            {
                PreviousDeletedAtUtc =
                    deletedAtUtc,

                artifact.IsArchived
            },
            now);

        await SaveOrganizationArtifactMutationAsync(
            cancellationToken);

        return LifecycleResult(
            artifact);
    }

    private async Task<Artifact>
        LoadOrganizationArtifactForMutationAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            bool includeArchived,
            bool includeDeleted,
            CancellationToken cancellationToken)
    {
        if (artifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.library.artifact_required",
                "Artifact identifier is required.");
        }

        var query =
            _db.Artifacts
                .Where(
                    artifact =>
                        artifact.Id ==
                            artifactId &&
                        artifact.OwnerOrganizationId ==
                            targetOrganizationId &&
                        artifact.OwnershipKind ==
                            OrganizationOwnershipKind);

        if (!includeDeleted)
        {
            query =
                query.Where(
                    artifact =>
                        !artifact.IsDeleted);
        }

        if (!includeArchived)
        {
            query =
                query.Where(
                    artifact =>
                        !artifact.IsArchived);
        }

        return
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ??
            throw NotFound(
                "artifact.library.artifact_not_found",
                "Artifact was not found in the target Organization Artifact Library.");
    }

    private void AddOrganizationLifecycleEvent(
        Artifact artifact,
        string eventType,
        string? previousState,
        string? newState,
        string? reason,
        DefinitionActorContext actor,
        object? metadata,
        DateTime occurredAtUtc)
    {
        _db.ArtifactLifecycleEvents.Add(
            new ArtifactLifecycleEvent
            {
                AssessmentId =
                    null,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    artifact.CurrentVersionId,

                EventType =
                    eventType,

                PreviousState =
                    previousState,

                NewState =
                    newState,

                Reason =
                    Normalize(
                        reason),

                UserId =
                    actor.UserId,

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                MetadataJson =
                    metadata is null
                        ? "{}"
                        : JsonSerializer.Serialize(
                            metadata),

                OccurredAtUtc =
                    occurredAtUtc
            });
    }

    private static void
        EnsureOrganizationArtifactConcurrency(
            Artifact artifact,
            Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            artifact.ConcurrencyToken !=
                expectedConcurrencyToken
        )
        {
            throw Conflict(
                "artifact.library.concurrency",
                "Artifact changed concurrently. Refresh the Artifact and retry the operation.");
        }
    }

    private static void TouchOrganizationArtifact(
        Artifact artifact,
        DateTime now)
    {
        artifact.UpdatedAtUtc =
            now;

        artifact.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static
        OrganizationArtifactLifecycleMutationResult
        LifecycleResult(
            Artifact artifact)
    {
        return new(
            artifact.Id,
            artifact.Status,
            artifact.IsArchived,
            artifact.IsDeleted,
            artifact.DeletedAtUtc,
            artifact.ArchivedFromStatus,
            artifact.ArchiveReason,
            artifact.RestoredAtUtc,
            artifact.ConcurrencyToken);
    }

    private async Task
        SaveOrganizationArtifactMutationAsync(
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
                "artifact.library.concurrency",
                "Artifact changed concurrently. Refresh the Artifact and retry the operation.",
                exception);
        }
        catch (
            DbUpdateException exception)
        {
            throw Conflict(
                "artifact.library.persistence_conflict",
                "Artifact mutation violated a persistence constraint.",
                exception);
        }
    }
}
