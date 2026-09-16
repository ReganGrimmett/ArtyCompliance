using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Poam;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewGovernanceHardeningTests
{
    [Fact]
    public async Task
        Bulk_approve_rejects_duplicate_review_ids_before_mutation()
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
                    P.ChangeReviews.BulkApprove,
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
                                            "First"),

                                    new
                                        BulkApproveComplianceChangeReviewItemCommand(
                                            review.Id,
                                            review.ConcurrencyToken,
                                            "Duplicate")
                                })));

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            exception.StatusCode);

        Assert.Equal(
            "change-review.bulk.duplicate-item",
            exception.Code);

        var persisted =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleAsync(
                    item =>
                        item.Id ==
                        review.Id);

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Pending,
            persisted.Status);

        Assert.Empty(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        Associate_remediation_rejects_archived_poam_item()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        var pair =
            AddPoam(
                db,
                itemArchived:
                    true,
                planArchived:
                    false,
                itemStatus:
                    PoamItemStates.Open);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline,
                    ArtyPermissions.Poam.View));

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
                                    .Poam,
                                pair.Item.Id)));

        Assert.Equal(
            "change-review.linked-work.poam-not-found",
            exception.Code);
    }

    [Fact]
    public async Task
        Associate_remediation_rejects_poam_from_archived_plan()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        var pair =
            AddPoam(
                db,
                itemArchived:
                    false,
                planArchived:
                    true,
                itemStatus:
                    PoamItemStates.Open);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline,
                    ArtyPermissions.Poam.View));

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
                                    .Poam,
                                pair.Item.Id)));

        Assert.Equal(
            "change-review.linked-work.poam-not-found",
            exception.Code);
    }

    [Fact]
    public async Task
        Resolve_rejects_closed_poam_from_archived_plan()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            AddReview(
                db,
                target);

        var pair =
            AddPoam(
                db,
                itemArchived:
                    false,
                planArchived:
                    true,
                itemStatus:
                    PoamItemStates.Closed);

        review.Status =
            ComplianceOperationsChangeReviewStatuses
                .Declined;

        review.LinkedWorkKind =
            ComplianceOperationsLinkedWorkKinds.Poam;

        review.LinkedWorkId =
            pair.Item.Id;

        await db.SaveChangesAsync();

        var service =
            CreateService(
                Context(
                    target,
                    Guid.NewGuid(),
                    P.ChangeReviews.Decline,
                    ArtyPermissions.Poam.View));

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsChangeReviewLifecycleException>(
                () =>
                    service.ResolveAsync(
                        db,
                        new ResolveComplianceChangeReviewCommand(
                            target,
                            review.Id,
                            review.ConcurrencyToken,
                            "Remediation reviewed.")));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "change-review.resolve.poam-open",
            exception.Code);
    }

    [Fact]
    public async Task
        Support_case_can_be_backfilled_after_approval_without_changing_decision()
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
                    P.ChangeReviews.Approve,
                    P.ChangeReviews.ManageSupportCase));

        var approved =
            await service.ApproveAsync(
                db,
                new ApproveComplianceChangeReviewCommand(
                    target,
                    review.Id,
                    review.ConcurrencyToken,
                    "Approved."));

        Assert.NotNull(
            approved.ResolvedAtUtc);

        var originalResolvedAt =
            approved.ResolvedAtUtc;

        var updated =
            await service.ManageSupportCaseAsync(
                db,
                new
                    ManageComplianceChangeReviewSupportCaseCommand(
                        target,
                        review.Id,
                        approved.ConcurrencyToken,
                        "INC0099999",
                        "https://support.example.test/INC0099999"));

        Assert.Equal(
            ComplianceOperationsChangeReviewStatuses
                .Approved,
            updated.Status);

        Assert.Equal(
            originalResolvedAt,
            updated.ResolvedAtUtc);

        Assert.Equal(
            "INC0099999",
            updated.SupportCaseReference);

        Assert.Contains(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .ToArrayAsync(),
            item =>
                item.EventType ==
                ComplianceOperationsChangeReviewEventTypes
                    .SupportCaseAssociated);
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
            Guid targetOrganizationId)
    {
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
                    "users.new",

                CategoryKey =
                    ComplianceOperationsChangeCategories.Users,

                SubjectObjectKind =
                    "User",

                SubjectObjectId =
                    Guid.NewGuid(),

                Title =
                    "Hardening test",

                SourceKey =
                    "Entra",

                SourceAuthorityKey =
                    "hardening-test",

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

    private static
        (
            AssessmentPoamPlan Plan,
            AssessmentPoamItem Item
        )
        AddPoam(
            TenantDbContext db,
            bool itemArchived,
            bool planArchived,
            string itemStatus)
    {
        var userId =
            Guid.NewGuid();

        var plan =
            new AssessmentPoamPlan
            {
                AssessmentId =
                    Guid.NewGuid(),

                PlanKey =
                    "POAM-" +
                    Guid.NewGuid()
                        .ToString("N"),

                PurposeKey =
                    PoamPurposeKeys.Remediation,

                Title =
                    "Change Review remediation",

                Status =
                    PoamPlanStates.Draft,

                IsArchived =
                    planArchived,

                CreatedByUserId =
                    userId,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var item =
            new AssessmentPoamItem
            {
                PlanId =
                    plan.Id,

                Title =
                    "Remediate source change",

                Deficiency =
                    "Unexpected source change.",

                RemediationPlan =
                    "Review and remediate.",

                Status =
                    itemStatus,

                IsArchived =
                    itemArchived,

                CreatedByUserId =
                    userId,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<AssessmentPoamPlan>()
            .Add(
                plan);

        db.Set<AssessmentPoamItem>()
            .Add(
                item);

        return (
            plan,
            item
        );
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "change-review-hardening-" +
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