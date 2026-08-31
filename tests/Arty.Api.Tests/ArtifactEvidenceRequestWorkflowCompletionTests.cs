using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    ArtifactEvidenceRequestWorkflowCompletionTests
{
    [Fact]
    public async Task
        OrganizationProjection_ReturnsCanonicalRequestIdentity()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var setup =
            await SeedRequestAsync(
                db,
                organizationId,
                ArtifactEvidenceRequestStatuses.Open);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        var result =
            await service.GetForOrganizationAsync(
                organizationId,
                setup.Request.Id);

        Assert.NotNull(result);

        Assert.Equal(
            setup.Request.Id,
            result!.Id);

        Assert.Equal(
            setup.Assessment.Id,
            result.AssessmentId);

        Assert.Equal(
            organizationId,
            result.TargetOrganizationId);

        Assert.Equal(
            setup.Request.RequestNumber,
            result.RequestNumber);
    }

    [Fact]
    public async Task
        Submission_WithTrustedExactArtifactVersion_Succeeds()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var setup =
            await SeedRequestAsync(
                db,
                organizationId,
                ArtifactEvidenceRequestStatuses.InProgress);

        await LinkArtifactAsync(
            db,
            setup,
            organizationId,
            trusted:
                true);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        var result =
            await service.TransitionAsync(
                new TransitionArtifactEvidenceRequestCommand(
                    organizationId,
                    setup.Assessment.Id,
                    setup.Request.Id,
                    ArtifactEvidenceRequestStatuses
                        .EvidenceSubmitted,
                    null,
                    setup.Request.ConcurrencyToken,
                    Actor(
                        organizationId)));

        Assert.Equal(
            ArtifactEvidenceRequestStatuses
                .EvidenceSubmitted,
            result.Status);
    }

    [Fact]
    public async Task
        Submission_WithUntrustedArtifactVersion_FailsClosed()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var setup =
            await SeedRequestAsync(
                db,
                organizationId,
                ArtifactEvidenceRequestStatuses.InProgress);

        await LinkArtifactAsync(
            db,
            setup,
            organizationId,
            trusted:
                false);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceRequestTenantException>(
                () =>
                    service.TransitionAsync(
                        new TransitionArtifactEvidenceRequestCommand(
                            organizationId,
                            setup.Assessment.Id,
                            setup.Request.Id,
                            ArtifactEvidenceRequestStatuses
                                .EvidenceSubmitted,
                            null,
                            setup.Request
                                .ConcurrencyToken,
                            Actor(
                                organizationId))));

        Assert.Equal(
            "artifact.evidence_request.artifact_version_not_trusted",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);
    }

    private static async Task LinkArtifactAsync(
        TenantDbContext db,
        RequestSetup setup,
        Guid organizationId,
        bool trusted)
    {
        var artifact =
            new Artifact
            {
                Id =
                    Guid.NewGuid(),

                OwnerOrganizationId =
                    organizationId,

                OwnershipKind =
                    ArtifactOwnershipKinds.Organization,

                Name =
                    "MFA configuration export",

                Status =
                    "Active",

                CreatedAtUtc =
                    DateTime.UtcNow
                        .AddMinutes(-5)
            };

        var version =
            new ArtifactVersion
            {
                Id =
                    Guid.NewGuid(),

                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    1,

                FileName =
                    "mfa-export.json",

                StorageObjectKey =
                    "trusted/mfa-export.json",

                ContentType =
                    "application/json",

                FileSizeBytes =
                    128,

                Sha256Hash =
                    new string(
                        'a',
                        64),

                StorageState =
                    trusted
                        ? ArtifactStorageStates.Released
                        : ArtifactStorageStates.Quarantined,

                LifecycleState =
                    trusted
                        ? ArtifactVersionLifecycleStates.Finalized
                        : ArtifactVersionLifecycleStates.Draft,

                FinalizedAtUtc =
                    trusted
                        ? DateTime.UtcNow
                            .AddMinutes(-1)
                        : null,

                CreatedAtUtc =
                    DateTime.UtcNow
                        .AddMinutes(-4)
            };

        artifact.CurrentVersionId =
            version.Id;

        if (trusted)
        {
            artifact.CurrentFinalizedVersionId =
                version.Id;
        }

        db.Artifacts.Add(
            artifact);

        db.ArtifactVersions.Add(
            version);

        db.ArtifactEvidenceRequestAssociations.Add(
            new ArtifactEvidenceRequestAssociation
            {
                EvidenceRequestId =
                    setup.Request.Id,

                AssessmentId =
                    setup.Assessment.Id,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    version.Id,

                ArtifactOwnerOrganizationId =
                    organizationId,

                OwnershipKindSnapshot =
                    ArtifactOwnershipKinds.Organization,

                LinkedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    organizationId,

                AccessPath =
                    "DirectMember",

                LinkedAtUtc =
                    DateTime.UtcNow
            });

        await db.SaveChangesAsync();
    }

    private static async Task<RequestSetup>
        SeedRequestAsync(
            TenantDbContext db,
            Guid organizationId,
            string status)
    {
        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    $"Assessment-{Guid.NewGuid():N}",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "Rev 2",

                AssessmentType =
                    "CMMC",

                Status =
                    "In Progress",

                IsFinalized =
                    false
            };

        var request =
            new ArtifactEvidenceRequest
            {
                Id =
                    Guid.NewGuid(),

                RequestNumber =
                    $"ER-{Guid.NewGuid():N}",

                AssessmentId =
                    assessment.Id,

                TargetOrganizationId =
                    organizationId,

                Title =
                    "Provide MFA evidence",

                EvidenceNeeded =
                    "Current MFA configuration export.",

                FrameworkSnapshot =
                    "CMMC · 2 · Rev 2",

                CollectionMethod =
                    ArtifactCollectionMethods.Manual,

                RequestedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    organizationId,

                RecipientOrganizationId =
                    organizationId,

                Priority =
                    ArtifactEvidenceRequestPriorities.Normal,

                RequestedAtUtc =
                    DateTime.UtcNow,

                Status =
                    status,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Assessments.Add(
            assessment);

        db.ArtifactEvidenceRequests.Add(
            request);

        await db.SaveChangesAsync();

        return new(
            assessment,
            request);
    }

    private static DefinitionActorContext Actor(
        Guid organizationId) =>
        new(
            UserId:
                Guid.NewGuid(),

            ActorOrganizationId:
                organizationId,

            AccessPath:
                "DirectMember",

            Designation:
                null,

            AccessGrantId:
                null);

    private static TenantDbContext CreateDb()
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

    private sealed record RequestSetup(
        Assessment Assessment,
        ArtifactEvidenceRequest Request);
}