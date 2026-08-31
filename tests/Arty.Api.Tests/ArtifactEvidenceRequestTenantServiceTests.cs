using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    ArtifactEvidenceRequestTenantServiceTests
{
    [Fact]
    public async Task
        Assign_OpenRequest_AssignsAndAdvancesConcurrency()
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

        var originalToken =
            setup.Request.ConcurrencyToken;

        var assignedUserId =
            Guid.NewGuid();

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        var result =
            await service.AssignAsync(
                new AssignArtifactEvidenceRequestCommand(
                    organizationId,
                    setup.Assessment.Id,
                    setup.Request.Id,
                    assignedUserId,
                    originalToken,
                    Actor(
                        organizationId)));

        Assert.Equal(
            ArtifactEvidenceRequestStatuses.Assigned,
            result.Status);

        Assert.Equal(
            assignedUserId,
            result.AssignedToUserId);

        Assert.NotEqual(
            originalToken,
            result.ConcurrencyToken);

        var audit =
            Assert.Single(
                await db.Set<
                        ArtifactEvidenceGovernanceAuditEvent>()
                    .Where(
                        item =>
                            item.EventType ==
                                "EvidenceRequestAssigned")
                    .ToListAsync());

        Assert.Equal(
            organizationId,
            audit.TargetOrganizationId);

        Assert.Equal(
            organizationId,
            audit.ActorOrganizationId);
    }

    [Fact]
    public async Task
        Mutation_WithStaleConcurrencyToken_FailsClosed()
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

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceRequestTenantException>(
                () =>
                    service.AssignAsync(
                        new AssignArtifactEvidenceRequestCommand(
                            organizationId,
                            setup.Assessment.Id,
                            setup.Request.Id,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            Actor(
                                organizationId))));

        Assert.Equal(
            "artifact.evidence_request.concurrency",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        InvalidLifecycleTransition_IsRejected()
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

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceRequestTenantException>(
                () =>
                    service.TransitionAsync(
                        new TransitionArtifactEvidenceRequestCommand(
                            organizationId,
                            setup.Assessment.Id,
                            setup.Request.Id,
                            ArtifactEvidenceRequestStatuses.Accepted,
                            null,
                            setup.Request.ConcurrencyToken,
                            Actor(
                                organizationId))));

        Assert.Equal(
            "artifact.evidence_request.transition_invalid",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        UpdateRequested_RequiresAuditableReason()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var setup =
            await SeedRequestAsync(
                db,
                organizationId,
                ArtifactEvidenceRequestStatuses.UnderReview);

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
                            ArtifactEvidenceRequestStatuses.UpdateRequested,
                            null,
                            setup.Request.ConcurrencyToken,
                            Actor(
                                organizationId))));

        Assert.Equal(
            "artifact.evidence_request.transition_reason_required",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        EvidenceSubmitted_RequiresLinkedGovernedArtifact()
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
                            ArtifactEvidenceRequestStatuses.EvidenceSubmitted,
                            null,
                            setup.Request.ConcurrencyToken,
                            Actor(
                                organizationId))));

        Assert.Equal(
            "artifact.evidence_request.evidence_required",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        TerminalEvidenceRequest_CannotBeReassigned()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var setup =
            await SeedRequestAsync(
                db,
                organizationId,
                ArtifactEvidenceRequestStatuses.Accepted);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                ArtifactEvidenceRequestTenantException>(
                () =>
                    service.AssignAsync(
                        new AssignArtifactEvidenceRequestCommand(
                            organizationId,
                            setup.Assessment.Id,
                            setup.Request.Id,
                            Guid.NewGuid(),
                            setup.Request.ConcurrencyToken,
                            Actor(
                                organizationId))));

        Assert.Equal(
            "artifact.evidence_request.terminal",
            exception.Code);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        List_IsolatedByTargetOrganization()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        var otherOrganizationId =
            Guid.NewGuid();

        var target =
            await SeedRequestAsync(
                db,
                targetOrganizationId,
                ArtifactEvidenceRequestStatuses.Open);

        _ =
            await SeedRequestAsync(
                db,
                otherOrganizationId,
                ArtifactEvidenceRequestStatuses.Open);

        var service =
            new ArtifactEvidenceRequestTenantService(
                db);

        var result =
            await service.ListAsync(
                new ArtifactEvidenceRequestQuery(
                    targetOrganizationId,
                    null,
                    null,
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    null,
                    null,
                    null,
                    1,
                    25));

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            target.Request.Id,
            item.Id);

        Assert.Equal(
            targetOrganizationId,
            item.TargetOrganizationId);

        Assert.Equal(
            1,
            result.TotalCount);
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
                    "Provide current MFA configuration evidence",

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