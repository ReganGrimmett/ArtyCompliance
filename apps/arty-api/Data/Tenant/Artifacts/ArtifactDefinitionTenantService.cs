using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Definitions;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class ArtifactDefinitionTenantService
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly JsonSerializerOptions JsonOptions =
        new()
        {
            PropertyNamingPolicy =
                JsonNamingPolicy.CamelCase,

            PropertyNameCaseInsensitive =
                true,

            WriteIndented =
                false
        };

    private readonly TenantDbContext _db;

    public ArtifactDefinitionTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ArtifactDefinitionRegistryState>
        CreateAsync(
            CreateArtifactDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateKey(
            command.Key);

        ValidateActor(
            command.Actor);

        ValidateSourceForTenantWrite(
            command);

        ThrowIfInvalid(
            ArtifactDefinitionValidator.ValidateSource(
                command.SourceType,
                command.SourceOrganizationId));

        var key =
            command.Key.Trim();

        var exists =
            await _db.ArtifactDefinitions
                .AnyAsync(
                    x => x.Key == key,
                    cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                $"Artifact Definition key '{key}' already exists.");
        }

        var now =
            DateTime.UtcNow;

        var definition =
            new ArtifactDefinition
            {
                Key =
                    key,

                SourceType =
                    command.SourceType,

                SourceOrganizationId =
                    command.SourceOrganizationId,

                Status =
                    DefinitionLifecycleStatuses.Draft,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedByUserId =
                    command.Actor.UserId,

                UpdatedByUserId =
                    command.Actor.UserId,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    now
            };

        _db.ArtifactDefinitions.Add(
            definition);

        AddAudit(
            "artifact_definition.created",
            definition.Id,
            null,
            null,
            command.Actor,
            new
            {
                definition.Key,
                definition.SourceType,
                definition.SourceOrganizationId
            });

        await SaveChangesAsync(
            cancellationToken);

        return State(
            definition);
    }

    public async Task<ArtifactDefinitionRegistryState>
        SaveDraftAsync(
            SaveArtifactDefinitionDraftCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ArgumentNullException.ThrowIfNull(
            command.Draft);

        ValidateActor(
            command.Actor);

        var definition =
            await GetDefinitionAsync(
                command.ArtifactDefinitionId,
                cancellationToken);

        EnsureWritable(
            definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        ThrowIfInvalid(
            ArtifactDefinitionValidator.Validate(
                command.Draft));

        await ValidateCustomFieldSchemaAsync(
            command.Draft,
            cancellationToken);

        var nextVersion =
            checked(
                (
                    definition
                        .CurrentPublishedVersionNumber ??
                    0
                ) +
                1);

        definition.DraftDefinitionJson =
            SerializeDraft(
                command.Draft);

        definition.DraftBaseVersionNumber =
            definition
                .CurrentPublishedVersionNumber;

        definition.Status =
            definition
                .CurrentPublishedVersionNumber
                .HasValue
                ? DefinitionLifecycleStatuses.Published
                : DefinitionLifecycleStatuses.Draft;

        definition.UpdatedByUserId =
            command.Actor.UserId;

        definition.UpdatedAtUtc =
            DateTime.UtcNow;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artifact_definition.draft_saved",
            definition.Id,
            null,
            null,
            command.Actor,
            new
            {
                DraftVersionNumber =
                    nextVersion,

                definition
                    .DraftBaseVersionNumber
            });

        await SaveChangesAsync(
            cancellationToken);

        return State(
            definition);
    }

    public async Task<ArtifactDefinitionPublicationResult>
        PublishAsync(
            PublishArtifactDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        IDbContextTransaction? transaction =
            null;

        if (_db.Database.IsRelational())
        {
            transaction =
                await _db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var definition =
                await GetDefinitionAsync(
                    command.ArtifactDefinitionId,
                    cancellationToken);

            EnsureWritable(
                definition);

            EnsureToken(
                definition.ConcurrencyToken,
                command.ExpectedConcurrencyToken);

            if (string.IsNullOrWhiteSpace(
                    definition.DraftDefinitionJson))
            {
                throw new InvalidOperationException(
                    "Artifact Definition does not contain a draft to publish.");
            }

            if (definition.DraftBaseVersionNumber !=
                definition.CurrentPublishedVersionNumber)
            {
                throw new ArtifactDefinitionConcurrencyException(
                    "The draft is based on an older published Artifact Definition version.");
            }

            var draft =
                DeserializeDraft(
                    definition.DraftDefinitionJson);

            ThrowIfInvalid(
                ArtifactDefinitionValidator.Validate(
                    draft));

            var targetOrganizationId =
                ResolveTargetOrganizationId(
                    command.TargetOrganizationId,
                    "$.targetOrganizationId");

            ArtifactPublicationApplicabilityPlan
                applicabilityPlan;

            try
            {
                applicabilityPlan =
                    await new ArtifactApplicabilityTenantService(
                            _db)
                        .ValidatePublicationDraftAsync(
                            targetOrganizationId,
                            draft,
                            command.Actor,
                            cancellationToken);
            }
            catch (
                ArtifactApplicabilityValidationException
                    exception)
            {
                throw ValidationFailure(
                    exception.Code,
                    "$.applicability",
                    exception.Message);
            }
            await ValidateCustomFieldSchemaAsync(
                draft,
                cancellationToken);

            var versionNumber =
                checked(
                    (
                        definition
                            .CurrentPublishedVersionNumber ??
                        0
                    ) +
                    1);

            var fingerprint =
                ArtifactDefinitionFingerprint.Compute(
                    draft);

            var now =
                DateTime.UtcNow;

            var version =
                new ArtifactDefinitionVersion
                {
                    ArtifactDefinitionId =
                        definition.Id,

                    VersionNumber =
                        versionNumber,

                    Name =
                        draft.Name.Trim(),

                    Description =
                        Normalize(
                            draft.Description),

                    ArtifactType =
                        draft.ArtifactType.Trim(),

                    RequirementLevel =
                        draft.RequirementLevel,

                    CollectionMethod =
                        draft.CollectionMethod,

                    CollectionInstructions =
                        Normalize(
                            draft.CollectionInstructions),

                    ExpectedEvidenceMetadataJson =
                        CanonicalizeJsonObject(
                            draft.ExpectedEvidenceMetadataJson),

                    CustomFieldSchemaRegistryId =
                        draft.CustomFieldSchemaRegistryId,

                    CustomFieldSchemaVersionNumber =
                        draft.CustomFieldSchemaVersionNumber,

                    ArtimationDefinitionId =
                        draft.ArtimationDefinitionId,

                    ArtimationVersionId =
                        draft.ArtimationVersionId,

                    EffectiveFromUtc =
                        draft.EffectiveFromUtc,

                    EffectiveToUtc =
                        draft.EffectiveToUtc,

                    Fingerprint =
                        fingerprint,

                    PublishedByUserId =
                        command.Actor.UserId,

                    PublishedAtUtc =
                        now
                };

            foreach (
                var mapping
                in draft.FrameworkMappings)
            {
                version.FrameworkMappings.Add(
                    new ArtifactDefinitionFrameworkMapping
                    {
                        FrameworkId =
                            mapping.FrameworkId,

                        FrameworkVersionId =
                            mapping.FrameworkVersionId,

                        LogicalNodeId =
                            mapping.LogicalNodeId,

                        MappingScope =
                            mapping.MappingScope
                    });
            }

            foreach (
                var relationship
                in draft.Relationships)
            {
                version.Relationships.Add(
                    new ArtifactDefinitionRelationship
                    {
                        RelationshipType =
                            relationship.RelationshipType,

                        TargetId =
                            relationship.TargetId,

                        ReferenceMode =
                            relationship.ReferenceMode,

                        TargetVersionId =
                            relationship.TargetVersionId,

                        LogicalNodeId =
                            relationship.LogicalNodeId
                    });
            }

            _db.ArtifactDefinitionVersions.Add(
                version);
            _db.Set<
                    ArtifactDefinitionApplicabilityRule>()
                .Add(
                    new ArtifactDefinitionApplicabilityRule
                    {
                        ArtifactDefinitionVersionId =
                            version.Id,

                        TechnologyMode =
                            applicabilityPlan
                                .Applicability
                                .TechnologyMode,

                        ServiceAgreementMode =
                            applicabilityPlan
                                .Applicability
                                .ServiceAgreementMode
                    });

            foreach (
                var technologyId
                in applicabilityPlan
                    .TechnologyDefinitionIds)
            {
                _db.Set<
                        ArtifactDefinitionTechnologyApplicability>()
                    .Add(
                        new ArtifactDefinitionTechnologyApplicability
                        {
                            ArtifactDefinitionVersionId =
                                version.Id,

                            InScopeTechnologyDefinitionId =
                                technologyId
                        });
            }

            foreach (
                var serviceAgreementId
                in applicabilityPlan
                    .ServiceAgreementDefinitionIds)
            {
                _db.Set<
                        ArtifactDefinitionServiceAgreementApplicability>()
                    .Add(
                        new ArtifactDefinitionServiceAgreementApplicability
                        {
                            ArtifactDefinitionVersionId =
                                version.Id,

                            ServiceAgreementDefinitionId =
                                serviceAgreementId
                        });
            }

            AddAudit(
                "artifact_definition.applicability_published",
                definition.Id,
                version.Id,
                null,
                command.Actor,
                new
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    applicabilityPlan
                        .Applicability
                        .TechnologyMode,

                    TechnologyAssociationCount =
                        applicabilityPlan
                            .TechnologyDefinitionIds
                            .Count,

                    applicabilityPlan
                        .Applicability
                        .ServiceAgreementMode,

                    ServiceAgreementAssociationCount =
                        applicabilityPlan
                            .ServiceAgreementDefinitionIds
                            .Count
                });

            definition.CurrentPublishedVersionNumber =
                versionNumber;

            definition.DraftDefinitionJson =
                null;

            definition.DraftBaseVersionNumber =
                null;

            definition.Status =
                DefinitionLifecycleStatuses.Published;

            definition.UpdatedByUserId =
                command.Actor.UserId;

            definition.UpdatedAtUtc =
                now;

            definition.ConcurrencyToken =
                Guid.NewGuid();

            AddAudit(
                "artifact_definition.published",
                definition.Id,
                version.Id,
                null,
                command.Actor,
                new
                {
                    version.VersionNumber,
                    version.Fingerprint,
                    FrameworkMappings =
                        version.FrameworkMappings.Count,
                    Relationships =
                        version.Relationships.Count
                });

            await SaveChangesAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return
                new ArtifactDefinitionPublicationResult(
                    definition.Id,
                    version.Id,
                    version.VersionNumber,
                    version.Fingerprint,
                    definition.ConcurrencyToken);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<ArtifactDefinitionRegistryState>
        RetireAsync(
            RetireArtifactDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);

        var definition =
            await GetDefinitionAsync(
                command.ArtifactDefinitionId,
                cancellationToken);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (string.Equals(
                definition.Status,
                DefinitionLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            return State(
                definition);
        }

        definition.Status =
            DefinitionLifecycleStatuses.Retired;

        definition.UpdatedByUserId =
            command.Actor.UserId;

        definition.UpdatedAtUtc =
            DateTime.UtcNow;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artifact_definition.retired",
            definition.Id,
            null,
            null,
            command.Actor,
            new
            {
                definition
                    .CurrentPublishedVersionNumber
            });

        await SaveChangesAsync(
            cancellationToken);

        return State(
            definition);
    }

    public async Task<ArtifactRequirementMaterializationResult>
        MaterializeAssessmentRequirementsAsync(
            MaterializeArtifactRequirementsCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateActor(
            command.Actor);
        var targetOrganizationId =
            ResolveTargetOrganizationId(
                command.TargetOrganizationId,
                "$.targetOrganizationId");

        if (command.AssessmentId ==
                Guid.Empty ||
            command.FrameworkVersionId ==
                Guid.Empty)
        {
            throw ValidationFailure(
                "artifact_requirement.identity.invalid",
                "$",
                "Assessment and framework version IDs are required.");
        }

        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command.AssessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            throw new InvalidOperationException(
                "Assessment does not exist in the target tenant.");
        }

        if (
            !assessment.FrameworkVersionId.HasValue ||
            assessment.FrameworkVersionId.Value !=
                command.FrameworkVersionId)
        {
            throw ValidationFailure(
                "artifact_requirement.framework_version.mismatch",
                "$.frameworkVersionId",
                "Materialization must use the framework version pinned to the assessment.");
        }

        IDbContextTransaction? transaction =
            null;

        if (_db.Database.IsRelational())
        {
            transaction =
                await _db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var eligibleVersionIds =
                await _db
                    .ArtifactDefinitionFrameworkMappings
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.FrameworkVersionId ==
                                command.FrameworkVersionId)
                    .Select(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .Distinct()
                    .ToListAsync(
                        cancellationToken);

            var versions =
                await _db
                    .ArtifactDefinitionVersions
                    .Include(
                        x => x.Definition)
                    .Include(
                        x => x.Relationships)
                    .Where(
                        x =>
                            eligibleVersionIds.Contains(
                                x.Id) &&
                            x.Definition.Status !=
                                DefinitionLifecycleStatuses.Retired &&
                            x.Definition
                                .CurrentPublishedVersionNumber ==
                                x.VersionNumber &&
                            (
                                !x.EffectiveFromUtc.HasValue ||
                                x.EffectiveFromUtc.Value <=
                                    command.EffectiveAtUtc
                            ) &&
                            (
                                !x.EffectiveToUtc.HasValue ||
                                x.EffectiveToUtc.Value >
                                    command.EffectiveAtUtc
                            ))
                    .OrderBy(
                        x => x.Name)
                    .ToListAsync(
                        cancellationToken);

            var existingDefinitionIds =
                await _db
                    .AssessmentArtifactRequirements
                    .Where(
                        x =>
                            x.AssessmentId ==
                                command.AssessmentId)
                    .Select(
                        x =>
                            x.ArtifactDefinitionId)
                    .ToHashSetAsync(
                        cancellationToken);

            var applicabilityService =
                new ArtifactApplicabilityTenantService(
                    _db);

            var applicableControlsByVersion =
                await applicabilityService
                    .GetApplicableAssessmentControlsAsync(
                        command.AssessmentId,
                        versions
                            .Select(x => x.Id)
                            .ToArray(),
                        cancellationToken);
            var requirementIds =
                new List<Guid>();

            var createdCount =
                0;

            var existingCount =
                0;

            foreach (
                var version
                in versions)
            {
                if (existingDefinitionIds.Contains(
                        version.ArtifactDefinitionId))
                {
                    existingCount++;
                    continue;
                }

                if (
                    !applicableControlsByVersion
                        .TryGetValue(
                            version.Id,
                            out var applicableControls) ||
                    applicableControls.Count == 0)
                {
                    continue;
                }
                var requirement =
                    new AssessmentArtifactRequirement
                    {
                        AssessmentId =
                            command.AssessmentId,

                        ArtifactDefinitionId =
                            version.ArtifactDefinitionId,

                        ArtifactDefinitionVersionId =
                            version.Id,

                        DefinitionKey =
                            version.Definition.Key,

                        Name =
                            version.Name,

                        ArtifactType =
                            version.ArtifactType,

                        RequirementLevel =
                            version.RequirementLevel,

                        CollectionMethod =
                            version.CollectionMethod,

                        CollectionInstructions =
                            version.CollectionInstructions,

                        ExpectedEvidenceMetadataJson =
                            version.ExpectedEvidenceMetadataJson,

                        CustomFieldSchemaRegistryId =
                            version.CustomFieldSchemaRegistryId,

                        CustomFieldSchemaVersionNumber =
                            version.CustomFieldSchemaVersionNumber,

                        ArtimationDefinitionId =
                            version.ArtimationDefinitionId,

                        ArtimationVersionId =
                            version.ArtimationVersionId,

                        Status =
                            AssessmentArtifactRequirementStatuses.Pending,

                        MaterializedAtUtc =
                            DateTime.UtcNow,

                        ConcurrencyToken =
                            Guid.NewGuid()
                    };

                _db.AssessmentArtifactRequirements.Add(
                    requirement);
                foreach (
                    var control
                    in applicableControls)
                {
                    _db.Set<
                            AssessmentArtifactRequirementControlBinding>()
                        .Add(
                            new AssessmentArtifactRequirementControlBinding
                            {
                                AssessmentId =
                                    command.AssessmentId,

                                AssessmentArtifactRequirementId =
                                    requirement.Id,

                                AssessmentFrameworkNodeId =
                                    control
                                        .AssessmentFrameworkNodeId,

                                ArtifactDefinitionVersionId =
                                    version.Id,

                                FrameworkVersionIdSnapshot =
                                    control.FrameworkVersionId,

                                LogicalNodeIdSnapshot =
                                    control.LogicalNodeId,

                                NodeKeySnapshot =
                                    control.NodeKey,

                                CodeSnapshot =
                                    control.Code,

                                TitleSnapshot =
                                    control.Title,

                                CreatedAtUtc =
                                    DateTime.UtcNow
                            });
                }

                var relationshipResolver =
                    new ArtifactRelationshipResolver(
                        _db);

                foreach (
                    var templateRelationship
                    in version.Relationships)
                {
                    var resolution =
                        await relationshipResolver.ResolveAsync(
                            templateRelationship.RelationshipType,
                            templateRelationship.TargetId,
                            templateRelationship.ReferenceMode,
                            templateRelationship.TargetVersionId,
                            command.EffectiveAtUtc,
                            cancellationToken);

                    _db.AssessmentArtifactRelationships.Add(
                        new AssessmentArtifactRelationship
                        {
                            AssessmentId =
                                command.AssessmentId,

                            AssessmentArtifactRequirementId =
                                requirement.Id,

                            ArtifactDefinitionVersionId =
                                version.Id,

                            SourceDefinitionRelationshipId =
                                templateRelationship.Id,

                            RelationshipType =
                                templateRelationship.RelationshipType,

                            ReferenceMode =
                                templateRelationship.ReferenceMode,

                            TargetId =
                                templateRelationship.TargetId,

                            TargetVersionId =
                                templateRelationship.TargetVersionId,

                            LogicalNodeId =
                                templateRelationship.LogicalNodeId,

                            ResolvedTargetId =
                                resolution.ResolvedTargetId,

                            ResolvedTargetVersionId =
                                resolution.ResolvedTargetVersionId,

                            WasReplacementResolved =
                                resolution.WasReplacementResolved,

                            ResolvedAtUtc =
                                DateTime.UtcNow,

                            CreatedAtUtc =
                                DateTime.UtcNow
                        });
                }

                requirementIds.Add(
                    requirement.Id);

                existingDefinitionIds.Add(
                    version.ArtifactDefinitionId);

                createdCount++;
            }

            AddAudit(
                "artifact_requirements.materialized",
                null,
                null,
                command.AssessmentId,
                command.Actor,
                new
                {
                    command.FrameworkVersionId,
                    command.EffectiveAtUtc,
                    CreatedCount =
                        createdCount,
                    ExistingCount =
                        existingCount
                });

            await SaveChangesAsync(
                cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return
                new ArtifactRequirementMaterializationResult(
                    command.AssessmentId,
                    command.FrameworkVersionId,
                    createdCount,
                    existingCount,
                    requirementIds);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    private async Task ValidateCustomFieldSchemaAsync(
        ArtifactDefinitionDraft draft,
        CancellationToken cancellationToken)
    {
        if (!draft.CustomFieldSchemaRegistryId
            .HasValue)
        {
            return;
        }

        var exists =
            await _db.DefinitionSchemaVersions
                .AnyAsync(
                    x =>
                        x.DefinitionSchemaRegistryId ==
                            draft.CustomFieldSchemaRegistryId.Value &&
                        x.VersionNumber ==
                            draft.CustomFieldSchemaVersionNumber!.Value,
                    cancellationToken);

        if (!exists)
        {
            throw ValidationFailure(
                "artifact_definition.custom_schema.not_found",
                "$.customFieldSchema",
                "The referenced published custom field schema version does not exist in the target tenant.");
        }
    }

    private async Task<ArtifactDefinition>
        GetDefinitionAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var definition =
            await _db.ArtifactDefinitions
                .SingleOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        return
            definition ??
            throw new ArtifactDefinitionNotFoundException(
                id);
    }

    private void AddAudit(
        string eventType,
        Guid? definitionId,
        Guid? versionId,
        Guid? assessmentId,
        DefinitionActorContext actor,
        object metadata)
    {
        _db.ArtifactDefinitionAuditEvents.Add(
            new ArtifactDefinitionAuditEvent
            {
                EventType =
                    eventType,

                ArtifactDefinitionId =
                    definitionId,

                ArtifactDefinitionVersionId =
                    versionId,

                AssessmentId =
                    assessmentId,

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
                    JsonSerializer.Serialize(
                        metadata,
                        JsonOptions),

                OccurredAtUtc =
                    DateTime.UtcNow
            });
    }

    private async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtifactDefinitionConcurrencyException(
                "Artifact Definition data changed during the operation.");
        }
    }

    private static void ValidateSourceForTenantWrite(
        CreateArtifactDefinitionCommand command)
    {
        if (
            command.SourceType ==
                ArtifactDefinitionSourceTypes.Arty ||
            command.SourceType ==
                ArtifactDefinitionSourceTypes.Framework
        )
        {
            throw ValidationFailure(
                "artifact_definition.source.system_managed",
                "$.sourceType",
                "Arty and Framework sourced definitions are system managed and cannot be created through tenant APIs.");
        }

        if (
            command.SourceType ==
                ArtifactDefinitionSourceTypes.Customer &&
            command.SourceOrganizationId !=
                command.TargetOrganizationId
        )
        {
            throw ValidationFailure(
                "artifact_definition.source.customer_mismatch",
                "$.sourceOrganizationId",
                "Customer sourced definitions must belong to the target organization.");
        }

        if (
            command.SourceType ==
                ArtifactDefinitionSourceTypes.Provider)
        {
            if (
                !Enum.TryParse<AccessPath>(
                    command.Actor.AccessPath,
                    false,
                    out var accessPath) ||
                accessPath !=
                    AccessPath.ProviderDelegated ||
                command.Actor.ActorOrganizationId !=
                    command.SourceOrganizationId ||
                !command.Actor.AccessGrantId.HasValue
            )
            {
                throw ValidationFailure(
                    "artifact_definition.source.provider_context_invalid",
                    "$.sourceOrganizationId",
                    "Provider sourced definitions require a matching delegated provider security context.");
            }
        }
    }

    private static Guid ResolveTargetOrganizationId(
        Guid requestedTargetOrganizationId,
        string path)
    {
        if (requestedTargetOrganizationId != Guid.Empty)
        {
            return requestedTargetOrganizationId;
        }

        throw ValidationFailure(
            "artifact_definition.target.required",
            path,
            "An explicit target organization is required for Artifact Definition publication and assessment materialization.");
    }
    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(
            actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw ValidationFailure(
                "artifact_definition.actor.invalid",
                "$.actor.accessPath",
                "Actor access path is required.");
        }
    }

    private static void ValidateKey(
        string? key)
    {
        if (
            string.IsNullOrWhiteSpace(
                key) ||
            !StableKeyPattern.IsMatch(
                key)
        )
        {
            throw ValidationFailure(
                "artifact_definition.key.invalid",
                "$.key",
                "Artifact Definition key must use the stable lowercase key format.");
        }
    }

    private static void EnsureWritable(
        ArtifactDefinition definition)
    {
        if (string.Equals(
                definition.Status,
                DefinitionLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Retired Artifact Definitions are read only.");
        }
    }

    private static void EnsureToken(
        Guid actual,
        Guid expected)
    {
        if (actual != expected)
        {
            throw new ArtifactDefinitionConcurrencyException(
                "Artifact Definition was modified by another operation.");
        }
    }

    private static void ThrowIfInvalid(
        ArtifactDefinitionValidationResult result)
    {
        if (!result.IsValid)
        {
            throw new ArtifactDefinitionOperationValidationException(
                result.Errors);
        }
    }

    private static ArtifactDefinitionOperationValidationException
        ValidationFailure(
            string code,
            string path,
            string message)
    {
        return
            new ArtifactDefinitionOperationValidationException(
                new[]
                {
                    new ArtifactDefinitionValidationError(
                        code,
                        path,
                        message)
                });
    }

    private static string SerializeDraft(
        ArtifactDefinitionDraft draft)
    {
        return JsonSerializer.Serialize(
            draft,
            JsonOptions);
    }

    private static ArtifactDefinitionDraft
        DeserializeDraft(
            string json)
    {
        try
        {
            return
                JsonSerializer.Deserialize<
                    ArtifactDefinitionDraft>(
                        json,
                        JsonOptions)
                ??
                throw new JsonException();
        }
        catch (JsonException)
        {
            throw ValidationFailure(
                "artifact_definition.draft.invalid_json",
                "$",
                "Stored Artifact Definition draft is invalid.");
        }
    }

    private static string CanonicalizeJsonObject(
        string json)
    {
        using var document =
            JsonDocument.Parse(
                json);

        return JsonSerializer.Serialize(
            document.RootElement,
            JsonOptions);
    }

    private static string? Normalize(
        string? value)
    {
        return
            string.IsNullOrWhiteSpace(
                value)
                ? null
                : value.Trim();
    }

    private static ArtifactDefinitionRegistryState
        State(
            ArtifactDefinition definition)
    {
        return
            new ArtifactDefinitionRegistryState(
                definition.Id,
                definition.Key,
                definition.SourceType,
                definition.SourceOrganizationId,
                definition.Status,
                definition.CurrentPublishedVersionNumber,
                definition.DraftBaseVersionNumber,
                definition.ConcurrencyToken);
    }
}