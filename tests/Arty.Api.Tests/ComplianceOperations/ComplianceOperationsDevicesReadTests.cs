using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsDevicesReadTests
{
    [Fact]
    public async Task List_requires_device_view_permission()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsDevicesReadException>(
                () =>
                    Service()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            new[]
                            {
                                P.Workspace.View
                            },
                            new(),
                            Now));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task List_projects_target_isolation_and_canonical_gaps()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var otherTarget =
            Guid.NewGuid();

        db.Add(
            Device(
                target,
                "Device A",
                classification:
                    "CUI"));

        db.Add(
            Device(
                otherTarget,
                "Foreign Device"));

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new(),
                    Now);

        Assert.Equal(
            1,
            result.Summary.TotalDevices);

        Assert.Equal(
            1,
            result.Summary.CuiDevices);

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            "Device A",
            item.DisplayName);

        Assert.False(
            item.DeviceTypeAvailable);

        Assert.False(
            item.PrimaryUserAssociationAvailable);

        Assert.Equal(
            "CanonicalDeviceTypeUnavailable",
            item.DeviceTypeUnavailableReason);

        Assert.Equal(
            "CanonicalUserDeviceAssociationUnavailable",
            item.PrimaryUserUnavailableReason);

        Assert.Equal(
            ComplianceOperationsDeviceReadCoverageStatuses.Missing,
            item.IntuneCoverage);

        Assert.Equal(
            ComplianceOperationsDeviceReadCoverageStatuses.Missing,
            item.DefenderCoverage);

        Assert.Equal(
            ComplianceOperationsDeviceReadCoverageStatuses.NotExpected,
            item.EntraCoverage);

        Assert.Equal(
            ComplianceOperationsDeviceReadCoverageStatuses.NotExpected,
            item.AzureCoverage);
    }

    [Fact]
    public async Task Current_source_observation_projects_found_coverage()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target,
                "Device A");

        db.Add(
            device);

        var binding =
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    target,
                SourceKey =
                    ComplianceOperationsSourceKeys.Intune,
                SourceAuthorityKey =
                    "tenant",
                ObjectKind =
                    ComplianceOperationsSourceObjectKinds.Device,
                SourceObjectId =
                    "intune-device",
                CanonicalObjectId =
                    device.Id,
                BindingState =
                    ComplianceOperationsSourceBindingStates.Bound
            };

        db.Add(
            binding);

        db.Add(
            new ComplianceSourceObservation
            {
                TargetOrganizationId =
                    target,
                SourceBindingId =
                    binding.Id,
                SourceKey =
                    ComplianceOperationsSourceKeys.Intune,
                SourceAuthorityKey =
                    "tenant",
                ObjectKind =
                    ComplianceOperationsSourceObjectKinds.Device,
                SourceObjectId =
                    "intune-device",
                IdempotencyKey =
                    "obs-1",
                ContentFingerprint =
                    "fingerprint-1",
                ObservedAtUtc =
                    Now.AddMinutes(-5),
                IngestedAtUtc =
                    Now.AddMinutes(-4),
                IsDeleted =
                    false
            });

        await db.SaveChangesAsync();

        var result =
            await Service()
                .ListAsync(
                    db,
                    target,
                    ViewPermissions(),
                    new(),
                    Now);

        var item =
            Assert.Single(
                result.Items);

        Assert.Equal(
            ComplianceOperationsDeviceReadCoverageStatuses.Found,
            item.IntuneCoverage);

        Assert.Equal(
            0,
            result.Summary.MissingIntuneDevices);

        Assert.Equal(
            1,
            result.Summary.MissingDefenderDevices);
    }

    [Fact]
    public async Task Inactive_filter_fails_closed_without_configured_threshold()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        db.Add(
            Device(
                target,
                "Device A"));

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsDevicesReadException>(
                () =>
                    Service()
                        .ListAsync(
                            db,
                            target,
                            ViewPermissions(),
                            new(
                                InactiveOnly:
                                    true),
                            Now));

        Assert.Equal(
            409,
            exception.StatusCode);

        Assert.Equal(
            "compliance.devices.inactivity_not_configured",
            exception.Code);
    }

    [Fact]
    public async Task Pending_review_filter_requires_subject_visibility()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsDevicesReadException>(
                () =>
                    Service()
                        .ListAsync(
                            db,
                            Guid.NewGuid(),
                            ViewPermissions(),
                            new(
                                PendingReviewOnly:
                                    true),
                            Now));

        Assert.Equal(
            403,
            exception.StatusCode);

        Assert.Equal(
            "compliance.devices.pending_review_filter_denied",
            exception.Code);
    }

    private static ComplianceDevice Device(
        Guid target,
        string name,
        string classification = "Unclassified") =>
        new()
        {
            TargetOrganizationId =
                target,
            DisplayName =
                name,
            ClassificationKey =
                classification,
            OperatingSystem =
                "Windows",
            OperatingSystemVersion =
                "11",
            FirmwareVersion =
                "1.0",
            ComplianceState =
                "Compliant",
            EncryptionState =
                "Encrypted",
            LastObservedAtUtc =
                Now.AddHours(-1),
            FirstObservedAtUtc =
                Now.AddDays(-10),
            AggregateFingerprint =
                Guid.NewGuid()
                    .ToString("N")
        };

    private static string[] ViewPermissions() =>
    [
        P.Workspace.View,
        P.Devices.View
    ];

    private static ComplianceOperationsDevicesReadService
        Service() =>
        new();

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hcb-devices-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(
            options);
    }

    private static DateTime Now { get; } =
        new(
            2026,
            9,
            18,
            18,
            0,
            0,
            DateTimeKind.Utc);
}