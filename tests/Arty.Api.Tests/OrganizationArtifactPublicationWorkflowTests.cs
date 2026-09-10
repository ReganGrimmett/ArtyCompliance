using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactPublicationWorkflowTests
{
    [Fact]
    public async Task
        Publish_CreatesImmutablePendingVersion_AndApprovalPreservesHistory()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var artifact =
            Artifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        var published =
            await service.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    "Ready for review.",
                    actor));

        Assert.Equal(
            1,
            published.VersionNumber);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .PendingApproval,
            published.PublicationState);

        var pending =
            await service.ListRevisionsAsync(
                organizationId,
                artifact.Id);

        var versionOne =
            Assert.Single(
                pending);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .PendingApproval,
            versionOne.ReviewState);

        Assert.Equal(
            "Initial governed Artifact publication.",
            versionOne.ChangeSummary);

        var approved =
            await service.ReviewAsync(
                new(
                    organizationId,
                    artifact.Id,
                    versionOne.RevisionId,
                    published.ConcurrencyToken,
                    OrganizationArtifactPublicationStates
                        .Approved,
                    "Approved after governance review.",
                    actor));

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Approved,
            approved.PublicationState);

        var history =
            await service.ListRevisionsAsync(
                organizationId,
                artifact.Id);

        versionOne =
            Assert.Single(
                history);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Approved,
            versionOne.ReviewState);

        Assert.True(
            versionOne.IsCurrentApproved);

        Assert.Equal(
            "Approved after governance review.",
            versionOne.ReviewComment);
    }

    [Fact]
    public async Task
        ApprovedArtifact_EditReturnsWorkingStateToDraft_AndNextPublishCreatesVersionTwo()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var artifact =
            Artifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var publication =
            new OrganizationArtifactPublicationTenantService(
                db);

        var v1 =
            await publication.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    null,
                    actor));

        var revision =
            Assert.Single(
                await publication.ListRevisionsAsync(
                    organizationId,
                    artifact.Id));

        var approved =
            await publication.ReviewAsync(
                new(
                    organizationId,
                    artifact.Id,
                    revision.RevisionId,
                    v1.ConcurrencyToken,
                    OrganizationArtifactPublicationStates
                        .Approved,
                    "Approved.",
                    actor));

        var artifactService =
            new OrganizationArtifactTenantService(
                db);

        var updated =
            await artifactService.UpdateAsync(
                new UpdateOrganizationArtifactCommand(
                    organizationId,
                    artifact.Id,
                    approved.ConcurrencyToken,
                    "Quarterly Access Review - Updated",
                    "Updated governed description.",
                    "Evidence",
                    "Manual",
                    "Manual",
                    "Microsoft Entra",
                    null,
                    actor));

        var stored =
            await db.Artifacts
                .SingleAsync(
                    value =>
                        value.Id ==
                            artifact.Id);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Draft,
            stored.PublicationState);

        var v2 =
            await publication.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    updated.Artifact.ConcurrencyToken,
                    "Updated version.",
                    actor));

        Assert.Equal(
            2,
            v2.VersionNumber);

        var versions =
            await publication.ListRevisionsAsync(
                organizationId,
                artifact.Id);

        Assert.Equal(
            2,
            versions.Count);

        Assert.Equal(
            2,
            versions[0].VersionNumber);

        Assert.Equal(
            1,
            versions[1].VersionNumber);

        Assert.True(
            versions[1].IsCurrentApproved);

        Assert.True(
            versions[0].IsPendingReview);

        Assert.Contains(
            "name",
            versions[0].ChangeSummary,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "description",
            versions[0].ChangeSummary,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task
        PendingPublication_LocksArtifactEditing()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var artifact =
            Artifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var publication =
            new OrganizationArtifactPublicationTenantService(
                db);

        var pending =
            await publication.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    null,
                    actor));

        var artifactService =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    artifactService.UpdateAsync(
                        new UpdateOrganizationArtifactCommand(
                            organizationId,
                            artifact.Id,
                            pending.ConcurrencyToken,
                            artifact.Name,
                            "Attempted review-time edit.",
                            artifact.ArtifactType,
                            artifact.CollectionMethod,
                            artifact.SourceType,
                            artifact.SourceSystem,
                            null,
                            actor)));

        Assert.Equal(
            "artifact.publication.review_lock",
            exception.Code);
    }

    [Fact]
    public async Task
        ReviewDisposition_RequiresComment_AndExactPendingVersion()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var artifact =
            Artifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        var pending =
            await service.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    null,
                    actor));

        var revision =
            Assert.Single(
                await service.ListRevisionsAsync(
                    organizationId,
                    artifact.Id));

        var reasonException =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.ReviewAsync(
                        new(
                            organizationId,
                            artifact.Id,
                            revision.RevisionId,
                            pending.ConcurrencyToken,
                            OrganizationArtifactPublicationStates
                                .Approved,
                            "",
                            actor)));

        Assert.Equal(
            "artifact.publication.review_reason_required",
            reasonException.Code);

        var revisionException =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.ReviewAsync(
                        new(
                            organizationId,
                            artifact.Id,
                            Guid.NewGuid(),
                            pending.ConcurrencyToken,
                            OrganizationArtifactPublicationStates
                                .Approved,
                            "Approved.",
                            actor)));

        Assert.Equal(
            "artifact.publication.revision_not_found",
            revisionException.Code);
    }

    [Fact]
    public async Task
        ReviewDisposition_PreservesImmutablePublishedSnapshotAndChangeSummary()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var artifact =
            Artifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactPublicationTenantService(
                db);

        var published =
            await service.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    "Immutable publication candidate.",
                    actor));

        var revision =
            Assert.Single(
                await service.ListRevisionsAsync(
                    organizationId,
                    artifact.Id));

        var storedBeforeReview =
            await db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        revision.RevisionId);

        var snapshotJson =
            storedBeforeReview.SnapshotJson;

        var contentFingerprint =
            storedBeforeReview.ContentFingerprint;

        var changeSummary =
            storedBeforeReview.ChangeSummary;

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .PendingApproval,
            storedBeforeReview.ReviewState);

        await service.ReviewAsync(
            new(
                organizationId,
                artifact.Id,
                revision.RevisionId,
                published.ConcurrencyToken,
                OrganizationArtifactPublicationStates
                    .Approved,
                "Approved without rewriting published content.",
                actor));

        var storedAfterReview =
            await db
                .Set<
                    OrganizationArtifactPublicationRevision>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        revision.RevisionId);

        Assert.Equal(
            snapshotJson,
            storedAfterReview.SnapshotJson);

        Assert.Equal(
            contentFingerprint,
            storedAfterReview.ContentFingerprint);

        Assert.Equal(
            changeSummary,
            storedAfterReview.ChangeSummary);

        Assert.Equal(
            OrganizationArtifactPublicationStates
                .Approved,
            storedAfterReview.ReviewState);

        Assert.Equal(
            "Approved without rewriting published content.",
            storedAfterReview.ReviewComment);

        Assert.NotNull(
            storedAfterReview.ReviewedAtUtc);

        Assert.Equal(
            actor.UserId,
            storedAfterReview.ReviewedByUserId);
    }
    [Fact]
    public async Task
        History_ProjectsPublicationAndArtifactChangesAsReadableActivity()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var actor =
            Actor(
                organizationId);

        var artifact =
            Artifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var publication =
            new OrganizationArtifactPublicationTenantService(
                db);

        var pending =
            await publication.PublishAsync(
                new(
                    organizationId,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    "Initial publication.",
                    actor));

        var revision =
            Assert.Single(
                await publication.ListRevisionsAsync(
                    organizationId,
                    artifact.Id));

        await publication.ReviewAsync(
            new(
                organizationId,
                artifact.Id,
                revision.RevisionId,
                pending.ConcurrencyToken,
                OrganizationArtifactPublicationStates
                    .Approved,
                "Approved.",
                actor));

        var history =
            await publication.ListHistoryAsync(
                organizationId,
                artifact.Id);

        Assert.Contains(
            history,
            item =>
                item.Action ==
                    "Artifact Version Published" &&
                item.PublicationVersionNumber ==
                    1);

        Assert.Contains(
            history,
            item =>
                item.Action ==
                    "Artifact Version Approved" &&
                item.Details.Contains(
                    "v1",
                    StringComparison.Ordinal));
    }

    private static Artifact Artifact(
        Guid organizationId)
    {
        return new Artifact
        {
            Id =
                Guid.NewGuid(),

            OwnerOrganizationId =
                organizationId,

            OwnershipKind =
                "Organization",

            AccessClassification =
                "Standard",

            Name =
                "Quarterly Access Review",

            Description =
                "Governed description.",

            ArtifactType =
                "Evidence",

            SourceType =
                "Manual",

            SourceSystem =
                "Microsoft Entra",

            CollectionMethod =
                "Manual",

            MetadataJson =
                "{}",

            ProvenanceJson =
                "{}",

            Status =
                ArtifactLifecycleStates.Pending,

            PublicationState =
                OrganizationArtifactPublicationStates
                    .Draft,

            CreatedAtUtc =
                DateTime.UtcNow,

            ConcurrencyToken =
                Guid.NewGuid()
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
