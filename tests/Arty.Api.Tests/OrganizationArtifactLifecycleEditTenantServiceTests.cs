using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactLifecycleEditTenantServiceTests
{
    [Fact]
    public async Task
        Update_PersistsBasicDetailsAndPreservesAutomationOwnedConfiguration()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var artifact =
            NewArtifact(
                target);

        var artimationDefinitionId =
            Guid.NewGuid();

        var artimationVersionId =
            Guid.NewGuid();

        var integrationConnectionId =
            Guid.NewGuid();

        var configuration =
            new OrganizationArtifactConfiguration
            {
                ArtifactId =
                    artifact.Id,

                TargetOrganizationId =
                    target,

                ExpectedFileNamePattern =
                    "old-*",

                ExpectedFileExtensionsJson =
                    "[\".txt\"]",

                CollectionInstructions =
                    "Old collection guidance.",

                ReviewerGuidance =
                    "Old reviewer guidance.",

                ArtimationDefinitionId =
                    artimationDefinitionId,

                ArtimationVersionId =
                    artimationVersionId,

                IntegrationConnectionId =
                    integrationConnectionId,

                ScheduleExpression =
                    "0 6 * * *",

                AutomationConfigurationJson =
                    "{\"configured\":true}",

                CreatedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    target,

                AccessPath =
                    "DirectMember",

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Artifacts.Add(
            artifact);

        db.OrganizationArtifactConfigurations.Add(
            configuration);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var result =
            await service.UpdateAsync(
                new UpdateOrganizationArtifactCommand(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    "Updated Artifact",
                    "Updated description",
                    "Evidence",
                    "Manual",
                    "Manual",
                    "Microsoft 365",
                    new OrganizationArtifactConfigurationInput(
                        "security-report-*",
                        new[]
                        {
                            "PDF",
                            ".json",
                            ".pdf"
                        },
                        "Collect the approved report.",
                        "Verify report scope."),
                    Actor(
                        target)));

        Assert.Equal(
            "Updated Artifact",
            result.Artifact.Name);

        Assert.Equal(
            "Microsoft 365",
            result.Artifact.SourceSystem);

        var stored =
            await db
                .OrganizationArtifactConfigurations
                .SingleAsync();

        Assert.Equal(
            "security-report-*",
            stored.ExpectedFileNamePattern);

        Assert.Equal(
            "[\".json\",\".pdf\"]",
            stored.ExpectedFileExtensionsJson);

        Assert.Equal(
            artimationDefinitionId,
            stored.ArtimationDefinitionId);

        Assert.Equal(
            artimationVersionId,
            stored.ArtimationVersionId);

        Assert.Equal(
            integrationConnectionId,
            stored.IntegrationConnectionId);

        Assert.Equal(
            "0 6 * * *",
            stored.ScheduleExpression);

        Assert.Equal(
            "{\"configured\":true}",
            stored.AutomationConfigurationJson);
    }

    [Fact]
    public async Task
        Update_RejectsStaleArtifactConcurrencyToken()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var artifact =
            NewArtifact(
                target);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.UpdateAsync(
                        new UpdateOrganizationArtifactCommand(
                            target,
                            artifact.Id,
                            Guid.NewGuid(),
                            artifact.Name,
                            artifact.Description,
                            artifact.ArtifactType,
                            artifact.CollectionMethod,
                            artifact.SourceType,
                            artifact.SourceSystem,
                            null,
                            Actor(
                                target))));

        Assert.Equal(
            "artifact.library.concurrency",
            exception.Code);
    }

    [Fact]
    public async Task
        ArchiveAndRestore_AreDistinctFromDeletionAndPreservePriorStatus()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var artifact =
            NewArtifact(
                target);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var archived =
            await service.ArchiveAsync(
                new ArchiveOrganizationArtifactCommand(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    "Historical evidence.",
                    Actor(
                        target)));

        Assert.True(
            archived.IsArchived);

        Assert.False(
            archived.IsDeleted);

        Assert.Null(
            archived.DeletedAtUtc);

        Assert.Equal(
            ArtifactLifecycleStates.Archived,
            archived.Status);

        Assert.Equal(
            ArtifactLifecycleStates.Pending,
            archived.ArchivedFromStatus);

        var persistedArchived =
            await db.Artifacts
                .SingleAsync();

        Assert.True(
            persistedArchived.IsArchived);

        Assert.False(
            persistedArchived.IsDeleted);

        Assert.Null(
            persistedArchived.DeletedAtUtc);

        var restored =
            await service.RestoreAsync(
                new RestoreOrganizationArtifactCommand(
                    target,
                    artifact.Id,
                    archived.ConcurrencyToken,
                    Actor(
                        target)));

        Assert.False(
            restored.IsArchived);

        Assert.False(
            restored.IsDeleted);

        Assert.Equal(
            ArtifactLifecycleStates.Pending,
            restored.Status);

        Assert.Null(
            restored.ArchivedFromStatus);

        Assert.Null(
            restored.ArchiveReason);

        Assert.NotNull(
            restored.RestoredAtUtc);
    }

    [Fact]
    public async Task
        Delete_RejectsArtifactWithActiveAssessmentAssociation()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var artifact =
            NewArtifact(
                target);

        db.Artifacts.Add(
            artifact);

        db.AssessmentArtifactAssociations.Add(
            new AssessmentArtifactAssociation
            {
                AssessmentId =
                    Guid.NewGuid(),

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    null,

                ArtifactOwnerOrganizationId =
                    target,

                OwnershipKindSnapshot =
                    "Organization",

                ArtifactNameSnapshot =
                    artifact.Name,

                RelationshipType =
                    "AssessmentEvidence",

                IsActive =
                    true,

                LinkedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    target,

                AccessPath =
                    "DirectMember",

                LinkedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            });

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.DeleteAsync(
                        new DeleteOrganizationArtifactCommand(
                            target,
                            artifact.Id,
                            artifact.ConcurrencyToken,
                            "No longer required.",
                            Actor(
                                target))));

        Assert.Equal(
            "artifact.library.delete_active_associations",
            exception.Code);

        Assert.False(
            artifact.IsDeleted);
    }

    [Fact]
    public async Task
        DeleteAndRestoreDeleted_PreserveArtifactGraph()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var artifact =
            NewArtifact(
                target);

        var version =
            NewVersion(
                artifact.Id);

        artifact.CurrentVersionId =
            version.Id;

        var configuration =
            new OrganizationArtifactConfiguration
            {
                ArtifactId =
                    artifact.Id,

                TargetOrganizationId =
                    target,

                ExpectedFileNamePattern =
                    "report-*",

                ExpectedFileExtensionsJson =
                    "[\".pdf\"]",

                AutomationConfigurationJson =
                    "{}",

                CreatedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    target,

                AccessPath =
                    "DirectMember",

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Artifacts.Add(
            artifact);

        db.ArtifactVersions.Add(
            version);

        db.OrganizationArtifactConfigurations.Add(
            configuration);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var deleted =
            await service.DeleteAsync(
                new DeleteOrganizationArtifactCommand(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    "Duplicate Artifact.",
                    Actor(
                        target)));

        Assert.True(
            deleted.IsDeleted);

        Assert.NotNull(
            deleted.DeletedAtUtc);

        Assert.Equal(
            1,
            await db.Artifacts.CountAsync());

        Assert.Equal(
            1,
            await db.ArtifactVersions.CountAsync());

        Assert.Equal(
            1,
            await db
                .OrganizationArtifactConfigurations
                .CountAsync());

        var restored =
            await service.RestoreDeletedAsync(
                new RestoreDeletedOrganizationArtifactCommand(
                    target,
                    artifact.Id,
                    deleted.ConcurrencyToken,
                    Actor(
                        target)));

        Assert.False(
            restored.IsDeleted);

        Assert.Null(
            restored.DeletedAtUtc);

        Assert.Equal(
            1,
            await db.Artifacts.CountAsync());

        Assert.Equal(
            1,
            await db.ArtifactVersions.CountAsync());

        Assert.Equal(
            1,
            await db
                .OrganizationArtifactConfigurations
                .CountAsync());
    }

    [Fact]
    public async Task
        LibraryFiltersArchiveAndDeletionIndependently()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var active =
            NewArtifact(
                target,
                "Active");

        var archived =
            NewArtifact(
                target,
                "Archived");

        archived.Status =
            ArtifactLifecycleStates.Archived;

        archived.IsArchived =
            true;

        archived.ArchivedFromStatus =
            ArtifactLifecycleStates.Pending;

        var deleted =
            NewArtifact(
                target,
                "Deleted");

        deleted.IsDeleted =
            true;

        deleted.DeletedAtUtc =
            DateTime.UtcNow;

        db.Artifacts.AddRange(
            active,
            archived,
            deleted);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var normal =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    false,
                    1,
                    50));

        Assert.Single(
            normal.Items);

        Assert.Equal(
            active.Id,
            normal.Items[0].ArtifactId);

        var withArchived =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    true,
                    1,
                    50));

        Assert.Equal(
            2,
            withArchived.Items.Count);

        Assert.DoesNotContain(
            withArchived.Items,
            item =>
                item.ArtifactId ==
                    deleted.Id);

        var withTombstones =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    true,
                    1,
                    50,
                    IncludeDeleted:
                        true));

        Assert.Equal(
            3,
            withTombstones.Items.Count);
    }

    [Fact]
    public async Task
        ArchivedArtifact_IsExcludedFromIngestionScope()
    {
        var target =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var artifact =
            NewArtifact(
                target);

        artifact.IsArchived =
            true;

        artifact.Status =
            ArtifactLifecycleStates.Archived;

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var resolved =
            await ArtifactIngestionScopeQuery
                .FindAsync(
                    db,
                    target,
                    null,
                    artifact.Id);

        Assert.Null(
            resolved);
    }

    [Fact]
    public void
        ArtifactModel_ContainsIndexedArchiveState()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(Artifact));

        Assert.NotNull(
            entity);

        Assert.NotNull(
            entity!.FindProperty(
                nameof(Artifact.IsArchived)));

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.Properties
                    .Any(
                        property =>
                            property.Name ==
                                nameof(
                                    Artifact.IsArchived)));
    }

    private static Artifact NewArtifact(
        Guid targetOrganizationId,
        string name = "Organization Artifact")
    {
        return new Artifact
        {
            Id =
                Guid.NewGuid(),

            AssessmentId =
                null,

            OwnerOrganizationId =
                targetOrganizationId,

            OwnershipKind =
                "Organization",

            AccessClassification =
                "Standard",

            ArtifactType =
                "Evidence",

            SourceType =
                "Manual",

            CollectionMethod =
                "Manual",

            Name =
                name,

            Description =
                "Lifecycle test Artifact.",

            Status =
                ArtifactLifecycleStates.Pending,

            IsArchived =
                false,

            IsDeleted =
                false,

            CreatedAtUtc =
                DateTime.UtcNow,

            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static ArtifactVersion NewVersion(
        Guid artifactId)
    {
        return new ArtifactVersion
        {
            Id =
                Guid.NewGuid(),

            ArtifactId =
                artifactId,

            VersionNumber =
                1,

            FileName =
                "evidence.txt",

            StorageObjectKey =
                $"tests/{Guid.NewGuid():N}",

            ContentType =
                "text/plain",

            FileSizeBytes =
                10,

            Sha256Hash =
                new string(
                    'a',
                    64),

            LifecycleState =
                ArtifactVersionLifecycleStates.Draft,

            StorageState =
                ArtifactStorageStates.Released,

            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private static DefinitionActorContext Actor(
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
