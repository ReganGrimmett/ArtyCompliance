using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryIngestionTenantServiceTests
{
    [Fact]
    public async Task Start_sync_sets_source_health_to_syncing()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var run =
            await service.StartSyncRunAsync(
                StartRun(
                    target,
                    "sync-1"));

        var health =
            Assert.Single(
                await db.Set<ComplianceSourceHealth>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSyncRunStatuses.Running,
            run.Status);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses.Syncing,
            health.Status);

        Assert.Equal(
            run.SyncRunId,
            health.ActiveSyncRunId);
    }

    [Fact]
    public async Task Start_sync_is_idempotent_by_source_idempotency_key()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var first =
            await service.StartSyncRunAsync(
                StartRun(
                    target,
                    "same"));

        var second =
            await service.StartSyncRunAsync(
                StartRun(
                    target,
                    "same"));

        Assert.Equal(
            first.SyncRunId,
            second.SyncRunId);

        Assert.Single(
            await db.Set<ComplianceSourceSyncRun>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Complete_sync_sets_healthy_and_persists_cursor()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var run =
            await service.StartSyncRunAsync(
                StartRun(
                    target,
                    "complete"));

        await service.CompleteSyncRunAsync(
            new(
                target,
                run.SyncRunId,
                "DeltaLink",
                "opaque-delta-value"));

        var health =
            Assert.Single(
                await db.Set<ComplianceSourceHealth>()
                    .ToArrayAsync());

        var cursor =
            Assert.Single(
                await db.Set<ComplianceSourceSyncCursor>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses.Healthy,
            health.Status);

        Assert.Null(
            health.ActiveSyncRunId);

        Assert.Equal(
            "opaque-delta-value",
            cursor.CursorValue);

        Assert.Equal(
            64,
            cursor.CursorFingerprint.Length);
    }

    [Fact]
    public async Task Failed_sync_changes_health_but_does_not_clear_inventory()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await service.AcceptObservationAsync(
            UserObservation(
                target,
                "user-1",
                "obs-user-1",
                "Original"));

        var run =
            await service.StartSyncRunAsync(
                StartRun(
                    target,
                    "failure"));

        await service.FailSyncRunAsync(
            new(
                target,
                run.SyncRunId,
                "graph.timeout",
                "Microsoft Graph timed out."));

        var user =
            Assert.Single(
                await db.Set<ComplianceUser>()
                    .ToArrayAsync());

        var health =
            Assert.Single(
                await db.Set<ComplianceSourceHealth>()
                    .ToArrayAsync());

        Assert.False(
            user.IsDeleted);

        Assert.Equal(
            "Original",
            user.DisplayName);

        Assert.Equal(
            ComplianceOperationsSourceHealthStatuses.Failed,
            health.Status);

        Assert.Equal(
            1,
            health.ConsecutiveFailures);
    }

    [Fact]
    public async Task User_observation_creates_binding_canonical_and_licenses()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var result =
            await service.AcceptObservationAsync(
                UserObservation(
                    target,
                    "user-1",
                    "obs-1",
                    "Ada Lovelace",
                    licenses:
                    [
                        new()
                        {
                            SourceLicenseId = "license-1",
                            SkuPartNumber = "E5",
                            DisplayName = "Microsoft 365 E5"
                        }
                    ]));

        Assert.True(
            result.CanonicalCreated);

        Assert.Equal(
            ComplianceOperationsObservationDispositions.Accepted,
            result.Disposition);

        var user =
            Assert.Single(
                await db.Set<ComplianceUser>()
                    .ToArrayAsync());

        var binding =
            Assert.Single(
                await db.Set<ComplianceSourceBinding>()
                    .ToArrayAsync());

        var license =
            Assert.Single(
                await db.Set<ComplianceUserLicense>()
                    .ToArrayAsync());

        Assert.Equal(
            user.Id,
            binding.CanonicalObjectId);

        Assert.Equal(
            ComplianceOperationsSourceBindingStates.Bound,
            binding.BindingState);

        Assert.Equal(
            "Microsoft 365 E5",
            license.DisplayName);

        Assert.True(
            license.IsCurrent);
    }

    [Fact]
    public async Task Observation_idempotency_prevents_duplicate_history_and_projection()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var command =
            UserObservation(
                target,
                "user-1",
                "same-observation",
                "First");

        var first =
            await service.AcceptObservationAsync(
                command);

        var second =
            await service.AcceptObservationAsync(
                command);

        Assert.Equal(
            first.ObservationId,
            second.ObservationId);

        Assert.Equal(
            ComplianceOperationsObservationDispositions.Duplicate,
            second.Disposition);

        Assert.Single(
            await db.Set<ComplianceSourceObservation>()
                .ToArrayAsync());

        Assert.Single(
            await db.Set<ComplianceUser>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Semantically_equal_json_with_new_idempotency_is_projection_noop()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var firstJson =
            """{"displayName":"Same","status":"Enabled","userType":"Member"}""";

        var secondJson =
            """{"userType":"Member","displayName":"Same","status":"Enabled"}""";

        await service.AcceptObservationAsync(
            UserObservationRaw(
                target,
                "user-1",
                "first",
                firstJson));

        var userBefore =
            Assert.Single(
                await db.Set<ComplianceUser>()
                    .ToArrayAsync());

        var versionBefore =
            userBefore.Version;

        var result =
            await service.AcceptObservationAsync(
                UserObservationRaw(
                    target,
                    "user-1",
                    "second",
                    secondJson));

        var userAfter =
            Assert.Single(
                await db.Set<ComplianceUser>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsObservationDispositions.NoChange,
            result.Disposition);

        Assert.Equal(
            versionBefore,
            userAfter.Version);

        Assert.Equal(
            2,
            await db.Set<ComplianceSourceObservation>()
                .CountAsync());
    }

    [Fact]
    public async Task Out_of_order_observation_is_preserved_but_cannot_revert_projection()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var newer =
            DateTime.UtcNow;

        var older =
            newer.AddMinutes(-20);

        await service.AcceptObservationAsync(
            UserObservation(
                target,
                "user-1",
                "newer",
                "New State",
                sourceModifiedAtUtc:
                    newer));

        var result =
            await service.AcceptObservationAsync(
                UserObservation(
                    target,
                    "user-1",
                    "older",
                    "Old State",
                    sourceModifiedAtUtc:
                        older));

        var user =
            Assert.Single(
                await db.Set<ComplianceUser>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsObservationDispositions.OutOfOrder,
            result.Disposition);

        Assert.Equal(
            "New State",
            user.DisplayName);

        Assert.Equal(
            2,
            await db.Set<ComplianceSourceObservation>()
                .CountAsync());
    }

    [Fact]
    public async Task Group_projection_reuses_native_source_binding()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await service.AcceptObservationAsync(
            GroupObservation(
                target,
                "group-1",
                "g1",
                "Security Team"));

        await service.AcceptObservationAsync(
            GroupObservation(
                target,
                "group-1",
                "g2",
                "Security Engineering"));

        var group =
            Assert.Single(
                await db.Set<ComplianceGroup>()
                    .ToArrayAsync());

        Assert.Equal(
            "Security Engineering",
            group.DisplayName);

        Assert.Equal(
            2,
            group.Version);

        Assert.Single(
            await db.Set<ComplianceSourceBinding>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Device_without_match_creates_new_canonical_and_identifiers()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();
        var entraId = Guid.NewGuid();

        var result =
            await service.AcceptObservationAsync(
                DeviceObservation(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    "device-entra-1",
                    "d1",
                    "LAPTOP-01",
                    [
                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .EntraDeviceId,
                            entraId.ToString())
                    ]));

        Assert.True(
            result.CanonicalCreated);

        var device =
            Assert.Single(
                await db.Set<ComplianceDevice>()
                    .ToArrayAsync());

        var identifier =
            Assert.Single(
                await db.Set<ComplianceDeviceIdentifier>()
                    .ToArrayAsync());

        Assert.Equal(
            device.Id,
            identifier.ComplianceDeviceId);

        Assert.Equal(
            entraId.ToString("D"),
            identifier.NormalizedValue);
    }

    [Fact]
    public async Task Strong_identifier_matches_existing_device_across_sources()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();
        var serial = "ABC-123";

        var first =
            await service.AcceptObservationAsync(
                DeviceObservation(
                    target,
                    ComplianceOperationsSourceKeys.Intune,
                    "intune-device",
                    "intune-1",
                    "LAPTOP-01",
                    [
                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .SerialNumber,
                            serial)
                    ]));

        var second =
            await service.AcceptObservationAsync(
                DeviceObservation(
                    target,
                    ComplianceOperationsSourceKeys.Defender,
                    "defender-machine",
                    "defender-1",
                    "LAPTOP-01",
                    [
                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .SerialNumber,
                            serial)
                    ]));

        Assert.Equal(
            first.CanonicalObjectId,
            second.CanonicalObjectId);

        Assert.Single(
            await db.Set<ComplianceDevice>()
                .ToArrayAsync());

        Assert.Equal(
            2,
            await db.Set<ComplianceSourceBinding>()
                .CountAsync());
    }

    [Fact]
    public async Task Hostname_alone_never_auto_merges_devices()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Intune,
                "intune-device",
                "i-1",
                "SAME-HOST",
                []));

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Defender,
                "defender-device",
                "d-1",
                "SAME-HOST",
                []));

        Assert.Equal(
            2,
            await db.Set<ComplianceDevice>()
                .CountAsync());

        Assert.Empty(
            await db.Set<ComplianceDeviceReconciliationItem>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Conflicting_strong_matches_create_potential_duplicate_without_merge()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();
        var entraId = Guid.NewGuid();
        var defenderId = Guid.NewGuid();

        var first =
            await service.AcceptObservationAsync(
                DeviceObservation(
                    target,
                    ComplianceOperationsSourceKeys.Entra,
                    "entra-device",
                    "e-1",
                    "DEVICE-A",
                    [
                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .EntraDeviceId,
                            entraId.ToString())
                    ]));

        var second =
            await service.AcceptObservationAsync(
                DeviceObservation(
                    target,
                    ComplianceOperationsSourceKeys.Defender,
                    "defender-device",
                    "d-1",
                    "DEVICE-B",
                    [
                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .DefenderMachineId,
                            defenderId.ToString())
                    ]));

        var ambiguous =
            await service.AcceptObservationAsync(
                DeviceObservation(
                    target,
                    ComplianceOperationsSourceKeys.Intune,
                    "intune-device",
                    "i-1",
                    "DEVICE-C",
                    [
                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .EntraDeviceId,
                            entraId.ToString()),

                        Identifier(
                            ComplianceOperationsDeviceIdentifierKinds
                                .DefenderMachineId,
                            defenderId.ToString())
                    ]));

        Assert.NotEqual(
            first.CanonicalObjectId,
            second.CanonicalObjectId);

        Assert.NotEqual(
            first.CanonicalObjectId,
            ambiguous.CanonicalObjectId);

        Assert.NotEqual(
            second.CanonicalObjectId,
            ambiguous.CanonicalObjectId);

        Assert.Equal(
            ComplianceOperationsObservationDispositions.PotentialDuplicate,
            ambiguous.Disposition);

        Assert.Equal(
            2,
            ambiguous.AmbiguousMatchCount);

        Assert.Equal(
            3,
            await db.Set<ComplianceDevice>()
                .CountAsync());

        Assert.Equal(
            2,
            await db.Set<ComplianceDeviceReconciliationItem>()
                .CountAsync());

        var ambiguousBinding =
            await db.Set<ComplianceSourceBinding>()
                .SingleAsync(
                    value =>
                        value.SourceObjectId ==
                            "intune-device");

        Assert.Equal(
            ComplianceOperationsSourceBindingStates.PotentialDuplicate,
            ambiguousBinding.BindingState);
    }

    [Fact]
    public async Task Repeated_observation_for_potential_duplicate_does_not_create_more_devices()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();
        var entraId = Guid.NewGuid();
        var defenderId = Guid.NewGuid();

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Entra,
                "e-device",
                "e-1",
                "E",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.EntraDeviceId,
                        entraId.ToString())
                ]));

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Defender,
                "d-device",
                "d-1",
                "D",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.DefenderMachineId,
                        defenderId.ToString())
                ]));

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Intune,
                "i-device",
                "i-1",
                "I",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.EntraDeviceId,
                        entraId.ToString()),

                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.DefenderMachineId,
                        defenderId.ToString())
                ]));

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Intune,
                "i-device",
                "i-2",
                "I Updated",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.EntraDeviceId,
                        entraId.ToString()),

                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.DefenderMachineId,
                        defenderId.ToString())
                ]));

        Assert.Equal(
            3,
            await db.Set<ComplianceDevice>()
                .CountAsync());

        Assert.Equal(
            2,
            await db.Set<ComplianceDeviceReconciliationItem>()
                .CountAsync());
    }

    [Fact]
    public async Task Sole_source_deletion_tombstones_canonical_user()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        await service.AcceptObservationAsync(
            UserObservation(
                target,
                "user-1",
                "create",
                "Delete Me"));

        var deletion =
            UserObservation(
                target,
                "user-1",
                "delete",
                "Delete Me") with
            {
                IsDeleted = true
            };

        var result =
            await service.AcceptObservationAsync(
                deletion);

        var user =
            Assert.Single(
                await db.Set<ComplianceUser>()
                    .ToArrayAsync());

        Assert.True(
            user.IsDeleted);

        Assert.Equal(
            ComplianceOperationsObservationDispositions.Deleted,
            result.Disposition);
    }

    [Fact]
    public async Task Deleting_one_of_two_live_source_bindings_keeps_device_live()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();
        var serial = "SERIAL-KEEP";

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Intune,
                "intune-device",
                "i-create",
                "KEEP",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.SerialNumber,
                        serial)
                ]));

        await service.AcceptObservationAsync(
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Defender,
                "defender-device",
                "d-create",
                "KEEP",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.SerialNumber,
                        serial)
                ]));

        var delete =
            DeviceObservation(
                target,
                ComplianceOperationsSourceKeys.Intune,
                "intune-device",
                "i-delete",
                "KEEP",
                [
                    Identifier(
                        ComplianceOperationsDeviceIdentifierKinds.SerialNumber,
                        serial)
                ]) with
            {
                IsDeleted = true
            };

        await service.AcceptObservationAsync(
            delete);

        var device =
            Assert.Single(
                await db.Set<ComplianceDevice>()
                    .ToArrayAsync());

        Assert.False(
            device.IsDeleted);
    }

    [Fact]
    public async Task Secret_bearing_payload_property_is_rejected_before_persistence()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var exception =
            await Assert.ThrowsAsync<
                ComplianceOperationsInventoryIngestionException>(
                    () =>
                        service.AcceptObservationAsync(
                            UserObservationRaw(
                                target,
                                "user-1",
                                "secret",
                                """
                                {
                                  "displayName": "Unsafe",
                                  "accessToken": "do-not-store"
                                }
                                """)));

        Assert.Equal(
            "compliance.inventory.secret_material_rejected",
            exception.Code);

        Assert.Empty(
            await db.Set<ComplianceSourceObservation>()
                .ToArrayAsync());

        Assert.Empty(
            await db.Set<ComplianceUser>()
                .ToArrayAsync());
    }

    [Fact]
    public async Task Nonprojected_object_kind_preserves_observation_without_inventing_canonical_object()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var result =
            await service.AcceptObservationAsync(
                new(
                    target,
                    ComplianceOperationsSourceKeys.Azure,
                    "tenant-01",
                    ComplianceOperationsSourceObjectKinds.PrivilegedAssignment,
                    "role-assignment-1",
                    "priv-1",
                    """{"role":"Owner"}"""));

        Assert.Null(
            result.CanonicalObjectId);

        Assert.Single(
            await db.Set<ComplianceSourceObservation>()
                .ToArrayAsync());

        var binding =
            Assert.Single(
                await db.Set<ComplianceSourceBinding>()
                    .ToArrayAsync());

        Assert.Equal(
            ComplianceOperationsSourceBindingStates.Unbound,
            binding.BindingState);
    }

    [Fact]
    public async Task Sync_run_counters_track_created_duplicate_and_out_of_order_observations()
    {
        await using var db = CreateDb();
        var service = new ComplianceOperationsInventoryIngestionTenantService(db);
        var target = Guid.NewGuid();

        var run =
            await service.StartSyncRunAsync(
                StartRun(
                    target,
                    "counter-run"));

        var now =
            DateTime.UtcNow;

        var accepted =
            UserObservation(
                target,
                "user-1",
                "accepted",
                "Current",
                sourceModifiedAtUtc:
                    now) with
            {
                SyncRunId =
                    run.SyncRunId
            };

        await service.AcceptObservationAsync(
            accepted);

        await service.AcceptObservationAsync(
            accepted);

        await service.AcceptObservationAsync(
            UserObservation(
                target,
                "user-1",
                "older",
                "Old",
                sourceModifiedAtUtc:
                    now.AddHours(-1)) with
            {
                SyncRunId =
                    run.SyncRunId
            });

        var storedRun =
            await db.Set<ComplianceSourceSyncRun>()
                .SingleAsync();

        Assert.Equal(
            3,
            storedRun.ObservationsReceived);

        Assert.Equal(
            2,
            storedRun.ObservationsAccepted);

        Assert.Equal(
            1,
            storedRun.DuplicateObservations);

        Assert.Equal(
            1,
            storedRun.OutOfOrderObservations);

        Assert.Equal(
            1,
            storedRun.CanonicalObjectsCreated);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    $"step240df1-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }

    private static StartComplianceSourceSyncRunCommand
        StartRun(
            Guid target,
            string idempotencyKey)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.Entra,
            "tenant-01",
            ComplianceOperationsSyncScopes.Users,
            ComplianceOperationsSyncModes.Delta,
            idempotencyKey);
    }

    private static AcceptComplianceSourceObservationCommand
        UserObservation(
            Guid target,
            string sourceObjectId,
            string idempotencyKey,
            string displayName,
            DateTime? sourceModifiedAtUtc = null,
            IReadOnlyList<ComplianceUserLicenseObservationPayload>? licenses = null)
    {
        var payload =
            new ComplianceUserObservationPayload
            {
                DisplayName =
                    displayName,

                UserPrincipalName =
                    $"{sourceObjectId}@example.com",

                UserType =
                    "Member",

                Status =
                    "Enabled",

                Licenses =
                    licenses?.ToList() ??
                    []
            };

        return UserObservationRaw(
            target,
            sourceObjectId,
            idempotencyKey,
            JsonSerializer.Serialize(
                payload),
            sourceModifiedAtUtc);
    }

    private static AcceptComplianceSourceObservationCommand
        UserObservationRaw(
            Guid target,
            string sourceObjectId,
            string idempotencyKey,
            string payloadJson,
            DateTime? sourceModifiedAtUtc = null)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.Entra,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.User,
            sourceObjectId,
            idempotencyKey,
            payloadJson,
            SourceModifiedAtUtc:
                sourceModifiedAtUtc);
    }

    private static AcceptComplianceSourceObservationCommand
        GroupObservation(
            Guid target,
            string sourceObjectId,
            string idempotencyKey,
            string displayName)
    {
        return new(
            target,
            ComplianceOperationsSourceKeys.Entra,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.Group,
            sourceObjectId,
            idempotencyKey,
            JsonSerializer.Serialize(
                new ComplianceGroupObservationPayload
                {
                    DisplayName =
                        displayName,

                    GroupType =
                        "Security",

                    MembershipType =
                        "Assigned",

                    IsSecurityEnabled =
                        true
                }));
    }

    private static AcceptComplianceSourceObservationCommand
        DeviceObservation(
            Guid target,
            string source,
            string sourceObjectId,
            string idempotencyKey,
            string displayName,
            IReadOnlyList<
                ComplianceDeviceIdentifierObservationPayload> identifiers)
    {
        return new(
            target,
            source,
            "tenant-01",
            ComplianceOperationsSourceObjectKinds.Device,
            sourceObjectId,
            idempotencyKey,
            JsonSerializer.Serialize(
                new ComplianceDeviceObservationPayload
                {
                    DisplayName =
                        displayName,

                    HostName =
                        displayName,

                    OperatingSystem =
                        "Windows",

                    Identifiers =
                        identifiers.ToList()
                }));
    }

    private static ComplianceDeviceIdentifierObservationPayload
        Identifier(
            string kind,
            string value)
    {
        return new()
        {
            Kind =
                kind,

            Value =
                value
        };
    }
}