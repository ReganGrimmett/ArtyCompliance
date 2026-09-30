using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceIntuneCollectorsTests
{
    [Fact]
    public void Devices_collector_declares_snapshot_contract()
    {
        var collector =
            DevicesCollector(
                out _);

        Assert.Equal(
            ComplianceOperationsSourceKeys.Intune,
            collector.SourceKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes.Devices,
            collector.ScopeKey);

        Assert.Contains(
            "DeviceManagementManagedDevices.Read.All",
            collector.RequiredPermissions);

        var snapshot =
            Assert.IsAssignableFrom<
                IComplianceMicrosoftSnapshotReconciliationCollector>(
                    collector);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds.Device,
            snapshot.SnapshotObjectKinds);

        Assert.True(
            snapshot.ShouldReconcileSnapshot(
                ComplianceOperationsSyncModes.Full));
    }

    [Fact]
    public async Task Devices_collector_maps_canonical_fields_and_strong_identifiers()
    {
        var intuneId =
            Guid.NewGuid();

        var entraId =
            Guid.NewGuid();

        var collector =
            DevicesCollector(
                out _,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{intuneId:D}}",
                      "deviceName": "LAPTOP-01",
                      "managedDeviceName": "Managed Laptop",
                      "operatingSystem": "Windows",
                      "osVersion": "11.0.26100",
                      "manufacturer": "Contoso",
                      "model": "SecureBook",
                      "serialNumber": "SERIAL-001",
                      "azureADDeviceId": "{{entraId:D}}",
                      "isEncrypted": true,
                      "complianceState": "compliant"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var observation =
            Assert.Single(
                sink.Observations);

        var payload =
            Deserialize<ComplianceDeviceObservationPayload>(
                observation.NormalizedPayloadJson);

        Assert.Equal(
            "LAPTOP-01",
            payload.DisplayName);

        Assert.Equal(
            "Windows",
            payload.OperatingSystem);

        Assert.Equal(
            "11.0.26100",
            payload.OperatingSystemVersion);

        Assert.Equal(
            "Encrypted",
            payload.EncryptionState);

        Assert.Contains(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .IntuneManagedDeviceId &&
                value.Value ==
                    intuneId.ToString("D"));

        Assert.Contains(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .EntraDeviceId &&
                value.Value ==
                    entraId.ToString("D"));

        Assert.Contains(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .SerialNumber &&
                value.Value ==
                    "SERIAL-001");
    }

    [Fact]
    public async Task Devices_collector_fetches_v1_detail_and_maps_comprehensive_Intune_inventory()
    {
        var managedDeviceId =
            Guid.NewGuid();

        var entraDeviceId =
            Guid.NewGuid();

        var collector =
            DevicesCollector(
                out var handler,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{managedDeviceId:D}}",
                      "deviceName": "LAPTOP-FULL",
                      "azureADDeviceId": "{{entraDeviceId:D}}",
                      "serialNumber": "SERIAL-FULL"
                    }
                  ]
                }
                """,
                $$"""
                {
                  "id": "{{managedDeviceId:D}}",
                  "userId": "user-1",
                  "deviceName": "LAPTOP-FULL",
                  "managedDeviceName": "Managed Full Laptop",
                  "managedDeviceOwnerType": "company",
                  "enrolledDateTime": "2026-09-01T10:00:00Z",
                  "lastSyncDateTime": "2026-09-26T20:00:00Z",
                  "operatingSystem": "Windows",
                  "osVersion": "11.0.26100",
                  "manufacturer": "Contoso",
                  "model": "SecureBook",
                  "serialNumber": "SERIAL-FULL",
                  "azureADDeviceId": "{{entraDeviceId:D}}",
                  "isEncrypted": true,
                  "complianceState": "compliant",
                  "jailBroken": "False",
                  "managementAgent": "mdm",
                  "easActivated": false,
                  "easDeviceId": "EAS-1",
                  "easActivationDateTime": "2026-09-01T10:01:00Z",
                  "azureADRegistered": true,
                  "deviceEnrollmentType": "windowsAutoEnrollment",
                  "emailAddress": "user@example.com",
                  "deviceRegistrationState": "registered",
                  "deviceCategoryDisplayName": "Corporate",
                  "isSupervised": false,
                  "exchangeLastSuccessfulSyncDateTime": "2026-09-25T18:00:00Z",
                  "exchangeAccessState": "allowed",
                  "exchangeAccessStateReason": "compliant",
                  "userPrincipalName": "user@example.com",
                  "imei": "111111111111111",
                  "complianceGracePeriodExpirationDateTime": "2026-10-01T00:00:00Z",
                  "phoneNumber": "+15555550100",
                  "androidSecurityPatchLevel": "2026-09-01",
                  "userDisplayName": "Example User",
                  "wiFiMacAddress": "00-11-22-33-44-55",
                  "subscriberCarrier": "Carrier",
                  "meid": "A0000000000000",
                  "totalStorageSpaceInBytes": 512000000000,
                  "freeStorageSpaceInBytes": 256000000000,
                  "partnerReportedThreatState": "secured",
                  "requireUserEnrollmentApproval": false,
                  "managementCertificateExpirationDate": "2027-09-01T00:00:00Z",
                  "iccid": "8901000000000000000",
                  "udid": "UDID-1",
                  "ethernetMacAddress": "66-77-88-99-AA-BB",
                  "physicalMemoryInBytes": 34359738368,
                  "enrollmentProfileName": "Windows Corporate",
                  "configurationManagerClientEnabledFeatures": {
                    "inventory": true,
                    "modernApps": true,
                    "resourceAccess": true,
                    "deviceConfiguration": true,
                    "compliancePolicy": true,
                    "windowsUpdateForBusiness": true
                  },
                  "deviceHealthAttestationState": {
                    "lastUpdateDateTime": "2026-09-26T19:55:00Z",
                    "deviceHealthAttestationStatus": "valid",
                    "issuedDateTime": "2026-09-26T19:50:00Z",
                    "resetCount": 1,
                    "restartCount": 4,
                    "bitLockerStatus": "secure",
                    "secureBoot": "secure",
                    "tpmVersion": "2.0",
                    "virtualSecureMode": "secure"
                  }
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            handler.Requests.Count);

        var detailRequest =
            handler.Requests[1];

        Assert.Equal(
            "/v1.0/deviceManagement/managedDevices/" +
                managedDeviceId.ToString("D"),
            detailRequest.AbsolutePath);

        Assert.Contains(
            "physicalMemoryInBytes",
            detailRequest.Query,
            StringComparison.Ordinal);

        Assert.Contains(
            "ethernetMacAddress",
            detailRequest.Query,
            StringComparison.Ordinal);

        Assert.Contains(
            "deviceHealthAttestationState",
            detailRequest.Query,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "/beta/",
            detailRequest.AbsoluteUri,
            StringComparison.OrdinalIgnoreCase);

        var payload =
            Deserialize<ComplianceDeviceObservationPayload>(
                Assert.Single(
                    sink.Observations)
                .NormalizedPayloadJson);

        Assert.Null(
            payload.HardwareUuid);

        Assert.Null(
            payload.FirmwareVersion);

        Assert.NotNull(
            payload.IntuneInventory);

        Assert.Equal(
            34359738368,
            payload.IntuneInventory!
                .PhysicalMemoryInBytes);

        Assert.Equal(
            512000000000,
            payload.IntuneInventory
                .TotalStorageSpaceInBytes);

        Assert.Equal(
            "66-77-88-99-AA-BB",
            payload.IntuneInventory
                .EthernetMacAddress);

        Assert.Equal(
            "00-11-22-33-44-55",
            payload.IntuneInventory
                .WiFiMacAddress);

        Assert.Equal(
            "2.0",
            payload.IntuneInventory
                .DeviceHealthAttestation?
                .TpmVersion);

        Assert.True(
            payload.IntuneInventory
                .ConfigurationManagerClientEnabledFeatures?
                .Inventory ==
            true);

        Assert.Contains(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .EntraDeviceId &&
                value.Value ==
                    entraDeviceId.ToString("D"));
    }

    [Fact]
    public async Task Devices_collector_maps_last_sync_as_device_check_in()
    {
        var collector =
            DevicesCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "11111111-2222-3333-4444-555555555555",
                      "deviceName": "CHECKIN-DEVICE",
                      "lastSyncDateTime": "2026-09-01T12:34:56Z"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var observation =
            Assert.Single(
                sink.Observations);

        var payload =
            Deserialize<
                ComplianceDeviceObservationPayload>(
                    observation.NormalizedPayloadJson);

        Assert.Equal(
            new DateTime(
                2026,
                9,
                1,
                12,
                34,
                56,
                DateTimeKind.Utc),
            payload.LastCheckInAtUtc);
    }
    [Fact]
    public async Task Devices_collector_excludes_placeholder_serial_identifier()
    {
        var collector =
            DevicesCollector(
                out _,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{Guid.NewGuid():D}}",
                      "deviceName": "DEVICE-1",
                      "serialNumber": "To Be Filled By O.E.M."
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var payload =
            Deserialize<ComplianceDeviceObservationPayload>(
                Assert.Single(
                    sink.Observations)
                .NormalizedPayloadJson);

        Assert.DoesNotContain(
            payload.Identifiers,
            value =>
                value.Kind ==
                    ComplianceOperationsDeviceIdentifierKinds
                        .SerialNumber);
    }

    [Fact]
    public async Task Devices_collector_follows_Graph_pagination()
    {
        var collector =
            DevicesCollector(
                out var handler,
                """
                {
                  "value": [],
                  "@odata.nextLink":
                    "https://graph.microsoft.com/v1.0/deviceManagement/managedDevices?$skiptoken=next"
                }
                """,
                """
                {
                  "value": []
                }
                """);

        _ =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            handler.Requests.Count);
    }

    [Fact]
    public async Task Devices_collector_rejects_delta_when_called_directly()
    {
        var collector =
            DevicesCollector(
                out _);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Delta)));

        Assert.Equal(
            "compliance.intune.snapshot_mode_required",
            exception.Code);
    }

    [Fact]
    public async Task Devices_collector_honors_GCC_High_graph_root()
    {
        var collector =
            DevicesCollector(
                out var handler,
                EmptyCollection());

        _ =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full,
                    connection:
                        Connection(
                            "https://graph.microsoft.us",
                            "https://login.microsoftonline.us",
                            "GCCHigh")));

        Assert.Equal(
            "graph.microsoft.us",
            Assert.Single(
                handler.Requests)
                .Host);
    }

    [Fact]
    public void Software_collector_declares_snapshot_contract()
    {
        var collector =
            SoftwareCollector(
                out _);

        Assert.Equal(
            ComplianceOperationsSourceKeys.Intune,
            collector.SourceKey);

        Assert.Equal(
            ComplianceOperationsSyncScopes.Software,
            collector.ScopeKey);

        Assert.Contains(
            "DeviceManagementManagedDevices.Read.All",
            collector.RequiredPermissions);

        var snapshot =
            Assert.IsAssignableFrom<
                IComplianceMicrosoftSnapshotReconciliationCollector>(
                    collector);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds.SoftwareProduct,
            snapshot.SnapshotObjectKinds);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds.SoftwareVersion,
            snapshot.SnapshotObjectKinds);

        Assert.Contains(
            ComplianceOperationsSourceObjectKinds.SoftwareInstallation,
            snapshot.SnapshotObjectKinds);
    }

    [Fact]
    public async Task Software_collector_emits_product_version_and_installation()
    {
        var deviceId =
            Guid.NewGuid();

        var collector =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-1",
                      "displayName": "Contoso Agent",
                      "publisher": "Contoso",
                      "version": "1.2.3",
                      "platform": "windows",
                      "deviceCount": 1
                    }
                  ]
                }
                """,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{deviceId:D}}",
                      "serialNumber": "SERIAL-001"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            3,
            sink.Observations.Count);

        Assert.Single(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .SoftwareProduct);

        Assert.Single(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .SoftwareVersion);

        Assert.Single(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .SoftwareInstallation);
    }

    [Fact]
    public async Task Software_collector_preserves_detected_app_platform_size_and_device_count()
    {
        var collector =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-metadata",
                      "displayName": "Inventory Agent",
                      "publisher": "Contoso",
                      "version": "9.4.1",
                      "platform": "windows",
                      "sizeInByte": 123456789,
                      "deviceCount": 0
                    }
                  ]
                }
                """,
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var productObservation =
            Assert.Single(
                sink.Observations,
                value =>
                    value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareProduct);

        var payload =
            Deserialize<ComplianceSoftwareProductObservationPayload>(
                productObservation.NormalizedPayloadJson);

        Assert.Equal(
            "windows",
            payload.Platform);

        Assert.Equal(
            123456789,
            payload.SizeInBytes);

        Assert.Equal(
            0,
            payload.DeviceCount);
    }

    [Fact]
    public async Task Software_collector_omits_version_observation_when_source_version_blank()
    {
        var collector =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-blank-version",
                      "displayName": "Agent",
                      "publisher": "Contoso",
                      "version": ""
                    }
                  ]
                }
                """,
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Single(
            sink.Observations);

        Assert.DoesNotContain(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .SoftwareVersion);
    }

    [Fact]
    public async Task Software_collector_preserves_product_and_version_when_device_count_zero()
    {
        var collector =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-zero",
                      "displayName": "Contoso Tool",
                      "publisher": "Contoso",
                      "version": "4.0",
                      "deviceCount": 0
                    }
                  ]
                }
                """,
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            2,
            sink.Observations.Count);

        Assert.DoesNotContain(
            sink.Observations,
            value =>
                value.ObjectKind ==
                    ComplianceOperationsSourceObjectKinds
                        .SoftwareInstallation);
    }

    [Fact]
    public async Task Software_installation_carries_all_available_strong_device_identifiers()
    {
        var intuneId =
            Guid.NewGuid();

        var entraId =
            Guid.NewGuid();

        var collector =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-identifiers",
                      "displayName": "Secure Agent",
                      "publisher": "Contoso",
                      "version": "5.0"
                    }
                  ]
                }
                """,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{intuneId:D}}",
                      "azureADDeviceId": "{{entraId:D}}",
                      "serialNumber": "SERIAL-500"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var installationObservation =
            Assert.Single(
                sink.Observations,
                value =>
                    value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareInstallation);

        var payload =
            Deserialize<ComplianceSoftwareInstallationObservationPayload>(
                installationObservation.NormalizedPayloadJson);

        Assert.Equal(
            3,
            payload.DeviceIdentifiers.Count);
    }

    [Fact]
    public async Task Software_collector_follows_detected_app_pagination()
    {
        var collector =
            SoftwareCollector(
                out var handler,
                """
                {
                  "value": [
                    {
                      "id": "app-1",
                      "displayName": "Agent",
                      "publisher": "Contoso",
                      "version": "1.0"
                    }
                  ],
                  "@odata.nextLink":
                    "https://graph.microsoft.com/v1.0/deviceManagement/detectedApps?$skiptoken=next"
                }
                """,
                EmptyCollection(),
                EmptyCollection());

        _ =
            await collector.CollectAsync(
                Context(
                    new CapturingSink(),
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            3,
            handler.Requests.Count);
    }

    [Fact]
    public async Task Software_collector_follows_managed_device_relationship_pagination()
    {
        var firstDevice =
            Guid.NewGuid();

        var secondDevice =
            Guid.NewGuid();

        var collector =
            SoftwareCollector(
                out var handler,
                """
                {
                  "value": [
                    {
                      "id": "app-1",
                      "displayName": "Agent",
                      "publisher": "Contoso",
                      "version": "1.0"
                    }
                  ]
                }
                """,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{firstDevice:D}}"
                    }
                  ],
                  "@odata.nextLink":
                    "https://graph.microsoft.com/v1.0/deviceManagement/detectedApps/app-1/managedDevices?$skiptoken=next"
                }
                """,
                $$"""
                {
                  "value": [
                    {
                      "id": "{{secondDevice:D}}"
                    }
                  ]
                }
                """);

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        Assert.Equal(
            3,
            handler.Requests.Count);

        Assert.Equal(
            2,
            sink.Observations.Count(
                value =>
                    value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareInstallation));
    }

    [Fact]
    public async Task Software_product_key_is_stable_across_case_and_whitespace()
    {
        var collector =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-a",
                      "displayName": " Contoso Agent ",
                      "publisher": "CONTOSO",
                      "version": "1.0"
                    },
                    {
                      "id": "app-b",
                      "displayName": "contoso   agent",
                      "publisher": "contoso",
                      "version": "2.0"
                    }
                  ]
                }
                """,
                EmptyCollection(),
                EmptyCollection());

        var sink =
            new CapturingSink();

        _ =
            await collector.CollectAsync(
                Context(
                    sink,
                    ComplianceOperationsSyncModes.Full));

        var products =
            sink.Observations
                .Where(
                    value =>
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .SoftwareProduct)
                .Select(
                    value =>
                        Deserialize<
                            ComplianceSoftwareProductObservationPayload>(
                                value.NormalizedPayloadJson))
                .ToArray();

        Assert.Equal(
            2,
            products.Length);

        Assert.Equal(
            products[0].NormalizedKey,
            products[1].NormalizedKey);
    }

    [Fact]
    public async Task Software_version_identity_changes_when_detected_version_changes()
    {
        var first =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-versioned",
                      "displayName": "Agent",
                      "publisher": "Contoso",
                      "version": "1.0"
                    }
                  ]
                }
                """,
                EmptyCollection());

        var firstSink =
            new CapturingSink();

        _ =
            await first.CollectAsync(
                Context(
                    firstSink,
                    ComplianceOperationsSyncModes.Full));

        var second =
            SoftwareCollector(
                out _,
                """
                {
                  "value": [
                    {
                      "id": "app-versioned",
                      "displayName": "Agent",
                      "publisher": "Contoso",
                      "version": "2.0"
                    }
                  ]
                }
                """,
                EmptyCollection());

        var secondSink =
            new CapturingSink();

        _ =
            await second.CollectAsync(
                Context(
                    secondSink,
                    ComplianceOperationsSyncModes.Full));

        var firstVersion =
            Assert.Single(
                firstSink.Observations,
                value =>
                    value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareVersion);

        var secondVersion =
            Assert.Single(
                secondSink.Observations,
                value =>
                    value.ObjectKind ==
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareVersion);

        Assert.NotEqual(
            firstVersion.SourceObjectId,
            secondVersion.SourceObjectId);
    }

    [Fact]
    public async Task Software_collector_rejects_delta_when_called_directly()
    {
        var collector =
            SoftwareCollector(
                out _);

        var exception =
            await Assert.ThrowsAsync<
                ComplianceMicrosoftRuntimeException>(
                    () =>
                        collector.CollectAsync(
                            Context(
                                new CapturingSink(),
                                ComplianceOperationsSyncModes.Delta)));

        Assert.Equal(
            "compliance.intune.snapshot_mode_required",
            exception.Code);
    }

    [Fact]
    public void Coordinator_contract_maps_delta_requests_to_full_snapshot()
    {
        var source =
            Compact(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceIntuneCollectors.cs"));

        Assert.Contains(
            "ComplianceOperationsSyncModes.Delta=>ComplianceOperationsSyncModes.Full",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "varsoftware=await_orchestrator.ExecuteAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_Intune_collectors_and_coordinator()
    {
        var source =
            Compact(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Program.cs"));

        Assert.Contains(
            "ComplianceIntuneDevicesCollector",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceIntuneSoftwareCollector",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceIntuneInventorySyncCoordinatorTenantService",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Snapshot_reconciliation_tracks_duplicate_bindings_as_observed()
    {
        var source =
            Compact(
                ReadRepositoryFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "Microsoft",
                    "ComplianceMicrosoftInventoryOrchestratorTenantService.cs"));

        Assert.Contains(
            "sink.ObservedBindingIds",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "_observedBindingIds.TryAdd(accepted.SourceBindingId,0);",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IReadOnlyCollection<Guid>observedBindingIds",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Intune_source_does_not_persist_secret_or_token_material()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceIntuneCollectors.cs");

        Assert.DoesNotContain(
            "clientSecret",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "refreshToken",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "accessToken =",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "CredentialReference =",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Intune_collectors_use_only_governed_v1_Graph_inventory_routes()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceIntuneCollectors.cs");

        Assert.Contains(
            "/v1.0/deviceManagement/managedDevices",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/v1.0/deviceManagement/detectedApps",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/managedDevices?$select=id,azureADDeviceId,serialNumber",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "/beta/",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    private static ComplianceIntuneDevicesCollector
        DevicesCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        return new(
            Graph(
                out handler,
                responses));
    }

    private static ComplianceIntuneSoftwareCollector
        SoftwareCollector(
            out QueueHandler handler,
            params string[] responses)
    {
        return new(
            Graph(
                out handler,
                responses));
    }

    private static ComplianceMicrosoftGraphClient Graph(
        out QueueHandler handler,
        params string[] responses)
    {
        handler =
            new QueueHandler(
                responses.Length == 0
                    ? new[]
                    {
                        EmptyCollection()
                    }
                    : responses);

        return new(
            new FakeHttpClientFactory(
                handler),
            new FakeTokenProvider());
    }

    private static ComplianceMicrosoftCollectorContext
        Context(
            IComplianceMicrosoftObservationSink sink,
            string mode,
            ComplianceMicrosoftResolvedConnection? connection = null)
    {
        var resolved =
            connection ??
            Connection();

        return new(
            resolved,
            new ComplianceMicrosoftExecutionContext(
                resolved.TargetOrganizationId,
                null,
                null,
                null,
                null,
                null),
            mode,
            null,
            null,
            Guid.NewGuid(),
            sink);
    }

    private static ComplianceMicrosoftResolvedConnection
        Connection(
            string graphRoot =
                "https://graph.microsoft.com",
            string authorityRoot =
                "https://login.microsoftonline.com",
            string cloud =
                "Commercial")
    {
        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            cloud,
            "ApplicationOAuth",
            new string(
                'a',
                64),
            new Uri(
                graphRoot),
            new Uri(
                authorityRoot),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "secretref:test",
            [
                new Uri(
                    graphRoot).Host,
                new Uri(
                    authorityRoot).Host
            ],
            [
                "DeviceManagementManagedDevices.Read.All"
            ]);
    }

    private static T Deserialize<T>(
        string json)
    {
        return JsonSerializer.Deserialize<T>(
                   json,
                   new JsonSerializerOptions
                   {
                       PropertyNameCaseInsensitive =
                           true
                   }) ??
               throw new InvalidOperationException(
                   "Payload deserialization failed.");
    }

    private static string EmptyCollection() =>
        """{"value":[]}""";

    private static string Compact(
        string source) =>
        Regex.Replace(
            source,
            @"\s+",
            string.Empty);

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }

    private sealed class CapturingSink
        : IComplianceMicrosoftObservationSink
    {
        public List<ComplianceMicrosoftObservationEnvelope>
            Observations { get; } =
                [];

        public Task AcceptAsync(
            ComplianceMicrosoftObservationEnvelope observation,
            CancellationToken cancellationToken = default)
        {
            Observations.Add(
                observation);

            return Task.CompletedTask;
        }
    }

    private sealed class FakeTokenProvider
        : IComplianceMicrosoftAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(
            ComplianceMicrosoftTokenRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                "synthetic-token");
    }

    private sealed class FakeHttpClientFactory
        : IHttpClientFactory
    {
        private readonly HttpMessageHandler
            _handler;

        public FakeHttpClientFactory(
            HttpMessageHandler handler)
        {
            _handler =
                handler;
        }

        public HttpClient CreateClient(
            string name) =>
            new(
                _handler,
                disposeHandler:
                    false);
    }

    private sealed class QueueHandler
        : HttpMessageHandler
    {
        private readonly Queue<string>
            _responses;

        public QueueHandler(
            IEnumerable<string> responses)
        {
            _responses =
                new Queue<string>(
                    responses);
        }

        public List<Uri> Requests { get; } =
            [];

        protected override Task<HttpResponseMessage>
            SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
        {
            Requests.Add(
                request.RequestUri ??
                throw new InvalidOperationException(
                    "Request URI was missing."));

            if (_responses.Count == 0)
            {
                // SYNTHETIC_INTUNE_DETAIL_FALLBACK
                if (
                    request.RequestUri is not null &&
                    request.RequestUri.AbsolutePath.StartsWith(
                        "/v1.0/deviceManagement/managedDevices/",
                        StringComparison.Ordinal))
                {
                    return Task.FromResult(
                        new HttpResponseMessage(
                            HttpStatusCode.OK)
                        {
                            Content =
                                new StringContent(
                                    "{}",
                                    System.Text.Encoding.UTF8,
                                    "application/json")
                        });
                }

                throw new InvalidOperationException(
                    "No synthetic Graph response remains.");
            }

            return Task.FromResult(
                new HttpResponseMessage(
                    HttpStatusCode.OK)
                {
                    Content =
                        new StringContent(
                            _responses.Dequeue(),
                            System.Text.Encoding.UTF8,
                            "application/json")
                });
        }
    }
}