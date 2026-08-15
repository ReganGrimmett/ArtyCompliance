using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.Findings;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Findings;

public sealed class FindingTenantServiceTests
{
    [Fact]
    public async Task Create_SnapshotsAssessmentNodeDetermination()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id = Guid.NewGuid()
            };

        var node =
            new AssessmentFrameworkNode
            {
                Id = Guid.NewGuid(),
                AssessmentId =
                    assessment.Id,
                Determination =
                    "NOT MET"
            };

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            node);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var result =
            await service.CreateAsync(
                db,
                organizationId,
                new CreateAssessmentFindingRequest(
                    assessment.Id,
                    node.Id,
                    "F-001",
                    FindingTypeKeys.Gap,
                    "Access control gap",
                    "Required behavior is not implemented.",
                    null,
                    null,
                    "High"));

        Assert.Equal(
            "NOT MET",
            result.DeterminationSnapshot);
    }

    [Fact]
    public async Task Create_CrossAssessmentNodeFailsClosed()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id = Guid.NewGuid()
            };

        var otherAssessment =
            new Assessment
            {
                Id = Guid.NewGuid()
            };

        var node =
            new AssessmentFrameworkNode
            {
                Id = Guid.NewGuid(),
                AssessmentId =
                    otherAssessment.Id
            };

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            otherAssessment,
            node);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                FindingTenantException>(
                () =>
                    service.CreateAsync(
                        db,
                        organizationId,
                        new CreateAssessmentFindingRequest(
                            assessment.Id,
                            node.Id,
                            "F-001",
                            FindingTypeKeys.Gap,
                            "Gap",
                            "Gap statement",
                            null,
                            null,
                            null)));

        Assert.Equal(
            404,
            exception.StatusCode);
    }

    [Fact]
    public async Task FinalizedAssessmentRejectsFindingMutation()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id = Guid.NewGuid(),
                IsFinalized = true
            };

        await using var db =
            CreateDbContext();

        db.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                FindingTenantException>(
                () =>
                    service.CreateAsync(
                        db,
                        organizationId,
                        new CreateAssessmentFindingRequest(
                            assessment.Id,
                            null,
                            "F-001",
                            FindingTypeKeys.Gap,
                            "Gap",
                            "Gap statement",
                            null,
                            null,
                            null)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task HistoryCapturesActorTargetAndGrant()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var grantId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id = Guid.NewGuid()
            };

        await using var db =
            CreateDbContext();

        db.Add(
            assessment);

        await db.SaveChangesAsync();

        var current =
            new ActiveSecurityContext(
                UserId:
                    userId,
                TargetOrganizationId:
                    targetOrganizationId,
                ActorOrganizationId:
                    actorOrganizationId,
                AssessmentId:
                    assessment.Id,
                AccessPath:
                    AccessPath.ProviderDelegated,
                Designation:
                    null,
                AccessGrantId:
                    grantId,
                Permissions:
                    new HashSet<string>(
                        ArtyPermissions.All,
                        StringComparer.Ordinal));

        var service =
            new FindingTenantService(
                new TestCurrentSecurityContext(
                    current));

        var result =
            await service.CreateAsync(
                db,
                targetOrganizationId,
                new CreateAssessmentFindingRequest(
                    assessment.Id,
                    null,
                    "F-001",
                    FindingTypeKeys.Gap,
                    "Gap",
                    "Gap statement",
                    null,
                    null,
                    null));

        var history =
            Assert.Single(
                await db
                    .Set<AssessmentFindingHistory>()
                    .Where(
                        x =>
                            x.FindingId ==
                                result.FindingId)
                    .ToListAsync());

        Assert.Equal(
            userId,
            history.ActorUserId);

        Assert.Equal(
            actorOrganizationId,
            history.ActorOrganizationId);

        Assert.Equal(
            targetOrganizationId,
            history.TargetOrganizationId);

        Assert.Equal(
            AccessPath.ProviderDelegated
                .ToString(),
            history.AccessPath);

        Assert.Equal(
            grantId,
            history.AccessGrantId);
    }

    private static FindingTenantService
        CreateService(
            Guid organizationId)
    {
        var current =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),
                TargetOrganizationId:
                    organizationId,
                ActorOrganizationId:
                    organizationId,
                AssessmentId:
                    null,
                AccessPath:
                    AccessPath.DirectMember,
                Designation:
                    null,
                AccessGrantId:
                    null,
                Permissions:
                    new HashSet<string>(
                        ArtyPermissions.All,
                        StringComparer.Ordinal));

        return new FindingTenantService(
            new TestCurrentSecurityContext(
                current));
    }

    private static TenantDbContext
        CreateDbContext()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class
        TestCurrentSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext?
            _current;

        public TestCurrentSecurityContext(
            ActiveSecurityContext? current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default)
        {
            return Task.FromResult(
                _current);
        }
    }
}