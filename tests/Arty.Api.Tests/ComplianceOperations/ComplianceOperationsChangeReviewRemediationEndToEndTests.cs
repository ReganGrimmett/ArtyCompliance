using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationEndToEndTests
{
    [Fact]
    public async Task
        Authorized_candidate_read_is_non_mutating_and_decline_uses_selected_existing_task()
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

        var current =
            Context(
                target);

        var security =
            new StaticSecurityContext(
                current);

        var candidates =
            new
                ComplianceOperationsChangeReviewRemediationCandidateReadService(
                    security);

        var lifecycle =
            new
                ComplianceOperationsChangeReviewLifecycleService(
                    security);

        var response =
            await candidates.ListAsync(
                db,
                target,
                review.Id,
                search:
                    task.WorkItemKey,
                take:
                    25);

        var candidate =
            Assert.Single(
                response.Items);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            candidate.Kind);

        Assert.Equal(
            task.Id,
            candidate.Id);

        Assert.Equal(
            task.WorkItemKey,
            candidate.Reference);

        var beforeDecline =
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
            beforeDecline.Status);

        Assert.Null(
            beforeDecline.LinkedWorkKind);

        Assert.Null(
            beforeDecline.LinkedWorkId);

        Assert.Empty(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .ToArrayAsync());

        var result =
            await lifecycle.DeclineAsync(
                db,
                new DeclineComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    review.ConcurrencyToken,
                    "Existing remediation is required before this change can be accepted.",
                    candidate.Kind,
                    candidate.Id));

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

        var afterDecline =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                        review.Id);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Declined,
            afterDecline.Status);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            afterDecline.LinkedWorkKind);

        Assert.Equal(
            task.Id,
            afterDecline.LinkedWorkId);

        Assert.NotEmpty(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .ToArrayAsync());
    }

    private static ActiveSecurityContext
        Context(
            Guid target)
    {
        var permissions =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.ChangeReviews.Decline,
                    P.Users.View,
                    P.Users.ReviewChanges,
                    ArtyPermissions.Work.View
                },
                StringComparer.Ordinal);

        return new(
            Guid.NewGuid(),
            target,
            target,
            AssessmentId:
                null,
            AccessPath.DirectMember,
            Designation:
                null,
            AccessGrantId:
                null,
            permissions);
    }

    private static ComplianceChangeReview
        AddReview(
            TenantDbContext db,
            Guid target)
    {
        var review =
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    target,

                FriendlyNumber =
                    "CR-REM-001",

                NormalizedChangeId =
                    Guid.NewGuid(),

                ChangeType =
                    "Modified",

                CategoryKey =
                    ComplianceOperationsChangeCategories.Users,

                SubjectObjectKind =
                    "User",

                SubjectObjectId =
                    Guid.NewGuid(),

                Title =
                    "User access changed",

                SourceKey =
                    "Entra",

                SourceAuthorityKey =
                    "MicrosoftGraph",

                Status =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending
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
                AssessmentId =
                    null,

                WorkItemKey =
                    "TSK-REM-001",

                Title =
                    "Remediate unauthorized user access",

                Status =
                    WorkItemStatuses.Backlog,

                Priority =
                    WorkItemPriorities.Normal,

                IsArchived =
                    false,

                CreatedByUserId =
                    Guid.NewGuid()
            };

        db.Set<AssessmentWorkItem>()
            .Add(
                task);

        return task;
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240lbcc-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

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
                    default)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}