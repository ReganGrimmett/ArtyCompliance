using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsScheduledReviewsReadTests
{
    [Fact]
    public async Task List_requires_scheduled_review_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsReviewsReadException>(
                () =>
                    new ComplianceOperationsScheduledReviewsReadService()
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
    public async Task List_filters_scopes_by_underlying_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.AddRange(
            Review(
                target,
                ComplianceScheduledReviewScopeKeys.Devices,
                "Device certification"),
            Review(
                target,
                ComplianceScheduledReviewScopeKeys.Users,
                "User certification"));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsScheduledReviewsReadService()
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
            ComplianceScheduledReviewScopeKeys.Devices,
            item.ScopeKey);
    }

    [Fact]
    public async Task Requested_unauthorized_scope_fails_closed()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsReviewsReadException>(
                () =>
                    new ComplianceOperationsScheduledReviewsReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            DevicePermissions(),
                            new(
                                ScopeKeys:
                                    ComplianceScheduledReviewScopeKeys.Users)));

        Assert.Equal(
            "compliance.scheduled_reviews.scope_denied",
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
                ComplianceScheduledReviewScopeKeys.Devices,
                "Device certification");

        review.AssignedReviewerUserId =
            reviewer.Id;

        db.Add(
            review);

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsScheduledReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.False(
            hidden.Overview.AssignedReviewer.Visible);

        var visible =
            await new ComplianceOperationsScheduledReviewDetailReadService()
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
    public async Task Detail_returns_exact_immutable_item_snapshot()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            Review(
                target,
                ComplianceScheduledReviewScopeKeys.Devices,
                "Device certification");

        db.Add(
            review);

        var snapshot =
            "{\"capturedAtUtc\":\"2026-09-19T12:00:00Z\",\"device\":{\"displayName\":\"FROZEN-DEVICE\"}}";

        db.Add(
            Item(
                target,
                review.Id,
                snapshot));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsScheduledReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            snapshot,
            item.SnapshotJson);

        Assert.Equal(
            "snapshot-fingerprint",
            item.SnapshotFingerprint);
    }

    [Fact]
    public async Task Item_linked_work_requires_domain_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var review =
            Review(
                target,
                ComplianceScheduledReviewScopeKeys.Devices,
                "Device certification");

        db.Add(
            review);

        var item =
            Item(
                target,
                review.Id,
                "{}");

        item.Disposition =
            ComplianceOperationsScheduledReviewItemDispositions.Exception;

        item.DispositionReason =
            "Remediation required.";

        item.LinkedWorkKind =
            ComplianceOperationsLinkedWorkKinds.Task;

        item.LinkedWorkId =
            Guid.NewGuid();

        db.Add(
            item);

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsScheduledReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.Null(
            Assert.Single(
                hidden.Items)
                .LinkedWork);

        var visible =
            await new ComplianceOperationsScheduledReviewDetailReadService()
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
            Assert.Single(
                visible.Items)
                .LinkedWork);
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
                ComplianceScheduledReviewScopeKeys.Devices,
                "Device certification");

        db.Add(
            review);

        await db.SaveChangesAsync();

        _ =
            await new ComplianceOperationsScheduledReviewDetailReadService()
                .GetAsync(
                    db,
                    target,
                    Guid.NewGuid(),
                    review.Id,
                    DevicePermissions());

        Assert.Empty(
            await db
                .Set<ComplianceScheduledReviewEvent>()
                .ToArrayAsync());
    }

    private static ComplianceScheduledReview Review(
        Guid target,
        string scope,
        string title) =>
        new()
        {
            TargetOrganizationId =
                target,
            FriendlyNumber =
                "SR-" +
                Guid.NewGuid()
                    .ToString("N")[..8],
            ReviewScheduleId =
                Guid.NewGuid(),
            ScheduleVersionId =
                Guid.NewGuid(),
            OccurrenceKey =
                Guid.NewGuid()
                    .ToString("N"),
            Title =
                title,
            ScopeKey =
                scope,
            ResponsibilityArea =
                scope,
            Status =
                ComplianceOperationsScheduledReviewStatuses.Pending,
            ScheduledForUtc =
                DateTime.UtcNow,
            DueAtUtc =
                DateTime.UtcNow.AddDays(7),
            ReminderOffsetsDaysJson =
                "[7,3,1]",
            GeneratedAtUtc =
                DateTime.UtcNow
        };

    private static ComplianceScheduledReviewItem Item(
        Guid target,
        Guid reviewId,
        string snapshot) =>
        new()
        {
            TargetOrganizationId =
                target,
            ScheduledReviewId =
                reviewId,
            ScopeKey =
                ComplianceScheduledReviewScopeKeys.Devices,
            SubjectKind =
                ComplianceScheduledReviewSubjectKinds.Device,
            SubjectObjectId =
                Guid.NewGuid(),
            SourceVersion =
                1,
            SourceConcurrencyToken =
                Guid.NewGuid(),
            SnapshotSchemaVersion =
                1,
            SnapshotFingerprint =
                "snapshot-fingerprint",
            SnapshotJson =
                snapshot,
            Disposition =
                ComplianceOperationsScheduledReviewItemDispositions.Pending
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
        P.ScheduledReviews.View,
        P.Devices.View
    ];

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hfb-scheduled-reviews-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}