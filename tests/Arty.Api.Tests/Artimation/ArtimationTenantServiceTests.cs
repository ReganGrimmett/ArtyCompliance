using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationTenantServiceTests
{
    [Fact]
    public async Task Provider_recipe_publishes_and_returns_descriptor()
    {
        var provider =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new ArtimationRecipeTenantService(db);

        var actor =
            DirectActor(provider);

        var definition =
            await service.CreateAsync(
                new CreateArtimationDefinitionCommand(
                    "provider.graph",
                    ArtimationRecipeSourceTypes.Provider,
                    provider,
                    provider,
                    actor));

        var saved =
            await service.SaveDraftAsync(
                new SaveArtimationRecipeDraftCommand(
                    definition.Id,
                    definition.ConcurrencyToken,
                    RecipeDraft(),
                    actor));

        var descriptor =
            await service.PublishAsync(
                new PublishArtimationRecipeCommand(
                    definition.Id,
                    saved.ConcurrencyToken,
                    actor));

        Assert.Equal(
            ArtimationRecipeSourceTypes.Provider,
            descriptor.SourceType);

        Assert.Equal(
            provider,
            descriptor.OwnerOrganizationId);

        Assert.True(
            ArtimationGovernanceRules
                .IsSha256(
                    descriptor.Fingerprint));
    }

    [Fact]
    public async Task Provider_recipe_requires_direct_owner_workspace()
    {
        var provider =
            Guid.NewGuid();

        var client =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new ArtimationRecipeTenantService(db);

        var delegated =
            ProviderActor(
                provider,
                client);

        await Assert.ThrowsAsync<
            ArtimationValidationException>(
                () =>
                    service.CreateAsync(
                        new CreateArtimationDefinitionCommand(
                            "provider.graph",
                            ArtimationRecipeSourceTypes.Provider,
                            provider,
                            provider,
                            delegated)));
    }

    [Fact]
    public async Task Target_connection_publish_is_versioned()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new ArtimationConnectionTenantService(db);

        var actor =
            DirectActor(target);

        var connection =
            await service.CreateAsync(
                new CreateArtimationConnectionCommand(
                    target,
                    "graph",
                    "microsoft.graph",
                    actor));

        var version =
            await service.PublishVersionAsync(
                new PublishArtimationConnectionVersionCommand(
                    connection.Id,
                    connection.ConcurrencyToken,
                    ConnectionDraft(),
                    actor));

        Assert.Equal(
            1,
            version.VersionNumber);

        Assert.Equal(
            target,
            version.TargetOrganizationId);

        Assert.True(
            ArtimationGovernanceRules
                .IsSha256(
                    version.Fingerprint));
    }

    [Fact]
    public async Task Target_member_can_bind_provider_recipe()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.Commercial);

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        var result =
            await service.CreateAsync(
                fixture.Command(
                    DirectActor(
                        fixture.TargetOrganizationId)));

        Assert.Equal(
            fixture.TargetOrganizationId,
            result.TargetOrganizationId);

        Assert.Equal(
            fixture.Recipe.ArtimationVersionId,
            result.ArtimationVersionId);
    }

    [Fact]
    public async Task Provider_delegated_actor_can_bind_provider_recipe()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.Commercial);

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        var result =
            await service.CreateAsync(
                fixture.Command(
                    ProviderActor(
                        fixture.ProviderOrganizationId,
                        fixture.TargetOrganizationId)));

        Assert.Equal(
            fixture.ProviderOrganizationId,
            result.ActorOrganizationId);

        Assert.Equal(
            fixture.TargetOrganizationId,
            result.TargetOrganizationId);
    }

    [Fact]
    public async Task Binding_denies_wrong_target()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.Commercial);

        var wrongTarget =
            Guid.NewGuid();

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        await Assert.ThrowsAsync<
            ArtimationPolicyException>(
                () =>
                    service.CreateAsync(
                        fixture.Command(
                            DirectActor(
                                wrongTarget)) with
                        {
                            TargetOrganizationId =
                                wrongTarget
                        }));
    }

    [Fact]
    public async Task Binding_denies_recipe_version_mismatch()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.Commercial);

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        var invalidRecipe =
            fixture.Recipe with
            {
                ArtimationVersionId =
                    Guid.NewGuid()
            };

        await Assert.ThrowsAsync<
            ArtimationPolicyException>(
                () =>
                    service.CreateAsync(
                        fixture.Command(
                            DirectActor(
                                fixture
                                    .TargetOrganizationId)) with
                        {
                            Recipe =
                                invalidRecipe
                        }));
    }

    [Fact]
    public async Task Binding_denies_unsupported_cloud()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.GCCHigh);

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        await Assert.ThrowsAsync<
            ArtimationPolicyException>(
                () =>
                    service.CreateAsync(
                        fixture.Command(
                            DirectActor(
                                fixture
                                    .TargetOrganizationId))));
    }

    [Fact]
    public async Task Binding_is_idempotent_and_conflicts_on_changed_envelope()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.Commercial);

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        var command =
            fixture.Command(
                DirectActor(
                    fixture.TargetOrganizationId));

        var first =
            await service.CreateAsync(command);

        var second =
            await service.CreateAsync(command);

        Assert.Equal(
            first.Id,
            second.Id);

        Assert.Equal(
            1,
            await fixture.TargetDb
                .ArtimationExecutionBindings
                .CountAsync());

        await Assert.ThrowsAsync<
            ArtimationConcurrencyException>(
                () =>
                    service.CreateAsync(
                        command with
                        {
                            CorrelationId =
                                Guid.NewGuid()
                        }));
    }

    [Fact]
    public async Task Assessment_binding_captures_framework_context()
    {
        var fixture =
            await CreateBindingFixtureAsync(
                TechnologyCloudEnvironments.Commercial);

        var frameworkId =
            Guid.NewGuid();

        var frameworkVersionId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Name =
                    "CMMC Assessment",
                Framework =
                    "CMMC",
                Level =
                    "2",
                Revision =
                    "2.0",
                AssessmentType =
                    "Readiness",
                Status =
                    "Active",
                CreationMode =
                    "Manual",
                VersionNumber =
                    1,
                ConcurrencyToken =
                    Guid.NewGuid(),
                FrameworkId =
                    frameworkId,
                FrameworkVersionId =
                    frameworkVersionId
            };

        fixture.TargetDb.Assessments.Add(
            assessment);

        fixture.TargetDb.Set<
                AssessmentArtifactRequirement>()
            .Add(
                new AssessmentArtifactRequirement
                {
                    AssessmentId =
                        assessment.Id,
                    ArtifactDefinitionId =
                        fixture
                            .ArtifactDefinitionId,
                    ArtifactDefinitionVersionId =
                        fixture
                            .ArtifactDefinitionVersionId,
                    DefinitionKey =
                        "provider.artifact",
                    Name =
                        "Provider Artifact",
                    ArtifactType =
                        "Screenshot",
                    RequirementLevel =
                        "Required",
                    CollectionMethod =
                        "Automatic",
                    ExpectedEvidenceMetadataJson =
                        "{}",
                    ArtimationDefinitionId =
                        fixture.Recipe
                            .ArtimationDefinitionId,
                    ArtimationVersionId =
                        fixture.Recipe
                            .ArtimationVersionId,
                    Status =
                        "Pending",
                    MaterializedAtUtc =
                        DateTime.UtcNow,
                    ConcurrencyToken =
                        Guid.NewGuid()
                });

        await fixture.TargetDb
            .SaveChangesAsync();

        var service =
            new ArtimationExecutionBindingTenantService(
                fixture.TargetDb);

        var result =
            await service.CreateAsync(
                fixture.Command(
                    DirectActor(
                        fixture.TargetOrganizationId)) with
                {
                    AssessmentId =
                        assessment.Id
                });

        Assert.Equal(
            frameworkId,
            result.FrameworkId);

        Assert.Equal(
            frameworkVersionId,
            result.FrameworkVersionId);
    }

    private static async Task<BindingFixture>
        CreateBindingFixtureAsync(
            string connectionCloud)
    {
        var provider =
            Guid.NewGuid();

        var target =
            Guid.NewGuid();

        var providerDb =
            CreateDb();

        var targetDb =
            CreateDb();

        var recipeService =
            new ArtimationRecipeTenantService(
                providerDb);

        var providerActor =
            DirectActor(provider);

        var definition =
            await recipeService.CreateAsync(
                new CreateArtimationDefinitionCommand(
                    "provider.graph",
                    ArtimationRecipeSourceTypes.Provider,
                    provider,
                    provider,
                    providerActor));

        var saved =
            await recipeService.SaveDraftAsync(
                new SaveArtimationRecipeDraftCommand(
                    definition.Id,
                    definition.ConcurrencyToken,
                    RecipeDraft(),
                    providerActor));

        var recipe =
            await recipeService.PublishAsync(
                new PublishArtimationRecipeCommand(
                    definition.Id,
                    saved.ConcurrencyToken,
                    providerActor));

        var artifactDefinition =
            new ArtifactDefinition
            {
                Key =
                    "provider.artifact",
                SourceType =
                    "Provider",
                SourceOrganizationId =
                    provider,
                Status =
                    "Published",
                CurrentPublishedVersionNumber =
                    1,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var artifactVersion =
            new ArtifactDefinitionVersion
            {
                ArtifactDefinitionId =
                    artifactDefinition.Id,
                VersionNumber =
                    1,
                Name =
                    "Provider Artifact",
                ArtifactType =
                    "Screenshot",
                RequirementLevel =
                    "Required",
                CollectionMethod =
                    "Automatic",
                ExpectedEvidenceMetadataJson =
                    "{}",
                ArtimationDefinitionId =
                    recipe
                        .ArtimationDefinitionId,
                ArtimationVersionId =
                    recipe
                        .ArtimationVersionId,
                Fingerprint =
                    new string('a', 64)
            };

        targetDb.AddRange(
            artifactDefinition,
            artifactVersion);

        await targetDb.SaveChangesAsync();

        var connectionService =
            new ArtimationConnectionTenantService(
                targetDb);

        var targetActor =
            DirectActor(target);

        var connection =
            await connectionService.CreateAsync(
                new CreateArtimationConnectionCommand(
                    target,
                    "graph",
                    "microsoft.graph",
                    targetActor));

        var connectionVersion =
            await connectionService
                .PublishVersionAsync(
                    new PublishArtimationConnectionVersionCommand(
                        connection.Id,
                        connection.ConcurrencyToken,
                        ConnectionDraft() with
                        {
                            CloudEnvironment =
                                connectionCloud
                        },
                        targetActor));

        return new BindingFixture(
            provider,
            target,
            providerDb,
            targetDb,
            recipe,
            artifactDefinition.Id,
            artifactVersion.Id,
            connection.Id,
            connectionVersion.ConnectionVersionId);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artimation-services-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(options);
    }

    private static ArtimationRecipeDraft RecipeDraft()
    {
        return new ArtimationRecipeDraft(
            "Microsoft Graph Evidence",
            "Collect governed evidence.",
            1,
            ArtimationRunnerTypes.Web,
            "microsoft.graph",
            """
            {
              "steps": [
                {
                  "kind": "Screenshot",
                  "selector": "#evidence"
                }
              ]
            }
            """,
            new[]
            {
                TechnologyCloudEnvironments.Commercial
            },
            new[]
            {
                "portal.example.com"
            });
    }

    private static ArtimationConnectionVersionDraft
        ConnectionDraft()
    {
        return new ArtimationConnectionVersionDraft(
            TechnologyCloudEnvironments.Commercial,
            ArtimationAuthenticationModes.ApplicationOAuth,
            "secretref:keyvault:graph-connection",
            new[]
            {
                "portal.example.com"
            },
            new[]
            {
                "Policy.Read.All"
            },
            Array.Empty<string>(),
            Array.Empty<string>(),
            "{}");
    }

    private static ArtimationActorContext DirectActor(
        Guid organizationId)
    {
        return new ArtimationActorContext(
            Guid.NewGuid(),
            organizationId,
            organizationId,
            "DirectMember",
            null,
            null);
    }

    private static ArtimationActorContext ProviderActor(
        Guid providerOrganizationId,
        Guid targetOrganizationId)
    {
        return new ArtimationActorContext(
            Guid.NewGuid(),
            providerOrganizationId,
            targetOrganizationId,
            "ProviderDelegated",
            null,
            Guid.NewGuid());
    }

    private sealed record BindingFixture(
        Guid ProviderOrganizationId,
        Guid TargetOrganizationId,
        TenantDbContext ProviderDb,
        TenantDbContext TargetDb,
        PublishedArtimationRecipeDescriptor Recipe,
        Guid ArtifactDefinitionId,
        Guid ArtifactDefinitionVersionId,
        Guid ConnectionId,
        Guid ConnectionVersionId)
    {
        public CreateArtimationExecutionBindingCommand Command(
            ArtimationActorContext actor)
        {
            return new CreateArtimationExecutionBindingCommand(
                Guid.NewGuid(),
                Guid.NewGuid(),
                TargetOrganizationId,
                null,
                ArtifactDefinitionId,
                ArtifactDefinitionVersionId,
                ConnectionId,
                ConnectionVersionId,
                Recipe,
                actor);
        }
    }
}