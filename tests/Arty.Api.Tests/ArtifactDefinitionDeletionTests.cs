using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactDefinitionDeletionTests
{
    [Fact]
    public async Task
        UnusedNeverPublishedDraft_CanBeDeleted_WhileAuditIsRetained()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateDraftAsync(
                service,
                organizationId);

        var plan =
            await service.GetRemovalPlanAsync(
                created.Id);

        Assert.Equal(
            ArtifactDefinitionRemovalActions.Delete,
            plan.Action);

        var deleted =
            await service.DeleteUnusedDraftAsync(
                new DeleteArtifactDefinitionCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    Actor(
                        organizationId)));

        Assert.Equal(
            created.Id,
            deleted.ArtifactDefinitionId);

        Assert.False(
            await db.ArtifactDefinitions
                .AnyAsync(
                    value =>
                        value.Id ==
                            created.Id));

        var eventTypes =
            await db.ArtifactDefinitionAuditEvents
                .Where(
                    value =>
                        value.ArtifactDefinitionId ==
                            created.Id)
                .OrderBy(
                    value =>
                        value.OccurredAtUtc)
                .Select(
                    value =>
                        value.EventType)
                .ToArrayAsync();

        Assert.Contains(
            "artifact_definition.created",
            eventTypes);

        Assert.Contains(
            "artifact_definition.deleted",
            eventTypes);
    }

    [Fact]
    public async Task
        Delete_RequiresCurrentConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateDraftAsync(
                service,
                organizationId);

        await Assert.ThrowsAsync<
            ArtifactDefinitionConcurrencyException>(
                () =>
                    service.DeleteUnusedDraftAsync(
                        new DeleteArtifactDefinitionCommand(
                            created.Id,
                            Guid.NewGuid(),
                            Actor(
                                organizationId))));
    }

    [Fact]
    public async Task
        PublishedDefinition_RemovalPlanRequiresRetirement()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateDraftAsync(
                service,
                organizationId);

        var definition =
            await db.ArtifactDefinitions
                .SingleAsync(
                    value =>
                        value.Id ==
                            created.Id);

        definition.Status =
            "Published";

        definition.CurrentPublishedVersionNumber =
            1;

        await db.SaveChangesAsync();

        var plan =
            await service.GetRemovalPlanAsync(
                created.Id);

        Assert.Equal(
            ArtifactDefinitionRemovalActions.Retire,
            plan.Action);
    }

    [Fact]
    public async Task
        PersistedStableReference_BlocksPhysicalDeletion()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateDraftAsync(
                service,
                organizationId);

        db.ArtifactEvidenceRequests.Add(
            new ArtifactEvidenceRequest
            {
                RequestNumber =
                    $"ER-{Guid.NewGuid():N}",

                AssessmentId =
                    Guid.NewGuid(),

                TargetOrganizationId =
                    organizationId,

                ArtifactDefinitionId =
                    created.Id,

                Title =
                    "Governed deletion reference",

                EvidenceNeeded =
                    "Evidence",

                RequestedByUserId =
                    Guid.NewGuid(),

                RecipientOrganizationId =
                    organizationId
            });

        await db.SaveChangesAsync();

        var plan =
            await service.GetRemovalPlanAsync(
                created.Id);

        Assert.Equal(
            ArtifactDefinitionRemovalActions.Retire,
            plan.Action);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    service.DeleteUnusedDraftAsync(
                        new DeleteArtifactDefinitionCommand(
                            created.Id,
                            created.ConcurrencyToken,
                            Actor(
                                organizationId))));
    }

    [Fact]
    public async Task
        DirectDbContextDeletion_RemainsFailClosed()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateDraftAsync(
                service,
                organizationId);

        var definition =
            await db.ArtifactDefinitions
                .SingleAsync(
                    value =>
                        value.Id ==
                            created.Id);

        db.ArtifactDefinitions.Remove(
            definition);

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        db.SaveChangesAsync());

        Assert.Contains(
            "governed",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<
        ArtifactDefinitionRegistryState>
        CreateDraftAsync(
            ArtifactDefinitionTenantService service,
            Guid organizationId)
    {
        return await service.CreateAsync(
            new CreateArtifactDefinitionCommand(
                organizationId,
                $"artifact-{Guid.NewGuid():N}",
                ArtifactDefinitionSourceTypes.Customer,
                organizationId,
                Actor(
                    organizationId)));
    }

    private static DefinitionActorContext
        Actor(
            Guid organizationId)
    {
        return
            new DefinitionActorContext(
                Guid.NewGuid(),
                organizationId,
                "DirectMember",
                null,
                null);
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}