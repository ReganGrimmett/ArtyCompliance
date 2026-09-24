using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsDeviceDetailReadTests
{
    [Fact]
    public async Task Detail_requires_device_view_permission()
    {
        await using var db =
            CreateDb();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsDevicesReadException>(
                () =>
                    Service()
                        .GetAsync(
                            db,
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            new[]
                            {
                                P.Workspace.View
                            }));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task Detail_surfaces_canonical_type_and_primary_user_gaps()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        db.Add(
            device);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .GetAsync(
                    db,
                    target,
                    device.Id,
                    ViewPermissions());

        Assert.False(
            result.Overview.DeviceTypeAvailable);

        Assert.Equal(
            "CanonicalDeviceTypeUnavailable",
            result.Overview.DeviceTypeUnavailableReason);

        Assert.False(
            result.PrimaryUser.AssociationAvailable);

        Assert.Equal(
            "CanonicalUserDeviceAssociationUnavailable",
            result.PrimaryUser.UnavailableReason);

        Assert.Null(
            result.SourceDetails);

        Assert.Null(
            result.Software);
    }

    [Fact]
    public async Task Source_details_require_restricted_device_source_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        db.Add(
            device);

        await db.SaveChangesAsync();

        var result =
            await Service()
                .GetAsync(
                    db,
                    target,
                    device.Id,
                    ViewPermissions());

        Assert.Null(
            result.SourceDetails);
    }

    [Fact]
    public async Task Source_details_project_latest_source_observation_and_identifier()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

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
                    "managed-device-1",
                CanonicalObjectId =
                    device.Id,
                BindingState =
                    ComplianceOperationsSourceBindingStates.Bound,
                MatchMethod =
                    "NewCanonical",
                MatchConfidence =
                    100
            };

        db.Add(
            binding);

        db.Add(
            new ComplianceDeviceIdentifier
            {
                TargetOrganizationId =
                    target,
                ComplianceDeviceId =
                    device.Id,
                IdentifierKind =
                    ComplianceOperationsDeviceIdentifierKinds
                        .IntuneManagedDeviceId,
                NormalizedValue =
                    Guid.NewGuid()
                        .ToString("D"),
                SourceKey =
                    ComplianceOperationsSourceKeys.Intune,
                SourceAuthorityKey =
                    "tenant",
                SourceObjectId =
                    "managed-device-1",
                StrengthRank =
                    100,
                IsCurrent =
                    true
            });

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
                    "managed-device-1",
                IdempotencyKey =
                    "intune-observation-1",
                ContentFingerprint =
                    "fingerprint",
                NormalizedPayloadJson =
                    """{"displayName":"DEVICE01"}""",
                TechnicalMetadataJson =
                    """{"collector":"Intune"}""",
                ObservedAtUtc =
                    Now.AddMinutes(-2),
                IngestedAtUtc =
                    Now.AddMinutes(-1)
            });

        await db.SaveChangesAsync();

        var permissions =
            ViewPermissions()
                .Append(
                    P.Devices.ViewSourceDetails)
                .Append(
                    P.Sources.ViewHealth)
                .Append(
                    P.Sources.ViewTechnical)
                .ToArray();

        var result =
            await Service()
                .GetAsync(
                    db,
                    target,
                    device.Id,
                    permissions);

        Assert.NotNull(
            result.SourceDetails);

        var source =
            Assert.Single(
                result.SourceDetails!);

        Assert.Equal(
            ComplianceOperationsSourceKeys.Intune,
            source.SourceKey);

        Assert.Equal(
            """{"displayName":"DEVICE01"}""",
            source.NormalizedPayloadJson);

        Assert.Equal(
            """{"collector":"Intune"}""",
            source.TechnicalMetadataJson);

        Assert.Single(
            source.Identifiers);

        Assert.Contains(
            result.SourceCoverage.Sources,
            value =>
                value.SourceKey ==
                    ComplianceOperationsSourceKeys.Intune &&
                value.Status ==
                    ComplianceOperationsDeviceReadCoverageStatuses.Found);
    }

    [Fact]
    public async Task Software_section_requires_software_view_permission()
    {
        await using var db =
            CreateDb();

        var target =
            Guid.NewGuid();

        var device =
            Device(
                target);

        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    target,
                NormalizedKey =
                    "contoso|agent",
                DisplayName =
                    "Contoso Agent",
                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                AggregateFingerprint =
                    "product"
            };

        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    target,
                ComplianceSoftwareProductId =
                    product.Id,
                NormalizedVersion =
                    "1.0",
                DisplayVersion =
                    "1.0",
                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,
                AggregateFingerprint =
                    "version"
            };

        db.AddRange(
            device,
            product,
            version);

        db.Add(
            new ComplianceSoftwareInstallation
            {
                TargetOrganizationId =
                    target,
                ComplianceDeviceId =
                    device.Id,
                ComplianceSoftwareProductId =
                    product.Id,
                ComplianceSoftwareVersionId =
                    version.Id,
                SourceKey =
                    ComplianceOperationsSourceKeys.Intune,
                SourceAuthorityKey =
                    "tenant",
                SourceInstallationKey =
                    "install-1",
                ContentFingerprint =
                    "install",
                IsCurrent =
                    true
            });

        await db.SaveChangesAsync();

        var withoutSoftware =
            await Service()
                .GetAsync(
                    db,
                    target,
                    device.Id,
                    ViewPermissions());

        Assert.Null(
            withoutSoftware.Software);

        var withSoftware =
            await Service()
                .GetAsync(
                    db,
                    target,
                    device.Id,
                    ViewPermissions()
                        .Append(
                            P.Software.View)
                        .ToArray());

        Assert.NotNull(
            withSoftware.Software);

        var software =
            Assert.Single(
                withSoftware.Software!);

        Assert.Equal(
            "Contoso Agent",
            software.DisplayName);

        Assert.Equal(
            "1.0",
            software.DisplayVersion);
    }

    private static ComplianceDevice Device(
        Guid target) =>
        new()
        {
            TargetOrganizationId =
                target,
            DisplayName =
                "DEVICE01",
            HostName =
                "DEVICE01",
            OperatingSystem =
                "Windows",
            OperatingSystemVersion =
                "11",
            Manufacturer =
                "Contoso",
            Model =
                "Model A",
            SerialNumber =
                "SERIAL01",
            HardwareUuid =
                Guid.NewGuid()
                    .ToString("D"),
            FirmwareVersion =
                "1.0",
            ComplianceState =
                "Compliant",
            EncryptionState =
                "Encrypted",
            ClassificationKey =
                "CUI",
            FirstObservedAtUtc =
                Now.AddDays(-30),
            LastObservedAtUtc =
                Now.AddMinutes(-10),
            IntuneLastCheckInAtUtc =
                Now.AddMinutes(-15),
            AggregateFingerprint =
                "device"
        };

    private static string[] ViewPermissions() =>
    [
        P.Workspace.View,
        P.Devices.View
    ];

    private static ComplianceOperationsDeviceDetailReadService
        Service() =>
        new();

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step240hcb-device-detail-" +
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