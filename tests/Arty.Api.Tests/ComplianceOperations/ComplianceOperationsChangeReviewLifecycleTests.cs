using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Productivity;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewLifecycleTests
{
    [Fact]
    public async Task Viewed_records_actor_context()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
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
                    user,
                    P.ChangeReviews.View));

        _ =
            await service.RecordViewedAsync(
                db,
                target,
                review.Id);

        var audit =
            Assert.Single(
                await db
                    .Set<ComplianceChangeReviewEvent>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsChangeReviewEventTypes
                .Viewed,
            audit.EventType);

        Assert.Equal(
            user,
            audit.UserId);

        Assert.Equal(
            target,
            audit.ActorOrganizationId);

        Assert.Equal(
            AccessPath.DirectMember.ToString(),
            audit.AccessPath);
    }

    [Fact]
    public async Task Approve_resolves_and_withdraws_notification()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        AddNotification(
            db,
            review);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Approve));

        var result =
            await service.ApproveAsync(
                db,
                new ApproveComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    review.ConcurrencyToken,
                    "Reviewed and accepted."));

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Approved,
            result.Status);

        Assert.NotNull(
            result.ResolvedAtUtc);

        var events =
            await db
                .Set<ComplianceChangeReviewEvent>()
                .OrderBy(
                    value =>
                        value.OccurredAtUtc)
                .ToArrayAsync();

        Assert.Equal(
            2,
            events.Length);

        Assert.Contains(
            events,
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .Approved);

        Assert.Contains(
            events,
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .Resolved);

        var notification =
            Assert.Single(
                await db
                    .Set<TenantNotification>()
                    .ToArrayAsync());

        Assert.NotNull(
            notification.WithdrawnAtUtc);
    }

    [Fact]
    public async Task Approve_rejects_stale_concurrency()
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
                    service.ApproveAsync(
                        db,
                        new ApproveComplianceChangeReviewCommand(
                            target,
                            review.Id,
                            Guid.NewGuid(),
                            null)));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "change-review.concurrency.stale",
            exception.Code);
    }

    [Fact]
    public async Task Decline_requires_reason()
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
                            " ",
                            ComplianceOperationsLinkedWorkKinds
                                .Task,
                            task.Id)));

        Assert.Equal(
            "change-review.reason.required",
            exception.Code);
    }

    [Fact]
    public async Task Decline_requires_existing_open_remediation()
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
                            Guid.NewGuid())));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "change-review.linked-work.task-not-found",
            exception.Code);
    }

    [Fact]
    public async Task Decline_links_open_task_and_audits()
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

        var result =
            await service.DeclineAsync(
                db,
                new DeclineComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    review.ConcurrencyToken,
                    "Investigate and remediate.",
                    ComplianceOperationsLinkedWorkKinds
                        .Task,
                    task.Id));

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Declined,
            result.Status);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            result.LinkedWorkKind);

        Assert.Equal(
            task.Id,
            result.LinkedWorkId);

        var events =
            await db
                .Set<ComplianceChangeReviewEvent>()
                .ToArrayAsync();

        Assert.Contains(
            events,
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .LinkedWorkAssociated);

        Assert.Contains(
            events,
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .Declined);
    }

    [Fact]
    public async Task Resolve_rejects_open_task()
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

        var declined =
            await service.DeclineAsync(
                db,
                new DeclineComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    review.ConcurrencyToken,
                    "Remediate.",
                    ComplianceOperationsLinkedWorkKinds
                        .Task,
                    task.Id));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.ResolveAsync(
                        db,
                        new ResolveComplianceChangeReviewCommand(
                            target,
                            review.Id,
                            declined.ConcurrencyToken,
                            null)));

        Assert.Equal(
            "change-review.resolve.task-open",
            exception.Code);
    }

    [Fact]
    public async Task Resolve_declined_review_after_task_completion()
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

        var declined =
            await service.DeclineAsync(
                db,
                new DeclineComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    review.ConcurrencyToken,
                    "Remediate.",
                    ComplianceOperationsLinkedWorkKinds
                        .Task,
                    task.Id));

        task.Status =
            WorkItemStatuses.Complete;

        task.CompletedAtUtc =
            DateTime.UtcNow;

        task.ConcurrencyToken =
            Guid.NewGuid();

        await db.SaveChangesAsync();

        var resolved =
            await service.ResolveAsync(
                db,
                new ResolveComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    declined.ConcurrencyToken,
                    "Remediation verified."));

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Resolved,
            resolved.Status);

        Assert.NotNull(
            resolved.ResolvedAtUtc);

        Assert.Contains(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .ToArrayAsync(),
            value =>
                value.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .Resolved);
    }

    [Fact]
    public async Task Provider_delegated_actor_is_preserved_in_audit()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var actorOrganization =
            Guid.NewGuid();

        var grant =
            Guid.NewGuid();

        var user =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        await db.SaveChangesAsync();

        var current =
            new ActiveSecurityContext(
                UserId:
                    user,

                TargetOrganizationId:
                    target,

                ActorOrganizationId:
                    actorOrganization,

                AssessmentId:
                    null,

                AccessPath:
                    AccessPath.ProviderDelegated,

                Designation:
                    AccessDesignation.Consultant,

                AccessGrantId:
                    grant,

                Permissions:
                    Permissions(
                        P.ChangeReviews.View));

        var service =
            CreateService(
                current);

        _ =
            await service.RecordViewedAsync(
                db,
                target,
                review.Id);

        var audit =
            Assert.Single(
                await db
                    .Set<ComplianceChangeReviewEvent>()
                    .ToArrayAsync());

        Assert.Equal(
            actorOrganization,
            audit.ActorOrganizationId);

        Assert.Equal(
            grant,
            audit.AccessGrantId);

        Assert.Equal(
            AccessPath.ProviderDelegated
                .ToString(),
            audit.AccessPath);
    }

    [Fact]
    public async Task Assessment_scoped_context_is_rejected()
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

        var current =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),

                TargetOrganizationId:
                    target,

                ActorOrganizationId:
                    target,

                AssessmentId:
                    Guid.NewGuid(),

                AccessPath:
                    AccessPath.DirectMember,

                Designation:
                    null,

                AccessGrantId:
                    null,

                Permissions:
                    Permissions(
                        P.ChangeReviews.View));

        var service =
            CreateService(
                current);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.RecordViewedAsync(
                        db,
                        target,
                        review.Id));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);
    }

    [Fact]
    public async Task Subject_review_permission_is_required_for_approval()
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

        var permissions =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.ChangeReviews.Approve,
                    P.Users.View
                },
                StringComparer.Ordinal);

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                target,
                target,
                null,
                AccessPath.DirectMember,
                null,
                null,
                permissions);

        var service =
            CreateService(
                current);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.ApproveAsync(
                        db,
                        new ApproveComplianceChangeReviewCommand(
                            target,
                            review.Id,
                            review.ConcurrencyToken,
                            null)));

        Assert.Equal(
            "change-review.security.subject-denied",
            exception.Code);
    }

    [Fact]
    public async Task
        Viewed_is_idempotent_per_actor_context_and_marks_own_notification_read()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var user =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        AddNotification(
            db,
            review);

        var notification =
            db.Set<TenantNotification>()
                .Local
                .Single();

        notification.RecipientUserId =
            user;

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    user,
                    P.ChangeReviews.View));

        _ =
            await service.RecordViewedAsync(
                db,
                target,
                review.Id);

        _ =
            await service.RecordViewedAsync(
                db,
                target,
                review.Id);

        var viewedEvents =
            await db
                .Set<ComplianceChangeReviewEvent>()
                .Where(
                    value =>
                        value.EventType ==
                            ComplianceOperationsChangeReviewEventTypes
                                .Viewed)
                .ToArrayAsync();

        Assert.Single(
            viewedEvents);

        Assert.Equal(
            user,
            viewedEvents[0].UserId);

        Assert.NotNull(
            notification.ReadAtUtc);

        Assert.Null(
            notification.DismissedAtUtc);

        Assert.Null(
            notification.WithdrawnAtUtc);
    }
    private static
        ComplianceOperationsChangeReviewLifecycleService
        CreateService(
            ActiveSecurityContext context) =>
        new(
            new StaticSecurityContext(
                context));

    private static ActiveSecurityContext Context(
        Guid targetOrganizationId,
        Guid userId,
        string permission) =>
        new(
            UserId:
                userId,

            TargetOrganizationId:
                targetOrganizationId,

            ActorOrganizationId:
                targetOrganizationId,

            AssessmentId:
                null,

            AccessPath:
                AccessPath.DirectMember,

            Designation:
                null,

            AccessGrantId:
                null,

            Permissions:
                Permissions(
                    permission));

    private static IReadOnlySet<string> Permissions(
        params string[] permissions)
    {
        var result =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.Users.View,
                    P.Users.ReviewChanges,
                    ArtyPermissions.Work.View,
                    ArtyPermissions.Finding.View,
                    ArtyPermissions.Poam.View
                },
                StringComparer.Ordinal);

        foreach (var permission in permissions)
        {
            result.Add(
                permission);
        }

        return result;
    }

    private static ComplianceChangeReview AddReview(
        TenantDbContext db,
        Guid targetOrganizationId)
    {
        var review =
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    targetOrganizationId,

                FriendlyNumber =
                    "CR-000001",

                NormalizedChangeId =
                    Guid.NewGuid(),

                ChangeType =
                    "users.new",

                CategoryKey =
                    ComplianceOperationsChangeCategories
                        .Users,

                SubjectObjectKind =
                    "User",

                SubjectObjectId =
                    Guid.NewGuid(),

                Title =
                    "Users change: users.new",

                SourceKey =
                    "Entra",

                SourceAuthorityKey =
                    "tenant-test",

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

    private static AssessmentWorkItem AddTask(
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

    private static void AddNotification(
        TenantDbContext db,
        ComplianceChangeReview review)
    {
        db.Set<TenantNotification>()
            .Add(
                new TenantNotification
                {
                    TargetOrganizationId =
                        review.TargetOrganizationId,

                    RecipientUserId =
                        Guid.NewGuid(),

                    ScopeKey =
                        "ComplianceOperations",

                    KindKey =
                        "ChangeReview",

                    SeverityKey =
                        "Information",

                    Title =
                        review.FriendlyNumber,

                    Body =
                        "Review required.",

                    SourceType =
                        ComplianceOperationsChangeReviewNotificationContracts
                            .SourceType,

                    SourceId =
                        review.Id,

                    SourceStableKey =
                        review.FriendlyNumber,

                    DedupeKey =
                        "change-review-test:" +
                        review.Id.ToString("N"),

                    AvailableAtUtc =
                        DateTime.UtcNow,

                    AccessPath =
                        "System",

                    CreatedAtUtc =
                        DateTime.UtcNow,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "change-review-lifecycle-" +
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
                    default) =>
            Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
    }
}