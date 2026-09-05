using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;


namespace Arty.Api.Data.Tenant.Artifacts;


public sealed class ArtifactTypeTenantService
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));


    private readonly TenantDbContext _db;


    public ArtifactTypeTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }


    public async Task<
        IReadOnlyList<ArtifactTypeDefinitionResult>>
        ListAsync(
            Guid targetOrganizationId,
            bool includeInactive = false,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(
            targetOrganizationId);


        var query =
            _db.ArtifactTypeDefinitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId);


        if (!includeInactive)
        {
            query =
                query.Where(
                    x => x.IsActive);
        }


        var values =
            await query
                .OrderByDescending(
                    x => x.IsActive)
                .ThenBy(
                    x => x.Name)
                .ThenBy(
                    x => x.StableKey)
                .ToListAsync(
                    cancellationToken);


        foreach (var value in values)
        {
            EnsureOwnershipConsistency(
                value);
        }


        return values
            .Select(Project)
            .ToArray();
    }


    public async Task<ArtifactTypeDefinitionResult>
        GetAsync(
            Guid targetOrganizationId,
            Guid artifactTypeDefinitionId,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(
            targetOrganizationId);


        var value =
            await GetEntityAsync(
                targetOrganizationId,
                artifactTypeDefinitionId,
                cancellationToken);


        EnsureOwnershipConsistency(
            value);


        return Project(
            value);
    }


    public async Task<ArtifactTypeDefinitionResult>
        RequireActiveStableKeyAsync(
            Guid targetOrganizationId,
            string stableKey,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(
            targetOrganizationId);


        var normalizedKey =
            NormalizeStableKey(
                stableKey);


        var value =
            await _db.ArtifactTypeDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId &&
                        x.StableKey ==
                            normalizedKey &&
                        x.IsActive,
                    cancellationToken);


        if (value is null)
        {
            throw Validation(
                "artifact_type.not_available",
                "The selected Artifact Type is missing or inactive for the target Organization.");
        }


        EnsureOwnershipConsistency(
            value);


        return Project(
            value);
    }


    public async Task<ArtifactTypeDefinitionResult>
        CreateAsync(
            CreateArtifactTypeCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        EnsureTarget(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        ValidateScope(
            command.Scope);

        var name =
            NormalizeRequiredName(
                command.Name);

        var description =
            NormalizeDescription(
                command.Description);

        var normalizedName =
            name.ToUpperInvariant();

        var duplicateName =
            await _db.ArtifactTypeDefinitions
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        x.Name.ToUpper() ==
                            normalizedName,
                    cancellationToken);

        if (duplicateName)
        {
            throw Validation(
                "artifact_type.name_conflict",
                "An Artifact Type with this name already exists. Reactivate or rename the existing type instead of creating a duplicate.");
        }

        var stableKey =
            await GenerateStableKeyAsync(
                command.TargetOrganizationId,
                name,
                cancellationToken);

        var ownerOrganizationId =
            ResolveOwnerOrganizationId(
                command.TargetOrganizationId,
                command.Scope,
                command.Actor);

        var userId =
            RequireUserId(
                command.Actor);

        var now =
            DateTime.UtcNow;

        var value =
            new ArtifactTypeDefinition
            {
                TargetOrganizationId =
                    command.TargetOrganizationId,

                OwnerOrganizationId =
                    ownerOrganizationId,

                Scope =
                    command.Scope,

                StableKey =
                    stableKey,

                Name =
                    name,

                Description =
                    description,

                IsActive =
                    true,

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

        EnsureOwnershipConsistency(
            value);

        _db.ArtifactTypeDefinitions.Add(
            value);

        AddAudit(
            value,
            "artifact_type.created",
            command.Actor,
            new
            {
                value.StableKey,
                value.Name,
                value.Scope,
                value.OwnerOrganizationId,
                value.IsActive,
                StableKeyGeneratedByServer =
                    true
            },
            now);

        await SaveAsync(
            cancellationToken);

        return Project(
            value);
    }




    public async Task<ArtifactTypeDefinitionResult>
        UpdateAsync(
            UpdateArtifactTypeCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);


        EnsureTarget(
            command.TargetOrganizationId);


        ValidateActor(
            command.Actor);


        var value =
            await GetEntityAsync(
                command.TargetOrganizationId,
                command.ArtifactTypeDefinitionId,
                cancellationToken);


        EnsureOwnershipConsistency(
            value);


        EnsureMutationAuthorized(
            value,
            command.Actor);


        EnsureToken(
            value,
            command.ExpectedConcurrencyToken);


        var name =
            NormalizeRequiredName(
                command.Name);


        var description =
            NormalizeDescription(
                command.Description);


        var before =
            new
            {
                value.Name,
                value.Description
            };


        var userId =
            RequireUserId(
                command.Actor);


        var now =
            DateTime.UtcNow;


        value.Name =
            name;

        value.Description =
            description;

        value.UpdatedByUserId =
            userId;

        value.UpdatedAtUtc =
            now;

        value.ConcurrencyToken =
            Guid.NewGuid();


        AddAudit(
            value,
            "artifact_type.updated",
            command.Actor,
            new
            {
                Before =
                    before,

                After =
                    new
                    {
                        value.Name,
                        value.Description
                    }
            },
            now);


        await SaveAsync(
            cancellationToken);


        return Project(
            value);
    }


    public async Task<ArtifactTypeDefinitionResult>
        SetActiveAsync(
            SetArtifactTypeActiveCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);


        EnsureTarget(
            command.TargetOrganizationId);


        ValidateActor(
            command.Actor);


        var value =
            await GetEntityAsync(
                command.TargetOrganizationId,
                command.ArtifactTypeDefinitionId,
                cancellationToken);


        EnsureOwnershipConsistency(
            value);


        EnsureMutationAuthorized(
            value,
            command.Actor);


        EnsureToken(
            value,
            command.ExpectedConcurrencyToken);


        if (
            value.IsActive ==
                command.IsActive)
        {
            return Project(
                value);
        }


        var userId =
            RequireUserId(
                command.Actor);


        var now =
            DateTime.UtcNow;


        var previousState =
            value.IsActive;


        value.IsActive =
            command.IsActive;

        value.UpdatedByUserId =
            userId;

        value.UpdatedAtUtc =
            now;

        value.ConcurrencyToken =
            Guid.NewGuid();


        AddAudit(
            value,
            command.IsActive
                ? "artifact_type.activated"
                : "artifact_type.deactivated",
            command.Actor,
            new
            {
                PreviousIsActive =
                    previousState,

                CurrentIsActive =
                    value.IsActive,

                value.StableKey
            },
            now);


        await SaveAsync(
            cancellationToken);


        return Project(
            value);
    }


    public async Task<
        IReadOnlyList<ArtifactTypeAuditResult>>
        ListAuditAsync(
            Guid targetOrganizationId,
            Guid? artifactTypeDefinitionId = null,
            CancellationToken cancellationToken = default)
    {
        EnsureTarget(
            targetOrganizationId);


        if (
            artifactTypeDefinitionId.HasValue &&
            artifactTypeDefinitionId.Value ==
                Guid.Empty
        )
        {
            throw Validation(
                "artifact_type.audit_identity_invalid",
                "Artifact Type audit identifier cannot be empty.");
        }


        var query =
            _db.ArtifactTypeAuditEvents
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId);


        if (artifactTypeDefinitionId.HasValue)
        {
            var typeId =
                artifactTypeDefinitionId.Value;


            query =
                query.Where(
                    x =>
                        x.ArtifactTypeDefinitionId ==
                            typeId);
        }


        return await query
            .OrderByDescending(
                x => x.OccurredAtUtc)
            .ThenByDescending(
                x => x.Id)
            .Select(
                x =>
                    new ArtifactTypeAuditResult(
                        x.Id,
                        x.TargetOrganizationId,
                        x.ArtifactTypeDefinitionId,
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


    private async Task<ArtifactTypeDefinition>
        GetEntityAsync(
            Guid targetOrganizationId,
            Guid artifactTypeDefinitionId,
            CancellationToken cancellationToken)
    {
        if (
            artifactTypeDefinitionId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact_type.identity_required",
                "Artifact Type identifier is required.");
        }


        return
            await _db.ArtifactTypeDefinitions
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            artifactTypeDefinitionId &&
                        x.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new ArtifactTypeNotFoundException(
                "Artifact Type was not found in the target Organization.");
    }


    private static Guid ResolveOwnerOrganizationId(
        Guid targetOrganizationId,
        string scope,
        DefinitionActorContext actor)
    {
        if (
            scope ==
                ArtifactTypeScopes.Organization)
        {
            return targetOrganizationId;
        }


        RequireProviderDelegatedContext(
            targetOrganizationId,
            actor);


        return
            actor.ActorOrganizationId!.Value;
    }


    private static void EnsureMutationAuthorized(
        ArtifactTypeDefinition value,
        DefinitionActorContext actor)
    {
        if (
            value.Scope ==
                ArtifactTypeScopes.Provider)
        {
            RequireProviderDelegatedContext(
                value.TargetOrganizationId,
                actor);


            if (
                actor.ActorOrganizationId !=
                    value.OwnerOrganizationId)
            {
                throw Validation(
                    "artifact_type.provider_owner_mismatch",
                    "Provider-owned Artifact Types may be modified only by the owning delegated Provider.");
            }
        }
    }


    private static void RequireProviderDelegatedContext(
        Guid targetOrganizationId,
        DefinitionActorContext actor)
    {
        if (
            !actor.ActorOrganizationId.HasValue ||
            actor.ActorOrganizationId.Value ==
                Guid.Empty ||
            actor.ActorOrganizationId.Value ==
                targetOrganizationId ||
            !actor.AccessGrantId.HasValue ||
            actor.AccessGrantId.Value ==
                Guid.Empty ||
            !Enum.TryParse<AccessPath>(
                actor.AccessPath,
                false,
                out var accessPath) ||
            accessPath !=
                AccessPath.ProviderDelegated
        )
        {
            throw Validation(
                "artifact_type.provider_context_required",
                "Provider-scoped Artifact Types require a matching ProviderDelegated security context.");
        }
    }


    private static void EnsureOwnershipConsistency(
        ArtifactTypeDefinition value)
    {
        if (
            value.Scope ==
                ArtifactTypeScopes.Organization)
        {
            if (
                value.OwnerOrganizationId !=
                    value.TargetOrganizationId)
            {
                throw Validation(
                    "artifact_type.ownership_invalid",
                    "Organization-scoped Artifact Type ownership metadata is inconsistent.");
            }


            return;
        }


        if (
            value.Scope ==
                ArtifactTypeScopes.Provider)
        {
            if (
                value.OwnerOrganizationId ==
                    Guid.Empty ||
                value.OwnerOrganizationId ==
                    value.TargetOrganizationId)
            {
                throw Validation(
                    "artifact_type.ownership_invalid",
                    "Provider-scoped Artifact Type ownership metadata is inconsistent.");
            }


            return;
        }


        throw Validation(
            "artifact_type.scope_invalid",
            "Artifact Type scope is invalid.");
    }


    private static void ValidateScope(
        string? scope)
    {
        if (
            !ArtifactTypeScopes.IsSupported(
                scope))
        {
            throw Validation(
                "artifact_type.scope_invalid",
                "Artifact Type scope must be Organization or Provider.");
        }
    }


    private static void EnsureTarget(
        Guid targetOrganizationId)
    {
        if (
            targetOrganizationId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact_type.target_required",
                "A valid target Organization is required.");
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
            string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "artifact_type.actor_invalid",
                "Artifact Type operations require an attributed security context.");
        }

        if (
            string.Equals(
                actor.AccessPath,
                "ExternalGrant",
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact_type.external_grant_denied",
                "External grants cannot manage Artifact Type configuration.");
        }
    }





    private static Guid RequireUserId(
        DefinitionActorContext actor)
    {
        ValidateActor(
            actor);


        return actor.UserId!.Value;
    }


    private async Task<string> GenerateStableKeyAsync(
        Guid targetOrganizationId,
        string displayName,
        CancellationToken cancellationToken)
    {
        var baseKey =
            GovernedStableKeyGenerator.CreateBase(
                displayName,
                128);

        var existing =
            await _db.ArtifactTypeDefinitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            targetOrganizationId)
                .Select(
                    x => x.StableKey)
                .ToListAsync(
                    cancellationToken);

        var reserved =
            existing.ToHashSet(
                StringComparer.Ordinal);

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
            "artifact_type.stable_key_exhausted",
            "A unique Artifact Type stable key could not be generated.");
    }


    private static string NormalizeStableKey(
        string? value)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;


        if (
            normalized.Length == 0 ||
            !StableKeyPattern.IsMatch(
                normalized))
        {
            throw Validation(
                "artifact_type.stable_key_invalid",
                "Artifact Type stable key must begin with a lowercase letter and contain only lowercase letters, numbers, periods, underscores, or hyphens.");
        }


        return normalized;
    }


    private static string NormalizeRequiredName(
        string? value)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;


        if (normalized.Length == 0)
        {
            throw Validation(
                "artifact_type.name_required",
                "Artifact Type name is required.");
        }


        if (
            normalized.Length >
                200)
        {
            throw Validation(
                "artifact_type.name_too_long",
                "Artifact Type name cannot exceed 200 characters.");
        }


        return normalized;
    }


    private static string? NormalizeDescription(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }


        var normalized =
            value.Trim();


        if (
            normalized.Length >
                2000)
        {
            throw Validation(
                "artifact_type.description_too_long",
                "Artifact Type description cannot exceed 2000 characters.");
        }


        return normalized;
    }


    private static void EnsureToken(
        ArtifactTypeDefinition value,
        Guid expectedConcurrencyToken)
    {
        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            value.ConcurrencyToken !=
                expectedConcurrencyToken)
        {
            throw new ArtifactTypeConcurrencyException(
                "Artifact Type changed since it was loaded. Reload before retrying.");
        }
    }


    private void AddAudit(
        ArtifactTypeDefinition value,
        string eventType,
        DefinitionActorContext actor,
        object metadata,
        DateTime occurredAtUtc)
    {
        _db.ArtifactTypeAuditEvents.Add(
            new ArtifactTypeAuditEvent
            {
                TargetOrganizationId =
                    value.TargetOrganizationId,

                ArtifactTypeDefinitionId =
                    value.Id,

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
            throw new ArtifactTypeConcurrencyException(
                "Artifact Type data changed during the operation. Reload before retrying.");
        }
        catch (DbUpdateException)
        {
            throw Validation(
                "artifact_type.persistence_conflict",
                "Artifact Type data could not be persisted safely.");
        }
    }


    private static ArtifactTypeDefinitionResult Project(
        ArtifactTypeDefinition value) =>
        new(
            value.Id,
            value.TargetOrganizationId,
            value.OwnerOrganizationId,
            value.Scope,
            value.StableKey,
            value.Name,
            value.Description,
            value.IsActive,
            value.CreatedAtUtc,
            value.UpdatedAtUtc,
            value.ConcurrencyToken);


    private static ArtifactTypeValidationException
        Validation(
            string code,
            string message) =>
        new(
            code,
            message);
}
