using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSoftwareReadTests
{
    [Fact]
    public async Task List_requires_software_view()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsServiceAccountsSoftwareReadException>(
                () =>
                    new ComplianceOperationsSoftwareReadService()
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

        AddProduct(
            db,
            target,
            "Microsoft Edge");

        AddProduct(
            db,
            Guid.NewGuid(),
            "Foreign Product");

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsSoftwareReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new());

        Assert.Equal(
            1,
            result.Summary.TotalProducts);

        Assert.Single(
            result.Items);
    }

    [Fact]
    public async Task List_counts_versions_installations_and_devices()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            AddProduct(
                db,
                target,
                "Microsoft Edge");

        var version =
            AddVersion(
                db,
                target,
                product.Id,
                "1.0");

        var device =
            AddDevice(
                db,
                target,
                "DEVICE-01");

        db.Add(
            Installation(
                target,
                product.Id,
                version.Id,
                device.Id));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsSoftwareReadService()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new());

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            1,
            item.VersionCount);

        Assert.Equal(
            1,
            item.InstallationCount);

        Assert.Equal(
            1,
            item.DeviceCount);
    }

    [Fact]
    public async Task Device_identity_requires_devices_view()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            AddProduct(
                db,
                target,
                "Microsoft Edge");

        var device =
            AddDevice(
                db,
                target,
                "DEVICE-01");

        db.Add(
            Installation(
                target,
                product.Id,
                null,
                device.Id));

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsSoftwareDetailReadService()
                .GetAsync(
                    db,
                    target,
                    product.Id,
                    ViewPermissions());

        var hiddenInstallation =
            Assert.Single(
                hidden.Installations);

        Assert.False(
            hiddenInstallation.DeviceDetailsVisible);

        Assert.Null(
            hiddenInstallation.DeviceId);

        var visible =
            await new ComplianceOperationsSoftwareDetailReadService()
                .GetAsync(
                    db,
                    target,
                    product.Id,
                    ViewPermissions()
                        .Append(
                            P.Devices.View)
                        .ToArray());

        var visibleInstallation =
            Assert.Single(
                visible.Installations);

        Assert.Equal(
            device.Id,
            visibleInstallation.DeviceId);

        Assert.Equal(
            "DEVICE-01",
            visibleInstallation.DeviceDisplayName);
    }

    [Fact]
    public async Task Product_change_lineage_includes_version_subject()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            AddProduct(
                db,
                target,
                "Microsoft Edge");

        var version =
            AddVersion(
                db,
                target,
                product.Id,
                "1.0");

        db.Add(
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    target,
                FriendlyNumber =
                    "CR-0001",
                NormalizedChangeId =
                    Guid.NewGuid(),
                ChangeType =
                    "software.version-detected",
                CategoryKey =
                    ComplianceOperationsChangeCategories.Software,
                SubjectObjectKind =
                    ComplianceOperationsSourceObjectKinds.SoftwareVersion,
                SubjectObjectId =
                    version.Id,
                Title =
                    "Software version detected",
                SourceKey =
                    ComplianceOperationsSourceKeys.Intune,
                SourceAuthorityKey =
                    "tenant",
                Status =
                    ComplianceOperationsChangeReviewStatuses.Pending
            });

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsSoftwareDetailReadService()
                .GetAsync(
                    db,
                    target,
                    product.Id,
                    ViewPermissions()
                        .Append(
                            P.ChangeReviews.View)
                        .ToArray());

        Assert.NotNull(
            result.Changes);

        var change =
            Assert.Single(
                result.Changes!);

        Assert.Equal(
            version.Id,
            change.SubjectObjectId);
    }

    [Fact]
    public async Task Scheduled_reviews_include_product_and_version_subjects()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            AddProduct(
                db,
                target,
                "Microsoft Edge");

        var version =
            AddVersion(
                db,
                target,
                product.Id,
                "1.0");

        var review =
            new ComplianceScheduledReview
            {
                TargetOrganizationId =
                    target,
                FriendlyNumber =
                    "SR-0001",
                Title =
                    "Software Review",
                ScopeKey =
                    ComplianceScheduledReviewScopeKeys.Software,
                ResponsibilityArea =
                    ComplianceOperationsChangeCategories.Software
            };

        db.Add(
            review);

        db.AddRange(
            ReviewItem(
                target,
                review.Id,
                ComplianceScheduledReviewSubjectKinds.SoftwareProduct,
                product.Id,
                product.Version,
                product.ConcurrencyToken),
            ReviewItem(
                target,
                review.Id,
                ComplianceScheduledReviewSubjectKinds.SoftwareVersion,
                version.Id,
                version.Version,
                version.ConcurrencyToken));

        await db.SaveChangesAsync();

        var result =
            await new ComplianceOperationsSoftwareDetailReadService()
                .GetAsync(
                    db,
                    target,
                    product.Id,
                    ViewPermissions()
                        .Append(
                            P.ScheduledReviews.View)
                        .ToArray());

        Assert.NotNull(
            result.Reviews);

        Assert.Equal(
            2,
            result.Reviews!.Count);
    }

    [Fact]
    public async Task Source_details_require_software_source_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var product =
            AddProduct(
                db,
                target,
                "Microsoft Edge");

        await db.SaveChangesAsync();

        var hidden =
            await new ComplianceOperationsSoftwareDetailReadService()
                .GetAsync(
                    db,
                    target,
                    product.Id,
                    ViewPermissions());

        Assert.Null(
            hidden.SourceDetails);

        var visible =
            await new ComplianceOperationsSoftwareDetailReadService()
                .GetAsync(
                    db,
                    target,
                    product.Id,
                    ViewPermissions()
                        .Append(
                            P.Software.ViewSourceDetails)
                        .ToArray());

        Assert.NotNull(
            visible.SourceDetails);
    }

    private static ComplianceSoftwareProduct AddProduct(
        TenantDbContext db,
        Guid target,
        string displayName)
    {
        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    target,
                NormalizedKey =
                    displayName.ToLowerInvariant(),
                DisplayName =
                    displayName,
                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,
                AggregateFingerprint =
                    Guid.NewGuid()
                        .ToString("N")
            };

        db.Add(
            product);

        return product;
    }

    private static ComplianceSoftwareVersion AddVersion(
        TenantDbContext db,
        Guid target,
        Guid productId,
        string displayVersion)
    {
        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    target,
                ComplianceSoftwareProductId =
                    productId,
                NormalizedVersion =
                    displayVersion,
                DisplayVersion =
                    displayVersion,
                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,
                AggregateFingerprint =
                    Guid.NewGuid()
                        .ToString("N")
            };

        db.Add(
            version);

        return version;
    }

    private static ComplianceDevice AddDevice(
        TenantDbContext db,
        Guid target,
        string name)
    {
        var device =
            new ComplianceDevice
            {
                TargetOrganizationId =
                    target,
                DisplayName =
                    name,
                ClassificationKey =
                    ComplianceDeviceClassificationKeys.Unclassified,
                AggregateFingerprint =
                    Guid.NewGuid()
                        .ToString("N")
            };

        db.Add(
            device);

        return device;
    }

    private static ComplianceSoftwareInstallation Installation(
        Guid target,
        Guid productId,
        Guid? versionId,
        Guid deviceId) =>
        new()
        {
            TargetOrganizationId =
                target,
            ComplianceDeviceId =
                deviceId,
            ComplianceSoftwareProductId =
                productId,
            ComplianceSoftwareVersionId =
                versionId,
            SourceKey =
                ComplianceOperationsSourceKeys.Intune,
            SourceAuthorityKey =
                "tenant",
            SourceInstallationKey =
                Guid.NewGuid()
                    .ToString("N"),
            IsCurrent =
                true,
            ContentFingerprint =
                Guid.NewGuid()
                    .ToString("N")
        };

    private static ComplianceScheduledReviewItem ReviewItem(
        Guid target,
        Guid reviewId,
        string subjectKind,
        Guid subjectId,
        int version,
        Guid concurrencyToken) =>
        new()
        {
            TargetOrganizationId =
                target,
            ScheduledReviewId =
                reviewId,
            ScopeKey =
                ComplianceScheduledReviewScopeKeys.Software,
            SubjectKind =
                subjectKind,
            SubjectObjectId =
                subjectId,
            SourceVersion =
                version,
            SourceConcurrencyToken =
                concurrencyToken,
            SnapshotSchemaVersion =
                1,
            SnapshotJson =
                "{}",
            SnapshotFingerprint =
                Guid.NewGuid()
                    .ToString("N"),
            Disposition =
                "Pending"
        };

    private static string[] ViewPermissions() =>
    [
        P.Workspace.View,
        P.Software.View
    ];

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240heb-software-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }
}