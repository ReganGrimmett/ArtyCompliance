// Step 237H: Organization Artifact workflow regression tests.

using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactLibraryWorkflowRegressionTests
{
    [Fact]
    public async Task
        Summary_IsOrganizationWideAndExcludesDeleted()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var active =
            Artifact(
                target,
                ArtifactLifecycleStates.Approved);

        var draft =
            Artifact(
                target,
                ArtifactLifecycleStates.Pending);

        var requested =
            Artifact(
                target,
                ArtifactLifecycleStates
                    .ChangesRequested);

        var archived =
            Artifact(
                target,
                ArtifactLifecycleStates.Archived);

        archived.IsArchived =
            true;

        var deleted =
            Artifact(
                target,
                ArtifactLifecycleStates.Pending);

        deleted.IsDeleted =
            true;

        deleted.DeletedAtUtc =
            DateTime.UtcNow;

        var foreign =
            Artifact(
                Guid.NewGuid(),
                ArtifactLifecycleStates.Pending);

        db.Artifacts.AddRange(
            active,
            draft,
            requested,
            archived,
            deleted,
            foreign);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var summary =
            await service.GetLibrarySummaryAsync(
                target);

        Assert.Equal(
            4,
            summary.TotalArtifacts);

        Assert.Equal(
            3,
            summary.ActiveArtifacts);

        Assert.Equal(
            1,
            summary.DraftArtifacts);

        Assert.Equal(
            1,
            summary.ChangesRequested);
    }

    [Fact]
    public async Task
        ChangesRequested_CanBeResubmittedAndApproved()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var artifact =
            Artifact(
                target,
                ArtifactLifecycleStates
                    .ChangesRequested);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var inReview =
            await service.TransitionLifecycleAsync(
                new(
                    target,
                    artifact.Id,
                    artifact.ConcurrencyToken,
                    ArtifactLifecycleStates.InReview,
                    "Requested changes completed.",
                    Actor(
                        target)));

        Assert.Equal(
            ArtifactLifecycleStates.InReview,
            inReview.Status);

        var approved =
            await service.TransitionLifecycleAsync(
                new(
                    target,
                    artifact.Id,
                    inReview.ConcurrencyToken,
                    ArtifactLifecycleStates.Approved,
                    null,
                    Actor(
                        target)));

        Assert.Equal(
            ArtifactLifecycleStates.Approved,
            approved.Status);

        Assert.Contains(
            db.ArtifactLifecycleEvents,
            value =>
                value.ArtifactId ==
                    artifact.Id &&
                value.EventType ==
                    "artifact.organization.state_changed" &&
                value.NewState ==
                    ArtifactLifecycleStates.Approved);
    }

    [Fact]
    public async Task
        DeclineAndChangeRequest_RequireReason()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var artifact =
            Artifact(
                target,
                ArtifactLifecycleStates.InReview);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var changeException =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.TransitionLifecycleAsync(
                        new(
                            target,
                            artifact.Id,
                            artifact.ConcurrencyToken,
                            ArtifactLifecycleStates
                                .ChangesRequested,
                            null,
                            Actor(
                                target))));

        Assert.Equal(
            "artifact.library.lifecycle_reason_required",
            changeException.Code);

        var rejectException =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.TransitionLifecycleAsync(
                        new(
                            target,
                            artifact.Id,
                            artifact.ConcurrencyToken,
                            ArtifactLifecycleStates.Rejected,
                            null,
                            Actor(
                                target))));

        Assert.Equal(
            "artifact.library.lifecycle_reason_required",
            rejectException.Code);
    }

    [Fact]
    public async Task
        VersionHistory_IsOrganizationScopedAndNewestFirst()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var artifact =
            Artifact(
                target,
                ArtifactLifecycleStates.Pending);

        var first =
            Version(
                artifact.Id,
                1);

        var second =
            Version(
                artifact.Id,
                2);

        first.CreatedAtUtc =
            DateTime.UtcNow
                .AddMinutes(
                    -10);

        second.CreatedAtUtc =
            DateTime.UtcNow;

        artifact.CurrentVersionId =
            second.Id;

        db.Artifacts.Add(
            artifact);

        db.ArtifactVersions.AddRange(
            first,
            second);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var versions =
            await service.ListVersionsAsync(
                target,
                artifact.Id);

        Assert.Equal(
            2,
            versions.Count);

        Assert.Equal(
            2,
            versions[0]
                .VersionNumber);

        Assert.Equal(
            1,
            versions[1]
                .VersionNumber);

        var foreign =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.ListVersionsAsync(
                        Guid.NewGuid(),
                        artifact.Id));

        Assert.Equal(
            "artifact.library.artifact_not_found",
            foreign.Code);
    }

    private static Artifact Artifact(
        Guid organizationId,
        string status)
    {
        return new Artifact
        {
            Id =
                Guid.NewGuid(),

            AssessmentId =
                null,

            OwnerOrganizationId =
                organizationId,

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
                $"Artifact {Guid.NewGuid():N}",

            Status =
                status,


            PublicationState =
                status ==
                    ArtifactLifecycleStates
                        .ChangesRequested
                    ? OrganizationArtifactPublicationStates
                        .ChangesRequested
                    : status ==
                        ArtifactLifecycleStates
                            .Approved
                        ? OrganizationArtifactPublicationStates
                            .Approved
                        : status ==
                            ArtifactLifecycleStates
                                .InReview
                            ? OrganizationArtifactPublicationStates
                                .PendingApproval
                            : status ==
                                ArtifactLifecycleStates
                                    .Rejected
                                ? OrganizationArtifactPublicationStates
                                    .Declined
                                : OrganizationArtifactPublicationStates
                                    .Draft,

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

    private static ArtifactVersion Version(
        Guid artifactId,
        int versionNumber)
    {
        return new ArtifactVersion
        {
            Id =
                Guid.NewGuid(),

            ArtifactId =
                artifactId,

            VersionNumber =
                versionNumber,

            LifecycleState =
                ArtifactVersionLifecycleStates.Draft,

            StorageState =
                ArtifactStorageStates.Released,

            FileName =
                $"evidence-{versionNumber}.pdf",

            StorageObjectKey =
                $"tests/{Guid.NewGuid():N}",

            ContentType =
                "application/pdf",

            FileSizeBytes =
                100,

            Sha256Hash =
                new string(
                    'a',
                    64),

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
