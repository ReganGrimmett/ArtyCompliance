using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Poam;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Poam;

public sealed class PoamCloseoutTenantServiceTests
{
    [Fact]
    public async Task CrossTargetOrganization_FailsClosed()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var otherOrganizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            CreateCloseoutService(
                targetOrganizationId);

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.ListEvidenceAsync(
                        db,
                        otherOrganizationId,
                        Guid.NewGuid()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task VersionedEvidence_RequiresExactVersionPin()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var plan =
            NewPlan(
                assessment.Id,
                PoamPurposeKeys.Remediation,
                PoamPlanStates.Active);

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            plan);

        await db.SaveChangesAsync();

        var service =
            CreateCloseoutService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.AddEvidenceAsync(
                        db,
                        organizationId,
                        plan.Id,
                        new CreatePoamEvidenceLinkRequest(
                            plan.ConcurrencyToken,
                            null,
                            null,
                            PoamEvidenceLinkTypes.ArtifactVersion,
                            Guid.NewGuid(),
                            null,
                            null,
                            null)));

        Assert.Equal(
            400,
            exception.StatusCode);
    }

    [Fact]
    public async Task IncorrectCloseoutAuthority_FailsClosed()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var plan =
            NewConditionalPlan(
                assessment.Id);

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            plan);

        await db.SaveChangesAsync();

        var service =
            CreateCloseoutService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.RecordCloseoutAssessmentAsync(
                        db,
                        organizationId,
                        plan.Id,
                        new RecordPoamCloseoutAssessmentRequest(
                            plan.ConcurrencyToken,
                            CmmcCloseoutAuthorityKinds
                                .OrganizationSelfAssessment,
                            DateTime.UtcNow)));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task ConditionalPlan_CannotCloseWithoutSuccessfulCloseout()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var plan =
            NewConditionalPlan(
                assessment.Id);

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            plan);

        await db.SaveChangesAsync();

        var service =
            CreateCloseoutService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.ClosePlanAsync(
                        db,
                        organizationId,
                        plan.Id,
                        new ClosePoamPlanRequest(
                            plan.ConcurrencyToken)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task GenericLifecycle_CannotBypassCloseoutGate()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var plan =
            NewConditionalPlan(
                assessment.Id);

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            plan);

        await db.SaveChangesAsync();

        var service =
            CreatePoamService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                PoamTenantException>(
                () =>
                    service.TransitionPlanAsync(
                        db,
                        organizationId,
                        plan.Id,
                        new TransitionPoamPlanRequest(
                            plan.ConcurrencyToken,
                            PoamPlanStates.Closed)));

        Assert.Equal(
            409,
            exception.StatusCode);

        Assert.Contains(
            "closeout validation",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SuccessfulAuthorizedCloseout_AllowsClosure()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var plan =
            NewConditionalPlan(
                assessment.Id);

        var closeout =
            new AssessmentPoamCloseoutAssessment
            {
                PlanId =
                    plan.Id,

                AttemptNumber =
                    1,

                AssessmentTrackKey =
                    CmmcAssessmentTrackKeys
                        .Level2Certification,

                AuthorityKind =
                    CmmcCloseoutAuthorityKinds
                        .C3Pao,

                Outcome =
                    CmmcCloseoutOutcomes
                        .Successful,

                PerformedAtUtc =
                    DateTime.UtcNow,

                RecordedAtUtc =
                    DateTime.UtcNow,

                RecordedByUserId =
                    Guid.NewGuid(),

                SnapshotJson =
                    "{}"
            };

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            plan,
            closeout);

        await db.SaveChangesAsync();

        var service =
            CreateCloseoutService(
                organizationId);

        var result =
            await service.ClosePlanAsync(
                db,
                organizationId,
                plan.Id,
                new ClosePoamPlanRequest(
                    plan.ConcurrencyToken));

        Assert.Equal(
            PoamPlanStates.Closed,
            result.Status);
    }

    private static Assessment
        NewAssessment() =>
        new()
        {
            Id = Guid.NewGuid()
        };

    private static AssessmentPoamPlan
        NewPlan(
            Guid assessmentId,
            string purpose,
            string status) =>
        new()
        {
            Id =
                Guid.NewGuid(),

            AssessmentId =
                assessmentId,

            PlanKey =
                $"POAM-{Guid.NewGuid():N}",

            PurposeKey =
                purpose,

            Title =
                "Test POA&M",

            Status =
                status,

            CreatedByUserId =
                Guid.NewGuid(),

            CreatedAtUtc =
                DateTime.UtcNow,

            ConcurrencyToken =
                Guid.NewGuid()
        };

    private static AssessmentPoamPlan
        NewConditionalPlan(
            Guid assessmentId)
    {
        var now =
            DateTime.UtcNow;

        return new AssessmentPoamPlan
        {
            Id =
                Guid.NewGuid(),

            AssessmentId =
                assessmentId,

            PlanKey =
                $"POAM-{Guid.NewGuid():N}",

            PurposeKey =
                PoamPurposeKeys.CmmcConditional,

            Title =
                "Conditional POA&M",

            Status =
                PoamPlanStates.ReadyForCloseout,

            ComplianceLevelKey =
                CmmcPoamLevels.Level2,

            AssessmentTrackKey =
                CmmcAssessmentTrackKeys
                    .Level2Certification,

            PolicyProfile =
                CmmcPoamPolicyProfiles
                    .Cfr32Part170V1,

            ConditionalStatusDateUtc =
                now.AddDays(-30),

            CloseoutDueAtUtc =
                now.AddDays(150),

            CreatedByUserId =
                Guid.NewGuid(),

            CreatedAtUtc =
                now,

            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static PoamCloseoutTenantService
        CreateCloseoutService(
            Guid organizationId) =>
        new(
            CreateSecurityContext(
                organizationId));

    private static PoamTenantService
        CreatePoamService(
            Guid organizationId) =>
        new(
            CreateSecurityContext(
                organizationId));

    private static ICurrentSecurityContext
        CreateSecurityContext(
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

        return new TestCurrentSecurityContext(
            context);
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