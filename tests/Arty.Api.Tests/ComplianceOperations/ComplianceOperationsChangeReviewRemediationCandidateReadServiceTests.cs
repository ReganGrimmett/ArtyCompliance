using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRemediationCandidateReadServiceTests
{
    [Fact]
    public async Task
        Lists_only_open_non_archived_candidates_across_authorized_domains()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        AddTask(
            db,
            "TSK-OPEN",
            WorkItemStatuses.Backlog,
            archived:
                false);

        AddTask(
            db,
            "TSK-COMPLETE",
            WorkItemStatuses.Complete,
            archived:
                false);

        AddTask(
            db,
            "TSK-CANCELLED",
            WorkItemStatuses.Cancelled,
            archived:
                false);

        AddTask(
            db,
            "TSK-ARCHIVED",
            WorkItemStatuses.Backlog,
            archived:
                true);

        AddFinding(
            db,
            "FND-OPEN",
            FindingLifecycleStates.Open,
            archived:
                false);

        AddFinding(
            db,
            "FND-CLOSED",
            FindingLifecycleStates.Closed,
            archived:
                false);

        AddPoam(
            db,
            "POAM-OPEN",
            PoamItemStates.Open,
            itemArchived:
                false,
            planArchived:
                false);

        AddPoam(
            db,
            "POAM-CLOSED",
            PoamItemStates.Closed,
            itemArchived:
                false,
            planArchived:
                false);

        AddPoam(
            db,
            "POAM-ARCHIVED",
            PoamItemStates.Open,
            itemArchived:
                false,
            planArchived:
                true);

        await db.SaveChangesAsync();

        var result =
            await Service(
                    Context(
                        target,
                        ArtyPermissions.Work.View,
                        ArtyPermissions.Finding.View,
                        ArtyPermissions.Poam.View))
                .ListAsync(
                    db,
                    target,
                    review.Id,
                    search:
                        null,
                    take:
                        25);

        Assert.Equal(
            3,
            result.Items.Count);

        Assert.Contains(
            result.Items,
            item =>
                item.Kind ==
                    ComplianceOperationsLinkedWorkKinds.Task &&
                item.Reference ==
                    "TSK-OPEN");

        Assert.Contains(
            result.Items,
            item =>
                item.Kind ==
                    ComplianceOperationsLinkedWorkKinds.Finding &&
                item.Reference ==
                    "FND-OPEN");

        Assert.Contains(
            result.Items,
            item =>
                item.Kind ==
                    ComplianceOperationsLinkedWorkKinds.Poam &&
                item.Reference.Contains(
                    "POAM-OPEN",
                    StringComparison.Ordinal));

        Assert.Equal(
            3,
            result.AvailableKinds.Count);
    }

    [Fact]
    public async Task
        Omits_domains_without_companion_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        AddTask(
            db,
            "TSK-001",
            WorkItemStatuses.Backlog,
            archived:
                false);

        AddFinding(
            db,
            "FND-001",
            FindingLifecycleStates.Open,
            archived:
                false);

        await db.SaveChangesAsync();

        var result =
            await Service(
                    Context(
                        target,
                        ArtyPermissions.Work.View))
                .ListAsync(
                    db,
                    target,
                    review.Id,
                    search:
                        null,
                    take:
                        25);

        Assert.Single(
            result.AvailableKinds);

        Assert.Equal(
            ComplianceOperationsLinkedWorkKinds.Task,
            result.AvailableKinds[0]);

        Assert.All(
            result.Items,
            item =>
                Assert.Equal(
                    ComplianceOperationsLinkedWorkKinds.Task,
                    item.Kind));
    }

    [Fact]
    public async Task
        Search_is_bounded_and_server_filtered()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        AddTask(
            db,
            "TSK-ALPHA",
            WorkItemStatuses.Backlog,
            archived:
                false);

        AddTask(
            db,
            "TSK-BETA",
            WorkItemStatuses.Backlog,
            archived:
                false);

        await db.SaveChangesAsync();

        var result =
            await Service(
                    Context(
                        target,
                        ArtyPermissions.Work.View))
                .ListAsync(
                    db,
                    target,
                    review.Id,
                    "alpha",
                    1);

        var candidate =
            Assert.Single(
                result.Items);

        Assert.Equal(
            "TSK-ALPHA",
            candidate.Reference);
    }

    [Fact]
    public async Task
        Rejects_non_pending_change_review()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        review.Status =
            ComplianceOperationsChangeReviewStatuses
                .Declined;

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        Service(
                                Context(
                                    target,
                                    ArtyPermissions.Work.View))
                            .ListAsync(
                                db,
                                target,
                                review.Id,
                                null,
                                25));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "change-review.remediation-candidates.review-not-pending",
            exception.Code);
    }

    [Fact]
    public async Task
        Enforces_subject_specific_decline_authority()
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

        var grants =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.ChangeReviews.Decline,
                    P.Users.View,
                    ArtyPermissions.Work.View
                },
                StringComparer.Ordinal);

        var current =
            new ActiveSecurityContext(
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
                grants);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        Service(current)
                            .ListAsync(
                                db,
                                target,
                                review.Id,
                                null,
                                25));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "change-review.security.subject-denied",
            exception.Code);
    }

    [Fact]
    public async Task
        Rejects_unbounded_search_and_take()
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
            Service(
                Context(
                    target,
                    ArtyPermissions.Work.View));

        var searchException =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.ListAsync(
                            db,
                            target,
                            review.Id,
                            new string(
                                'x',
                                201),
                            25));

        Assert.Equal(
            "change-review.remediation-candidates.search-invalid",
            searchException.Code);

        var takeException =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                    () =>
                        service.ListAsync(
                            db,
                            target,
                            review.Id,
                            null,
                            51));

        Assert.Equal(
            "change-review.remediation-candidates.take-invalid",
            takeException.Code);
    }

    private static
        ComplianceOperationsChangeReviewRemediationCandidateReadService
        Service(
            ActiveSecurityContext current) =>
        new(
            new StaticSecurityContext(
                current));

    private static ActiveSecurityContext
        Context(
            Guid target,
            params string[] permissions)
    {
        var grants =
            new HashSet<string>(
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View,
                    P.ChangeReviews.Decline,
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
            grants);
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
                    "CR-000001",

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
                    "User change",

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
            TenantDbContext db,
            string key,
            string status,
            bool archived)
    {
        var item =
            new AssessmentWorkItem
            {
                AssessmentId =
                    null,

                WorkItemKey =
                    key,

                Title =
                    key + " title",

                Status =
                    status,

                Priority =
                    WorkItemPriorities.Normal,

                IsArchived =
                    archived,

                CreatedByUserId =
                    Guid.NewGuid()
            };

        db.Set<AssessmentWorkItem>()
            .Add(
                item);

        return item;
    }

    private static AssessmentFinding
        AddFinding(
            TenantDbContext db,
            string reference,
            string status,
            bool archived)
    {
        var item =
            new AssessmentFinding
            {
                AssessmentId =
                    null,

                ReferenceCode =
                    reference,

                Title =
                    reference + " title",

                Statement =
                    "Finding statement.",

                LifecycleState =
                    status,

                SourceType =
                    "Manual",

                IsArchived =
                    archived,

                CreatedByUserId =
                    Guid.NewGuid()
            };

        db.Set<AssessmentFinding>()
            .Add(
                item);

        return item;
    }

    private static AssessmentPoamItem
        AddPoam(
            TenantDbContext db,
            string key,
            string status,
            bool itemArchived,
            bool planArchived)
    {
        var plan =
            new AssessmentPoamPlan
            {
                AssessmentId =
                    Guid.NewGuid(),

                PlanKey =
                    key,

                Title =
                    key + " plan",

                IsArchived =
                    planArchived,

                CreatedByUserId =
                    Guid.NewGuid()
            };

        var item =
            new AssessmentPoamItem
            {
                PlanId =
                    plan.Id,

                RequirementStableKey =
                    "REQ-1",

                Title =
                    key + " item",

                Deficiency =
                    "Deficiency",

                RemediationPlan =
                    "Remediate",

                Status =
                    status,

                IsArchived =
                    itemArchived,

                CreatedByUserId =
                    Guid.NewGuid()
            };

        db.Set<AssessmentPoamPlan>()
            .Add(
                plan);

        db.Set<AssessmentPoamItem>()
            .Add(
                item);

        return item;
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240lbcb-" +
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
            cancellationToken
                .ThrowIfCancellationRequested();

            return Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
        }
    }
}