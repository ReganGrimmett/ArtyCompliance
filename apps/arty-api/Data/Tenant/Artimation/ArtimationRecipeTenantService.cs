using Arty.Api.Services.Artimation;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationRecipeTenantService
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private readonly TenantDbContext _db;
    private readonly IArtimationScriptContentProtector? _scriptProtector;

    public ArtimationRecipeTenantService(
        TenantDbContext db, IArtimationScriptContentProtector? scriptProtector = null)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
        _scriptProtector = scriptProtector;
    }

    public async Task<ArtimationDefinitionState>
        CreateAsync(
            CreateArtimationDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateKey(command.Key);

        var sourceType =
            NormalizeSourceType(
                command.SourceType);

        if (
            sourceType ==
                ArtimationRecipeSourceTypes.Arty)
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.source.system_managed",
                "Arty-owned Artimation recipes are system managed.");
        }

        if (
            !command.OwnerOrganizationId.HasValue ||
            command.OwnerOrganizationId.Value ==
                Guid.Empty ||
            command.TargetOrganizationId !=
                command.OwnerOrganizationId.Value)
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.owner.invalid",
                "Provider and Organization recipes must be created in their owning organization tenant.");
        }

        ArtimationGovernanceRules
            .ValidateDirectOwnerActor(
                command.Actor,
                command.OwnerOrganizationId.Value);

        var key =
            command.Key.Trim();

        var exists =
            await _db.ArtimationDefinitions
                .AnyAsync(
                    value =>
                        value.Key == key,
                    cancellationToken);

        if (exists)
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.key.exists",
                $"Artimation Definition key '{key}' already exists.");
        }

        var now =
            DateTime.UtcNow;

        var definition =
            new ArtimationDefinition
            {
                Key = key,
                SourceType = sourceType,
                OwnerOrganizationId =
                    command.OwnerOrganizationId,
                Status =
                    ArtimationLifecycleStatuses.Draft,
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

        _db.ArtimationDefinitions.Add(
            definition);

        AddAudit(
            "artimation.definition.created",
            definition.Id,
            null,
            command.Actor,
            new
            {
                definition.Key,
                definition.SourceType,
                definition.OwnerOrganizationId
            });

        await SaveAsync(
            cancellationToken);

        return State(definition);
    }

    public async Task<ArtimationDefinitionState>
        SaveDraftAsync(
            SaveArtimationRecipeDraftCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetDefinitionAsync(
                command.ArtimationDefinitionId,
                cancellationToken);

        ValidateOwnerActor(
            definition,
            command.Actor);

        EnsureWritable(definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        var normalized =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(
                    command.Draft);

        var compiledRecipe =
            ArtimationWorkflowCompiler.CompileForPublication(
                normalized.SchemaVersion,
                normalized.RecipeJson,
                normalized.RunnerType,
                normalized.ServiceType);

        await ValidateScriptReferencesAsync(definition, compiledRecipe, cancellationToken);
        _ = await ValidateReferenceImagesAsync(definition, compiledRecipe, cancellationToken);

        definition.DraftRecipeJson =
            JsonSerializer.Serialize(
                normalized,
                JsonOptions);

        definition.DraftBaseVersionNumber =
            definition
                .CurrentPublishedVersionNumber;

        definition.UpdatedByUserId =
            command.Actor.UserId;

        definition.UpdatedAtUtc =
            DateTime.UtcNow;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artimation.recipe.draft_saved",
            definition.Id,
            null,
            command.Actor,
            new
            {
                definition.DraftBaseVersionNumber,
                normalized.RunnerType,
                normalized.ServiceType,
                normalized.SchemaVersion
            });

        await SaveAsync(
            cancellationToken);

        return State(definition);
    }

    public async Task<PublishedArtimationRecipeDescriptor>
        PublishAsync(
            PublishArtimationRecipeCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetDefinitionAsync(
                command.ArtimationDefinitionId,
                cancellationToken);

        ValidateOwnerActor(
            definition,
            command.Actor);

        EnsureWritable(definition);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            string.IsNullOrWhiteSpace(
                definition.DraftRecipeJson))
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.draft.required",
                "Artimation Definition does not contain a draft recipe to publish.");
        }

        if (
            definition.DraftBaseVersionNumber !=
                definition.CurrentPublishedVersionNumber)
        {
            throw new ArtimationConcurrencyException(
                "The Artimation draft is based on an older published recipe version.");
        }

        var draft =
            JsonSerializer.Deserialize<
                ArtimationRecipeDraft>(
                    definition.DraftRecipeJson,
                    JsonOptions) ??
            throw new ArtimationPolicyException(
                "artimation.recipe.draft.invalid",
                "Stored Artimation draft could not be deserialized.");

        var normalized =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(draft);

                var compiledRecipe =
            ArtimationWorkflowCompiler.CompileForPublication(
                normalized.SchemaVersion,
                normalized.RecipeJson,
                normalized.RunnerType,
                normalized.ServiceType);

        await ValidateScriptReferencesAsync(definition, compiledRecipe, cancellationToken);
        var referenceImages = await ValidateReferenceImagesAsync(definition, compiledRecipe, cancellationToken);

        var executablePlanJson =
            ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(
                    compiledRecipe.Plan,
                    JsonOptions));
var versionNumber =
            checked(
                (
                    definition
                        .CurrentPublishedVersionNumber ??
                    0
                ) +
                1);

        var fingerprint =
            ArtimationFingerprint
                .ComputeRecipe(
                    normalized);

        var now =
            DateTime.UtcNow;

        var version =
            new ArtimationVersion
            {
                ArtimationDefinitionId =
                    definition.Id,
                VersionNumber =
                    versionNumber,
                Name =
                    normalized.Name,
                Description =
                    normalized.Description,
                SchemaVersion =
                    normalized.SchemaVersion,
                RunnerType =
                    normalized.RunnerType,
                ServiceType =
                    normalized.ServiceType,
                RecipeJson =
                    normalized.RecipeJson,
                                ExecutablePlanSchemaVersion =
                    compiledRecipe
                        .Plan
                        .PlanSchemaVersion,
                ExecutablePlanJson =
                    executablePlanJson,
                ExecutablePlanFingerprint =
                    compiledRecipe
                        .Plan
                        .Fingerprint,
                WorkflowCompatibilityMode =
                    compiledRecipe
                        .Plan
                        .CompatibilityMode,SupportedCloudEnvironmentsJson =
                    JsonSerializer.Serialize(
                        normalized
                            .SupportedCloudEnvironments,
                        JsonOptions),
                DestinationHostsJson =
                    JsonSerializer.Serialize(
                        normalized
                            .DestinationHosts,
                        JsonOptions),
                Fingerprint =
                    fingerprint,
                PublishedByUserId =
                    command.Actor.UserId,
                PublishedAtUtc =
                    now
            };

        /*
         * Register the immutable published version explicitly
         * as Added. A new version has a client-generated Guid,
         * so relying on relationship discovery from the tracked
         * parent can classify it as an existing entity.
         */
        _db.ArtimationVersions.Add(
            version);
        AddReferenceImageBindings(version, referenceImages);

        definition.CurrentPublishedVersionNumber =
            versionNumber;

        definition.DraftRecipeJson =
            null;

        definition.DraftBaseVersionNumber =
            null;

        definition.Status =
            ArtimationLifecycleStatuses.Published;

        definition.UpdatedByUserId =
            command.Actor.UserId;

        definition.UpdatedAtUtc =
            now;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artimation.recipe.published",
            definition.Id,
            version.Id,
            command.Actor,
            new
            {
                version.VersionNumber,
                version.Fingerprint,
                version.RunnerType,
                version.ServiceType,
                version.SchemaVersion,
                version.ExecutablePlanSchemaVersion,
                version.ExecutablePlanFingerprint,
                version.WorkflowCompatibilityMode
            });

        await SaveAsync(
            cancellationToken);

        return Descriptor(
            definition,
            version);
    }

    public async Task<PublishedArtimationRecipeDescriptor>
        GetPublishedDescriptorAsync(
            Guid definitionId,
            Guid versionId,
            CancellationToken cancellationToken = default)
    {
        if (
            definitionId == Guid.Empty ||
            versionId == Guid.Empty)
        {
            throw new ArtimationNotFoundException(
                "Artimation recipe identity is required.");
        }

        var version =
            await _db.ArtimationVersions
                .AsNoTracking()
                .Include(value => value.Definition)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == versionId &&
                        value.ArtimationDefinitionId ==
                            definitionId,
                    cancellationToken);

        if (version is null)
        {
            throw new ArtimationNotFoundException(
                "Published Artimation recipe version was not found.");
        }

        if (
            string.Equals(
                version.Definition.Status,
                ArtimationLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.retired",
                "Retired Artimation recipes cannot authorize new executions.");
        }

        if (
            !ArtimationGovernanceRules
                .IsSha256(version.Fingerprint))
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.fingerprint.invalid",
                "Published Artimation recipe fingerprint is invalid.");
        }

        return Descriptor(
            version.Definition,
            version);
    }

    public async Task<ArtimationDefinitionState>
        RetireAsync(
            RetireArtimationDefinitionCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var definition =
            await GetDefinitionAsync(
                command.ArtimationDefinitionId,
                cancellationToken);

        ValidateOwnerActor(
            definition,
            command.Actor);

        EnsureToken(
            definition.ConcurrencyToken,
            command.ExpectedConcurrencyToken);

        if (
            string.Equals(
                definition.Status,
                ArtimationLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            return State(definition);
        }

        definition.Status =
            ArtimationLifecycleStatuses.Retired;

        definition.UpdatedByUserId =
            command.Actor.UserId;

        definition.UpdatedAtUtc =
            DateTime.UtcNow;

        definition.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            "artimation.definition.retired",
            definition.Id,
            null,
            command.Actor,
            new
            {
                definition
                    .CurrentPublishedVersionNumber
            });

        await SaveAsync(cancellationToken);

        return State(definition);
    }

    private async Task<ArtimationDefinition>
        GetDefinitionAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var definition =
            await _db.ArtimationDefinitions
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == id,
                    cancellationToken);

        return
            definition ??
            throw new ArtimationNotFoundException(
                $"Artimation Definition '{id}' was not found.");
    }

    private static void ValidateOwnerActor(
        ArtimationDefinition definition,
        ArtimationActorContext actor)
    {
        if (
            !definition.OwnerOrganizationId.HasValue)
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.owner.system",
                "System-owned Artimation recipes cannot be changed through the tenant recipe service.");
        }

        ArtimationGovernanceRules
            .ValidateDirectOwnerActor(
                actor,
                definition.OwnerOrganizationId.Value);
    }

    private void AddAudit(
        string eventType,
        Guid? definitionId,
        Guid? versionId,
        ArtimationActorContext actor,
        object metadata)
    {
        _db.ArtimationAuditEvents.Add(
            new ArtimationAuditEvent
            {
                EventType =
                    eventType,
                ArtimationDefinitionId =
                    definitionId,
                ArtimationVersionId =
                    versionId,
                UserId =
                    actor.UserId,
                ActorOrganizationId =
                    actor.ActorOrganizationId,
                TargetOrganizationId =
                    actor.TargetOrganizationId,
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
            throw new ArtimationConcurrencyException(
                "Artimation recipe data changed during the operation.");
        }
    }

    private static void ValidateKey(
        string key)
    {
        if (
            string.IsNullOrWhiteSpace(key) ||
            !StableKeyPattern.IsMatch(
                key.Trim()))
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.key.invalid",
                "Artimation Definition key must use the stable lowercase key format.");
        }
    }

    private static string NormalizeSourceType(
        string value)
    {
        var match =
            ArtimationRecipeSourceTypes.All
                .FirstOrDefault(
                    item =>
                        string.Equals(
                            item,
                            value,
                            StringComparison
                                .OrdinalIgnoreCase));

        return
            match ??
            throw new ArtimationPolicyException(
                "artimation.recipe.source.invalid",
                $"Artimation recipe source type '{value}' is not supported.");
    }

    private static void EnsureWritable(
        ArtimationDefinition definition)
    {
        if (
            string.Equals(
                definition.Status,
                ArtimationLifecycleStatuses.Retired,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.retired",
                "Retired Artimation Definitions cannot be changed.");
        }
    }

    private static void EnsureToken(
        Guid current,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            current != expected)
        {
            throw new ArtimationConcurrencyException(
                "Artimation concurrency token does not match.");
        }
    }

    private static ArtimationDefinitionState State(
        ArtimationDefinition definition)
    {
        return new ArtimationDefinitionState(
            definition.Id,
            definition.Key,
            definition.SourceType,
            definition.OwnerOrganizationId,
            definition.Status,
            definition.CurrentPublishedVersionNumber,
            definition.DraftBaseVersionNumber,
            definition.ConcurrencyToken);
    }

    private static (
        ArtimationExecutablePlan Plan,
        string Json)
        ResolveExecutablePlan(
            ArtimationVersion version)
    {
        var hasAnyPersistedPlan =
            version.ExecutablePlanSchemaVersion.HasValue ||
            !string.IsNullOrWhiteSpace(
                version.ExecutablePlanJson) ||
            !string.IsNullOrWhiteSpace(
                version.ExecutablePlanFingerprint) ||
            !string.IsNullOrWhiteSpace(
                version.WorkflowCompatibilityMode);

        var hasCompletePersistedPlan =
            version.ExecutablePlanSchemaVersion.HasValue &&
            !string.IsNullOrWhiteSpace(
                version.ExecutablePlanJson) &&
            !string.IsNullOrWhiteSpace(
                version.ExecutablePlanFingerprint) &&
            !string.IsNullOrWhiteSpace(
                version.WorkflowCompatibilityMode);

        if (!hasAnyPersistedPlan)
        {
            if (version.SchemaVersion != ArtimationWorkflowSchemaVersions.LegacySequential)
            {
                throw new ArtimationPolicyException(
                    "artimation.recipe.plan.required",
                    "A graph publication requires its persisted immutable executable plan.");
            }
            var compiled =
                ArtimationWorkflowCompiler.Compile(
                    version.SchemaVersion,
                    version.RecipeJson,
                    version.RunnerType,
                    version.ServiceType);

            var json =
                ArtimationFingerprint.CanonicalizeJson(
                    JsonSerializer.Serialize(
                        compiled.Plan,
                        JsonOptions));

            return (
                compiled.Plan,
                json);
        }

        if (!hasCompletePersistedPlan)
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.plan.incomplete",
                "Published Artimation recipe contains incomplete executable plan metadata.");
        }

        ArtimationExecutablePlan plan;

        try
        {
            plan =
                ArtimationWorkflowCompiler
                    .ValidateCompiledPlan(
                        version.ExecutablePlanJson!,
                        version.ExecutablePlanFingerprint!,
                        version.RunnerType,
                        version.ServiceType);
        }
        catch (
            ArtimationValidationException exception)
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.plan.invalid",
                exception.Message);
        }

        if (
            version.ExecutablePlanSchemaVersion !=
                plan.PlanSchemaVersion ||
            !string.Equals(
                version.WorkflowCompatibilityMode,
                plan.CompatibilityMode,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.recipe.plan.metadata_mismatch",
                "Published Artimation recipe executable plan metadata does not match the verified plan.");
        }

        return (
            plan,
            ArtimationFingerprint.CanonicalizeJson(
                version.ExecutablePlanJson!));
    }

    private static PublishedArtimationRecipeDescriptor
        Descriptor(
            ArtimationDefinition definition,
            ArtimationVersion version)
    {
        var executablePlan =
            ResolveExecutablePlan(
                version);

        return new PublishedArtimationRecipeDescriptor(
            definition.Id,
            version.Id,
            version.VersionNumber,
            definition.SourceType,
            definition.OwnerOrganizationId,
            version.RunnerType,
            version.ServiceType,
            version.SchemaVersion,
            version.Fingerprint,
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    version
                        .SupportedCloudEnvironmentsJson),
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    version
                        .DestinationHostsJson))
        {
            ExecutablePlanSchemaVersion =
                executablePlan
                    .Plan
                    .PlanSchemaVersion,
            ExecutablePlanJson =
                executablePlan.Json,
            ExecutablePlanFingerprint =
                executablePlan
                    .Plan
                    .Fingerprint,
            WorkflowCompatibilityMode =
                executablePlan
                    .Plan
                    .CompatibilityMode
        };
    }
}