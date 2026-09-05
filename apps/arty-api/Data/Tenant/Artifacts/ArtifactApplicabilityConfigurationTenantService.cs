using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed class
    ArtifactApplicabilityConfigurationTenantService
{
    private readonly TenantDbContext _db;

    public ArtifactApplicabilityConfigurationTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<
        IReadOnlyList<ArtifactApplicabilityDefinitionResult>>
        ListAsync(
            Guid targetOrganizationId,
            bool includeInactive = false,
            bool includeArchived = false,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(
            targetOrganizationId);

        var definitionQuery =
            _db.ArtifactApplicabilityDefinitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId);

        if (!includeArchived)
        {
            definitionQuery =
                definitionQuery.Where(
                    x => !x.IsArchived);
        }

        if (!includeInactive)
        {
            definitionQuery =
                definitionQuery.Where(
                    x => x.IsActive);
        }

        var definitions =
            await definitionQuery
                .OrderBy(
                    x => x.DisplayOrder)
                .ThenBy(
                    x => x.Name)
                .ThenBy(
                    x => x.Id)
                .ToListAsync(
                    cancellationToken);

        if (definitions.Count == 0)
        {
            return Array.Empty<
                ArtifactApplicabilityDefinitionResult>();
        }

        var definitionIds =
            definitions
                .Select(
                    x => x.Id)
                .ToArray();

        var valueQuery =
            _db.ArtifactApplicabilityValues
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        definitionIds.Contains(
                            x.ArtifactApplicabilityDefinitionId));

        if (!includeArchived)
        {
            valueQuery =
                valueQuery.Where(
                    x => !x.IsArchived);
        }

        if (!includeInactive)
        {
            valueQuery =
                valueQuery.Where(
                    x => x.IsActive);
        }

        var values =
            await valueQuery
                .OrderBy(
                    x => x.DisplayOrder)
                .ThenBy(
                    x => x.Name)
                .ThenBy(
                    x => x.Id)
                .ToListAsync(
                    cancellationToken);

        var valuesByDefinition =
            values
                .GroupBy(
                    x =>
                        x.ArtifactApplicabilityDefinitionId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                        (IReadOnlyList<
                            ArtifactApplicabilityValue>)
                        x.ToArray());

        return definitions
            .Select(
                definition =>
                    Project(
                        definition,
                        valuesByDefinition.TryGetValue(
                            definition.Id,
                            out var definitionValues)
                            ? definitionValues
                            : Array.Empty<
                                ArtifactApplicabilityValue>()))
            .ToArray();
    }

    public async Task<ArtifactApplicabilityDefinitionResult>
        CreateDefinitionAsync(
            CreateArtifactApplicabilityDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        EnsureTarget(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var name =
            NormalizeRequired(
                command.Name,
                200,
                "artifact_applicability_definition.name_required",
                "Applicability definition name is required.");

        var description =
            NormalizeOptional(
                command.Description,
                2000,
                "Applicability definition description");

        var selectionMode =
            NormalizeSelectionMode(
                command.SelectionMode);

        ValidateDisplayOrder(
            command.DisplayOrder);

        await EnsureDefinitionNameAvailableAsync(
            command.TargetOrganizationId,
            name,
            null,
            cancellationToken);

        var stableKey =
            await GenerateDefinitionStableKeyAsync(
                command.TargetOrganizationId,
                name,
                cancellationToken);

        var userId =
            RequireUserId(
                command.Actor);

        var now =
            DateTime.UtcNow;

        var value =
            new ArtifactApplicabilityDefinition
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                StableKey =
                    stableKey,

                Name =
                    name,

                Description =
                    description,

                SelectionMode =
                    selectionMode,

                DisplayOrder =
                    command.DisplayOrder,

                IsActive =
                    true,

                IsArchived =
                    false,

                CreatedByUserId =
                    userId,

                CreatedAtUtc =
                    now,

                UpdatedByUserId =
                    userId,

                UpdatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.ArtifactApplicabilityDefinitions.Add(
            value);

        AddAudit(
            value,
            null,
            "artifact_applicability_definition.created",
            command.Actor,
            new
            {
                value.Name,
                value.StableKey,
                value.SelectionMode,
                value.DisplayOrder,
                StableKeyGeneratedByServer =
                    true
            },
            now);

        await SaveAsync(
            cancellationToken);

        return Project(
            value,
            Array.Empty<
                ArtifactApplicabilityValue>());
    }

    public async Task<ArtifactApplicabilityDefinitionResult>
        UpdateDefinitionAsync(
            UpdateArtifactApplicabilityDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        EnsureTarget(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var value =
            await GetDefinitionEntityAsync(
                command.TargetOrganizationId,
                command.DefinitionId,
                cancellationToken);

        EnsureToken(
            value.ConcurrencyToken,
            command.ExpectedConcurrencyToken,
            "Applicability definition changed since it was loaded.");

        var name =
            NormalizeRequired(
                command.Name,
                200,
                "artifact_applicability_definition.name_required",
                "Applicability definition name is required.");

        var description =
            NormalizeOptional(
                command.Description,
                2000,
                "Applicability definition description");

        var selectionMode =
            NormalizeSelectionMode(
                command.SelectionMode);

        ValidateDisplayOrder(
            command.DisplayOrder);

        await EnsureDefinitionNameAvailableAsync(
            command.TargetOrganizationId,
            name,
            value.Id,
            cancellationToken);

        var before =
            new
            {
                value.Name,
                value.Description,
                value.SelectionMode,
                value.DisplayOrder,
                value.IsActive,
                value.IsArchived
            };

        var now =
            DateTime.UtcNow;

        value.Name =
            name;

        value.Description =
            description;

        value.SelectionMode =
            selectionMode;

        value.DisplayOrder =
            command.DisplayOrder;

        value.IsArchived =
            command.IsArchived;

        value.IsActive =
            command.IsArchived
                ? false
                : command.IsActive;

        value.UpdatedByUserId =
            RequireUserId(
                command.Actor);

        value.UpdatedAtUtc =
            now;

        value.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            value,
            null,
            "artifact_applicability_definition.updated",
            command.Actor,
            new
            {
                Before =
                    before,

                After =
                    new
                    {
                        value.Name,
                        value.Description,
                        value.SelectionMode,
                        value.DisplayOrder,
                        value.IsActive,
                        value.IsArchived
                    },

                StableKey =
                    value.StableKey
            },
            now);

        await SaveAsync(
            cancellationToken);

        var values =
            await LoadValuesAsync(
                command.TargetOrganizationId,
                value.Id,
                cancellationToken);

        return Project(
            value,
            values);
    }

    public async Task<ArtifactApplicabilityValueResult>
        CreateValueAsync(
            CreateArtifactApplicabilityValueCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        EnsureTarget(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var definition =
            await GetDefinitionEntityAsync(
                command.TargetOrganizationId,
                command.DefinitionId,
                cancellationToken);

        if (definition.IsArchived)
        {
            throw Validation(
                "artifact_applicability_definition.archived",
                "Values cannot be added to an archived applicability definition.");
        }

        var name =
            NormalizeRequired(
                command.Name,
                200,
                "artifact_applicability_value.name_required",
                "Applicability value name is required.");

        var description =
            NormalizeOptional(
                command.Description,
                2000,
                "Applicability value description");

        ValidateDisplayOrder(
            command.DisplayOrder);

        await EnsureValueNameAvailableAsync(
            command.TargetOrganizationId,
            definition.Id,
            name,
            null,
            cancellationToken);

        var stableKey =
            await GenerateValueStableKeyAsync(
                command.TargetOrganizationId,
                definition.Id,
                name,
                cancellationToken);

        var userId =
            RequireUserId(
                command.Actor);

        var now =
            DateTime.UtcNow;

        var value =
            new ArtifactApplicabilityValue
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                ArtifactApplicabilityDefinitionId =
                    definition.Id,

                StableKey =
                    stableKey,

                Name =
                    name,

                Description =
                    description,

                DisplayOrder =
                    command.DisplayOrder,

                IsActive =
                    true,

                IsArchived =
                    false,

                CreatedByUserId =
                    userId,

                CreatedAtUtc =
                    now,

                UpdatedByUserId =
                    userId,

                UpdatedAtUtc =
                    now,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.ArtifactApplicabilityValues.Add(
            value);

        AddAudit(
            definition,
            value,
            "artifact_applicability_value.created",
            command.Actor,
            new
            {
                value.Name,
                value.StableKey,
                value.DisplayOrder,
                StableKeyGeneratedByServer =
                    true
            },
            now);

        await SaveAsync(
            cancellationToken);

        return Project(
            value);
    }

    public async Task<ArtifactApplicabilityValueResult>
        UpdateValueAsync(
            UpdateArtifactApplicabilityValueCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        EnsureTarget(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var definition =
            await GetDefinitionEntityAsync(
                command.TargetOrganizationId,
                command.DefinitionId,
                cancellationToken);

        var value =
            await _db.ArtifactApplicabilityValues
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            command.ValueId &&
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        x.ArtifactApplicabilityDefinitionId ==
                            definition.Id,
                    cancellationToken)
            ??
            throw new ArtifactApplicabilityConfigurationNotFoundException(
                "Applicability value was not found in the target Organization.");

        EnsureToken(
            value.ConcurrencyToken,
            command.ExpectedConcurrencyToken,
            "Applicability value changed since it was loaded.");

        var name =
            NormalizeRequired(
                command.Name,
                200,
                "artifact_applicability_value.name_required",
                "Applicability value name is required.");

        var description =
            NormalizeOptional(
                command.Description,
                2000,
                "Applicability value description");

        ValidateDisplayOrder(
            command.DisplayOrder);

        await EnsureValueNameAvailableAsync(
            command.TargetOrganizationId,
            definition.Id,
            name,
            value.Id,
            cancellationToken);

        var before =
            new
            {
                value.Name,
                value.Description,
                value.DisplayOrder,
                value.IsActive,
                value.IsArchived
            };

        var now =
            DateTime.UtcNow;

        value.Name =
            name;

        value.Description =
            description;

        value.DisplayOrder =
            command.DisplayOrder;

        value.IsArchived =
            command.IsArchived;

        value.IsActive =
            command.IsArchived
                ? false
                : command.IsActive;

        value.UpdatedByUserId =
            RequireUserId(
                command.Actor);

        value.UpdatedAtUtc =
            now;

        value.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            definition,
            value,
            "artifact_applicability_value.updated",
            command.Actor,
            new
            {
                Before =
                    before,

                After =
                    new
                    {
                        value.Name,
                        value.Description,
                        value.DisplayOrder,
                        value.IsActive,
                        value.IsArchived
                    },

                StableKey =
                    value.StableKey
            },
            now);

        await SaveAsync(
            cancellationToken);

        return Project(
            value);
    }

    public async Task<
        IReadOnlyList<
            ArtifactApplicabilityConfigurationAuditResult>>
        ListAuditAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(
            targetOrganizationId);

        return await _db
            .ArtifactApplicabilityConfigurationAuditEvents
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        targetOrganizationId)
            .OrderByDescending(
                x => x.OccurredAtUtc)
            .ThenByDescending(
                x => x.Id)
            .Select(
                x =>
                    new ArtifactApplicabilityConfigurationAuditResult(
                        x.Id,
                        x.TargetOrganizationId,
                        x.ArtifactApplicabilityDefinitionId,
                        x.ArtifactApplicabilityValueId,
                        x.EventType,
                        x.UserId,
                        x.ActorOrganizationId,
                        x.AccessPath,
                        x.Designation,
                        x.AccessGrantId,
                        x.MetadataJson,
                        x.OccurredAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }

    private async Task<ArtifactApplicabilityDefinition>
        GetDefinitionEntityAsync(
            Guid targetOrganizationId,
            Guid definitionId,
            CancellationToken cancellationToken)
    {
        if (definitionId == Guid.Empty)
        {
            throw Validation(
                "artifact_applicability_definition.identity_required",
                "Applicability definition identifier is required.");
        }

        return
            await _db.ArtifactApplicabilityDefinitions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            definitionId &&
                        x.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new ArtifactApplicabilityConfigurationNotFoundException(
                "Applicability definition was not found in the target Organization.");
    }

    private async Task<IReadOnlyList<ArtifactApplicabilityValue>>
        LoadValuesAsync(
            Guid targetOrganizationId,
            Guid definitionId,
            CancellationToken cancellationToken)
    {
        return await _db.ArtifactApplicabilityValues
            .AsNoTracking()
            .Where(
                x =>
                    x.TargetOrganizationId ==
                        targetOrganizationId &&
                    x.ArtifactApplicabilityDefinitionId ==
                        definitionId)
            .OrderBy(
                x => x.DisplayOrder)
            .ThenBy(
                x => x.Name)
            .ThenBy(
                x => x.Id)
            .ToArrayAsync(
                cancellationToken);
    }

    private async Task EnsureDefinitionNameAvailableAsync(
        Guid targetOrganizationId,
        string name,
        Guid? excludedDefinitionId,
        CancellationToken cancellationToken)
    {
        var normalized =
            name.ToUpperInvariant();

        var query =
            _db.ArtifactApplicabilityDefinitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId);

        if (excludedDefinitionId.HasValue)
        {
            var excluded =
                excludedDefinitionId.Value;

            query =
                query.Where(
                    x => x.Id != excluded);
        }

        var duplicate =
            await query.AnyAsync(
                x =>
                    x.Name.ToUpper() ==
                        normalized,
                cancellationToken);

        if (duplicate)
        {
            throw Validation(
                "artifact_applicability_definition.name_conflict",
                "An applicability definition with this name already exists. Archived definitions retain their identity.");
        }
    }

    private async Task EnsureValueNameAvailableAsync(
        Guid targetOrganizationId,
        Guid definitionId,
        string name,
        Guid? excludedValueId,
        CancellationToken cancellationToken)
    {
        var normalized =
            name.ToUpperInvariant();

        var query =
            _db.ArtifactApplicabilityValues
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.ArtifactApplicabilityDefinitionId ==
                            definitionId);

        if (excludedValueId.HasValue)
        {
            var excluded =
                excludedValueId.Value;

            query =
                query.Where(
                    x => x.Id != excluded);
        }

        var duplicate =
            await query.AnyAsync(
                x =>
                    x.Name.ToUpper() ==
                        normalized,
                cancellationToken);

        if (duplicate)
        {
            throw Validation(
                "artifact_applicability_value.name_conflict",
                "An applicability value with this name already exists. Archived values retain their identity.");
        }
    }

    private async Task<string>
        GenerateDefinitionStableKeyAsync(
            Guid targetOrganizationId,
            string name,
            CancellationToken cancellationToken)
    {
        var baseKey =
            GovernedStableKeyGenerator.CreateBase(
                name,
                128);

        var reserved =
            (
                await _db.ArtifactApplicabilityDefinitions
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.TargetOrganizationId ==
                                targetOrganizationId)
                    .Select(
                        x => x.StableKey)
                    .ToListAsync(
                        cancellationToken)
            )
            .ToHashSet(
                StringComparer.Ordinal);

        return SelectAvailableStableKey(
            baseKey,
            reserved);
    }

    private async Task<string>
        GenerateValueStableKeyAsync(
            Guid targetOrganizationId,
            Guid definitionId,
            string name,
            CancellationToken cancellationToken)
    {
        var baseKey =
            GovernedStableKeyGenerator.CreateBase(
                name,
                128);

        var reserved =
            (
                await _db.ArtifactApplicabilityValues
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.TargetOrganizationId ==
                                targetOrganizationId &&
                            x.ArtifactApplicabilityDefinitionId ==
                                definitionId)
                    .Select(
                        x => x.StableKey)
                    .ToListAsync(
                        cancellationToken)
            )
            .ToHashSet(
                StringComparer.Ordinal);

        return SelectAvailableStableKey(
            baseKey,
            reserved);
    }

    private static string SelectAvailableStableKey(
        string baseKey,
        IReadOnlySet<string> reserved)
    {
        if (!reserved.Contains(
                baseKey))
        {
            return baseKey;
        }

        for (
            var ordinal = 2;
            ordinal < int.MaxValue;
            ordinal++)
        {
            var candidate =
                GovernedStableKeyGenerator
                    .WithOrdinalSuffix(
                        baseKey,
                        ordinal,
                        128);

            if (!reserved.Contains(
                    candidate))
            {
                return candidate;
            }
        }

        throw Validation(
            "artifact_applicability.stable_key_exhausted",
            "A unique applicability stable key could not be generated.");
    }

    private void AddAudit(
        ArtifactApplicabilityDefinition definition,
        ArtifactApplicabilityValue? value,
        string eventType,
        DefinitionActorContext actor,
        object metadata,
        DateTime occurredAtUtc)
    {
        _db.ArtifactApplicabilityConfigurationAuditEvents.Add(
            new ArtifactApplicabilityConfigurationAuditEvent
            {
                TargetOrganizationId =
                    definition.TargetOrganizationId,

                ArtifactApplicabilityDefinitionId =
                    definition.Id,

                ArtifactApplicabilityValueId =
                    value?.Id,

                EventType =
                    eventType,

                UserId =
                    RequireUserId(
                        actor),

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath!,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                MetadataJson =
                    JsonSerializer.Serialize(
                        metadata),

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
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtifactApplicabilityConfigurationConcurrencyException(
                "Artifact applicability configuration changed during the operation.");
        }
        catch (DbUpdateException)
        {
            throw Validation(
                "artifact_applicability_configuration.persistence_conflict",
                "Artifact applicability configuration could not be persisted safely.");
        }
    }

    private static string NormalizeSelectionMode(
        string? value)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;

        if (
            !ArtifactApplicabilitySelectionModes.All
                .Contains(
                    normalized))
        {
            throw Validation(
                "artifact_applicability_definition.selection_mode_invalid",
                "Applicability selection mode must be Single or Multiple.");
        }

        return normalized;
    }

    private static string NormalizeRequired(
        string? value,
        int maximumLength,
        string code,
        string message)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;

        if (normalized.Length == 0)
        {
            throw Validation(
                code,
                message);
        }

        if (
            normalized.Length >
            maximumLength)
        {
            throw Validation(
                "artifact_applicability_configuration.value_too_long",
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(
        string? value,
        int maximumLength,
        string field)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length >
            maximumLength)
        {
            throw Validation(
                "artifact_applicability_configuration.value_too_long",
                $"{field} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static void ValidateDisplayOrder(
        int displayOrder)
    {
        if (
            displayOrder < 0 ||
            displayOrder > 100000)
        {
            throw Validation(
                "artifact_applicability_configuration.display_order_invalid",
                "Display order must be between 0 and 100000.");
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
                "artifact_applicability_configuration.actor_invalid",
                "Applicability configuration requires an attributed security context.");
        }

        if (
            string.Equals(
                actor.AccessPath,
                "ExternalGrant",
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact_applicability_configuration.external_grant_denied",
                "External grants cannot manage Artifact applicability configuration.");
        }
    }

    private static Guid RequireUserId(
        DefinitionActorContext actor)
    {
        ValidateActor(
            actor);

        return actor.UserId!.Value;
    }

    private static void EnsureTarget(
        Guid targetOrganizationId)
    {
        if (
            targetOrganizationId ==
            Guid.Empty)
        {
            throw Validation(
                "artifact_applicability_configuration.target_required",
                "A valid target Organization is required.");
        }
    }

    private static void EnsureToken(
        Guid currentToken,
        Guid expectedToken,
        string message)
    {
        if (
            expectedToken ==
                Guid.Empty ||
            currentToken !=
                expectedToken)
        {
            throw new ArtifactApplicabilityConfigurationConcurrencyException(
                message);
        }
    }

    private static ArtifactApplicabilityDefinitionResult
        Project(
            ArtifactApplicabilityDefinition definition,
            IReadOnlyList<ArtifactApplicabilityValue> values)
    {
        return new(
            definition.Id,
            definition.TargetOrganizationId,
            definition.StableKey,
            definition.Name,
            definition.Description,
            definition.SelectionMode,
            definition.DisplayOrder,
            definition.IsActive,
            definition.IsArchived,
            definition.CreatedAtUtc,
            definition.UpdatedAtUtc,
            definition.ConcurrencyToken,
            values
                .Select(Project)
                .ToArray());
    }

    private static ArtifactApplicabilityValueResult
        Project(
            ArtifactApplicabilityValue value)
    {
        return new(
            value.Id,
            value.TargetOrganizationId,
            value.ArtifactApplicabilityDefinitionId,
            value.StableKey,
            value.Name,
            value.Description,
            value.DisplayOrder,
            value.IsActive,
            value.IsArchived,
            value.CreatedAtUtc,
            value.UpdatedAtUtc,
            value.ConcurrencyToken);
    }

    private static
        ArtifactApplicabilityConfigurationValidationException
        Validation(
            string code,
            string message)
    {
        return new(
            code,
            message);
    }
}