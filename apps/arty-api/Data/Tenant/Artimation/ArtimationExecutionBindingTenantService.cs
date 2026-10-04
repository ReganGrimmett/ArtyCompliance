using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed class ArtimationExecutionBindingTenantService
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private readonly TenantDbContext _db;
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ArtimationExecutionBindingTenantService(
        TenantDbContext db)
        : this(db, ArtimationConnectionExecutionAuthorityUnavailable.Instance)
    {
    }

    public ArtimationExecutionBindingTenantService(
        TenantDbContext db,
        IArtimationConnectionExecutionAuthority connectionAuthority)
    {
        _connectionAuthority = connectionAuthority ??
            throw new ArgumentNullException(nameof(connectionAuthority));
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public Task<ArtimationExecutionBindingState> CreateAsync(
        CreateArtimationExecutionBindingCommand command, CancellationToken cancellationToken = default) =>
        CreateCoreAsync(command, null, cancellationToken);

    internal Task<ArtimationExecutionBindingState> StageCreateAsync(
        CreateArtimationExecutionBindingCommand command, ArtimationConnectionAuthorityLease authority,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authority);
        return CreateCoreAsync(command, authority, cancellationToken);
    }

    private async Task<ArtimationExecutionBindingState> CreateCoreAsync(
        CreateArtimationExecutionBindingCommand command, ArtimationConnectionAuthorityLease? admittedAuthority,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Recipe);

        ValidateIdentity(command);

        ArtimationGovernanceRules
            .ValidateExecutionActor(
                command.Actor,
                command.TargetOrganizationId);

        ValidateRecipeDescriptor(
            command.Recipe);
        var executablePlan =
            RequireExecutablePlan(
                command.Recipe);

        var artifactVersion =
            await _db.Set<ArtifactDefinitionVersion>()
                .AsNoTracking()
                .Include(value => value.Definition)
                .Include(
                    value =>
                        value.FrameworkMappings)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command
                                .ArtifactDefinitionVersionId &&
                        value.ArtifactDefinitionId ==
                            command.ArtifactDefinitionId,
                    cancellationToken);

        if (artifactVersion is null)
        {
            throw new ArtimationNotFoundException(
                "Artifact Definition version was not found in the Target Organization tenant.");
        }

        ValidateArtifactRecipeOwnership(
            artifactVersion,
            command.Recipe,
            command.TargetOrganizationId);

        if (
            artifactVersion.ArtimationDefinitionId !=
                command.Recipe.ArtimationDefinitionId ||
            artifactVersion.ArtimationVersionId !=
                command.Recipe.ArtimationVersionId)
        {
            throw new ArtimationPolicyException(
                "artimation.binding.recipe_mismatch",
                "Artifact Definition version is not bound to the supplied Artimation recipe version.");
        }

        var connectionVersion =
            await _db.ArtimationConnectionVersions
                .AsNoTracking()
                .Include(value => value.Connection)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.ConnectionVersionId &&
                        value.ArtimationConnectionId ==
                            command.ConnectionId,
                    cancellationToken);

        if (connectionVersion is null)
        {
            throw new ArtimationNotFoundException(
                "Artimation Connection version was not found.");
        }

        var connection =
            connectionVersion.Connection;

        if (
            connection.TargetOrganizationId !=
                command.TargetOrganizationId)
        {
            throw new ArtimationPolicyException(
                "artimation.binding.connection_target_mismatch",
                "Artimation Connection belongs to another Target Organization.");
        }

        if (
            !string.Equals(
                connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            connection.CurrentPublishedVersionNumber !=
                connectionVersion.VersionNumber)
        {
            throw new ArtimationPolicyException(
                "artimation.binding.connection_inactive",
                "Only the current active Artimation Connection version may authorize a new execution.");
        }

        if (
            !string.Equals(
                connection.ServiceType,
                command.Recipe.ServiceType,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.binding.service_mismatch",
                "Recipe and connection service types do not match.");
        }

        if (
            !command.Recipe
                .SupportedCloudEnvironments
                .Contains(
                    connectionVersion.CloudEnvironment,
                    StringComparer.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.binding.cloud_unsupported",
                "Artimation recipe does not support the connection cloud environment.");
        }

        await using var ownedAuthority = admittedAuthority is null
            ? await _connectionAuthority.AcquireAsync(_db, command.TargetOrganizationId,
                command.ConnectionId, command.ConnectionVersionId, connectionVersion.Fingerprint, cancellationToken)
            : null;
        var connectionAuthority = admittedAuthority ?? ownedAuthority!;
        var verified = connectionAuthority.State.Descriptor;
        if (connectionAuthority.IsDisposed || connectionAuthority.IsCommitted || verified.TargetOrganizationId != command.TargetOrganizationId ||
            verified.ConnectionId != command.ConnectionId || verified.ConnectionVersionId != command.ConnectionVersionId ||
            verified.Fingerprint != connectionVersion.Fingerprint || verified.ServiceType != connection.ServiceType)
            throw new ArtimationPolicyException("artimation.binding.authority_mismatch",
                "The Connection authority does not match the exact staged execution.");

        var connectionHosts =
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    connectionVersion
                        .ApprovedHostsJson)
                .ToHashSet(
                    StringComparer
                        .OrdinalIgnoreCase);

        var missingHost =
            command.Recipe
                .DestinationHosts
                .FirstOrDefault(
                    host =>
                        !connectionHosts.Contains(
                            host));

        if (missingHost is not null)
        {
            throw new ArtimationPolicyException(
                "artimation.binding.destination_denied",
                $"Recipe destination '{missingHost}' is not authorized by the Target Organization connection.");
        }

        Guid? frameworkId = null;
        Guid? frameworkVersionId = null;

        if (command.AssessmentId.HasValue)
        {
            var assessment =
                await _db.Assessments
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                command.AssessmentId.Value,
                        cancellationToken);

            if (assessment is null)
            {
                throw new ArtimationNotFoundException(
                    "Assessment was not found in the Target Organization tenant.");
            }

            var requirement =
                await _db.Set<
                        AssessmentArtifactRequirement>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.AssessmentId ==
                                command.AssessmentId.Value &&
                            value.ArtifactDefinitionId ==
                                command.ArtifactDefinitionId,
                        cancellationToken);

            if (
                requirement is null ||
                requirement
                    .ArtifactDefinitionVersionId !=
                        command
                            .ArtifactDefinitionVersionId)
            {
                throw new ArtimationPolicyException(
                    "artimation.binding.assessment_requirement_mismatch",
                    "Assessment is not bound to the requested Artifact Definition version.");
            }

            if (
                requirement.ArtimationDefinitionId !=
                    command.Recipe
                        .ArtimationDefinitionId ||
                requirement.ArtimationVersionId !=
                    command.Recipe
                        .ArtimationVersionId)
            {
                throw new ArtimationPolicyException(
                    "artimation.binding.assessment_recipe_mismatch",
                    "Assessment requirement is not bound to the requested Artimation recipe version.");
            }

            frameworkId =
                assessment.FrameworkId;

            frameworkVersionId =
                assessment.FrameworkVersionId;
        }

        var relevantMappings =
            artifactVersion
                .FrameworkMappings
                .Where(
                    mapping =>
                        !frameworkVersionId.HasValue ||
                        mapping.FrameworkVersionId ==
                            frameworkVersionId.Value)
                .OrderBy(
                    mapping => mapping.Id)
                .Select(
                    mapping =>
                        new
                        {
                            mapping.Id,
                            mapping.FrameworkId,
                            mapping.FrameworkVersionId,
                            mapping.LogicalNodeId,
                            mapping.MappingScope
                        })
                .ToArray();

        var mappingFingerprint =
            ArtimationFingerprint
                .ComputeObject(
                    relevantMappings);

        var destinationProfileFingerprint =
            ArtimationFingerprint
                .ComputeObject(
                    new
                    {
                        connectionVersion
                            .CloudEnvironment,
                        RecipeDestinations =
                            command.Recipe
                                .DestinationHosts,
                        ConnectionApprovedHosts =
                            ArtimationGovernanceRules
                                .DeserializeStringArray(
                                    connectionVersion
                                        .ApprovedHostsJson),
                        ConnectionApprovedScopes =
                            ArtimationGovernanceRules
                                .DeserializeStringArray(
                                    connectionVersion
                                        .ApprovedScopesJson),
                        ConnectionApprovedFileRoots =
                            ArtimationGovernanceRules
                                .DeserializeStringArray(
                                    connectionVersion
                                        .ApprovedFileRootsJson),
                        ConnectionApprovedRegistryRoots =
                            ArtimationGovernanceRules
                                .DeserializeStringArray(
                                    connectionVersion
                                        .ApprovedRegistryRootsJson)
                    });

        var bindingFingerprint =
            ArtimationFingerprint
                .ComputeObject(
                    new
                    {
                        command.ExecutionId,
                        command.CorrelationId,
                        command.Actor.UserId,
                        command.Actor.ActorOrganizationId,
                        command.TargetOrganizationId,
                        command.Actor.AccessPath,
                        command.Actor.Designation,
                        command.Actor.AccessGrantId,
                        command.AssessmentId,
                        frameworkId,
                        frameworkVersionId,
                        command.ArtifactDefinitionId,
                        command.ArtifactDefinitionVersionId,
                        ArtifactDefinitionFingerprint =
                            artifactVersion.Fingerprint,
                        mappingFingerprint,
                        command.Recipe
                            .ArtimationDefinitionId,
                        command.Recipe
                            .ArtimationVersionId,
                        command.Recipe.SourceType,
                        command.Recipe
                            .OwnerOrganizationId,
                        command.Recipe.Fingerprint,
                                                ExecutablePlanSchemaVersion =
                            executablePlan.PlanSchemaVersion,
                        ExecutablePlanFingerprint =
                            executablePlan.Fingerprint,
                        WorkflowCompatibilityMode =
                            executablePlan.CompatibilityMode,command.Recipe.RunnerType,
                        command.Recipe.ServiceType,
                        command.ConnectionId,
                        command.ConnectionVersionId,
                        ConnectionFingerprint =
                            connectionVersion.Fingerprint,
                        connectionVersion
                            .CloudEnvironment,
                        destinationProfileFingerprint
                    });

        var existing =
            await _db.ArtimationExecutionBindings
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.ExecutionId ==
                            command.ExecutionId,
                    cancellationToken);

        if (existing is not null)
        {
            if (
                string.Equals(
                    existing.BindingFingerprint,
                    bindingFingerprint,
                    StringComparison.Ordinal))
            {
                if (admittedAuthority is null) await connectionAuthority.CommitAsync(cancellationToken);
                return State(existing);
            }

            throw new ArtimationConcurrencyException(
                "ExecutionId already exists with a different immutable Artimation authorization envelope.");
        }

        var binding =
            new ArtimationExecutionBinding
            {
                ExecutionId =
                    command.ExecutionId,
                CorrelationId =
                    command.CorrelationId,
                RequestedByUserId =
                    command.Actor.UserId,
                ActorOrganizationId =
                    command.Actor
                        .ActorOrganizationId,
                TargetOrganizationId =
                    command.TargetOrganizationId,
                AccessPath =
                    command.Actor.AccessPath,
                Designation =
                    command.Actor.Designation,
                AccessGrantId =
                    command.Actor.AccessGrantId,
                AssessmentId =
                    command.AssessmentId,
                FrameworkId =
                    frameworkId,
                FrameworkVersionId =
                    frameworkVersionId,
                ArtifactDefinitionId =
                    command.ArtifactDefinitionId,
                ArtifactDefinitionVersionId =
                    command
                        .ArtifactDefinitionVersionId,
                ArtifactDefinitionFingerprint =
                    artifactVersion.Fingerprint,
                ArtifactMappingFingerprint =
                    mappingFingerprint,
                ArtimationDefinitionId =
                    command.Recipe
                        .ArtimationDefinitionId,
                ArtimationVersionId =
                    command.Recipe
                        .ArtimationVersionId,
                RecipeSourceType =
                    command.Recipe.SourceType,
                RecipeOwnerOrganizationId =
                    command.Recipe
                        .OwnerOrganizationId,
                RecipeFingerprint =
                    command.Recipe.Fingerprint,
                                ExecutablePlanSchemaVersion =
                    executablePlan.PlanSchemaVersion,
                ExecutablePlanJson =
                    command.Recipe.ExecutablePlanJson!,
                ExecutablePlanFingerprint =
                    executablePlan.Fingerprint,
                WorkflowCompatibilityMode =
                    executablePlan.CompatibilityMode,RunnerType =
                    command.Recipe.RunnerType,
                ServiceType =
                    command.Recipe.ServiceType,
                ConnectionId =
                    command.ConnectionId,
                ConnectionVersionId =
                    command.ConnectionVersionId,
                ConnectionFingerprint =
                    connectionVersion.Fingerprint,
                CloudEnvironment =
                    connectionVersion
                        .CloudEnvironment,
                DestinationProfileFingerprint =
                    destinationProfileFingerprint,
                BindingFingerprint =
                    bindingFingerprint,
                AuthorizedAtUtc =
                    DateTime.UtcNow
            };

        _db.ArtimationExecutionBindings.Add(
            binding);

        _db.ArtimationAuditEvents.Add(
            new ArtimationAuditEvent
            {
                EventType =
                    "artimation.execution.authorized",
                ArtimationDefinitionId =
                    binding.ArtimationDefinitionId,
                ArtimationVersionId =
                    binding.ArtimationVersionId,
                ConnectionId =
                    binding.ConnectionId,
                ConnectionVersionId =
                    binding.ConnectionVersionId,
                ExecutionBindingId =
                    binding.Id,
                AssessmentId =
                    binding.AssessmentId,
                UserId =
                    binding.RequestedByUserId,
                ActorOrganizationId =
                    binding.ActorOrganizationId,
                TargetOrganizationId =
                    binding.TargetOrganizationId,
                AccessPath =
                    binding.AccessPath,
                Designation =
                    binding.Designation,
                AccessGrantId =
                    binding.AccessGrantId,
                MetadataJson =
                    JsonSerializer.Serialize(
                        new
                        {
                            binding.ExecutionId,
                            binding.CorrelationId,
                            binding.ArtifactDefinitionId,
                            binding.ArtifactDefinitionVersionId,
                            binding.ArtifactDefinitionFingerprint,
                            binding.ArtifactMappingFingerprint,
                            binding.RecipeFingerprint,
                                                        binding.ExecutablePlanSchemaVersion,
                            binding.ExecutablePlanFingerprint,
                            binding.WorkflowCompatibilityMode,binding.ConnectionFingerprint,
                            binding.DestinationProfileFingerprint,
                            binding.BindingFingerprint,
                            binding.RunnerType,
                            binding.ServiceType,
                            binding.CloudEnvironment
                        },
                        JsonOptions),
                OccurredAtUtc =
                    binding.AuthorizedAtUtc
            });

        if (admittedAuthority is null)
        {
            await _db.SaveChangesAsync(cancellationToken);
            await connectionAuthority.CommitAsync(cancellationToken);
        }

        return State(binding);
    }

    private static void ValidateIdentity(
        CreateArtimationExecutionBindingCommand command)
    {
        if (
            command.ExecutionId == Guid.Empty ||
            command.CorrelationId == Guid.Empty ||
            command.TargetOrganizationId == Guid.Empty ||
            command.ArtifactDefinitionId == Guid.Empty ||
            command.ArtifactDefinitionVersionId == Guid.Empty ||
            command.ConnectionId == Guid.Empty ||
            command.ConnectionVersionId == Guid.Empty)
        {
            throw new ArtimationPolicyException(
                "artimation.binding.identity.invalid",
                "Artimation execution binding requires non-empty execution, correlation, target, artifact, and connection identities.");
        }
    }

    private static void ValidateRecipeDescriptor(
        PublishedArtimationRecipeDescriptor recipe)
    {
        if (
            recipe.ArtimationDefinitionId ==
                Guid.Empty ||
            recipe.ArtimationVersionId ==
                Guid.Empty ||
            recipe.VersionNumber < 1 ||
            !ArtimationRecipeSourceTypes.All
                .Contains(recipe.SourceType) ||
            !ArtimationRunnerTypes.All
                .Contains(recipe.RunnerType) ||
            !ArtimationGovernanceRules
                .IsSha256(recipe.Fingerprint))
        {
            throw new ArtimationPolicyException(
                "artimation.binding.recipe.invalid",
                "Published Artimation recipe descriptor is invalid.");
        }

        _ =
            ArtimationGovernanceRules
                .NormalizeServiceType(
                    recipe.ServiceType);
    }

    private static ArtimationExecutablePlan RequireExecutablePlan(
        PublishedArtimationRecipeDescriptor recipe)
    {
        if (
            !recipe.ExecutablePlanSchemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(
                recipe.ExecutablePlanJson) ||
            string.IsNullOrWhiteSpace(
                recipe.ExecutablePlanFingerprint) ||
            string.IsNullOrWhiteSpace(
                recipe.WorkflowCompatibilityMode))
        {
            throw new ArtimationPolicyException(
                "artimation.binding.plan.required",
                "Published Artimation recipe does not contain a validated executable plan.");
        }

        ArtimationExecutablePlan plan;

        try
        {
            plan =
                ArtimationWorkflowCompiler
                    .ValidateCompiledPlan(
                        recipe.ExecutablePlanJson,
                        recipe.ExecutablePlanFingerprint,
                        recipe.RunnerType,
                        recipe.ServiceType);
        }
        catch (
            ArtimationValidationException exception)
        {
            throw new ArtimationPolicyException(
                "artimation.binding.plan.invalid",
                exception.Message);
        }

        if (
            recipe.ExecutablePlanSchemaVersion !=
                plan.PlanSchemaVersion ||
            !string.Equals(
                recipe.WorkflowCompatibilityMode,
                plan.CompatibilityMode,
                StringComparison.Ordinal))
        {
            throw new ArtimationPolicyException(
                "artimation.binding.plan.metadata_mismatch",
                "Published Artimation recipe executable-plan metadata does not match the verified plan.");
        }

        return plan;
    }
    private static void
        ValidateArtifactRecipeOwnership(
            ArtifactDefinitionVersion artifactVersion,
            PublishedArtimationRecipeDescriptor recipe,
            Guid targetOrganizationId)
    {
        var definition =
            artifactVersion.Definition;

        if (
            string.Equals(
                definition.SourceType,
                "Provider",
                StringComparison.Ordinal))
        {
            if (
                !string.Equals(
                    recipe.SourceType,
                    ArtimationRecipeSourceTypes.Provider,
                    StringComparison.Ordinal) ||
                !definition
                    .SourceOrganizationId
                    .HasValue ||
                recipe.OwnerOrganizationId !=
                    definition.SourceOrganizationId)
            {
                throw new ArtimationPolicyException(
                    "artimation.binding.provider_owner_mismatch",
                    "Provider Artifact Definition and Artimation recipe ownership do not match.");
            }

            return;
        }

        if (
            string.Equals(
                definition.SourceType,
                "Customer",
                StringComparison.Ordinal))
        {
            if (
                !string.Equals(
                    recipe.SourceType,
                    ArtimationRecipeSourceTypes.Organization,
                    StringComparison.Ordinal) ||
                recipe.OwnerOrganizationId !=
                    targetOrganizationId ||
                definition.SourceOrganizationId !=
                    targetOrganizationId)
            {
                throw new ArtimationPolicyException(
                    "artimation.binding.organization_owner_mismatch",
                    "Organization Artifact Definition and Artimation recipe ownership do not match the Target Organization.");
            }

            return;
        }

        if (
            string.Equals(
                definition.SourceType,
                "Arty",
                StringComparison.Ordinal) ||
            string.Equals(
                definition.SourceType,
                "Framework",
                StringComparison.Ordinal))
        {
            if (
                !string.Equals(
                    recipe.SourceType,
                    ArtimationRecipeSourceTypes.Arty,
                    StringComparison.Ordinal) ||
                recipe.OwnerOrganizationId.HasValue)
            {
                throw new ArtimationPolicyException(
                    "artimation.binding.system_owner_mismatch",
                    "System Artifact Definition requires an Arty-owned Artimation recipe.");
            }

            return;
        }

        throw new ArtimationPolicyException(
            "artimation.binding.artifact_source_invalid",
            $"Artifact Definition source '{definition.SourceType}' is not valid for Artimation execution.");
    }

    private static ArtimationExecutionBindingState
        State(
            ArtimationExecutionBinding binding)
    {
        return new ArtimationExecutionBindingState(
            binding.Id,
            binding.ExecutionId,
            binding.CorrelationId,
            binding.ActorOrganizationId,
            binding.TargetOrganizationId,
            binding.AssessmentId,
            binding.FrameworkId,
            binding.FrameworkVersionId,
            binding.ArtifactDefinitionId,
            binding.ArtifactDefinitionVersionId,
            binding.ArtimationDefinitionId,
            binding.ArtimationVersionId,
            binding.ConnectionId,
            binding.ConnectionVersionId,
            binding.RunnerType,
            binding.ServiceType,
            binding.CloudEnvironment,
            binding.BindingFingerprint,
            binding.AuthorizedAtUtc);
    }
}