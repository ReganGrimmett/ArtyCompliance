using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.RichText;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextEditLeaseTenantServiceTests
{
    [Fact]
    public async Task
        ArtifactNarrative_AcquiresLeaseWithSecurityAttribution()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                userId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Artifact
                            .Upload
                    });

        var result =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        Assert.True(
            result.IsActive);

        Assert.True(
            result.IsOwnedByCurrentClient);

        Assert.NotNull(
            result.LeaseToken);

        Assert.Equal(
            userId,
            result.HolderUserId);

        var persisted =
            Assert.Single(
                db.GovernedRichTextEditLeases);

        Assert.Equal(
            AccessPath.DirectMember
                .ToString(),
            persisted.AccessPath);

        Assert.Single(
            db.GovernedRichTextEditLeaseAuditEvents);
    }

    [Fact]
    public async Task
        ArtifactNarrative_RejectsCallerWithoutEditPermission()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                Guid.NewGuid());

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextEditLeaseTenantException>(
                    () =>
                        service.AcquireAsync(
                            db,
                            organizationId,
                            GovernedRichTextEditLeaseResourceTypes
                                .ArtifactNarrative,
                            artifact.Id,
                            new(
                                "tab-a")));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        ActiveLease_RejectsSecondClientInstance()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                userId);

        var first =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextEditLeaseTenantException>(
                    () =>
                        service.AcquireAsync(
                            db,
                            organizationId,
                            GovernedRichTextEditLeaseResourceTypes
                                .ArtifactNarrative,
                            artifact.Id,
                            new(
                                "tab-b")));

        Assert.Equal(
            409,
            exception.StatusCode);

        Assert.Equal(
            "rich_text.edit_lease.held",
            exception.Code);

        Assert.NotNull(
            exception.Lease);

        Assert.Null(
            exception.Lease!
                .LeaseToken);

        Assert.Equal(
            first.HolderUserId,
            exception.Lease
                .HolderUserId);
    }

    [Fact]
    public async Task
        SameClient_ReacquireIsIdempotentAndPreservesLeaseToken()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var first =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var second =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        Assert.Equal(
            first.LeaseToken,
            second.LeaseToken);

        Assert.True(
            second.ExpiresAtUtc >=
            first.ExpiresAtUtc);

        Assert.Single(
            db.GovernedRichTextEditLeaseAuditEvents);
    }

    [Fact]
    public async Task
        HeartbeatExtendsLeaseWithoutAuditSpam()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var acquired =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var heartbeat =
            await service.HeartbeatAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    acquired.LeaseToken!.Value,
                    "tab-a"));

        Assert.True(
            heartbeat.IsOwnedByCurrentClient);

        Assert.True(
            heartbeat.ExpiresAtUtc >=
            acquired.ExpiresAtUtc);

        Assert.Single(
            db.GovernedRichTextEditLeaseAuditEvents);
    }

    [Fact]
    public async Task
        ReleasedLease_CanBeAcquiredByAnotherUser()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var firstService =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var first =
            await firstService.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var released =
            await firstService.ReleaseAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    first.LeaseToken!.Value,
                    "tab-a"));

        Assert.False(
            released.IsActive);

        var secondUser =
            Guid.NewGuid();

        var secondService =
            CreateArtifactService(
                organizationId,
                secondUser);

        var second =
            await secondService.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-b"));

        Assert.True(
            second.IsOwnedByCurrentClient);

        Assert.Equal(
            secondUser,
            second.HolderUserId);

        Assert.NotEqual(
            first.LeaseToken,
            second.LeaseToken);
    }

    [Fact]
    public async Task
        ExpiredLease_IsReclaimedWithoutHeartbeatAuditSpam()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var firstService =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var first =
            await firstService.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var persisted =
            Assert.Single(
                db.GovernedRichTextEditLeases);

        persisted.LastHeartbeatAtUtc =
            DateTime.UtcNow
                .AddMinutes(
                    -3);

        persisted.LeaseExpiresAtUtc =
            DateTime.UtcNow
                .AddMinutes(
                    -1);

        persisted.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var secondService =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var second =
            await secondService.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-b"));

        Assert.NotEqual(
            first.LeaseToken,
            second.LeaseToken);

        Assert.Equal(
            2,
            db.GovernedRichTextEditLeaseAuditEvents
                .Count());
    }

    [Fact]
    public async Task
        ObjectiveNarrative_RequiresMatchingAssessmentScope()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessmentId =
            Guid.NewGuid();

        var node =
            NewObjective(
                assessmentId);

        db.AssessmentFrameworkNodes.Add(
            node);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                Guid.NewGuid(),
                assessmentId:
                    assessmentId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .AssessmentObjective
                            .EditSummaryNotes
                    });

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextEditLeaseTenantException>(
                    () =>
                        service.AcquireAsync(
                            db,
                            organizationId,
                            GovernedRichTextEditLeaseResourceTypes
                                .AssessmentObjectiveNarrative,
                            node.Id,
                            new(
                                "tab-a",
                                Guid.NewGuid())));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "rich_text.edit_lease.assessment_scope_mismatch",
            exception.Code);
    }

    [Fact]
    public async Task
        ObjectiveNarrative_AllowsAnyCanonicalNarrativeEditPermission()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessmentId =
            Guid.NewGuid();

        var node =
            NewObjective(
                assessmentId);

        db.AssessmentFrameworkNodes.Add(
            node);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                Guid.NewGuid(),
                assessmentId:
                    assessmentId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .AssessmentObjective
                            .EditImplementationStatement
                    });

        var result =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .AssessmentObjectiveNarrative,
                node.Id,
                new(
                    "tab-a",
                    assessmentId));

        Assert.True(
            result.IsOwnedByCurrentClient);

        Assert.Equal(
            assessmentId,
            result.AssessmentId);
    }

    [Fact]
    public async Task
        WrongTargetOrganization_FailsClosed()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextEditLeaseTenantException>(
                    () =>
                        service.AcquireAsync(
                            db,
                            Guid.NewGuid(),
                            GovernedRichTextEditLeaseResourceTypes
                                .ArtifactNarrative,
                            artifact.Id,
                            new(
                                "tab-a")));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        RequireOwnedActive_AcceptsExactOwnedLease()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var acquired =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var validated =
            await service.RequireOwnedActiveAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                null,
                acquired.LeaseToken!.Value,
                "tab-a");

        Assert.True(
            validated.IsOwnedByCurrentClient);
    }

    [Fact]
    public async Task
        RequireOwnedActive_RejectsWrongClientInstance()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var acquired =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextEditLeaseTenantException>(
                    () =>
                        service.RequireOwnedActiveAsync(
                            db,
                            organizationId,
                            GovernedRichTextEditLeaseResourceTypes
                                .ArtifactNarrative,
                            artifact.Id,
                            null,
                            acquired.LeaseToken!.Value,
                            "tab-b"));

        Assert.Equal(
            404,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        RequireOwnedActive_RejectsExpiredLease()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateArtifactService(
                organizationId,
                Guid.NewGuid());

        var acquired =
            await service.AcquireAsync(
                db,
                organizationId,
                GovernedRichTextEditLeaseResourceTypes
                    .ArtifactNarrative,
                artifact.Id,
                new(
                    "tab-a"));

        var persisted =
            Assert.Single(
                db.GovernedRichTextEditLeases);

        persisted.LastHeartbeatAtUtc =
            DateTime.UtcNow
                .AddMinutes(
                    -3);

        persisted.LeaseExpiresAtUtc =
            DateTime.UtcNow
                .AddMinutes(
                    -1);

        persisted.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextEditLeaseTenantException>(
                    () =>
                        service.RequireOwnedActiveAsync(
                            db,
                            organizationId,
                            GovernedRichTextEditLeaseResourceTypes
                                .ArtifactNarrative,
                            artifact.Id,
                            null,
                            acquired.LeaseToken!.Value,
                            "tab-a"));

        Assert.Equal(
            409,
            exception.StatusCode);

        Assert.Equal(
            "rich_text.edit_lease.expired",
            exception.Code);
    }

    private static
        GovernedRichTextEditLeaseTenantService
        CreateArtifactService(
            Guid organizationId,
            Guid userId) =>
        CreateService(
            organizationId,
            userId,
            permissions:
                new[]
                {
                    ArtyPermissions
                        .Artifact
                        .Upload
                });

    private static
        GovernedRichTextEditLeaseTenantService
        CreateService(
            Guid organizationId,
            Guid userId,
            Guid? assessmentId = null,
            IEnumerable<string>? permissions =
                null)
    {
        var current =
            new ActiveSecurityContext(
                UserId:
                    userId,
                TargetOrganizationId:
                    organizationId,
                ActorOrganizationId:
                    organizationId,
                AssessmentId:
                    assessmentId,
                AccessPath:
                    AccessPath.DirectMember,
                Designation:
                    null,
                AccessGrantId:
                    null,
                Permissions:
                    new HashSet<string>(
                        permissions ??
                            Array.Empty<string>(),
                        StringComparer.Ordinal));

        return new
            GovernedRichTextEditLeaseTenantService(
                new StaticSecurityContext(
                    current));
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

        return new TenantDbContext(
            options);
    }

    private static Artifact
        NewArtifact(
            Guid organizationId) =>
        new()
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
                "Lease Artifact",
            Status =
                "Pending",
            MetadataJson =
                "{}",
            ProvenanceJson =
                "{}",
            CreatedAtUtc =
                DateTime.UtcNow,
            ConcurrencyToken =
                Guid.NewGuid()
        };

    private static AssessmentFrameworkNode
        NewObjective(
            Guid assessmentId) =>
        new()
        {
            Id =
                Guid.NewGuid(),
            AssessmentId =
                assessmentId,
            FrameworkVersionId =
                Guid.NewGuid(),
            FrameworkNodeId =
                Guid.NewGuid(),
            LogicalNodeId =
                Guid.NewGuid(),
            NodeKey =
                "AC.L2-3.1.1[a]",
            CanonicalType =
                FrameworkNodeTypes
                    .Objective,
            DisplayType =
                "Objective",
            Code =
                "AC.L2-3.1.1[a]",
            Title =
                "Authorized users",
            IsAssessable =
                true,
            WorkflowState =
                "NeedsEvidence",
            CreatedAtUtc =
                DateTime.UtcNow
        };

    private sealed class
        StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public StaticSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default) =>
            Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
    }
}
