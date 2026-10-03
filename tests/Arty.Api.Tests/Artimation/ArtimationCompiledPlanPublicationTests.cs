using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationCompiledPlanPublicationTests
{
    [Fact]
    public async Task Graph_publication_persists_immutable_compiled_plan()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new ArtimationRecipeTenantService(
                db);

        var actor =
            DirectActor(
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateArtimationDefinitionCommand(
                    "provider.compiled.graph",
                    ArtimationRecipeSourceTypes.Provider,
                    organizationId,
                    organizationId,
                    actor));

        var draft =
            GraphDraft();

        var normalized =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(
                    draft);

        var expectedRecipeFingerprint =
            ArtimationFingerprint.ComputeRecipe(
                normalized);

        var saved =
            await service.SaveDraftAsync(
                new SaveArtimationRecipeDraftCommand(
                    definition.Id,
                    definition.ConcurrencyToken,
                    draft,
                    actor));

        var descriptor =
            await service.PublishAsync(
                new PublishArtimationRecipeCommand(
                    definition.Id,
                    saved.ConcurrencyToken,
                    actor));

        var version =
            await db.ArtimationVersions
                .SingleAsync();

        Assert.Equal(
            expectedRecipeFingerprint,
            descriptor.Fingerprint);

        Assert.Equal(
            expectedRecipeFingerprint,
            version.Fingerprint);

        Assert.Equal(
            ArtimationExecutablePlanVersions.Current,
            version.ExecutablePlanSchemaVersion);

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.TypedGraph,
            version.WorkflowCompatibilityMode);

        Assert.NotNull(
            version.ExecutablePlanJson);

        Assert.NotNull(
            version.ExecutablePlanFingerprint);

        Assert.Equal(
            64,
            version.ExecutablePlanFingerprint!.Length);

        using var planDocument =
            JsonDocument.Parse(
                version.ExecutablePlanJson!);

        Assert.Equal(
            ArtimationExecutablePlanVersions.Current,
            planDocument
                .RootElement
                .GetProperty("planSchemaVersion")
                .GetInt32());

        Assert.Equal(
            version.ExecutablePlanFingerprint,
            planDocument
                .RootElement
                .GetProperty("fingerprint")
                .GetString());
    }

    [Fact]
    public async Task Legacy_publication_keeps_recipe_fingerprint_and_persists_compatibility_plan()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new ArtimationRecipeTenantService(
                db);

        var actor =
            DirectActor(
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateArtimationDefinitionCommand(
                    "provider.legacy.compiled",
                    ArtimationRecipeSourceTypes.Provider,
                    organizationId,
                    organizationId,
                    actor));

        var draft =
            LegacyDraft();

        var normalized =
            ArtimationGovernanceRules
                .NormalizeRecipeDraft(
                    draft);

        var expectedRecipeFingerprint =
            ArtimationFingerprint.ComputeRecipe(
                normalized);

        var saved =
            await service.SaveDraftAsync(
                new SaveArtimationRecipeDraftCommand(
                    definition.Id,
                    definition.ConcurrencyToken,
                    draft,
                    actor));

        await service.PublishAsync(
            new PublishArtimationRecipeCommand(
                definition.Id,
                saved.ConcurrencyToken,
                actor));

        var version =
            await db.ArtimationVersions
                .SingleAsync();

        Assert.Equal(
            expectedRecipeFingerprint,
            version.Fingerprint);

        Assert.Equal(
            ArtimationWorkflowCompatibilityModes.LegacyOpaqueRecipe,
            version.WorkflowCompatibilityMode);

        Assert.Equal(
            ArtimationExecutablePlanVersions.Current,
            version.ExecutablePlanSchemaVersion);

        Assert.Contains(
            "legacy-root",
            version.ExecutablePlanJson!,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Invalid_graph_is_rejected_before_draft_mutation()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new ArtimationRecipeTenantService(
                db);

        var actor =
            DirectActor(
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateArtimationDefinitionCommand(
                    "provider.invalid.graph",
                    ArtimationRecipeSourceTypes.Provider,
                    organizationId,
                    organizationId,
                    actor));

        var invalidDraft =
            GraphDraft() with
            {
                RecipeJson =
                    """
                    {
                      "graphVersion": 2,
                      "entryNodeId": "retry",
                      "nodes": [
                        {
                          "id": "retry",
                          "type": "retry",
                          "targetNode": "missing",
                          "maxAttempts": 2,
                          "baseDelaySeconds": 1
                        }
                      ]
                    }
                    """
            };

        var exception =
            await Assert.ThrowsAsync<
                ArtimationValidationException>(
                    () =>
                        service.SaveDraftAsync(
                            new SaveArtimationRecipeDraftCommand(
                                definition.Id,
                                definition.ConcurrencyToken,
                                invalidDraft,
                                actor)));

        Assert.Equal(
            "artimation.workflow.reference.missing",
            exception.Code);

        var persisted =
            await db.ArtimationDefinitions
                .SingleAsync();

        Assert.Null(
            persisted.DraftRecipeJson);

        Assert.Null(
            persisted.DraftBaseVersionNumber);
    }

    [Fact]
    public async Task Historical_version_without_compiled_plan_remains_readable()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var definition =
            new ArtimationDefinition
            {
                Key =
                    "provider.historical",
                SourceType =
                    ArtimationRecipeSourceTypes.Provider,
                OwnerOrganizationId =
                    organizationId,
                Status =
                    ArtimationLifecycleStatuses.Published,
                CurrentPublishedVersionNumber =
                    1,
                CreatedAtUtc =
                    DateTime.UtcNow
            };

        var historicalFingerprint =
            new string(
                'a',
                64);

        var version =
            new ArtimationVersion
            {
                ArtimationDefinitionId =
                    definition.Id,
                VersionNumber =
                    1,
                Name =
                    "Historical Recipe",
                Description =
                    "Pre-Step-241D published version.",
                SchemaVersion =
                    ArtimationWorkflowSchemaVersions.LegacySequential,
                RunnerType =
                    ArtimationRunnerTypes.Windows,
                ServiceType =
                    "legacy.service",
                RecipeJson =
                    """{"operation":"historical"}""",
                SupportedCloudEnvironmentsJson =
                    """["Commercial"]""",
                DestinationHostsJson =
                    "[]",
                Fingerprint =
                    historicalFingerprint,
                ExecutablePlanSchemaVersion =
                    null,
                ExecutablePlanJson =
                    null,
                ExecutablePlanFingerprint =
                    null,
                WorkflowCompatibilityMode =
                    null,
                PublishedAtUtc =
                    DateTime.UtcNow
            };

        db.ArtimationDefinitions.Add(
            definition);

        db.ArtimationVersions.Add(
            version);

        await db.SaveChangesAsync();

        var service =
            new ArtimationRecipeTenantService(
                db);

        var descriptor =
            await service.GetPublishedDescriptorAsync(
                definition.Id,
                version.Id);

        Assert.Equal(
            historicalFingerprint,
            descriptor.Fingerprint);

        Assert.Equal(
            1,
            descriptor.VersionNumber);

        var persistedVersion =
            await db.ArtimationVersions
                .SingleAsync();

        Assert.Null(
            persistedVersion.ExecutablePlanJson);

        Assert.Null(
            persistedVersion.ExecutablePlanFingerprint);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artimation-compiled-plan-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }

    private static ArtimationRecipeDraft GraphDraft()
    {
        return new ArtimationRecipeDraft(
            "Compiled Graph",
            "Compiled workflow publication.",
            ArtimationWorkflowSchemaVersions.Graph,
            ArtimationRunnerTypes.Windows,
            "microsoft.graph",
            """
            {
              "graphVersion": 2,
              "entryNodeId": "collect",
              "variables": [
                {
                  "name": "tenantId",
                  "type": "string",
                  "required": true
                }
              ],
              "outputs": [
                {
                  "name": "evidence",
                  "type": "file",
                  "source": "collect.output"
                }
              ],
              "nodes": [
                {
                  "id": "collect",
                  "type": "action",
                  "actionType": "windows.system-info", "actionVersion": 1
                }
              ]
            }
            """,
            new[]
            {
                TechnologyCloudEnvironments.Commercial
            },
            Array.Empty<string>());
    }

    private static ArtimationRecipeDraft LegacyDraft()
    {
        return new ArtimationRecipeDraft(
            "Legacy Recipe",
            "Legacy compatibility publication.",
            ArtimationWorkflowSchemaVersions.LegacySequential,
            ArtimationRunnerTypes.Windows,
            "legacy.service",
            """
            {
              "operation": "legacy-collector",
              "tokenBehavior": "provider-defined"
            }
            """,
            new[]
            {
                TechnologyCloudEnvironments.Commercial
            },
            Array.Empty<string>());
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
}