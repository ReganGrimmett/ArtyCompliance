using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Poam;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Poam;

public sealed class PoamTenantServiceTests
{
    [Fact]
    public async Task Level1ConditionalPlan_IsRejected()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id = Guid.NewGuid()
            };

        await using var db =
            CreateDbContext();

        db.Add(assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.CreatePlanAsync(
                        db,
                        organizationId,
                        new CreatePoamPlanRequest(
                            assessment.Id,
                            "POAM-1",
                            PoamPurposeKeys.CmmcConditional,
                            "Conditional POA&M",
                            CmmcPoamLevels.Level1)));

        Assert.Equal(
            400,
            exception.StatusCode);
    }

    [Fact]
    public async Task ConditionalPlan_CalculatesCloseoutDeadline()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id = Guid.NewGuid()
            };

        var conditionalDate =
            new DateTime(
                2026,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

        await using var db =
            CreateDbContext();

        db.Add(assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var result =
            await service.CreatePlanAsync(
                db,
                organizationId,
                new CreatePoamPlanRequest(
                    assessment.Id,
                    "POAM-1",
                    PoamPurposeKeys.CmmcConditional,
                    "Conditional POA&M",
                    CmmcPoamLevels.Level2,
                    conditionalDate,
                    CmmcAssessmentTrackKeys.Level2Certification));

        Assert.Equal(
            conditionalDate.AddDays(180),
            result.CloseoutDueAtUtc);
    }

    [Fact]
    public async Task CrossAssessmentFindingReference_FailsClosed()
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

        var finding =
            new Arty.Api.Data.Tenant.Findings.AssessmentFinding
            {
                AssessmentId =
                    otherAssessment.Id,
                ReferenceCode =
                    "F-1",
                Title =
                    "Gap",
                Statement =
                    "Gap",
                CreatedByUserId =
                    Guid.NewGuid()
            };

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            otherAssessment,
            finding);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var plan =
            await service.CreatePlanAsync(
                db,
                organizationId,
                new CreatePoamPlanRequest(
                    assessment.Id,
                    "POAM-1",
                    PoamPurposeKeys.Remediation,
                    "Remediation"));

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.CreateItemAsync(
                        db,
                        organizationId,
                        plan.PlanId,
                        new CreatePoamItemRequest(
                            plan.ConcurrencyToken,
                            finding.Id,
                            null,
                            null,
                            "Item",
                            "Deficiency",
                            "Remediate")));

        Assert.Equal(
            404,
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

        db.Add(assessment);

        await db.SaveChangesAsync();

        var context =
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
            new PoamTenantService(
                new TestCurrentSecurityContext(
                    context));

        var plan =
            await service.CreatePlanAsync(
                db,
                targetOrganizationId,
                new CreatePoamPlanRequest(
                    assessment.Id,
                    "POAM-1",
                    PoamPurposeKeys.Remediation,
                    "Remediation"));

        var history =
            Assert.Single(
                await db
                    .Set<AssessmentPoamHistory>()
                    .Where(
                        x =>
                            x.PlanId ==
                                plan.PlanId)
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
            grantId,
            history.AccessGrantId);
    }

    private static PoamTenantService
        CreateService(
            Guid organizationId)
    {
        var context =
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

        return new PoamTenantService(
            new TestCurrentSecurityContext(
                context));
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
            _context;

        public TestCurrentSecurityContext(
            ActiveSecurityContext? context)
        {
            _context =
                context;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default) =>
            Task.FromResult(_context);
    }
}