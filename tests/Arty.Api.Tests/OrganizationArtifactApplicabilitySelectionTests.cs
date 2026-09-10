using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactApplicabilitySelectionTests
{
    [Fact]
    public async Task
        Create_PersistsApplicabilityAndDetailProjectsSnapshots()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        var artifact =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Production Evidence",
                new[]
                {
                    new OrganizationArtifactApplicabilitySelectionInput(
                        environment.Id,
                        new[]
                        {
                            production.Id
                        })
                });

        var detail =
            await service.GetAsync(
                target,
                artifact.ArtifactId);

        Assert.NotNull(
            detail);

        var selected =
            Assert.Single(
                detail!.Applicability!);

        Assert.Equal(
            environment.Id,
            selected.DefinitionId);

        Assert.Equal(
            "environment",
            selected.StableKey);

        var value =
            Assert.Single(
                selected.Values);

        Assert.Equal(
            production.Id,
            value.ValueId);

        Assert.Equal(
            "production",
            value.StableKey);
    }

    [Fact]
    public async Task
        SingleSelectionDefinition_RejectsMultipleValues()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var development =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Development",
                    null,
                    10,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    CreateArtifactAsync(
                        service,
                        target,
                        actor,
                        "Invalid Evidence",
                        new[]
                        {
                            new OrganizationArtifactApplicabilitySelectionInput(
                                environment.Id,
                                new[]
                                {
                                    production.Id,
                                    development.Id
                                })
                        }));

        Assert.Equal(
            "artifact.applicability.single_selection_required",
            exception.Code);
    }

    [Fact]
    public async Task
        ReplaceApplicability_AdvancesConcurrencyAndAudits()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var development =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Development",
                    null,
                    10,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        var artifact =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Environment Evidence",
                new[]
                {
                    new OrganizationArtifactApplicabilitySelectionInput(
                        environment.Id,
                        new[]
                        {
                            production.Id
                        })
                });

        var replaced =
            await service.ReplaceApplicabilityAsync(
                new(
                    target,
                    artifact.ArtifactId,
                    artifact.ConcurrencyToken,
                    new[]
                    {
                        new OrganizationArtifactApplicabilitySelectionInput(
                            environment.Id,
                            new[]
                            {
                                development.Id
                            })
                    },
                    actor));

        Assert.NotEqual(
            artifact.ConcurrencyToken,
            replaced.ConcurrencyToken);

        var selected =
            Assert.Single(
                replaced.Applicability);

        Assert.Equal(
            development.Id,
            Assert.Single(
                selected.Values)
                .ValueId);

        Assert.Contains(
            db.Set<
                Arty.Api.Data.Tenant.Entities
                    .ArtifactEvidenceGovernanceAuditEvent>(),
            value =>
                value.EventType ==
                    "artifact.applicability.replaced" &&
                value.ArtifactId ==
                    artifact.ArtifactId);
    }

    [Fact]
    public async Task
        ReplaceApplicability_ApprovedArtifact_ReturnsPublicationToDraft()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        var artifact =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Approved Evidence",
                null);

        var stored =
            await db.Artifacts
                .SingleAsync(
                    value =>
                        value.Id ==
                            artifact.ArtifactId);

        stored.PublicationState =
            OrganizationArtifactPublicationStates
                .Approved;

        await db.SaveChangesAsync();

        var replaced =
            await service.ReplaceApplicabilityAsync(
                new(
                    target,
                    artifact.ArtifactId,
                    stored.ConcurrencyToken,
                    new[]
                    {
                        new OrganizationArtifactApplicabilitySelectionInput(
                            environment.Id,
                            new[]
                            {
                                production.Id
                            })
                    },
                    actor));

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Draft,
            stored.PublicationState);

        Assert.Equal(
            stored.ConcurrencyToken,
            replaced.ConcurrencyToken);

        Assert.Single(
            replaced.Applicability);
    }

    [Fact]
    public async Task
        ReplaceApplicability_PendingPublication_RejectsChangedSelection()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        var artifact =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Pending Evidence",
                null);

        var stored =
            await db.Artifacts
                .SingleAsync(
                    value =>
                        value.Id ==
                            artifact.ArtifactId);

        stored.PublicationState =
            OrganizationArtifactPublicationStates
                .PendingApproval;

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.ReplaceApplicabilityAsync(
                        new(
                            target,
                            artifact.ArtifactId,
                            stored.ConcurrencyToken,
                            new[]
                            {
                                new OrganizationArtifactApplicabilitySelectionInput(
                                    environment.Id,
                                    new[]
                                    {
                                        production.Id
                                    })
                            },
                            actor)));

        Assert.Equal(
            "artifact.publication.review_lock",
            exception.Code);

        Assert.Equal(
            409,
            exception.StatusCode);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .PendingApproval,
            stored.PublicationState);

        Assert.Empty(
            await db
                .OrganizationArtifactApplicabilitySelections
                .Where(
                    value =>
                        value.ArtifactId ==
                            artifact.ArtifactId)
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        ReplaceApplicability_PendingPublication_AllowsIdempotentNoOp()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var artifact =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Pending Idempotent Evidence",
                null);

        var stored =
            await db.Artifacts
                .SingleAsync(
                    value =>
                        value.Id ==
                            artifact.ArtifactId);

        stored.PublicationState =
            OrganizationArtifactPublicationStates
                .PendingApproval;

        await db.SaveChangesAsync();

        var originalToken =
            stored.ConcurrencyToken;

        var result =
            await service.ReplaceApplicabilityAsync(
                new(
                    target,
                    artifact.ArtifactId,
                    originalToken,
                    Array.Empty<
                        OrganizationArtifactApplicabilitySelectionInput>(),
                    actor));

        Assert.Equal(
            originalToken,
            result.ConcurrencyToken);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .PendingApproval,
            stored.PublicationState);

        Assert.Empty(
            result.Applicability);
    }
    [Fact]
    public async Task
        ReplaceApplicability_RejectsStaleArtifactToken()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        var artifact =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Evidence",
                null);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.ReplaceApplicabilityAsync(
                        new(
                            target,
                            artifact.ArtifactId,
                            Guid.NewGuid(),
                            new[]
                            {
                                new OrganizationArtifactApplicabilitySelectionInput(
                                    environment.Id,
                                    new[]
                                    {
                                        production.Id
                                    })
                            },
                            actor)));

        Assert.Equal(
            "artifact.applicability.concurrency",
            exception.Code);

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        ApplicabilityFiltering_IsAndAcrossDefinitions_OrWithinDefinition()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var operatingSystem =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Operating System",
                    null,
                    ArtifactApplicabilitySelectionModes.Multiple,
                    0,
                    actor));

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    10,
                    actor));

        var windows =
            await configuration.CreateValueAsync(
                new(
                    target,
                    operatingSystem.Id,
                    "Windows",
                    null,
                    0,
                    actor));

        var linux =
            await configuration.CreateValueAsync(
                new(
                    target,
                    operatingSystem.Id,
                    "Linux",
                    null,
                    10,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var development =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Development",
                    null,
                    10,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        _ =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Windows Production",
                new[]
                {
                    new OrganizationArtifactApplicabilitySelectionInput(
                        operatingSystem.Id,
                        new[]
                        {
                            windows.Id
                        }),

                    new OrganizationArtifactApplicabilitySelectionInput(
                        environment.Id,
                        new[]
                        {
                            production.Id
                        })
                });

        _ =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Linux Production",
                new[]
                {
                    new OrganizationArtifactApplicabilitySelectionInput(
                        operatingSystem.Id,
                        new[]
                        {
                            linux.Id
                        }),

                    new OrganizationArtifactApplicabilitySelectionInput(
                        environment.Id,
                        new[]
                        {
                            production.Id
                        })
                });

        _ =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Windows Development",
                new[]
                {
                    new OrganizationArtifactApplicabilitySelectionInput(
                        operatingSystem.Id,
                        new[]
                        {
                            windows.Id
                        }),

                    new OrganizationArtifactApplicabilitySelectionInput(
                        environment.Id,
                        new[]
                        {
                            development.Id
                        })
                });

        var result =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    false,
                    1,
                    50,
                    ApplicabilityFilters:
                        new[]
                        {
                            "operating-system:windows",
                            "operating-system:linux",
                            "environment:production"
                        }));

        Assert.Equal(
            2,
            result.TotalCount);

        Assert.Equal(
            new[]
            {
                "Linux Production",
                "Windows Production"
            },
            result.Items
                .Select(
                    value =>
                        value.Name)
                .OrderBy(
                    value =>
                        value)
                .ToArray());
    }

    [Fact]
    public async Task
        ApplicabilityFiltering_RejectsMalformedToken()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.ListAsync(
                        new OrganizationArtifactLibraryQuery(
                            target,
                            null,
                            false,
                            1,
                            50,
                            ApplicabilityFilters:
                                new[]
                                {
                                    "not-a-valid-pair"
                                })));

        Assert.Equal(
            "artifact.library.applicability_filter_invalid",
            exception.Code);
    }

    [Fact]
    public async Task
        CreateIdempotency_RejectsDifferentApplicabilityIntent()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var operationId =
            Guid.NewGuid();

        var configuration =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        var environment =
            await configuration.CreateDefinitionAsync(
                new(
                    target,
                    "Environment",
                    null,
                    ArtifactApplicabilitySelectionModes.Single,
                    0,
                    actor));

        var production =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Production",
                    null,
                    0,
                    actor));

        var development =
            await configuration.CreateValueAsync(
                new(
                    target,
                    environment.Id,
                    "Development",
                    null,
                    10,
                    actor));

        var service =
            new OrganizationArtifactTenantService(
                db);

        _ =
            await CreateArtifactAsync(
                service,
                target,
                actor,
                "Idempotent Evidence",
                new[]
                {
                    new OrganizationArtifactApplicabilitySelectionInput(
                        environment.Id,
                        new[]
                        {
                            production.Id
                        })
                },
                operationId);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    CreateArtifactAsync(
                        service,
                        target,
                        actor,
                        "Idempotent Evidence",
                        new[]
                        {
                            new OrganizationArtifactApplicabilitySelectionInput(
                                environment.Id,
                                new[]
                                {
                                    development.Id
                                })
                        },
                        operationId));

        Assert.Equal(
            "artifact.library.operation_reused",
            exception.Code);
    }

    private static Task<OrganizationArtifactLibraryItemResult>
        CreateArtifactAsync(
            OrganizationArtifactTenantService service,
            Guid targetOrganizationId,
            DefinitionActorContext actor,
            string name,
            IReadOnlyList<
                OrganizationArtifactApplicabilitySelectionInput>?
                applicability,
            Guid? operationId = null)
    {
        return service.CreateAsync(
            new CreateOrganizationArtifactCommand(
                targetOrganizationId,
                name,
                null,
                "evidence",
                "Manual",
                "Manual",
                null,
                null,
                null,
                operationId,
                null,
                null,
                actor,
                applicability));
    }

    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return new(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
            null,
            null);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new(
            options);
    }
}
