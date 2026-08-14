using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Technologies;

public sealed class TechnologyRegistryTenantService
{
    private readonly TenantDbContext _db;

    public TechnologyRegistryTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<int> SynchronizeBaselineAsync(
        Guid targetOrganizationId,
        DefinitionActorContext actor,
        CancellationToken cancellationToken = default)
    {
        ValidateActor(actor);

        await EnsureBaselineTaxonomyAsync(
            targetOrganizationId,
            actor,
            cancellationToken);

        var created = 0;

        foreach (
            var seed
            in BaselineTechnologyCatalog.Items)
        {
            var exists =
                await _db.TechnologyDefinitions
                    .AnyAsync(
                        x =>
                            x.TargetOrganizationId ==
                                targetOrganizationId &&
                            x.StableKey ==
                                seed.StableKey,
                        cancellationToken);

            if (exists)
            {
                continue;
            }

            var definition =
                new TechnologyDefinition
                {
                    StableKey =
                        seed.StableKey,

                    Scope =
                        TechnologyDefinitionScopes.Baseline,

                    TargetOrganizationId =
                        targetOrganizationId,

                    IsSystemBaseline =
                        true,

                    NextVersionNumber =
                        2,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    CreatedByUserId =
                        actor.UserId,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            var draft =
                new TechnologyDefinitionDraft(
                    seed.Name,
                    seed.Vendor,
                    seed.Product,
                    seed.CategoryKey,
                    seed.TypeKey,
                    seed.Description,
                    null,
                    null,
                    "{}");

            var version =
                CreateVersion(
                    definition,
                    1,
                    draft,
                    actor);

            version.State =
                TechnologyDefinitionVersionStates.Published;

            version.PublishedAtUtc =
                DateTime.UtcNow;

            version.PublishedByUserId =
                actor.UserId;

            definition.CurrentPublishedVersionId =
                version.Id;

            _db.TechnologyDefinitions.Add(
                definition);

            _db.TechnologyDefinitionVersions.Add(
                version);

            AddAudit(
                targetOrganizationId,
                definition.Id,
                version.Id,
                null,
                "technology.baseline.created",
                actor,
                new
                {
                    definition.StableKey,
                    version.Fingerprint
                });

            created++;
        }

        await SaveAsync(cancellationToken);

        return created;
    }

    public async Task<TechnologyTaxonomyValue>
        CreateTaxonomyAsync(
            CreateTechnologyTaxonomyCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        if (!TechnologyDefinitionScopes.All.Contains(
                command.Scope))
        {
            throw Validation(
                "technology.taxonomy.scope_invalid",
                "Technology taxonomy scope is invalid.");
        }

        if (!TechnologyTaxonomyKinds.All.Contains(
                command.Kind))
        {
            throw Validation(
                "technology.taxonomy.kind_invalid",
                "Technology taxonomy kind is invalid.");
        }

        var key =
            TechnologyRegistryValidator.NormalizeKey(
                command.Key);

        TechnologyRegistryValidator.ValidateTaxonomyKey(
            key);

        if (string.IsNullOrWhiteSpace(
                command.Name))
        {
            throw Validation(
                "technology.taxonomy.name_required",
                "Technology taxonomy name is required.");
        }

        var exists =
            await _db.TechnologyTaxonomyValues
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        x.Kind ==
                            command.Kind &&
                        x.Key ==
                            key,
                    cancellationToken);

        if (exists)
        {
            throw Validation(
                "technology.taxonomy.duplicate",
                "Technology taxonomy key already exists.");
        }

        var ownerOrganizationId =
            ResolveOwnerOrganization(
                command.TargetOrganizationId,
                command.Scope,
                command.Actor);

        var value =
            new TechnologyTaxonomyValue
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                OwnerOrganizationId =
                    ownerOrganizationId,

                Scope =
                    command.Scope,

                Kind =
                    command.Kind,

                Key =
                    key,

                Name =
                    command.Name.Trim(),

                Description =
                    Normalize(command.Description),

                CreatedByUserId =
                    command.Actor.UserId,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.TechnologyTaxonomyValues.Add(value);

        AddAudit(
            command.TargetOrganizationId,
            null,
            null,
            null,
            "technology.taxonomy.created",
            command.Actor,
            new
            {
                value.Kind,
                value.Key,
                value.Scope
            });

        await SaveAsync(cancellationToken);

        return value;
    }

    public async Task<TechnologyDefinitionResult>
        CreateAsync(
            CreateTechnologyCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        if (
            command.Scope !=
                TechnologyDefinitionScopes.Organization &&
            command.Scope !=
                TechnologyDefinitionScopes.Provider)
        {
            throw Validation(
                "technology.scope_invalid",
                "Custom Technology scope must be Organization or Provider.");
        }

        ValidateDraft(command.Draft);

        await EnsureTaxonomyExistsAsync(
            command.TargetOrganizationId,
            command.Draft.CategoryKey,
            command.Draft.TypeKey,
            cancellationToken);

        var stableKey =
            TechnologyRegistryValidator.NormalizeKey(
                command.StableKey);

        var duplicate =
            await _db.TechnologyDefinitions
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        x.StableKey ==
                            stableKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Validation(
                "technology.stable_key_duplicate",
                "Technology stable key already exists.");
        }

        var definition =
            new TechnologyDefinition
            {
                StableKey =
                    stableKey,

                Scope =
                    command.Scope,

                TargetOrganizationId =
                    command.TargetOrganizationId,

                OwnerOrganizationId =
                    ResolveOwnerOrganization(
                        command.TargetOrganizationId,
                        command.Scope,
                        command.Actor),

                NextVersionNumber =
                    2,

                CreatedAtUtc =
                    DateTime.UtcNow,

                CreatedByUserId =
                    command.Actor.UserId,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var version =
            CreateVersion(
                definition,
                1,
                command.Draft,
                command.Actor);

        _db.TechnologyDefinitions.Add(
            definition);

        _db.TechnologyDefinitionVersions.Add(
            version);

        AddAudit(
            command.TargetOrganizationId,
            definition.Id,
            version.Id,
            null,
            "technology.created",
            command.Actor,
            new
            {
                definition.Scope,
                definition.StableKey
            });

        await SaveAsync(cancellationToken);

        return DefinitionResult(definition);
    }

    public async Task<TechnologyVersionResult>
        CreateDraftVersionAsync(
            CreateTechnologyVersionCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);
        ValidateDraft(command.Draft);

        var definition =
            await GetDefinitionAsync(
                command.TargetOrganizationId,
                command.TechnologyDefinitionId,
                cancellationToken);

        EnsureToken(
            definition,
            command.ExpectedConcurrencyToken);

        EnsureNotArchived(definition);

        await EnsureTaxonomyExistsAsync(
            command.TargetOrganizationId,
            command.Draft.CategoryKey,
            command.Draft.TypeKey,
            cancellationToken);

        var versionNumber =
            definition.NextVersionNumber;

        definition.NextVersionNumber =
            checked(
                versionNumber + 1);

        definition.ConcurrencyToken =
            Guid.NewGuid();

        var version =
            CreateVersion(
                definition,
                versionNumber,
                command.Draft,
                command.Actor);

        _db.TechnologyDefinitionVersions.Add(
            version);

        AddAudit(
            command.TargetOrganizationId,
            definition.Id,
            version.Id,
            null,
            "technology.version.created",
            command.Actor,
            new
            {
                version.VersionNumber,
                version.Fingerprint
            });

        await SaveAsync(cancellationToken);

        return VersionResult(version);
    }

    public async Task<TechnologyVersionResult>
        PublishAsync(
            PublishTechnologyVersionCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        var definition =
            await GetDefinitionAsync(
                command.TargetOrganizationId,
                command.TechnologyDefinitionId,
                cancellationToken);

        EnsureToken(
            definition,
            command.ExpectedConcurrencyToken);

        EnsureNotArchived(definition);

        var version =
            await GetVersionAsync(
                definition.Id,
                command.TechnologyDefinitionVersionId,
                cancellationToken);

        if (version.State ==
            TechnologyDefinitionVersionStates.Published)
        {
            return VersionResult(version);
        }

        version.State =
            TechnologyDefinitionVersionStates.Published;

        version.PublishedAtUtc =
            DateTime.UtcNow;

        version.PublishedByUserId =
            command.Actor.UserId;

        definition.CurrentPublishedVersionId =
            version.Id;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            command.TargetOrganizationId,
            definition.Id,
            version.Id,
            null,
            "technology.version.published",
            command.Actor,
            new
            {
                version.VersionNumber,
                version.Fingerprint
            });

        await SaveAsync(cancellationToken);

        return VersionResult(version);
    }

    public async Task<TechnologyServiceOffering>
        AddOfferingAsync(
            AddTechnologyOfferingCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        var version =
            await RequireDraftVersionAsync(
                command.TargetOrganizationId,
                command.TechnologyDefinitionId,
                command.TechnologyDefinitionVersionId,
                cancellationToken);

        if (!TechnologyCloudEnvironments.All.Contains(
                command.CloudEnvironment))
        {
            throw Validation(
                "technology.offering.environment_invalid",
                "Technology cloud environment is invalid.");
        }

        if (!TechnologyServiceModels.All.Contains(
                command.ServiceModel))
        {
            throw Validation(
                "technology.offering.service_model_invalid",
                "Technology service model is invalid.");
        }

        if (!TechnologyOfferingAvailabilityStates.All.Contains(
                command.Availability))
        {
            throw Validation(
                "technology.offering.availability_invalid",
                "Technology offering availability is invalid.");
        }

        RequireJsonObject(
            command.MetadataJson,
            "technology.offering.metadata_invalid");

        var offering =
            new TechnologyServiceOffering
            {
                TechnologyDefinitionVersionId =
                    version.Id,

                CloudEnvironment =
                    command.CloudEnvironment,

                ServiceModel =
                    command.ServiceModel,

                OfferingName =
                    command.OfferingName.Trim(),

                Availability =
                    command.Availability,

                MetadataJson =
                    NormalizeJson(
                        command.MetadataJson),

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.TechnologyServiceOfferings.Add(
            offering);

        AddAudit(
            command.TargetOrganizationId,
            command.TechnologyDefinitionId,
            version.Id,
            null,
            "technology.offering.created",
            command.Actor,
            new
            {
                offering.CloudEnvironment,
                offering.ServiceModel,
                offering.OfferingName,
                offering.Availability
            });

        await SaveAsync(cancellationToken);

        return offering;
    }

    public async Task<TechnologyConnectorCapability>
        AddConnectorCapabilityAsync(
            AddTechnologyConnectorCapabilityCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        var version =
            await RequireDraftVersionAsync(
                command.TargetOrganizationId,
                command.TechnologyDefinitionId,
                command.TechnologyDefinitionVersionId,
                cancellationToken);

        if (!TechnologyConnectorDirections.All.Contains(
                command.Direction))
        {
            throw Validation(
                "technology.connector.direction_invalid",
                "Technology connector direction is invalid.");
        }

        RequireJsonObject(
            command.MetadataJson,
            "technology.connector.metadata_invalid");

        var capability =
            new TechnologyConnectorCapability
            {
                TechnologyDefinitionVersionId =
                    version.Id,

                ConnectorKey =
                    TechnologyRegistryValidator.NormalizeKey(
                        command.ConnectorKey),

                CapabilityKey =
                    TechnologyRegistryValidator.NormalizeKey(
                        command.CapabilityKey),

                CapabilityType =
                    command.CapabilityType.Trim(),

                Direction =
                    command.Direction,

                MinimumEdition =
                    Normalize(
                        command.MinimumEdition),

                MetadataJson =
                    NormalizeJson(
                        command.MetadataJson),

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.TechnologyConnectorCapabilities.Add(
            capability);

        AddAudit(
            command.TargetOrganizationId,
            command.TechnologyDefinitionId,
            version.Id,
            null,
            "technology.connector_capability.created",
            command.Actor,
            new
            {
                capability.ConnectorKey,
                capability.CapabilityKey,
                capability.CapabilityType,
                capability.Direction
            });

        await SaveAsync(cancellationToken);

        return capability;
    }

    public async Task<TechnologyMapping>
        AddMappingAsync(
            AddTechnologyMappingCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        var version =
            await RequireDraftVersionAsync(
                command.TargetOrganizationId,
                command.TechnologyDefinitionId,
                command.TechnologyDefinitionVersionId,
                cancellationToken);

        if (!TechnologyMappingTypes.All.Contains(
                command.MappingType))
        {
            throw Validation(
                "technology.mapping.type_invalid",
                "Technology mapping type is invalid.");
        }

        if (!TechnologyReferenceModes.All.Contains(
                command.ReferenceMode))
        {
            throw Validation(
                "technology.mapping.reference_mode_invalid",
                "Technology mapping reference mode is invalid.");
        }

        if (
            command.ReferenceMode ==
                TechnologyReferenceModes.Pinned &&
            !command.TargetVersionId.HasValue)
        {
            throw Validation(
                "technology.mapping.pinned_version_required",
                "Pinned Technology mappings require an exact target version.");
        }

        if (
            command.ReferenceMode ==
                TechnologyReferenceModes.Live &&
            command.TargetVersionId.HasValue)
        {
            throw Validation(
                "technology.mapping.live_version_forbidden",
                "Live Technology mappings must not specify a pinned target version.");
        }

        if (
            (
                command.MappingType ==
                    TechnologyMappingTypes.Framework ||
                command.MappingType ==
                    TechnologyMappingTypes.Control
            ) &&
            !command.LogicalNodeId.HasValue)
        {
            throw Validation(
                "technology.mapping.logical_node_required",
                "Framework and Control mappings require a stable logical node identifier.");
        }

        var mapping =
            new TechnologyMapping
            {
                TechnologyDefinitionVersionId =
                    version.Id,

                MappingType =
                    command.MappingType,

                TargetId =
                    command.TargetId,

                TargetVersionId =
                    command.TargetVersionId,

                LogicalNodeId =
                    command.LogicalNodeId,

                ReferenceMode =
                    command.ReferenceMode,

                Notes =
                    Normalize(command.Notes),

                CreatedAtUtc =
                    DateTime.UtcNow,

                CreatedByUserId =
                    command.Actor.UserId
            };

        _db.TechnologyMappings.Add(mapping);

        AddAudit(
            command.TargetOrganizationId,
            command.TechnologyDefinitionId,
            version.Id,
            null,
            "technology.mapping.created",
            command.Actor,
            new
            {
                mapping.MappingType,
                mapping.TargetId,
                mapping.TargetVersionId,
                mapping.LogicalNodeId,
                mapping.ReferenceMode
            });

        await SaveAsync(cancellationToken);

        return mapping;
    }

    public async Task<AssessmentTechnologyResult>
        AddToAssessmentAsync(
            AddAssessmentTechnologyCommand command,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(command.Actor);

        var assessmentExists =
            await _db.Assessments
                .AnyAsync(
                    x =>
                        x.Id ==
                            command.AssessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            throw Validation(
                "technology.assessment_not_found",
                "Assessment was not found.");
        }

        var definition =
            await GetDefinitionAsync(
                command.TargetOrganizationId,
                command.TechnologyDefinitionId,
                cancellationToken);

        EnsureNotArchived(definition);

        var version =
            await GetVersionAsync(
                definition.Id,
                command.TechnologyDefinitionVersionId,
                cancellationToken);

        if (version.State !=
            TechnologyDefinitionVersionStates.Published)
        {
            throw Validation(
                "technology.assessment_published_version_required",
                "Assessment Technology scope requires an exact published Technology version.");
        }

        TechnologyServiceOffering? offering = null;

        if (command.TechnologyServiceOfferingId.HasValue)
        {
            offering =
                await _db.TechnologyServiceOfferings
                    .SingleOrDefaultAsync(
                        x =>
                            x.Id ==
                                command.TechnologyServiceOfferingId &&
                            x.TechnologyDefinitionVersionId ==
                                version.Id,
                        cancellationToken)
                ??
                throw Validation(
                    "technology.assessment_offering_not_found",
                    "Technology service offering was not found on the selected version.");
        }

        var existing =
            await _db.AssessmentTechnologies
                .SingleOrDefaultAsync(
                    x =>
                        x.AssessmentId ==
                            command.AssessmentId &&
                        x.TechnologyDefinitionId ==
                            definition.Id &&
                        x.TechnologyDefinitionVersionId ==
                            version.Id &&
                        x.TechnologyServiceOfferingId ==
                            command.TechnologyServiceOfferingId,
                    cancellationToken);

        if (existing is not null)
        {
            return AssessmentResult(existing);
        }

        var assessmentTechnology =
            new AssessmentTechnology
            {
                AssessmentId =
                    command.AssessmentId,

                TechnologyDefinitionId =
                    definition.Id,

                TechnologyDefinitionVersionId =
                    version.Id,

                TechnologyServiceOfferingId =
                    offering?.Id,

                IsInScope =
                    true,

                DisplayNameSnapshot =
                    version.Name,

                VendorSnapshot =
                    version.Vendor,

                CategoryKeySnapshot =
                    version.CategoryKey,

                TypeKeySnapshot =
                    version.TypeKey,

                CloudEnvironmentSnapshot =
                    offering?.CloudEnvironment,

                ScopeReason =
                    Normalize(command.ScopeReason),

                Notes =
                    Normalize(command.Notes),

                AddedAtUtc =
                    DateTime.UtcNow,

                AddedByUserId =
                    command.Actor.UserId,

                ActorOrganizationId =
                    command.Actor.ActorOrganizationId,

                AccessPath =
                    command.Actor.AccessPath,

                Designation =
                    command.Actor.Designation,

                AccessGrantId =
                    command.Actor.AccessGrantId,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.AssessmentTechnologies.Add(
            assessmentTechnology);

        AddAudit(
            command.TargetOrganizationId,
            definition.Id,
            version.Id,
            assessmentTechnology.Id,
            "technology.assessment_scope.added",
            command.Actor,
            new
            {
                command.AssessmentId,
                offeringId = offering?.Id,
                offering?.CloudEnvironment
            });

        await SaveAsync(cancellationToken);

        return AssessmentResult(
            assessmentTechnology);
    }

    public async Task<TechnologyDefinitionResult>
        ArchiveAsync(
            Guid targetOrganizationId,
            Guid technologyDefinitionId,
            Guid expectedConcurrencyToken,
            string? reason,
            DefinitionActorContext actor,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(actor);

        var definition =
            await GetDefinitionAsync(
                targetOrganizationId,
                technologyDefinitionId,
                cancellationToken);

        EnsureToken(
            definition,
            expectedConcurrencyToken);

        if (definition.IsSystemBaseline)
        {
            throw Validation(
                "technology.baseline_archive_forbidden",
                "System baseline Technology definitions cannot be archived.");
        }

        if (definition.IsArchived)
        {
            return DefinitionResult(definition);
        }

        definition.IsArchived = true;
        definition.ArchivedAtUtc = DateTime.UtcNow;
        definition.ArchivedByUserId = actor.UserId;
        definition.ConcurrencyToken = Guid.NewGuid();

        AddAudit(
            targetOrganizationId,
            definition.Id,
            null,
            null,
            "technology.archived",
            actor,
            new
            {
                Reason = Normalize(reason)
            });

        await SaveAsync(cancellationToken);

        return DefinitionResult(definition);
    }

    public async Task<TechnologyDefinitionResult>
        RestoreAsync(
            Guid targetOrganizationId,
            Guid technologyDefinitionId,
            Guid expectedConcurrencyToken,
            string? reason,
            DefinitionActorContext actor,
            CancellationToken cancellationToken = default)
    {
        ValidateActor(actor);

        var definition =
            await GetDefinitionAsync(
                targetOrganizationId,
                technologyDefinitionId,
                cancellationToken);

        EnsureToken(
            definition,
            expectedConcurrencyToken);

        if (!definition.IsArchived)
        {
            return DefinitionResult(definition);
        }

        definition.IsArchived = false;
        definition.ArchivedAtUtc = null;
        definition.ArchivedByUserId = null;
        definition.ConcurrencyToken = Guid.NewGuid();

        AddAudit(
            targetOrganizationId,
            definition.Id,
            null,
            null,
            "technology.restored",
            actor,
            new
            {
                Reason = Normalize(reason)
            });

        await SaveAsync(cancellationToken);

        return DefinitionResult(definition);
    }

    private async Task EnsureBaselineTaxonomyAsync(
        Guid targetOrganizationId,
        DefinitionActorContext actor,
        CancellationToken cancellationToken)
    {
        var baseline =
            new[]
            {
                ("Category", "identity", "Identity"),
                ("Category", "cloud-platform", "Cloud Platform"),
                ("Category", "productivity", "Productivity"),
                ("Category", "endpoint-management", "Endpoint Management"),
                ("Category", "security", "Security"),
                ("Type", "identity-provider", "Identity Provider"),
                ("Type", "cloud-service", "Cloud Service"),
                ("Type", "saas-suite", "SaaS Suite"),
                ("Type", "device-management", "Device Management"),
                ("Type", "endpoint-security", "Endpoint Security"),
                ("Type", "data-governance", "Data Governance")
            };

        foreach (var item in baseline)
        {
            var exists =
                await _db.TechnologyTaxonomyValues
                    .AnyAsync(
                        x =>
                            x.TargetOrganizationId ==
                                targetOrganizationId &&
                            x.Kind ==
                                item.Item1 &&
                            x.Key ==
                                item.Item2,
                        cancellationToken);

            if (exists)
            {
                continue;
            }

            _db.TechnologyTaxonomyValues.Add(
                new TechnologyTaxonomyValue
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    Scope =
                        TechnologyDefinitionScopes.Baseline,

                    Kind =
                        item.Item1,

                    Key =
                        item.Item2,

                    Name =
                        item.Item3,

                    IsSystemBaseline =
                        true,

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    CreatedByUserId =
                        actor.UserId
                });
        }
    }

    private async Task EnsureTaxonomyExistsAsync(
        Guid targetOrganizationId,
        string categoryKey,
        string typeKey,
        CancellationToken cancellationToken)
    {
        var normalizedCategory =
            TechnologyRegistryValidator.NormalizeKey(
                categoryKey);

        var normalizedType =
            TechnologyRegistryValidator.NormalizeKey(
                typeKey);

        var categoryExists =
            await _db.TechnologyTaxonomyValues
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.Kind ==
                            TechnologyTaxonomyKinds.Category &&
                        x.Key ==
                            normalizedCategory &&
                        !x.IsArchived,
                    cancellationToken);

        if (!categoryExists)
        {
            throw Validation(
                "technology.category_not_found",
                "Technology category does not exist.");
        }

        var typeExists =
            await _db.TechnologyTaxonomyValues
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.Kind ==
                            TechnologyTaxonomyKinds.Type &&
                        x.Key ==
                            normalizedType &&
                        !x.IsArchived,
                    cancellationToken);

        if (!typeExists)
        {
            throw Validation(
                "technology.type_not_found",
                "Technology type does not exist.");
        }
    }

    private async Task<TechnologyDefinition>
        GetDefinitionAsync(
            Guid targetOrganizationId,
            Guid technologyDefinitionId,
            CancellationToken cancellationToken)
    {
        return
            await _db.TechnologyDefinitions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            technologyDefinitionId &&
                        x.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw Validation(
                "technology.not_found",
                "Technology definition was not found.");
    }

    private async Task<TechnologyDefinitionVersion>
        GetVersionAsync(
            Guid technologyDefinitionId,
            Guid technologyDefinitionVersionId,
            CancellationToken cancellationToken)
    {
        return
            await _db.TechnologyDefinitionVersions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            technologyDefinitionVersionId &&
                        x.TechnologyDefinitionId ==
                            technologyDefinitionId,
                    cancellationToken)
            ??
            throw Validation(
                "technology.version_not_found",
                "Technology definition version was not found.");
    }

    private async Task<TechnologyDefinitionVersion>
        RequireDraftVersionAsync(
            Guid targetOrganizationId,
            Guid technologyDefinitionId,
            Guid technologyDefinitionVersionId,
            CancellationToken cancellationToken)
    {
        var definition =
            await GetDefinitionAsync(
                targetOrganizationId,
                technologyDefinitionId,
                cancellationToken);

        EnsureNotArchived(definition);

        var version =
            await GetVersionAsync(
                definition.Id,
                technologyDefinitionVersionId,
                cancellationToken);

        if (version.State !=
            TechnologyDefinitionVersionStates.Draft)
        {
            throw Validation(
                "technology.draft_required",
                "Published Technology versions cannot be modified.");
        }

        return version;
    }

    private static TechnologyDefinitionVersion
        CreateVersion(
            TechnologyDefinition definition,
            int versionNumber,
            TechnologyDefinitionDraft draft,
            DefinitionActorContext actor)
    {
        return new TechnologyDefinitionVersion
        {
            TechnologyDefinitionId =
                definition.Id,

            VersionNumber =
                versionNumber,

            State =
                TechnologyDefinitionVersionStates.Draft,

            Name =
                draft.Name.Trim(),

            Vendor =
                draft.Vendor.Trim(),

            Product =
                draft.Product.Trim(),

            CategoryKey =
                TechnologyRegistryValidator.NormalizeKey(
                    draft.CategoryKey),

            TypeKey =
                TechnologyRegistryValidator.NormalizeKey(
                    draft.TypeKey),

            Description =
                Normalize(draft.Description),

            CustomFieldSchemaId =
                draft.CustomFieldSchemaId,

            CustomFieldSchemaVersionId =
                draft.CustomFieldSchemaVersionId,

            CustomFieldsJson =
                NormalizeJson(
                    draft.CustomFieldsJson),

            Fingerprint =
                TechnologyRegistryValidator.ComputeFingerprint(
                    draft),

            CreatedAtUtc =
                DateTime.UtcNow,

            CreatedByUserId =
                actor.UserId,

            ActorOrganizationId =
                actor.ActorOrganizationId,

            AccessPath =
                actor.AccessPath,

            Designation =
                actor.Designation,

            AccessGrantId =
                actor.AccessGrantId
        };
    }

    private void AddAudit(
        Guid targetOrganizationId,
        Guid? technologyDefinitionId,
        Guid? technologyDefinitionVersionId,
        Guid? assessmentTechnologyId,
        string eventType,
        DefinitionActorContext actor,
        object metadata)
    {
        _db.TechnologyRegistryAuditEvents.Add(
            new TechnologyRegistryAuditEvent
            {
                TargetOrganizationId =
                    targetOrganizationId,

                TechnologyDefinitionId =
                    technologyDefinitionId,

                TechnologyDefinitionVersionId =
                    technologyDefinitionVersionId,

                AssessmentTechnologyId =
                    assessmentTechnologyId,

                EventType =
                    eventType,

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
                        metadata),

                OccurredAtUtc =
                    DateTime.UtcNow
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
        catch (DbUpdateConcurrencyException)
        {
            throw new TechnologyRegistryConcurrencyException(
                "Technology Registry data changed during the operation.");
        }
    }

    private static void ValidateDraft(
        TechnologyDefinitionDraft draft)
    {
        var result =
            TechnologyRegistryValidator
                .ValidateDefinition(draft);

        if (!result.IsValid)
        {
            throw Validation(
                "technology.definition_invalid",
                result.Errors[0]);
        }
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "technology.actor_invalid",
                "Technology Registry operations require an attributed security context.");
        }
    }

    private static Guid ResolveOwnerOrganization(
        Guid targetOrganizationId,
        string scope,
        DefinitionActorContext actor)
    {
        if (scope ==
            TechnologyDefinitionScopes.Provider)
        {
            return
                actor.ActorOrganizationId ??
                throw Validation(
                    "technology.provider_actor_required",
                    "Provider-scoped Technology definitions require an actor organization.");
        }

        return targetOrganizationId;
    }

    private static void EnsureToken(
        TechnologyDefinition definition,
        Guid expectedToken)
    {
        if (definition.ConcurrencyToken !=
            expectedToken)
        {
            throw new TechnologyRegistryConcurrencyException(
                "Technology definition was modified by another operation.");
        }
    }

    private static void EnsureNotArchived(
        TechnologyDefinition definition)
    {
        if (definition.IsArchived)
        {
            throw Validation(
                "technology.archived",
                "Archived Technology definitions cannot be modified or added to new Assessments.");
        }
    }

    private static void RequireJsonObject(
        string? value,
        string errorCode)
    {
        try
        {
            using var document =
                JsonDocument.Parse(
                    string.IsNullOrWhiteSpace(value)
                        ? "{}"
                        : value);

            if (
                document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                throw Validation(
                    errorCode,
                    "Technology metadata must be a JSON object.");
            }
        }
        catch (JsonException)
        {
            throw Validation(
                errorCode,
                "Technology metadata contains invalid JSON.");
        }
    }

    private static string NormalizeJson(
        string? value)
    {
        using var document =
            JsonDocument.Parse(
                string.IsNullOrWhiteSpace(value)
                    ? "{}"
                    : value);

        return JsonSerializer.Serialize(
            document.RootElement);
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static TechnologyDefinitionResult
        DefinitionResult(
            TechnologyDefinition definition)
    {
        return new TechnologyDefinitionResult(
            definition.Id,
            definition.StableKey,
            definition.Scope,
            definition.TargetOrganizationId,
            definition.OwnerOrganizationId,
            definition.CurrentPublishedVersionId,
            definition.IsArchived,
            definition.ConcurrencyToken);
    }

    private static TechnologyVersionResult
        VersionResult(
            TechnologyDefinitionVersion version)
    {
        return new TechnologyVersionResult(
            version.TechnologyDefinitionId,
            version.Id,
            version.VersionNumber,
            version.State,
            version.Name,
            version.Vendor,
            version.Product,
            version.CategoryKey,
            version.TypeKey,
            version.Fingerprint);
    }

    private static AssessmentTechnologyResult
        AssessmentResult(
            AssessmentTechnology value)
    {
        return new AssessmentTechnologyResult(
            value.Id,
            value.AssessmentId,
            value.TechnologyDefinitionId,
            value.TechnologyDefinitionVersionId,
            value.TechnologyServiceOfferingId,
            value.DisplayNameSnapshot,
            value.VendorSnapshot,
            value.CategoryKeySnapshot,
            value.TypeKeySnapshot,
            value.CloudEnvironmentSnapshot,
            value.IsInScope,
            value.ConcurrencyToken);
    }

    private static TechnologyRegistryValidationException
        Validation(
            string code,
            string message)
    {
        return new TechnologyRegistryValidationException(
            code,
            message);
    }
}