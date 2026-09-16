using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewGovernanceTests
{
    [Fact]
    public async Task
        Decline_requires_canonical_task_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        var task =
            AddTask(
                db);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.DeclineAsync(
                        db,
                        new DeclineComplianceChangeReviewCommand(
                            target,
                            review.Id,
                            review.ConcurrencyToken,
                            "Remediation required.",
                            ComplianceOperationsLinkedWorkKinds
                                .Task,
                            task.Id)));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "change-review.linked-work.permission-denied",
            exception.Code);
    }

    [Fact]
    public async Task
        Associate_remediation_links_open_task_and_audits()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        var task =
            AddTask(
                db);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline,
                    ArtyPermissions.Work.View));

        var result =
            await service.AssociateRemediationAsync(
                db,
                new
                    AssociateComplianceChangeReviewRemediationCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        ComplianceOperationsLinkedWorkKinds
                            .Task,
                        task.Id));

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses.Pending,
            result.Status);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            result.LinkedWorkKind);

        Assert.Equal(
            task.Id,
            result.LinkedWorkId);

        var audit =
            Assert.Single(
                await db
                    .Set<ComplianceChangeReviewEvent>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsChangeReviewEventTypes
                .LinkedWorkAssociated,
            audit.EventType);
    }

    [Fact]
    public async Task
        Associate_remediation_can_replace_pending_link_with_audit_history()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var firstTask =
            AddTask(
                db);

        var secondTask =
            AddTask(
                db);

        var review =
            AddReview(
                db,
                target);

        review.LinkedWorkKind =
            ComplianceOperationsLinkedWorkKinds.Task;

        review.LinkedWorkId =
            firstTask.Id;

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline,
                    ArtyPermissions.Work.View));

        var result =
            await service.AssociateRemediationAsync(
                db,
                new
                    AssociateComplianceChangeReviewRemediationCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        ComplianceOperationsLinkedWorkKinds
                            .Task,
                        secondTask.Id));

        Assert.Equal(
            secondTask.Id,
            result.LinkedWorkId);

        var audit =
            Assert.Single(
                await db
                    .Set<ComplianceChangeReviewEvent>()
                    .ToArrayAsync());

        Assert.Contains(
            firstTask.Id.ToString("D"),
            audit.DetailsJson,
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            secondTask.Id.ToString("D"),
            audit.DetailsJson,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task
        Associate_remediation_cannot_replace_declined_link()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var firstTask =
            AddTask(
                db);

        var secondTask =
            AddTask(
                db);

        var review =
            AddReview(
                db,
                target);

        review.Status =
            ComplianceOperationsChangeReviewStatuses.Declined;

        review.LinkedWorkKind =
            ComplianceOperationsLinkedWorkKinds.Task;

        review.LinkedWorkId =
            firstTask.Id;

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline,
                    ArtyPermissions.Work.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.AssociateRemediationAsync(
                        db,
                        new
                            AssociateComplianceChangeReviewRemediationCommand(
                                target,
                                review.Id,
                                review.ConcurrencyToken,
                                ComplianceOperationsLinkedWorkKinds
                                    .Task,
                                secondTask.Id)));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "change-review.linked-work.conflict",
            exception.Code);
    }

    [Fact]
    public async Task
        Support_case_requires_manage_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.ManageSupportCaseAsync(
                        db,
                        new
                            ManageComplianceChangeReviewSupportCaseCommand(
                                target,
                                review.Id,
                                review.ConcurrencyToken,
                                "INC0012345",
                                "https://support.example.test/INC0012345")));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Support_case_associates_reference_url_and_audit()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.ManageSupportCase));

        var result =
            await service.ManageSupportCaseAsync(
                db,
                new
                    ManageComplianceChangeReviewSupportCaseCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        "INC0012345",
                        "https://support.example.test/INC0012345"));

        Assert.Equal(
            "INC0012345",
            result.SupportCaseReference);

        Assert.Equal(
            "https://support.example.test/INC0012345",
            result.SupportCaseUrl);

        var audit =
            Assert.Single(
                await db
                    .Set<ComplianceChangeReviewEvent>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsChangeReviewEventTypes
                .SupportCaseAssociated,
            audit.EventType);
    }

    [Fact]
    public async Task
        Support_case_can_clear_existing_association()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        review.SupportCaseReference =
            "INC0012345";

        review.SupportCaseUrl =
            "https://support.example.test/INC0012345";

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.ManageSupportCase));

        var result =
            await service.ManageSupportCaseAsync(
                db,
                new
                    ManageComplianceChangeReviewSupportCaseCommand(
                        target,
                        review.Id,
                        review.ConcurrencyToken,
                        null,
                        null));

        Assert.Null(
            result.SupportCaseReference);

        Assert.Null(
            result.SupportCaseUrl);

        Assert.Single(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Support_case_rejects_unsafe_url_scheme()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.ManageSupportCase));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.ManageSupportCaseAsync(
                        db,
                        new
                            ManageComplianceChangeReviewSupportCaseCommand(
                                target,
                                review.Id,
                                review.ConcurrencyToken,
                                "INC0012345",
                                "javascript:alert(1)")));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "change-review.support-case.url-invalid",
            exception.Code);
    }

    [Fact]
    public async Task
        Support_case_rejects_stale_concurrency()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.ManageSupportCase));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.ManageSupportCaseAsync(
                        db,
                        new
                            ManageComplianceChangeReviewSupportCaseCommand(
                                target,
                                review.Id,
                                Guid.NewGuid(),
                                "INC0012345",
                                null)));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "change-review.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task
        Bulk_approve_returns_partial_result_item_by_item()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var first =
            AddReview(
                db,
                target);

        var second =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var command =
            new BulkApproveComplianceChangeReviewsCommand(
                target,
                new[]
                {
                    new
                        BulkApproveComplianceChangeReviewItemCommand(
                            first.Id,
                            first.ConcurrencyToken,
                            "Bulk approved."),

                    new
                        BulkApproveComplianceChangeReviewItemCommand(
                            second.Id,
                            Guid.NewGuid(),
                            "Stale item.")
                });

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.BulkApprove,
                    P.ChangeReviews.Approve));

        var result =
            await service.BulkApproveAsync(
                db,
                command);

        Assert.Equal(
            2,
            result.RequestedCount);

        Assert.Equal(
            1,
            result.SucceededCount);

        Assert.Equal(
            1,
            result.FailedCount);

        Assert.True(
            result.Items[0].Succeeded);

        Assert.False(
            result.Items[1].Succeeded);

        Assert.Equal(
            "change-review.concurrency.stale",
            result.Items[1].ErrorCode);

        var persistedFirst =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        first.Id);

        var persistedSecond =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        second.Id);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Approved,
            persistedFirst.Status);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Pending,
            persistedSecond.Status);

        Assert.Equal(
            2,
            await db
                .Set<ComplianceChangeReviewEvent>()
                .CountAsync());
    }

    [Fact]
    public async Task
        Bulk_approve_enforces_subject_authorization_per_item()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var userReview =
            AddReview(
                db,
                target,
                ComplianceOperationsChangeCategories.Users);

        var deviceReview =
            AddReview(
                db,
                target,
                ComplianceOperationsChangeCategories.Devices);

        await db.SaveChangesAsync();

        var command =
            new BulkApproveComplianceChangeReviewsCommand(
                target,
                new[]
                {
                    new
                        BulkApproveComplianceChangeReviewItemCommand(
                            userReview.Id,
                            userReview.ConcurrencyToken,
                            null),

                    new
                        BulkApproveComplianceChangeReviewItemCommand(
                            deviceReview.Id,
                            deviceReview.ConcurrencyToken,
                            null)
                });

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.BulkApprove,
                    P.ChangeReviews.Approve,
                    P.Devices.View));

        var result =
            await service.BulkApproveAsync(
                db,
                command);

        Assert.Equal(
            1,
            result.SucceededCount);

        Assert.Equal(
            1,
            result.FailedCount);

        Assert.Equal(
            "change-review.security.subject-denied",
            result.Items[1].ErrorCode);
    }

    [Fact]
    public async Task
        Bulk_approve_requires_bulk_permission_before_processing()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Approve));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.BulkApproveAsync(
                        db,
                        new
                            BulkApproveComplianceChangeReviewsCommand(
                                target,
                                new[]
                                {
                                    new
                                        BulkApproveComplianceChangeReviewItemCommand(
                                            review.Id,
                                            review.ConcurrencyToken,
                                            null)
                                })));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        var persisted =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        review.Id);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Pending,
            persisted.Status);
    }

    private static
        ComplianceOperationsChangeReviewLifecycleService
        CreateService(
            ActiveSecurityContext current) =>
        new(
            new StaticSecurityContext(
                current));

    private static ActiveSecurityContext
        Context(
            Guid targetOrganizationId,
            Guid userId,
            params string[] permissions)
    {
        var grants =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.Users.View,
                    P.Users.ReviewChanges
                },
                StringComparer.Ordinal);

        foreach (var permission in permissions)
        {
            grants.Add(
                permission);
        }

        return new(
            userId,
            targetOrganizationId,
            targetOrganizationId,
            AssessmentId:
                null,
            AccessPath.DirectMember,
            Designation:
                null,
            AccessGrantId:
                null,
            grants);
    }

    private static ComplianceChangeReview
        AddReview(
            TenantDbContext db,
            Guid targetOrganizationId,
            string category =
                ComplianceOperationsChangeCategories.Users)
    {
        var changeType =
            category ==
            ComplianceOperationsChangeCategories.Devices
                ? "devices.new"
                : "users.new";

        var subjectKind =
            category ==
            ComplianceOperationsChangeCategories.Devices
                ? "Device"
                : "User";

        var review =
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    targetOrganizationId,

                FriendlyNumber =
                    "CR-" +
                    Guid.NewGuid()
                        .ToString("N")[..8],

                NormalizedChangeId =
                    Guid.NewGuid(),

                ChangeType =
                    changeType,

                CategoryKey =
                    category,

                SubjectObjectKind =
                    subjectKind,

                SubjectObjectId =
                    Guid.NewGuid(),

                Title =
                    "Governance test change",

                SourceKey =
                    "Entra",

                SourceAuthorityKey =
                    "governance-test",

                SourceBindingId =
                    Guid.NewGuid(),

                TriggerObservationId =
                    Guid.NewGuid(),

                BeforeSnapshotJson =
                    "{}",

                AfterSnapshotJson =
                    "{}",

                Status =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow
            };

        db.Set<ComplianceChangeReview>()
            .Add(
                review);

        return review;
    }

    private static AssessmentWorkItem
        AddTask(
            TenantDbContext db)
    {
        var task =
            new AssessmentWorkItem
            {
                WorkItemKey =
                    "T-" +
                    Guid.NewGuid()
                        .ToString("N"),

                Title =
                    "Change Review remediation",

                Status =
                    WorkItemStatuses.Backlog,

                Priority =
                    WorkItemPriorities.Normal,

                CreatedByUserId =
                    Guid.NewGuid(),

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentWorkItem>()
            .Add(
                task);

        return task;
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "change-review-governance-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed class StaticSecurityContext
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
                    default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}