using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactDuplicateTenantServiceTests
{
    [Fact]
    public async Task
        Duplicate_CreatesNewPendingArtifactAndCopiesOnlyReusableConfiguration()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                organizationId);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var source =
            await service.CreateAsync(
                SourceCommand(
                    organizationId,
                    actor));

        var sourceConfiguration =
            await db.OrganizationArtifactConfigurations
                .SingleAsync(
                    configuration =>
                        configuration.ArtifactId ==
                            source.ArtifactId);

        /*
         * Simulates Step 236J-owned state. Duplicate must not
         * clone these automation execution bindings.
         */
        sourceConfiguration.ScheduleExpression =
            "0 6 * * *";

        sourceConfiguration.AutomationConfigurationJson =
            "{\"configured\":true}";

        sourceConfiguration.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var refreshedSource =
            await service.GetAsync(
                organizationId,
                source.ArtifactId);

        Assert.NotNull(
            refreshedSource);

        var operationId =
            Guid.NewGuid();

        var duplicate =
            await service.DuplicateAsync(
                new DuplicateOrganizationArtifactCommand(
                    organizationId,
                    source.ArtifactId,
                    refreshedSource!.Artifact
                        .ConcurrencyToken,
                    "Source Artifact Copy",
                    operationId,
                    actor));

        Assert.NotEqual(
            source.ArtifactId,
            duplicate.ArtifactId);

        Assert.Equal(
            "Source Artifact Copy",
            duplicate.Name);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Draft,
            duplicate.Status);

        Assert.False(
            duplicate.IsArchived);

        Assert.False(
            duplicate.IsDeleted);

        Assert.Equal(
            0,
            duplicate.VersionCount);

        Assert.Equal(
            0,
            duplicate.AssessmentUseCount);

        var detail =
            await service.GetAsync(
                organizationId,
                duplicate.ArtifactId);

        Assert.NotNull(
            detail);

        Assert.NotNull(
            detail!.Configuration);

        Assert.Equal(
            "report-*",
            detail.Configuration!
                .ExpectedFileNamePattern);

        Assert.Equal(
            new[]
            {
                ".pdf",
                ".xlsx"
            },
            detail.Configuration
                .ExpectedFileExtensions);

        Assert.Equal(
            "Collect the current report.",
            detail.Configuration
                .CollectionInstructions);

        Assert.Equal(
            "Confirm report scope.",
            detail.Configuration
                .ReviewerGuidance);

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

        var duplicateEntity =
            await db.Artifacts
                .AsNoTracking()
                .SingleAsync(
                    artifact =>
                        artifact.Id ==
                            duplicate.ArtifactId);

        Assert.Null(
            duplicateEntity.AssessmentId);

        Assert.Null(
            duplicateEntity.CurrentVersionId);

        Assert.Null(
            duplicateEntity.CurrentFinalizedVersionId);

        Assert.Null(
            duplicateEntity.SourceDataInstanceId);

        Assert.Null(
            duplicateEntity.ReplicationSequence);

        Assert.Equal(
            operationId,
            duplicateEntity.OriginOperationId);

        Assert.Equal(
            "{\"classification\":\"internal\"}",
            duplicateEntity.MetadataJson);

        Assert.Contains(
            source.ArtifactId.ToString(),
            duplicateEntity.ProvenanceJson,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task
        Duplicate_IsIdempotentForSameOperationIdentifier()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                organizationId);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var source =
            await service.CreateAsync(
                SourceCommand(
                    organizationId,
                    actor));

        var operationId =
            Guid.NewGuid();

        var command =
            new DuplicateOrganizationArtifactCommand(
                organizationId,
                source.ArtifactId,
                source.ConcurrencyToken,
                "Idempotent Copy",
                operationId,
                actor);

        var first =
            await service.DuplicateAsync(
                command);

        var second =
            await service.DuplicateAsync(
                command);

        Assert.Equal(
            first.ArtifactId,
            second.ArtifactId);

        Assert.Equal(
            2,
            await db.Artifacts.CountAsync());
    }

    [Fact]
    public async Task
        Duplicate_AllowsArchivedSourceButCreatesActiveCopy()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                organizationId);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var source =
            await service.CreateAsync(
                SourceCommand(
                    organizationId,
                    actor));

        var archived =
            await service.ArchiveAsync(
                new ArchiveOrganizationArtifactCommand(
                    organizationId,
                    source.ArtifactId,
                    source.ConcurrencyToken,
                    "Superseded source",
                    actor));

        var duplicate =
            await service.DuplicateAsync(
                new DuplicateOrganizationArtifactCommand(
                    organizationId,
                    source.ArtifactId,
                    archived.ConcurrencyToken,
                    "Archived Source Copy",
                    Guid.NewGuid(),
                    actor));

        Assert.False(
            duplicate.IsArchived);

        Assert.False(
            duplicate.IsDeleted);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Draft,
            duplicate.Status);
    }

    [Fact]
    public async Task
        Duplicate_RejectsDeletedSource()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            DirectActor(
                organizationId);

        var service =
            new OrganizationArtifactTenantService(
                db);

        var source =
            await service.CreateAsync(
                SourceCommand(
                    organizationId,
                    actor));

        var deleted =
            await service.DeleteAsync(
                new DeleteOrganizationArtifactCommand(
                    organizationId,
                    source.ArtifactId,
                    source.ConcurrencyToken,
                    "Obsolete",
                    actor));

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.DuplicateAsync(
                        new DuplicateOrganizationArtifactCommand(
                            organizationId,
                            source.ArtifactId,
                            deleted.ConcurrencyToken,
                            "Deleted Copy",
                            Guid.NewGuid(),
                            actor)));

        Assert.Equal(
            "artifact.duplicate.source_not_found",
            exception.Code);
    }

    private static
        CreateOrganizationArtifactCommand
        SourceCommand(
            Guid organizationId,
            DefinitionActorContext actor)
    {
        return new(
            organizationId,
            "Source Artifact",
            "Reusable source description",
            "report",
            "Manual",
            "Manual",
            "Governed Source",
            null,
            null,
            Guid.NewGuid(),
            "{\"classification\":\"internal\"}",
            "{\"source\":\"original\"}",
            actor,
            null,
            null,
            new OrganizationArtifactConfigurationInput(
                "report-*",
                new[]
                {
                    ".pdf",
                    ".xlsx"
                },
                "Collect the current report.",
                "Confirm report scope."));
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

        return new(
            options);
    }
}
