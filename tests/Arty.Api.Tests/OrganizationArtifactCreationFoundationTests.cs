using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactCreationFoundationTests
{
    [Fact]
    public async Task
        CreateAutomatic_PersistsOwnedActiveAuthenticationSource()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var actor = DirectActor(target);
        var framework = await SeedFrameworkAsync(db);
        var source = new ArtimationConnection
        {
            TargetOrganizationId = target,
            Key = "Microsoft administrator sign-in",
            ServiceType = "browser.microsoft-entra",
            Status = "Active",
            CurrentPublishedVersionNumber = 1
        };
        db.ArtimationConnections.Add(source);
        await db.SaveChangesAsync();

        var service = new OrganizationArtifactTenantService(db);
        var created = await service.CreateAsync(
            Command(
                target,
                actor,
                framework,
                collectionMethod: "Automatic",
                authenticationSourceId: source.Id));

        var configuration =
            await db.OrganizationArtifactConfigurations
                .SingleAsync(value => value.ArtifactId == created.ArtifactId);

        Assert.Equal(source.Id, configuration.IntegrationConnectionId);
    }

    [Fact]
    public async Task
        CreateAutomatic_RejectsForeignOrInactiveAuthenticationSource()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var actor = DirectActor(target);
        var framework = await SeedFrameworkAsync(db);
        var source = new ArtimationConnection
        {
            TargetOrganizationId = Guid.NewGuid(),
            Key = "Foreign sign-in",
            ServiceType = "browser.microsoft-entra",
            Status = "Disabled",
            CurrentPublishedVersionNumber = 1
        };
        db.ArtimationConnections.Add(source);
        await db.SaveChangesAsync();

        var service = new OrganizationArtifactTenantService(db);
        var exception =
            await Assert.ThrowsAsync<OrganizationArtifactTenantException>(
                () => service.CreateAsync(
                    Command(
                        target,
                        actor,
                        framework,
                        collectionMethod: "Automatic",
                        authenticationSourceId: source.Id)));

        Assert.Equal(
            "artifact.creation.authentication_source_unavailable",
            exception.Code);
    }

    [Fact]
    public async Task
        CreateManual_RejectsAuthenticationSource()
    {
        await using var db = CreateDb();
        var target = Guid.NewGuid();
        var actor = DirectActor(target);
        var framework = await SeedFrameworkAsync(db);
        var service = new OrganizationArtifactTenantService(db);

        var exception =
            await Assert.ThrowsAsync<OrganizationArtifactTenantException>(
                () => service.CreateAsync(
                    Command(
                        target,
                        actor,
                        framework,
                        authenticationSourceId: Guid.NewGuid())));

        Assert.Equal(
            "artifact.creation.authentication_source_requires_automatic",
            exception.Code);
    }

    [Fact]
    public async Task
        Create_PersistsCanonicalObjectiveMappingAndCreationConfiguration()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var created =
            await service.CreateAsync(
                Command(
                    target,
                    actor,
                    framework,
                    mappingRationale:
                        "This report demonstrates the mapped Objective.",
                    configuration:
                        new(
                            "security-report-*",
                            new[]
                            {
                                "PDF",
                                ".json",
                                ".pdf"
                            },
                            "Collect the current approved report.",
                            "Confirm scope and report date.")));

        var detail =
            await service.GetAsync(
                target,
                created.ArtifactId);

        Assert.NotNull(
            detail);

        var mapping =
            Assert.Single(
                detail!.ObjectiveMappings!);

        Assert.Equal(
            framework.Objective.LogicalNodeId,
            mapping.LogicalNodeId);

        Assert.Equal(
            framework.Objective.Id,
            mapping.FrameworkNodeId);

        Assert.Equal(
            "This report demonstrates the mapped Objective.",
            mapping.MappingRationale);

        Assert.NotNull(
            detail.Configuration);

        Assert.Equal(
            new[]
            {
                ".json",
                ".pdf"
            },
            detail.Configuration!
                .ExpectedFileExtensions);

        Assert.Equal(
            "security-report-*",
            detail.Configuration
                .ExpectedFileNamePattern);

        Assert.Null(
            detail.Configuration
                .ArtimationDefinitionId);

        Assert.Null(
            detail.Configuration
                .ArtimationVersionId);

        Assert.Null(
            detail.Configuration
                .IntegrationConnectionId);

        Assert.Null(
            detail.Configuration
                .ScheduleExpression);

        Assert.Equal(
            "{}",
            detail.Configuration
                .AutomationConfigurationJson);

        Assert.Equal(
            1,
            created.ObjectiveMappingCount);
    }

    [Fact]
    public async Task
        Create_RejectsLogicalObjectiveIdentityMismatch()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var command =
            Command(
                target,
                actor,
                framework);

        command =
            command with
            {
                ObjectiveMappings =
                    new[]
                    {
                        new OrganizationArtifactObjectiveMappingInput(
                            framework.FrameworkId,
                            framework.FrameworkVersionId,
                            framework.Objective.Id,
                            Guid.NewGuid(),
                            null)
                    }
            };

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.CreateAsync(
                        command));

        Assert.Equal(
            "artifact.creation.mapping_logical_identity_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        Create_RejectsMultipleFrameworkBoundaries()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var first =
            await SeedFrameworkAsync(
                db);

        var second =
            await SeedFrameworkAsync(
                db);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var command =
            Command(
                target,
                actor,
                first);

        command =
            command with
            {
                ObjectiveMappings =
                    new[]
                    {
                        Mapping(
                            first),
                        Mapping(
                            second)
                    }
            };

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.CreateAsync(
                        command));

        Assert.Equal(
            "artifact.creation.mapping_framework_boundary",
            exception.Code);
    }

    [Fact]
    public async Task
        IdempotentRetry_RejectsChangedMappingRationale()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var operationId =
            Guid.NewGuid();

        var first =
            Command(
                target,
                actor,
                framework,
                mappingRationale:
                    "Original rationale",
                operationId:
                    operationId);

        _ =
            await service.CreateAsync(
                first);

        var changed =
            Command(
                target,
                actor,
                framework,
                mappingRationale:
                    "Changed rationale",
                operationId:
                    operationId);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.CreateAsync(
                        changed));

        Assert.Equal(
            "artifact.library.operation_reused",
            exception.Code);
    }

    [Fact]
    public async Task
        IdempotentRetry_IgnoresAutomationStateConfiguredAfterCreation()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actor =
            DirectActor(
                target);

        var framework =
            await SeedFrameworkAsync(
                db);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var operationId =
            Guid.NewGuid();

        var command =
            Command(
                target,
                actor,
                framework,
                configuration:
                    new(
                        "report-*",
                        new[]
                        {
                            ".pdf"
                        },
                        "Collect report.",
                        "Review report."),
                operationId:
                    operationId);

        var created =
            await service.CreateAsync(
                command);

        var configuration =
            await db
                .OrganizationArtifactConfigurations
                .SingleAsync(
                    value =>
                        value.ArtifactId ==
                            created.ArtifactId);

        /*
         * Represents future Step 236J automation state.
         * A retry of the original creation operation must
         * remain idempotent.
         */
        configuration.ScheduleExpression =
            "0 6 * * *";

        configuration.AutomationConfigurationJson =
            "{\"configured\":true}";

        configuration.UpdatedAtUtc =
            DateTime.UtcNow;

        configuration.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var retried =
            await service.CreateAsync(
                command);

        Assert.Equal(
            created.ArtifactId,
            retried.ArtifactId);
    }

    private static CreateOrganizationArtifactCommand
        Command(
            Guid targetOrganizationId,
            DefinitionActorContext actor,
            FrameworkFixture framework,
            string? mappingRationale = null,
            OrganizationArtifactConfigurationInput?
                configuration = null,
            Guid? operationId = null,
            string collectionMethod = "Manual",
            Guid? authenticationSourceId = null)
    {
        return new(
            targetOrganizationId,
            "Canonical Artifact",
            "Description",
            "evidence",
            collectionMethod,
            collectionMethod,
            null,
            null,
            null,
            operationId,
            null,
            null,
            actor,
            null,
            new[]
            {
                new OrganizationArtifactObjectiveMappingInput(
                    framework.FrameworkId,
                    framework.FrameworkVersionId,
                    framework.Objective.Id,
                    framework.Objective.LogicalNodeId,
                    mappingRationale)
            },
            configuration,
            authenticationSourceId);
    }

    private static
        OrganizationArtifactObjectiveMappingInput
        Mapping(
            FrameworkFixture framework)
    {
        return new(
            framework.FrameworkId,
            framework.FrameworkVersionId,
            framework.Objective.Id,
            framework.Objective.LogicalNodeId,
            null);
    }

    private static async Task<FrameworkFixture>
        SeedFrameworkAsync(
            TenantDbContext db)
    {
        var frameworkId =
            Guid.NewGuid();

        var versionId =
            Guid.NewGuid();

        var framework =
            new FrameworkDefinition
            {
                Id =
                    frameworkId,

                Code =
                    $"F-{frameworkId:N}",

                Name =
                    $"Framework {frameworkId:N}",

                Layer =
                    "Organization",

                CurrentPublishedVersionId =
                    versionId
            };

        var version =
            new FrameworkVersion
            {
                Id =
                    versionId,

                FrameworkId =
                    frameworkId,

                VersionLabel =
                    "1.0",

                Revision =
                    "1",

                Status =
                    "Published",

                CreatedByUserId =
                    Guid.NewGuid()
            };

        var domain =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                Key =
                    "domain",

                CanonicalType =
                    "Domain",

                DisplayType =
                    "Domain",

                Code =
                    "D1",

                Title =
                    "Domain",

                SortOrder =
                    1
            };

        var control =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                ParentNodeId =
                    domain.Id,

                Key =
                    "control",

                CanonicalType =
                    "Control",

                DisplayType =
                    "Control",

                Code =
                    "C1",

                Title =
                    "Control",

                SortOrder =
                    2
            };

        var objective =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    Guid.NewGuid(),

                FrameworkVersionId =
                    versionId,

                ParentNodeId =
                    control.Id,

                Key =
                    "objective",

                CanonicalType =
                    "Objective",

                DisplayType =
                    "Objective",

                Code =
                    "C1[a]",

                Title =
                    "Objective",

                SortOrder =
                    3,

                IsAssessable =
                    true
            };

        db.Frameworks.Add(
            framework);

        db.FrameworkVersions.Add(
            version);

        db.FrameworkNodes.AddRange(
            domain,
            control,
            objective);

        await db.SaveChangesAsync();

        return new(
            frameworkId,
            versionId,
            objective);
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

    private sealed record FrameworkFixture(
        Guid FrameworkId,
        Guid FrameworkVersionId,
        FrameworkNode Objective);
}
