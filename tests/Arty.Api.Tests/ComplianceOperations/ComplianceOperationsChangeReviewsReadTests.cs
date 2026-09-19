using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsChangeReviewsReadTests
{
    [Fact]
    public async Task List_requires_change_review_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsReviewsReadException>(
                () =>
                    new ComplianceOperationsChangeReviewsReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            new[]
                            {
                                P.Workspace.View
                            },
                            new()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task List_filters_subjects_by_underlying_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.AddRange(
            Review(
                target,
                ComplianceOperationsChangeCategories.Devices,
                "Device review"),
            Review(
                target,
                ComplianceOperationsChangeCategories.Users,
                "User review"));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsChangeReviewsReadService()
                .ListAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    DevicePermissions(),
                    new());

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            ComplianceOperationsChangeCategories.Devices,
            item.CategoryKey);
    }

    [Fact]
    public async Task Requested_unauthorized_category_fails_closed()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsReviewsReadException>(
                () =>
                    new ComplianceOperationsChangeReviewsReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            DevicePermissions(),
                            new(
                                Categories:
                                    ComplianceOperationsChangeCategories.Users)));

        Assert.Equal(
            "compliance.change_reviews.category_denied",
            exception.Code);
    }

    [Fact]
    public async Task Assigned_reviewer_identity_requires_users_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var reviewer =
            User(
                target,
                "Reviewer");

        db.Add(
            reviewer);

        var review =
            Review(
                target,
                ComplianceOperationsChangeCategories.Devices,
                "Device review");

        review.AssignedReviewerUserId =
            reviewer.Id;

        db.Add(
            review);

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.False(
            hidden.Overview.AssignedReviewer.Visible);

        Assert.Null(
            hidden.Overview.AssignedReviewer.UserId);

        var visible =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions()
                        .Append(
                            P.Users.View)
                        .ToArray());

        Assert.True(
            visible.Overview.AssignedReviewer.Visible);

        Assert.Equal(
            reviewer.Id,
            visible.Overview.AssignedReviewer.UserId);
    }

    [Fact]
    public async Task Source_evidence_requires_source_evidence_and_subject_source_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            Review(
                target,
                ComplianceOperationsChangeCategories.Devices,
                "Device review");

        review.BeforeSnapshotJson =
            "{\"state\":\"before\"}";

        review.AfterSnapshotJson =
            "{\"state\":\"after\"}";

        db.Add(
            review);

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.Null(
            hidden.SourceEvidence);

        var visible =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions()
                        .Append(
                            P.ChangeReviews.ViewSourceEvidence)
                        .Append(
                            P.Devices.ViewSourceDetails)
                        .ToArray());

        Assert.NotNull(
            visible.SourceEvidence);

        Assert.Equal(
            "{\"state\":\"before\"}",
            visible.SourceEvidence!.BeforeSnapshotJson);
    }

    [Fact]
    public async Task Linked_work_requires_domain_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            Review(
                target,
                ComplianceOperationsChangeCategories.Devices,
                "Device review");

        review.LinkedWorkKind =
            ComplianceOperationsLinkedWorkKinds.Task;

        review.LinkedWorkId =
            Guid.NewGuid();

        db.Add(
            review);

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.Null(
            hidden.Overview.LinkedWork);

        var visible =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions()
                        .Append(
                            Arty.Application.Security.ArtyPermissions
                                .Work.View)
                        .ToArray());

        Assert.NotNull(
            visible.Overview.LinkedWork);
    }

    [Fact]
    public async Task Detail_read_is_pure_and_does_not_record_view_event()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            Review(
                target,
                ComplianceOperationsChangeCategories.Devices,
                "Device review");

        db.Add(
            review);

        await db.SaveChangesAsync();

        _ =
            await new ComplianceOperationsChangeReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.Empty(
            await db
                .Set<ComplianceChangeReviewEvent>()
                .ToArrayAsync());
    }

    private static ComplianceChangeReview Review(
        Guid target,
        string category,
        string title) =>
        new()
        {
            TargetOrganizationId =
                target,
            FriendlyNumber =
                "CR-" +
                Guid.NewGuid()
                    .ToString("N")[..8],
            NormalizedChangeId =
                Guid.NewGuid(),
            ChangeType =
                "device.changed",
            CategoryKey =
                category,
            SubjectObjectKind =
                ComplianceOperationsSourceObjectKinds.Device,
            SubjectObjectId =
                Guid.NewGuid(),
            Title =
                title,
            SourceKey =
                ComplianceOperationsSourceKeys.Intune,
            SourceAuthorityKey =
                "tenant",
            Status =
                ComplianceOperationsChangeReviewStatuses.Pending,
            DetectedAtUtc =
                DateTime.UtcNow.AddHours(-1),
            DueAtUtc =
                DateTime.UtcNow.AddDays(1)
        };

    private static ComplianceUser User(
        Guid target,
        string name) =>
        new()
        {
            TargetOrganizationId =
                target,
            DisplayName =
                name,
            UserPrincipalName =
                $"{name}@contoso.test",
            Status =
                "Enabled",
            AggregateFingerprint =
                Guid.NewGuid()
                    .ToString("N")
        };

    private static string[] DevicePermissions() =>
    [
        P.Workspace.View,
        P.ChangeReviews.View,
        P.Devices.View
    ];

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hfb-change-reviews-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}