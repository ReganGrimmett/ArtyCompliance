using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Technologies;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class TechnologyRegistryTenantServiceTests
{
    [Fact]
    public async Task BaselineSynchronization_IsIdempotent()
    {
        await using var db = CreateDb();

        var service =
            new TechnologyRegistryTenantService(db);

        var organizationId =
            Guid.NewGuid();

        var first =
            await service.SynchronizeBaselineAsync(
                organizationId,
                Actor());

        var second =
            await service.SynchronizeBaselineAsync(
                organizationId,
                Actor());

        Assert.True(first > 0);
        Assert.Equal(0, second);

        Assert.Equal(
            BaselineTechnologyCatalog.Items.Count,
            await db.TechnologyDefinitions.CountAsync());
    }

    [Fact]
    public async Task OrganizationTechnology_PreservesTargetOwnership()
    {
        await using var db = CreateDb();
        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var created =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        Assert.Equal(
            organizationId,
            created.OwnerOrganizationId);
    }

    [Fact]
    public async Task ProviderTechnology_PreservesProviderOwnership()
    {
        await using var db = CreateDb();
        var organizationId = Guid.NewGuid();
        var actor = Actor();
        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var created =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Provider,
                    "provider.security-tool",
                    Draft(),
                    actor));

        Assert.Equal(
            actor.ActorOrganizationId,
            created.OwnerOrganizationId);
    }

    [Fact]
    public async Task DraftVersion_CanBePublished()
    {
        await using var db = CreateDb();
        var organizationId = Guid.NewGuid();
        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var created =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var published =
            await service.PublishAsync(
                new PublishTechnologyVersionCommand(
                    organizationId,
                    created.TechnologyDefinitionId,
                    (
                        await db.TechnologyDefinitionVersions
                            .SingleAsync(
                                x =>
                                    x.TechnologyDefinitionId ==
                                        created.TechnologyDefinitionId)
                    ).Id,
                    created.ConcurrencyToken,
                    Actor()));

        Assert.Equal(
            TechnologyDefinitionVersionStates.Published,
            published.State);
    }

    [Fact]
    public async Task PublishedVersion_CannotReceiveNewOffering()
    {
        await using var db = CreateDb();
        var setup =
            await PublishedTechnologyAsync(db);

        var service =
            new TechnologyRegistryTenantService(db);

        await Assert.ThrowsAsync<
            TechnologyRegistryValidationException>(
                () =>
                    service.AddOfferingAsync(
                        new AddTechnologyOfferingCommand(
                            setup.OrganizationId,
                            setup.Definition.Id,
                            setup.Version.Id,
                            TechnologyCloudEnvironments.GCC,
                            TechnologyServiceModels.SaaS,
                            "GCC",
                            TechnologyOfferingAvailabilityStates.Available,
                            "{}",
                            Actor())));
    }

    [Fact]
    public async Task DraftOffering_StoresGCCHighMetadata()
    {
        await using var db = CreateDb();
        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var version =
            await db.TechnologyDefinitionVersions
                .SingleAsync(
                    x =>
                        x.TechnologyDefinitionId ==
                            definition.TechnologyDefinitionId);

        var offering =
            await service.AddOfferingAsync(
                new AddTechnologyOfferingCommand(
                    organizationId,
                    definition.TechnologyDefinitionId,
                    version.Id,
                    TechnologyCloudEnvironments.GCCHigh,
                    TechnologyServiceModels.SaaS,
                    "Government Community Cloud High",
                    TechnologyOfferingAvailabilityStates.Available,
                    """{"authorization":"FedRAMP"}""",
                    Actor()));

        Assert.Equal(
            TechnologyCloudEnvironments.GCCHigh,
            offering.CloudEnvironment);
    }

    [Fact]
    public async Task FrameworkMapping_RequiresLogicalNode()
    {
        await using var db = CreateDb();
        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var version =
            await db.TechnologyDefinitionVersions
                .SingleAsync(
                    x =>
                        x.TechnologyDefinitionId ==
                            definition.TechnologyDefinitionId);

        await Assert.ThrowsAsync<
            TechnologyRegistryValidationException>(
                () =>
                    service.AddMappingAsync(
                        new AddTechnologyMappingCommand(
                            organizationId,
                            definition.TechnologyDefinitionId,
                            version.Id,
                            TechnologyMappingTypes.Framework,
                            Guid.NewGuid(),
                            null,
                            null,
                            TechnologyReferenceModes.Live,
                            null,
                            Actor())));
    }

    [Fact]
    public async Task PinnedMapping_RequiresTargetVersion()
    {
        await using var db = CreateDb();
        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var version =
            await db.TechnologyDefinitionVersions
                .SingleAsync(
                    x =>
                        x.TechnologyDefinitionId ==
                            definition.TechnologyDefinitionId);

        await Assert.ThrowsAsync<
            TechnologyRegistryValidationException>(
                () =>
                    service.AddMappingAsync(
                        new AddTechnologyMappingCommand(
                            organizationId,
                            definition.TechnologyDefinitionId,
                            version.Id,
                            TechnologyMappingTypes.Document,
                            Guid.NewGuid(),
                            null,
                            null,
                            TechnologyReferenceModes.Pinned,
                            null,
                            Actor())));
    }

    [Fact]
    public async Task AssessmentScope_RequiresPublishedVersion()
    {
        await using var db = CreateDb();

        var assessment =
            Assessment();

        db.Add(assessment);
        await db.SaveChangesAsync();

        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var definition =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var version =
            await db.TechnologyDefinitionVersions
                .SingleAsync(
                    x =>
                        x.TechnologyDefinitionId ==
                            definition.TechnologyDefinitionId);

        await Assert.ThrowsAsync<
            TechnologyRegistryValidationException>(
                () =>
                    service.AddToAssessmentAsync(
                        new AddAssessmentTechnologyCommand(
                            organizationId,
                            assessment.Id,
                            definition.TechnologyDefinitionId,
                            version.Id,
                            null,
                            "In scope",
                            null,
                            Actor())));
    }

    [Fact]
    public async Task AssessmentScope_SnapshotsExactPublishedVersion()
    {
        await using var db = CreateDb();

        var assessment =
            Assessment();

        db.Add(assessment);
        await db.SaveChangesAsync();

        var setup =
            await PublishedTechnologyAsync(db);

        var service =
            new TechnologyRegistryTenantService(db);

        var result =
            await service.AddToAssessmentAsync(
                new AddAssessmentTechnologyCommand(
                    setup.OrganizationId,
                    assessment.Id,
                    setup.Definition.Id,
                    setup.Version.Id,
                    null,
                    "Boundary component",
                    null,
                    Actor()));

        Assert.Equal(
            setup.Version.Id,
            result.TechnologyDefinitionVersionId);

        Assert.Equal(
            setup.Version.Name,
            result.DisplayName);
    }

    [Fact]
    public async Task ArchiveAndRestore_AreAudited()
    {
        await using var db = CreateDb();

        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var created =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var archived =
            await service.ArchiveAsync(
                organizationId,
                created.TechnologyDefinitionId,
                created.ConcurrencyToken,
                "No longer used.",
                Actor());

        var restored =
            await service.RestoreAsync(
                organizationId,
                created.TechnologyDefinitionId,
                archived.ConcurrencyToken,
                "Returned to service.",
                Actor());

        Assert.False(restored.IsArchived);

        Assert.Contains(
            db.TechnologyRegistryAuditEvents,
            x =>
                x.EventType ==
                    "technology.archived");

        Assert.Contains(
            db.TechnologyRegistryAuditEvents,
            x =>
                x.EventType ==
                    "technology.restored");
    }

    [Fact]
    public async Task StaleToken_IsRejected()
    {
        await using var db = CreateDb();

        var organizationId = Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var created =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        await Assert.ThrowsAsync<
            TechnologyRegistryConcurrencyException>(
                () =>
                    service.CreateDraftVersionAsync(
                        new CreateTechnologyVersionCommand(
                            organizationId,
                            created.TechnologyDefinitionId,
                            Guid.NewGuid(),
                            Draft(),
                            Actor())));
    }

    private static async Task<TechnologyRegistryTenantService>
        PreparedServiceAsync(
            TenantDbContext db,
            Guid organizationId)
    {
        var service =
            new TechnologyRegistryTenantService(db);

        await service.SynchronizeBaselineAsync(
            organizationId,
            Actor());

        return service;
    }

    private static async Task<PublishedSetup>
        PublishedTechnologyAsync(
            TenantDbContext db)
    {
        var organizationId =
            Guid.NewGuid();

        var service =
            await PreparedServiceAsync(
                db,
                organizationId);

        var created =
            await service.CreateAsync(
                new CreateTechnologyCommand(
                    organizationId,
                    TechnologyDefinitionScopes.Organization,
                    "custom.security-tool",
                    Draft(),
                    Actor()));

        var definition =
            await db.TechnologyDefinitions
                .SingleAsync(
                    x =>
                        x.Id ==
                            created.TechnologyDefinitionId);

        var version =
            await db.TechnologyDefinitionVersions
                .SingleAsync(
                    x =>
                        x.TechnologyDefinitionId ==
                            definition.Id);

        await service.PublishAsync(
            new PublishTechnologyVersionCommand(
                organizationId,
                definition.Id,
                version.Id,
                definition.ConcurrencyToken,
                Actor()));

        return new PublishedSetup(
            organizationId,
            definition,
            version);
    }

    private static TechnologyDefinitionDraft Draft()
    {
        return new TechnologyDefinitionDraft(
            "Custom Security Tool",
            "Example Vendor",
            "Security Tool",
            "security",
            "endpoint-security",
            "Custom Technology",
            null,
            null,
            "{}");
    }

    private static Assessment Assessment()
    {
        return new Assessment
        {
            Name = "Technology Assessment",
            Framework = "CMMC",
            Level = "2",
            Revision = "2",
            AssessmentType = "Self",
            Status = "In Progress",
            WorkflowState = "InProgress"
        };
    }

    private static DefinitionActorContext Actor()
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "DirectMember",
            null,
            null);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }

    private sealed record PublishedSetup(
        Guid OrganizationId,
        TechnologyDefinition Definition,
        TechnologyDefinitionVersion Version);
}