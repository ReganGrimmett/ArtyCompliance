using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.WorkManagement;

public sealed class WorkManagementTenantServiceTests
{
    [Fact]
    public async Task CrossTargetOrganization_FailsClosed()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                WorkManagementTenantException>(
                () =>
                    service.ListWorkItemsAsync(
                        db,
                        Guid.NewGuid()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task FinalizedAssessmentRejectsWorkItemCreation()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),

                IsFinalized =
                    true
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
                WorkManagementTenantException>(
                () =>
                    service.CreateWorkItemAsync(
                        db,
                        organizationId,
                        NewWorkItemRequest(
                            assessment.Id)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task DuplicateAssessmentResourceAssignment_IsRejected()
    {
        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid()
            };

        var role =
            new ResourceRoleDefinition
            {
                Id =
                    Guid.NewGuid(),

                RoleKey =
                    "assessment-lead",

                Name =
                    "Assessment Lead",

                CreatedByUserId =
                    Guid.NewGuid()
            };

        var userId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        db.AddRange(
            assessment,
            role);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var request =
            new AssignAssessmentResourceRequest(
                role.Id,
                userId,
                DateTime.UtcNow,
                null,
                null);

        await service.AssignAssessmentResourceAsync(
            db,
            organizationId,
            assessment.Id,
            request);

        var exception =
            await Assert.ThrowsAsync<
                WorkManagementTenantException>(
                () =>
                    service.AssignAssessmentResourceAsync(
                        db,
                        organizationId,
                        assessment.Id,
                        request));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    [Fact]
    public async Task WorkItemHistoryCapturesSecurityContext()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var actorOrganizationId =
            Guid.NewGuid();

        var grantId =
            Guid.NewGuid();

        var userId =
            Guid.NewGuid();

        var context =
            new ActiveSecurityContext(
                UserId:
                    userId,
                TargetOrganizationId:
                    targetOrganizationId,
                ActorOrganizationId:
                    actorOrganizationId,
                AssessmentId:
                    null,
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

        await using var db =
            CreateDbContext();

        var service =
            new WorkManagementTenantService(
                new TestCurrentSecurityContext(
                    context));

        var created =
            await service.CreateWorkItemAsync(
                db,
                targetOrganizationId,
                NewWorkItemRequest());

        var history =
            Assert.Single(
                await db
                    .Set<AssessmentWorkItemHistory>()
                    .Where(
                        x =>
                            x.WorkItemId ==
                            created.WorkItemId)
                    .ToListAsync());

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

    [Fact]
    public async Task InvalidLifecycleTransition_IsRejected()
    {
        var organizationId =
            Guid.NewGuid();

        await using var db =
            CreateDbContext();

        var service =
            CreateService(
                organizationId);

        var created =
            await service.CreateWorkItemAsync(
                db,
                organizationId,
                NewWorkItemRequest());

        var exception =
            await Assert.ThrowsAsync<
                WorkManagementTenantException>(
                () =>
                    service.TransitionWorkItemAsync(
                        db,
                        organizationId,
                        created.WorkItemId,
                        new TransitionWorkItemRequest(
                            created.ConcurrencyToken,
                            WorkItemStatuses.Complete)));

        Assert.Equal(
            409,
            exception.StatusCode);
    }

    private static CreateWorkItemRequest
        NewWorkItemRequest(
            Guid? assessmentId = null) =>
        new(
            assessmentId,
            $"WORK-{Guid.NewGuid():N}",
            "Work item",
            null,
            WorkItemPriorities.Normal,
            null,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(7));

    private static WorkManagementTenantService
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

        return new WorkManagementTenantService(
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