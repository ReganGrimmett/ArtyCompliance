using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactPublicationStatusProjectionTests
{
    [Fact]
    public async Task
        LibraryStatus_UsesPublicationLifecycleAndPreservesEvidenceLifecycle()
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

        var draft =
            await service.CreateAsync(
                Command(
                    target,
                    actor,
                    "Draft Artifact"));

        var approved =
            await service.CreateAsync(
                Command(
                    target,
                    actor,
                    "Approved Artifact"));

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Draft,
            draft.Status);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Draft,
            approved.Status);

        var draftEntity =
            await db.Artifacts
                .SingleAsync(
                    artifact =>
                        artifact.Id ==
                        draft.ArtifactId);

        var approvedEntity =
            await db.Artifacts
                .SingleAsync(
                    artifact =>
                        artifact.Id ==
                        approved.ArtifactId);

        /*
         * Internal evidence lifecycle remains independent from
         * Organization Artifact publication lifecycle.
         */
        Assert.Equal(
            "Pending",
            draftEntity.Status);

        Assert.Equal(
            "Pending",
            approvedEntity.Status);

        approvedEntity.PublicationState =
            OrganizationArtifactPublicationStates
                .Approved;

        await db.SaveChangesAsync();

        var approvedOnly =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    false,
                    1,
                    50,
                    OrganizationArtifactPublicationStates
                        .Approved));

        var approvedItem =
            Assert.Single(
                approvedOnly.Items);

        Assert.Equal(
            approved.ArtifactId,
            approvedItem.ArtifactId);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Approved,
            approvedItem.Status);

        /*
         * Evidence lifecycle must no longer drive the public
         * Organization Artifact Status filter.
         */
        var evidencePendingOnly =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    false,
                    1,
                    50,
                    "Pending"));

        Assert.Empty(
            evidencePendingOnly.Items);

        /*
         * Searchable status also follows PublicationState.
         */
        var searched =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    "approved",
                    false,
                    1,
                    50));

        var searchedItem =
            Assert.Single(
                searched.Items);

        Assert.Equal(
            approved.ArtifactId,
            searchedItem.ArtifactId);

        /*
         * Status sorting follows the same visible lifecycle
         * authority.
         */
        var sorted =
            await service.ListAsync(
                new OrganizationArtifactLibraryQuery(
                    target,
                    null,
                    false,
                    1,
                    50,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    "status",
                    "asc"));

        Assert.Equal(
            new[]
            {
                OrganizationArtifactPublicationStates
                    .Approved,
                OrganizationArtifactPublicationStates
                    .Draft
            },
            sorted.Items
                .Select(
                    item =>
                        item.Status)
                .ToArray());

        Assert.Equal(
            "Pending",
            approvedEntity.Status);
    }

    private static CreateOrganizationArtifactCommand
        Command(
            Guid targetOrganizationId,
            DefinitionActorContext actor,
            string name)
    {
        return new(
            targetOrganizationId,
            name,
            null,
            "evidence",
            "Manual",
            "Manual",
            null,
            null,
            null,
            Guid.NewGuid(),
            null,
            null,
            actor,
            null);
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
