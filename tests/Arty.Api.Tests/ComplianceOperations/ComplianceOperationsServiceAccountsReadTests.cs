using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsServiceAccountsReadTests
{
    [Fact]
    public async Task List_requires_service_accounts_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountsSoftwareReadException>(
                () =>
                    new ComplianceOperationsServiceAccountsReadService()
                        .ListAsync(
                            db,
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
    public async Task List_is_target_isolated()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        AddServiceAccount(
            db,
            target,
            "svc-api",
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed);

        AddServiceAccount(
            db,
            Guid.NewGuid(),
            "foreign-svc",
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed);

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsServiceAccountsReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new());

        Assert.Equal(
            1,
            result.Summary.TotalProfiles);

        Assert.Single(
            result.Items);
    }

    [Fact]
    public async Task Legacy_candidate_filter_normalizes_to_likely()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        AddServiceAccount(
            db,
            target,
            "svc-api",
            ComplianceOperationsServiceAccountDetectionStatuses
                .LegacyCandidate);

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsServiceAccountsReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new(
                        DetectionStatuses:
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .Likely));

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            item.DetectionStatus);
    }

    [Fact]
    public async Task Privileged_filter_requires_privileged_access_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountsSoftwareReadException>(
                () =>
                    new ComplianceOperationsServiceAccountsReadService()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            ViewPermissions(),
                            new(
                                PrivilegedOnly:
                                    true)));

        Assert.Equal(
            "compliance.service_accounts.privileged_filter_denied",
            exception.Code);
    }

    [Fact]
    public async Task Owner_identity_requires_users_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var owner =
            User(
                target,
                "Owner");

        db.Add(
            owner);

        var seeded =
            AddServiceAccount(
                db,
                target,
                "svc-api",
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed);

        seeded.Profile.BusinessOwnerUserId =
            owner.Id;

        await db.SaveChangesAsync();

        var hidden =
            await new
                ComplianceOperationsServiceAccountDetailReadService()
                .GetAsync(
                    db,
                    target,
                    seeded.Profile.Id,
                    ViewPermissions());

        Assert.False(
            hidden.BusinessOwner.Visible);

        Assert.Null(
            hidden.BusinessOwner.UserId);

        var visible =
            await new
                ComplianceOperationsServiceAccountDetailReadService()
                .GetAsync(
                    db,
                    target,
                    seeded.Profile.Id,
                    ViewPermissions()
                        .Append(
                            P.Users.View)
                        .ToArray());

        Assert.True(
            visible.BusinessOwner.Visible);

        Assert.Equal(
            owner.Id,
            visible.BusinessOwner.UserId);

        Assert.Equal(
            "Owner",
            visible.BusinessOwner.DisplayName);
    }

    [Fact]
    public async Task Scheduled_review_uses_canonical_user_identity()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            AddServiceAccount(
                db,
                target,
                "svc-api",
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed);

        var review =
            new ComplianceScheduledReview
            {
                TargetOrganizationId =
                    target,
                FriendlyNumber =
                    "SR-0001",
                Title =
                    "Service Account Review",
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.ServiceAccounts,
                ResponsibilityArea =
                    ComplianceOperationsChangeCategories.ServiceAccounts
            };

        db.Add(
            review);

        db.Add(
            new ComplianceScheduledReviewItem
            {
                TargetOrganizationId =
                    target,
                ScheduledReviewId =
                    review.Id,
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.ServiceAccounts,
                SubjectKind =
                    ComplianceScheduledReviewSubjectKinds.ServiceAccount,
                SubjectObjectId =
                    seeded.User.Id,
                SourceVersion =
                    seeded.User.Version,
                SourceConcurrencyToken =
                    seeded.Profile.ConcurrencyToken,
                SnapshotSchemaVersion =
                    1,
                SnapshotJson =
                    "{}",
                SnapshotFingerprint =
                    "snapshot",
                Disposition =
                    "Pending"
            });

        await db.SaveChangesAsync();

        var result =
            await new
                ComplianceOperationsServiceAccountDetailReadService()
                .GetAsync(
                    db,
                    target,
                    seeded.Profile.Id,
                    ViewPermissions()
                        .Append(
                            P.ScheduledReviews.View)
                        .ToArray());

        Assert.NotNull(
            result.Reviews);

        Assert.Single(
            result.Reviews!);
    }

    [Fact]
    public async Task Source_details_require_service_account_source_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            AddServiceAccount(
                db,
                target,
                "svc-api",
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed);

        await db.SaveChangesAsync();

        var hidden =
            await new
                ComplianceOperationsServiceAccountDetailReadService()
                .GetAsync(
                    db,
                    target,
                    seeded.Profile.Id,
                    ViewPermissions());

        Assert.Null(
            hidden.SourceDetails);

        var visible =
            await new
                ComplianceOperationsServiceAccountDetailReadService()
                .GetAsync(
                    db,
                    target,
                    seeded.Profile.Id,
                    ViewPermissions()
                        .Append(
                            P.ServiceAccounts.ViewSourceDetails)
                        .ToArray());

        Assert.NotNull(
            visible.SourceDetails);
    }

    [Fact]
    public async Task Detail_projects_observed_and_not_observed_detection_signals()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var seeded =
            AddServiceAccount(
                db,
                target,
                "svc-signal-state",
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Likely);

        await db.SaveChangesAsync();

        var detail =
            await new
                ComplianceOperationsServiceAccountDetailReadService()
                .GetAsync(
                    db,
                    target,
                    seeded.Profile.Id,
                    ViewPermissions());

        Assert.Equal(
            ComplianceOperationsSettingsDefaults
                .ServiceAccountSignalKeys
                .Count,
            detail.DetectionSignals.Count);

        var observed =
            Assert.Single(
                detail.DetectionSignals,
                value =>
                    value.SignalKey ==
                    "source-type");

        Assert.True(
            observed.Enabled);

        Assert.True(
            observed.Observed);

        Assert.Equal(
            "Observed",
            observed.State);

        var notObserved =
            Assert.Single(
                detail.DetectionSignals,
                value =>
                    value.SignalKey ==
                    "name-pattern");

        Assert.True(
            notObserved.Enabled);

        Assert.False(
            notObserved.Observed);

        Assert.Equal(
            "Not Observed",
            notObserved.State);
    }
    private static SeededServiceAccount AddServiceAccount(
        TenantDbContext db,
        Guid target,
        string name,
        string status)
    {
        var user =
            User(
                target,
                name);

        var profile =
            new ComplianceServiceAccountProfile
            {
                TargetOrganizationId =
                    target,
                ComplianceUserId =
                    user.Id,
                DetectionStatus =
                    status,
                IsActive =
                    true,
                CandidateSignalsJson =
                    "[\"source-type\"]",
                ExpectedSystemsJson =
                    "[]"
            };

        db.AddRange(
            user,
            profile);

        return new(
            user,
            profile);
    }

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

    private static string[] ViewPermissions() =>
    [
        P.Workspace.View,
        P.ServiceAccounts.View
    ];

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240heb-service-accounts-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private sealed record SeededServiceAccount(
        ComplianceUser User,
        ComplianceServiceAccountProfile Profile);
}